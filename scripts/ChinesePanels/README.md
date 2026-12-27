# 中文版插件打包

运行 `scripts/Publish-Chinese.ps1` 时，构建脚本从 `releases.json` 记录的作者发布页下载指定版本并校验 SHA-256。下载缓存位于本机 `bin/zh/packages`。更新插件版本后须重新检查接口和面板，禁止跳过文件校验。

- [RunecraftHelper](https://github.com/CindySugar/RunecraftHelper-Release) 1.0.8。中文版使用原生巨碑窗口，增加可保存的显示开关和奖励摘要。显示的是可能获得的奖励与参考价，未识别符文时无法预测。
- [LootValuePlus](https://github.com/Glouthe/LootValuePlus) 1.0.7。中文版提供中文仓库汇总与中文客户端标题识别，默认显示当前个人仓库页，默认隐藏背包汇总。可以在插件设置中调整。第一次使用时继承原版 LootValue 的启用状态，避免两套价格同时显示。
- [AffinityFlow](https://github.com/Glouthe/AffinityFlow) 1.1.8。默认关闭。按需启用后，Shift+F3 预览，F3 开始或停止转存，Esc 停止。
- [StashUtility](https://github.com/AlexanderHel/StashUtility) 1.8.2 和 [SekhemaHelper](https://github.com/yokkenUA/SekhemaHelper) 1.0.1 使用作者发布的插件。

直接安装第三方原版更新会替换对应插件的中文定制。价格仅供参考。构建过程不读取玩家的安装目录或个人配置文件。
