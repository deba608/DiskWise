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

The automated confirmation check reads the WPF automation name, help text, initial focus and default button. On a keyboard, focus both a Clean group and an Organize group or file. Space must toggle an available item once and leave disabled items alone. Confirm with Narrator that repeated buttons identify the drive, folder or run.

- Compare the partitions on Home with Windows Disk Management.
- Use every screen with only the keyboard.
- Use Narrator on the Clean confirmation.
- Check light, dark and high contrast themes.
- Check 100%, 150% and 200% display scaling.

## Release checklist

- [x] All automated tests pass
- [x] Known limits are listed in the [release notes](RELEASE_NOTES.md)

### Checks not completed

The owner removed these from the 1.0.0 checklist. They have not passed. The 1.1.0 verification below does not repeat them.

- All manual checks, including Narrator, high contrast and Windows display scaling
- A standard, non-administrator account
- A PC without .NET installed
- Network traffic during Organize moves, Undo and an approved Clean

### 1.1.0 verification

- Release built with zero warnings. All 440 tests passed, including 71 Core, 199 Windows and 170 App tests.
- The [portable check](../scripts/verify-portable.ps1) matched both checksums. The ZIP extracted and loaded its bundled `coreclr.dll`; the single-file exe loaded its bundled native runtime from the temporary extraction folder. Both selected all six screens through Windows UI Automation. This was a local smoke test only: a clean PC, a standard account and a PC without .NET installed were not checked for 1.1.0.
- Redesign screenshots and keyboard checks are recorded under [redesign checks](#redesign-checks-m9-6). The missing checks there still apply.

### 1.0.0 verification

- Release built with zero warnings. All 325 tests passed, including 65 Core, 66 App and 194 Windows tests.
- The [portable check](../scripts/verify-portable.ps1) matched the ZIP checksum, verified that DiskWise loaded the extracted `coreclr.dll` and selected all six screens through Windows UI Automation. A corrupt sample failed before extraction. The clean-machine check rejected this unelevated administrator account.
- Keyboard navigation reached all six screens. The Overview disk label exposed the disk number, model and capacity. Six partition sizes matched Windows storage commands. Compare the layout visually with Disk Management as well.
- Settings was inspected in light and dark themes. With sample data, Clean exposed the question and irreversible action to UI Automation and focused Cancel. Narrator announced Cancel. Verify the full spoken warning and repeated controls. WPF renders at three scales do not cover actual Windows scaling or contrast themes.
- No TCP endpoints appeared in samples. A launch-to-exit trace during keyboard navigation recorded no managed socket, DNS, HTTP, TLS or QUIC events. A loopback control recorded two socket events. Neither trace lost events. Native traffic and full workflows still need system-level monitoring.
- A second run polled the native TCP and UDP owner tables 13,200 times over seven minutes. It covered a drive scan, a Clean check and a visit to all six screens. DiskWise owned no endpoints, and one-second samples found no Windows socket, HTTP or DNS library loaded. A control process with one TCP and one UDP socket appeared in every poll. Organize moves, Undo and an approved Clean were not covered, and polling can miss very short connections.
- Keyboard checks on Overview, Space used, Clean and Settings were partial. Space toggled an available Clean group once and left a disabled group alone. In 1.0.0, starting Scan or Check for files, or opening Space used from a drive, moves focus to the window, so the next Tab starts at the menu. This is fixed in the source after 1.0.0: focus moves to Cancel, then returns to the button, and a newly opened page receives focus. Organize, History, the confirmation and Narrator were not checked in this run.

### Redesign checks (M9-6)

Checked on one PC with the M9 build:

- **Keyboard:** every control on Home, Space used, Clean and Organize was reached with Tab. Arrows, Space, Enter, Left, Right, Backspace, Delete, `Ctrl+1` to `Ctrl+4`, `F5` and `Esc` worked. A group waiting on a browser could not be ticked. Each confirmation opened with focus on Cancel.
- **Faults found and fixed:** Tab reached the bottom bar before the list. After `Esc` on a confirmation nothing had focus, so shortcuts did nothing until Tab was pressed. The treemap used tints in high contrast.
- **Themes and size:** all pages were seen in light, dark and one high contrast theme. All six were seen at 900 x 600.
- **Scaling:** all pages looked the same at 100%, 150% and 175% at 900 x 600, with nothing cut off.
- **Contrast:** treemap labels measured at least 5.9:1 in light and dark. Secondary text is about 6:1 in light and 12:1 in dark.
- **Rows:** Clean shows eight whole rows at 1,100 x 720. Organize shows eight at 900 x 600.
- **Portable build:** the portable check passed on the same PC. It was not repeated on a clean PC.

Differences from the [design](UI_REDESIGN.md):

- One-line rows in Organize are about 51 high, not 40.
- DiskWise does not follow the separate Windows text size setting. It follows display scaling.
- The Home usage bar keeps shaded parts in high contrast. The name and size of each part are written under it.

Not checked:

- 200% scaling. The test screens offer up to 175%.
- Narrator, other high contrast themes, and History with a run that can be undone.
- Emptying the Recycle Bin.
- Whether a person who has not seen the app can say within 10 seconds how much space is free and what to do next.

### Repeat on a clean PC

Use a fresh Windows 11 x64 desktop without modern .NET installed. Sign in with a standard account outside Administrators. Copy the verification script, your chosen download (the single-file EXE or the portable ZIP) and its matching checksum into one folder. Run from that folder in 64-bit Windows PowerShell.

```powershell
powershell -NoProfile -File .\verify-portable.ps1 -Exe .\DiskWise-1.1.0-win-x64.exe -RequireCleanMachine
```

For the portable ZIP, use `-Zip .\DiskWise-1.1.0-win-x64.zip` instead. The script checks common runtime locations, launches the app and closes that instance after navigating all six screens. For the ZIP it extracts into a temporary folder; both downloads leave their runtime files under `%TEMP%\.net\DiskWise` for inspection. Record the SHA-256, Windows build and results without personal paths. Only tick the environment checks after confirming the PC configuration and a successful run. Complete the manual checks above using disposable sample files and monitor short-lived connections and UDP throughout.
