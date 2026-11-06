param([string]$ProjectRoot)
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'manifest.json') -Raw | ConvertFrom-Json
if ([string]::IsNullOrWhiteSpace($ProjectRoot)) { $ProjectRoot = $manifest.projectRoot }
$resolvedRoot = [IO.Path]::GetFullPath($ProjectRoot)
foreach ($entry in $manifest.files) {
    $source = Join-Path $PSScriptRoot $entry.path
    $target = [IO.Path]::GetFullPath((Join-Path $resolvedRoot $entry.path))
    if (-not $target.StartsWith($resolvedRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Restore target escaped project root.' }
    if ((Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ne $entry.sha256) { throw ('Backup file changed: ' + $entry.path) }
}
foreach ($entry in $manifest.files) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $entry.path) -Destination (Join-Path $resolvedRoot $entry.path) -Force
    Write-Output ('Restored ' + $entry.path)
}
Write-Output 'Return to Unity and allow the scripts to recompile.'
