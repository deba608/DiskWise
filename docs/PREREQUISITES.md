# Prerequisites

## Running the portable build

Use Windows 11 x64. Extract the entire release ZIP into a writable folder and run DiskWise.exe as a normal user. The package includes the .NET runtime. Development tools are only needed to build from source.

## Building from source

| Tool | Why | Check |
|---|---|---|
| Windows 11, 64-bit | The app is for Windows | `winver` |
| .NET 10 SDK | Builds, runs and tests the app | `dotnet --version` |
| Git | Version control | `git --version` |

Install the .NET SDK:

```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget
```

Open a new terminal afterwards, then check it:

```powershell
dotnet --version
```

The result should start with `10.`.

## Optional

| Tool | Why |
|---|---|
| Visual Studio Code with the C# extension | Editing |
| GitHub CLI | Working with issues and releases |
| A second, standard Windows account | Testing without administrator rights |

Visual Studio is not required.

## Commands

Run these from the project folder.

```powershell
dotnet build
```

```powershell
dotnet test
```

```powershell
dotnet run --project src/DiskWise.App
```

## Packaging

Run the checks and create the self-contained ZIP and SHA-256 file from the project root.

```powershell
dotnet build -c Release
dotnet test -c Release --no-build
powershell -NoProfile -File scripts/package.ps1
powershell -NoProfile -File scripts/verify-portable.ps1 -Zip .\artifacts\DiskWise-1.1.0-win-x64\DiskWise-1.1.0-win-x64.zip
powershell -NoProfile -File scripts/verify-portable.ps1 -Exe .\artifacts\DiskWise-1.1.0-win-x64\DiskWise-1.1.0-win-x64.exe
```

Use an interactive Windows desktop for the navigation check. The local run checks the checksum, bundled runtime and screen selection for both packages. Follow the [clean PC procedure](TEST_PLAN.md#repeat-on-a-clean-pc) to verify the packages under a standard account without .NET installed.
