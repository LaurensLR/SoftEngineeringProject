using CherryCollector.Systems.Capture;

// "--capture [outDir] [--script <name>]" runs the scripted demo; "--script list" prints the names;
// otherwise the normal game starts
var capture = CaptureOptions.TryParse(args);
if (capture != null) return CaptureRunner.Run(capture);

using var game = new CherryCollector.Game1();
game.Run();
return 0;
