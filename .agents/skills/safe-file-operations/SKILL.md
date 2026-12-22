---
name: safe-file-operations
description: Write or change code that deletes, recycles, moves or restores user files. Use for any work on IFileRemover, IFileMover, the journal or undo.
---

# Safe file operations

Read `docs/SAFETY.md` and the "Removing files", "Moving files and undo" and "File identity" sections of `docs/TRD.md` first.

## Order of work for each file

1. Confirm the file belongs to the approved plan.
2. Convert the path to its exact full form.
3. Open it without following links.
4. Check the real path against allowed and protected locations.
5. Check that its identity matches the plan.
6. Refuse online-only files by their attributes. Do not open their contents.
7. For a move, write and flush the journal entry.
8. Act once. Do not try a stronger method if it fails.
9. Check the result on disk.
10. Record the outcome and reason.

## Common mistakes

| Mistake | Result |
|---|---|
| Recycling with `IFileOperation` | Windows deletes a file that is too big for the bin permanently |
| `path.StartsWith(root)` | `C:\Temp2` is treated as inside `C:\Temp` |
| `Path.GetFullPath` on names ending in a dot or space | A different file may be affected |
| Checking only the last part of the path for links | A parent junction can redirect the action |
| Treating "not found" as "already deleted" | A failure is reported as success |
| Writing the journal after moving | Undo is lost if the app stops |

## Tests

Add or update the matching cases in the "File operations" table of `docs/TEST_PLAN.md`. Then follow `.agents/roles/safety-reviewer.md`.
