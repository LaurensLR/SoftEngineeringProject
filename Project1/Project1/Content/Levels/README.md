# Level files

Every level is a text file `levelN.txt` in this folder (`level1.txt`, `level2.txt`, ... `level10.txt`). The game
loads them in number order, so adding `level4.txt` adds a level with no code change. The files are copied next to
the game when it is built (they do not go through the MonoGame content pipeline).

- One character is one 16x16 pixel tile. The top-left character is tile (0, 0).
- The level is as wide as its longest row and as high as its number of rows. Shorter rows are simply empty on the
  right, so rows may have different lengths. The camera scrolls when the level is bigger than the 800x480 screen.
- A line that starts with `;` is a comment and is skipped. Empty lines at the end of the file are ignored.
- Every level needs exactly one `P`, and at least one `D` (the door).

| Char | Meaning |
|---|---|
| `.` | empty |
| `#` | solid block |
| `^` | spike |
| `C` | cherry |
| `D` | door (opens when all cherries are collected, 32x48 pixels) |
| `S` | snail (walks on the ground) |
| `B` | bat (flies) |
| `P` | hero spawn point (creates no object) |
| `-` | one-way platform: jump up through it, land on top, press Down to drop through (a 16x6 plank at the top of its tile) |
| `=` | moving platform, horizontal: starts here, moves 6 tiles to the right and back |
| `\|` | moving platform, vertical: starts here (the lowest point), moves 6 tiles up and back |
| `F` | checkpoint flag (16x32 pole on the tile): the last flag touched is where the hero restarts after a fall |
| `H` | extra life (heart): +1 life up to the maximum; not taken at full lives |
| `%` | crumbling block: solid, shakes 0.5 s after the hero stands on it, falls away, is back after 3 s |
| `J` | spring pad (16x10 on the floor of its tile): a big bounce |
| `G` | frog: sits on the floor; every 1.8 s, when the hero is within 10 tiles sideways and 6 up or down, it crouches and jumps one arc (about 59 px high and long) towards the hero. Can be stomped |
| `T` | turret: fires a slow shot every 2.5 s while the hero is within 30 tiles sideways. It faces away from the wall it stands against: a block on its left side means it fires right; a block on its right, no wall or walls on both sides means it fires left. Can be stomped; a shot costs a life and stops at solid blocks (or after 20 tiles) |
| `*` | golden cherry: optional, not needed for the door, counted per level and shown on the win screen |

### Platform notes

- Each `=` or `|` is its own 16 pixel piece. Pieces start together and move at the same speed, so write `====`
  for a wide platform. The path (6 tiles right for `=`, 6 tiles up for `|`) must be free of blocks: a platform
  does not push the hero and does not stop at walls (a wall stops the hero, the platform slides away under it). Both kinds are one-way.
- Put `-` and `%` where the hero stands on them, with free space above. A `J` goes on the row above the floor;
  the hero bounces on touching it, also when it walks into it.
- A flag goes on the row just above the floor it stands on (like `P`): the hero restarts with its feet on the bottom of that tile.
- A frog needs a floor of 2 or more tiles and room for a 4 tile high jump. A turret goes on the row above its floor. For a turret that fires right in the open, put a `#` next to its left side. Shots fly straight at the height of the turret, so a one tile high block in front of the hero is cover.
- Snails ignore `-`, `=` and `|` (not solid for them) and walk on `%` until it falls away.
- The reachability test (`CherryCollector.Tests/LevelReachability.cs`, run for every `levelN.txt`) understands all
  of these: it stands on `-` and `%`, jumps up through `-`, has a "press Down" move, bounces on `J`, treats `F`
  and `H` as non-solid, ignores enemies (`S`, `B`, `G`, `T`) and their shots, and treats a moving platform as standing still at its start and at its far end, plus a
  ride between the two. It also checks `*`, but the door never needs it.

Unknown characters are ignored. A new character is added by registering it in `DefaultObjects`
(`Levels/DefaultObjects.cs`).
