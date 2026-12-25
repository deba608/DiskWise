<div align="center">
  <img src="docs/images/logo.png" width="96" alt="DiskWise logo">
  <h1>DiskWise</h1>
  <p><strong>See where your storage goes, then clean and organize it safely.</strong></p>
  <p>
    <a href="https://github.com/deba608/DiskWise/actions/workflows/build.yml"><img src="https://github.com/deba608/DiskWise/actions/workflows/build.yml/badge.svg" alt="Build and test"></a>
    <img src="https://img.shields.io/badge/platform-Windows%2011-0078D4" alt="Platform: Windows 11">
    <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
    <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="License: MIT"></a>
  </p>
  <p>
    <a href="https://github.com/deba608/DiskWise/releases"><strong>Download for Windows 11</strong></a>
    &nbsp;·&nbsp;
    <a href="https://deba608.github.io/DiskWise/">Website</a>
    &nbsp;·&nbsp;
    <a href="#install-and-run">Install guide</a>
    &nbsp;·&nbsp;
    <a href="docs/RELEASE_NOTES.md">Release notes</a>
  </p>
</div>

DiskWise is a local Windows 11 desktop app. Scans are read-only, every cleanup or move asks first, and the app makes no network requests.

> [Version 1.1.0](https://github.com/deba608/DiskWise/releases/tag/v1.1.0) is available for Windows 11 x64. See the [release notes](docs/RELEASE_NOTES.md) and [checks not completed](docs/TEST_PLAN.md#checks-not-completed).

## Contents

- [What you can do](#what-you-can-do)
- [Safety by design](#safety-by-design)
- [Interface](#interface)
- [Install and run](#install-and-run)
- [Find what uses space](#find-what-uses-space)
- [Review a cleanup](#review-a-cleanup)
- [Organize a folder](#organize-a-folder)
- [Settings, history and troubleshooting](#settings-history-and-troubleshooting)
- [Keyboard shortcuts](#keyboard-shortcuts)
- [Build from source](#build-from-source)
- [Documentation](#documentation)
- [License](#license)

## What you can do

| Task | Where |
|---|---|
| See every drive and partition, with used and free space and the health Windows reports | Home |
| Find the biggest folders, files, file types and apps | Space used |
| Review temporary files and caches before removing them | Clean |
| Sort Downloads or Desktop into folders by type or month | Organize |
| Undo a move or review past runs | History |

## Safety by design

- Scans are read-only. Nothing changes until you confirm it.
- Personal files go to the Recycle Bin, never straight to permanent deletion.
- Permanent deletion is named clearly, and Cancel is always the default.
- Partitions are view-only.
- The app is designed to run without administrator rights and makes no network requests.

The full rules are in [Safety](docs/SAFETY.md).

## Interface

DiskWise uses a calm, native Windows 11 style: generous spacing, plain words and one main action per screen. No scores, alarms or animated gauges.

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

| Element | Design |
|---|---|
| Navigation | Fixed left rail with the four main pages; History and Settings sit at the bottom. Scans keep running when you change page. |
| Layout | Default 1,100 × 720, minimum 900 × 600, 24 px page margins and 8 px card corners. |
| Type | Segoe UI Variable with Segoe UI fallback; sizes right-aligned for easy comparison. |
| Colour | Windows theme and accent colours only, in light, dark and high contrast. Status colours always come with an icon or words. |
| Feedback | Progress shows real counts and Cancel; results separate what was done, what was skipped and why. |
| Motion | Short page and progress transitions (150–200 ms), disabled when Windows animation effects are off. |

Confirmation is always the safe default, and button text names the action — for example, "Move 42 files" rather than "OK". The app works with the keyboard and a screen reader; see the [UI and UX plan](docs/UX_PLAN.md) and [UI specification](docs/UI_SPEC.md) for the full design.

## Install and run

1. On **Windows 11 x64**, download [DiskWise-1.1.0-win-x64.exe](https://github.com/deba608/DiskWise/releases/download/v1.1.0/DiskWise-1.1.0-win-x64.exe) and its [checksum](https://github.com/deba608/DiskWise/releases/download/v1.1.0/DiskWise-1.1.0-win-x64.exe.sha256). The source archives do not contain the app.
2. Open PowerShell in the download folder. Compare the two hashes below, ignoring letter case. If they differ, discard the download.

   ```powershell
   (Get-FileHash .\DiskWise-1.1.0-win-x64.exe -Algorithm SHA256).Hash
   Get-Content .\DiskWise-1.1.0-win-x64.exe.sha256
   ```

3. Double-click **DiskWise-1.1.0-win-x64.exe**. The app includes .NET and runs without administrator rights. The first launch may take a few seconds while it unpacks its runtime.

Prefer a portable folder? Download [DiskWise-1.1.0-win-x64.zip](https://github.com/deba608/DiskWise/releases/download/v1.1.0/DiskWise-1.1.0-win-x64.zip) and its [checksum](https://github.com/deba608/DiskWise/releases/download/v1.1.0/DiskWise-1.1.0-win-x64.zip.sha256), choose **Extract All**, and open **DiskWise.exe** from the extracted folder. Keep its supporting files together.

> **Note:** The app is unsigned, so Windows may show an unknown publisher warning. The checksum verifies the download against the published release. It does not verify the publisher.

## Find what uses space

1. In **Home**, select **Scan** for the Windows drive, or **See space** on another drive. After a scan, Home shows the three biggest items. Open a disk at the bottom to see its partitions, and select one for an explanation. The map is read-only.
2. In **Space used**, use **Change** to pick a drive or folder, then select **Scan**. Cancel stops the scan.
3. Open a folder from the list or treemap. Use **Up** to go back. Compare **Biggest files**, **File types** and **Apps**. The line under the folder list says what the totals leave out. **Why?** explains it.
4. Select a file and choose **Show in File Explorer** to inspect it. **Move to Recycle Bin** requires confirmation. Recycled files still use space until the bin is emptied.

## Review a cleanup

1. In **Settings**, choose **Exclude a folder** for locations Clean should skip. Their subfolders are skipped too. Changing exclusions clears the preview.
2. Open **Clean** and choose **Check for files**. Close a browser and check again if its cache was skipped.
3. Review the size, explanation and action for each group. Open a group to see its exact files. Untick groups you want to keep. Review unfinished downloads and installers before selecting them.
4. Choose **Review and clean…** and read the confirmation. Permanent deletion cannot be undone. **Cancel** is the default. The results then replace the groups. Open a line to see which files were skipped, and why.

> **Permanent deletion cannot be undone.** Emptying the Recycle Bin is separate: it covers the whole bin on every drive, including items recycled outside DiskWise. Folder exclusions do not protect items already in the bin.

## Organize a folder

1. Open **Organize** with Ctrl+4. **Change folder** offers Downloads, Desktop or another personal folder. **Sort by** groups files by type or by the month they were last modified.
2. Select **Preview**. Files are grouped by the folder they would go to. Open a group to untick anything you want to keep in place. A numbered name avoids a clash.
3. Select **Move files…** and confirm. Cancel stops before the next file. The results show which moves succeeded and why others were skipped.
4. Select **Undo** immediately or open **History** later and choose the run. Edited files stay where they are. If an original name is taken, free the name before retrying Undo.

Only files directly in the chosen folder are considered. See the [supported types](docs/UI_SPEC.md#folders). Undo restores files and leaves the category folders in place. For recycled files, use the Windows Recycle Bin. Permanent deletion cannot be undone.

## Settings, history and troubleshooting

- **Settings** offers System, Light and Dark. Windows high contrast takes priority. **Open log folder** opens the local diagnostics directory, which may be empty.
- **History** shows Clean totals and move runs. After an interrupted move, reopen DiskWise and refresh History. Undo skips edited files and name clashes.
- If a file is in use, close the application using it and check again. DiskWise skips protected locations, links and online-only files.
- To update, close DiskWise and replace the downloaded single-file exe, or extract a new ZIP into a fresh folder. To uninstall, close DiskWise and delete the exe or extracted app folder. Settings and history remain in `%LOCALAPPDATA%\DiskWise`. Keep the journal if you still need Undo. It contains local paths.

### Report a problem

Search [GitHub Issues](https://github.com/deba608/DiskWise/issues) for an existing report. If you open a new issue, include the DiskWise version, Windows build, steps to reproduce, expected result and what happened. Use sample files in a temporary folder when reproducing cleanup or move problems.

Issues are public. Remove personal paths, drive labels and file names from screenshots and error messages. Keep scan results, logs and the Undo journal private.

## Keyboard shortcuts

| Keys | Action |
|---|---|
| Ctrl+1 through Ctrl+4 | Open Home, Space used, Clean or Organize |
| Tab and Shift+Tab | Move between controls |
| Enter and Backspace | Open a selected folder or go up in Space used |
| Space | Toggle a focused checkbox or review row |
| F5 | Refresh, scan, check or preview again on the current page |
| Esc | Cancel an operation or dismiss a confirmation |
| Delete | Request recycling in the file lists, subject to confirmation |

---

## Build from source

### Requirements

- Windows 11, 64-bit
- [.NET 10 SDK](docs/PREREQUISITES.md) to build, run and test the app
- Git to work with the repository

DiskWise is designed to run without administrator rights. Visual Studio is not required; Visual Studio Code with the C# extension is optional. See [Prerequisites](docs/PREREQUISITES.md) for setup details.

### Development commands

```powershell
git clone https://github.com/deba608/DiskWise.git
cd DiskWise
dotnet build
dotnet test
dotnet run --project src/DiskWise.App
```

Run the commands from the project folder. The app window opens after the last command.

## Documentation

| Document | Answers |
|---|---|
| [Product requirements](docs/PRD.md) | What are we building, and for whom? |
| [Technical requirements](docs/TRD.md) | How will it be built? |
| [Safety](docs/SAFETY.md) | What must the app never do? |
| [UI and UX plan](docs/UX_PLAN.md) | How does it look, feel and flow? |
| [UI specification](docs/UI_SPEC.md) | What does each screen show? |
| [Cleanup rules](docs/CLEANUP_RULES.md) | What can be cleaned, and when? |
| [Release notes](docs/RELEASE_NOTES.md) | What's included and what are the limits? |
| [Roadmap](docs/ROADMAP.md) | What gets built, in what order? |
| [Test plan](docs/TEST_PLAN.md) | How do we know it works? |
| [Decisions](docs/DECISIONS.md) | What was chosen, and why? |
| [Prerequisites](docs/PREREQUISITES.md) | What must be installed first? |
| [Research](docs/RESEARCH.md) | What do similar tools do well and badly? |

Contributors should start with [AGENTS.md](AGENTS.md).

## License

DiskWise is released under the [MIT License](LICENSE). You may use, change and share it if you keep the copyright and license notice. It comes without warranty.
