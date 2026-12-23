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

## What's using space

```text
[ C: v ]  [ Choose folder... ]  [ Scan ]
Scanned 171.0 GB at 14:05. Not accounted for: 12.0 GB.

[ Folders ] [ Biggest files ] [ File types ] [ Apps ]

C: > Users > Name
  Folder            Size      Share     |  +-----------+------+
  AppData          48.2 GB     61%      |  |           |      |
  Videos           12.0 GB     15%      |  |  AppData  |Videos|
  Downloads         9.1 GB     11%      |  +-----------+------+
```

- The list and treemap always show the same folder and selection.
- The treemap shows the 60 biggest items. The rest share one tile named "Everything else".
- File actions: "Show in File Explorer" and "Move to Recycle Bin". The second works on one file at a time and asks first. For a file that must be left alone, such as one in a protected location, it explains why instead of asking.
- The Apps tab says sizes are estimates reported by each app. Its button opens the Windows "Installed apps" settings.
- While scanning, show files counted, the current folder and "Cancel". Do not show a fake percentage.

## Clean

```text
  [ Check for files ]

[x] Temporary files     2.1 GB    4,210 files   Low risk    [View files]
    Left behind by apps. Nothing from the last 3 days.
[ ] Old installers      3.4 GB       18 files   Review      [View files]
    Downloaded over 30 days ago. Goes to the Recycle Bin.

Selected: 2.1 GB                                   [ Clean... ]
```

Confirmation:

> **Permanently delete 4,210 temporary files (2.1 GB)?**
> This cannot be undone.
> [Cancel] [Permanently delete]

- Cancel is the default button.
- If both actions are selected, list permanent and Recycle Bin items separately.
- Results show the space freed, items moved to the bin, and skipped items grouped by reason.

## Organize

```text
[ Downloads ] [ Desktop ] [ Choose folder… ]   [ Preview ]

[x] holiday.jpg        ->  Images\holiday.jpg
[x] report.pdf         ->  Documents\report.pdf
[x] report.pdf (copy)  ->  Documents\report (2).pdf     Name exists

42 files will move. 6 left alone (why?)            [ Move files ]
```

After moving: "42 files moved. [Undo]". The same Undo is available in History.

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
