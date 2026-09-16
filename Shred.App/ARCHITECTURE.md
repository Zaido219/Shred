# Shred - System Architecture & Directory Blueprint

This document outlines the bottom-up domain architecture for **Shred** (WinUI 3 / C#). 

Unlike traditional web applications that build upward from a database schema, desktop utilities like Shred build upward from the **OS File System Domain** to the **Presentation Layer**.

---

## 🏗️ Directory Layout

```text
Shred/
├── Shred.sln                      # Visual Studio Solution File
├── .gitignore                     # Git tracking exclusion rules
├── ARCHITECTURE.md                # System design documentation
└── Shred.App/                     # WinUI 3 Application Project
    ├── Core/                      # [Layer 1 & 2] Pure Domain & Logic Engine (No UI dependencies)
    │   ├── Models/                # Data structures representing file state & scores
    │   ├── Abstractions/          # Contracts & interfaces for scorers and rules
    │   └── Heuristics/            # v1 Rule Engine implementations (Age, Size, MotW)
    │
    ├── Services/                  # [Layer 3] Application Services & OS Interop
    │   ├── FileScannerService.cs  # Scans directories, extracts raw FileInfo metadata
    │   └── DeletionService.cs     # Executes secure file removal or moves to Recycle Bin
    │
    ├── ViewModels/                # [Layer 4] MVVM State & Presentation Logic
    │   └── MainViewModel.cs       # Binds core logic results to observable UI state
    │
    ├── Views/                     # [Layer 4] WinUI 3 Views & UI Controls
    │   └── MainWindow.xaml        # Main application window layout
    │
    └── Assets/                    # App icons, visual assets, and package branding