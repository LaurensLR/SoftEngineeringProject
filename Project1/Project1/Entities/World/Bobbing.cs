using System;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///   Bobbing CLASS - THE UP AND DOWN OF A FLOATING ITEM
    ///   PURPOSE:
    ///   One sine wave shared by every item that floats (cherry, golden cherry, heart).
    ///   Only where the item is DRAWN moves; Bounds, and so collisions, stay put.
    ///   The x position shifts the phase, so a row of items does not bob in lockstep.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only the maths of the bob.
    ///   [D] A pure function: no game state, easy to test.
    /// </summary>
    public static class Bobbing
    {
        private const float Amplitude = 2f;   // pixels up and down
        private const float Speed = 4f;       // radians per second

        /// <summary>The vertical draw offset in whole pixels, between -2 and +2.</summary>
        public static float Offset(float seconds, float x)
        {
            return (float)Math.Round(Math.Sin(seconds * Speed + x * 0.05f) * Amplitude);
        }
    }
}
