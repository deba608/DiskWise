$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\DiskWise.App\DiskWise.App.csproj'
$version = ([xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
$name = "DiskWise-$version-win-x64"
$output = Join-Path $root "artifacts\$name"
$stage = Join-Path $output ([guid]::NewGuid().ToString('N'))
$zip = Join-Path $output "$name.zip"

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
