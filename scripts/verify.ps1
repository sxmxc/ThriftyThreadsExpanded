param(
    [ValidateSet('All', 'Mono', 'Il2cpp')]
    [string]$Configuration = 'All'
)

$ErrorActionPreference = 'Stop'
$packages = Join-Path (Split-Path $PSScriptRoot) 'packages'
$version = & "$PSScriptRoot/version.ps1"

foreach ($runtime in 'Il2cpp', 'Mono') {
    if ($Configuration -ne 'All' -and $Configuration -ne $runtime) { continue }

    $name = "ThriftyThreadsExpanded_$runtime"
    $entryName = "mods/$name.dll"
    $dll = Join-Path $packages $entryName
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($dll)
    if ($assembly.Name -cne $name -or $assembly.Version.ToString(3) -ne $version) {
        throw "Expected $name version $version. Run just package $runtime and commit the refreshed files."
    }
    $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $packages "ThriftyThreadsExpanded-$runtime.zip"))
    try {
        if ($zip.Entries.Count -ne 1 -or $zip.Entries[0].FullName -cne $entryName) {
            throw "Expected exactly one entry named $entryName."
        }
        $stream = $zip.Entries[0].Open()
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $dll).Hash) {
                throw "The packaged $runtime DLL differs from the release DLL."
            }
        } finally {
            $stream.Dispose()
        }
    } finally {
        $zip.Dispose()
    }
    Write-Host "Verified $runtime package for $version."
}
