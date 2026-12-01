using System;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureOptions CLASS - COMMAND LINE SETTINGS FOR CAPTURE MODE
    ///   PURPOSE:
    ///   Holds the parsed command line: <c>--capture &lt;outDir&gt; [--script &lt;name&gt;]</c>.
    ///   TryParse returns null when --capture is absent, so the normal game start is untouched.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only parses and carries the settings; running them is done elsewhere.
    ///   Immutable value object: the settings cannot change once the game started.
    /// </summary>
    public sealed class CaptureOptions
    {
        public const string DefaultScript = "tour";

        public string OutputDirectory { get; }
        public string ScriptName { get; }

        public CaptureOptions(string outputDirectory, string scriptName = DefaultScript)
        {
            OutputDirectory = outputDirectory;
            ScriptName = scriptName;
        }

        /// <returns>The options, or null when the game was not started in capture mode.</returns>
        public static CaptureOptions TryParse(string[] args)
        {
            string outDir = null;
            string script = DefaultScript;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--capture" && i + 1 < args.Length) outDir = args[++i];
                else if (args[i] == "--script" && i + 1 < args.Length) script = args[++i];
            }

            return outDir == null ? null : new CaptureOptions(outDir, script);
        }
    }
}
