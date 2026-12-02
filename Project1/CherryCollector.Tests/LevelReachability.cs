using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.Systems;
using CherryCollector.Systems.Input;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>
    ///   LevelReachability CLASS - CAN THIS LEVEL BE FINISHED?
    ///   PURPOSE:
    ///   Checks a level map with the hero's real physics (PhysicsManager): every cherry and
    ///   the door can be reached from the spawn point, and after taking any cherry the door
    ///   can still be reached (no cherry at the bottom of a pit without a way out).
    ///   HOW IT WORKS:
    ///   A breadth-first search over the places where the hero can stand. From every place a
    ///   fixed set of moves is simulated frame by frame: short walks (also off a ledge) and
    ///   jumps with a long or short hold, with or without steering in the air. Where a move
    ///   lands is a new place. Places closer than StepX pixels count as the same place.
    ///   RULES:
    ///     • A move that touches a spike or falls out of the level is not allowed, so a level
    ///       never needs a hit to be finished
    ///     • Enemies are ignored (they move and can be stomped)
    ///     • '-' (one-way platform): can be stood on and jumped up through. The moves include a
    ///       "press Down" drop, so a way down through a platform is found
    ///     • 'J' (spring pad): a body that touches it while not rising is thrown up, as in the game
    ///     • '%' (crumbling block): counts as solid for good (the hero has 0.5 s, enough to jump on)
    ///     • '=' and '|' (moving platforms): the level is checked with the platform standing still,
    ///       once at its start and once at the far end of its path. That is optimistic about
    ///       timing (the hero must be able to board it when it is there). A hero standing on
    ///       a platform at one end can also be at the other end (a ride), so a platform that
    ///       is only useful as a lift or a ferry is found. A platform that cannot take the
    ///       hero anywhere new does not make a level pass
    ///     • 'F' (flag) and 'H' (heart) are not obstacles and not goals: ignored
    ///     • '*' (golden cherry): checked like a cherry but reported separately
    ///       (UnreachableGoldenCherries, DeadEndGoldenCherries). The door does not need it, so
    ///       CanBeFinished ignores it; GoldenCherriesCollectable tells whether all can be taken
    ///     • The simulations of one search layer run in parallel (Parallel.For); the merge is
    ///       in order, so the result does not depend on the number of cores
    ///   WHAT THE REAL JUMP CAN DO:
    ///   A full jump lifts the feet 63.75 px, just under 4 tiles. A platform 4 tiles up is
    ///   still reachable when the hero keeps pushing against its side: at the top of the jump
    ///   the (int) bounds no longer touch the side, so the hero slides onto it (level 1 uses
    ///   this). 5 tiles up is out of reach.
    ///   Used by LevelReachabilityTests for every levelN.txt, so a new level file is checked
    ///   without a code change.
    /// </summary>
    public static class LevelReachability
    {
        private const int StepX = 4;          // places closer than this (x, pixels) are the same place
        private const int MaxFrames = 150;    // a move longer than 2.5 s is dropped
        private const float Window = 240f;    // only blocks this close (x) take part in a move

        /// <summary>What the search found. Cherry rectangles are in level pixels.</summary>
        public sealed class Report
        {
            public bool DoorReachable { get; set; }
            public List<Rectangle> UnreachableCherries { get; } = new();

            /// <summary>Cherries that can be taken, but after which the door can no longer be reached.</summary>
            public List<Rectangle> DeadEndCherries { get; } = new();

            /// <summary>Golden cherries ('*', optional) the hero can never touch.</summary>
            public List<Rectangle> UnreachableGoldenCherries { get; } = new();

            /// <summary>Golden cherries that can be reached but leave no way to the door.</summary>
            public List<Rectangle> DeadEndGoldenCherries { get; } = new();

            /// <summary>Number of places the hero can stand on.</summary>
            public int Places { get; set; }

            public bool CanBeFinished => DoorReachable && UnreachableCherries.Count == 0 && DeadEndCherries.Count == 0;

            /// <summary>Every golden cherry can be taken and the door can still be reached afterwards (none: true).</summary>
            public bool GoldenCherriesCollectable => UnreachableGoldenCherries.Count == 0 && DeadEndGoldenCherries.Count == 0;

            public override string ToString()
            {
                static string Tiles(List<Rectangle> cherries) =>
                    cherries.Count == 0 ? "none" : string.Join(", ", cherries.Select(c => $"(col {c.X / Level.TileSize}, row {c.Y / Level.TileSize})"));

                return $"door reachable: {DoorReachable}; unreachable cherries: {Tiles(UnreachableCherries)}; " +
                       $"dead-end cherries: {Tiles(DeadEndCherries)}; " +
                       $"unreachable golden cherries: {Tiles(UnreachableGoldenCherries)}; " +
                       $"dead-end golden cherries: {Tiles(DeadEndGoldenCherries)}; places: {Places}";
            }
        }

        /// <summary>One simulated move: a direction, then optionally another one from SteerFrame on.</summary>
        private readonly record struct Move(int Direction, int JumpHoldFrames, int SteerFrame, int SteerDirection, bool Drop = false);

        private static readonly List<Move> Moves = CreateMoves();

        private static List<Move> CreateMoves()
        {
            var moves = new List<Move>();
            int[] directions = { -1, 0, 1 };

            // Walk two frames; when that walks off a ledge, keep going, stop or turn while falling
            foreach (int dir in new[] { -1, 1 })
                foreach (int steer in directions)
                    moves.Add(new Move(dir, 0, 2, steer));

            // Drop: press Down on the spot (falls through a one-way platform) and walk on or stay
            foreach (int dir in directions)
                moves.Add(new Move(dir, 0, 0, dir, Drop: true));

            // Jumps: full or short hold, one direction or a change of direction in the air
            foreach (int hold in new[] { MaxFrames, 6 })
                foreach (int dir in directions)
                {
                    moves.Add(new Move(dir, hold, 0, dir));
                    foreach (int steerFrame in new[] { 8, 16 })
                        foreach (int steer in directions)
                            if (steer != dir) moves.Add(new Move(dir, hold, steerFrame, steer));
                }

            return moves;
        }

        /// <summary>Builds the level from <paramref name="map"/> (one string per row) and checks it.</summary>
        public static Report Analyze(string[] map)
        {
            var level = new LevelManager(TestWorld.Factory(), new InMemoryLevelRepository(map));
            var objects = level.CurrentLevelObjects;

            // Solid blocks (tiles, crumbling blocks), one-way platforms, and every moving platform
            // as a fixed one-way platform at the far end of its path as well as at its start
            var blocks = objects.Where(o => o.CollisionType is CollisionType.Block or CollisionType.OneWay).ToList();
            blocks.AddRange(objects.OfType<MovingPlatform>().Select(p => new OneWayPlatform(p.FarBounds)));

            // Golden cherries are checked like cherries but reported apart (index >= RequiredCherries)
            var cherries = objects.OfType<Cherry>().Select(c => c.Bounds).ToList();
            int requiredCherries = cherries.Count;
            cherries.AddRange(objects.OfType<GoldenCherry>().Select(c => c.Bounds));

            // Riding: standing on a moving platform at one end, the hero can be at the other end
            var rides = objects.OfType<MovingPlatform>().Select(p => (From: p.Bounds, To: p.FarBounds)).ToList();

            var world = new World(
                blocks,
                objects.OfType<Spike>().Select(s => s.Bounds).ToList(),
                cherries,
                objects.OfType<Door>().ToList(),
                objects.OfType<Spring>().Select(s => s.Bounds).ToList(),
                level.LevelWidth,
                level.LevelHeight);

            var report = new Report();
            var places = new List<Vector2>();
            var successors = new List<List<int>>();
            var index = new Dictionary<(int, int), int>();
            var doorPlaces = new HashSet<int>();
            var afterCherry = world.Cherries.Select(_ => new HashSet<int>()).ToArray();

            int AddPlace(Vector2 position)
            {
                var key = ((int)Math.Round(position.X / StepX), (int)Math.Round(position.Y));
                if (index.TryGetValue(key, out int existing)) return existing;
                index[key] = places.Count;
                places.Add(position);
                successors.Add(new List<int>());
                return places.Count - 1;
            }

            Vector2? spawn = Settle(world, level.SpawnPoint);
            if (spawn == null) return report; // the hero falls out of the level from the spawn point

            // Breadth first, one layer at a time. Every (place, move) simulation is independent,
            // so a layer runs in parallel; the results are merged in order, which keeps the search
            // deterministic.
            var frontier = new List<int> { AddPlace(spawn.Value) };
            while (frontier.Count > 0)
            {
                var next = new List<int>();
                foreach (int from in frontier)
                {
                    var standing = BodyBounds(places[from]);
                    if (world.Doors.Any(d => d.Overlaps(standing))) doorPlaces.Add(from);

                    foreach (var ride in rides)
                    {
                        foreach (var (a, b) in new[] { (ride.From, ride.To), (ride.To, ride.From) })
                        {
                            if (!StandsOn(places[from], a)) continue;

                            var there = places[from] + new Vector2(b.X - a.X, b.Y - a.Y);
                            int count = places.Count;
                            int target = AddPlace(there);
                            if (places.Count > count) next.Add(target);
                            successors[from].Add(target);
                        }
                    }
                    for (int c = 0; c < world.Cherries.Count; c++)
                        if (world.Cherries[c].Intersects(standing)) afterCherry[c].Add(from);
                }

                var results = new Outcome?[frontier.Count][];
                Parallel.For(0, frontier.Count, i =>
                {
                    Vector2 start = places[frontier[i]];
                    var nearbyBlocks = world.Blocks.Where(b => Math.Abs(b.Bounds.X - start.X) < Window).ToList();
                    results[i] = Moves.Select(move => Simulate(world, nearbyBlocks, start, move)).ToArray();
                });

                for (int i = 0; i < frontier.Count; i++)
                {
                    int from = frontier[i];
                    foreach (var result in results[i])
                    {
                        if (result == null) continue;

                        int count = places.Count;
                        int to = AddPlace(result.Value.Landing);
                        if (places.Count > count) next.Add(to);
                        successors[from].Add(to);

                        if (result.Value.TouchedDoor) doorPlaces.Add(from);
                        foreach (int c in result.Value.Cherries) afterCherry[c].Add(to);
                    }
                }
                frontier = next;
            }

            // Places from which the door can be reached: walk the moves backwards from the door
            var predecessors = places.Select(_ => new List<int>()).ToArray();
            for (int from = 0; from < places.Count; from++)
                foreach (int to in successors[from])
                    predecessors[to].Add(from);

            var reachesDoor = new HashSet<int>(doorPlaces);
            var back = new Queue<int>(doorPlaces);
            while (back.Count > 0)
            {
                foreach (int previous in predecessors[back.Dequeue()])
                    if (reachesDoor.Add(previous)) back.Enqueue(previous);
            }

            report.Places = places.Count;
            report.DoorReachable = doorPlaces.Count > 0;
            for (int c = 0; c < world.Cherries.Count; c++)
            {
                bool golden = c >= requiredCherries;
                if (afterCherry[c].Count == 0)
                    (golden ? report.UnreachableGoldenCherries : report.UnreachableCherries).Add(world.Cherries[c]);
                else if (!afterCherry[c].Overlaps(reachesDoor))
                    (golden ? report.DeadEndGoldenCherries : report.DeadEndCherries).Add(world.Cherries[c]);
            }
            return report;
        }

        private sealed record World(
            List<IGameObject> Blocks, List<Rectangle> Spikes, List<Rectangle> Cherries, List<Door> Doors,
            List<Rectangle> Springs, int Width, int Height);

        private readonly record struct Outcome(Vector2 Landing, bool TouchedDoor, List<int> Cherries);

        // The feet are on the top of the platform piece and overlap it horizontally
        private static bool StandsOn(Vector2 position, Rectangle platform)
        {
            var body = BodyBounds(position);
            return Math.Abs(position.Y + body.Height - platform.Top) < 0.5f
                && body.Right > platform.Left && body.Left < platform.Right;
        }

        private static Rectangle BodyBounds(Vector2 position) => new Rectangle((int)position.X, (int)position.Y, 26, 28);

        // Lets the hero drop from the spawn point until it stands (null: it never lands)
        private static Vector2? Settle(World world, Vector2 spawn)
        {
            var body = new TestBody { Position = spawn };
            var physics = new PhysicsManager { WorldWidth = world.Width };
            for (int f = 0; f < MaxFrames; f++)
            {
                physics.Update(body, InputState.None, world.Blocks, TestWorld.Frame());
                if (physics.IsGrounded) return body.Position;
                if (body.Position.Y > world.Height) return null;
            }
            return null;
        }

        private static Outcome? Simulate(World world, List<IGameObject> blocks, Vector2 start, Move move)
        {
            var body = new TestBody { Position = start };
            var physics = new PhysicsManager { WorldWidth = world.Width };

            // One still frame first, so the physics knows the body stands (a jump needs the ground)
            physics.Update(body, InputState.None, blocks, TestWorld.Frame());
            if (!physics.IsGrounded) return null;

            bool jump = move.JumpHoldFrames > 0;
            bool touchedDoor = false;
            var cherries = new List<int>();

            for (int f = 0; f < MaxFrames; f++)
            {
                int dir = move.SteerFrame > 0 && f >= move.SteerFrame ? move.SteerDirection : move.Direction;
                var input = new InputState(dir, jump && f < move.JumpHoldFrames, jump && f == 0,
                    DownHeld: move.Drop && f == 0, DropPressed: move.Drop && f == 0);
                physics.Update(body, input, blocks, TestWorld.Frame());

                if (jump && f == 0 && !physics.JumpedThisUpdate) return null; // no room to jump (ceiling)

                var bounds = BodyBounds(body.Position);

                // A spring pad throws the hero up whenever it touches it and is not rising (same rule as Hero)
                if (physics.Velocity.Y >= 0 && world.Springs.Any(spring => spring.Intersects(bounds)))
                    physics.ApplySpringBounce();

                if (body.Position.Y > world.Height) return null;
                if (Math.Abs(body.Position.X - start.X) > Window - 2 * Level.TileSize) return null; // left the simulated blocks
                if (world.Spikes.Any(s => s.Intersects(bounds))) return null;

                if (world.Doors.Any(d => d.Overlaps(bounds))) touchedDoor = true;
                for (int c = 0; c < world.Cherries.Count; c++)
                    if (world.Cherries[c].Intersects(bounds) && !cherries.Contains(c)) cherries.Add(c);

                if (f >= 1 && physics.IsGrounded)
                    return new Outcome(body.Position, touchedDoor, cherries);
            }
            return null;
        }
    }
}
