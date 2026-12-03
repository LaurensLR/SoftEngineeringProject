using System;
using System.IO;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureRunner CLASS - ENTRY POINT OF CAPTURE MODE
    ///   PURPOSE:
    ///   Starts the game in capture mode and turns the outcome into a process exit code:
    ///   0 when the demo finished, 1 when anything threw. The exception text is written
    ///   to error.txt in the output directory so a tool can read what went wrong, and its
    ///   message to the console. Asked for the script names, it only prints those.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only start-up and error reporting; Program.cs stays a few lines long.
    /// </summary>
    public static class CaptureRunner
    {
        public static int Run(CaptureOptions options)
        {
            if (options.ListScripts)
            {
                foreach (string name in CaptureScripts.Names(CaptureScripts.CountLevels())) CaptureConsole.WriteLine(name);
                return 0;
            }

            try
            {
                using var game = new Game1(options);
                game.Run();
                return 0;
            }
            catch (Exception ex)
            {
                CaptureConsole.WriteLine(ex.Message);
                try
                {
                    Directory.CreateDirectory(options.OutputDirectory);
                    File.WriteAllText(Path.Combine(options.OutputDirectory, "error.txt"), ex.ToString());
                }
                catch (Exception)
                {
                    // Nothing more can be done; the exit code still tells the caller it failed
                }
                return 1;
            }
        }
    }
}
