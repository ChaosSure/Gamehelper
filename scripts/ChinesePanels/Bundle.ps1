#requires -Version 7.4
param([Parameter(Mandatory)][string]$Build, [Parameter(Mandatory)][string]$Cache)
$ErrorActionPreference = 'Stop'
$packages = Get-Content "$PSScriptRoot/releases.json" -Raw | ConvertFrom-Json -AsHashtable
New-Item -ItemType Directory -Force -Path $Cache | Out-Null
$work = Join-Path $PSScriptRoot "obj/bundle-$([Guid]::NewGuid())"
foreach ($name in $packages.Keys) {
    $pin = $packages[$name]
    $zip = Join-Path $Cache "$name.zip"
    if (!(Test-Path $zip) -or (Get-FileHash $zip).Hash -ne $pin.sha256) {
        Invoke-WebRequest -Uri $pin.url -OutFile $zip -MaximumRetryCount 2
    }
    if ((Get-FileHash $zip).Hash -ne $pin.sha256) { throw "$name 压缩包校验失败" }
    $folder = Join-Path $work "Plugins/$name"
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $folder)
    if (Test-Path "$folder/$name/$name.dll") { $folder = Join-Path $folder $name }
    $target = Join-Path $Build "Plugins/$name"
    $manifest = Get-Content "$folder/plugin.json" -Raw | ConvertFrom-Json
    if ($manifest.name -ne $name -or !(Test-Path "$folder/$name.dll")) { throw "插件文件不完整 $name" }
    foreach ($file in Get-ChildItem $folder -File -Recurse) {
        $rel = [IO.Path]::GetRelativePath($folder,$file.FullName)
        if ($rel -match '(^|[\\/])configs?[\\/]|\.pdb$') { continue }
        $dest = Join-Path $target $rel
        if ($rel -eq 'Localization\zh-CN.json' -and (Test-Path $dest)) { continue }
        New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $dest -Force
    }
}
# Apply display-only overrides to the pinned plugins after extracting their language packs.
$runePath = Join-Path $Build 'Plugins/RunecraftHelper/Localization/zh-CN.json'
$rune = Get-Content $runePath -Raw | ConvertFrom-Json -AsHashtable
foreach ($key in @($rune.Keys)) {
    if ($key -match '^(tab|mono|exp|runechain|prof)\.') {
        $rune[$key] = $rune[$key] -replace '巨石|石碑', '巨碑'
    }
}
$rune['settings.intro'] = '打开符形组合后，每行奖励的右侧会显示估价。物品名称沿用游戏客户端语言。'
$rune['mono.price_absolute'] = '固定阈值（崇高石）'
$rune['mono.price_relative'] = '相对价格（按中位数比较）'
$rune['mono.price_x'] = '价格水平偏移'
$rune['mono.price_currency'] = '计价货币'
$rune | ConvertTo-Json -Depth 10 | Set-Content $runePath -Encoding utf8NoBOM

$plusPath = Join-Path $Build 'Plugins/LootValuePlus/Localization/zh-CN.json'
$plus = Get-Content $plusPath -Raw | ConvertFrom-Json -AsHashtable
$plus['plugin.description'] = '显示掉落、仓库、背包、祭祀奖励、探险符形和通货交易所的市场估价。'
$plus['settings.show_runeshape_overlay'] = '显示符形组合和符形之书估价'
$plus['status.prices_unavailable'] = '当前赛季暂无市场报价。'
$plus | ConvertTo-Json -Depth 10 | Set-Content $plusPath -Encoding utf8NoBOM

& dotnet run --project "$PSScriptRoot/merge" -c Release -- $work "$Build/Plugins/RunecraftHelper/RunecraftHelper.dll"
if ($LASTEXITCODE) { throw '巨碑奖励面板构建失败' }
& dotnet run --project "$PSScriptRoot/summary" -c Release -- "$work/Plugins/LootValuePlus/LootValuePlus.dll" "$Build/Plugins/LootValuePlus/LootValuePlus.dll"
if ($LASTEXITCODE) { throw '仓库汇总面板构建失败' }
Copy-Item "$PSScriptRoot/../../Plugins/Atlas2/AtlasNavigation.LICENSE.txt" "$Build/Plugins/Atlas2/"
Copy-Item "$PSScriptRoot/../../CHANGELOG.zh-CN.md" $Build
