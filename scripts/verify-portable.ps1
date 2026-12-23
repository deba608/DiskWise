# Run in an interactive 64-bit Windows PowerShell session.
[CmdletBinding(DefaultParameterSetName = 'Zip')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Zip')][string]$Zip,
    [Parameter(Mandatory, ParameterSetName = 'Exe')][string]$Exe,
    [switch]$RequireCleanMachine
)

$ErrorActionPreference = 'Stop'
if (-not [Environment]::Is64BitProcess) { throw 'Use 64-bit PowerShell.' }
$mode = $PSCmdlet.ParameterSetName
$inputPath = if ($mode -eq 'Zip') { $Zip } else { $Exe }
$archive = (Resolve-Path -LiteralPath $inputPath).ProviderPath
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
$expected = (Get-Content -Raw -LiteralPath "$archive.sha256").Trim()
if ($expected -ne "$hash  $([IO.Path]::GetFileName($archive))") {
    throw 'The checksum or file name does not match.'
}
Write-Output "Verified SHA-256 $hash"

if ($RequireCleanMachine) {
    $os = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
    if ([int]$os.CurrentBuildNumber -lt 22000 -or $os.InstallationType -ne 'Client' -or
        $env:PROCESSOR_ARCHITECTURE -ne 'AMD64') { throw 'Use Windows 11 x64.' }
    # WindowsIdentity.Groups omits deny-only groups in a filtered administrator token.
    $groups = & "$env:SystemRoot\System32\whoami.exe" /groups /fo csv /nh
    if ($LASTEXITCODE -ne 0 -or !$groups) { throw 'Cannot verify group membership.' }
    if ($groups -match '"S-1-5-32-544"') {
        throw 'Use an account outside the Administrators group.'
    }
    $roots = @("$env:ProgramFiles\dotnet", "${env:ProgramFiles(x86)}\dotnet", "$HOME\.dotnet",
        $env:DOTNET_ROOT, $env:DOTNET_ROOT_X64)
    if ((Get-Command dotnet.exe -ErrorAction SilentlyContinue) -or
        ($roots | Where-Object { $_ -and (Test-Path -LiteralPath (Join-Path $_ 'dotnet.exe')) }) -or
        (Test-Path 'HKLM:\SOFTWARE\dotnet\Setup\InstalledVersions\*\sharedfx\Microsoft.NETCore.App') -or
        (Test-Path 'HKLM:\SOFTWARE\WOW6432Node\dotnet\Setup\InstalledVersions\*\sharedfx\Microsoft.NETCore.App')) {
        throw 'A .NET installation was detected. Use a clean PC.'
    }
} else {
    Write-Output 'Local smoke test only. Account and installed runtimes were not checked.'
}

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.IO.Compression.FileSystem
if ($mode -eq 'Zip') {
    $folder = Join-Path $env:TEMP ("DiskWisePortable-" + [guid]::NewGuid().ToString('N'))
    Write-Output "Extracting to $folder"
    [IO.Compression.ZipFile]::ExtractToDirectory($archive, $folder)
    $exe = Join-Path $folder 'DiskWise.exe'
} else {
    $folder = Split-Path -Parent $archive
    $exe = $archive
    Write-Output "Running $exe"
}

$app = Start-Process -FilePath $exe -WorkingDirectory $folder -WindowStyle Hidden -PassThru
try {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        Start-Sleep -Milliseconds 200
        $app.Refresh()
        if ($app.HasExited) { throw "DiskWise exited with code $($app.ExitCode)." }
        if ($timer.Elapsed.TotalSeconds -gt 30) { throw 'Timed out waiting for the main window.' }
    } until ($app.MainWindowHandle -ne 0)
    if ($mode -eq 'Zip') {
        $runtime = $app.Modules | Where-Object ModuleName -eq 'coreclr.dll'
        if (!$runtime -or $runtime.FileName -ne (Join-Path $folder 'coreclr.dll')) { throw 'Unexpected runtime.' }
    } else {
        $extracted = Join-Path $env:TEMP '.net\DiskWise'
        $bundled = @($app.Modules | Where-Object {
            $_.FileName -and $_.FileName.ToLowerInvariant().StartsWith($extracted.ToLowerInvariant())
        })
        if ($bundled.Count -eq 0) { throw 'The single file did not load its bundled runtime.' }
    }
    Write-Output 'Loaded the bundled runtime.'
    $window = [System.Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
    $scope = [System.Windows.Automation.TreeScope]::Descendants
    foreach ($page in 'Home','Space used','Clean','Organize','History','Settings') {
        $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $page)
        $timer.Restart()
        do {
            $tab = $window.FindFirst($scope, $condition)
            if ($tab) { break }
            Start-Sleep -Milliseconds 200
        } while ($timer.Elapsed.TotalSeconds -lt 10)
        if (!$tab) { throw "Missing $page" }
        $selection = $tab.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
        $selection.Select()
        $timer.Restart()
        do {
            Start-Sleep -Milliseconds 200
            $app.Refresh()
            if ($app.HasExited) { throw "DiskWise exited while selecting $page." }
            if (!$app.Responding) { throw "DiskWise did not respond while selecting $page." }
        } while (!$selection.Current.IsSelected -and $timer.Elapsed.TotalSeconds -lt 10)
        if (!$selection.Current.IsSelected) { throw "Navigation failed at $page" }
        Write-Output "Selected $page"
    }
} finally {
    if (!$app.HasExited) {
        if (!$app.CloseMainWindow() -or !$app.WaitForExit(5000)) { $app.Kill() }
    }
    $app.Dispose()
}
