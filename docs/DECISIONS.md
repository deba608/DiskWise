# Decisions

Add new decisions at the end. Do not rewrite old ones. If a decision changes, add a new entry that replaces it.

Status: **Proposed** can still change freely. **Accepted** has been approved by the project owner.

| ID | Decision | Why | Status |
|---|---|---|---|
| D1 | Build a new focused app instead of extending an existing one | The closest one has about 390,000 lines of code and no file organizing | Accepted |
| D2 | C#, .NET 10 and WPF | Direct access to Windows features, long-term support, and no Visual Studio needed | Accepted |
| D3 | The name is DiskWise | Short and clear. It can change before the first release | Accepted |
| D4 | No administrator rights in version 1 | Fewer ways to damage Windows. Some junk and folders will be out of reach | Accepted |
| D5 | Personal files are only recycled. Temporary files and caches are permanently deleted after confirmation | Recycling caches would not free any space | Accepted |
| D6 | Normal folder scan first, fast NTFS scan later | The fast method needs administrator rights and is much harder to get right | Accepted |
| D7 | A simple journal file instead of a database | Enough for undo and history, and easy to inspect | Accepted |
| D8 | Organize only within the same drive | A move between drives is a copy followed by a delete, which is harder to undo safely | Accepted |
| D9 | No network requests | Privacy, and less to maintain. Users update by downloading a new version | Accepted |
| D10 | License not chosen (replaced by D18) | The owner must choose before the repository is made public for reuse | Replaced |
| D11 | Windows 11 style, with macOS-like simplicity | Familiar to users, and theme and accessibility support come built in | Accepted |
| D12 | A third test project, `DiskWise.App.Tests` | View models need tests, and neither of the other test projects may depend on the app | Accepted |
| D13 | Read partitions through `MSFT_Disk` and `MSFT_Partition`, without administrator rights | Checked on Windows 11 in a process without elevation: every disk and partition was returned. The account was an administrator account, so a standard account still needs the release check | Accepted |
| D14 | Use the `System.Management` package | It is Microsoft's own library for this Windows data | Accepted |
| D15 | Recycle through `ITransferSource.RecycleItem`, not `IFileOperation` | Tested on Windows 11 with a 4 TB sparse file: `IFileOperation` deleted it permanently after reporting that it would recycle it. `RecycleItem` returned an error and left it in place | Accepted |
| D16 | Turn recycling off until it can be tied to the checked file (replaced by D17) | A test that swaps the file after the last check showed Windows recycling the replacement. A refused action is safer than recycling the wrong file | Accepted |
| D17 | Recycle through Windows, then put back a swapped file by renaming it through its handle | No Windows function recycles an opened file. Owning the bin format would stop the race but depends on undocumented storage. The bin's own Restore was tested and overwrote a file that had taken the name, so it is not used. Replaces D16 | Accepted |
| D18 | Release DiskWise under the MIT License | The repository is public, and MIT is short and lets anyone reuse the code if the notice is kept. Replaces D10 | Accepted |

## Alternatives considered

| Option | Why not |
|---|---|
| Extend MangoDisk | Very large codebase, and a shared version must stay GPL-3.0 |
| Extend StorageMaster | No license was found, so its code cannot safely be reused |
| WinUI 3 | More modern controls, but more packaging work |
| Web-based interface | Higher memory use, and an extra layer between the app and Windows |
| Python | Harder to ship as a small, fast Windows app |
