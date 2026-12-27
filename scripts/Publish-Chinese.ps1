#requires -Version 7.4
param(
    [string]$Notes = '同步上游更新，保留异界地图、插件设置及启动器的简体中文支持。',
    [switch]$Publish
)
$ErrorActionPreference = 'Stop'
$repo = 'ChaosSure/Gamehelper'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $commit = git rev-parse HEAD
    if ($LASTEXITCODE -ne 0 -or !$commit) { throw '无法读取当前提交。' }
    $dirty = git status --porcelain
    if ($LASTEXITCODE -ne 0 -or $dirty) { throw '请先提交更改，发布包只使用当前提交中的源码。' }
    if (!(Test-Path update-signing.key)) { throw '缺少本机中文更新签名密钥 update-signing.key，请从备份恢复，不要重新生成。' }
    & "$PSScriptRoot/Test-Chinese.ps1"

    # Build from a tracked snapshot so no live installation, settings or private key enter the ZIP.
    $short = $commit.Substring(0,10)
    $stage = Join-Path $root "bin/zh/$short"
    $src = Join-Path $stage 'src'
    $dist = Join-Path $stage 'dist'
    New-Item -ItemType Directory -Force -Path $dist | Out-Null
    git archive --format zip -o "$stage/source.zip" HEAD
    if ($LASTEXITCODE) { throw '源代码归档失败。' }
    [IO.Compression.ZipFile]::ExtractToDirectory("$stage/source.zip", $src, $true)
    & "$src/scripts/build.ps1"
    $build = Join-Path $src 'publish'
    $version = ((Get-Item "$build/GameHelper.exe").VersionInfo.FileVersion.Split('.')[0..2]) -join '.'
    $tag = "zh-v$version-$short"
    $published = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    $name = 'GameHelper-zh-CN-win-x64.zip'
    $zipPath = Join-Path $dist $name
    foreach ($file in @('GameHelper.App.exe','GameHelper.App.dll','GameHelper.dll','Plugins/Atlas2/Atlas2.dll','Plugins/RunecraftHelper/RunecraftHelper.dll','Plugins/RunecraftHelper/expedition2_recipes.json','LICENSE')) {
        if (!(Test-Path "$build/$file")) { throw "缺少 $file" }
    }
    foreach ($file in (git ls-files '*/Localization/zh-CN.json')) {
        $target = Join-Path $build ($file -replace '^GameHelper/', '')
        if ((Get-FileHash $target).Hash -ne (Get-FileHash "$src/$file").Hash) { throw "翻译资源不一致 $file" }
    }
    & "$src/scripts/ChinesePanels/Bundle.ps1" -Build $build -Cache "$root/bin/zh/packages"
    $state = @{lastPublished=$published;lastVersion=$version;source='zh-CN'}
    $state | ConvertTo-Json | Set-Content "$build/update.state.json" -Encoding utf8NoBOM
    $files = @()
    $stream = [IO.File]::Create($zipPath)
    $zip = [IO.Compression.ZipArchive]::new($stream, 'Create')
    try {
        foreach ($file in Get-ChildItem $build -File -Recurse) {
            $rel = [IO.Path]::GetRelativePath($build,$file.FullName).Replace('\','/')
            if ($rel -match '(^|/)(configs?|\.git)/|\.(pdb|key|log|token)$|(^|/)(github.config.json|imgui.ini|price_cache.json|prices.json|update.config.json|update.file-hashes.json|VERTEILUNG-HINWEIS.txt)$') { continue }
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$rel) | Out-Null
            if ($rel -ne 'update.state.json') {
                $files += @{path=$rel;hash=(Get-FileHash $file.FullName).Hash}
            }
        }
    } finally { $zip.Dispose(); $stream.Dispose() }

    $manifest = [ordered]@{
        channel='zh-CN'; version=$version; published=$published; commit=$commit
        changelog=@($Notes); distribution='zip'
        package=@{name=$name;hash=(Get-FileHash $zipPath).Hash;size=(Get-Item $zipPath).Length}
        files=$files
    }
    $manifest | ConvertTo-Json -Depth 5 | Set-Content "$dist/manifest.json" -Encoding utf8NoBOM
    $bytes = [IO.File]::ReadAllBytes("$dist/manifest.json")
    $signer = [Security.Cryptography.RSA]::Create()
    $verifier = [Security.Cryptography.RSA]::Create()
    try {
        $signer.ImportFromPem([IO.File]::ReadAllText("$root/update-signing.key"))
        $pem = [regex]::Match((Get-Content "$src/Shared/UpdateSigningPublicKey.cs" -Raw),'(?s)-----BEGIN PUBLIC KEY-----.*?-----END PUBLIC KEY-----').Value
        $verifier.ImportFromPem($pem)
        $signature = $signer.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
        if (!$verifier.VerifyData($bytes,$signature,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)) {
            throw '签名密钥与启动器公钥不匹配。'
        }
        [IO.File]::WriteAllText("$dist/manifest.sig",[Convert]::ToBase64String($signature))
    } finally { $signer.Dispose(); $verifier.Dispose() }
    Write-Host "已生成签名包 $dist"
    if (!$Publish) { return }

    $api = "https://api.github.com/repos/$repo"
    $credential = "protocol=https`nhost=github.com`nusername=ChaosSure`n`n" | git credential fill | ConvertFrom-StringData
    if (!$credential.password) { throw '无法获取 GitHub 登录凭据。' }
    $headers = @{Authorization="Bearer $($credential.password)";Accept='application/vnd.github+json'}
    if ((Invoke-RestMethod "$api/branches/main" -Headers $headers).commit.sha -ne $commit) {
        throw '本地提交与 GitHub main 不一致，请先推送并核对。'
    }
    $body = @{tag_name=$tag;target_commitish=$commit;name="GameHelper 简体中文版 $version ($short)";body=$Notes;draft=$true} | ConvertTo-Json
    $draft = Invoke-RestMethod "$api/releases" -Method Post -Headers $headers -ContentType 'application/json; charset=utf-8' -Body $body
    foreach ($asset in @($name,'manifest.sig','manifest.json')) {
        $url = "https://uploads.github.com/repos/$repo/releases/$($draft.id)/assets?name=$asset"
        $result = Invoke-RestMethod $url -Method Post -Headers $headers -InFile "$dist/$asset" -ContentType 'application/octet-stream'
        if ($result.digest -ne "sha256:$((Get-FileHash "$dist/$asset").Hash)") { throw "上传校验失败，已保留草稿 $asset" }
    }
    $release = Invoke-RestMethod "$api/releases/$($draft.id)" -Method Patch -Headers $headers -ContentType 'application/json' -Body '{"draft":false,"make_latest":"true"}'
    Write-Host $release.html_url
}
finally { Pop-Location }
