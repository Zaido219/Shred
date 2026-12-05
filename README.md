# Shred

Shred is a Windows command-line utility for finding file clutter and reviewing possible deletions. It scans selected folders, groups and sorts files, and can suggest candidates with plain-language reasons. Files are only sent to the Windows Recycle Bin after you select one and confirm.

Shred is in early development. It is a console application; a GUI is planned for a later iteration. Will be using WPF for the GUI, a possible Avalonia GUI might be considered in the future.

## Requirements

- Windows for Recycle Bin operations.
- The .NET 10 SDK to build and run the projects.

## Build and test

Run these commands from the repository root:

```powershell
dotnet build Shred.slnx
dotnet test tests\Shred.Core.Tests\Shred.Core.Tests.csproj
```

## Run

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
- `--verbose` prints paths and reasons for files skipped by the scanner. The normal summary reports the number of scanned files and scanner skips.

There are no CLI options to include hidden or system files. The corresponding switches exist in Core but are not exposed by the CLI.

## Options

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

Without `--delete` or `--dry-run`, suggestion mode only lists candidates. Shred never deletes automatically. The CLI uses the Windows Recycle Bin and does not fall back to permanent deletion; Recycle Bin operations are unavailable on non-Windows systems.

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

The default minimum suggestion confidence is Medium. Use `--min-confidence low` to review every confidence level. The suggestion header's reclaimable size is the total size of the suggestions currently displayed.

## Deletion safety

- Suggestions are recommendations, not deletion instructions. Every suggestion includes the reasons that contributed to its score.
- Deletion is never automatic. The user selects one numbered file and explicitly confirms before the deletion service runs.
- `--dry-run` follows the same selection and confirmation steps but never invokes the deletion service.
- Confirmed deletions go to the Windows Recycle Bin only. If that operation fails, Shred reports the failure and does not permanently delete the file.

## Project structure

| Project | Responsibility |
|---|---|
| [`src/Shred.Core`](src/Shred.Core) | File scanning, grouping, sorting, suggestion rules and scoring, and the Recycle Bin service. It contains no CLI rendering or prompting. |
| [`src/Shred.Cli`](src/Shred.Cli) | Argument parsing, choosing scan roots, console output and user interaction. |
| [`tests/Shred.Core.Tests`](tests/Shred.Core.Tests) | xUnit tests for Core behavior and CLI parsing/rendering/workflows. |

## Known limitations

- Suggestions are simple heuristics. A high score is not proof that a file is safe to remove; review the reason and file before confirming.
- The rule set recognizes only the listed extensions and copy-name patterns. It can miss useful files or flag files you intend to keep.
- Recent/Established classification depends on filesystem creation timestamps, which may not reflect when a file became useful to you.
- Exact duplicate detection reads and hashes files that share a size. Large same-size groups can take time; files that cannot be read are skipped by the duplicate check.
- Scanner skip summaries cover scanner skips. A file skipped only during duplicate hashing may not appear in the CLI's verbose scanner details or skip count.
- The ignore list is fixed in Core, and hidden/system inclusion is not configurable from the CLI.
- Deletion selects one file per run. There is no batch deletion or GUI yet.
