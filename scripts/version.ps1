param([string]$Action, [string]$Part)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$path = Join-Path $root 'Utils/Constants.cs'
$source = Get-Content -LiteralPath $path -Raw
$pattern = 'public const string ModVersion = "((?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*))";'
$match = [regex]::Match($source, $pattern)
if (!$match.Success) { throw "Expected a stable MAJOR.MINOR.PATCH version in $path" }
$current = $match.Groups[1]
if (!$Action -and !$Part) { return $current.Value }
if ($Action -ne 'bump' -or $Part -notin 'major','minor','patch') {
    throw 'Usage: just version bump major|minor|patch'
}

$changes = git -C $root status --porcelain -- $path
if ($LASTEXITCODE -ne 0 -or $changes) { throw "Expected a clean $path in a Git repository." }

$v = [version]$current.Value
$next = switch ($Part) {
    major { "$($v.Major + 1).0.0" }
    minor { "$($v.Major).$($v.Minor + 1).0" }
    patch { "$($v.Major).$($v.Minor).$($v.Build + 1)" }
}
$updated = $source.Remove($current.Index, $current.Length).Insert($current.Index, $next)
try {
    Set-Content -LiteralPath $path -Value $updated -NoNewline
    git -C $root commit --only -m "chore(release): bump version to $next" -- $path
    if ($LASTEXITCODE -ne 0) { throw "Could not commit $next" }
} catch {
    Set-Content -LiteralPath $path -Value $source -NoNewline
    throw
}
