<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/hero-dark.en.webp">
    <img src="./assets/readme/hero-light.en.webp" width="100%" alt="BD2VoiceRestore — Restore original voices on Brown Dust 2's 3.5th Anniversary Standalone PC Client, switchable from the native Settings menu">
  </picture>
</p>

<p align="center">
  <a href="./README.md">中文</a> ·
  <b>English</b> ·
  <a href="./README.ja.md">日本語</a> ·
  <a href="./README.ko.md">한국어</a>
</p>

<p align="center">
  <a href="https://github.com/Haoo-7/BD2VoiceRestore/releases"><img src="https://img.shields.io/github/v/release/Haoo-7/BD2VoiceRestore?label=Download&color=075985&labelColor=454545&style=flat" alt="Download"></a> <img src="https://img.shields.io/badge/Game-BD2%203.5th%20PC%20v2.40.15-075985?style=flat&labelColor=454545" alt="Game: BD2 3.5th PC v2.40.15"> <img src="https://img.shields.io/badge/OS-Windows%20%28x64%29-075985?style=flat&labelColor=454545" alt="OS: Windows (x64)">
  <br>
  <img src="https://img.shields.io/badge/Framework-BepInEx%205%20%28x64%29-075985?style=flat&labelColor=454545" alt="Framework: BepInEx 5 (x64)"> <img src="https://img.shields.io/badge/Modes-Original%20%7C%20Hybrid%20%7C%20Official-075985?style=flat&labelColor=454545" alt="Modes: Original | Hybrid | Official"> <a href="https://github.com/Haoo-7/BD2VoiceRestore/blob/main/LICENSE"><img src="https://img.shields.io/badge/MIT-075985?style=flat" alt="MIT"></a>
</p>

**Brown Dust 2's 3.5th Anniversary Standalone PC Client** replaced 80 out of 88 Japanese character voice packs with `1.4 KB` empty stubs. Install this mod to bring back all the original voice actors.
<sub>Game v2.40.15 · Mod v1.2.5</sub>

<p align="center">
  <img src="./assets/readme/settings.webp" width="100%" alt="In-game screenshot: Language tab in the native Settings menu, with the injected Voice Pack row highlighted in blue (Original / Hybrid / Official)">
</p>

<p align="center"><sub>In-game screenshot · Only the row highlighted in blue is added by the mod; everything else is native UI (in-game mod labels are currently displayed in Chinese: 原版 / 混搭 / 官方)</sub></p>

## What It Does

No bundling old client audio, no repacking, and no overwriting any game files—at runtime, it simply redirects bundle paths back to the original voice packs on the official CDN.

As a result, you get the original voice cast back while **fully preserving the R18 visuals and scenes exclusive to the standalone PC client**. Japanese voices for Secret Events / Interactions (心契之约) remain untouched, and Story / Game Pack scenes that were muted in code will speak again.

## Installation

**① Install BepInEx 5 (x64)**

Download `BepInEx_win_x64_5.4.23.x.zip` from [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) and extract it to the game root directory (the same folder as `BrownDust II.exe`; verify that `winhttp.dll` and the `BepInEx` folder are present).

Launch the game once to generate the config files, then open `BepInEx\config\BepInEx.cfg` and set this option under `[Chainloader]` to `true`:

```ini
[Chainloader]
HideManagerGameObject = true
```

> [!IMPORTANT]
> This setting **must be enabled**. Unity 2022 destroys plugin manager GameObjects on scene transitions; without it, the plugin will stop working after changing scenes.

**② Install the Plugin**

Download `BD2VoiceRestore.dll` from [Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases) and place it at:

```text
<Game Root>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll
```

**③ Launch the Game**

When loading or switching back to Japanese voices for the first time, the game will automatically download previously uncached original voice packs from the official CDN via built-in Addressables. **The first load may take a few extra seconds**; subsequent loads use the local cache instantly.

**Uninstall**: Simply delete the `BepInEx\plugins\BD2VoiceRestore` folder and the game immediately returns to its original state (the plugin never writes to or modifies any game files).

### Quick Install: Let an AI Agent Do It

If you have an AI Agent with local shell access (such as Antigravity, Claude Code, Codex, Cursor, etc.), you can send it the repository URL along with the prompt below to let it locate your game folder, download the files, and finish setup automatically:

```text
Please follow the instructions in this repository to install the BD2VoiceRestore voice-restoration plugin for the Brown Dust 2 standalone PC client:
https://github.com/Haoo-7/BD2VoiceRestore

Requirements:
1. Locate the game installation directory on this machine (where BrownDust II.exe resides) and confirm the game is not currently running.
2. If BepInEx 5 (win_x64) is not yet installed in the game directory, download it from BepInEx Releases and extract it to the game root.
3. Download the latest BD2VoiceRestore.dll from this repository's Releases (or clone the source and build with scripts/build.ps1) and place it at <Game Root>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll.
4. Ensure HideManagerGameObject = true under [Chainloader] in <Game Root>\BepInEx\config\BepInEx.cfg (if the file has not been generated yet, guide me to launch the game once or pre-create the config).
5. Report the verification results and steps taken once installation is complete.
```

## In-Game Switching (3 Modes)

The toggle lives directly inside the native Settings menu with matching official UI styling—no hotkeys to memorize and no external overlay windows.

Under **Settings → Language**, a new **Voice Pack** (`语音包`) row appears below **Voice Language**:

| Mode | Behavior | When to Use |
| --- | --- | --- |
| **Original (`原版`)** `FullOriginal` | Restores original voices for all characters, Fated Guests, NPCs, and story scenes that have original packs; brand-new characters without an original pack (e.g. `021001`) automatically fall back to the new version | For the classic original experience (default) |
| **Hybrid (`混搭`)** `HybridFallback` | Restores original voices for packs stubbed to `1.4 KB`; uses the new voice actor if the official client already ships a real re-recorded pack | To keep official re-recordings as they roll out |
| **Official (`官方`)** `OfficialR18` | Uses the 3.5th Anniversary official default voices entirely | For instant A/B comparison |

Click **`?`** next to the row anytime to view the mode descriptions. Switching **hot-reloads character voices immediately**; story scenes and Fated Guests require exiting and re-entering the scene to take effect.

## What Is Covered

| Content | Official Store Version | Standalone PC Default | With BD2VoiceRestore |
| --- | --- | --- | --- |
| **Character Voices** | Original voices | Gradually re-recorded; 80 of 88 JP packs are stubs | All original voices restored (new-only characters auto-fallback) |
| **Story / Pack Voices** | Original voices | Unavailable; muted in code via `VoiceVersion == 1` | Removes mute check for dialogue & cutscene Timelines |
| **Fated Guest Voices** | Original voices | Gradually re-recorded; all 16 JP packs are stubs | Original voices restored; Hybrid mode fills in new recordings |
| **Secret Events (心契之约)** | No Japanese voices | Japanese voices available | Fully preserved with dedicated passthrough protection |
| **R18 Visuals** | Standard rating | R18 rating | Standalone PC R18 visuals & animations fully preserved |

## How It Works

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/how-it-works-dark.en.svg">
    <img src="./assets/readme/how-it-works.en.svg" width="100%" alt="Workflow diagram: read Addressables index to map bundle names to byte sizes, redirect bundle paths to original packs based on the selected mode, and hand off to FMOD; unloading uses the exact same mapping">
  </picture>
</p>

On startup, the plugin reads `persistentDataPath\com.unity.addressables\file.json` once to build a **bundle name → byte size** index (read-only, cached by modification time). It then hooks `SoundManager`'s load and unload entry points via Harmony, normalizing requested paths into `original` / `_R18` candidates and returning one based on the active mode.

A few intentional design choices:

- **Load and unload share the exact same mapping**. Otherwise unloading would attempt to unload a path that was never loaded, causing bank leaks or wrong unloads.
- **`VoiceVersion` is forced to `0`** to lift the Story / Pack muting check, while `IsCanPlayVoiceSound` uses a thread-local depth counter for passthrough so **Japanese voices in Secret Events (心契之约) are never accidentally silenced**.
- **`OfficialR18` mode bypasses path rewriting completely**, serving as a clean control baseline.

## Configuration

Generated at `BepInEx\config\com.bd2.voicerestore.cfg` after the first launch:

| Key | Default | Description |
| --- | --- | --- |
| `Mode` | `FullOriginal` | `FullOriginal` / `HybridFallback` / `OfficialR18` |
| `StubThresholdBytes` | `51200` | Byte-size threshold used in Hybrid mode to detect empty stubs (default 50 KB; stubs are ~1.4 KB) |
| `EnableDebugLogs` | `true` | Whether to log path redirections to `BepInEx\LogOutput.log` |
| `ShowFloatingButton` | `false` | Whether to enable the standalone on-screen floating panel (off by default; use native Settings UI instead) |
| `ToggleHotkey` | `F8` | Toggles the floating panel visibility when `ShowFloatingButton = true` |

## FAQ

<details>
<summary><b>Installed everything, but there is no sound at all?</b></summary>

Check in order: ① Is `HideManagerGameObject` set to `true` in `BepInEx.cfg`? ② Does `LogOutput.log` contain `[BD2 Voice Restore] Loaded`? ③ Is the DLL placed inside the `plugins\BD2VoiceRestore\` subfolder rather than directly in `plugins\`?
</details>

<details>
<summary><b>What if the plugin stops working after a game update?</b></summary>

The plugin hooks internal structures of `SoundManager` and Addressables, which may change across major game updates. Check [Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases) for an updated build and replace the DLL. **Do not reinstall BepInEx**, and there is no need to re-download voice packs (your local cache remains intact). Seeing `Target method not found, skipping patch` in the log indicates this exact mismatch.
</details>

<details>
<summary><b>Switched modes, but nothing changed?</b></summary>

Character voices hot-reload immediately; **story scenes and Fated Guests require exiting and re-entering the scene** to reload their voice banks. Also, the first time you switch to a mode, the game may still be fetching uncached bundles from the CDN—wait a moment and try again.
</details>

<details>
<summary><b>Where are the logs?</b></summary>

`<Game Root>\BepInEx\LogOutput.log`. When `EnableDebugLogs` is enabled, every path redirection is logged as `[AddOrLoadBank] (FullOriginal) oldPath -> newPath`—search for `->` to troubleshoot.
</details>

## Developers: Local Build

No full .NET SDK required—PowerShell 7's built-in Roslyn compiles directly against your game directory:

```powershell
# 1. Build (auto-detects game directory, or pass via $env:BD2_GAME_DIR / -GameDir)
pwsh -NoProfile -File .\scripts\build.ps1

# 2. Run automated tests against your local file.json and Assembly-CSharp.dll
pwsh -NoProfile -File .\scripts\test.ps1

# 3. Deploy to the game directory (requires BepInEx 5, or pass -BepInExSource <path>)
pwsh -NoProfile -File .\scripts\install.ps1

# Uninstall plugin only (keep BepInEx)
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall

# Uninstall both plugin and BepInEx completely
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall -RemoveBepInEx

# (Optional) Back up original voice packs offline from the official CDN
pwsh -NoProfile -File .\scripts\backup-voices.ps1 -OutDir .\BD2_VoiceBackup -Language JP
```

Code structure:

| File | Responsibility |
| --- | --- |
| `Plugin.cs` | Entry point, config binding, Harmony initialization |
| `VoiceBundleIndex.cs` | Parses `file.json` and resolves bundle selection for all three modes |
| `VoiceRestorePatches.cs` | Path redirection, mute removal, hot reload |
| `NativeSettingUIIntegration.cs` | Native Settings menu UI injection |
| `VoiceSwitcherUI.cs` | Optional floating panel (`ShowFloatingButton`) |

## Roadmap

- [x] Three-mode voice pack switching (`Original` / `Hybrid` / `Official`) with instant hot reload
- [x] Remove Story / Pack mute check on the standalone PC client while preserving Secret Event JP voices and R18 visuals
- [x] Seamless native Settings integration (`Settings → Language → Voice Pack [?]`) with official-style tooltip
- [x] Lossless offline backup script for original voice packs from the official CDN (`scripts/backup-voices.ps1`)
- [ ] **`LocalVoiceBackupDir` local offline loading**: If the official service shuts down or removes original voice packs from the CDN, prioritize loading local `.bytes` files directly via `FMODUnity.RuntimeManager.LoadBankFile` and skip CDN downloads so offline backups stay usable permanently.

## Scope & Disclaimer

- Only modifies local FMOD voice path routing, story mute checks, and Settings UI—**never touches network traffic, stats, or combat logic**.
- Any client-side injection in an online game can theoretically violate the official Terms of Service (ToS); use at your own discretion.
- Source code is open-sourced under the [MIT License](./LICENSE).
