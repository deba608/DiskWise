# UI and UX plan

This plan covers how DiskWise looks, feels and flows. [UI specification](UI_SPEC.md) covers what each screen contains.

## Style choice

**Chosen: Windows 11 style, with generous spacing and few elements on each screen.**

| | Windows 11 style | macOS style |
|---|---|---|
| Feels familiar to the app's users | Yes | Less so. Window buttons move to the left |
| Window snapping, themes and high contrast | Built in | Would need custom work |
| Controls | Come with WPF | Must be drawn and maintained by hand |
| Trust when deleting files | Looks like part of Windows | Can look like an imitation |
| Appearance | Clean | Clean |

What we borrow from macOS is restraint: more white space, short text and one main action per screen. We do not copy its window buttons, fonts or icons.

## Experience goals

1. **Understand in 10 seconds.** The first screen answers "am I running out of space, and where?"
2. **Never surprise.** Every change is shown before it happens.
3. **Always a way back.** Undo, Cancel or a clear "this cannot be undone".
4. **Plain words.** No technical term without a short explanation.

## Main journeys

### Find what uses space

```text
Home -> choose a drive -> Scan -> biggest folders -> open a folder
         -> select a file -> Show in File Explorer, or Move to Recycle Bin
```

The user should need no instructions. Results stay available when they visit another screen.

### Free some space

```text
Clean -> Check for files -> review groups -> open a group (optional)
      -> Review and clean -> confirm -> result
```

Checking never deletes. The result separates permanent and recycled counts. Space freed is an estimate and excludes recycled files.

### Tidy a folder

```text
Organize -> choose a folder -> Preview -> open a group and untick files (optional) -> Move files -> confirm
         -> result with Undo
```

### Undo later

```text
History -> choose a run -> Undo -> confirm in Organize -> review anything not restored
```

## First launch

Open directly on Home. No tour, account or sign-up. Show one line: "DiskWise changes nothing until you approve it."

Do not scan automatically. Drive and partition sizes appear without a scan.

## Navigation

- A fixed list on the left: **Home**, **Space used**, **Clean**, **Organize**. **History** and **Settings** sit at the bottom.
- The current page has an accent bar and a highlighted background.
- Below 1,000 pixels wide, show icons only, with names as tooltips.
- A scan continues if the user changes page. The list shows a small dot on the page's icon.
- Cleaning or moving files blocks other file actions until it finishes.

## Visual system

### Layout

| Item | Value |
|---|---|
| Default window | 1,100 x 720 |
| Smallest window | 900 x 600 |
| Navigation width | 220, or 48 with icons only |
| Page margin | 24 |
| Spacing steps | 4, 8, 12, 16, 24, 32 |
| Corners | 8 for cards, 4 for controls |
| List row height | 40 |
| Smallest click target | 32 x 32 |

Sizes are device-independent, so Windows scaling applies.

### Text

Font: Segoe UI Variable, falling back to Segoe UI.

| Use | Size | Weight |
|---|---|---|
| Page title | 28 | Semibold |
| Section title | 20 | Semibold |
| Body and lists | 14 | Regular |
| Notes | 12 | Regular |

Line up sizes such as "12.0 GB" on the right so they are easy to compare.

### Colour

Use theme colours only. Do not write fixed colours in screens.

| Role | Colour | Used for |
|---|---|---|
| Accent | The user's Windows accent | Selection, usage bars, main button |
| Neutral | Theme greys | Backgrounds, borders, secondary text |
| Caution | Theme caution | Less than 15% free, skipped items |
| Critical | Theme critical | Less than 5% free, permanent deletion |
| Success | Theme success | Finished actions only |

- A normal usage bar uses the accent, even at 80% full. It changes only at the warning limits.
- The treemap uses shades of the accent. Size carries the meaning, and labels name the folders.
- Always pair a status colour with an icon or words.

### Icons

Use Segoe Fluent Icons, included with Windows 11. Icons support labels and do not replace them, except in the narrow navigation.

### Motion

- Page changes and progress only, at 150 to 200 milliseconds.
- No animated counting, bouncing or celebration.
- Turn motion off when Windows animation effects are off.

## Shared components

| Component | Used on | Notes |
|---|---|---|
| Page layout | Home, Clean, Organize, History and Settings, then every page during M9 | Title, a short note and secondary buttons at the top. The main action sits in a bar at the bottom |
| Usage bar | Home | The Windows drive in parts. Read aloud as one sentence |
| Drive row | Home | Name, bar, used, free, and a button to view space |
| Partition map | Home | Keyboard selectable. Each block shows its name and size as text |
| Folder list | Space used | Sortable and virtualized |
| Treemap | Space used | Always shown with the list |
| Grouped list | Clean, Organize | Headings, groups with a tick box, and the files of opened groups, in one virtualized list |
| Move preview | Organize | Grouped by new folder, with a note for new names and one line for what stays |
| Progress panel | All | What is happening, count, Cancel |
| Result panel | Clean, Organize | Done, skipped and why, Undo if possible |
| Confirm dialog | Clean, Space used, Organize | Cancel is the default |

## Wording

| Say | Do not say |
|---|---|
| "12 files were in use and left alone" | "Error 32" |
| "Permanently delete" | "Optimize" or "Fix" |
| "Move to Recycle Bin" | "Remove" |
| "142 GB free" | "Your PC is at risk" |
| "Could not read 14 folders" | "Scan complete" with no mention of gaps |

Button text names the action: "Move 42 files", not "OK".

## Keyboard

| Key | Action |
|---|---|
| `Ctrl+1` to `Ctrl+4` | Open a main page |
| `F5` | Scan or check again |
| `Enter` | Open the selected folder, or open and close a group in Clean or Organize |
| `Right`, `Left` | Open or close a group in Clean or Organize |
| `Backspace` | Go up one folder |
| `Space` | Tick or untick a focused group in Clean, or a group or file in Organize |
| `Esc` | Close a dialog, or cancel a scan |

`Delete` sends selected files to the Recycle Bin only after the normal confirmation. No shortcut deletes permanently.

## Design order

1. Window, navigation and theme (M0)
2. Overview, now Home, which sets the pattern for other screens (M1)
3. Space used, including the treemap (M3)
4. Confirm, progress and result panels, then Clean (M5)
5. Organize and History (M6)
6. Full accessibility and wording check (M7)

After each step, the project owner reviews screenshots in light and dark themes before the next one starts.

## How to check the design

Ask two or three people who have not seen the app to do these tasks without help:

1. Find the biggest folder on C:.
2. Say what would happen if they pressed "Clean".
3. Tidy a test folder, then put everything back.

Record where they hesitate. Fix anything that stops a person or makes them misunderstand a deletion.

## Theme and accessibility review

- Confirm that WPF's Fluent theme follows light, dark and high contrast themes correctly.
- Confirm that the icon-only navigation works with a screen reader.
- If the theme has a gap, adjust the style. Do not add a user interface package without a decision.
