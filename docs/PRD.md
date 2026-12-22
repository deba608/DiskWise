# Product requirements

## Problem

Windows users run out of space or lose track of files, and cannot easily tell why. Existing tools each solve one part. Storage viewers look technical, cleaners can delete too much, and file organizers need a command line. See [Research](RESEARCH.md).

## Goal

One simple app that answers "where did my space go?", then helps the user clean and organize without fear of losing files.

## Users

- **Main user:** someone with a Windows 11 PC who is comfortable installing apps but does not know which system files are safe to delete.
- **Secondary user:** a student or developer with a full Downloads folder and several partitions.

## Requirements

Priority: **Must** is needed for version 1.0. **1.1** is planned for the next version. **Later** is not planned yet.

### Overview

| ID | Requirement | Priority |
|---|---|---|
| OV-1 | Show each lettered drive with total, used and free space | Must |
| OV-2 | Show each physical disk with its partitions in order, including System, Reserved and Recovery | Must |
| OV-3 | Explain each special partition in one plain sentence | Must |
| OV-4 | Warn when a drive has less than 15% free, more strongly below 5% | Must |
| OV-5 | Say "not available" when Windows does not report a value | Must |
| OV-6 | Show the drive health that Windows reports | 1.1 |

### What's using space

| ID | Requirement | Priority |
|---|---|---|
| SP-1 | Scan a chosen drive or folder, with progress and cancel | Must |
| SP-2 | List the biggest folders, and let the user open each level | Must |
| SP-3 | List the 500 biggest files | Must |
| SP-4 | Break down space by file type | Must |
| SP-5 | Show a treemap that matches the folder list | Must |
| SP-6 | Show how much could not be read, so totals are honest | Must |
| SP-7 | List installed apps by the size they report, marked as an estimate | Must |
| SP-8 | Send selected files to the Recycle Bin, or show them in File Explorer | Must |
| SP-9 | Compare two scans | Later |
| SP-10 | Find exact duplicates | Later |

### Clean

| ID | Requirement | Priority |
|---|---|---|
| CL-1 | Find junk using the rules in [Cleanup rules](CLEANUP_RULES.md) | Must |
| CL-2 | Show size, file count, risk and a plain explanation for each group | Must |
| CL-3 | Let the user see the exact files in a group | Must |
| CL-4 | Select only low-risk groups by default | Must |
| CL-5 | Ask for confirmation, stating whether removal is permanent | Must |
| CL-6 | Report what was removed, what was skipped and why | Must |
| CL-7 | Let the user exclude folders | Must |

### Organize

| ID | Requirement | Priority |
|---|---|---|
| OR-1 | Organize Downloads, Desktop or a chosen personal folder | Must |
| OR-2 | Sort files into folders by type | Must |
| OR-3 | Preview every move, and let the user untick any file | Must |
| OR-4 | Never overwrite a file. Add a number when names clash | Must |
| OR-5 | Undo a whole run, even after the app was closed | Must |
| OR-6 | Leave folders, shortcuts, hidden files and unfinished downloads alone | Must |
| OR-7 | Sort files into folders by the month they were modified | 1.1 |
| OR-8 | Sort by custom rules | Later |

### History

Show local Clean and Organize runs newest first. Each entry includes the date, action and result. An Organize run remains available for Undo while any confirmed move has no successful reversal. The user can retry after resolving a conflict. Clean history explains when to use the Windows Recycle Bin and when recovery is impossible.

### Settings

Provide the same Clean exclusions in Settings and Clean. Save the theme across restarts, default to System and respect high contrast. Show the version and provide access to the local log folder.

### Whole app

| ID | Requirement | Priority |
|---|---|---|
| GN-1 | Work without administrator rights | Must |
| GN-2 | Make no network requests | Must |
| GN-3 | Follow the Windows light or dark theme | Must |
| GN-4 | Work fully with the keyboard and a screen reader | Must |
| GN-5 | Keep a local history of cleaning and organizing | Must |

## Not included

- Creating, resizing, formatting or deleting partitions
- Registry cleaning or "speed booster" tweaks
- Automatic or scheduled cleaning
- Removing leftovers from uninstalled apps by guessing
- Secure wiping
- Accounts, advertising, analytics or cloud features

## What success looks like

- A new user finds their three biggest folders without help.
- No file is lost, overwritten or changed without consent in any test.
- Undo restores every moved file that has not been changed since.
- Shown totals plus "could not read" match the drive's used space closely. Any gap is displayed.

## Failure, even if it works

- The user deletes something they needed because the wording was unclear.
- The app claims to have freed space that was not freed.
- The app looks like a scare-tactic "PC cleaner".
