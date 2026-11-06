$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$assetDirectory = Join-Path $projectRoot 'Assets/GlitterPixel/Resources/Original/assets/data/campaign'
$sourceDirectory = Join-Path $PSScriptRoot 'level-catalog-source'
New-Item -ItemType Directory -Path $sourceDirectory -Force | Out-Null
$tables = @{}
foreach ($group in 'A', 'B', 'C') {
    $sourcePath = Join-Path $sourceDirectory ('level' + $group + '.json')
    if (!(Test-Path -LiteralPath $sourcePath)) {
        Copy-Item -LiteralPath (Join-Path $assetDirectory ('level' + $group + '.json')) -Destination $sourcePath
    }
    $tables[$group] = (Get-Content -LiteralPath $sourcePath -Raw | ConvertFrom-Json).levels
    if ($tables[$group].Count -ne 100) { throw "Source $group must contain 100 levels." }
}
for ($index = 0; $index -lt 30; $index++) {
    if (($tables.B[$index] | ConvertTo-Json -Depth 20 -Compress) -ne ($tables.C[$index] | ConvertTo-Json -Depth 20 -Compress)) {
        throw "B/C level $($index + 1) differs; duplicate removal requires a matching prefix."
    }
}
$levels = [Collections.Generic.List[object]]::new()
$mapping = [Collections.Generic.List[object]]::new()
for ($index = 0; $index -lt 100; $index++) {
    $groups = if ($index -lt 30) { @('A', 'B') } else { @('A', 'B', 'C') }
    foreach ($group in $groups) {
        $item = $tables[$group][$index] | ConvertTo-Json -Depth 20 | ConvertFrom-Json
        $legacyId = $item.level_id
        # Keep independent source identities before discarding repeated pictures.
        if ($group -ne 'B') { $item.level_id = 'level_' + $group.ToLowerInvariant() + '_' + ($index + 1).ToString('000') }
        $levels.Add($item)
        $mapping.Add([pscustomobject]@{level=$levels.Count; source=$group; source_level=$index+1; legacy_id=$legacyId; level_id=$item.level_id; artwork_id=$item.artwork_id})
    }
}
if ($levels.Count -ne 270 -or @($levels.level_id | Sort-Object -Unique).Count -ne 270) { throw 'Merged catalog must have 270 independent level identities.' }
$boundary = ($mapping | Select-Object -Skip 58 -First 5 | ForEach-Object { $_.source + $_.source_level }) -join ','
if ($boundary -ne 'A30,B30,A31,B31,C31') { throw 'Incorrect duplicate-prefix boundary.' }
$encoding = [Text.UTF8Encoding]::new($false)
$originalCatalog = Join-Path $sourceDirectory 'merged-270.json'
if (!(Test-Path -LiteralPath $originalCatalog)) {
    [IO.File]::WriteAllText($originalCatalog, (@{levels=$levels.ToArray()} | ConvertTo-Json -Depth 20) + [Environment]::NewLine, $encoding)
}
$boardDirectory = Join-Path $projectRoot 'Assets/GlitterPixel/Resources/Original/Boards'
$pictureKeys = @{}
$retainedByPicture = @{}
$uniqueLevels = [Collections.Generic.List[object]]::new()
$uniqueOrder = [Collections.Generic.List[object]]::new()
$canonicalIds = [Collections.Generic.List[string]]::new()
$removed = [Collections.Generic.List[object]]::new()
for ($index = 0; $index -lt $levels.Count; $index++) {
    $item = $levels[$index]
    if (!$pictureKeys.ContainsKey($item.artwork_id)) {
        $bytes = [IO.File]::ReadAllBytes((Join-Path $boardDirectory ($item.artwork_id + '.bytes')))
        $width = [BitConverter]::ToInt32($bytes, 4)
        $height = [BitConverter]::ToInt32($bytes, 8)
        $groupCount = [BitConverter]::ToInt32($bytes, 12)
        if ([Text.Encoding]::ASCII.GetString($bytes, 0, 4) -ne 'GPB1' -or $bytes.Length -ne 16 + $groupCount * 16 + $width * $height * 6) { throw 'Invalid GPB: ' + $item.artwork_id }
        $sha = [Security.Cryptography.SHA256]::Create()
        try { $hash = [BitConverter]::ToString($sha.ComputeHash($bytes, 16 + $groupCount * 16, $width * $height * 4)).Replace('-', '').ToLowerInvariant() }
        finally { $sha.Dispose() }
        $pictureKeys[$item.artwork_id] = "${width}x${height}:$hash"
    }
    $key = $pictureKeys[$item.artwork_id]
    if (!$retainedByPicture.ContainsKey($key)) {
        $uniqueLevels.Add($item)
        $origin = $mapping[$index]
        $entry = [pscustomobject]@{level=$uniqueLevels.Count; previous_level=$index+1; source=$origin.source; source_level=$origin.source_level; level_id=$item.level_id; artwork_id=$item.artwork_id; picture_key=$key}
        $uniqueOrder.Add($entry)
        $retainedByPicture[$key] = $entry
    }
    $kept = $retainedByPicture[$key]
    $canonicalIds.Add($kept.level_id)
    if ($item.level_id -ne $kept.level_id) {
        $removed.Add([pscustomobject]@{previous_level=$index+1; level_id=$item.level_id; artwork_id=$item.artwork_id; kept_previous_level=$kept.previous_level; kept_level=$kept.level; kept_id=$kept.level_id})
    }
}
$catalog = [ordered]@{levels=$uniqueLevels.ToArray()}
[IO.File]::WriteAllText((Join-Path $assetDirectory 'level.json'), ($catalog | ConvertTo-Json -Depth 20) + [Environment]::NewLine, $encoding)
[IO.File]::WriteAllText((Join-Path $sourceDirectory 'merged-order.json'), ($mapping.ToArray() | ConvertTo-Json -Depth 10) + [Environment]::NewLine, $encoding)
[IO.File]::WriteAllText((Join-Path $sourceDirectory 'deduplicated-order.json'), ($uniqueOrder.ToArray() | ConvertTo-Json -Depth 10) + [Environment]::NewLine, $encoding)
[IO.File]::WriteAllText((Join-Path $sourceDirectory 'removed-duplicates.json'), ($removed.ToArray() | ConvertTo-Json -Depth 10) + [Environment]::NewLine, $encoding)
[IO.File]::WriteAllText((Join-Path $sourceDirectory 'deduplicated-aliases.json'), ([ordered]@{previous_ids=@($mapping.level_id);canonical_ids=$canonicalIds.ToArray()} | ConvertTo-Json -Depth 10) + [Environment]::NewLine, $encoding)
[pscustomobject]@{previousLevels=$levels.Count; levels=$uniqueLevels.Count; removed=$removed.Count; uniqueIds=@($uniqueLevels.level_id | Sort-Object -Unique).Count; uniquePictures=$retainedByPicture.Count; first=@($uniqueOrder | Select-Object -First 4); last=@($uniqueOrder | Select-Object -Last 3)} | ConvertTo-Json -Depth 6
