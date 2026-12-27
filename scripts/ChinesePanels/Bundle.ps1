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
& dotnet run --project "$PSScriptRoot/merge" -c Release -- $work "$Build/Plugins/RunecraftHelper/RunecraftHelper.dll"
if ($LASTEXITCODE) { throw '巨碑奖励面板构建失败' }
& dotnet run --project "$PSScriptRoot/summary" -c Release -- "$work/Plugins/LootValuePlus/LootValuePlus.dll" "$Build/Plugins/LootValuePlus/LootValuePlus.dll"
if ($LASTEXITCODE) { throw '仓库汇总面板构建失败' }
