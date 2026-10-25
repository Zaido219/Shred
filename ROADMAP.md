# Shred Roadmap

Agile plan: build a thin end-to-end slice first, then widen it each iteration.
Every iteration ends with something runnable.

## Iteration 0: Skeleton

- [x] **T0.1** Create the solution `Shred` with `Shred.Core` (class library), `Shred.Cli` (console app) and `Shred.Core.Tests` (xUnit). Add all to the solution and add project references (Cli → Core, Tests → Core).
- [x] **T0.2** Add a .NET `.gitignore` (`dotnet new gitignore`), then commit.
- [x] **T0.3** Create `README.md` (what it is, how to run) and `NEXT.md`.

## Iteration 1: Walking skeleton (first build)

Goal: the console prints files grouped by folder, sorted by date.

- [x] **T1.1** Define `FileEntry` (a `record`) in Core with the planned fields, computing `LastTouchUtc`.
- [ ] **T1.2** Write `IFileScanner` and `FileScanner.Scan(string root)` returning `IEnumerable<FileEntry>`, using `Directory.EnumerateFiles` with `EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }`.
- [ ] **T1.3** Write a pure function `GroupByFolder(entries)` that groups by `ParentFolder` and sorts files in each group by `LastTouchUtc` descending.
- [ ] **T1.4** Write the console renderer in Cli: for each folder print a header with the file count, then one line per file with date, size and name.
- [ ] **T1.5** Accept the root path as `args[0]`, defaulting to the Downloads folder (`UserProfile` + `Downloads`).
- [ ] **T1.6** Add 2-3 xUnit tests for grouping and sorting using a temp directory.
- [ ] **T1.7** Run it on the real Downloads folder, fix whatever breaks, update the README, and commit.

**Done when:** `dotnet run --project src/Shred.Cli -- "C:\Users\you\Downloads"` prints each folder with its files, newest first.

## Upcoming

- **Iteration 2:** real-world filtering (known folders only, skip System/Hidden, handle access errors)
- **Iteration 3:** sorting options (`--sort touch|size|type|created`, `--desc`, `--top N`)
- **Iteration 4:** safe deletion to the Recycle Bin (confirmation and `--dry-run`)
- **Iteration 5:** heuristic delete suggestions with reasons
- **Iteration 6:** GUI shell (WPF or Avalonia) on top of the same Core
- **Iteration 7:** download origin via Zone.Identifier