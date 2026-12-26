# Merge only into a clean local main. Never force, reset or push.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $branch = git branch --show-current
    if ($LASTEXITCODE -ne 0 -or $branch -ne 'main') { throw '请先切换到本地 main 分支。' }
    $pending = git status --porcelain
    if ($LASTEXITCODE -ne 0 -or $pending) { throw '工作区存在未提交的改动，请先保存。' }
    git fetch https://github.com/MordWraith/Gamehelper.git main
    if ($LASTEXITCODE -ne 0) { throw '无法获取上游 main。' }
    $upstream = git rev-parse FETCH_HEAD
    if ($LASTEXITCODE -ne 0) { throw '无法读取上游提交。' }
    git merge-base --is-ancestor $upstream HEAD
    $needMerge = $LASTEXITCODE
    if ($needMerge -gt 1) { throw '无法比较提交。' }
    if ($needMerge) {
        git merge --no-ff --no-commit $upstream
        if ($LASTEXITCODE -ne 0) { throw '合并未完成。请查看 git status，手动处理冲突或使用 git merge --abort 取消本次合并。' }
    }
    & "$PSScriptRoot/Test-Chinese.ps1"
    dotnet build GameOverlay.sln -c Release
    if ($LASTEXITCODE -ne 0) { throw '构建失败，未提交或推送。' }
    if ($needMerge) {
        git commit -m "Merge MordWraith/Gamehelper main ($upstream) with Chinese localization"
        if ($LASTEXITCODE -ne 0) { throw '合并提交失败。' }
    }
    Write-Host '上游同步和中文检查已通过。核对后使用 git push origin main 推送。'
}
finally { Pop-Location }
