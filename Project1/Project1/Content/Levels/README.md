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

Unknown characters are ignored. A new character is added by registering it in `DefaultObjects`
(`Levels/DefaultObjects.cs`).
