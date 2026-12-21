# DiskWise

A Windows desktop app that shows where your storage goes, cleans junk safely, and organizes your files.

**Status:** early development. Overview shows your drives, disks and partitions. Space used shows your biggest folders, files, file types and apps. The other pages are empty.

## What it will do

| Screen | Purpose |
|---|---|
| Overview | Every disk, drive and partition, with used and free space |
| What's using space | Biggest folders, files, file types and installed apps |
| Clean | Temporary files, caches and other junk, reviewed before removal |
| Organize | Sort Downloads or Desktop into folders, with preview and undo |

## Principles

1. Nothing changes until the user has seen it and agreed.
2. Personal files go to the Recycle Bin, never straight to permanent deletion.
3. The app says clearly when it could not read, move or delete something.
4. Partitions are view-only.
5. Everything stays on the PC. The app makes no network requests.

## Documents

| Document | Answers |
|---|---|
| [PRD](docs/PRD.md) | What are we building, and for whom? |
| [TRD](docs/TRD.md) | How will it be built? |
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
