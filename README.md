# Fart All Together · Unity 重建版

从原版安卓包（Unity 6000.3.9f1，IL2CPP）恢复的 Unity 2022.3 工程，目标平台为 macOS。界面、美术、音效和关卡参数来自原版，原版只在原生库里的逻辑按原版场景参数和反汇编重新实现。

## 运行

- 编辑器：Unity Hub 添加本目录，选择 **Unity 2022.3.62f3c1**。
- 构建 macOS 应用（推荐用命令行，见下方“注意事项”）：

  ```bash
  /Applications/Unity/Hub/Editor/2022.3.62f3c1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -projectPath . -executeMethod LocalBuild.Build
  ```

  产物在 `Builds/Fart All Together.app`（已加入 .gitignore）。

## 玩法与操作

- 按住 **空格 / W** 喷气，**A / D** 或 **← / →** 让豆子绕着圈转，**Shift** 冲刺，**Esc** 暂停。屏幕上也有对应按钮。
- 气量松开后恢复，喷太久会过热；撞到障碍扣一颗心。金币计分，气瓶补满气量。
- 模式：**单人**、**对战机器人**（3 只机器人木筏）、**联机**（最多 4 人同乘一个木筏）。

## 功能

- **首页**：商店（金币包免费领取）、幸运转盘（每天免费一次）、装扮（角色、木筏、喷气三类各 8 款，原版颜色和价格，用金币购买）、资料（名字和头像颜色）。
- **联机（局域网）**：同一 Wi‑Fi 下，一台开房，其他人输入 4 位房间码（或房主的局域网 IP）加入；快速匹配会自动找到局域网里的公开房间，20 秒后由机器人补位。每人控制自己那颗豆子，木筏推力是所有人喷气方向的合力。房主负责模拟，端口 TCP 47777 / UDP 47778。
- **语言**：设置里切换 English / 简体中文，默认跟随系统语言。
- **还原的表现**：喷气、尾迹、溅水、终点彩带和烟花粒子；冲线横幅、结算面板动画和界面彩带；角色晃动、眨眼、喷气挤压、过热变红；主菜单光芒、波浪、气泡；场景切换加载页；头顶 YOU 标记；原版光照。
- 原版的广告、真钱支付和依赖 Unity 云服务的联机未接入。

## 代码结构

| 位置 | 内容 |
| --- | --- |
| `Assets/Scripts/Game/RaceManager*.cs` | 比赛流程；`RaceManager.Online.cs` 是联机比赛 |
| `Assets/Scripts/Game/RaftController.cs` | 木筏物理，含多人同乘模式 |
| `Assets/Scripts/Game/ParticleFx.cs` | 按原版参数在运行时重建的粒子特效 |
| `Assets/Scripts/Net/LanSession.cs` | 局域网开房、加入、广播发现和消息收发 |
| `Assets/Scripts/UI/HomeExtras.cs` | 商店、转盘、装扮、资料 |
| `Assets/Scripts/UI/OnlineLobby.cs` | 联机面板和等待房间 |
| `Assets/Scripts/Loc.cs`、`LocText.cs` | 中英文翻译 |
| `Assets/Scripts/Cosmetics.cs` | 装扮目录 |
| `Assets/Editor/LocalBuild.cs` | 构建脚本，构建时生成粒子材质 |

## 注意事项

- **不要在编辑器里打开并保存 `MainMenu.unity` / `Gameplay.unity`**：这两个场景从 Unity 6 降级而来，2022.3 编辑器打开时会卡死或崩溃。需要改场景时直接编辑场景 YAML；构建走上面的批处理命令（构建流程本身不受影响）。
- 原版里部分组件（粒子系统、动画、面板逻辑）无法在 2022.3 中加载，现在由代码在运行时按对象名挂上，改场景对象名时要留意。
- 撞击障碍时会在 Player.log 里记录 `[Hit]`，联机流程记录 `[Online]`，方便排查。

## 资源与许可

- 美术、音效、英文字体 Lilita One 均来自原版安卓包，版权归原游戏所有者。原包资源原件存放在 `OriginalAPKResources/`（`data.unity3d`、`resources.resource`），放在 `Assets/` 外，Unity 不会导入。
- 中文字体 **站酷快乐体（ZCOOL KuaiLe）**：`Assets/Resources/Fonts/ZCOOLKuaiLe-Regular.ttf`，SIL Open Font License 1.1，许可证见同目录 `ZCOOLKuaiLe-OFL.txt`。
