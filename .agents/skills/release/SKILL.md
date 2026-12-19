---
name: release
description: Prepare and publish a DiskWise release. Use only when the owner asks for a release.
---

# Release

1. Confirm that the milestone is finished and the main branch is clean.
2. Complete the release checklist in `docs/TEST_PLAN.md`.
3. Set the version number.
4. Build:

   ```powershell
   dotnet publish src/DiskWise.App -c Release -r win-x64 --self-contained true -o publish
   ```

5. Run the published app on a PC without .NET.
6. Make a zip file and its SHA-256 checksum.
7. Write release notes: what is new, known limits, and that the app is unsigned.
8. Show the owner the version, files and notes. Publish only after they approve.
