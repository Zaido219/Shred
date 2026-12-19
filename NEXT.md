- **Iteration 7:** Build to the world phase

## GUI notes (Iteration 6 / T6.39)

- The real-folder GUI pass (T6.38) has not been run yet, so GUI false-positive tuning is still unverified on real folders. Review copy-named and exact-duplicate suggestions first.
- Toggling Suggest or changing the minimum confidence runs suggestion evaluation (including duplicate hashing) synchronously in the GUI; large same-size groups can briefly pause the window.
- Duplicate hashing skips are added during suggestion evaluation, but the GUI skipped-files panel is populated at scan time, so those hash-time skips do not appear there (same limitation as CLI verbose output).
- The GUI currently has no folder picker and always scans the default known folders.
