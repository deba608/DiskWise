# UI specification

## Style

Calm, plain and native to Windows 11. Sizes, colours, text and motion are in the [UI and UX plan](UX_PLAN.md). No scores, alarms or animated gauges.

## Window

```text
+----------------------------------------------------------+
| DiskWise                                        _  []  X |
+-----------------+----------------------------------------+
| Home            |                                        |
| Space used      |            Current screen              |
| Clean           |                                        |
| Organize        |                                        |
|                 |                                        |
| History         |                                        |
| Settings        |                                        |
+-----------------+----------------------------------------+
```

Smallest size: 900 x 600.

## Home

```text
Home                              DiskWise changes nothing until you approve it.

Windows drive (C:)
90 GB free                                             110 GB used of 200 GB
[Users########|Windows###|Games##|Other#|                                  ]
Users 60 GB   Windows 30 GB   Games 10 GB   Other 10 GB
Scanned at 10:15                                            [See space used]

What you can do
Clean temporary files    800 MB found, checked at 10:20             [Review]
Organize Downloads       Preview first. You can undo it.           [Preview]

Other drives
Data (D:)       49 GB free   [#---------------]  1 GB used of 50 GB  [See space]

> Disk 0, Sample SSD, 256 GB. Health: Windows reports no problems.
```

- Opening Home reads the drives. It never starts a scan or a check. `F5` reads the drives again.
- Before a scan, the bar shows only used and free space, and the button is "Scan C:". It opens Space used and starts the scan. After a scan, the bar shows the three biggest items in the drive's root and "Other", which is never below zero.
- The bar is read aloud as one sentence. On a low drive it uses the caution or critical colour, next to an icon and words.
- The Clean row follows the Clean page: "Not checked yet", "Checking…", a size found, "Nothing to clean", "Cleaning…" or "Cleaned at 11:50". The Recycle Bin is not counted. If nothing was found but a location was skipped, it says so.
- One button at most uses the accent colour: Review when files were found, otherwise Scan when there is no scan.
- No button on Home deletes or moves a file. Preview chooses Downloads, unless Organize is busy or already shows a preview or result.
- Low drives come first under "Other drives". The section is hidden when there are none.
- Each disk opens to show its partitions. It is open at first only when Windows reports a warning or a problem.
- Partition widths follow size, with a minimum width so small ones stay visible. State that widths are not exact.
- Selecting a partition shows type, size and one plain sentence. Example for Recovery: "Windows uses this to repair itself. Leave it alone."

## Space used

```text
Space used on C:            Scanned 171.0 GB at 14:05  [Change v] [Scan again]

[ Folders ] [ Biggest files ] [ File types ] [ Apps ]

[Up]  C: \ Users \ Name \
  Name              Size      Share     |  +-----------+------+
  AppData          48.2 GB     61%      |  |           |      |
  Videos           12.0 GB     15%      |  |  AppData  |Videos|
  Downloads         9.1 GB     11%      |  +-----------+------+
12.0 GB not accounted for · 14 folders could not be read              Why? v

AppData, 48.2 GB, 61% of this folder
              [Move to Recycle Bin] [Show in File Explorer] [Open folder]
```

- Change lists the drives, folders chosen earlier and "Choose folder…". Choosing one shows its last scan and does not start a new one.
- The list and treemap always show the same folder and selection.
- The treemap shows the 60 biggest items. The rest share one tile named "Everything else".
- `pagefile.sys`, `hiberfil.sys` and `swapfile.sys` in the root of a drive carry a second line: "Windows manages this file. Leave it alone."
- What the totals leave out is always visible under the list: space not accounted for, unreadable folders, online-only items and approximate sizes. "Why?" opens the explanation.
- The bar describes the selection and belongs to the open view:
  - Folders: "Open folder" is the main action for a folder. For a file it is hidden and "Show in File Explorer" is the main action.
  - Biggest files: the same file actions.
  - File types: only the total.
  - Apps: "Open Installed apps", which opens the Windows settings page. The tab says sizes are estimates reported by each app.
- "Move to Recycle Bin" works on one file at a time and asks first. For a file that must be left alone, such as one in a protected location, it explains why instead of asking. While another page is changing files the bar says when it is available again.
- Before the first scan the page says what a scan finds, and that it only reads. The main action is "Scan C:", or "Scan this folder".
- While scanning, show the amount read, compared with the used space of a drive, the number of files, the current folder and "Cancel". Do not show a percentage.

## Clean

```text
Clean                       Checked at 10:20  [Check again] [Excluded folders (2)]

(!) Deleted permanently
[x] Temporary files                               2,100 files   300 MB  v
    Apps left these files in Temp over three days ago.
[ ] Picture preview cache   Review first             15 files    26 MB  v
    Windows rebuilds previews when you open a folder.

Moved to the Recycle Bin
[ ] Old installers          Review first             18 files   3.4 GB  v
    Review installers downloaded over 30 days ago before recycling them.

Recycle Bin
    1,204 items, 5.1 GB on all drives                          [Empty...]

6 groups have nothing to clean. 2 of them have skipped locations.       v
--------------------------------------------------------------------------
300 MB selected. Permanent, cannot be undone.          [Review and clean...]
```

- Groups sit under the heading that says what will happen to them. "Review first" marks groups that are not low risk.
- A group opens in place to show its exact files, after a note about anything skipped. One virtualized list holds every line.
- Groups with nothing to clean fold into one line. A group waiting for a browser stays visible: "Close Chrome to clean this."
- The Recycle Bin has its own button and confirmation. It is never emptied together with other groups.
- The bar states the effect: "Permanent, cannot be undone.", "Goes to the Recycle Bin.", or both amounts. If another task blocks cleaning, it says "Available when organizing finishes."
- "Excluded folders" opens Settings, the only place to edit them.
- Before a check, the page says what Clean looks for, and the main button is "Check for files". During a check or clean, it shows progress and Cancel.
- `Space` ticks the chosen group, `Right` or `Enter` opens it, `Left` closes it or goes back to it from a file. `Enter` on the Recycle Bin asks before emptying it. The choice and focus stay in place when a group opens.

Confirmation:

> **Permanently delete 4,210 temporary files (2.1 GB)?**
> This cannot be undone.
> [Cancel] [Permanently delete]

- Cancel is the default button.
- If both actions are selected, list permanent and Recycle Bin items separately.
- Results replace the groups: deleted, recycled, skipped by reason, not processed after a cancel, and not confirmed. The estimated space freed is above them. Each line opens to show its files.

## Organize

```text
Organize Downloads                       [Change folder v]  Sort by [Type v]
C:\Sample\Downloads

[x] Documents                                                  31 files  v
[-] Images                                       21 files, 20 selected  ^
      [x] holiday.jpg
      [ ] receipt.png
      [x] photo.jpg      Becomes photo (2).jpg
12 files and 2 folders stay where they are.                              v
--------------------------------------------------------------------------
51 files will move. You can undo this later.                [Move files...]
```

- Files are grouped by the folder they would go to, closed at first. One virtualized list holds every line.
- The tick box of a group shows all, some or none. Pressing it when some are ticked selects every file. The next press clears them.
- Everything that stays folds into one line. It opens to show each item with its reason.
- "Change folder" offers Downloads, Desktop and "Choose folder...". Changing the folder or order clears the preview.
- Preview is the main button until files can move. Then it is "Move files...", which asks first.
- If another task blocks moving, the bar says, for example, "Available when cleaning finishes."
- Results replace the groups: moved, skipped by reason, not moved after a cancel, and not confirmed. Each line opens to show its files. Undo is in the bar and also in History.
- Keys work as in Clean. `Space` ticks a group or a file.

### Folders

| Folder | File types |
|---|---|
| Images | jpg, jpeg, png, gif, bmp, webp, heic, svg, tif, tiff |
| Videos | mp4, mkv, mov, avi, wmv, webm, m4v |
| Music | mp3, wav, flac, m4a, aac, ogg, wma |
| Documents | pdf, doc, docx, xls, xlsx, ppt, pptx, txt, rtf, csv, odt, ods, epub |
| Archives | zip, rar, 7z, tar, gz |
| Installers | exe, msi, msix, appx |

Files of any other type stay where they are, whichever order is chosen.

**Sort by** offers Type and Month modified. By month, the same supported files go into folders such as `2025-03`, using the local modified date. A file with no usable date, or one before 1980, stays where it is. Changing the order clears the preview.

Folders are created inside the folder being organized.

## History

List local runs newest first. Each row has an icon, a title such as "Organized 52 files" or "Cleaned 7,500 files", the date, and one line with the counts that are not zero: permanent, in the Recycle Bin, restored, and skipped or unconfirmed. Organize rows also show the folder.

One line above the list says that permanent deletions cannot be undone and that recycled files are restored from the Windows Recycle Bin. Show Undo for runs with outstanding moves. It opens Organize for confirmation and per-file results. Refresh, in the header, reads the journals again. A run that cannot be read says so and shows no date.

## Settings

Three groups: Appearance, Excluded folders and About.

- Theme: system, light or dark
- Excluded folders, with "Exclude a folder…" beside the heading. The list is only as tall as its content
- About shows the app icon, version and Windows platform, and opens the log folder. High contrast takes priority over Light and Dark.
- Settings and Clean share the same excluded folders. An edit clears the current Clean preview.

## Every screen needs

- **Empty state:** what the screen does and one button to start.
- **Working state:** progress and Cancel.
- **Partial state:** what could not be done, and why.
- **Error state:** plain words and a next step.

## Accessibility

- Everything works by keyboard, with visible focus.
- Every control has a name for screen readers.
- Colour is never the only signal. The treemap always has the list beside it.
- Text respects Windows text scaling, and high contrast themes work.
