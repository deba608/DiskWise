# Technical requirements

## Platform

| Item | Choice |
|---|---|
| Operating system | Windows 11, 64-bit |
| Language and runtime | C# on .NET 10 |
| Interface | WPF with its built-in Fluent theme |
| Pattern | MVVM, using `CommunityToolkit.Mvvm` |
| Windows storage data | `System.Management` (WMI) |
| Tests | xUnit |
| Privileges | Normal user (`asInvoker`). Version 1 never asks for administrator rights |

Add another package only with an entry in [Decisions](DECISIONS.md).

## Structure

```text
DiskWise.sln
src/
  DiskWise.Core/       Models, rules, planning. No Windows calls, no UI
  DiskWise.Windows/    Windows calls: scanning, disks, Recycle Bin, moving
  DiskWise.App/        WPF screens and view models
tests/
  DiskWise.Core.Tests/
  DiskWise.Windows.Tests/
  DiskWise.App.Tests/    View models, without opening a window
```

Dependencies go one way: `App` uses `Windows` and `Core`, `Windows` uses `Core`, and `Core` uses neither. Only `DiskWise.Windows` may change files that belong to the user.

## Main parts

| Interface (in Core) | Job |
|---|---|
| `IDiskInfoProvider` | Disks, partitions and volumes |
| `IFolderScanner` | Scan a folder tree, with progress and cancel |
| `IInstalledAppProvider` | Installed apps and reported sizes |
| `ICleanupAnalyzer` | Turn rules into a list of files to review |
| `IOrganizePlanner` | Turn a folder into a list of proposed moves |
| `IRunHistory` | Read move journals and store local cleanup totals |
| `IFileRemover` | Recycle or permanently delete approved files |
| `IFileMover` | Move approved files, and undo |
| `IOperationJournal` | Record actions before and after they happen |

Analysis and planning never change files. They return a plan. Only `IFileRemover` and `IFileMover` act, and only on an approved plan.

## Disks and partitions

- Read `MSFT_Disk` and `MSFT_Partition` from the WMI namespace `root\Microsoft\Windows\Storage`.
- Read `HealthStatus` from `MSFT_Disk` and show it as Windows reports it. DiskWise runs no health check. An unknown code or missing value shows "not available".
- Read drive names and sizes with `DriveInfo`, so they work even when WMI does not. Network drives are left out.
- Keep partitions in order of their offset on the disk, and show unallocated gaps of 2 MB or more. Smaller gaps are only alignment.
- If WMI is unavailable or denied, show the drives only and say that partition details are missing.
- This works without elevation. See D13 in [Decisions](DECISIONS.md).

## Scanning

1. List each directory with `GetFileInformationByHandleEx` and `FileIdExtdDirectoryInfo`. One call returns names, logical size, allocated size, attributes, reparse tag and file ID.
2. If the file system does not support it, fall back to `FileSystemEnumerable`, which gives logical size only. Mark the result as approximate.
3. Use 4 workers. 8 were about a quarter faster on an SSD, but 4 already meets the target and leaves more of the disk free for other work.
4. Use allocated size for "space used". Show logical size as a detail.
5. Count each file ID once per volume, so hard links are not counted twice. The space goes to the first name found, so it can move between folders from one scan to the next. The drive total does not change.
6. Do not enter reparse points that redirect elsewhere, such as junctions and symbolic links. OneDrive folders are also reparse points but are **not** redirects, so they must still be scanned. Decide by checking the tag's name-surrogate bit.
7. Detect online-only files by attributes (`OFFLINE`, `RECALL_ON_OPEN`, `RECALL_ON_DATA_ACCESS`). Never open them. Do not enter online-only folders either, because listing one could start a download. Count both.
8. Count folders that could not be read and continue.

### Memory

Keep every folder's totals, the 500 biggest files overall, and totals per file type. Do not keep every file. When the user opens a folder, list its files again.

### Honest totals

`Not accounted for = drive used space - scanned allocated size`

Show this value. It includes protected folders, shadow copies and file system data.

## Removing files

See [Safety](SAFETY.md) for the rules this must follow.

- **Recycle:** use `ITransferSource.RecycleItem` on a dedicated STA thread. It can only recycle or fail. Do not use `IFileOperation`: when a file is too big for the bin, it deletes it permanently or asks the user in its own window, even though `PreDeleteItem` reports `TSF_DELETE_RECYCLE_IF_POSSIBLE`. After recycling, an open handle to the file must show that it is now in the Recycle Bin. If it does not, and Windows reports that it recycled a different file, rename that file back to its place through its own handle without replacing anything (see Safety, "Recycling a file that was swapped").
- **Permanent:** allowed only for rules marked `permanent`. Open the file without following links, confirm its identity on that handle, then delete through the same handle.
- After either one, check that the original path is gone before reporting success.

## Organize preview

Resolve Downloads and Desktop from Windows. Hold the source folder and its ancestors while enumerating direct children. Check source identity, reject unsafe destinations and reserve each proposed name case-insensitively. The preview creates no folders. A name that becomes occupied after preview causes a skip. By-month folder names come from the modified time read through the checked handle, always in `yyyy-MM` form.

## Moving files and undo

- Version 1 moves files only within the same volume.
- Move by renaming through the checked handle, so the file that was checked is the one that moves.
- Moves must fail if the destination exists. Never use an overwrite option.
- The journal is an append-only JSON Lines file, one per run. Write and flush the planned move **before** moving. Write the result afterwards.
- Undo goes in reverse order. It restores a file only if its identity, size and modified time still match and the original path is free. Otherwise it skips the file and explains why.
- At startup, look for planned moves with no result. Check both paths, work out what happened, and record it.

## Run history

Each new move journal starts with the requested count, including files later skipped before the rename. Older journals fall back to their original planned entries. History counts successful moves and subtracts successful reversals by original entry ID to determine Undo availability. Recovery checks unresolved moves before display.

Each completed Clean run stores a local timestamp and counts of permanent deletions, recycled items and skipped or unconfirmed items. Clean summaries contain no file names. A history write failure does not repeat the cleanup.

## File identity

`FileIdentity` = volume serial number + 128-bit file ID + size + last write time. Capture it when building a plan. Check it again immediately before acting. If anything differs, skip the file.

## App data

```text
%LOCALAPPDATA%\DiskWise\
  settings.json
  journal\<run-id>.jsonl
  history\<run-id>.json
  exclusions.json
  logs\
```

Write settings to a temporary file, then replace the original. Logs may contain paths, so they stay on the PC and are kept for 14 days.

## Responsiveness targets

These are targets to measure against, not results.

| Measure | Target |
|---|---|
| Window ready after launch | Under 2 seconds |
| Cancel takes effect | Under 1 second |
| Interface freeze while scanning | Never longer than 100 ms |
| Scan of 500,000 files on an SSD | Under 60 seconds |
| Memory during that scan | Under 400 MB |

### Scanner measurements

Measured on 20 December 2026 with a release build, on Windows 11 with an NVMe SSD and no administrator rights. Other PCs will differ.

| Measure | Result |
|---|---|
| First full scan of the system drive, 1.54 million files | 53 seconds, about 29,000 files a second |
| Highest memory during that scan | 179 MB |
| Cancel, tried at 3 points | 11 ms or less |
| User folders, 1.36 million files, already read once | 2 workers: 20.8 s. 4 workers: 14.2 s. 8 workers: 10.4 s |

### Window measurements

Measured on 21 December 2026 on the same PC, by asking the window to respond 50 times a second.

| Measure | Result |
|---|---|
| Longest freeze while scanning 1.36 million files, three runs | 92, 137 and 273 ms. The target is 100 ms, so it is not always met |
| Longest freeze while opening folders, sorting and changing tabs | 23 ms |
| Highest memory of the whole app after a full scan of the system drive | 373 MB |

## Errors

- Expected problems, such as locked files and denied access, are results and not exceptions.
- Each skipped item carries a reason: in use, access denied, changed, online-only, protected, name clash, or cannot be recycled.
- An unexpected error stops the current operation, keeps the journal and shows a plain message.

## Release

Run `powershell -NoProfile -File scripts/package.ps1` from the repository root. The script reads the version from Directory.Build.props and publishes a self-contained win-x64 Release build in a fresh folder. It verifies the executable and runtime files, archives that folder, and also builds a compressed single-file exe that unpacks its bundled native files to a temporary folder on first run. The ZIP, single-file exe and their SHA-256 checksums go under `artifacts/DiskWise-<version>-win-x64/`. The app is unsigned and Windows may show a warning.

Settings saves the theme in settings.json using a temporary file. System follows Windows. Light and Dark use the corresponding Fluent resources, with the system palette taking priority in high contrast. Settings and Clean reuse one exclusions view and store.
