# Sudoku Sensei

**Sudoku that explains each step a human would take.** Ask for a hint and the sensei shows you the
next move a person could make, where to look, and why it is true, in plain words. Brushed in ink
on rice paper.

**[Download for Windows (zip)](https://github.com/glenwrhodes/SudokuSensei/releases/latest/download/SudokuSensei-windows.zip)**

![Sudoku Sensei explaining a pointing pair: box 5 and column 6 washed in ink, the two cells lit, and the crossed-out 5 struck through in red](docs/screenshot.png)

## What it does

- **Hints that teach.** Each hint is the simplest step available, written out like a person would
  say it: *"Box 2 still needs a 6, and there is only one place left for it: row 1, column 6. The 6s
  in rows 2 and 3, and in columns 4 and 5, rule out every other empty cell in the box."* The board
  shows where to look: a wash over the row, column or box, an ensō round the cell, red strokes
  through the pencil marks it removes.
- **Mistakes are caught first.** If one of your digits is wrong, the sensei says so before anything
  else, because every step after it would be built on the mistake.
- **Puzzles it can explain, at the grade you ask for.** Every puzzle has exactly one solution, and
  the sensei has solved it itself, using only the techniques below, before you see it. A puzzle it
  cannot finish is thrown away. Easy, Medium and Hard are graded by the hardest technique needed.
- **Pencil marks kept for you.** Every empty cell shows the digits still possible there, and they
  update as digits go in.

## Running it

1. [Download the zip](https://github.com/glenwrhodes/SudokuSensei/releases/latest/download/SudokuSensei-windows.zip)
   and unzip it anywhere.
2. Run `SudokuSensei.exe`.

It is a single exe for 64-bit Windows with nothing to install: the .NET runtime is inside it.
The exe is not code-signed, so the first time Windows may say "Windows protected your PC". Choose
**More info**, then **Run anyway**.

## Controls

| To | Do this |
| --- | --- |
| Start a puzzle | **New Easy**, **New Medium** or **New Hard** |
| Pick a cell | Click it, or move with the arrow keys |
| Write a digit | Type **1** to **9** |
| Erase a digit | **0**, **Delete** or **Backspace** |
| Get a hint | Press **Hint** to see the next step; press it again to carry it out |

A digit that clashes with another in its row, column or box turns red straight away. A wrong digit
that clashes with nothing stays quiet until you ask for a hint; then the sensei points it out, and
a second press of **Hint** erases it. Typing while a hint is showing puts that hint aside.

## Techniques it knows

The sensei always takes the easiest step it can find, trying these in order:

| Technique | What it spots | Grade |
| --- | --- | --- |
| Naked single | A cell with only one digit left | Easy |
| Hidden single | A digit with only one place left in a row, column or box | Easy |
| Naked pair | Two cells in a row, column or box that can only be the same two digits, so no other cell there can be either | Medium |
| Pointing pair (or triple) | Inside a box, a digit that can only go in one row or column, so it can't go anywhere else in that row or column | Hard |

Some puzzles need more than this (chains and the like). The sensei doesn't hand those out.

## Video modes

Sudoku Sensei can film itself: it renders its own frames to PNG files offscreen, without opening a
window or capturing the screen.

```
SudokuSensei.exe --frames <folder> --script <name> [--seed <n>] [--width <px>] [--height <px>]
```

Scripts: `still`, `solve` (brute-force backtracking), `generate` (a full grid emptied into a
puzzle), `singles`, `hints`, `stuck` (singles running out, then the next technique), `grade`
(candidate puzzles stamped Easy, Medium, Hard or Rejected) and `play` (the app being used, mistake
and all). Frames are 1920×1080 at 30 fps unless you say otherwise.

`SudokuSensei.exe --check` starts the app without a window, plays one hint offscreen, renders a
frame, and exits with 0 if all of that worked.

## Building from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows.

```
dotnet build SudokuSensei.sln
dotnet test SudokuSensei.sln
./tools/package.ps1            # out/SudokuSensei-windows.zip, self-contained
./tools/verify-package.ps1     # unzips it into an empty folder and runs --check from there
```

The code is in three parts: `src/SudokuSensei.Core` (the grid, the backtracking solver, the
generator, the human techniques and the game, with no UI), `src/SudokuSensei.App` (the WPF app,
its ink rendering and the video scripts) and `tests/SudokuSensei.Tests`. Every push to `main`
builds and tests on GitHub Actions, checks the packed zip runs from a clean folder, and publishes
it as the latest release.

---

© 2026 Tiny Moosh Games Inc.
