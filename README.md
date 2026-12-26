# GameHelper 简体中文版

本分支基于 [MordWraith/Gamehelper](https://github.com/MordWraith/Gamehelper)，提供简中启动器、叠加层、插件设置和异界地图。

**[下载最新简体中文 ZIP](https://github.com/ChaosSure/Gamehelper/releases/latest/download/GameHelper-zh-CN-win-x64.zip)** · [中文发布记录](https://github.com/ChaosSure/Gamehelper/releases)

请安装 Windows x64 的 .NET 10 桌面运行时。第一次从旧包迁移时关闭程序，备份配置，解压中文 ZIP 到新目录，按需复制原来的 `configs` 和各插件的 `config`。不要复制旧 DLL、旧启动器或指向上游的 `github.config.json`。运行 `GameHelper.exe`，以后选择“更新中文版”即可。下方上游原版说明中的下载器和原版压缩包仍会覆盖汉化。

启动器从 ChaosSure/Gamehelper 的最新发布检查更新，验证中文签名和安装包哈希。安装包不包含个人设置目录。独立插件源手动更新的 DLL 不在此保证范围内。

### 构建与使用

在 Windows x64 安装 .NET 10 SDK 后执行以下命令。

```powershell
git clone https://github.com/ChaosSure/Gamehelper.git
cd Gamehelper
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
```

从 `publish` 目录运行 `GameHelper.exe`。新配置默认简体中文。旧配置保留原语言，可在 **General → UI Language → 简体中文** 切换。若有缺字，请在字体设置选择微软雅黑（`C:\Windows\Fonts\msyh.ttc`）和 `ChineseFull` 后应用。

打开 **插件 → 异界地图（Atlas2）**。搜索支持中文、英文和两种逗号，例如 `严寒高岭，失落高塔,Creek`。自定义分组可填完整中文名。已有英文分组、内置目标和路线判断保留原始匹配值。名称对照 [PoE2DB 简中地图](https://poe2db.tw/cn/Maps) 与 [英文地图](https://poe2db.tw/us/Maps)，客户端版本和地区译名可能不同。

### 异界路线与屏蔽地图

**异界地图 → 异界设置 → 仅显示路线** 默认开启，保留彩色路线和绿色起点。“显示路线目标和距离”默认开启，每条路线的目标名和步数标在终点旁。关闭此项可只看线和起点。关闭“仅显示路线”可恢复普通地图名称和标记。游戏自带的地图图标和连线不受影响。

**异界地图 → 屏蔽地图** 可用中英文搜索并勾选难图，默认不屏蔽。屏蔽按地图名称生效，同名地图均不作为路线起点、途经点或终点。若绕行超过分类的最大步数，或没有其他通路，该路线不会显示。取消勾选即可恢复。

新配置默认启用搜索、虚无之症、裂隙据点、城塞和颠沛领域，距离上限为 15 步，路线宽度 5，缩放 1.069。旧配置保留已有分组和显示参数。

### 合并上游并保留中文

在本仓库的本地 main 分支保存好修改后运行以下命令。脚本从 MordWraith/main 合并，检查资源、格式占位符、异界名称和部分界面绑定，构建成功才生成本地合并提交。不会自动推送。

```powershell
git pull --ff-only origin main
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Sync-Upstream.ps1
```

通过后执行 `git push origin main`，再运行上面的构建命令刷新 `publish`。不要用强制同步或重置替换本分支。GitHub 的 Sync fork 不执行本地检查。

若上游改动了同一行，Git 会暂停并显示冲突。用 `git status` 确认状态。保留上游逻辑和中文调用，修复后用 `git add` 暂存已解决的文件。新增地图请在 [Atlas2 资源](Plugins/Atlas2/Localization/zh-CN.json) 补入 `map.英文名`，插件文本在各自的 `Localization/zh-CN.json`，无资源键的旧控件译文在 [ChineseUi.cs](GameHelper/Localization/ChineseUi.cs)。手动检查上游新增的硬编码界面文字。重新运行以下两项检查，均通过后用 `git commit` 完成待处理的合并，再推送。如需取消正在进行的合并，使用 `git merge --abort`。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Test-Chinese.ps1
dotnet build GameOverlay.sln -c Release
```

### 发布后续中文更新（维护者）

上游提交不会直接推给中文用户。完成合并、检查和推送后，在保存有初始签名私钥的电脑上，使用 PowerShell 7.4+ 和已登录 ChaosSure 的 Git Credential Manager 执行以下命令。

```powershell
pwsh -NoProfile -File scripts/Publish-Chinese.ps1 -Publish -Notes "同步上游并更新异界地图翻译"
```

省略 `-Publish` 可仅生成本地签名包。脚本基于已提交的干净源码构建，检查简中资源和签名，再上传到草稿并校验文件摘要。版本号取自主程序，同版本的改动用提交号区分发布标签，用发布时间判断更新。每次发布使用新提交。请妥善离线备份根目录的 `update-signing.key`，不要提交或公开私钥。丢失密钥后无法为现有客户端签发更新。请勿使用上游的 `scripts/publish.ps1` 发布中文版。

---

## 上游原版说明

# GameHelper

GameHelper is a Windows x64 .NET overlay for **Path of Exile 2** with a plugin architecture. The launcher (`GameHelper.exe`) checks for updates, starts the overlay (`GameHelper.App.exe`), reads data from the running game process, and loads plugins from the `Plugins` folder.

**Open-source fork maintained by** [MordWraith](https://github.com/MordWraith) — basis **Lafko / Gordin** ([GameHelper2](https://github.com/MordWraith/Gamehelper)).

## Source + binaries (same project)

| Channel | For whom | Link |
|---------|----------|------|
| **`main` branch** | Developers, auditors, no-auto-update users | https://github.com/MordWraith/Gamehelper |
| **Releases** | Players (installer / ZIP) | https://github.com/MordWraith/Gamehelper/releases |
| **Auto-update** | Optional convenience (signed ZIP from Releases) | Built into `GameHelper.exe` |

- **Do not want auto-update?** Use the [full ZIP](https://github.com/MordWraith/Gamehelper/releases/latest) or [build from source](#build-from-source).
- **Trust / security:** [SECURITY.md](SECURITY.md) — signed manifests, what gets updated, what stays local.
- **Windows Defender blocked GameHelper?** See [SECURITY.md → false positives](SECURITY.md#windows-defender-and-antivirus-false-positives) — common with auto-update and unsigned DLLs; usually not a real trojan.
- **Attribution:** [CREDITS.md](CREDITS.md) and in-app **Plugins → Author** column.

## Download (players)

| What | Link |
|------|------|
| **Installer (recommended)** | https://github.com/MordWraith/Gamehelper/releases/latest/download/GameHelperDownloader.exe |
| Full ZIP (manual install) | https://github.com/MordWraith/Gamehelper/releases/latest/download/GameHelper-*-full.zip |
| All releases | https://github.com/MordWraith/Gamehelper/releases/latest |

Run `GameHelperDownloader.exe` in an **empty folder**. Requires [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

### Release assets

| Asset | Purpose |
|-------|---------|
| `GameHelperDownloader.exe` | One-file fresh install |
| `GameHelper-*-full.zip` | Full install / auto-update package |
| `manifest.json` + `manifest.sig` | Signed update metadata (SHA256 per file) |
| `changelog-history.json` | In-app changelog history |

User settings (`configs/`, `Plugins/*/config/`) are **not** included in update packages and are **not** overwritten by auto-update.

## Build from source

### Required tools

- [Visual Studio](https://visualstudio.microsoft.com/downloads/) with **.NET desktop development**
- [.NET 10 SDK for Windows x64](https://dotnet.microsoft.com/download/dotnet/10.0)

```powershell
git clone https://github.com/MordWraith/Gamehelper
cd Gamehelper
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

Output: `publish\` (run `GameHelper.exe` from there).

Open [`GameOverlay.sln`](GameOverlay.sln) for IDE development — not a single `.csproj` only.

### Maintainer: sync, build, publish

All maintainer tasks (Gordin sync, plugin repo sync, test build, release) run through the maintenance window:

```powershell
maintain.cmd
```

## Project layout

| Path | Role |
|------|------|
| `GameHelper/` | Overlay (`GameHelper.App.exe`) |
| `Launcher/` | Launcher & updater (`GameHelper.exe`) |
| `Downloader/` | Standalone installer EXE |
| `GameOffsets/` | Game structure offsets |
| `Plugins/` | Atlas, Radar, AutoPot, … |
| `scripts/` | Build & publish automation |
| `CREDITS.md` | Attribution |
| `SECURITY.md` | Auto-update & trust |

Target: `net10.0-windows`, `win-x64`. License: [GPLv3](LICENSE).

## Solution projects

- `GameHelper` — main overlay
- `Launcher` — updater entry point
- `Downloader` — public installer
- `GameOffsets` — offsets
- Plugins: `Atlas`, `AuraTracker`, `AutoPot`, `AutoHotKeyTrigger`, `HealthBars`, `SimpleBars`, `MapKillCounter`, `PreloadAlert`, `Radar`, `RuneforgeHelper`, `SekhemaHelper`, `PlayerBuffBar`, `AmanamuVoidAlert`, …

## Run

1. Open `publish\` or `GameHelper\bin\Release\net10.0-windows\win-x64\`
2. Start **`GameHelper.exe`** (not `GameHelper.App.exe` directly)
3. Match admin elevation with the game if needed

## Runtime data (not in git)

```
configs\core_settings.json
configs\plugins.json
Plugins\<Name>\config\
```

## Troubleshooting

**`net10.0-windows` not supported** — Install .NET 10 SDK and update Visual Studio.

**Plugins missing after build** — Use **Rebuild Solution**, not Build Project.

**Update pulled wrong version** — Install into an **empty** folder; check `VERSION.txt`.

**Overlay does not attach** — Match admin elevation with the game.

**Windows Defender / helper won't start** — Open Protection history, allow blocked `GameHelper` / `GameHelperUpdate` entries, or install from the [full ZIP](https://github.com/MordWraith/Gamehelper/releases/latest) into a new folder. Details: [SECURITY.md](SECURITY.md#windows-defender-and-antivirus-false-positives).

## Links

- [Upstream GameHelper2](https://github.com/MordWraith/Gamehelper)
- [.NET 10 downloads](https://dotnet.microsoft.com/download/dotnet/10.0)
