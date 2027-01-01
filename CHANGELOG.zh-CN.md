# GameHelper 中文版 1.6.1

## 2027-01-01 · 藏身处双击定位修复

修复藏身处奖励双击后地图不动、屏外目标提示无法确定地图位置的问题。允许奖励面板获得焦点，优先使用可见节点校正坐标，地图加载期间自动重试。移动鼠标、按 Esc 或切换到其他程序即可停止。已安装中文版 1.6.1 的用户也可收到本次更新。

目标未加载时最多重试 5 次。仍无法定位时会显示可用节点数或匹配数。已完成模拟测试，游戏内效果尚未确认。

## 藏身处奖励

打开异界地图，点击左侧「藏身处」入口。数字表示新增数量和总数。完整窗口初始收起。

- 双击奖励名称，地图会平移到同类奖励中已知路线最近的藏身处。展开后单击玩家行查看路线，双击指定玩家行定位。到达后短暂高亮，不会自动进图。
- 移动鼠标或按 Esc 可中止。地图未充分加载、焦点丢失或无法继续移动时会停止。此版整合的平移交互尚未在游戏内验证。
- 新奖励带「新」标记。高价值提醒支持直接定位、标记已读。可在 Atlas2 设置中用逗号分隔关键词，例如 10 神聖石、獵首、魔血。
- 「地图记忆」可按地图名或内容搜索已加载过的节点，双击定位。历史记录可能过期。按赛季保存在本机 Plugins/Atlas2/config/atlas-memory，包含坐标、连接、玩家名和奖励。无法识别赛季时仅用当前加载数据。
- 快捷入口、关键词提醒、赛季记忆默认开启，可分别关闭。优化重复读取，复用未变化的节点信息。

## 主程序与插件

- 同步 [GameHelper 1.6.1](https://github.com/MordWraith/Gamehelper/commit/7c3eb848744b1ebe590e70313720fd81e2c0610c)，改进手柄模式地图定位与诊断。中文版继续使用原签名更新通道。
- Radar 新增部分地图的首领路线，包括 Vaal City、Creek、Sinkhole、Bastille。改进裂隙房间识别和补给箱过滤。
- HealthBars 可显示怒火、黑暗并固定在屏幕中心。PoBCompare 支持悬停天赋预览加点或移除效果，以及实时同步下的卸装比较。
- 保留简体界面、繁体客户端地图名、仅显示路线、终点标签、地图屏蔽、巨碑奖励孔数和仓库估价。保留已有配置。新安装默认关闭背包估价和 AffinityFlow。

## 可选功能与兼容性

- SekhemaHelper 可辅助试炼路线评分。PlayerBuffBar 可显示荣耀。按需在插件设置开启。
- [RunecraftHelper 1.0.13](https://github.com/CindySugar/RunecraftHelper-Release/releases/tag/1.0.13) 有可缩放符文地图和宝箱功能。本包保留集成中文奖励面板的 1.0.8 和定制 LootValuePlus 1.0.7，避免直接覆盖面板。
- [StashUtility 2.0.1](https://github.com/AlexanderHel/StashUtility/releases/tag/v2.0.1) 新增试炼圣物柜高亮，未随本次升级。不要同时启用两套 Atlas 或两套 LootValue。
- 导航与奖励功能基于 [yokkenUA/Atlas](https://github.com/yokkenUA/Atlas)，相关改动按 FCL 1.0 免费提供。[源码](https://github.com/ChaosSure/Gamehelper/tree/main/Plugins/Atlas2)及随包 AtlasNavigation.LICENSE.txt 可供查阅。
