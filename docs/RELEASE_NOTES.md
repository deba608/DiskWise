# DiskWise 1.1.0

DiskWise is a portable storage viewer, cleaner and file organizer for Windows 11 x64. Both downloads include the .NET runtime. Download the single-file EXE and double-click it, or extract the ZIP and open DiskWise.exe. No installer or administrator privileges are required.

**This build is unsigned.** Windows may show an unknown publisher warning. Compare the file's SHA-256 hash with the matching checksum file before running it.

The [1.1.0 release](https://github.com/deba608/DiskWise/releases/tag/v1.1.0) includes `DiskWise-1.1.0-win-x64.exe` with SHA-256 `d95b013b07b5f9e9a30610c2fce8be8470e1a0e87994abc20395bc8ee551fa9f` and `DiskWise-1.1.0-win-x64.zip` with SHA-256 `19ac3aff3ccdf8c68f13f59714039a2ba77af0d097a0d5d7c1cc13a63635eecf`. See the [verification results and open checks](TEST_PLAN.md#110-verification) for test coverage.

## What's new in 1.1.0

- **Direct download:** A single-file Windows executable is available for a one-step download. The portable ZIP is still available for a folder you can keep and move.
- **Guided Home:** Home shows free space, drive health and the next useful action. Every page now shares one header, list and action bar.
- **Clearer Clean review:** All cleanup groups sit in one list. Expanded groups show their exact files, and results separate skipped files from unconfirmed ones.
- **Better Organize:** Files are grouped by destination folder, new names appear in the preview, and files can be organized by the month they were last modified. Finished results stay visible if you change the sort order.
- **History counts:** Past Clean and Organize runs show what was deleted, recycled, skipped, moved or restored.
- **Space used:** Actions sit beside the selected item, while unreadable and unaccounted space stay visible.
- **Accessibility fixes:** Keyboard focus behaves better after confirmations and page changes, grouped list headings are exposed to screen readers, and treemap borders stay visible in high contrast.

## Included

- Inspect drives and partitions, see drive health Windows reports, scan folders, and explore large files and file types.
- Review 11 built-in cleanup groups, set exclusions and confirm each cleanup.
- Organize files by type or month, resolve name clashes and undo completed moves from History after restarting.
- Choose a Windows, light or dark theme. Settings and history stay local.

## Known limits

- Partition information is read-only. Protected, locked, unreadable, linked and online-only items may be skipped. Scan totals can differ from Windows and large scans can briefly slow the interface.
- Organize considers supported top-level files on the same drive. Undo skips changed files and occupied names. Keep the local journal to retain Undo.
- Permanent deletion cannot be undone. Recycled files still use space. Emptying the bin covers all drives. If another program swaps a file during recycling and its original name is occupied, DiskWise may ask you to restore it from the bin.
- Estimated space freed can differ from changes in free space reported by Windows.

See the [user guide](https://github.com/deba608/DiskWise#readme) for keyboard shortcuts, setup and troubleshooting.
