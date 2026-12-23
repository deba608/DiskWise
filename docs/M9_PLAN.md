# M9 implementation plan: Guided home redesign

**Goal:** Give every DiskWise screen the approved guided home design without changing how files are checked, removed, moved or undone.

**Architecture:** One `PageFrame` control draws the header, content and action bar for every page. Clean and Organize build a flat list of group and file lines in their view models, so one virtualized `ListBox` can show 100,000 files. A new `HomeViewModel` reads state from the existing page view models and starts their existing commands.

**Built with:** C#, .NET 10, WPF Fluent theme, CommunityToolkit.Mvvm, xUnit.

**Design:** [UI redesign](UI_REDESIGN.md). Read it with this plan. It holds the wording and sketches.

## Rules for every task

- [Safety](SAFETY.md) overrides everything. Confirmation wording, order and default Cancel stay as they are.
- No new package, cleaning rule, custom colour or font. Theme brushes only.
- The only change allowed in `DiskWise.Windows` is Task 2's read-only counts in `RunHistory`. The design excluded that project, but History cannot show separate counts without it.
- Page margin 24. Spacing 4, 8, 12, 16, 24 or 32. Type 28, 20, 14 or 12. Rows 40 high, or 56 with two lines, as `MinHeight` so text can grow.
- Keep `FocusKeeper.WhileBusy` on every Cancel button, live status text, names for screen readers, `Ctrl+1` to `Ctrl+4`, `F5`, `Esc`, `Space`, `Enter`, `Backspace` and `Delete`.
- Keep `VirtualizingPanel.VirtualizationMode="Recycling"` and `CanContentScroll` on every long list. Never put a long list inside a `StackPanel` or `ScrollViewer`.
- Example data in tests, documents and screenshots is made up. Never commit real names, paths or sizes.
- Work on branch `feat/m9-guided-home`. One purpose per commit, with the task ID.

**Commands.** Use Release, because an open copy of the app can lock the Debug files.

```powershell
dotnet build -c Release
dotnet test -c Release --no-build
```

**End of every task:** build with 0 warnings, run all tests, look at the screen in light and dark at 1,100 x 720 and 900 x 600, update the matching sections of `UI_SPEC.md`, `UX_PLAN.md`, `README.md` and `CLEANUP_RULES.md`, tick the roadmap, commit and push. Then the owner reviews the screenshots before the next roadmap task starts. Restore the saved theme after taking screenshots.

## Review focus

Conditions the design implies but does not spell out. Each has a test in the task named.

1. Files change during a scan, so the biggest items add up to more than the used space. "Other" shows 0, never a negative size, and the bar never overflows. (Task 3)
2. Windows is not on C:, or its drive reports no size. Home uses the real Windows drive and does not crash. (Task 3)
3. Excluded folders change in Settings while a Clean group is open. The old list disappears and nothing can be cleaned from it. (Task 4)
4. Clean is cancelled partway. Files that were never reached are counted as not processed, not as cleaned. (Task 4)
5. A saved run is damaged or came from an older version. History still opens and says it could not read that run. (Task 2)

## Files

| File | Purpose |
|---|---|
| Create `App/Controls/PageFrame.cs` | Header, content and action bar |
| Create `App/Styles/Pages.xaml` | Shared styles and the `PageFrame` template |
| Create `App/Controls/GroupKeys.cs` | Space, Left, Right and Enter in grouped lists, and focus after a list is rebuilt |
| Create `App/ViewModels/GroupLines.cs` | Interfaces shared by the Clean and Organize lists |
| Create `App/ViewModels/HomeViewModel.cs` | Home text, buttons and states |
| Create `App/Views/HomeView.xaml` | Home, replacing `OverviewView.xaml` |
| Create `App/ViewModels/CleanLines.cs`, `OrganizeLines.cs` | Lines shown in each list |
| Modify | Shell, Space, Clean, Organize, History and Settings view models and views, `MainWindow.xaml`, `App.xaml`, `PageItem.cs`, `Core/Operations/IRunHistory.cs`, `Windows/Operations/RunHistory.cs`, `scripts/verify-portable.ps1` |

`App`, `Core` and `Windows` mean `src/DiskWise.App`, `src/DiskWise.Core` and `src/DiskWise.Windows`. App tests are in `tests/DiskWise.App.Tests`.

---

## Task 1: Shared layout, used on Settings (M9-1, part 1)

**Produces:**

```csharp
// The page content is the normal Content property.
public sealed class PageFrame : ContentControl
{
    public string Title { get; set; }     // dependency properties
    public string? Note { get; set; }     // hidden when null or empty
    public object? Actions { get; set; }  // right side of the header
    public object? Bar { get; set; }      // action bar, hidden when null
}
public sealed record PageItem(string Name, string Title, string Icon, string Description,
    object? Content = null, bool OwnHeader = false);
```

Style keys in `Pages.xaml`: `PageTitle`, `SectionTitle`, `Secondary`, `Rows`, `RowLine`, `ActionBar`, `UsageBar`, `Visible` (the Boolean converter).

- [x] **Step 1: Write failing tests** in `PageFrameTests.cs`. Move the `OnScreen` helper from `FocusKeeperTests` to a shared `Screen` class first.
  - `Shows_title_as_a_level_one_heading`: the title text block has `AutomationHeadingLevel.Level1`.
  - `Hides_an_empty_note_and_bar`: both parts are `Collapsed` when null.
  - `Note_moves_under_the_title_when_narrow`: at 1,000 wide, title and note share a row. At 620 they do not, and the action buttons keep their full width.
- [x] **Step 2: Run them.** Expected: build error, `PageFrame` not found.
- [x] **Step 3: Implement `PageFrame` and `Pages.xaml`**, and merge the dictionary in `App.xaml`. Put the note below the title when the frame is narrower than 720. The bar uses `CardBackgroundFillColorDefaultBrush` with a 1-pixel top line, which stays visible in high contrast.
- [x] **Step 4: Hide the old header per page.** `MainWindow` hides its title and description when `CurrentPage.OwnHeader` is true, so unconverted pages keep theirs until their own task.
- [x] **Step 5: Convert Settings.** Three `SectionTitle` groups: Appearance, Excluded folders, About. "Exclude a folder…" sits beside its heading. The folder list has `MaxHeight="320"` and scrolls inside itself, and the page scrolls around it. No action bar.
- [x] **Step 6: Check** theme switching to Light, Dark and System in the running app, because `App.ApplyTheme` adds and removes dictionaries beside the new one.
- [x] **Step 7: Commit** `feat: add the shared page layout and use it on Settings (M9-1)`.

## Task 2: History (M9-1, part 2)

**Produces:**

```csharp
public sealed record RunCounts(long Done, long Permanent, long Recycled, long Restored, long Skipped);
public sealed record PastRun(DateTime When, string Type, string Result, string? RunId = null,
    string? Source = null, RunCounts? Counts = null);
// HistoryViewModel.Runs becomes IReadOnlyList<HistoryRow>. UndoCommand still takes the PastRun.
public sealed class HistoryRow(PastRun run) { public PastRun Run; public string Icon, Title, Details; }
```

- [x] **Step 1: Write failing tests.** In `OrganizeTests.cs` (Windows tests), which already covers `RunHistory`:

```csharp
Assert.Equal(new RunCounts(7, 5, 2, 0, 1), cleanRun.Counts);      // 5 deleted, 2 recycled, 1 skipped
Assert.Null(damagedRun.Counts);                                   // a file containing "{"
Assert.StartsWith("Could not read this run.", damagedRun.Result);
```

  In a new `HistoryViewModelTests.cs`:

| Run | Title | Details |
|---|---|---|
| Clean 5 deleted, 2 recycled, 1 skipped | Cleaned 7 files | 5 permanent · 2 in the Recycle Bin · 1 skipped or unconfirmed |
| Organize 52 moved, 0 restored | Organized 52 files | The folder path |
| Organize 52 moved, 52 restored | Organized 52 files | 52 restored · the folder path |
| `Counts` is null | Could not read this run | The `Result` text |

  Also `One_file_is_singular`: "Cleaned 1 file". Parts with a count of 0 are left out.

- [x] **Step 2: Run them.** Expected: build error, `RunCounts` not found.
- [x] **Step 3: Implement.** `RunHistory` fills `Counts` from values it already reads. The saved file format does not change, so older runs open. An unreadable run shows no date, because its date is unknown.
- [x] **Step 4: Convert `HistoryView`** to `PageFrame`: Refresh and Cancel in the header, one line at the top saying permanent deletion cannot be undone and recycled files are restored from the Recycle Bin, and the empty text "Runs appear here after you clean or organize." Undo stays only where `CanUndo` is true.
- [x] **Step 5: Run all tests, then commit** `feat: show clear counts in History (M9-1)`. Tick M9-1.

## Task 3: Home (M9-2)

**Produces:**

```csharp
// SpaceViewModel
public sealed record DriveScan(string DriveName, DateTime Time, IReadOnlyList<(string Name, long Size)> Biggest);
public DriveScan? FindScan(string driveName);
public event Action? ScansChanged;
// CleanViewModel
public enum CleanState { NotChecked, Checking, Found, NothingFound, Cleaning, Cleaned }
public CleanState State { get; }
public DateTime? StateTime { get; }
public long DefaultBytes { get; }   // groups ticked by default, without the Recycle Bin
public long OtherBytes { get; }     // remaining groups, without the Recycle Bin
// HomeViewModel
public HomeViewModel(OverviewViewModel overview, SpaceViewModel space, CleanViewModel? clean,
    OrganizeViewModel? organize, string windowsDrive);
public sealed record UsagePart(string Name, long Size, double Share);  // Share is of the whole drive, 0 to 1
public DriveRow? WindowsDrive { get; }
public IReadOnlyList<DriveRow> OtherDrives { get; }
public IReadOnlyList<UsagePart> Parts { get; }
public string ScanText { get; }  public string ScanButton { get; }   public bool ScanIsMain { get; }
public string CleanText { get; } public string CleanButton { get; }  public bool CleanIsMain { get; }
public event Action<string>? PageRequested;   // the navigation name, such as "Clean"
```

`MainWindow` passes `Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\')` as `windowsDrive`.

- [x] **Step 1: Write failing tests** in `HomeViewModelTests.cs`, using `SpaceFakes` and a fake analyzer.

| Test | Must be true |
|---|---|
| `Opening_home_starts_nothing` | After loading, `fakes.Scanned` is empty and `State` is `NotChecked` |
| `Before_a_scan` | One part named "Used", text "Scan to see what is using this space", button "Scan C:", `ScanIsMain` |
| `After_a_scan` | Parts are Big 60 GB, root.bin 30 GB, Small 10 GB and Other 10 GB of 110 GB used. Button "See space used" |
| `Other_is_never_negative` | With 80 GB used and the same scan, Other is 0 and the shares add up to at most 1 |
| `Uses_the_real_windows_drive` | With `windowsDrive` "D:", the large drive is D: and C: is in `OtherDrives` |
| `Windows_drive_without_a_size` | `Parts` is empty and the text is "Size not available" |
| `Low_drives_come_first` | D: at 10% free is listed before B: at 50% free. With none low, order is by letter |
| `While_scanning` | Text "Scanning…", button "Open", which only opens Space used |
| `Cancelled_scan_keeps_the_last_result` | Parts do not change |
| `Unreadable_drives_show_the_notice` | Today's message from `OverviewViewModel.Notice` appears, with no parts and no scan button |

  Clean row, one theory:

| State | Text | Button |
|---|---|---|
| `NotChecked` | Not checked yet | Check |
| `Checking` | Checking… | Open |
| `Found`, 800 MB by default | 800 MB found, checked at 10:20 | Review |
| `Found`, only 3 GB in other groups | 3 GB to review, checked at 10:20 | Review |
| `NothingFound` | Nothing to clean | Check again |
| `Cleaning` | Cleaning… | Open |
| `Cleaned` | Cleaned at 11:50 | Check again |

  `Only_one_button_is_main`: `CleanIsMain` only for `Found`, and `ScanIsMain` only when there is no scan and `CleanIsMain` is false.

- [x] **Step 2: Run them.** Expected: build error, `HomeViewModel` not found.
- [x] **Step 3: Implement the state.** `SpaceViewModel` stores the three biggest root rows when a drive scan finishes. `CleanViewModel` returns to `NotChecked` after a cancelled or failed check and after exclusions change. If only the Recycle Bin has items, the state is `NothingFound`.
- [x] **Step 4: Implement the buttons.** Scan opens Space used, selects the drive and runs `ScanCommand`. Check opens Clean and runs `CheckCommand`. Review and Open only open the page. Preview opens Organize, chooses Downloads and runs `PreviewCommand`, unless Organize is busy or already shows a preview, when it only opens the page. Add `Home_buttons_never_change_files`: press every button and check that no confirmation was asked and nothing was recycled, deleted or moved.
- [x] **Step 5: Build `HomeView`** from the design sketch. Move the partition template from `OverviewView` into an `Expander` per disk, opened at first only for `Warning` or `Unhealthy`, so add `public bool NeedsAttention` to `DiskMap` with a test. The usage bar reads as one sentence to screen readers. Its parts use the accent brush at 100%, 75% and 50% opacity, with 35% for Other.
- [x] **Step 6: Rename the page** to "Home" in the shell, `ShellViewModelTests`, `verify-portable.ps1`, the README and design documents. Delete `OverviewView`. `F5` on Home reads the drives again.
- [x] **Step 7: Commit** `feat: replace Overview with a guided home (M9-2)`.

## Task 4: Clean (M9-3)

**Produces:**

```csharp
public interface IGroupLine { bool IsOpen { get; set; } }
public interface ITickLine { bool CanTick { get; } void Toggle(); }
// GroupKeys.Enabled, attached to a ListBox: Space calls Toggle, Right opens, Left closes, Enter switches.
// CleanViewModel
public IReadOnlyList<object> Lines { get; }     // headings, CleanRow, files, notes, the bin, the folded line
public object? SelectedLine { get; set; }       // kept when Lines is rebuilt
public string Effect { get; }                   // "Permanent, cannot be undone."
public string? BlockedReason { get; }
public IAsyncRelayCommand EmptyBinCommand { get; }
public IReadOnlyList<ResultGroup> Results { get; }
public sealed record ResultGroup(string Title, IReadOnlyList<string> Paths);
```

- [x] **Step 1: Write failing tests** in `CleanTests.cs`. Keep the existing four, adapting only names that changed.

| Test | Must be true |
|---|---|
| `Groups_sit_under_what_will_happen` | Order: "Deleted permanently", its groups, "Moved to the Recycle Bin", its groups, "Recycle Bin", its row |
| `Opening_a_group_adds_its_exact_files` | The file line follows its group, and closing removes it |
| `Empty_groups_fold_and_keep_skips_visible` | "6 groups have nothing to clean. 2 of them have skipped locations." |
| `Waiting_for_a_browser_stays_visible` | A group with the note "Close Chrome to clean this." is not folded |
| `Effect_covers_each_mix` | "Permanent, cannot be undone." / "Goes to the Recycle Bin." / "300 MB permanent, 3 GB to the Recycle Bin." |
| `Bin_is_separate` | `EmptyBinCommand` asks today's bin question. `CleanCommand` never empties the bin, even when other groups are ticked |
| `Changing_exclusions_clears_an_open_group` | `Lines` is empty, `State` is `NotChecked`, `CleanCommand` cannot run |
| `Results_group_skips_by_reason` | "1 skipped: It changed after you chose it. …" with its path |
| `Cancel_counts_files_never_reached` | With 200 files and a cancel after the first 64, "136 not processed" |
| `Blocked_reason_names_the_other_task` | "Available when organizing finishes." and "Available when the file has been recycled." |
| `Opens_100000_files_quickly` | Opening the group takes under 1 second and creates one line per file |

- [x] **Step 2: Run them.** Expected: build errors for the new members.
- [x] **Step 3: Implement.** Keep the body of `CleanAsync`, including the exclusion check, `_confirm`, batches of 64 and the `IsRunning` check before each batch. Only change what it records: an outcome and reason with each path. Move the bin branch to `EmptyBinAsync` with the same confirmation and result text. Remove `Tab`, `Detail`, `ViewCommand` and `MixedBin`.
- [x] **Step 4: Build `CleanView`.** One `ListBox` with a template per line type. Main button "Review and clean…". "Excluded folders (2)" in the header opens Settings. The three other states (empty, checking, results) replace the list. `ExclusionsView` stays in Settings only.
- [x] **Step 5: Implement `GroupKeys`** with tests on screen: Space ticks the focused group, Right opens it, focus stays on that group after the list is rebuilt, and Space on a file line does nothing. The spoken name of a group includes open or closed, its count and its size, for example "Temporary files, closed, 2,100 files, 300 MB".
- [x] **Step 6: Look at it with real data,** opening groups and pressing **Review and clean…**, then **Cancel**. Do not approve a real clean.
- [x] **Step 7: Commit** `feat: review cleaning in one grouped list (M9-3)`.

## Task 5: Organize (M9-4)

**Consumes:** `IGroupLine`, `ITickLine` and `GroupKeys` from Task 4.

**Produces:**

```csharp
public sealed class MoveGroup : ObservableObject, IGroupLine, ITickLine
{
    public string Folder { get; }            // such as "Documents"
    public IReadOnlyList<MoveChoice> Files { get; }
    public bool? Selected { get; set; }      // null when some are ticked
    public string Count { get; }             // "21 files, 20 selected"
}
// OrganizeViewModel
public IReadOnlyList<object> Lines { get; }  public object? SelectedLine { get; set; }
public string? BlockedReason { get; }        public bool HasPreview { get; }
```

- [x] **Step 1: Write failing tests** in `OrganizeViewModelTests.cs`. Existing tests stay.

| Test | Must be true |
|---|---|
| `Groups_by_destination_folder` | "Documents" and "Images", in name order, closed at first |
| `Unticking_one_file_makes_the_group_partial` | `Selected` is null and the count says "21 files, 20 selected" |
| `Ticking_a_partial_group_selects_all` | All available files are ticked, and the next press clears them |
| `Only_ticked_files_move` | The mover receives exactly the ticked files from open and closed groups |
| `Files_that_stay_fold_into_one_line` | "1 file stays where it is", opening to show "setup.part" and its reason |
| `New_names_are_shown` | "Becomes report (2).pdf" |
| `Bar_text` | "51 files will move. You can undo this later." |

- [x] **Step 2: Run them.** Expected: build error, `MoveGroup` not found.
- [x] **Step 3: Implement.** `Rows` stays the source of truth, so `MoveAsync` and its checks do not change. A group change updates the summary once, not once per file.
- [x] **Step 4: Build `OrganizeView`.** "Change folder" is a button with a menu: Downloads, Desktop, Choose folder…. Preview is the main button until there is a preview, then "Move files…". Results replace the list, with Undo in the action bar when `CanUndo`.
- [x] **Step 5: Run Move and Undo** in the app on a temporary folder made for the test, never on Downloads. Delete that folder afterwards.
- [x] **Step 6: Commit** `feat: review organizing by destination folder (M9-4)`.

## Task 6: Space used (M9-5)

**Produces:** on `SpaceViewModel`, `string SelectionText`, `bool CanOpenFolder`, `string? BlockedReason`, `string Gaps` and `string GapsReason`. On `SpaceRow`, `string? Hint`.

- [x] **Step 1: Write failing tests** in `SpaceViewModelTests.cs`.

| Test | Must be true |
|---|---|
| `Bar_describes_the_selected_folder` | "Big, 60 GB, 60% of this folder" and `CanOpenFolder` |
| `A_file_cannot_be_opened_as_a_folder` | `CanOpenFolder` is false for root.bin |
| `Windows_files_carry_a_hint` | `C:\pagefile.sys` has "Windows manages this file. Leave it alone." `C:\Big\pagefile.sys` has none |
| `Gaps_are_always_visible` | "10 GB not accounted for · 14 folders could not be read" |
| `Progress_compares_with_used_space` | "1 GB read of 110 GB used" for a drive, "1 GB read" for a chosen folder |

- [x] **Step 2: Run them.** Expected: build errors for the new members.
- [x] **Step 3: Implement.** Splitting `Summary` and `Details` into the header note, `Gaps` and `GapsReason` must keep every fact shown today, including approximate sizes and online-only items.
- [x] **Step 4: Build `SpaceView`** from the design. "Change" is a menu of `Targets` and "Choose folder…". Each view sets its own action bar. The bar buttons keep `RecycleUnavailableText` as tooltip and help text. The empty and scanning panels replace the whole tab area.
- [x] **Step 5: Remove the transition.** Every page now has its own header, so delete `OwnHeader`, `Description` and the old header in `MainWindow`.
- [x] **Step 6: Check** Enter, Backspace, Delete and double-click in the folder list, and that the treemap and list still select together. Press Cancel on the recycle question.
- [x] **Step 7: Commit** `feat: put Space used actions beside the selection (M9-5)`.

## Task 7: Whole-app check (M9-6)

- [x] **Step 1: Confirmation icon.** Add `bool Permanent = false` to `Confirmation`. `ConfirmWindow` shows a critical icon when it is true. Extend `AccessibilityTests` to check that Cancel is still the default and that recycle and move questions have no icon.
- [x] **Step 2: Check each screen** in light, dark and high contrast, at 900 x 600 and 1,100 x 720, and at 100%, 150% and 200% scaling. Changing Windows display settings or taking over the keyboard needs the owner's yes first. Record anything not checked in `TEST_PLAN.md`.
- [x] **Step 3: Measure** treemap and secondary text contrast from screenshots. Text needs at least 4.5:1.
- [x] **Step 4: Confirm** that Clean and Organize show at least eight rows at 1,100 x 720.
- [x] **Step 5: Run** the portable check script on a new build, the full test suite, and CI on the branch.
- [x] **Step 6: Compare every line** of [UI redesign](UI_REDESIGN.md) with the app and fix or record each difference.
- [x] **Step 7: Commit** `docs: record the redesign checks (M9-6)`, then ask the owner before merging to `main`.

The 10-second check with a person who has not seen the app needs the owner to find someone. It is recorded as not done until then.
