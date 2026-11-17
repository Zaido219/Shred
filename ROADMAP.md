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
- [x] **T3.2** In Core, add `enum SortKey { Touch, Size, Type, Created }` and `record SortOptions(SortKey Key, bool Descending, int? Top)`. Make sure `FileEntry` has `SizeBytes`, `Extension` and `CreatedUtc`; add any that T1.1 left out.
- [x] **T3.3** Write a pure function `Sort(IEnumerable<FileEntry>, SortOptions)` with one key selector per `SortKey`. `type` sorts by extension (case-insensitive) then name, `--desc` flips the direction, and a final tie-breaker on full path keeps the output stable between runs.
- [x] **T3.4** Apply `Top` after sorting and before grouping, so `--sort size --desc --top 20` means the 20 largest files overall. Then group the survivors by folder.
- [x] **T3.5** Update `GroupByFolder` to keep the order given by `Sort` inside each folder instead of hardcoding `LastTouchUtc` descending. Order the folder groups by the position of each folder's best file in the global sorted list.
- [x] **T3.6** Add argument parsing in Cli for `--sort <key>`, `--desc` and `--top <N>` next to `--verbose`. The root path is the first non-flag argument, so the T2.2 behavior still works. Reject an unknown key, a missing value, or an N that isn't a positive integer with a one-line usage message and a non-zero exit code.
- [x] **T3.7** Update the renderer: print a header like `Sorted by size (desc), showing top 20 of 3,412 files`, and show size in human-readable units (KB/MB/GB).
- [x] **T3.8** Add xUnit tests for `Sort` with an in-memory `FileEntry` list: each key in both directions, a tie resolved by path, `Top` larger than the file count, an empty list, and `Top` applied before grouping.
- [x] **T3.9** Add tests for argument parsing: valid combinations, an unknown key, `--top 0` and `--top abc`.
- [x] **T3.10** Run it on your real folders with each sort key, compare a few results against Explorer, update the README (new flags and examples), tick the roadmap and commit.

**Done when:** `dotnet run --project src/Shred.Cli -- --sort size --desc --top 20` prints the 20 largest files across your known folders, grouped by folder, with a header showing what was applied, and bad flags give a clear message instead of a crash.


## Iteration 4: Safe deletion

Goal: let users select scanned files, review the selection, and send confirmed files to the Recycle Bin—with `--dry-run` available to preview the operation.

- [x] **T4.1** Define the deletion flow: select files from the current scan results using a numbered list; handle empty selections, invalid numbers and cancellation without deleting anything.
- [x] **T4.2** In Core, add a deletion service and result type that report which files were sent to the Recycle Bin and which failed. Keep prompts and rendering in Cli.
- [x] **T4.3** Implement sending files to the Windows Recycle Bin. Never fall back to permanent deletion; report failures such as a file disappearing or becoming inaccessible.
- [x] **T4.4** Add CLI options for deletion mode and `--dry-run`. Reject invalid or incompatible options with a one-line usage message and a non-zero exit code.
- [ ] **T4.5** Before deleting, display the selected files and ask for confirmation. Delete only after explicit confirmation; cancellation must leave all files untouched.
- [ ] **T4.6** Make --dry-run list the selected files and require explicit confirmation before reporting a mock deletion. Never invoke the deletion service or modify files.
- [ ] **T4.7** Add tests with a fake deletion service: verify only selected files are passed for deletion, cancellation does nothing, dry-run never calls the service, and one file's failure does not stop the rest.
- [ ] **T4.8** Add CLI tests for the new options, invalid selections, confirmation and cancellation.
- [ ] **T4.9** Update the README with the deletion workflow and examples. Test with disposable files in a temporary folder: verify they appear in the Recycle Bin and can be restored, and verify dry-run leaves them untouched.

**Done when:** users can select files from the scan results, review and confirm the selection, and send those files to the Recycle Bin. Without confirmation—or with `--dry-run`—no files are changed.


## Upcoming

- **Iteration 5:** heuristic delete suggestions with reasons
- **Iteration 6:** GUI shell (WPF or Avalonia) on top of the same Core
- **Iteration 7:** Build to the world phase
- **Iteration 8:** download origin via Zone.Identifier