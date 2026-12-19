# Storage app research

Research date: 19 December 2026

This is background for the decisions in [Decisions](DECISIONS.md). Where it differs from the other documents, those documents win.

Goal: a Windows desktop app that shows where storage goes, shows drives and partitions, cleans temporary and unnecessary files, and organizes personal files.

## How this was done

- Six open-source projects were downloaded and their source code, documentation and public issue lists were read.
- Reading was targeted at scanning, cleaning, deleting, duplicates and organizing. Not every file was read.
- None of the apps was installed or run. Speed and reliability claims come from the projects themselves unless stated otherwise.
- "Not found" means a search of the code did not find it.

## Summary

1. Storage breakdown, junk cleaning and duplicate finding are already solved well by free tools.
2. No project combines those with file organizing and undo. `organize` sorts files, but it has no window and no undo.
3. No project was found to show a partition map that includes hidden partitions.
4. The hardest part is safe deletion, not scanning. Several projects have had, or guard against, serious deletion mistakes.
5. The best opening for a new app is a simple, safe, four-screen app: Overview, What's using space, Clean, Organize.

## The projects

| Project | Language | Stars | License | Version read |
|---|---|---|---|---|
| [MangoDisk](https://github.com/harry0703/MangoDisk) | Rust, with a web-based interface (Tauri) | 7.3k | GPL-3.0 | `8387a76`, 13 Dec 2026 |
| [StorageMaster](https://github.com/0langa/StorageMaster) | C# / .NET 8 / WinUI 3 | 5 | No license found | `55629cb`, 1 Nov 2026 |
| [WinDirStat](https://github.com/windirstat/windirstat) | C++ | 4.8k | GPL-3.0 or later | `aa55b0a`, 19 Dec 2026 |
| [organize](https://github.com/tfeldmann/organize) | Python | 3.2k | MIT | `2651c46`, 15 Nov 2026 |
| [BleachBit](https://github.com/bleachbit/bleachbit) | Python | 7.8k | GPL-3.0 or later | `bb2c201`, 18 Dec 2026 |
| [Czkawka / Krokiet](https://github.com/qarmin/czkawka) | Rust | 36k | Mixed: core is MIT, the Krokiet app is GPL | `69f2ea7`, 14 Dec 2026 |

## Feature comparison

| Feature | MangoDisk | StorageMaster | WinDirStat | organize | BleachBit | Krokiet |
|---|---|---|---|---|---|---|
| Folder and file size breakdown | Yes | Yes | Yes | No | No | In the source, see note |
| Visual map of space | Treemap, sunburst | Treemap | Treemap, sunburst, flame graph | No | No | In the source, see note |
| Temp and cache cleaning | Yes, widest | Yes | Windows tools only | No | Yes, wide | By file extension |
| Exact duplicates | Yes | Yes | Yes | Yes | No | Yes |
| Similar images | Not found | Yes | Not found | No | No | Yes |
| Organize files into folders | No | No | No | Yes | No | No |
| Preview before changing | Yes | Yes | Confirmation | Yes (`organize sim`) | Yes | Dry-run support in core |
| Undo or restore | Not found | Quarantined duplicates | Recycle Bin | No | No | Recycle Bin option |
| Compare two scans | Yes | Yes | Not found in the version read | No | No | Not found |
| Drive health | Yes | Yes | Not found | No | No | No |
| Partition map | No | No | No | No | No | No |

Note: the Krokiet source contains a disk usage tool, but the project's README and changelog do not mention it. It may not be released yet.

---

## 1. MangoDisk

**What it is:** the widest cleaner of the group. It also covers uninstalling, startup items, privacy cleaning and system monitoring.

### Ideas worth learning from

- **Cleaning rules are data, not code.** Each rule is a small TOML file holding the folder, matching conditions, risk level, default selection, which app must be closed, and written evidence that the data is safe to remove. There are 99 rule files for Windows and 31 for developer project leftovers.
- **Risk levels.** Rules are `safe`, `recoverable` or `highImpact`. Only `safe` rules may be selected by default.
- **Age limits.** User temp files must be 3 days old, and Windows system temp files 7 days old. This protects files that running programs still need.
- **Unfinished downloads.** It finds `.crdownload`, `.download`, `.partial` and `.part` files in Downloads that are older than 7 days. They are not selected by default.
- **Protected folders.** Rules avoid names such as `.ssh`, `.aws`, `backup`, `OneDrive`, `Dropbox`, `projects`, `repos` and `saved games`.
- **Honest failure states.** A folder it could not read is never reported as clean. It can report "needs administrator" instead.
- **Faster second scans.** It reads the NTFS change journal, which records what changed on a drive, to judge whether earlier results can be reused.
- **Cheap duplicate check.** It samples 16 KB from the start, middle and end of same-size files, then confirms with a full content comparison.

### Weak points

- Large files, duplicates and analysis selections are **deleted permanently**. No Recycle Bin option was found for them. It does show a warning first.
- The codebase is about 390,000 lines, so it is hard for one person to change.
- One user reported [400–500 MB of memory](https://github.com/harry0703/MangoDisk/issues/117) used by the web-based interface.
- One user reported that [version 3.0.1 crashes Windows Server 2019](https://github.com/harry0703/MangoDisk/issues/137) when opened. That issue was still open.
- File organizing was [requested](https://github.com/harry0703/MangoDisk/issues/41). The developers called the full idea broader than the current scope and said they would consider a smaller version.

## 2. StorageMaster

**What it is:** the closest match to this project's idea, written in C#. It has little public use, so it has little real-world testing.

### Ideas worth learning from

- **17 cleanup rules**, each with its own risk level. They cover temp files, browser caches, Windows Update, error reports, old installers, thumbnails, the Recycle Bin, large old files and more.
- **Sensible defaults.** "Large and old" means over 500 MB and not modified for 365 days, and this rule is off by default. Low-disk warnings appear at 15% free and critical ones at 5%.
- **File identity check.** It records a file's identity, size and date during the scan and checks them again before deleting. A changed file is skipped.
- **Recycle or nothing.** If Windows cannot recycle a file, the file stays in place and the app explains why.
- **Journal.** For duplicates, it writes down what it is about to do before doing it, then records the result. A crash leaves a readable trail.
- **Quarantine.** Duplicates can move to a holding folder and be restored.
- **Honest wording.** Its documentation says that moving files to the Recycle Bin does not normally free space until the bin is emptied.

### Mistakes it found and fixed

Its [October 2026 audit](https://github.com/0langa/StorageMaster/pull/1) is the most useful reading in this research:

1. "Recycle Bin" mode could delete permanently on network drives, many removable drives, files too large for the bin, or drives with the bin turned off. The app still reported success.
2. File names ending in a dot or space could cause a **different** file to be deleted.
3. Duplicate scanning downloaded online-only OneDrive files.
4. Deleting an online-only file freed nothing locally and removed the cloud copy.
5. Paths over 260 characters could be reported as deleted when nothing was deleted.

### Weak points

- No license was found. Its ideas can be studied, but its code should not be copied.
- Leftover app folders are found by guessing from names. The project itself marks this rule high risk and turns it off by default.

## 3. WinDirStat

**What it is:** the long-established storage viewer, still very active.

### Ideas worth learning from

- **Very fast scan.** With administrator rights it reads the NTFS Master File Table, the drive's own index of files, instead of opening every folder. It falls back to a normal scan if that fails.
- **Accurate sizes.** It separates logical size from space really used, and handles compressed files and hard links.
- **Complete totals.** It can show free space and "unknown" space, so the numbers add up to the whole drive.
- **Three-step duplicate check.** It compares the first 4 KB, then 1 MB, then the whole file.
- **Built-in Windows tools.** It links to Disk Cleanup, Storage Sense, component store cleanup (DISM), hibernation, and shadow copy removal.
- **Identity check at the last moment.** It checks that each scanned file is still the same file when Windows is about to delete it.

### Weak points

- The interface is dense and aimed at technical users.
- It does not clean browser or app caches by rule.
- It has had problems with [downloading offline OneDrive files](https://github.com/windirstat/windirstat/issues/416) and [freezing after a scan](https://github.com/windirstat/windirstat/issues/143). Both issues are closed.
- Its Recycle Bin code uses Windows flags similar to those behind StorageMaster's first bug. No equivalent "recycle or stop" check was found in the part read. This was **not tested**, so treat it as a question, not a confirmed bug.

## 4. organize

**What it is:** a command-line tool that sorts files using written rules.

### Ideas worth learning from

- **Simple rule shape:** where to look, what to match, what to do.
- **Useful filters:** extension, name, size, created date, modified date, photo data (EXIF), text inside documents, duplicates and empty files.
- **Simulation.** `organize sim` shows every action without touching files.
- **Name clashes are handled.** The default is to keep both files by adding a number. Other choices are skip, overwrite, move the old one to the bin, or skip if identical.
- **Folder patterns.** Files can go to folders built from their details, such as `PDF/2026-12/`.
- **Safe skips.** It ignores `desktop.ini`, `thumbs.db`, Office lock files (`~$*`), `.git` folders and symbolic links.

### Weak points

- There is no window. Users write a YAML file.
- There is **no undo**. Once files have moved, the tool keeps no list for moving them back.
- The overwrite option deletes the existing file permanently.
- Users have reported [files skipped without a clear reason](https://github.com/tfeldmann/organize/issues/375).

## 5. BleachBit

**What it is:** a long-running cleaner focused on privacy and disk space.

### Ideas worth learning from

- **Cleaners are data files.** It has 109 XML cleaner files, some of them for Linux or macOS only. Each lists folders, options and the programs that must not be running.
- **Preview and clean share the same path.** One switch decides whether the action really happens, so the preview matches the result closely.
- **Warnings on risky options.** For example, removing update uninstallers warns that some updates can no longer be removed.
- **Keep list.** Users can name files and folders that must never be touched.
- **Hardened deletion.** Much of its Windows code guards against links that redirect a deletion somewhere else.
- **Community rules.** It can import `Winapp2.ini`, a community list of cleaning rules.

### Weak points

- Cleaning is permanent by design.
- It has no storage breakdown.
- Some options suit privacy more than space. Clearing Prefetch, for example, frees little.
- An old report says it [broke Office 2007 apps](https://github.com/bleachbit/bleachbit/issues/1610). It shows how broad cleaning can damage programs.

## 6. Czkawka / Krokiet

**What it is:** the most popular tool here, focused on finding unneeded files. Krokiet is the current app. The older Czkawka window is no longer released.

### Ideas worth learning from

- **Many small finders:** duplicates, empty folders, big files, empty files, temporary files, similar images, similar videos, similar music, broken files and wrong extensions.
- **Saved results.** File fingerprints are stored, so later scans are faster.
- **Duplicate steps:** group by size, compare a small part, then compare the full content. Hard links can be filtered out, because removing one frees no space.
- **Reference folders.** Users can mark a folder whose files are always kept.
- **File categories** for colouring charts: audio, video, image, archive, document, code, disk image, binary and other.
- **Default exclusions:** `C:\Windows`, the Recycle Bin, `.git` and `node_modules`.
- **The core library is MIT licensed**, so its code can be reused if its license notice is kept.

### Weak points

- Its temporary file finder matches endings such as `.bak`, `.tmp` and `.cache`. A `.bak` file may be a real backup, so this is risky for beginners.
- It has many separate tools and does not guide the user.
- The project [warns about fake websites containing malware](https://github.com/qarmin/czkawka/issues/1583). Only use its GitHub page.

---

## Safety rules for the new app

| Rule | Learned from |
|---|---|
| Personal files go to the Recycle Bin, never straight to permanent deletion | MangoDisk's gap |
| If Windows cannot recycle a file, stop and say so | StorageMaster's audit |
| Check that each file is unchanged just before touching it | StorageMaster, WinDirStat |
| Never open or delete online-only cloud files | StorageMaster, WinDirStat |
| Never follow links or junctions while deleting | MangoDisk, BleachBit |
| Skip recent temp files: 3 days for user temp, 7 for system temp | MangoDisk |
| Handle long paths and names ending in a dot or space | StorageMaster's audit |
| Select only low-risk items by default | MangoDisk, StorageMaster |
| Show "could not read" instead of "clean" | MangoDisk |
| Record every move before making it, so it can be undone | StorageMaster's journal |
| Never clean automatically in the background | Own recommendation |
| Keep partitions view-only | Own recommendation; mistakes can destroy data |

## Recommended app

### Screens

1. **Overview:** every disk, drive and partition, including System, Reserved and Recovery, with used and free space where Windows reports it.
2. **What's using space:** biggest folders, files, file types and installed apps, with a treemap to click through.
3. **Clean:** grouped junk with sizes, risk labels and plain explanations. The user ticks what to remove.
4. **Organize:** choose Downloads or Desktop, preview every move, apply, and undo.

### First version

- Normal folder scan that works without administrator rights
- Overview with partitions
- Biggest folders, files and file types
- Cleaning for user temp files, browser caches, thumbnails, error reports, unfinished downloads and the Recycle Bin
- Organizing by file type, with preview and undo

### Later

- Fast NTFS scan with administrator rights
- Exact duplicate finder
- Comparing two scans to see what grew
- Organizing by date or custom rules
- Drive health

### Leave out

- Partition resizing or formatting
- Registry cleaning
- "Speed booster" tweaks
- Guessing at leftover app folders
- Wiping free space

### Technology

**Recommendation:** C# with a native Windows interface. It has direct access to Windows storage features and avoids a web-based interface.

**Trade-off:** cleaning will cover fewer apps than MangoDisk, and the first scan engine will be slower than WinDirStat's administrator mode.

### Reusing code

This is a general reading of the licenses, not legal advice.

- **organize, Czkawka core (MIT):** code can be reused if the license notice is kept.
- **MangoDisk, WinDirStat, BleachBit, Krokiet app (GPL):** if their code is used and the app is shared, the app must also be released under the GPL.
- **StorageMaster (no license found):** do not copy code.
- Ideas can be learned from all of them. Write the new code and cleaning rules independently.

## Where the new app can be better

| Claim | Realistic? |
|---|---|
| Simpler for ordinary users | Yes |
| Storage view, cleaning, organizing and partitions in one place | Yes, no project read does this |
| Organizing with a window and undo | Yes |
| Safer handling of personal files than permanent deletion | Yes, if the safety rules are tested |
| Faster scan than WinDirStat | No, not at first |
| Cleans more apps than MangoDisk or BleachBit | No |

## Useful files in those projects

Paths start at the root of each project repository.

| Topic | File |
|---|---|
| Cleaning rule design | `MangoDisk\src-tauri\crates\mangodisk-core\rules\README.md` |
| Windows cleaning rules | `MangoDisk\src-tauri\crates\mangodisk-core\rules\filesystem\windows\` |
| Safe deletion | `StorageMaster\docs\public\SAFETY_RECOVERY.md` |
| Recycle Bin handling | `StorageMaster\src\StorageMaster.Platform.Windows\FileDeleter.cs` |
| Fast NTFS scan | `windirstat\windirstat\FinderNtfs.cpp` |
| Moving files and name clashes | `organize\organize\actions\move.py`, `organize\organize\actions\common\conflict.py` |
| Cleaner files | `bleachbit\cleaners\` |
| Duplicate finding | `czkawka\czkawka_core\src\tools\duplicate\core.rs` |
