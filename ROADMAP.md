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


## Iteration 2: Real-world filtering

Goal: scan only the places where you keep your own files, skip system clutter, and survive anything the file system throws at it.

- [ ] **T2.1** Add `KnownFolders` in Core that returns the default scan roots: Desktop, Documents, Pictures, Videos, Music (via `Environment.GetFolderPath`) plus Downloads (`UserProfile` + `Downloads`). Drop any folder that doesn't exist and de-duplicate paths.
- [ ] **T2.2** Change the CLI so that with no arguments it scans all known folders, and with `args[0]` it scans only that path. Update the T1.5 default accordingly.
- [ ] **T2.3** Introduce `ScanOptions` (a `record`) with `IncludeHidden` and `IncludeSystem`, both `false` by default. Pass it to `FileScanner.Scan` and map it to `EnumerationOptions.AttributesToSkip`.
- [ ] **T2.4** Skip reparse points (symlinks and junctions) so the scanner can't loop or wander outside the chosen roots, e.g. OneDrive placeholders or linked folders.
- [ ] **T2.5** Add an ignore list for folders that aren't "your files": `.git`, `node_modules`, `bin`, `obj`, `AppData`, `$RECYCLE.BIN`, `System Volume Information`. Keep it in one place so it's easy to extend.
- [ ] **T2.6** Handle access errors per file. Wrap the `FileInfo` reads in try/catch for `UnauthorizedAccessException`, `PathTooLongException`, `FileNotFoundException` (file deleted mid-scan) and `IOException`. Skip the file, never crash.
- [ ] **T2.7** Have the scanner return a `ScanResult` (entries plus a `SkippedCount` and a list of skipped paths with reasons). Print a one-line summary at the end: `Scanned N files, skipped M (see --verbose)`.
- [ ] **T2.8** Add xUnit tests using a temp directory: a hidden file is skipped, a system-attributed file is skipped, an ignored folder is skipped, `IncludeHidden = true` brings the hidden file back, and a missing root doesn't throw.
- [ ] **T2.9** Run it on your real machine, check the skip counts look sensible, update the README (default folders, new behavior), tick the roadmap and commit.

**Done when:** `dotnet run --project src/Shred.Cli` with no arguments lists files from all your known folders, with no hidden or system files, no `.git` or `node_modules` noise, and a summary line instead of a crash when something is inaccessible.

## Upcoming

- **Iteration 3:** sorting options (`--sort touch|size|type|created`, `--desc`, `--top N`)
- **Iteration 4:** safe deletion to the Recycle Bin (confirmation and `--dry-run`)
- **Iteration 5:** heuristic delete suggestions with reasons
- **Iteration 6:** GUI shell (WPF or Avalonia) on top of the same Core
- **Iteration 7:** download origin via Zone.Identifier
- **Iteration 8:** Build to the world phase