$ErrorActionPreference = 'Stop'
$packages = Join-Path (Split-Path $PSScriptRoot) 'packages'
$entryName = 'mods/ThriftyThreadsExpanded_Il2cpp.dll'
$dll = Join-Path $packages $entryName
$version = & "$PSScriptRoot/version.ps1"
$assembly = [Reflection.AssemblyName]::GetAssemblyName($dll)
if ($assembly.Name -cne 'ThriftyThreadsExpanded_Il2cpp' -or $assembly.Version.ToString(3) -ne $version) {
    throw "Expected the IL2CPP DLL for $version. Run just package and commit the refreshed files."
}
$zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $packages 'ThriftyThreadsExpanded-Il2cpp.zip'))
try {
    if ($zip.Entries.Count -ne 1 -or $zip.Entries[0].FullName -cne $entryName) {
        throw "Expected exactly one entry named $entryName."
    }
    $stream = $zip.Entries[0].Open()
    try {
        if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $dll).Hash) {
            throw 'The packaged DLL differs from the release DLL.'
        }
    } finally {
        $stream.Dispose()
    }
} finally {
    $zip.Dispose()
}
Write-Host "Verified IL2CPP package for $version."
