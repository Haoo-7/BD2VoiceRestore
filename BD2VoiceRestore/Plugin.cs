using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BD2VoiceRestore
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.bd2.voicerestore";
        public const string PluginName = "BD2 Voice Restore";
        public const string PluginVersion = "1.2.4";

        internal static Plugin Instance;
        internal static ManualLogSource Log;
        internal static ConfigEntry<VoiceRestoreMode> Mode;
        internal static ConfigEntry<long> StubThresholdBytes;
        internal static ConfigEntry<bool> RestoreVoiceActorNames;
        internal static ConfigEntry<bool> EnableDebugLogs;
        internal static ConfigEntry<bool> ShowFloatingButton;
        internal static ConfigEntry<KeyCode> ToggleHotkey;
        internal static readonly VoiceBundleIndex BundleIndex = new VoiceBundleIndex();

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            Mode = Config.Bind(
                "General",
                "Mode",
                VoiceRestoreMode.FullOriginal,
                "FullOriginal: restore original voice banks whenever available (new-only characters fall back to _R18). HybridFallback: keep real _R18 banks above StubThresholdBytes and restore stubbed ones. OfficialR18: use official 3.5th anniversary R18 voice banks.");

            StubThresholdBytes = Config.Bind(
                "General",
                "StubThresholdBytes",
                51200L,
                "Bundles smaller than or equal to this size (bytes) are treated as muted stubs in HybridFallback mode (default 50 KB; empty stubs are ~1.4 KB).");

            RestoreVoiceActorNames = Config.Bind(
                "General",
                "RestoreVoiceActorNames",
                false,
                "If true, restore voice actor names in character/costume UI (off by default to respect official R18 client policy; only applies in FullOriginal mode to avoid misattribution).");

            EnableDebugLogs = Config.Bind(
                "Logging",
                "EnableDebugLogs",
                true,
                "Log voice bank path redirections to BepInEx/LogOutput.log.");

            ShowFloatingButton = Config.Bind(
                "UI",
                "ShowFloatingButton",
                false,
                "Show the separate floating voice mode switcher button in-game (off by default; integrated into SettingUI).");

            ToggleHotkey = Config.Bind(
                "UI",
                "ToggleHotkey",
                KeyCode.F8,
                "Hotkey to show or hide the floating voice switcher overlay when ShowFloatingButton is enabled.");

            BundleIndex.SetBundleKeyResolver(AddressablesBundleResolver.TryResolveBundleKey);
            EnsureIndexLoaded();

            _harmony = new Harmony(PluginGuid);
            int patchCount = VoiceRestorePatches.Apply(_harmony);
            patchCount += NativeSettingUIIntegration.Apply(_harmony);

            if (ShowFloatingButton.Value)
            {
                gameObject.AddComponent<VoiceSwitcherUI>();
            }

            Log.LogInfo($"[{PluginName} v{PluginVersion}] Loaded. Mode={Mode.Value}, RestoreVoiceActorNames={RestoreVoiceActorNames.Value}, ShowFloatingButton={ShowFloatingButton.Value}, IndexEntries={BundleIndex.EntryCount}, AppliedPatches={patchCount}");
        }

        internal static void EnsureIndexLoaded()
        {
            try
            {
                string fileJsonPath = Path.Combine(
                    Application.persistentDataPath,
                    "com.unity.addressables",
                    "file.json");

                bool wasLoaded = BundleIndex.IsLoaded;
                if (BundleIndex.LoadFromFile(fileJsonPath) && !wasLoaded)
                {
                    Log?.LogInfo($"Loaded Addressables file.json index ({BundleIndex.EntryCount} entries) from: {fileJsonPath}");
                }
            }
            catch (Exception ex)
            {
                Log?.LogWarning($"Failed to load file.json index: {ex.Message}");
            }
        }
    }
}
