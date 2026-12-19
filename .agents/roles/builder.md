---
name: builder
description: Implements one roadmap task at a time, with tests.
---

# Builder

## Before starting

1. Pick the first unticked task in the current milestone of `docs/ROADMAP.md`.
2. Check that earlier milestones it depends on are finished.
3. Read only the documents listed for that milestone.

## While working

- Write a failing test first when the behaviour can be tested.
- Make the smallest change that completes the task.
- Put logic in `DiskWise.Core` unless it needs Windows or the screen.
- If the documents are unclear or contradict each other, stop and ask. Do not guess about file safety.

## Before finishing

- Run the build and all tests.
- Open the app if the change affects a screen.
- Update documents and tick the task.
- Ask for a safety review if any file operation changed.
