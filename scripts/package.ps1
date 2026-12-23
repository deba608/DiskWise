$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\DiskWise.App\DiskWise.App.csproj'
$version = ([xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
$name = "DiskWise-$version-win-x64"
$output = Join-Path $root "artifacts\$name"
$stage = Join-Path $output ([guid]::NewGuid().ToString('N'))
$zip = Join-Path $output "$name.zip"
$singleStage = Join-Path $output ("single-" + [guid]::NewGuid().ToString('N'))
$single = Join-Path $output "$name.exe"

dotnet publish $project -c Release -r win-x64 --self-contained true -p:DebugType=None -o $stage
if ($LASTEXITCODE -ne 0) { throw 'Publishing failed.' }

foreach ($file in 'DiskWise.exe', 'DiskWise.dll', 'coreclr.dll', 'hostfxr.dll', 'PresentationFramework.dll') {
    if (-not (Test-Path -LiteralPath (Join-Path $stage $file) -PathType Leaf)) {
        throw "Missing required file $file"
    }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$newZip = "$stage.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $newZip)
$hash = (Get-FileHash -LiteralPath $newZip -Algorithm SHA256).Hash.ToLowerInvariant()
Move-Item -LiteralPath $newZip -Destination $zip -Force
Set-Content -LiteralPath "$zip.sha256" -Encoding ascii -Value "$hash  $name.zip"
Write-Output "$zip  $hash"

dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None -p:DebugSymbols=false -o $singleStage
if ($LASTEXITCODE -ne 0) { throw 'Single-file publish failed.' }

$built = @(Get-ChildItem -LiteralPath $singleStage -File)
if ($built.Count -ne 1 -or $built[0].Name -ne 'DiskWise.exe') {
    throw 'Single-file publish did not produce only DiskWise.exe.'
}

Move-Item -LiteralPath $built[0].FullName -Destination $single -Force
Remove-Item -LiteralPath $singleStage -Recurse -Force
$singleHash = (Get-FileHash -LiteralPath $single -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath "$single.sha256" -Encoding ascii -Value "$singleHash  $name.exe"
Write-Output "$single  $singleHash"
