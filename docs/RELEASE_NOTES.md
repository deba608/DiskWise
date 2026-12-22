# DiskWise 1.0.0

DiskWise is a portable storage viewer, cleaner and file organizer for Windows 11 x64. The ZIP includes the .NET runtime. Extract the entire ZIP and open DiskWise.exe. No installer or administrator privileges are required.

**This build is unsigned.** Windows may show an unknown publisher warning. Compare the ZIP's SHA-256 hash with the matching checksum file before running it.

The [1.0.0 release](https://github.com/deba608/DiskWise/releases/tag/v1.0.0) includes `DiskWise-1.0.0-win-x64.zip` with SHA-256 `9bc018c647980957426fcb0009256877746902bccda7f030be07babf2dbac3e8`. See the [verification results and open checks](TEST_PLAN.md#release-checklist) for test coverage.

## Included

- Inspect drives and partitions, scan folders, and explore large files and file types.
- Review 11 built-in cleanup groups, set exclusions and confirm each cleanup.
- Preview file organization, resolve name clashes and undo completed moves from History after restarting.
- Choose a Windows, light or dark theme. Settings and history stay local.

## Known limits

- Partition information is read-only. Protected, locked, unreadable, linked and online-only items may be skipped. Scan totals can differ from Windows and large scans can briefly slow the interface.
- Organize considers supported top-level files on the same drive. Undo skips changed files and occupied names. Keep the local journal to retain Undo.
- Permanent deletion cannot be undone. Recycled files still use space. Emptying the bin covers all drives. If another program swaps a file during recycling and its original name is occupied, DiskWise may ask you to restore it from the bin.
- Estimated space freed can differ from changes in free space reported by Windows.

See the [user guide](https://github.com/deba608/DiskWise#readme) for keyboard shortcuts, setup and troubleshooting.
