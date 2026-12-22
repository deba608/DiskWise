# DiskWise

[![Build and test](https://github.com/deba608/DiskWise/actions/workflows/build.yml/badge.svg)](https://github.com/deba608/DiskWise/actions/workflows/build.yml)

DiskWise is a Windows 11 desktop app that shows where your storage goes, then helps you clean junk and organize files without putting the ones you need at risk. It runs entirely on your PC and makes no network requests.

> **Status:** M6 includes Organize and History. Release checks are still pending. See the [roadmap](docs/ROADMAP.md).

## Features

| Area | What it does | Status |
|---|---|---|
| Overview | Drives, physical disks and partitions with used and free space, plain-language explanations and low-space warnings | Available |
| Space used | Scans a drive or folder; biggest folders and files, file types, installed apps and a linked treemap | Available |
| Clean | Finds temporary files and caches, with review and confirmation before anything is removed | Available |
| Organize | Sorts Downloads, Desktop or a chosen folder by file type with a preview | Available |
| History | Shows local Clean and Organize results and lets you undo moves after restarting | Available |

## Safety first

1. Nothing changes until you have seen it and agreed.
2. Personal files go to the Recycle Bin, never straight to permanent deletion.
3. The app says clearly when it could not read, move or delete something.
4. Partitions are view-only.
5. Everything stays on the PC. The app makes no network requests.

The full rules are in [SAFETY.md](docs/SAFETY.md).

## Requirements

- Windows 11, 64-bit
- [.NET 10 SDK](docs/PREREQUISITES.md) to build, run and test the app
- Git to work with the repository

DiskWise is designed to run without administrator rights. Visual Studio is not required; Visual Studio Code with the C# extension is optional. See [Prerequisites](docs/PREREQUISITES.md) for setup details.

## Get started

```powershell
git clone https://github.com/deba608/DiskWise.git
cd DiskWise
dotnet build
dotnet test
dotnet run --project src/DiskWise.App
```

Run the commands from the project folder. The app window opens after the last command.

## Organize a folder

1. Open **Organize** with Ctrl+4. Choose Downloads, Desktop or another personal folder.
2. Select **Preview**. Review the destination for each file and untick anything you want to keep in place. A numbered name avoids a clash.
3. Select **Move files** and confirm. Cancel stops before the next file. The results show which moves succeeded and why others were skipped.
4. Select **Undo** immediately or open **History** later and choose the run. Edited files stay where they are. If an original name is taken, free the name before retrying Undo.

Only files directly in the chosen folder are considered. See the [supported types](docs/UI_SPEC.md#folders). Undo restores files and leaves the category folders in place. For recycled files, use the Windows Recycle Bin. Permanent deletion cannot be undone.

## Documentation

| Document | Answers |
|---|---|
| [Product requirements](docs/PRD.md) | What are we building, and for whom? |
| [Technical requirements](docs/TRD.md) | How will it be built? |
| [Safety](docs/SAFETY.md) | What must the app never do? |
| [UI and UX plan](docs/UX_PLAN.md) | How does it look, feel and flow? |
| [UI specification](docs/UI_SPEC.md) | What does each screen show? |
| [Cleanup rules](docs/CLEANUP_RULES.md) | What can be cleaned, and when? |
| [Roadmap](docs/ROADMAP.md) | What gets built, in what order? |
| [Test plan](docs/TEST_PLAN.md) | How do we know it works? |
| [Decisions](docs/DECISIONS.md) | What was chosen, and why? |
| [Prerequisites](docs/PREREQUISITES.md) | What must be installed first? |
| [Research](docs/RESEARCH.md) | What do similar tools do well and badly? |

Contributors should start with [AGENTS.md](AGENTS.md).

## License

No license has been chosen yet. See decision D10 in [Decisions](docs/DECISIONS.md).
