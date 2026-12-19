# Prerequisites

## Required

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

These work after milestone M0 is finished.

```powershell
dotnet build
```

```powershell
dotnet test
```

```powershell
dotnet run --project src/DiskWise.App
```
