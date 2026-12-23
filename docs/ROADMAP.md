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
- [x] M4-6 Add "Move to Recycle Bin" to files on Space used (SP-8)
- [x] M4-7 Protect recycling from a file put in the checked file's place after the last check

**Done when:** every safety test passes. Nothing in M5 or M6 may start before this.

## M5: Clean

**Read:** Cleanup rules, PRD (Clean), UI specification (Clean)

- [x] M5-1 Rule loading and validation
- [x] M5-2 Analysis for each version 1 rule
- [x] M5-3 Review, confirmation and results screens
- [x] M5-4 Excluded folders
- [x] M5-5 "Move to Recycle Bin" in Biggest files (done in M4-6)

**Done when:** every rule has tests for what it must and must not match.

## M6: Organize

**Read:** PRD (Organize), UI specification (Organize, History)

- [x] M6-1 Build a plan by file type
- [x] M6-2 Preview with untick and reasons
- [x] M6-3 Move, results and Undo
- [x] M6-4 History screen

**Done when:** a run can be undone after restarting the app.

## M7: Release 1.0

**Read:** Test plan (Release), TRD (Release)

- [x] M7-2 Settings, icon and app information
- [x] M7-4 User guide in the README
- [x] M7-5 GitHub release

**Done when:** the release checklist in the test plan is complete.

The owner removed M7-1 (accessibility check) and M7-3 (test on a PC without .NET) on 22 December 2026. They were started but not finished, so 1.0.0 makes no claim about them. See [checks not completed](TEST_PLAN.md#checks-not-completed).

## M8: After 1.0

**Read:** PRD (Overview, Organize), Safety (Organize and Undo), TRD (Disks and partitions, Organize preview)

- [x] M8-1 Organize by the month a file was modified (OR-7)
- [x] M8-2 Show drive health on Overview (OV-6)

**Done when:** both work in the app, and by-month moves pass the same safety tests as by-type moves.

## M9: Guided home redesign

**Read:** [UI redesign](UI_REDESIGN.md), [M9 plan](M9_PLAN.md), UI specification (the screen being changed)

- [x] M9-1 Shared layout and styles, used first on History and Settings
- [x] M9-2 Home, replacing Overview
- [x] M9-3 Clean
- [x] M9-4 Organize
- [x] M9-5 Space used
- [x] M9-6 Whole-app check. The [test plan](TEST_PLAN.md#redesign-checks-m9-6) lists what was not checked

**Done when:** every screen matches the approved design, all safety tests still pass, and the owner has reviewed light and dark screenshots of each screen.

## Later

Duplicate finder, scan comparison and custom organizing rules. A fast NTFS scan needs administrator rights, which safety rule S14 rules out for version 1.
