# Shred

Shred is a Windows utility for finding file clutter and reviewing possible deletions. It scans selected folders, groups and sorts files, and can suggest candidates with plain-language reasons. Files are only sent to the Windows Recycle Bin after you select them and explicitly confirm.

Shred has two front ends over the same Core library:

- A command-line interface (`Shred.Cli`).
- A WPF desktop window (`Shred.Wpf`).

WPF was chosen because Shred already targets Windows for Recycle Bin operations. The ViewModels live in the framework-neutral `Shred.App` project and do not reference WPF, so another UI framework (for example, Avalonia) could be added later.

## Requirements

- Windows for the WPF GUI and Recycle Bin operations. The CLI can scan elsewhere, but Recycle Bin deletion is unavailable on non-Windows systems.
- The .NET 10 SDK to build and run the projects.

## Build and test
Run these commands from the repository root:

```powershell
dotnet build Shred.slnx
dotnet test Shred.slnx
```

The solution includes three test projects:

- `tests\Shred.Core.Tests` — Core behavior, CLI parsing, rendering, and workflows.
- `tests\Shred.App.Tests` — ViewModel behavior with fake scanner, dialog, and deletion services.
- `tests\Shred.Wpf.Tests` — WPF list grouping/virtualization checks.

## Run the GUI

```powershell
dotnet run --project src\Shred.Wpf
```

The GUI scans the same default folders as the CLI: Desktop, Documents, Pictures, Videos, Music, and `Downloads` under your user profile. There is no folder picker yet.

<video src="demo/out/shred-demo.mp4" controls preload="metadata" width="100%">
  <a href="demo/out/shred-demo.mp4">Watch the simulated Shred demo (MP4)</a>
</video>

The window uses WPF-UI for a Fluent look, with Mica where available and system light/dark theme support.

What the window provides:

- **Scan / Cancel** — scans on a background thread with progress and a status summary.
- **Sort / Descending / Top** — matches the CLI sort options and defaults. Changing them re-applies to the last scan without rescanning. Invalid Top-N values show a message instead of crashing.
- **Suggest / Min confidence** — switches the list to `SuggestionEngine` results. Suggestions are grouped into **Established** and **Recent** sections, show confidence and reasons under each file, and show a header summary such as `3 suggestions (2 established, 1 recent), ~1.8 GB reclaimable`. If nothing matches, a clear `Nothing to suggest.` message is shown.
- **Checkboxes and selection controls** — select individual rows, **Select all**, **Clear**, or use the per-section **Select all** in Suggest mode. The selected count and total size are shown. Selection is tracked by full path and survives re-sorting.
- **Delete... / Dry run** — shows a review list and asks for explicit confirmation. Deleted rows are removed from the list without rescanning; failures stay in the list with their reasons. Dry run never calls the deletion service.
- **Show skipped** — opens the GUI equivalent of `--verbose`, listing skipped paths and reasons.

## Run the CLI

With no path, Shred scans the existing default folders: Desktop, Documents, Pictures, Videos, Music and `Downloads` under your user profile.

```powershell
dotnet run --project src\Shred.Cli
```

Pass one folder path to scan only that folder and its subfolders:

```powershell
dotnet run --project src\Shred.Cli -- "C:\Users\you\Downloads"
```

The path can appear alongside the options. Only one scan path is accepted.

## Scan behavior

- The default scan roots are Desktop, Documents, Pictures, Videos, Music and Downloads. Nonexistent roots are omitted, and duplicate roots are scanned once.
- Hidden and system files, files and folders marked as reparse points (such as symbolic links and junctions), and reparse-point roots are skipped.
- The scanner does not descend into child directories named `.git`, `node_modules`, `bin`, `obj`, `AppData`, `$RECYCLE.BIN` or `System Volume Information`.
- Inaccessible or disappearing files are skipped where the scanner can identify the per-file error. A missing root produces no entries. Some operating-system or filesystem errors during directory enumeration may still prevent a scan from completing.
- `--verbose` prints paths and reasons for files skipped by the scanner. The GUI equivalent is the **Show skipped** panel. The normal summary reports the number of scanned files and scanner skips.

There are no CLI options to include hidden or system files. The corresponding switches exist in Core but are not exposed by the CLI or GUI.

## CLI options

| Option | Behavior |
|---|---|
| `[path]` | Scan this root instead of the default folders. |
| `--sort touch\|size\|type\|created` | Sort by most recent touch time, size, extension/name, or creation time. With no `--sort`, Shred uses `touch` descending (newest first). An explicit sort is ascending unless `--desc` is also supplied. |
| `--desc` | Reverse an explicit `--sort` order. For `type`, this reverses extension and name order; the final path tie-breaker remains ascending. |
| `--top N` | Keep at most the first N results overall, after sorting and before folder grouping. N must be a positive integer. In suggestion mode, this limits the already confidence-filtered, ranked suggestions. |
| `--verbose` | Print scanner skip paths and reasons. |
| `--delete` | After listing files, select one by number, review it, and confirm before sending it to the Recycle Bin. |
| `--dry-run` | Use the same selection and confirmation flow as `--delete`, but only report the proposed move. It does not call the deletion service or modify files. |
| `--suggest` | Show deletion suggestions in Established and Recent sections, with confidence and reasons. Suggestions are ordered by tier, score and path. |
| `--min-confidence low\|medium\|high` | Set the minimum confidence shown by `--suggest`. Defaults to `medium` and can only be used with `--suggest`. |

`--delete` and `--dry-run` cannot be used together. In suggestion mode, `--sort` and `--desc` are rejected because suggestions have their own ranking; `--top` is supported. You can combine `--suggest` with either `--delete` or `--dry-run`.

## Examples

Scan a specific folder and show the 20 largest files:

```powershell
dotnet run --project src\Shred.Cli -- "C:\Users\you\Downloads" --sort size --desc --top 20
```

Print scanner skip details:

```powershell
dotnet run --project src\Shred.Cli -- --verbose
```

Review all suggestions, including Low confidence:

```powershell
dotnet run --project src\Shred.Cli -- --suggest --min-confidence low
```

Review suggestions and select a file for a confirmed Recycle Bin move:

```powershell
dotnet run --project src\Shred.Cli -- --suggest --delete
```

Preview that same flow without changing files:

```powershell
dotnet run --project src\Shred.Cli -- --suggest --dry-run
```

Without `--delete` or `--dry-run`, suggestion mode only lists candidates. Shred never deletes automatically. The CLI and GUI use the Windows Recycle Bin and do not fall back to permanent deletion.

## Suggestion rules

Shred divides scan results into tiers using `CreatedUtc`: **Established** files were created more than 30 days ago; **Recent** files were created within the last 30 days, including the cutoff. Established suggestions are listed first. Recent files are evaluated only for one-time-use rules; stale-age and large-file rules do not apply to Recent files. Duplicate checks are performed separately within each tier.

| Rule | When it matches | Weight |
|---|---|---:|
| Stale | Last touched at least 180 days ago. Last touch is the latest of creation, modification and access times. Established only. | 1 |
| Large | Larger than 1 GiB. A file exactly 1 GiB does not match. Established only. | 1 |
| Installer or disk image | Extension is `.exe`, `.msi` or `.iso` (case-insensitive). | 2 |
| Temporary or partial | Extension is `.tmp`, `.crdownload` or `.part` (case-insensitive). | 3 |
| Zero-byte | File size is zero bytes. | 2 |
| Copy-named | Name resembles `report (1).pdf` or `report - Copy.pdf` (case-insensitive). | 2 |
| Exact duplicate | Contents match another file exactly. Files are first grouped by size, then hashed; one oldest-created file is kept per duplicate group. | 3 |

Each matching rule adds its weight to the file's score. A file with no matching reasons is not suggested.

| Confidence | Total score |
|---|---:|
| Low | 1-2 |
| Medium | 3-4 |
| High | 5 or more |

The default minimum suggestion confidence is Medium. Use `--min-confidence low` in the CLI or the **Min confidence** dropdown in the GUI to review every confidence level. The suggestion header's reclaimable size is the total size of the suggestions currently displayed.

## Deletion safety

- Suggestions are recommendations, not deletion instructions. Every suggestion includes the reasons that contributed to its score.
- Deletion is never automatic. The user selects files, reviews the list, and explicitly confirms before the deletion service runs.
- `--dry-run` and the GUI **Dry run** toggle follow the same review and confirmation steps but never invoke the deletion service.
- Confirmed deletions go to the Windows Recycle Bin only. If an operation fails, Shred reports the failure reason and does not permanently delete the file.
- The GUI attempts every selected file even if one fails; deleted rows are removed without rescanning, while failed rows remain in the list.

## Project structure

| Project | Responsibility |
|---|---|
| [`src/Shred.Core`](src/Shred.Core) | File scanning, grouping, sorting, suggestion rules and scoring, and the Recycle Bin service. UI-free. |
| [`src/Shred.Cli`](src/Shred.Cli) | Argument parsing, choosing scan roots, console output, and command-line interaction. |
| [`src/Shred.App`](src/Shred.App) | Framework-neutral ViewModels (`MainViewModel`, `FileRowViewModel`, `SkippedFileViewModel`) and UI abstractions (`IDialogService`). No WPF reference. |
| [`src/Shred.Wpf`](src/Shred.Wpf) | WPF-UI views (`MainWindow`, `DialogWindow`) and `WpfDialogService` for modal dialogs. Views only; behavior lives in `Shred.App`. |
| [`tests/Shred.Core.Tests`](tests/Shred.Core.Tests) | xUnit tests for Core behavior and CLI parsing/rendering/workflows. |
| [`tests/Shred.App.Tests`](tests/Shred.App.Tests) | xUnit tests for ViewModels using fake scanner, dialog, and deletion services. |
| [`tests/Shred.Wpf.Tests`](tests/Shred.Wpf.Tests) | WPF list grouping and virtualization tests. |

## Known limitations

- Suggestions are simple heuristics. A high score is not proof that a file is safe to remove; review the reason and file before confirming.
- The rule set recognizes only the listed extensions and copy-name patterns. It can miss useful files or flag files you intend to keep.
- Recent/Established classification depends on filesystem creation timestamps, which may not reflect when a file became useful to you.
- Exact duplicate detection reads and hashes files that share a size. Large same-size groups can take time; files that cannot be read are skipped by the duplicate check.
- Scanner skip summaries cover scanner skips. A file skipped only during duplicate hashing may not appear in the CLI's verbose scanner details or the GUI skipped-files panel.
- The ignore list is fixed in Core, and hidden/system inclusion is not configurable from the CLI or GUI.
- The GUI currently scans only the default folders; there is no folder picker. CLI deletion selects one file per run, while the GUI supports multi-file selection.
- Suggestion evaluation runs when toggling Suggest mode or changing minimum confidence; duplicate hashing can briefly pause the UI on large same-size groups.
- The WPF GUI is Windows-only.
