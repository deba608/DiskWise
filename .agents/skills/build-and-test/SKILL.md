---
name: build-and-test
description: Build DiskWise, run its tests and report results. Use before every commit and after changing code or project files.
---

# Build and test

1. Build:

   ```powershell
   dotnet build
   ```

2. Test:

   ```powershell
   dotnet test --no-build
   ```

3. While working on one area, run only its tests:

   ```powershell
   dotnet test --filter "FullyQualifiedName~Scanner"
   ```

4. If a screen changed, open the app and look at it:

   ```powershell
   dotnet run --project src/DiskWise.App
   ```

## Rules

- Always run the full test set before committing.
- Fix warnings. Do not hide them.
- Never delete or skip a failing test to get a pass.
- Report how many tests passed, failed and were skipped.
- If `dotnet` is missing, see `docs/PREREQUISITES.md`.
