using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using HarmonyLib;

namespace BD2VoiceRestore
{
    /// <summary>
    /// Provides per-line fallback to original voice banks in HybridFallback mode when an official
    /// R18 bank is real (above StubThresholdBytes) but omits specific lines (e.g. Bella's 122 lines
    /// missing from Local_Char061103_JP_R18.bytes).
    /// </summary>
    internal static class CompanionFallbackManager
    {
        private static readonly object SyncLock = new object();
        private static readonly Fsb5BankIndex SampleIndex = new Fsb5BankIndex();

        // Maps R18 bank path -> companion original bank path
        private static readonly Dictionary<string, string> R18ToOriginal =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Reference count of active R18 banks backed by each companion original bank
        private static readonly Dictionary<string, int> CompanionRefCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // Original bank paths queued for download/indexing (intercepted before FMOD Studio loads them)
        private static readonly HashSet<string> PendingCompanions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Tracks companion bank paths we already indexed to avoid duplicate header scans
        private static readonly HashSet<string> IndexedCompanions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Throttle per-key debug logs so repeated lines do not spam the log file
        private static readonly HashSet<string> LoggedFallbackKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static readonly int CreateSoundExInfoSize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO));

        private static Type _nonBlockingOpType;
        private static FieldInfo _opBankIdField;
        private static FieldInfo _opBankPathField;
        private static PropertyInfo _opIsDoneProp;
        private static PropertyInfo _opResultProp;
        private static PropertyInfo _opLoadingStateProp;
        private static bool _opReflectionReady;

        internal static int ApplyPatches(Harmony harmony)
        {
            int applied = 0;

            MethodInfo loadBankFile = AccessTools.Method(
                typeof(RuntimeManager),
                "LoadBankFile",
                new[] { typeof(string), typeof(string), typeof(bool) });
            applied += TryPatch(harmony, "RuntimeManager.LoadBankFile", loadBankFile, prefix: nameof(LoadBankFilePrefix));

            MethodInfo beginNonBlocking = AccessTools.Method(
                typeof(RuntimeManager),
                "BeginLoadBankFileNonBlocking",
                new[] { typeof(string), typeof(string), typeof(bool) });
            applied += TryPatch(harmony, "RuntimeManager.BeginLoadBankFileNonBlocking", beginNonBlocking, prefix: nameof(BeginLoadBankFileNonBlockingPrefix));

            MethodInfo voiceEventCallback = AccessTools.Method(
                typeof(SoundManager),
                "VoiceEventCallback",
                new[] { typeof(EVENT_CALLBACK_TYPE), typeof(IntPtr), typeof(IntPtr) });
            applied += TryPatch(harmony, "SoundManager.VoiceEventCallback", voiceEventCallback, prefix: nameof(VoiceEventCallbackPrefix));

            EnsureOpReflection();
            return applied;
        }

        internal static bool RegisterR18Companion(string r18BankPath, string originalBankPath)
        {
            if (string.IsNullOrEmpty(r18BankPath) || string.IsNullOrEmpty(originalBankPath))
            {
                return false;
            }

            if (string.Equals(r18BankPath, originalBankPath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // TitleVoice does not use programmer-sound audio table keys.
            if (originalBankPath.StartsWith("TitleVoice", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            bool shouldEnqueue = false;
            lock (SyncLock)
            {
                R18ToOriginal[r18BankPath] = originalBankPath;
                CompanionRefCounts.TryGetValue(originalBankPath, out int count);
                CompanionRefCounts[originalBankPath] = count + 1;

                if (PendingCompanions.Add(originalBankPath))
                {
                    shouldEnqueue = !IndexedCompanions.Contains(originalBankPath);
                }
            }

            return shouldEnqueue;
        }

        internal static void UnregisterR18Bank(string bankPath)
        {
            if (string.IsNullOrEmpty(bankPath))
            {
                return;
            }

            bool shouldRemove = false;
            string originalBankPath = null;

            lock (SyncLock)
            {
                if (!R18ToOriginal.TryGetValue(bankPath, out originalBankPath))
                {
                    return;
                }

                if (!CompanionRefCounts.TryGetValue(originalBankPath, out int count))
                {
                    return;
                }

                int next = count - 1;
                if (next <= 0)
                {
                    CompanionRefCounts.Remove(originalBankPath);
                    PendingCompanions.Remove(originalBankPath);
                    IndexedCompanions.Remove(originalBankPath);
                    R18ToOriginal.Remove(bankPath);
                    shouldRemove = true;
                }
                else
                {
                    CompanionRefCounts[originalBankPath] = next;
                }
            }

            if (shouldRemove && originalBankPath != null)
            {
                SampleIndex.UnregisterBank(originalBankPath);
                if (Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log?.LogInfo($"[HybridFallback] Unregistered companion original bank: {originalBankPath}");
                }
            }
        }

        internal static void Clear()
        {
            lock (SyncLock)
            {
                R18ToOriginal.Clear();
                CompanionRefCounts.Clear();
                PendingCompanions.Clear();
                IndexedCompanions.Clear();
                LoggedFallbackKeys.Clear();
            }
            SampleIndex.Clear();
        }

        private static bool IsActiveCompanionBank(string bankId)
        {
            if (string.IsNullOrEmpty(bankId))
            {
                return false;
            }

            if (Plugin.Mode == null || Plugin.Mode.Value != VoiceRestoreMode.HybridFallback)
            {
                return false;
            }

            lock (SyncLock)
            {
                return PendingCompanions.Contains(bankId);
            }
        }

        private static void IndexCompanionFile(string bankId, string bankFilePath)
        {
            bool alreadyIndexed;
            lock (SyncLock)
            {
                alreadyIndexed = IndexedCompanions.Contains(bankId);
            }

            if (alreadyIndexed)
            {
                return;
            }

            int count = SampleIndex.RegisterBankFile(bankId, bankFilePath);
            if (count > 0)
            {
                lock (SyncLock)
                {
                    IndexedCompanions.Add(bankId);
                }
                if (Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log?.LogInfo($"[HybridFallback] Indexed {count} fallback samples from companion original: {bankId}");
                }
            }
            else
            {
                Plugin.Log?.LogWarning($"[HybridFallback] Could not parse FSB5 samples from companion original: {bankId} ({bankFilePath})");
            }
        }

        private static bool LoadBankFilePrefix(string __0, string __1)
        {
            if (!IsActiveCompanionBank(__0))
            {
                return true;
            }

            IndexCompanionFile(__0, __1);
            return false;
        }

        private static bool BeginLoadBankFileNonBlockingPrefix(string __0, string __1, ref object __result)
        {
            if (!IsActiveCompanionBank(__0))
            {
                return true;
            }

            IndexCompanionFile(__0, __1);

            object completedOp = CreateCompletedOperation(__0, __1);
            if (completedOp == null)
            {
                // Fallback safely to normal loading only if reflection failed unexpectedly.
                return true;
            }

            __result = completedOp;
            return false;
        }

        private static bool VoiceEventCallbackPrefix(
            EVENT_CALLBACK_TYPE __0,
            IntPtr __2,
            ref RESULT __result)
        {
            if (__0 != EVENT_CALLBACK_TYPE.CREATE_PROGRAMMER_SOUND ||
                __2 == IntPtr.Zero ||
                Plugin.Mode == null ||
                Plugin.Mode.Value != VoiceRestoreMode.HybridFallback ||
                SampleIndex.SampleCount == 0)
            {
                return true;
            }

            try
            {
                PROGRAMMER_SOUND_PROPERTIES props =
                    (PROGRAMMER_SOUND_PROPERTIES)Marshal.PtrToStructure(__2, typeof(PROGRAMMER_SOUND_PROPERTIES));
                string soundKey = (string)props.name;
                if (string.IsNullOrEmpty(soundKey))
                {
                    return true;
                }

                // If the loaded R18 bank has this exact line, keep the official R18 voice untouched.
                FMOD.Studio.System studio = RuntimeManager.StudioSystem;
                if (studio.getSoundInfo(soundKey, out SOUND_INFO _) == RESULT.OK)
                {
                    return true;
                }

                // Line missing in R18: fall back to the indexed companion original bank.
                if (!SampleIndex.TryResolve(soundKey, out Fsb5SampleRef sampleRef))
                {
                    return true;
                }

                FMOD.System core = RuntimeManager.CoreSystem;
                CREATESOUNDEXINFO exinfo = new CREATESOUNDEXINFO
                {
                    cbsize = CreateSoundExInfoSize,
                    fileoffset = sampleRef.FsbOffset,
                    length = sampleRef.FsbLength,
                    initialsubsound = sampleRef.SubsoundIndex
                };

                MODE mode = MODE.CREATESTREAM | MODE.IGNORETAGS | MODE.LOOP_OFF;
                RESULT createRes = core.createSound(sampleRef.FilePath, mode, ref exinfo, out Sound parentSound);
                if (createRes != RESULT.OK || !parentSound.hasHandle())
                {
                    Plugin.Log?.LogWarning($"[HybridFallback] Failed to open original fallback sound '{soundKey}' from {sampleRef.SourceBankName}: {createRes}");
                    return true;
                }

                // Passing parentSound + subsoundIndex matches FMOD Studio's own programmer sound contract,
                // so DESTROY_PROGRAMMER_SOUND releases parentSound cleanly without extra tracking.
                props.sound = parentSound.handle;
                props.subsoundIndex = sampleRef.SubsoundIndex;
                Marshal.StructureToPtr(props, __2, fDeleteOld: false);

                bool firstLog;
                lock (SyncLock)
                {
                    firstLog = LoggedFallbackKeys.Add(soundKey);
                }
                if (firstLog && Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log?.LogInfo($"[HybridFallback] Missing in R18 -> fallback original: {soundKey} ({sampleRef.SourceBankName}, sub={sampleRef.SubsoundIndex})");
                }

                __result = RESULT.OK;
                return false;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning($"[HybridFallback] Fallback callback error: {ex.Message}");
                return true;
            }
        }

        private static void EnsureOpReflection()
        {
            if (_opReflectionReady)
            {
                return;
            }

            try
            {
                _nonBlockingOpType = typeof(RuntimeManager).GetNestedType(
                    "NonBlockingBankLoadOperation",
                    BindingFlags.Public | BindingFlags.NonPublic);
                if (_nonBlockingOpType == null)
                {
                    return;
                }

                const BindingFlags instFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _opBankIdField = _nonBlockingOpType.GetField("BankId", instFlags);
                _opBankPathField = _nonBlockingOpType.GetField("BankPath", instFlags);
                _opIsDoneProp = _nonBlockingOpType.GetProperty("IsDone", instFlags);
                _opResultProp = _nonBlockingOpType.GetProperty("Result", instFlags);
                _opLoadingStateProp = _nonBlockingOpType.GetProperty("LoadingState", instFlags);

                _opReflectionReady =
                    _opBankIdField != null &&
                    _opBankPathField != null &&
                    _opIsDoneProp != null &&
                    _opResultProp != null &&
                    _opLoadingStateProp != null;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning($"[HybridFallback] Failed to initialize NonBlockingBankLoadOperation reflection: {ex.Message}");
            }
        }

        private static object CreateCompletedOperation(string bankId, string bankPath)
        {
            if (!_opReflectionReady)
            {
                EnsureOpReflection();
            }

            if (!_opReflectionReady || _nonBlockingOpType == null)
            {
                return null;
            }

            try
            {
                object op = Activator.CreateInstance(_nonBlockingOpType);
                _opBankIdField.SetValue(op, bankId);
                _opBankPathField.SetValue(op, bankPath);
                _opResultProp.SetValue(op, RESULT.OK, null);
                _opLoadingStateProp.SetValue(op, LOADING_STATE.LOADED, null);
                _opIsDoneProp.SetValue(op, true, null);
                return op;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning($"[HybridFallback] Failed to create completed NonBlockingBankLoadOperation: {ex.Message}");
                return null;
            }
        }

        private static int TryPatch(
            Harmony harmony,
            string label,
            MethodBase target,
            string prefix = null)
        {
            if (target == null)
            {
                Plugin.Log?.LogWarning($"Target method not found, skipping patch: {label}");
                return 0;
            }

            try
            {
                HarmonyMethod pre = prefix != null ? new HarmonyMethod(typeof(CompanionFallbackManager), prefix) : null;
                harmony.Patch(target, pre);
                return 1;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogError($"Failed to patch {label}: {ex}");
                return 0;
            }
        }
    }
}
