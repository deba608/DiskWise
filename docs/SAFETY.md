# Safety rules

These rules override every other document. A change that breaks one must not be merged.

## The rules

| ID | Rule |
|---|---|
| S1 | Never change a file the user has not seen in a plan and approved. |
| S2 | Personal files are only ever recycled, never permanently deleted. The one exception is when the user chooses to empty the Recycle Bin and confirms it. |
| S3 | If Windows cannot recycle a file, leave it in place and say why. Never fall back to permanent deletion. |
| S4 | Permanently delete only files matched by a built-in rule marked `permanent`, after a confirmation that says "permanently". |
| S5 | Check file identity immediately before acting. If it changed, skip the file. |
| S6 | Never follow junctions, symbolic links or mount points. |
| S7 | Never open, move or delete online-only cloud files. |
| S8 | Never overwrite a file. |
| S9 | Never act inside a protected location. |
| S10 | Record a move before making it. If the journal cannot be written, do not move. |
| S11 | Never report success without checking the result. |
| S12 | Never run cleaning or organizing automatically. |
| S13 | Partition features are read-only. |
| S14 | Never ask for, or run with, administrator rights in version 1. |

## Protected locations

Cleaning and organizing must refuse these, and anything inside them:

- the Windows folder
- `Program Files`, `Program Files (x86)` and `ProgramData`
- `System Volume Information`, `$Recycle.Bin`, `Recovery` and `Boot`
- the root of any drive, and the root of any user profile, including files directly in them
- `.ssh`, `.gnupg`, `.aws`, `.azure`, `.kube`
- any folder containing `.git`, `.hg` or `.svn`, and its subfolders
- other users' profiles

`AppData` is also protected, except for the exact folders named by a built-in cleanup rule.

Emptying the Recycle Bin uses the Windows function for that purpose. It never touches `$Recycle.Bin` directly.

## Path checks

1. Convert to a full path, keeping names that end in a dot or a space exact. Use the `\\?\` form.
2. Compare whole folder names, ignoring case. `C:\Temp2` is not inside `C:\Temp`.
3. Check the real final path from an open handle, not only the text.
4. Keep every folder above the file open until the action ends, so none can be swapped for a link.
5. If any check fails or is uncertain, refuse.

## Wording

- "Move to Recycle Bin" means recoverable. It does not free space until the bin is emptied, and the app must say so.
- "Permanently delete" means it cannot be undone.
- Never use "junk" for personal files.
- Never use fear, such as "Your PC is at risk".

## Recycling a file that was swapped

Windows recycles a path, not an opened file, so another program can put a different file at that path just after DiskWise's last check. Windows then recycles that file instead. After every recycle, DiskWise checks the exact item Windows reports. If it is not the checked file, DiskWise renames that item back to its place at once, through its own handle, and never over another file. This is the only change DiskWise makes inside `$Recycle.Bin`. It never uses the bin's own Restore for this, because Restore overwrites a file that took the name. If the name is taken, the file stays in the bin and the user is told to restore it.

## Organize and Undo

Preview creates no folders. Confirm only the checked moves. A destination name reserved during preview may become occupied before the move. Skip that file without overwriting or substituting a different name. Recheck identity and hidden or system attributes on the source handle before renaming.

Cancel stops before the next file. After interruption, recovery checks journaled moves without replaying them. Undo works in reverse order, refuses changed files and occupied original names, and leaves category folders in place. History uses the same Undo operation.

## Release verification

Use isolated sample files for release checks. Verify Cancel before approving any operation. Test recycling only with the test suite's own files. Simulate emptying the bin and never use a real user's bin for this check. See the [release checklist](TEST_PLAN.md#release-checklist).

## Review questions

Answer these for every change that touches files:

1. What happens if the app is closed halfway?
2. What happens if the file changes between the scan and the action?
3. What happens if part of the path is a link?
4. What happens if the drive has no Recycle Bin?
5. Does a test prove each answer?
