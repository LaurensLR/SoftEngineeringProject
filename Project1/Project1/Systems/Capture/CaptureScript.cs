using CherryCollector.Systems.Input;
using CherryCollector.Systems.Save;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureScript CLASS - A FRAME-INDEXED DEMO TIMELINE
    ///   PURPOSE:
    ///   Describes one automated demo: which actions run on which frame (switch state,
    ///   load a level), which frames get a screenshot, and the scripted player input.
    ///   Frame numbers count Update calls (60 per second in capture mode).
    ///   DESIGN PATTERNS APPLIED:
    ///   [BUILDER - fluent] Do/Shot/Input calls build up the script.
    ///   [COMMAND] Each action is an Action&lt;Game1&gt; that the director runs when its frame comes.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only data: it never runs anything itself (CaptureDirector does).
    ///   [O] A new demo is a new script in CaptureScripts, no director change.
    /// </summary>
    public sealed class CaptureScript
    {
        private readonly List<(int Frame, Action<Game1> Action)> _actions = new();
        private readonly List<(int Frame, string Name)> _shots = new();

        public string Name { get; }
        public ScriptedInputReader Input { get; } = new ScriptedInputReader();

        /// <summary>The save the game runs on: in memory, so a capture never writes the real save file.</summary>
        public ISaveStore SaveStore { get; set; } = new InMemorySaveStore();

        /// <summary>The game exits after this frame has been drawn.</summary>
        public int EndFrame { get; set; }

        public CaptureScript(string name)
        {
            Name = name;
        }

        public IEnumerable<(int Frame, Action<Game1> Action)> Actions => _actions;

        /// <summary>Screenshots in frame order; the position in this list is the NN of the file name.</summary>
        public IReadOnlyList<(int Frame, string Name)> Shots => _shots.OrderBy(s => s.Frame).ToList();

        /// <summary>Runs <paramref name="action"/> at the start of the given frame.</summary>
        public CaptureScript Do(int frame, Action<Game1> action)
        {
            _actions.Add((frame, action));
            return this;
        }

        /// <summary>Saves the picture of the given frame as NN_name.png.</summary>
        public CaptureScript Shot(int frame, string name)
        {
            _shots.Add((frame, name));
            return this;
        }
    }
}
