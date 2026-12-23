# UI redesign: guided home

Status: approved by the owner on 23 December 2026. [M9 in the roadmap](ROADMAP.md#m9-guided-home-redesign) tracks the work, and [M9 plan](M9_PLAN.md) has the steps. [UX plan](UX_PLAN.md) and [UI specification](UI_SPEC.md) are updated as each screen lands.

## Why

Someone low on space should know what to do within seconds, and trust DiskWise with their files. Today:

- Overview shows data but no next step. A nearly empty drive gets the same card as the Windows drive.
- Lists waste space. Organize shows about five files at a time, and Clean gives empty groups full rows.
- Every page puts its buttons, status and tabs in different places. Clean's review is split across four tabs.
- "Permanent" is small grey text beside "Low risk".
- Pages that are empty or busy are mostly blank.

## Goals

1. Home answers "how much space do I have, and what can I do?" without scrolling at 1,100 x 720.
2. Every work page has the same three parts: header, list, action bar.
3. A user can always see whether files will be deleted permanently, recycled or moved before pressing anything.
4. At 1,100 x 720, Organize and Clean show at least eight rows.

## Not included

- New cleaning rules, file types or scan features. Only the presentation changes.
- Changes to how files are checked, removed, moved or undone. In `DiskWise.Windows`, only the history reader changes, to return its counts separately.
- Custom colours, fonts, packages, a tour or decorative motion.
- Ticking single files inside a Clean group. Groups are still approved as a whole.

## This would be a failure

- A confirmation, warning or skipped-item count becomes easier to miss.
- Home starts a scan or check by itself, or shows a size that was not measured.
- Keyboard use, high contrast or large lists get worse.

## Approaches considered

| Approach | Trade-off | Result |
|---|---|---|
| A. Guided home | Medium work. Partitions sit behind one extra click | Chosen by the owner |
| B. Map first | Striking, but empty until a scan, and Clean and Organize become secondary | Not chosen |
| C. Refined current layout | Least work, but Overview still gives no next step | Not chosen |

## Shared page layout

```text
+--------------------------------------------------------------+
| Title                       note        [Secondary] [Secondary]|  header
|--------------------------------------------------------------|
| list or content, fills the space and scrolls                 |  content
|--------------------------------------------------------------|
| What is selected, and what will happen       [Main action]   |  action bar
+--------------------------------------------------------------+
```

- **Header:** a 28 title, one short 12 note such as "Checked at 10:20", and secondary buttons on the right. The description line under each title goes away. On Home, "DiskWise changes nothing until you approve it." stays.
- **Content:** no card around lists. Rows are separated by a thin line. Rows are 40 high with one line of text, 56 with two.
- **Action bar:** always visible, on the neutral card background. The left side says what is selected and the effect. The right side holds the only accent button on the page.
- **Blocked action:** when another task stops the main action, the action bar says why, for example "Available when cleaning finishes". Today the button is only greyed out.
- **Page margin** stays 24. Spacing, type sizes, icons and theme brushes stay as in the UX plan.
- The narrow navigation below 1,000 wide, the busy dot, all shortcuts and the focus behaviour during scans stay.

### Colour

- Accent: the main button, selection and usage bars only.
- Caution and critical: always with an icon and words. Used for low space, and for the words "Deleted permanently".
- The accent stays on Cancel in confirmations, because Cancel is the default there.
- High contrast uses system colours with visible borders in place of tints.

## Home (now Overview)

All sizes and names in these sketches are made up.

```text
Home                              DiskWise changes nothing until you approve it.

Windows drive (C:)
120 GB free                                           of 500 GB
[Users########|Windows###|Program Files##|Other####|           ]
Users 210 GB  ·  Windows 40 GB  ·  Program Files 30 GB  ·  Other 100 GB
Scanned at 10:15                                      [See space used]

What you can do
  Clean temporary files    800 MB found, checked at 10:20      [Review]
  Organize Downloads       Preview first. You can undo it.     [Preview]

Other drives
  D:  Photos          300 GB free of 1 TB      [#######---]    [See space]

> Disk 0  Example SSD, 512 GB. Health: Windows reports no problems.
```

- The large drive is the one holding Windows. The free space is the biggest text on the page, at 28.
- **Before a scan** the bar has one part, used space. The line under it says "Scan to see what is using this space", and the button is "Scan C:". Pressing it opens Space used and starts the scan.
- **After a scan in this session** the bar shows the three biggest items in the drive's root, then "Other". Other is used space minus those three, so it includes space that was not accounted for. Results are not saved between sessions.
- **Clean row:** "Not checked yet" with [Check]; "Checking..." with [Open]; "800 MB found" with [Review]; "Nothing to clean" with [Check again]; "Cleaned at 11:50" with [Check again]. The size is the total of the groups ticked by default. If only other groups have files, it says "3 GB to review" with [Review]. The Recycle Bin is not counted. A cancelled or failed check, or a change to excluded folders, returns to "Not checked yet". [Check] opens Clean and starts the check. No button on Home deletes or moves anything.
- **While a scan runs** the line under the bar says "Scanning..." and the button is [Open]. A cancelled or failed scan keeps the last result, if there is one.
- **Problems:** a drive without a size says "Size not available" and has no bar. If drives or partitions cannot be read, today's message appears under the title.
- **Organize row:** [Preview] opens Organize for Downloads and starts the preview.
- **Other drives** are ordered by least free space first when one is low, otherwise by letter. The section is hidden when there are none.
- **Disk line** opens to show today's partition map and explanations. It starts closed, and starts open if Windows reports a warning. Each physical disk gets its own line.
- **Low space:** below 15% free, "Low on space" appears beside the number with a caution icon. Below 5%, "Very low on space" with a critical icon.
- **Main button:** [Review] when the check found files, otherwise the scan button when there is no scan. Only one is accented.

## Space used

- Header: "Space used on C:", the scan time, [Change] and [Scan again]. [Change] opens a menu of drives, earlier folders and "Choose folder...".
- The four views stay: Folders, Biggest files, File types, Apps.
- "Up" and the path sit on one line above the list. The list and treemap stay side by side with the same selection.
- `pagefile.sys`, `hiberfil.sys` and `swapfile.sys` in a drive root get a second line: "Windows manages this file. Leave it alone."
- "Not accounted for" and unreadable folders appear as a line under the list with "Why?", which opens today's explanation. The amounts are always visible.
- Action bar: the selected name, size and share, [Move to Recycle Bin], [Show in File Explorer] and [Open folder]. For a file, [Show in File Explorer] is the main action and [Open folder] is hidden. File types has no actions, so its bar shows only the total. Apps shows [Open Installed apps].
- **Empty:** "See what is using C:", one sentence saying a scan only reads, and [Scan C:].
- **Scanning:** a centred panel with "50 GB read of 380 GB used", the number of files, the current folder on one trimmed line, a moving bar with no percentage, and [Cancel]. For a chosen folder, only the amount read is shown.

## Clean

```text
Clean                                Checked at 10:20      [Check again]

(!) Deleted permanently
[x] Temporary files     Left by apps over three days ago   2,100 files  300 MB  v
[x] Edge cache          Sites may load more slowly once    5,400 files  500 MB  v
[ ] Picture previews    Windows rebuilds these             15 files      26 MB  v

Moved to the Recycle Bin
[ ] Old installers      In Downloads for over 30 days      18 files     3.4 GB  v

Recycle Bin
    1,204 items, 5.1 GB on all drives                          [Empty...]

6 groups have nothing to clean. 2 of them have skipped locations.    [Show]
----------------------------------------------------------------------------
800 MB selected. Permanent, cannot be undone.          [Review and clean...]
```

- Groups sit under the heading that says what will happen to them. This replaces the "Permanent" and "Recycle" labels.
- Low risk is the normal case and is not labelled. Other groups say "Review first".
- A group opens in place to show its exact files. This replaces the Files tab. Notes about skipped locations appear inside the opened group, with a small caution icon on its row.
- The Recycle Bin gets its own button, because emptying it cannot be combined with other groups. It uses today's confirmation. This removes the "Select the Recycle Bin separately" message.
- Empty groups fold into one line, which also says how many of them have skipped locations. A group waiting on a browser stays visible: "Close Chrome to clean this".
- "Excluded folders (2)" is a link in the header that opens Settings. The list is edited only there.
- The action bar always states the effect: "Permanent, cannot be undone", "Goes to the Recycle Bin", or both amounts when mixed.
- **Confirmation** wording and the default Cancel button do not change.
- **Result** replaces the list: what was permanently deleted, recycled and skipped, the estimated space freed, and skipped files grouped by reason. Each group opens to show its files. [Check again] is the main action.
- **Empty:** what Clean looks for, that checking changes nothing, and [Check for files].

## Organize

```text
Organize Downloads                     [Change folder v] [Sort by: Type v]

[x] Documents            31 files                                      v
[-] Images               21 files, 20 selected                         ^
      [x] holiday.jpg
      [ ] receipt.png
      [x] photo.jpg       Becomes photo (2).jpg
12 files stay where they are                                      [Show]
----------------------------------------------------------------------------
51 files will move. You can undo this later.                [Move files...]
```

- Files are grouped by destination folder, closed at first. The folder tick box selects all, some or none.
- Files that stay fold into one line that opens to show each reason.
- **Change folder** offers Downloads, Desktop and "Choose folder...". Changing the folder or order clears the preview, and [Preview] becomes the main action.
- **Result** replaces the list: moved, skipped with reasons, and [Undo] in the action bar.
- **Empty:** what will happen, that Preview moves nothing, and [Preview].

## History

- One row per run: icon, "Organized 52 files" or "Cleaned 7,500 files", the date, and skipped counts on the second line. [Undo] shows only when possible.
- Clean runs say "Permanent" or "In the Recycle Bin". The full explanation appears once at the top, not on every row.
- Refresh moves to the header. There is no action bar.
- **Empty:** "Runs appear here after you clean or organize", with no button.

## Settings

- Three groups: Appearance, Excluded folders, About. "Exclude a folder..." sits beside its heading. The list is only as tall as its content. There is no action bar.

## Confirmations

The window keeps its wording, order, default and keyboard behaviour. Permanent deletion gains a critical icon beside the question.

## Accessibility

- An opened group announces its state, count and size. Opening and closing works with Left, Right and Enter. Space ticks the focused row, as today.
- Headings are marked for screen readers. Status changes are announced once, not on each progress update.
- Rows grow with Windows text scaling. Nothing is cut off at 200% or at 900 x 600. In narrow windows, header notes move under the title before buttons shrink.
- Text meets 4.5:1 contrast. Treemap labels are checked in both themes.
- Opening a group may fade over 150 ms, and is instant when Windows animations are off.

## Notes for building

- Shared styles for the header, rows, headings and action bar go in one resource dictionary loaded by the app. Views stop defining their own copies.
- Clean and Organize show one flat, virtualized list of group rows and file rows. Nested lists would load every file, and a group can hold thousands.
- Grouping, counts, Home text and blocked reasons live in view models, so they can be tested without a window.
- The page named "Overview" becomes "Home". Update `scripts/verify-portable.ps1`, which looks for the old name, in the same change.
- Clean results are plain text lines today. Grouping them by reason needs the outcome and reason kept with each path.
- History rows need separate counts. Older saved runs must still open.
- Update the README, cleanup rules and any other document that names Overview or **Clean > Excluded folders** in the same change as the screen.
- Internal class names may stay.

## Build order

Each step is one roadmap task with tests, screenshots in light and dark, and the owner's review before the next.

1. Shared layout and styles, used first on History and Settings
2. Home
3. Clean
4. Organize
5. Space used
6. Whole-app check: keyboard, high contrast, 900 x 600, and 100%, 150% and 200% scaling

## Checks

- A person who has not seen the app can say how much space is free and what to do next within 10 seconds of opening it.
- The same person can say what **Review and clean** would do before pressing it.
- All current tests pass. New tests cover grouping, partial selection, Home states, mixed actions and blocked reasons.
- A Clean list of 100,000 files opens and scrolls without freezing.
