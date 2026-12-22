# Roadmap

Build one milestone at a time. A milestone is finished only when its "Done when" list is true. Before starting a task, read only the documents listed for its milestone.

## M0: Project setup

**Read:** TRD (Platform, Structure), UI and UX plan (Navigation, Visual system)

- [x] M0-1 Create the solution, three projects and three test projects
- [x] M0-2 Turn on nullable checks, and treat warnings as errors
- [x] M0-3 Show an empty window with navigation and the system theme
- [x] M0-4 Add a GitHub Actions workflow that builds and tests on Windows

**Done when:** build and tests pass locally and on GitHub, and the window opens.

## M1: Overview

**Read:** PRD (Overview), TRD (Disks and partitions), UI specification (Overview)

- [x] M1-1 Check that partition data can be read without administrator rights. Record the result in Decisions
- [x] M1-2 Read disks, partitions and volumes, with the fallback
- [x] M1-3 Build the drive list and partition map
- [x] M1-4 Add explanations and low-space warnings

**Done when:** sizes match Windows Disk Management, and a missing value shows "not available".

## M2: Scanner

**Read:** TRD (Scanning), Safety (S6, S7), Test plan (Scanner)

- [x] M2-1 List one folder with allocated size, file ID and reparse tag
- [x] M2-2 Scan a tree with limited workers, progress and cancel
- [x] M2-3 Handle hard links, links, online-only files and denied folders
- [x] M2-4 Keep folder totals, the biggest files and type totals
- [x] M2-5 Measure speed and memory against the targets

**Done when:** scanner tests pass and measurements are recorded.

## M3: What's using space

**Read:** PRD (What's using space), UI specification (same section)

- [x] M3-1 Folder list with navigation
- [x] M3-2 Biggest files, file types and apps
- [x] M3-3 Treemap linked to the list
- [x] M3-4 "Not accounted for" and unreadable folders
- [x] M3-5 Add "See what's using space" to each drive on Overview

**Done when:** a full scan of C: can be explored without the window freezing.

## M4: Safe file operations

**Read:** Safety (all), TRD (Removing, Moving, File identity), Test plan (File operations)

- [x] M4-1 Protected locations and path checks
- [x] M4-2 File identity capture and check
- [x] M4-3 Recycle, stopping when recycling is impossible
- [x] M4-4 Permanent delete through a checked handle
- [x] M4-5 Journal, move, undo and recovery after a crash
- [x] M4-6 Add "Move to Recycle Bin" to files on Space used (SP-8). The button is turned off until M4-7 is done.
- [ ] M4-7 Tie recycling to the checked file. Windows recycles a path, so a file put in its place after the last check is recycled instead. Recycling stays off until `A_file_swapped_in_after_the_last_check_is_never_recycled` passes with it turned on.

**Done when:** every safety test passes. Nothing in M5 or M6 may start before this. Cleanup actions stay blocked until M4-7 is done.

## M5: Clean

**Read:** Cleanup rules, PRD (Clean), UI specification (Clean)

- [ ] M5-1 Rule loading and validation
- [ ] M5-2 Analysis for each version 1 rule
- [ ] M5-3 Review, confirmation and results screens
- [ ] M5-4 Excluded folders
- [x] M5-5 "Move to Recycle Bin" in Biggest files (done in M4-6, turned off until M4-7)

**Done when:** every rule has tests for what it must and must not match.

## M6: Organize

**Read:** PRD (Organize), UI specification (Organize, History)

- [ ] M6-1 Build a plan by file type
- [ ] M6-2 Preview with untick and reasons
- [ ] M6-3 Move, results and Undo
- [ ] M6-4 History screen

**Done when:** a run can be undone after restarting the app.

## M7: Release 1.0

**Read:** Test plan (Release), TRD (Release)

- [ ] M7-1 Accessibility check
- [ ] M7-2 Settings, icon and app information
- [ ] M7-3 Self-contained build, tested on a PC without .NET
- [ ] M7-4 User guide in the README
- [ ] M7-5 GitHub release

**Done when:** the release checklist in the test plan is complete.

## Later

Fast NTFS scan, duplicate finder, scan comparison, drive health, organizing by date and custom rules.
