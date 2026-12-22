[CmdletBinding()]
param(
    [ValidateSet('Mono', 'Il2cpp')]
    [string]$Configuration = 'Il2cpp',
    [string]$DllPath,
    [switch]$Build
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$Configuration = if ($Configuration -eq 'Mono') { 'Mono' } else { 'Il2cpp' }
$framework = if ($Configuration -eq 'Mono') { 'netstandard2.1' } else { 'net6.0' }
$dllName = "ThriftyThreadsExpanded_$Configuration.dll"
$packages = Join-Path $root 'packages'
$archivePath = Join-Path $packages "ThriftyThreadsExpanded-$Configuration.zip"

if ($Build) {
    if ($DllPath) { throw 'Choose either -Build or -DllPath.' }
    dotnet build (Join-Path $root 'ThriftyThreadsExpanded.csproj') -c $Configuration -p:AutomateLocalDeployment=false
    if ($LASTEXITCODE -ne 0) { throw "$Configuration build failed." }
}
if (!$DllPath) {
    $DllPath = Join-Path $root "bin/$Configuration/$framework/$dllName"
}
$source = (Resolve-Path -LiteralPath $DllPath).Path
New-Item -ItemType Directory -Path $packages -Force | Out-Null

# GitHub Actions packages the committed IL2CPP DLL without any game references.
if ($Build -and $Configuration -eq 'Il2cpp') {
    $mods = New-Item -ItemType Directory -Path (Join-Path $packages 'mods') -Force
    Copy-Item -LiteralPath $source -Destination $mods.FullName -Force
}

$stream = [IO.File]::Create($archivePath)
try {
    $zip = [IO.Compression.ZipArchive]::new($stream, 'Create')
    try {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $source, "mods/$dllName") | Out-Null
    } finally {
        $zip.Dispose()
    }
} finally {
    $stream.Dispose()
}
Write-Host "Created $archivePath"
