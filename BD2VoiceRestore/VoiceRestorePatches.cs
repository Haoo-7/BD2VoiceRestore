using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace BD2VoiceRestore
{
    internal static class VoiceRestorePatches
    {
        [ThreadStatic]
        internal static int PassthroughVoiceVersionDepth;

        [ThreadStatic]
        private static bool _suppressRewrite;

        [ThreadStatic]
        private static bool _isEnqueuingCompanion;

        private static readonly object BankTrackLock = new object();
        private static readonly Dictionary<string, int> LoadedLocalVoiceBanks =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        internal static SoundManager CapturedSoundManager;
        private static object _defaultVoiceVersionValue = 0;
        private static bool _loggedVoiceVersionIntercept;
        private static int _loggedPassthroughBankCount;
        private static Func<bool> _getIsLoadingSounds;

        internal static bool IsReloading
        {
            get
            {
                if (_getIsLoadingSounds == null)
                {
                    MethodInfo m = AccessTools.Method(typeof(SoundManager), "get_IsLoadingSounds");
                    if (m != null && m.IsStatic && m.ReturnType == typeof(bool))
                    {
                        _getIsLoadingSounds = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), m);
                    }
                    else
                    {
                        _getIsLoadingSounds = () => false;
                    }
                }
                return _getIsLoadingSounds();
            }
        }

        internal static int Apply(Harmony harmony)
        {
            int applied = 0;

            MethodInfo getVoiceVersion = AccessTools.Method(typeof(CensorshipManager), "get_VoiceVersion");
            if (getVoiceVersion != null)
            {
                Type retType = getVoiceVersion.ReturnType;
                _defaultVoiceVersionValue = retType.IsEnum ? Enum.ToObject(retType, 0) : 0;
            }

            applied += TryPatch(
                harmony,
                "CensorshipManager.get_VoiceVersion",
                getVoiceVersion,
                postfix: nameof(GetVoiceVersionPostfix));

            applied += TryPatch(
                harmony,
                "CensorshipManager.get_IsVoiceActorNameTextDisable",
                AccessTools.Method(typeof(CensorshipManager), "get_IsVoiceActorNameTextDisable"),
                postfix: nameof(GetIsVoiceActorNameTextDisablePostfix));

            applied += TryPatch(
                harmony,
                "CensorshipManager.GetVisualNovelVoiceBankAddress",
                AccessTools.Method(typeof(CensorshipManager), "GetVisualNovelVoiceBankAddress"),
                postfix: nameof(GetVisualNovelVoiceBankAddressPostfix));

            applied += TryPatch(
                harmony,
                "SpineInteractionUI_VoiceSetting.IsCanPlayVoiceSound",
                AccessTools.Method(typeof(SpineInteractionUI_VoiceSetting), "IsCanPlayVoiceSound"),
                prefix: nameof(IsCanPlayVoiceSoundPrefix),
                finalizer: nameof(IsCanPlayVoiceSoundFinalizer));

            applied += TryPatch(
                harmony,
                "SoundManager.AddBankSeqBatch",
                AccessTools.Method(typeof(SoundManager), "AddBankSeqBatch"),
                prefix: nameof(AddOrLoadBankPrefix));

            applied += TryPatch(
                harmony,
                "SoundManager.LoadBankSeq",
                AccessTools.Method(typeof(SoundManager), "LoadBankSeq"),
                prefix: nameof(AddOrLoadBankPrefix));

            applied += TryPatch(
                harmony,
                "SoundManager.UnloadBank",
                AccessTools.Method(typeof(SoundManager), "UnloadBank"),
                prefix: nameof(UnloadBankPrefix));

            applied += CompanionFallbackManager.ApplyPatches(harmony);

            return applied;
        }

        internal static bool TryHotReloadLocalVoices(out int unloadedCount, out string statusMessage)
        {
            unloadedCount = 0;

            SoundManager sm = CapturedSoundManager;
            if (sm == null)
            {
                sm = UnityEngine.Object.FindObjectOfType<SoundManager>();
                CapturedSoundManager = sm;
            }

            if (sm == null)
            {
                statusMessage = "语音管理器尚未就绪，配置已保存（重启或切语言生效）";
                return false;
            }

            if (IsReloading)
            {
                statusMessage = "语音包正在加载中，请稍候再试";
                return false;
            }

            CompanionFallbackManager.Clear();

            List<KeyValuePair<string, int>> snapshot;
            lock (BankTrackLock)
            {
                snapshot = new List<KeyValuePair<string, int>>(LoadedLocalVoiceBanks);
                LoadedLocalVoiceBanks.Clear();
            }

            _suppressRewrite = true;
            try
            {
                for (int i = 0; i < snapshot.Count; i++)
                {
                    string bankPath = snapshot[i].Key;
                    int count = snapshot[i].Value;
                    for (int c = 0; c < count; c++)
                    {
                        try
                        {
                            sm.UnloadBank(bankPath, true);
                            unloadedCount++;
                        }
                        catch (Exception ex)
                        {
                            Plugin.Log?.LogWarning($"[HotReload] Failed to unload {bankPath}: {ex.Message}");
                            break;
                        }
                    }
                }
            }
            finally
            {
                _suppressRewrite = false;
            }

            try
            {
                sm.ResetBankSeqBatch();
                sm.LoadLocalizeSound();
                sm.BankSeqBatchStart(false);
                Plugin.Log?.LogInfo($"[HotReload] Mode={Plugin.Mode.Value}, unloaded {unloadedCount} old LocalVoice refs, triggered LoadLocalizeSound.");
                statusMessage = $"已切换并开始热重载（卸载 {unloadedCount} 个旧包）";
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogError($"[HotReload] Failed to reload LocalizeSound: {ex}");
                statusMessage = "热重载失败，请检查日志或重启游戏";
                return false;
            }
        }

        private static int TryPatch(
            Harmony harmony,
            string label,
            MethodBase target,
            string prefix = null,
            string postfix = null,
            string finalizer = null)
        {
            if (target == null)
            {
                Plugin.Log?.LogWarning($"Target method not found, skipping patch: {label}");
                return 0;
            }

            try
            {
                HarmonyMethod pre = prefix != null ? new HarmonyMethod(typeof(VoiceRestorePatches), prefix) : null;
                HarmonyMethod post = postfix != null ? new HarmonyMethod(typeof(VoiceRestorePatches), postfix) : null;
                HarmonyMethod fin = finalizer != null ? new HarmonyMethod(typeof(VoiceRestorePatches), finalizer) : null;
                harmony.Patch(target, pre, post, finalizer: fin);
                return 1;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogError($"Failed to patch {label}: {ex}");
                return 0;
            }
        }

        private static void GetVoiceVersionPostfix(ref object __result)
        {
            if (Plugin.Mode != null && Plugin.Mode.Value == VoiceRestoreMode.OfficialR18)
            {
                return;
            }

            if (PassthroughVoiceVersionDepth == 0)
            {
                if (!_loggedVoiceVersionIntercept && __result != null && Convert.ToInt32(__result) != 0)
                {
                    _loggedVoiceVersionIntercept = true;
                    Plugin.Log?.LogInfo($"[VoiceVersion] Overriding VoiceVersion ({__result}) -> {_defaultVoiceVersionValue}");
                }
                __result = _defaultVoiceVersionValue;
            }
        }

        private static void IsCanPlayVoiceSoundPrefix()
        {
            PassthroughVoiceVersionDepth++;
        }

        private static void IsCanPlayVoiceSoundFinalizer()
        {
            if (PassthroughVoiceVersionDepth > 0)
            {
                PassthroughVoiceVersionDepth--;
            }
        }

        private static void GetIsVoiceActorNameTextDisablePostfix(ref bool __result)
        {
            if (Plugin.RestoreVoiceActorNames != null &&
                Plugin.RestoreVoiceActorNames.Value &&
                Plugin.Mode != null &&
                Plugin.Mode.Value == VoiceRestoreMode.FullOriginal)
            {
                __result = false;
            }
        }

        private static void AddOrLoadBankPrefix(SoundManager __instance, ref string __0, MethodBase __originalMethod)
        {
            if (__instance != null)
            {
                CapturedSoundManager = __instance;
            }

            if (_isEnqueuingCompanion)
            {
                return;
            }

            string companionOriginal = null;
            if (!_suppressRewrite)
            {
                string source = __originalMethod != null ? __originalMethod.Name : "BankLoad";
                RewriteBankPath(ref __0, source, out companionOriginal);
            }

            TrackLocalVoiceBank(__0, +1);

            if (!string.IsNullOrEmpty(companionOriginal) && __instance != null && __originalMethod != null)
            {
                if (CompanionFallbackManager.RegisterR18Companion(__0, companionOriginal))
                {
                    bool prevSuppress = _suppressRewrite;
                    _suppressRewrite = true;
                    _isEnqueuingCompanion = true;
                    try
                    {
                        if (string.Equals(__originalMethod.Name, "AddBankSeqBatch", StringComparison.Ordinal))
                        {
                            __instance.AddBankSeqBatch(companionOriginal);
                        }
                        else if (string.Equals(__originalMethod.Name, "LoadBankSeq", StringComparison.Ordinal))
                        {
                            __instance.LoadBankSeq(companionOriginal);
                        }

                        if (Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
                        {
                            Plugin.Log?.LogInfo($"[HybridFallback] Queued companion original for per-line fallback: {companionOriginal} (backing {__0})");
                        }
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log?.LogWarning($"[HybridFallback] Failed to queue companion original {companionOriginal}: {ex.Message}");
                    }
                    finally
                    {
                        _isEnqueuingCompanion = false;
                        _suppressRewrite = prevSuppress;
                    }
                }
            }
        }

        private static void UnloadBankPrefix(SoundManager __instance, ref string __0)
        {
            if (__instance != null)
            {
                CapturedSoundManager = __instance;
            }

            if (!_suppressRewrite)
            {
                RewriteBankPath(ref __0, "UnloadBank", out _);
            }

            CompanionFallbackManager.UnregisterR18Bank(__0);
            TrackLocalVoiceBank(__0, -1);
        }

        private static void GetVisualNovelVoiceBankAddressPostfix(ref string __result)
        {
            if (!_suppressRewrite)
            {
                RewriteBankPath(ref __result, "GetVisualNovelVoiceBankAddress", out _);
            }
        }

        private static void TrackLocalVoiceBank(string bankPath, int delta)
        {
            if (string.IsNullOrEmpty(bankPath) ||
                !bankPath.StartsWith("LocalVoice", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            lock (BankTrackLock)
            {
                LoadedLocalVoiceBanks.TryGetValue(bankPath, out int current);
                int next = current + delta;
                if (next <= 0)
                {
                    LoadedLocalVoiceBanks.Remove(bankPath);
                }
                else
                {
                    LoadedLocalVoiceBanks[bankPath] = next;
                }
            }
        }

        private static void RewriteBankPath(ref string path, string source, out string companionOriginalPath)
        {
            companionOriginalPath = null;
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            Plugin.EnsureIndexLoaded();
            VoiceRestoreMode mode = Plugin.Mode != null ? Plugin.Mode.Value : VoiceRestoreMode.FullOriginal;
            long threshold = Plugin.StubThresholdBytes != null ? Plugin.StubThresholdBytes.Value : 51200L;

            string original = path;
            string resolved = Plugin.BundleIndex.ResolveBankPath(
                original,
                mode,
                threshold,
                out string reason,
                out companionOriginalPath);
            if (!string.Equals(original, resolved, StringComparison.Ordinal))
            {
                path = resolved;
                if (Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log?.LogInfo($"[{source}] ({reason}) {original} -> {resolved}");
                }
            }
            else if (Plugin.EnableDebugLogs != null &&
                     Plugin.EnableDebugLogs.Value &&
                     _loggedPassthroughBankCount < 10 &&
                     (original.StartsWith("LocalVoice", StringComparison.OrdinalIgnoreCase) ||
                      original.StartsWith("LocalVisualNovel", StringComparison.OrdinalIgnoreCase) ||
                      original.StartsWith("TitleVoice", StringComparison.OrdinalIgnoreCase)))
            {
                _loggedPassthroughBankCount++;
                Plugin.Log?.LogInfo($"[{source}] (Passthrough) {original}");
            }
        }
    }
}
