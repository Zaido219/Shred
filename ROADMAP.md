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
- [x] **T4.5** Before deleting, display the selected files and ask for confirmation. Delete only after explicit confirmation; cancellation must leave all files untouched.
- [x] **T4.6** Make --dry-run list the selected files and require explicit confirmation before reporting a mock deletion. Never invoke the deletion service or modify files.
- [x] **T4.7** Add tests with a fake deletion service: verify only selected files are passed for deletion, cancellation does nothing, dry-run never calls the service, and one file's failure does not stop the rest.
- [x] **T4.8** Add CLI tests for the new options, invalid selections, confirmation and cancellation.
- [x] **T4.9** Update the README with the deletion workflow and examples. Test with disposable files in a temporary folder: verify they appear in the Recycle Bin and can be restored, and verify dry-run leaves them untouched.

**Done when:** users can select files from the scan results, review and confirm the selection, and send those files to the Recycle Bin. Without confirmation—or with `--dry-run`—no files are changed.

## Iteration 5: Delete suggestions

Goal: Shred proposes files that are probably safe to remove and says why for each one. Suggestions only feed the existing deletion flow, so nothing is deleted without the Iteration 4 review and confirmation.

- **Step 1: Define the rules**
  - [x] **T5.1** Write the rules in the README before coding: each rule, its weight and default threshold, and how a total score maps to `Low`/`Medium`/`High` confidence. Define the two tiers: **Established** (older than 30 days) and **Recent** (added within 30 days, measured with `CreatedUtc`, since downloads often keep an old modified date). Safety principles: suggest only, every suggestion has at least one human-readable reason, and nothing is deleted without review and confirmation. First rules: stale, large, installer leftover, temp or partial, zero-byte, copy-named, exact duplicate.
  - [x] **T5.2** In Core, add the types: `Reason` (rule id, text, weight), `Confidence`, `Tier`, `Suggestion` (the `FileEntry`, its reasons, total score, confidence, tier) and `SuggestionOptions` (stale days, large-file size, recent window days, minimum confidence). Pass "now" in through `TimeProvider` so tests can use a fixed clock.

- **Step 2: Scan with the existing scanner**
  - [x] **T5.3** Reuse the existing scanner as the single source of files. Define `IDeletionRule` (a file in, zero or one `Reason` out) and keep the full rule list in one place so it's easy to extend.

- **Step 3: Split files by age**
  - [x] **T5.4** Split the scan results into Established and Recent using the recent window. Each tier gets its own rule set: Established files get every rule, and Recent files get only the one-time-use rules (installer, temp, zero-byte, copy-named, duplicate). Age and size rules never apply to Recent files.

- **Step 4: Filter each tier by heuristics**
  - [x] **T5.5** Implement the age and size rules: `StaleRule` (not touched in 180+ days) and `LargeFileRule` (over 1 GiB).
  - [] **T5.6** Implement the name and extension rules: `InstallerRule`, `TempFileRule`, `ZeroByteRule` and `CopyNameRule`, with the patterns for each kept in one list.
  - [x] **T5.7** Implement `DuplicateRule` as a set-level rule. Group by size first and hash only groups of 2+ files. Keep one file per group (the oldest) and suggest the rest, with a reason that names the file being kept. A hash failure skips that file, never the scan.
  - [x] **T5.8** Write `SuggestionEngine.Suggest(entries, options)`: apply each tier's rules, drop files with no reasons, add up the weights, map the score to a confidence and filter by the minimum confidence.

- **Step 5: Order and present, Established first**
  - [x] **T5.9** Order the result with Established first, then Recent, highest score first within each tier, and path as the final tie-breaker so output is stable.
  - [x] **T5.10** Add the CLI options `--suggest` and `--min-confidence low|medium|high` (default `medium`). Decide how they combine with `--sort` and `--top`, and reject invalid or incompatible values with a one-line usage message and a non-zero exit code.
  - [x] **T5.11** Update the renderer to show Established and Recent as two labelled sections. Each suggestion prints its number, confidence, size and name with its reasons indented underneath. Print a header such as `12 suggestions (9 established, 3 recent), ~1.8 GB reclaimable`, and a clear message when there are none.

- **Step 6: Act on the listed files**
  - [x] **T5.12** Connect the suggestion list to the T4 deletion flow. The user selects from it using the existing review, explicit confirmation, `--dry-run` and Recycle Bin behavior. No new deletion path.

- **Step 7: Verify**
  - [x] **T5.13** Add xUnit tests with a fixed clock:
    - Each rule: a match, a near-miss on each side of every threshold, and a non-match.
    - Engine: weights add up, Recent files skip age and size rules, no-reason files are excluded, Recent always sorts after Established, and output order is stable.
    - Duplicates (temp directory): exactly one file is kept, and a same-size but different-content pair is not flagged.
  - [x] **T5.14** Add CLI tests: `--suggest` at each confidence level, invalid `--min-confidence`, incompatible flag combinations, and a suggestion selected, confirmed, cancelled and run under `--dry-run` with the fake deletion service.
  - [x] **T5.15** Run it on your real folders and review every suggestion for false positives, especially copy-named and duplicate files in the Recent tier. Tune the thresholds and weights, and note any rule that is too noisy or too timid in `NEXT.md`.

- **Step 8: Update the README**
  - [x] **T5.16** Bring the README up to date with the current state of the whole system, as it is outdated after Iterations 2 to 5. Cover what Shred is, how to build, run and test it, the default scan folders, hidden/system, reparse-point and ignore-list behavior, all CLI flags (`--sort`, `--desc`, `--top`, `--verbose`, deletion mode, `--dry-run`, `--suggest`, `--min-confidence`) with examples, the rules table with default thresholds, the safety guarantees (Recycle Bin only, explicit confirmation, no auto-delete), the project structure (Core, Cli, Core.Tests) and known limitations. Tick the roadmap and commit.

**Done when:** `dotnet run --project src/Shred.Cli -- --suggest` lists files that are probably safe to remove, each with its confidence and plain-language reasons. Established files come first, and recently added one-time-use files appear in their own section at the end. You can select from that list and send files to the Recycle Bin through the same confirm and `--dry-run` flow, and the README matches how the program actually behaves.

## Iteration 6: GUI shell (WPF)

Goal: a Windows window that does what the CLI does (scan, sort, suggest, select, delete to the Recycle Bin), built as View → ViewModel → Core. Core stays UI-free, and the ViewModel project never references WPF.

- **Step 1: Set up the three layers**
  - [x] **T6.1** Decide WPF and write a short note in the README on why (Windows-only for now, Avalonia possible later because the ViewModels are framework-neutral).
  - [x] **T6.2** Create `Shred.App` (class library, plain `net10.0`, NOT `-windows`) for ViewModels. Reference Core. Add to the solution.
  - [x] **T6.3** Create `Shred.Wpf` (WPF app) for Views only. Reference `Shred.App`. Add to the solution.
  - [x] **T6.4** Create `Shred.App.Tests` (xUnit) referencing `Shred.App`.
  - [x] **T6.5** Add `CommunityToolkit.Mvvm` to `Shred.App`.
  - [x] **T6.6** Hello-binding: a `MainViewModel` with one text property, bound to a `TextBlock` in `MainWindow`. Set the DataContext in the Wpf project. Run it and confirm the text appears, then change it from the ViewModel and watch the UI update.
  - [x] **T6.7** Commit.

- **Step 2: Spike the grouped list (highest risk, time-boxed to one evening)**
  - [x] **T6.8** In `MainViewModel`, generate about 5,000 fake rows across about 200 folders. No Core and no real scan yet.
  - [x] **T6.9** Show them as a flat list (`ListView` bound to a collection). Check scrolling.
  - [x] **T6.10** Add grouping by folder with a group header showing the file count.
  - [x] **T6.11** Check that virtualization still works while grouped. Scroll with 5,000 rows and watch for lag.
  - [x] **T6.12** Write the result in `NEXT.md`: grouped list OK, or fall back to a flat list with header rows. Delete the fake data afterwards.

- **Step 3: Read-only scan**
  - [x] **T6.13** Find which steps the CLI does between "args" and "print" (scan, sort, top, group, suggest). Move any that aren't console I/O into a shared service in Core or `Shred.App`, and have the CLI call it too. All existing CLI tests must still pass.
  - [x] **T6.14** Add `FileRowViewModel` (name, folder, display size, display date). It's display-ready, so XAML does no formatting.
  - [x] **T6.15** Add a `ScanCommand` to `MainViewModel` that runs the real scan on the known folders and fills the list. Synchronous for now. Expect the window to freeze, which sets up the next task.
  - [x] **T6.16** Make the scan `async` on a background thread. Add `IsScanning` and disable the Scan button while it runs.
  - [x] **T6.17** Add cancellation (a Cancel button) and a status line ("Scanning...", "Scanned N files, skipped M").
  - [x] **T6.18** Add `IProgress`-based progress, with updates batched so the UI isn't updated per file.
  - [x] **T6.19** Add ViewModel tests with a fake scanner: rows are filled, `IsScanning` toggles, and cancel leaves the list sensible.

- **Step 4: Sort and filter controls**
  - [x] **T6.20** Bind a sort-key dropdown, a descending checkbox and a top-N box to ViewModel properties, matching the CLI flags and defaults.
  - [x] **T6.21** Re-apply sort/top to the last scan result without rescanning. Invalid top-N shows a message instead of crashing.
  - [x] **T6.22** Add tests for the options-to-rows behavior.

- **Step 5: Suggestions view**
  - [x] **T6.23** Add a "Suggest" mode/toggle with a min-confidence dropdown that uses the existing `SuggestionEngine`.
  - [x] **T6.24** Show Established and Recent as two labelled sections, with confidence and the reasons under each file.
  - [x] **T6.25** Show the header summary (`12 suggestions (9 established, 3 recent), ~1.8 GB reclaimable`) and a clear "nothing to suggest" message.
  - [x] **T6.26** Add tests: the tier order and the count/size summary.

- **Step 6: Selection**
  - [x] **T6.27** Add `IsSelected` to the row ViewModel with a checkbox column, plus a `SelectedCount` and selected-size line.
  - [x] **T6.28** Track selection by full path, not by list position, so it survives re-sorting.
  - [x] **T6.29** Add "select all / clear" and a per-section select-all for Established and Recent.
  - [x] **T6.30** Add tests for selection that survives a re-sort.

- **Step 7: Deletion (same safety rules as the CLI)**
  - [x] **T6.31** Define `IDialogService` in `Shred.App` (confirm, show message). Implement it in `Shred.Wpf`, and add a fake one for tests.
  - [ ] **T6.32** Add `DeleteCommand`, enabled only when something is selected. It shows the review list and asks for explicit confirmation through `IDialogService`.
  - [ ] **T6.33** On confirm, call the existing deletion service (Recycle Bin only). On cancel, touch nothing.
  - [ ] **T6.34** Add a dry-run toggle with the same behavior as `--dry-run`: it never calls the deletion service.
  - [ ] **T6.35** Show the result (deleted N, failed M with reasons). Remove deleted rows from the list without a rescan.
  - [ ] **T6.36** Add tests with the fake dialog and fake deletion service: cancel does nothing, dry-run never deletes, one failure doesn't stop the rest.

- **Step 8: Finish**
  - [ ] **T6.37** Add a skipped-files panel (the GUI equivalent of `--verbose`).
  - [ ] **T6.38** Run it on your real folders. Test deleting disposable files, confirm they land in the Recycle Bin and can be restored, and check that dry-run leaves them alone.
  - [ ] **T6.39** Update the README (project structure now has App and Wpf, how to run the GUI, screenshots) and note anything noisy in `NEXT.md`. Tick the roadmap and commit.

**Done when:** `dotnet run --project src/Shred.Wpf` opens a window where you can scan, sort, view suggestions, select files, and send them to the Recycle Bin after an explicit confirmation (or dry-run it), without the UI freezing. `Shred.App` has no WPF reference, and its tests pass.

## Upcoming

- **Iteration 7:** Build to the world phase
- **Iteration 8:** download origin via Zone.Identifier