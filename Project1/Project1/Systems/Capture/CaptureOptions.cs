using System;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureOptions CLASS - COMMAND LINE SETTINGS FOR CAPTURE MODE
    ///   PURPOSE:
    ///   Holds the parsed command line: <c>--capture [outDir] [--script &lt;name&gt;]</c>, or
    ///   <c>--script list</c> / <c>--list-scripts</c> to print the available script names.
    ///   TryParse returns null when neither is present, so the normal game start is untouched.
    ///   A left-out value never swallows the next option: <c>--capture</c> alone writes to
    ///   DefaultDirectory and <c>--script</c> alone prints the names.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only parses and carries the settings; running them is done elsewhere.
    ///   Immutable value object: the settings cannot change once the game started.
    /// </summary>
    public sealed class CaptureOptions
    {
        public const string DefaultDirectory = "captures";
        public const string DefaultScript = "tour";
        public const string ListName = "list";

        public string OutputDirectory { get; }
        public string ScriptName { get; }

        /// <summary>True when only the script names were asked for (nothing is run or captured).</summary>
        public bool ListScripts { get; private init; }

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
            bool list = false;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--capture") outDir = NextValue(args, ref i) ?? DefaultDirectory;
                else if (args[i] == "--script") script = NextValue(args, ref i) ?? ListName;
                else if (args[i] == "--list-scripts") list = true;
            }

            list |= script == ListName;
            if (list) return new CaptureOptions(outDir, script) { ListScripts = true };
            return outDir == null ? null : new CaptureOptions(outDir, script);
        }

        // The value behind an option, or null when it is missing (end of the line, or the next option)
        private static string NextValue(string[] args, ref int index)
        {
            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal)) return null;
            return args[++index];
        }
    }
}
