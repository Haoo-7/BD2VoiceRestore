# BD2VoiceRestore — 棕色尘埃2（3.5周年独立PC端）配音恢复 Mod

专为《棕色尘埃2》（Brown Dust 2）3.5 周年独立 PC 客户端设计的 **BepInEx 5 (Mono x64)** 插件。
在不搬运旧客户端音频文件、**完整保留独立 PC 端 R18 美术与演出尺度**的前提下，恢复被替换为空壳的旧版角色配音、有缘之客配音、游戏卡剧情配音，并保留独立 PC 端独占的心契之约日语配音。

## 解决了什么问题？

| 适用内容 | 官方商店版 | 独立 PC 端默认 | 安装 BD2VoiceRestore 后 |
| --- | --- | --- | --- |
| **角色配音** | 保留原有配音 | 陆续重录（88 个日语包中 80 个为 `1.4 KB` 空壳） | **原版**：全员恢复旧配音（纯新角色自动回退新版）<br>**混搭**：空壳补旧版，已重录/未来新重录自动用新版 |
| **游戏卡配音** | 保留原有配音 | 不提供配音（代码层按 `VoiceVersion == 1` 静音） | **已恢复**：解除对话与过场 Timeline 静音拦截 |
| **缘分客人配音** | 保留原有配音 | 陆续重录（16 个日语包均为 `1.4 KB` 空壳） | **已恢复**：`原版` 全员旧配音，`混搭` 自动按实装状态补全 |
| **心契之约配音** | 不提供日语配音 | 提供日语配音 | **完整保留**：专门做了透传保护，不会误关日语心契配音 |
| **R18 画面 & 声优名** | 普通尺度 / 显示声优名 | R18 尺度 / 隐藏声优名 | **全保留 R18 画面**，并默认恢复角色详情/皮肤声优姓名显示 |

## 安装方法（普通玩家）

1. **安装 BepInEx 5 (x64)**：
   - 从 [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) 下载 `BepInEx_win_x64_5.4.23.x.zip`；
   - 解压到游戏根目录（与 `BrownDust II.exe` 同级，确保有 `winhttp.dll` 和 `BepInEx` 文件夹）；
   - 打开 `BepInEx\config\BepInEx.cfg`（首次运行一次游戏后自动生成），将 `[Chainloader]` 下的 `HideManagerGameObject` 改为 `true`（**必须开启**，否则 Unity 2022 切换场景会销毁插件管理器）：
     ```ini
     HideManagerGameObject = true
     ```
2. **安装本插件**：
   - 从本仓库 [Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases) 下载 `BD2VoiceRestore.dll`；
   - 放到 `<游戏根目录>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll`。
3. **启动游戏**：
   - 首次加载或切回日语配音时，游戏会通过内置 Addressables 自动从官方 CDN 下载并缓存此前未拉取的原版语音包，首次加载会慢数秒，之后本地秒开。

## 游戏内切换方法（原生设置页集成）

插件将切换选项无缝嵌入到游戏原生的 **设置页** 中，与官方 UI 风格一致：

- 打开游戏 **设置 → 语言**，在 **「游戏配音（韩语/日语）」** 正下方可以看到 **「语音包 [?]  [原版]  [混搭]  [官方]」**：
  1. **原版 (`FullOriginal`)**：所有有原版包的角色、有缘之客、NPC、剧情全部使用旧版声优（无原版包的纯新角色如 `021001` 自动回退新版）。
  2. **混搭 (`HybridFallback`)**：被置空为 `1.4 KB` 的角色与有缘之客恢复旧版，官方已实装真实新版配音的角色自动使用新声优。
  3. **官方 (`OfficialR18`)**：使用 3.5 周年官方默认配音（方便原地对比效果）。
- 点击旁边的 **`?`** 问号按钮可随时查看三档模式说明弹窗；切换后角色语音**即时热重载生效**，剧情/有缘之客需退出后重新进入对应剧情生效。

## 配置文件说明

首次启动后会在 `<游戏根目录>\BepInEx\config\com.bd2.voicerestore.cfg` 生成配置文件：

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `Mode` | `FullOriginal` | `FullOriginal`（原版）/ `HybridFallback`（混搭）/ `OfficialR18`（官方） |
| `StubThresholdBytes` | `51200` | `HybridFallback` 模式下判定空壳的体积阈值（字节，默认 50 KB） |
| `RestoreVoiceActorNames` | `true` | 是否恢复角色详情与皮肤界面的声优姓名显示 |
| `EnableDebugLogs` | `true` | 是否在 `BepInEx\LogOutput.log` 记录语音包重定向日志 |
| `ShowFloatingButton` | `false` | 是否启用独立屏幕悬浮条（默认关闭，使用原生设置页切换） |
| `ToggleHotkey` | `F8` | 仅当 `ShowFloatingButton = true` 时，控制悬浮条显隐的快捷键 |

## 开发者本地编译、测试与安装

无需安装完整 .NET SDK，PowerShell 7 内置的 Roslyn 即可直接针对游戏目录编译：

```powershell
# 1. 编译 BD2VoiceRestore.dll（自动探测游戏目录，也可通过 $env:BD2_GAME_DIR 或 -GameDir 指定）
pwsh -NoProfile -File .\scripts\build.ps1

# 2. 基于本机真实 file.json 和 Assembly-CSharp.dll 运行自动化验证
pwsh -NoProfile -File .\scripts\test.ps1

# 3. 部署插件到游戏目录（游戏需已安装 BepInEx 5，或传入 -BepInExSource <路径>）
pwsh -NoProfile -File .\scripts\install.ps1

# 卸载插件（保留 BepInEx）：
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall

# 彻底卸载插件与 BepInEx：
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall -RemoveBepInEx

# （可选）从官方 CDN 离线备份原版语音包（完整下载并解包为 FMOD .bytes + 元数据快照）：
pwsh -NoProfile -File .\scripts\backup-voices.ps1 -OutDir .\BD2_VoiceBackup -Language JP
```

## Roadmap（后续规划）

- [x] 原版 / 混搭 / 官方三档语音包切换与即时热重载
- [x] 解除独立 PC 端游戏卡剧情静音拦截，保留心契之约日语配音与 R18 画面
- [x] 无缝嵌入游戏原生设置页（`设置 → 语言 → 语音包 [?]`）与官方说明气泡
- [x] 官方 CDN 离线语音包无损提取备份脚本（`scripts/backup-voices.ps1`）
- [ ] **`LocalVoiceBackupDir` 本地离线直读支持**：若未来官方彻底拆服或从 CDN 下架原版语音包，将在插件中增加本地备份目录优先加载逻辑（通过 `FMODUnity.RuntimeManager.LoadBankFile` 直接加载本地 `.bytes` 语音包并跳过 CDN 下载，确保离线备份永久可用）

## 注意事项与免责声明

- 本插件通过 BepInEx 5 运行时注入实现，仅修改本地 FMOD 语音路径路由、剧情静音拦截与设置页 UI，**不修改任何网络通信、数值或战斗逻辑**。
- 任何联机游戏客户端注入在理论上均可能存在违反官方服务条款（ToS）的风险，请自行评估后使用。
- 本项目源码以 [MIT License](LICENSE) 开源。
