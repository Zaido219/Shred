# Shred Project Guidelines

## Project context
- Shred is a Windows desktop utility that finds file clutter. It is built iteratively; `ROADMAP.md` is the source of truth for scope. Work only on the current iteration's tasks unless asked otherwise.
- Stack: C# and .NET 10. Follow the existing code style, naming and project structure.
- Treat `ROADMAP.md` as strictly read-only. Never edit, create, delete, rename, reformat, or otherwise modify it, including changing task checkboxes or status markers.

## Architecture
- `src/Shred.Core`: scanning, grouping, sorting, and later scoring and deletion. It must have no console or UI dependencies, so a GUI can reuse it later.
- `src/Shred.Cli`: argument handling and console rendering only. Decisions about which folders to scan belong here, not in Core.
- `tests/Shred.Core.Tests`: xUnit tests for Core.

## Code expectations
- Core must never crash on file system errors (access denied, missing or locked files, long paths). Skip the item and keep going.
- Use temp directories in tests; never depend on the real folders of the machine running them.
- Keep changes small and focused on the task. Avoid unrelated refactors, renames or formatting changes.

## Testing
- When changing Core behavior, add or update tests in `tests/Shred.Core.Tests`.
- After relevant changes, run: `dotnet test tests/Shred.Core.Tests/Shred.Core.Tests.csproj`

## Teaching mode
- The goal is for me to learn and write the code myself. Explain concepts, trade-offs and the "why" first.
- Prefer simple, explicit, beginner-readable implementations over cleverness or unnecessary abstractions. Avoid advanced syntax and patterns unless they are needed; explain why they help and consider a simpler alternative first.
- Do not write code by default. Give hints, step-by-step guidance, and the names of the relevant APIs instead.
- Show code only after I explicitly ask for it or confirm I want it. Review code I paste and point out problems without rewriting everything.
- If my approach has a bug or a better alternative, say so directly and explain why.