# Shred Desktop

## What is this about

Shred is a Windows desktop utility that helps you find and clear out file clutter. It scans the folders where you keep your own files (Downloads, Desktop, Documents and so on), skips system files, and lists them so you can see what is old, unused or large. Later versions will rank files by "last touch", size and type, suggest what is safe to delete, and send your picks to the Recycle Bin.

**Status:** early development (Iteration 1). The console app lists files grouped by folder, sorted by date. Deletion, suggestions and the GUI are not built yet. See [ROADMAP.md](ROADMAP.md) for the plan.


## Planned suggestion heuristics
| Rule | When it matches | Starting weight |
|---|---|---|
| Stale | Last touched at least 180 days ago | 1 |
| Large | Larger than 1 GiB | 1 |
| Installer leftover | Installer/disk-image type, such as `.exe`, `.msi` or `.iso` | 2 |
| Temp or partial | Temporary/download-in-progress type, such as `.tmp`, `.crdownload` or `.part` | 3 |
| Zero-byte | File size is zero | 2 |
| Copy-named | Name resembles `file (1).pdf` or `file - Copy.pdf` | 2 |
| Exact duplicate | Content matches another file exactly | 3 |

### Score to Confidence Map
| Confidence | Total score |
|---|---:|
| Low | 1–2 |
| Medium | 3–4 |
| High | 5 or more |

### File Grouping
1 Established Files: Files older than 30 days
2 Recent Files: Files not older than 30 days

## Behavior
Command	Order
shred	touch, newest first
shred --sort touch --desc	touch, oldest first
shred --sort size	size, largest first
shred --sort size --desc	size, smallest first
shred --sort created	created, newest first
shred --sort created --desc	created, oldest first
shred --sort type	type, A→Z
shred --sort type --desc	type, Z→A
--top N	keep only the first N per folder (after sorting)

## Project structure

| Project | Purpose |
|---|---|
| `src/Shred.Core` | Scanning, grouping, sorting and (later) scoring and deletion logic |
| `src/Shred.Cli` | Console app, the first front end |
| `tests/Shred.Core.Tests` | xUnit tests for Core |

A GUI will be added later on top of the same Core.

## How to run

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download).

From the repo root:

```
dotnet run --project src/Shred.Cli
```

Or from inside the CLI folder:

```
cd src/Shred.Cli
dotnet run
```

By default it scans your `Downloads` folder. To scan another folder, pass the path after `--`:

```
dotnet run --project src/Shred.Cli -- "C:\Users\you\Documents"
```

## Run the tests

```
dotnet test
```