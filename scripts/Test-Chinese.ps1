# Run from a checkout with Windows PowerShell 5.1 or PowerShell 7.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    function Read-Resource($path) {
        $data = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
        $result = @{}
        foreach ($prop in $data.PSObject.Properties) { $result[$prop.Name] = $prop.Value }
        return $result
    }

    function Get-FormatTokens([string]$text) {
        return ([regex]::Matches($text, '\{\d+[^}]*\}|##[\w.]+') | ForEach-Object { $_.Value } | Sort-Object) -join ','
    }

    $errorsFound = [System.Collections.Generic.List[string]]::new()
    $count = 0
    $folders = @('GameHelper') + @(Get-ChildItem Plugins -Directory | ForEach-Object { $_.FullName })
    foreach ($folder in $folders) {
        $en = Join-Path $folder 'Localization/en-US.json'
        if (!(Test-Path $en)) { continue }
        $source = Read-Resource $en
        $target = Read-Resource (Join-Path $folder 'Localization/zh-CN.json')
        foreach ($key in $source.Keys) {
            $count++
            if ([string]::IsNullOrWhiteSpace($target[$key]) -or
                (Get-FormatTokens $source[$key]) -cne (Get-FormatTokens $target[$key])) {
                $errorsFound.Add("Missing translation or format mismatch in $folder - $key")
            }
        }
    }

    $atlas = Read-Resource 'Plugins/Atlas2/Localization/zh-CN.json'
    $tags = Read-Resource 'GameHelper/Data/WorldAreaTags.json'
    $areas = @{}
    foreach ($line in Get-Content GameHelper/Data/WorldAreaNames.tsv -Encoding UTF8) {
        if ($line -match '^([^#\t]+)\t(.+)$') { $areas[$Matches[1]] = $Matches[2] }
    }
    $names = @($tags.Keys | ForEach-Object {
        if (!$areas.ContainsKey($_)) { $errorsFound.Add("Unknown area ID: $_") }
        $areas[$_]
    })
    $names += @($areas.Keys | Where-Object { $_ -match '^(Map|PlayerAtlas|Endgame|ExpeditionLogBook|Conquerors_.*Endgame)' } | ForEach-Object { $areas[$_] })
    foreach ($line in Get-Content Plugins/Atlas2/Atlas2Settings.cs -Encoding UTF8) {
        if ($line -match '^\s*AddNamed\(') {
            $names += @([regex]::Matches($line, '"([^"]+)"') | Select-Object -Skip 2 | ForEach-Object { $_.Groups[1].Value })
        }
    }
    $names = @($names | Sort-Object -Unique)
    foreach ($name in $names) {
        if ($atlas["map.$name"] -notmatch '[\u3400-\u9fff]') { $errorsFound.Add("Missing Chinese map: $name") }
    }
    $ui = Get-Content GameHelper/Localization/ChineseUi.cs -Raw -Encoding UTF8
    $files = git ls-files -- 'Plugins/*.cs' 'GameHelper/Settings/*.cs'
    if ($LASTEXITCODE -ne 0) { throw 'Cannot enumerate tracked sources.' }
    foreach ($file in $files) {
        $text = Get-Content -LiteralPath $file -Raw -Encoding UTF8
        foreach ($match in [regex]::Matches($text, '\bZh\(("(?:[^"\\]|\\.)+")\)')) {
            if (!$ui.Contains($match.Groups[1].Value + ' =>')) { $errorsFound.Add("Missing UI text in $file - $match") }
        }
    }
    $code = Get-Content Plugins/Atlas2/Atlas2.cs -Raw -Encoding UTF8
    foreach ($key in $atlas.Keys | Where-Object { $_ -like 'mapId.*' }) {
        $id = $key.Substring(6)
        $group = $atlas["mapGroup.$($areas[$id])"]
        if (!$areas.ContainsKey($id) -or !$group -or $atlas[$key] -notin ($group -split ' / ')) {
            $errorsFound.Add("Invalid Atlas ID translation: $key")
        }
    }
    foreach ($binding in 'DisplayLabel = NodeLabel(map.MapId, mapName)', 'PluginText.T("mapId." + id, MapLabel(name))',
        '{nd.DisplayLabel} ({hops})', 'var displayName = nd.DisplayLabel', 'ritualGridNames[nd.GridPosition] = nd.DisplayLabel',
        'MapGroupLabel(target)', 'MapAlias(name).Contains(filter', 'Zh("Search Maps")') {
        if (!$code.Contains($binding)) { $errorsFound.Add("Review Atlas2 binding: $binding") }
    }
    if ($errorsFound.Count) { throw ($errorsFound -join [Environment]::NewLine) }
    Write-Host "OK: $count resource keys, $($tags.Count) Atlas IDs, $($names.Count) Chinese map names."
}
finally { Pop-Location }
