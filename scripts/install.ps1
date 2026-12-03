param(
    [string]$GameDir = '',
    [string]$BepInExSource = '',
    [switch]$Uninstall,
    [switch]$RemoveBepInEx
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    if (-not [string]::IsNullOrWhiteSpace($env:BD2_GAME_DIR)) {
        $GameDir = $env:BD2_GAME_DIR
    } else {
        foreach ($drive in @('C', 'D', 'E', 'F')) {
            $candidate = "${drive}:\Neowiz\Browndust2\BrownDust2_10000002"
            if (Test-Path (Join-Path $candidate 'BrownDust II.exe')) {
                $GameDir = $candidate
                break
            }
        }
    }
}
if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "BrownDust 2 installation not found. Pass -GameDir <path> or set `$env:BD2_GAME_DIR."
}

$repoRoot = Split-Path $PSScriptRoot -Parent
$builtDll = Join-Path $repoRoot 'dist\BD2VoiceRestore.dll'
$gameExe = Join-Path $GameDir 'BrownDust II.exe'
$pluginDir = Join-Path $GameDir 'BepInEx\plugins\BD2VoiceRestore'
$targetDll = Join-Path $pluginDir 'BD2VoiceRestore.dll'

if (-not (Test-Path $gameExe)) {
    throw "BrownDust II.exe not found in GameDir: $GameDir"
}

if ($Uninstall) {
    if (Test-Path $pluginDir) {
        Remove-Item -Path $pluginDir -Recurse -Force
        Write-Host "Removed plugin directory: $pluginDir"
    } else {
        Write-Host "Plugin directory not present: $pluginDir"
    }

    if ($RemoveBepInEx) {
        foreach ($item in @('winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'changelog.txt', 'BepInEx')) {
            $p = Join-Path $GameDir $item
            if (Test-Path $p) {
                Remove-Item -Path $p -Recurse -Force
                Write-Host "Removed BepInEx item: $p"
            }
        }
    }
    exit 0
}

if (-not (Test-Path $builtDll)) {
    throw "Built plugin DLL not found: $builtDll. Run scripts\build.ps1 first."
}

# Install clean BepInEx 5 core files if not already present (never overwrite existing config/plugins)
$bepCoreTarget = Join-Path $GameDir 'BepInEx\core\BepInEx.dll'
if (-not (Test-Path $bepCoreTarget) -or -not (Test-Path (Join-Path $GameDir 'winhttp.dll'))) {
    if ([string]::IsNullOrWhiteSpace($BepInExSource) -or -not (Test-Path $BepInExSource)) {
        throw "未在游戏目录检测到 BepInEx 5。请先从 GitHub 下载 BepInEx_win_x64_5.4.23.x 解压到游戏根目录，或通过 -BepInExSource <路径> 指定 BepInEx 目录。"
    }
    Write-Host "Installing BepInEx 5 core from $BepInExSource ..."
    foreach ($rootFile in @('winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'changelog.txt')) {
        $srcFile = Join-Path $BepInExSource $rootFile
        $dstFile = Join-Path $GameDir $rootFile
        if ((Test-Path $srcFile) -and -not (Test-Path $dstFile)) {
            Copy-Item -Path $srcFile -Destination $dstFile -Force
        }
    }

    $srcCore = Join-Path $BepInExSource 'BepInEx\core'
    $dstCore = Join-Path $GameDir 'BepInEx\core'
    New-Item -ItemType Directory -Path $dstCore -Force | Out-Null
    Copy-Item -Path (Join-Path $srcCore '*') -Destination $dstCore -Recurse -Force
} else {
    Write-Host "Existing BepInEx installation detected; keeping existing core/config."
}

$running = Get-Process -Name 'BrownDust II' -ErrorAction SilentlyContinue
if ($running) {
    throw "检测到游戏《BrownDust II》正在运行中，请先关闭游戏窗口后再重新运行安装脚本，以免 BD2VoiceRestore.dll 被占用无法覆盖。"
}

New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null
Copy-Item -Path $builtDll -Destination $targetDll -Force
Write-Host "Deployed plugin: $targetDll"

# Pre-create config only if not already present
$configDir = Join-Path $GameDir 'BepInEx\config'
$configPath = Join-Path $configDir 'com.bd2.voicerestore.cfg'
if (-not (Test-Path $configPath)) {
    New-Item -ItemType Directory -Path $configDir -Force | Out-Null
    $defaultCfg = @'
## Settings file was created by plugin BD2 Voice Restore v1.2.3
## Plugin GUID: com.bd2.voicerestore

[General]

## FullOriginal: restore original voice banks whenever available (new-only characters fall back to _R18). HybridFallback: keep real _R18 banks above StubThresholdBytes and restore stubbed ones. OfficialR18: use official 3.5th anniversary R18 voice banks.
# Setting type: VoiceRestoreMode
# Default value: FullOriginal
# Acceptable values: FullOriginal, HybridFallback, OfficialR18
Mode = FullOriginal

## Bundles smaller than or equal to this size (bytes) are treated as muted stubs in HybridFallback mode (default 50 KB; empty stubs are ~1.4 KB).
# Setting type: Int64
# Default value: 51200
StubThresholdBytes = 51200

## If true, restore voice actor names in character/costume UI (off by default to respect official R18 client policy; only applies in FullOriginal mode to avoid misattribution).
# Setting type: Boolean
# Default value: false
RestoreVoiceActorNames = false

[Logging]

## Log voice bank path redirections to BepInEx/LogOutput.log.
# Setting type: Boolean
# Default value: true
EnableDebugLogs = true

[UI]

## Show the separate floating voice mode switcher button in-game (off by default; integrated into SettingUI).
# Setting type: Boolean
# Default value: false
ShowFloatingButton = false

## Hotkey to show or hide the floating voice switcher overlay when ShowFloatingButton is enabled.
# Setting type: KeyCode
# Default value: F8
ToggleHotkey = F8
'@
    [System.IO.File]::WriteAllText($configPath, $defaultCfg, [System.Text.Encoding]::UTF8)
    Write-Host "Created default config: $configPath"
} else {
    $existingCfg = [System.IO.File]::ReadAllText($configPath, [System.Text.Encoding]::UTF8)
    $updated = $false
    if ($existingCfg -match '(?m)^ShowFloatingButton\s*=\s*true\s*$') {
        $existingCfg = [regex]::Replace($existingCfg, '(?m)^ShowFloatingButton\s*=\s*true\s*$', 'ShowFloatingButton = false')
        $updated = $true
    }
    if ($existingCfg -match '(?m)^RestoreVoiceActorNames\s*=\s*true\s*$') {
        $existingCfg = [regex]::Replace($existingCfg, '(?m)^RestoreVoiceActorNames\s*=\s*true\s*$', 'RestoreVoiceActorNames = false')
        $updated = $true
    }
    if ($updated) {
        [System.IO.File]::WriteAllText($configPath, $existingCfg, [System.Text.Encoding]::UTF8)
        Write-Host "Updated defaults (ShowFloatingButton=false, RestoreVoiceActorNames=false) in: $configPath"
    } else {
        Write-Host "Existing config preserved: $configPath"
    }
}

# Ensure HideManagerGameObject = true in BepInEx.cfg so Unity 2022 does not destroy BepInEx manager on scene load
$bepCfgPath = Join-Path $configDir 'BepInEx.cfg'
if (Test-Path $bepCfgPath) {
    $bepCfg = [System.IO.File]::ReadAllText($bepCfgPath, [System.Text.Encoding]::UTF8)
    if ($bepCfg -match '(?m)^HideManagerGameObject\s*=\s*false\s*$') {
        $bepCfg = [regex]::Replace($bepCfg, '(?m)^HideManagerGameObject\s*=\s*false\s*$', 'HideManagerGameObject = true')
        [System.IO.File]::WriteAllText($bepCfgPath, $bepCfg, [System.Text.Encoding]::UTF8)
        Write-Host "Updated HideManagerGameObject = true in: $bepCfgPath"
    }
}
