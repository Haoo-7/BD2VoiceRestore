<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/hero-dark.webp">
    <img src="./assets/readme/hero-light.webp" width="100%" alt="BD2VoiceRestore —— 棕色尘埃2 3.5 周年独立 PC 端旧配音恢复，可在游戏原生设置页切换">
  </picture>
</p>

<p align="center">
  <b>中文</b> ·
  <a href="./README.en.md">English</a> ·
  <a href="./README.ja.md">日本語</a> ·
  <a href="./README.ko.md">한국어</a>
</p>

<p align="center">
  <a href="https://github.com/Haoo-7/BD2VoiceRestore/releases"><img src="https://img.shields.io/github/v/release/Haoo-7/BD2VoiceRestore?label=%E4%B8%8B%E8%BD%BD&color=047857&labelColor=454545&style=flat" alt="下载"></a> <img src="https://img.shields.io/badge/%E6%B8%B8%E6%88%8F%E7%89%88%E6%9C%AC-3.5%20%E5%91%A8%E5%B9%B4%20PC%20%E7%AB%AF%20v2.40.15-be123c?style=flat&labelColor=454545" alt="游戏版本: 3.5 周年 PC 端 v2.40.15"> <img src="https://img.shields.io/badge/%E8%BF%90%E8%A1%8C%E5%B9%B3%E5%8F%B0-Windows%20%28x64%29-1d4ed8?style=flat&labelColor=454545" alt="运行平台: Windows (x64)">
  <br>
  <img src="https://img.shields.io/badge/%E5%89%8D%E7%BD%AE%E6%A1%86%E6%9E%B6-BepInEx%205%20%28x64%29-c2410c?style=flat&labelColor=454545" alt="前置框架: BepInEx 5 (x64)"> <img src="https://img.shields.io/badge/%E5%88%87%E6%8D%A2%E6%A8%A1%E5%BC%8F-%E5%8E%9F%E7%89%88%20%7C%20%E6%B7%B7%E6%90%AD%20%7C%20%E5%AE%98%E6%96%B9-4d7c0f?style=flat&labelColor=454545" alt="切换模式: 原版 | 混搭 | 官方"> <a href="https://github.com/Haoo-7/BD2VoiceRestore/blob/main/LICENSE"><img src="https://img.shields.io/badge/MIT-a16207?style=flat" alt="MIT"></a>
</p>

**《棕色尘埃2》3.5 周年独立 PC 端**把 88 个日语角色包里的 80 个换成了 `1.4 KB` 空壳。装上它，旧声优全回来。
<sub>适配游戏 v2.40.15 · Mod v1.2.5</sub>

<p align="center">
  <img src="./assets/readme/settings.webp" width="100%" alt="实机截图：游戏原生设置页的语言页，蓝框标出新增的「语音包」一行，可选原版 / 混搭 / 官方">
</p>

<p align="center"><sub>实机截图 · 蓝框那一行是插件加的，其余都是游戏原本的</sub></p>

## 它做了什么

不搬运旧客户端音频、不重打包、不覆盖任何游戏文件——只在运行时把 bundle 路径指回官方 CDN 上的原版包。

所以你既能听回旧声优，又**完整保留独立 PC 端独有的 R18 画面与演出尺度**。心契之约的日语配音原样保留，被代码静音的游戏卡剧情也会重新出声。

## 安装

**① 装 BepInEx 5 (x64)**

从 [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) 下载 `BepInEx_win_x64_5.4.23.x.zip`，解压到游戏根目录（与 `BrownDust II.exe` 同级，确认出现 `winhttp.dll` 和 `BepInEx` 文件夹）。

先启动一次游戏生成配置，再打开 `BepInEx\config\BepInEx.cfg`，把 `[Chainloader]` 下的这一项改成 `true`：

```ini
[Chainloader]
HideManagerGameObject = true
```

> [!IMPORTANT]
> 这一项**必须开启**。Unity 2022 切换场景时会销毁插件管理器，不开的话插件在换场景后就失效了。

**② 放插件**

从 [Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases) 下载 `BD2VoiceRestore.dll`，放到：

```text
<游戏根目录>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll
```

**③ 启动游戏**

首次加载或切回日语配音时，游戏会通过内置 Addressables 自动从官方 CDN 下载此前未拉取的原版语音包。**第一次会慢几秒**，之后本地缓存秒开。

**卸载**：删掉 `BepInEx\plugins\BD2VoiceRestore` 整个文件夹即可，游戏立刻回到原始状态（插件不写入、不替换任何游戏文件）。

### 懒人安装：直接交给 AI Agent

如果你电脑上装了支持本地命令的 AI Agent（如 Antigravity、Claude Code、Codex、Cursor 等），可以把仓库链接和下面这段话直接发给它，让它自动定位游戏目录、下载并完成配置：

```text
请帮我按这个仓库的说明安装《棕色尘埃2》独立 PC 端的旧配音恢复插件 BD2VoiceRestore：
https://github.com/Haoo-7/BD2VoiceRestore

要求：
1. 先在本机找到游戏安装目录（BrownDust II.exe 所在目录），确认游戏当前未在运行。
2. 如游戏目录尚未安装 BepInEx 5 (win_x64)，从 BepInEx Releases 下载并解压到游戏根目录。
3. 从该仓库的 Releases 下载最新的 BD2VoiceRestore.dll（或拉取源码运行 scripts/build.ps1 编译），放到 <游戏根目录>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll。
4. 确保 <游戏根目录>\BepInEx\config\BepInEx.cfg 中 [Chainloader] 下的 HideManagerGameObject = true（若尚未生成该文件，先引导我启动一次游戏或预设配置）。
5. 安装完成后告诉我确认结果与操作步骤。
```

## 游戏内切换（三档模式）

选项直接长在游戏原生设置页里，跟官方 UI 同风格，不用记快捷键、也不开外部窗口。

在 **设置 → 语言** 页，「语音语言」下方会多出一个 **「语音包」** 分组：

| 模式 | 行为 | 什么时候用 |
| --- | --- | --- |
| **原版** `FullOriginal` | 所有存在原版包的角色、有缘之客、NPC、剧情都用旧版声优；没有原版包的纯新角色（如 `021001`）自动回退新版 | 想要"以前那味"，默认值 |
| **混搭** `HybridFallback` | 被置空成 `1.4 KB` 的恢复旧版；官方已实装真实新版配音的角色自动用新声优 | 想保留官方后来的重录 |
| **官方** `OfficialR18` | 完全使用 3.5 周年官方默认配音 | 原地 A/B 对比效果 |

点旁边的 **`?`** 可以随时看三档说明弹窗。切换后**角色语音即时热重载**；剧情与有缘之客需要退出后重新进入对应剧情才生效。

## 适用内容

| 内容 | 官方商店版 | 独立 PC 端默认 | 装上本插件后 |
| --- | --- | --- | --- |
| **角色配音** | 保留原有配音 | 陆续重录，88 个日语包中 80 个是空壳 | 全员恢复旧配音（纯新角色自动回退新版） |
| **游戏卡配音** | 保留原有配音 | 不提供，代码层按 `VoiceVersion == 1` 静音 | 解除对话与过场 Timeline 的静音拦截 |
| **有缘之客配音** | 保留原有配音 | 陆续重录，16 个日语包全是空壳 | 恢复旧配音，混搭模式按实装状态自动补全 |
| **心契之约配音** | 不提供日语配音 | 提供日语配音 | 完整保留，专门做了透传保护 |
| **R18 画面** | 普通尺度 | R18 尺度 | 完整保留独立 PC 端 R18 画面与演出 |

## 工作原理

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/how-it-works-dark.svg">
    <img src="./assets/readme/how-it-works.svg" width="100%" alt="工作流程图：读取 Addressables 索引建立包名与字节数映射，按所选模式把 bundle 路径重定向到原版包，再交给 FMOD 加载；卸载走同一套映射">
  </picture>
</p>

插件启动时读一次 `persistentDataPath\com.unity.addressables\file.json`，建立 **包名 → 字节数** 索引（只读，带修改时间缓存）。之后用 Harmony 挂住 `SoundManager` 的加载与卸载入口，把请求路径归一成 `原版` / `_R18` 两条候选，再按模式挑一条返回。

几个刻意的设计：

- **加载与卸载走同一套映射**。否则卸载时会去卸一个从没加载过的路径，导致包泄漏或错卸。
- **`VoiceVersion` 强制归 0**，解除游戏卡的静音判定；但 `IsCanPlayVoiceSound` 内部用深度计数做透传，所以**心契之约的日语配音不会被误关**。
- **`OfficialR18` 模式完全不介入路径**，等于一个干净的对照组。

## 配置项

首次启动后生成 `BepInEx\config\com.bd2.voicerestore.cfg`：

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `Mode` | `FullOriginal` | `FullOriginal` / `HybridFallback` / `OfficialR18` |
| `StubThresholdBytes` | `51200` | 混搭模式下判定空壳的体积阈值（默认 50 KB，空壳约 1.4 KB） |
| `EnableDebugLogs` | `true` | 是否把路径重定向记录到 `BepInEx\LogOutput.log` |
| `ShowFloatingButton` | `false` | 是否启用独立屏幕悬浮条（默认关，用原生设置页切换） |
| `ToggleHotkey` | `F8` | 仅当 `ShowFloatingButton = true` 时，控制悬浮条显隐 |

## 常见问题

<details>
<summary><b>装好了但完全没声音？</b></summary>

按顺序检查：① `BepInEx.cfg` 里 `HideManagerGameObject` 是否为 `true`；② `LogOutput.log` 里有没有 `[BD2 Voice Restore] Loaded` 字样；③ 是否把 dll 放进了 `plugins\BD2VoiceRestore\` 子文件夹而不是 `plugins\` 根目录。
</details>

<details>
<summary><b>游戏更新后插件失效了怎么办？</b></summary>

插件挂的是 `SoundManager` 与 Addressables 的内部结构，游戏大版本更新后可能失配。先看 [Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases) 有没有适配新版本，有就替换 dll；**不要重装 BepInEx**，也不需要重新下载语音包（本地缓存还在）。日志里出现 `Target method not found, skipping patch` 就是这种情况。
</details>

<details>
<summary><b>切了模式没反应？</b></summary>

角色语音是即时热重载的；**剧情和有缘之客需要退出后重新进入对应剧情**才会重新加载语音包。另外首次切到某个模式时，游戏可能正在从 CDN 拉取尚未缓存的包，等一下再试。
</details>

<details>
<summary><b>日志在哪？</b></summary>

`<游戏根目录>\BepInEx\LogOutput.log`。开着 `EnableDebugLogs` 时，每一条路径重定向都会记成 `[AddOrLoadBank] (FullOriginal) 原路径 -> 新路径`，排查问题直接搜 `->`。
</details>

## 开发者：本地编译

无需完整 .NET SDK，PowerShell 7 内置的 Roslyn 即可直接针对游戏目录编译：

```powershell
# 1. 编译（自动探测游戏目录，也可用 $env:BD2_GAME_DIR 或 -GameDir 指定）
pwsh -NoProfile -File .\scripts\build.ps1

# 2. 基于本机真实 file.json 与 Assembly-CSharp.dll 跑自动化验证
pwsh -NoProfile -File .\scripts\test.ps1

# 3. 部署到游戏目录（需已装 BepInEx 5，或传 -BepInExSource <路径>）
pwsh -NoProfile -File .\scripts\install.ps1

# 卸载插件（保留 BepInEx）
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall

# 彻底卸载插件与 BepInEx
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall -RemoveBepInEx

# （可选）从官方 CDN 离线备份原版语音包
pwsh -NoProfile -File .\scripts\backup-voices.ps1 -OutDir .\BD2_VoiceBackup -Language JP
```

代码结构：

| 文件 | 职责 |
| --- | --- |
| `Plugin.cs` | 入口、配置绑定、Harmony 初始化 |
| `VoiceBundleIndex.cs` | 解析 `file.json`，实现三种模式的选包决策 |
| `VoiceRestorePatches.cs` | 路径重定向、静音解除、热重载 |
| `NativeSettingUIIntegration.cs` | 原生设置页 UI 注入 |
| `VoiceSwitcherUI.cs` | 可选悬浮条（`ShowFloatingButton`） |

## Roadmap

- [x] 原版 / 混搭 / 官方三档语音包切换与即时热重载
- [x] 解除独立 PC 端游戏卡剧情静音拦截，保留心契之约日语配音与 R18 画面
- [x] 无缝嵌入游戏原生设置页（`设置 → 语言 → 语音包 [?]`）与官方说明气泡
- [x] 官方 CDN 离线语音包无损提取备份脚本（`scripts/backup-voices.ps1`）
- [ ] **`LocalVoiceBackupDir` 本地离线直读**：若官方彻底拆服或从 CDN 下架原版语音包，将增加本地备份目录优先加载逻辑——通过 `FMODUnity.RuntimeManager.LoadBankFile` 直接加载本地 `.bytes` 并跳过 CDN 下载，确保离线备份永久可用。

## 边界与免责

- 仅修改本地 FMOD 语音路径路由、剧情静音拦截与设置页 UI，**不触碰任何网络通信、数值或战斗逻辑**。
- 任何联机客户端注入在理论上都可能违反官方服务条款（ToS），请自行评估后使用。
- 本项目源码以 [MIT License](./LICENSE) 开源。
