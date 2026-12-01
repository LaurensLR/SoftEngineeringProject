yes

## Verifying the game without playing it

Run these from the solution folder (the one with `Project1.sln`).

Unit tests (physics, hero, levels, snail; no window needed):

    dotnet test

Capture mode: the game starts windowed at 800x480, plays a scripted demo and
exits by itself, saving numbered PNG screenshots (menu, level 1, pause, level 2,
level 3, game over, win):

    dotnet run --project Project1\CherryCollector.csproj -- --capture captures

Optional `--script <name>` picks another demo (default and only one: `tour`).
Exit code 0 means the demo finished; on an exception the exit code is 1 and the
error is written to `captures\error.txt`. `.\capture.ps1 [outDir]` does the same
run from PowerShell. Without `--capture` the game starts normally (fullscreen).
