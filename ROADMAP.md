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
- [x] **T1.2** Write `IFileScanner` and `FileScanner.Scan(string root)` returning `IEnumerable<FileEntry>`, using `Directory.EnumerateFiles` with `EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }`.
- [x] **T1.3** Write a pure function `GroupByFolder(entries)` that groups by `ParentFolder` and sorts files in each group by `LastTouchUtc` descending.
- [x] **T1.4** Write the console renderer in Cli: for each folder print a header with the file count, then one line per file with date, size and name.
- [x] **T1.5** Accept the root path as `args[0]`, defaulting to the Downloads folder (`UserProfile` + `Downloads`).
- [x] **T1.6** Add 2-3 xUnit tests for grouping and sorting using a temp directory.
- [x] **T1.7** Run it on the real Downloads folder, fix whatever breaks, update the README, and commit.

**Done when:** `dotnet run --project src/Shred.Cli -- "C:\Users\you\Downloads"` prints each folder with its files, newest first.


## Iteration 2: Real-world filtering

Goal: scan only the places where you keep your own files, skip system clutter, and survive anything the file system throws at it.

- [x] **T2.1** Add `KnownFolders` in Core that returns the default scan roots: Desktop, Documents, Pictures, Videos, Music (via `Environment.GetFolderPath`) plus Downloads (`UserProfile` + `Downloads`). Drop any folder that doesn't exist and de-duplicate paths.
- [x] **T2.2** Change the CLI so that with no arguments it scans all known folders, and with `args[0]` it scans only that path. Update the T1.5 default accordingly.
- [x] **T2.3** Introduce `ScanOptions` (a `record`) with `IncludeHidden` and `IncludeSystem`, both `false` by default. Pass it to `FileScanner.Scan` and map it to `EnumerationOptions.AttributesToSkip`.
- [x] **T2.4** Skip reparse points (symlinks and junctions) so the scanner can't loop or wander outside the chosen roots, e.g. OneDrive placeholders or linked folders.
- [x] **T2.5** Add an ignore list for folders that aren't "your files": `.git`, `node_modules`, `bin`, `obj`, `AppData`, `$RECYCLE.BIN`, `System Volume Information`. Keep it in one place so it's easy to extend.
- [x] **T2.6** Handle access errors per file. Wrap the `FileInfo` reads in try/catch for `UnauthorizedAccessException`, `PathTooLongException`, `FileNotFoundException` (file deleted mid-scan) and `IOException`. Skip the file, never crash.
- [x] **T2.7** Have the scanner return a `ScanResult` (entries plus a `SkippedCount` and a list of skipped paths with reasons). Print a one-line summary at the end: `Scanned N files, skipped M (see --verbose)`.
- [x] **T2.8** Add xUnit tests using a temp directory: a hidden file is skipped, a system-attributed file is skipped, an ignored folder is skipped, `IncludeHidden = true` brings the hidden file back, and a missing root doesn't throw.
- [x] **T2.9** Run it on your real machine, check the skip counts look sensible, update the README (default folders, new behavior), tick the roadmap and commit.

**Done when:** `dotnet run --project src/Shred.Cli` with no arguments lists files from all your known folders, with no hidden or system files, no `.git` or `node_modules` noise, and a summary line instead of a crash when something is inaccessible.

## Iteration 3: Sorting options

Goal: choose how files are ordered and how many are shown, with `--sort touch|size|type|created`, `--desc` and `--top N`.

- [x] **T3.1** Decide the defaults and write them in the README: with no flags, keep Iteration 1 behavior (`touch`, newest first); with an explicit `--sort`, sort ascending unless `--desc` is passed.
- [ ] **T3.2** In Core, add `enum SortKey { Touch, Size, Type, Created }` and `record SortOptions(SortKey Key, bool Descending, int? Top)`. Make sure `FileEntry` has `SizeBytes`, `Extension` and `CreatedUtc`; add any that T1.1 left out.
- [ ] **T3.3** Write a pure function `Sort(IEnumerable<FileEntry>, SortOptions)` with one key selector per `SortKey`. `type` sorts by extension (case-insensitive) then name, `--desc` flips the direction, and a final tie-breaker on full path keeps the output stable between runs.
- [ ] **T3.4** Apply `Top` after sorting and before grouping, so `--sort size --desc --top 20` means the 20 largest files overall. Then group the survivors by folder.
- [ ] **T3.5** Update `GroupByFolder` to keep the order given by `Sort` inside each folder instead of hardcoding `LastTouchUtc` descending. Order the folder groups by the position of each folder's best file in the global sorted list.
- [ ] **T3.6** Add argument parsing in Cli for `--sort <key>`, `--desc` and `--top <N>` next to `--verbose`. The root path is the first non-flag argument, so the T2.2 behavior still works. Reject an unknown key, a missing value, or an N that isn't a positive integer with a one-line usage message and a non-zero exit code.
- [ ] **T3.7** Update the renderer: print a header like `Sorted by size (desc), showing top 20 of 3,412 files`, and show size in human-readable units (KB/MB/GB).
- [ ] **T3.8** Add xUnit tests for `Sort` with an in-memory `FileEntry` list: each key in both directions, a tie resolved by path, `Top` larger than the file count, an empty list, and `Top` applied before grouping.
- [ ] **T3.9** Add tests for argument parsing: valid combinations, an unknown key, `--top 0` and `--top abc`.
- [ ] **T3.10** Run it on your real folders with each sort key, compare a few results against Explorer, update the README (new flags and examples), tick the roadmap and commit.

**Done when:** `dotnet run --project src/Shred.Cli -- --sort size --desc --top 20` prints the 20 largest files across your known folders, grouped by folder, with a header showing what was applied, and bad flags give a clear message instead of a crash.


## Upcoming

- **Iteration 4:** safe deletion to the Recycle Bin (confirmation and `--dry-run`)
- **Iteration 5:** heuristic delete suggestions with reasons
- **Iteration 6:** GUI shell (WPF or Avalonia) on top of the same Core
- **Iteration 7:** download origin via Zone.Identifier
- **Iteration 8:** Build to the world phase