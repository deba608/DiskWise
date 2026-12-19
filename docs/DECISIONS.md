# Decisions

Add new decisions at the end. Do not rewrite old ones. If a decision changes, add a new entry that replaces it.

Status: **Proposed** can still change freely. **Accepted** has been approved by the project owner.

| ID | Decision | Why | Status |
|---|---|---|---|
| D1 | Build a new focused app instead of extending an existing one | The closest one has about 390,000 lines of code and no file organizing | Proposed |
| D2 | C#, .NET 10 and WPF | Direct access to Windows features, long-term support, and no Visual Studio needed | Proposed |
| D3 | The name is DiskWise | Short and clear. It can change before the first release | Proposed |
| D4 | No administrator rights in version 1 | Fewer ways to damage Windows. Some junk and folders will be out of reach | Proposed |
| D5 | Personal files are only recycled. Temporary files and caches are permanently deleted after confirmation | Recycling caches would not free any space | Proposed |
| D6 | Normal folder scan first, fast NTFS scan later | The fast method needs administrator rights and is much harder to get right | Proposed |
| D7 | A simple journal file instead of a database | Enough for undo and history, and easy to inspect | Proposed |
| D8 | Organize only within the same drive | A move between drives is a copy followed by a delete, which is harder to undo safely | Proposed |
| D9 | No network requests | Privacy, and less to maintain. Users update by downloading a new version | Proposed |
| D10 | License not chosen | The owner must choose before the repository is made public for reuse | Open |

## Alternatives considered

| Option | Why not |
|---|---|
| Extend MangoDisk | Very large codebase, and a shared version must stay GPL-3.0 |
| Extend StorageMaster | No license was found, so its code cannot safely be reused |
| WinUI 3 | More modern controls, but more packaging work |
| Web-based interface | Higher memory use, and an extra layer between the app and Windows |
| Python | Harder to ship as a small, fast Windows app |
