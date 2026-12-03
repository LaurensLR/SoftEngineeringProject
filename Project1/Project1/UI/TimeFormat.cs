using System;
using System.Globalization;

namespace CherryCollector.UI
{
    /// <summary>
    ///   TimeFormat CLASS - SECONDS AS TEXT
    ///   PURPOSE:
    ///   One format for every time on screen (HUD timer, win table, level select): "m:ss.t",
    ///   for example 75.34 seconds is "1:15.3". The tenth is cut off, not rounded, so the
    ///   timer never shows a time the player has not reached yet.
    /// </summary>
    public static class TimeFormat
    {
        /// <summary>Shown where there is no time yet.</summary>
        public const string None = "--";

        public static string Format(float seconds)
        {
            int tenths = (int)(Math.Max(0f, seconds) * 10f);
            int minutes = tenths / 600;
            int rest = tenths % 600;
            return string.Create(CultureInfo.InvariantCulture, $"{minutes}:{rest / 10:00}.{rest % 10}");
        }

        /// <summary>The time, or "--" when there is none.</summary>
        public static string FormatOrNone(float? seconds) => seconds.HasValue ? Format(seconds.Value) : None;
    }
}
