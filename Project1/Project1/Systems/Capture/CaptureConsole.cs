using System;
using System.IO;
using System.Runtime.InteropServices;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureConsole CLASS - TEXT OUTPUT FOR THE COMMAND LINE
    ///   PURPOSE:
    ///   The game is a window program (WinExe), so Windows gives it no console and
    ///   Console.WriteLine shows nothing in a terminal. This class joins the terminal that
    ///   started the game first. Output that is redirected to a file or pipe is left alone.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only knows how to reach the terminal, not what is printed.
    /// </summary>
    public static class CaptureConsole
    {
        private const int ParentProcess = -1;

        public static void WriteLine(string text)
        {
            // Stream.Null means there is no usable output yet
            if (OperatingSystem.IsWindows() && Console.OpenStandardOutput() == Stream.Null) AttachConsole(ParentProcess);
            Console.WriteLine(text);
        }

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);
    }
}
