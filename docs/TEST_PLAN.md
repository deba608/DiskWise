# Test plan

## Ground rules

- Tests that change files work only inside a new temporary folder that they create.
- Tests never use the real Downloads, Desktop, browser profiles or Recycle Bin contents belonging to the user.
- Recycling tests recycle only their own uniquely named files.
- A test that cannot run on a machine reports "skipped" with a reason. It never passes silently.
- Every fixed bug gets a test that failed before the fix.

## Scanner

| Case | Expected |
|---|---|
| Normal nested folders | Totals equal the sum of the files |
| Two hard links to one file | Counted once |
| Junction pointing to a parent folder | Not entered, scan finishes |
| Junction pointing outside the folder | Contents not counted |
| Folder without permission | Counted as unreadable, scan continues |
| Path longer than 260 characters | Scanned |
| Name ending in a dot or space | Shown exactly |
| File removed during the scan | No crash |
| Sparse or compressed file | Allocated size used |
| Cancel | Stops within 1 second, with no partial result shown as complete |

Online-only files are checked by hand with OneDrive: scanning must not download anything.

## File operations

| Case | Expected |
|---|---|
| File changed after the plan | Skipped as "changed" |
| File replaced by another with the same name | Skipped as "changed" |
| Parent folder replaced by a junction | Refused |
| File in a protected location | Refused |
| `C:\Temp2` when only `C:\Temp` is allowed | Refused |
| File named `a.` next to a file named `a` | Only the chosen file is affected |
| File in use | Skipped as "in use" |
| Recycling not possible | File stays, reason shown |
| File replaced after the last check, before recycling | The replacement is put back in its place, and nothing is reported as success |
| As above, and the name is taken again before the put back | Nothing is overwritten, the replacement stays in the bin, and the user is told to restore it |
| Destination already exists | Number added, nothing overwritten |
| Destination appears after the preview | Nothing overwritten |
| Journal cannot be written | Nothing moves |
| App stops between planning and moving | Recovered at next start |
| App stops between moving and recording | Recovered at next start |
| Undo when the file was edited | File left in place, reason shown |
| Undo when the original path is taken | File left in place, reason shown |

## Cleanup rules

For each rule, test a matching file, a file that is too new, a file outside the folder, a link inside the folder, a missing folder and a running browser where it applies.

Also verify that the embedded catalog rejects unknown IDs, redirected roots and weakened match conditions. Test the Recycle Bin with simulated empty and nonempty totals and a fake remover. Never empty the machine's bin in a test.

Check that a redirected Downloads folder is excluded from permanent cleanup. Only original subfolders left empty by the selected files may be removed. Keep replaced folders, nonempty folders and rule roots. Changing exclusions invalidates the preview. Verify mixed confirmation, cancellation and partial results.

## Organizer

Test each file type, uppercase extensions, files without an extension, hidden files, shortcuts, unfinished downloads, `desktop.ini`, and a second run on an already organized folder. The second run must propose no moves.

Verify that Preview creates no folders, that existing and proposed names are both reserved, and that a linked destination is refused. Use isolated temporary folders for every move.

Test a file hidden or edited after preview, a declined confirmation and an unticked file. Open the saved journal with a fresh history reader and mover. Verify that a completed reversal disables Undo, a partial reversal remains retryable, and a Clean run never enables Undo.

For a manual restart check, organize sample files in a new temporary folder. Close DiskWise, reopen it and use History to undo the run. Check the original names and contents, then refresh History.

## Manual checks

The automated confirmation check reads the WPF automation name, help text, initial focus and default button. On a keyboard, focus both a Clean group and an Organize row. Space must toggle an available item once and leave disabled items alone. Confirm with Narrator that repeated buttons identify the drive, folder or run.

- Compare the Overview with Windows Disk Management.
- Use every screen with only the keyboard.
- Use Narrator on the Clean confirmation.
- Check light, dark and high contrast themes.
- Check 100%, 150% and 200% display scaling.

## Release checklist

- [x] All automated tests pass
- [ ] All manual checks pass
- [ ] Tested from a standard, non-administrator account
- [ ] Tested on a PC without .NET installed
- [ ] No network traffic seen while using every screen
- [x] Known limits are listed in the [release notes](RELEASE_NOTES.md)

### 1.0.0 candidate evidence

The Release build passed with no warnings. All 324 tests passed. The ZIP checksum matched after packaging. With the .NET root variables pointed at an empty location, the extracted app loaded its own coreclr.dll. Windows UI Automation selected all six screens. Settings was inspected with light and dark themes. TCP endpoint samples showed no connections during navigation.

This machine has .NET installed and the account belongs to Administrators with an unelevated token. The local checks do not establish compatibility with a clean PC or a standard account. Repeat with the same ZIP on Windows 11 x64 without .NET 10 installed, from a standard account. Complete the manual checks above and monitor network activity throughout all workflows, including short-lived and UDP traffic.
