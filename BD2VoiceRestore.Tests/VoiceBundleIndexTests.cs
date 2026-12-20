using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BD2VoiceRestore.Tests
{
    public static class VoiceBundleIndexTests
    {
        public static int Run(string fileJsonPath, string assemblyCSharpPath)
        {
            return Run(fileJsonPath, assemblyCSharpPath, null);
        }

        public static int Run(string fileJsonPath, string assemblyCSharpPath, string catalogJsonPath)
        {
            Assert(File.Exists(fileJsonPath), $"file.json not found: {fileJsonPath}");
            Assert(File.Exists(assemblyCSharpPath), $"Assembly-CSharp.dll not found: {assemblyCSharpPath}");

            // Verify ExtractBundleKey normalization across both file.json and catalog_alpha.json formats
            Assert(VoiceBundleIndex.ExtractBundleKey("localize-localizesound-localvoice_jp_assets_localvoice_jp") == "localvoice_jp",
                "ExtractBundleKey failed for folder readableName");
            Assert(VoiceBundleIndex.ExtractBundleKey(@"{BDNetwork.CdnInfo.Info}\StandaloneWindows64\High\2.40.15\localize-localizesound-localvoice_jp_assets_localvoice_jp.bundle") == "localvoice_jp",
                "ExtractBundleKey failed for catalog folder bundle InternalId");
            Assert(VoiceBundleIndex.ExtractBundleKey(@"{BDNetwork.CdnInfo.Info}\StandaloneWindows64\High\2.40.15\localize-localizesound-localvoice_jp_assets_localvoice_jp/local_common_000101_jp.bytes.bundle") == "localvoice_jp/local_common_000101_jp.bytes",
                "ExtractBundleKey failed for catalog file bundle InternalId");

            var index = new VoiceBundleIndex();
            Assert(index.LoadFromFile(fileJsonPath), "LoadFromFile returned false");
            Assert(index.EntryCount > 10000, $"Expected > 10000 entries, got {index.EntryCount}");

            string resolvedCatalogPath = catalogJsonPath;
            if (string.IsNullOrEmpty(resolvedCatalogPath))
            {
                resolvedCatalogPath = Path.Combine(Path.GetDirectoryName(fileJsonPath), "catalog_alpha.json");
            }
            Assert(File.Exists(resolvedCatalogPath), $"catalog_alpha.json not found: {resolvedCatalogPath}");

            var catalogBundleMap = LoadCatalogVoiceBundleMap(resolvedCatalogPath);
            int resolverCalls = 0;
            index.SetBundleKeyResolver((string assetPath, out bool isReady) =>
            {
                resolverCalls++;
                isReady = true;
                return catalogBundleMap.TryGetValue(assetPath, out string bundleKey) ? bundleKey : null;
            });
            Console.WriteLine($"[PASS] Loaded {index.EntryCount} entries from file.json + {catalogBundleMap.Count} voice keys from catalog_alpha.json");

            string content = File.ReadAllText(fileJsonPath);
            var jpOrigChars = CollectMatches(content, @"localvoice_jp_assets_localvoice_jp/(local_common_\d+_jp\.bytes)""");
            var jpR18Chars = CollectMatches(content, @"localvoice_jp_assets_localvoice_jp_r18/(local_common_\d+_jp_r18\.bytes)""");
            var vnJpChars = CollectMatches(content, @"_assets_localvisualnovel_jp/(local_char\d+_jp\.bytes)""");

            Assert(jpOrigChars.Count == 87, $"Expected 87 original JP character bundles, got {jpOrigChars.Count}");
            Assert(jpR18Chars.Count == 88, $"Expected 88 R18 JP character bundles, got {jpR18Chars.Count}");
            Assert(vnJpChars.Count == 17, $"Expected 17 original JP VisualNovel bundles, got {vnJpChars.Count}");

            // 1. FullOriginal mode: all 87 original JP characters resolve to LocalVoice_JP/...
            foreach (string file in jpOrigChars)
            {
                string origInput = "LocalVoice_JP/" + file;
                string r18Input = "LocalVoice_JP_R18/" + file.Replace("_jp.bytes", "_jp_r18.bytes");

                string resolvedFromOrig = index.ResolveBankPath(origInput, VoiceRestoreMode.FullOriginal, 51200, out _);
                string resolvedFromR18 = index.ResolveBankPath(r18Input, VoiceRestoreMode.FullOriginal, 51200, out string reason);

                Assert(resolvedFromOrig.Equals(origInput, StringComparison.OrdinalIgnoreCase),
                    $"FullOriginal origInput mismatch: {origInput} -> {resolvedFromOrig}");
                Assert(resolvedFromR18.Equals(origInput, StringComparison.OrdinalIgnoreCase),
                    $"FullOriginal r18Input mismatch: {r18Input} -> {resolvedFromR18}");
                Assert(reason == "FullOriginal", $"Expected FullOriginal reason for {r18Input}, got {reason}");
                AssertSymmetry(index, r18Input, VoiceRestoreMode.FullOriginal);
            }
            Console.WriteLine($"[PASS] FullOriginal: all {jpOrigChars.Count} original JP character banks resolved cleanly & symmetrically");

            // 2. Folder-bundled character 021001 (Ikaruga / 斑鸠) resolves to original via Addressables fallback in BOTH modes
            string ikarugaJpFullFromOrig = index.ResolveBankPath("LocalVoice_JP/Local_Common_021001_JP.bytes", VoiceRestoreMode.FullOriginal, 51200, out string rIkaOrig);
            Assert(ikarugaJpFullFromOrig == "LocalVoice_JP/Local_Common_021001_JP.bytes", $"021001 JP FullOriginal (orig input) failed: {ikarugaJpFullFromOrig}");
            Assert(rIkaOrig == null, $"Unexpected reason for 021001 JP orig passthrough: {rIkaOrig}");

            string ikarugaJpFullFromR18 = index.ResolveBankPath("LocalVoice_JP_R18/Local_Common_021001_JP_R18.bytes", VoiceRestoreMode.FullOriginal, 51200, out string rIkaFullR18);
            Assert(ikarugaJpFullFromR18 == "LocalVoice_JP/Local_Common_021001_JP.bytes", $"021001 JP FullOriginal (r18 input) failed: {ikarugaJpFullFromR18}");
            Assert(rIkaFullR18 == "FullOriginal", $"Unexpected reason for 021001 JP FullOriginal: {rIkaFullR18}");
            AssertSymmetry(index, "LocalVoice_JP_R18/Local_Common_021001_JP_R18.bytes", VoiceRestoreMode.FullOriginal);

            string ikarugaJpHybrid = index.ResolveBankPath("LocalVoice_JP_R18/Local_Common_021001_JP_R18.bytes", VoiceRestoreMode.HybridFallback, 51200, out string rIkaHybrid);
            Assert(ikarugaJpHybrid == "LocalVoice_JP/Local_Common_021001_JP.bytes", $"021001 JP HybridFallback failed: {ikarugaJpHybrid}");
            Assert(rIkaHybrid == "HybridFallbackToOriginal", $"Unexpected reason for 021001 JP HybridFallback: {rIkaHybrid}");
            AssertSymmetry(index, "LocalVoice_JP_R18/Local_Common_021001_JP_R18.bytes", VoiceRestoreMode.HybridFallback);

            string ikarugaKrFull = index.ResolveBankPath("LocalVoice_R18/Local_Common_021001_R18.bytes", VoiceRestoreMode.FullOriginal, 51200, out string rIkaKr);
            Assert(ikarugaKrFull == "LocalVoice/Local_Common_021001.bytes", $"021001 KR FullOriginal failed: {ikarugaKrFull}");
            Assert(rIkaKr == "FullOriginal", $"Unexpected reason for 021001 KR: {rIkaKr}");
            AssertSymmetry(index, "LocalVoice_R18/Local_Common_021001_R18.bytes", VoiceRestoreMode.FullOriginal);

            // Repeated calls for cached asset keys must not re-query the Addressables resolver
            int callsAfterWarmup = resolverCalls;
            index.ResolveBankPath("LocalVoice_JP/Local_Common_021001_JP.bytes", VoiceRestoreMode.HybridFallback, 51200, out _);
            Assert(resolverCalls == callsAfterWarmup, $"Expected cached resolver hit, calls went from {callsAfterWarmup} to {resolverCalls}");
            Console.WriteLine("[PASS] Folder-bundled character 021001 (Ikaruga) restores original JP/KR banks in FullOriginal & HybridFallback modes");

            // 2b. Genuinely new-only character (no original in file.json or catalog) must safely fall back to _R18, and not poison cache when resolver is not ready
            string tempFileJson = Path.GetTempFileName();
            try
            {
                File.WriteAllText(tempFileJson, "[{\"readableName\":\"localize-localizesound-localvoice_jp_assets_localvoice_jp_r18/local_common_999901_jp_r18.bytes\",\"size\":1465}]");
                var isoIndex = new VoiceBundleIndex();
                Assert(isoIndex.LoadFromFile(tempFileJson), "Failed to load temp mini file.json");
                bool readyFlag = false;
                int isoCalls = 0;
                isoIndex.SetBundleKeyResolver((string p, out bool r) => { isoCalls++; r = readyFlag; return null; });

                string fallbackNotReady = isoIndex.ResolveBankPath("LocalVoice_JP/Local_Common_999901_JP.bytes", VoiceRestoreMode.FullOriginal, 51200, out string rNotReady);
                Assert(fallbackNotReady == "LocalVoice_JP_R18/Local_Common_999901_JP_R18.bytes", $"999901 FallbackNoOriginal failed: {fallbackNotReady}");
                Assert(rNotReady == "FallbackNoOriginal", $"Expected FallbackNoOriginal, got {rNotReady}");
                Assert(isoCalls == 1, $"Expected 1 resolver call when not ready, got {isoCalls}");

                // Now mark ready with non-null folder bundle later -> must re-query because previous call had isReady=false
                readyFlag = true;
                string fallbackHybrid = isoIndex.ResolveBankPath("LocalVoice_JP/Local_Common_999901_JP.bytes", VoiceRestoreMode.HybridFallback, 51200, out string rHybridOnly);
                Assert(isoCalls == 2, $"Expected re-query after isReady=false, got isoCalls={isoCalls}");
                Assert(fallbackHybrid == "LocalVoice_JP_R18/Local_Common_999901_JP_R18.bytes", $"999901 HybridFallback failed: {fallbackHybrid}");
                Assert(rHybridOnly == "FallbackOnlyR18", $"Expected FallbackOnlyR18, got {rHybridOnly}");

                // Now isReady was true -> null must be cached
                isoIndex.ResolveBankPath("LocalVoice_JP/Local_Common_999901_JP.bytes", VoiceRestoreMode.HybridFallback, 51200, out _);
                Assert(isoCalls == 2, $"Expected cached null after isReady=true, got isoCalls={isoCalls}");
            }
            finally
            {
                if (File.Exists(tempFileJson)) File.Delete(tempFileJson);
            }
            Console.WriteLine("[PASS] New-only character fallback and not-ready retry/cache semantics verified");

            // 3. VisualNovel JP (all 17): FullOriginal restores all; HybridFallback keeps real R18 (061103) with companionOriginalPath
            int vnHybridOrig = 0;
            int vnHybridKeptR18WithCompanion = 0;
            foreach (string file in vnJpChars)
            {
                string origInput = "LocalVisualNovel_JP/" + file;
                string r18Input = "LocalVisualNovel_JP_R18/" + file.Replace("_jp.bytes", "_jp_r18.bytes");
                string resolved = index.ResolveBankPath(r18Input, VoiceRestoreMode.FullOriginal, 51200, out _, out string fullCompanion);
                Assert(resolved.Equals(origInput, StringComparison.OrdinalIgnoreCase), $"VN JP mismatch: {r18Input} -> {resolved}");
                Assert(fullCompanion == null, $"FullOriginal should not attach companionOriginalPath for {r18Input}");
                AssertSymmetry(index, r18Input, VoiceRestoreMode.FullOriginal);

                string hybridResolved = index.ResolveBankPath(r18Input, VoiceRestoreMode.HybridFallback, 51200, out _, out string hybridCompanion);
                AssertSymmetry(index, r18Input, VoiceRestoreMode.HybridFallback);
                if (hybridResolved.Equals(origInput, StringComparison.OrdinalIgnoreCase))
                {
                    vnHybridOrig++;
                    Assert(hybridCompanion == null, $"Unexpected companionOriginalPath when already original: {r18Input}");
                }
                else if (hybridResolved.Equals(r18Input, StringComparison.OrdinalIgnoreCase))
                {
                    vnHybridKeptR18WithCompanion++;
                    Assert(hybridCompanion != null && hybridCompanion.Equals(origInput, StringComparison.OrdinalIgnoreCase),
                        $"Expected companionOriginalPath={origInput} for {r18Input}, got {hybridCompanion}");
                }
                else
                {
                    Assert(false, $"VN JP Hybrid unexpected result: {r18Input} -> {hybridResolved}");
                }
            }
            Assert(vnHybridKeptR18WithCompanion >= 1, "Expected at least 1 real R18 VisualNovel bundle (061103) with companionOriginalPath");
            Console.WriteLine($"[PASS] VisualNovel JP: all {vnJpChars.Count} bundles verified ({vnHybridOrig} restored, {vnHybridKeptR18WithCompanion} real R18 paired with companion original)");

            // 3b. Verify Fsb5BankIndex header-only parser against real local cached 061103 original bank when available
            string vnOrigDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "..", "LocalLow", "Gamfs", "BrownDust II", "SoundData", "Patched", "LocalVisualNovel_JP");
            string orig61103File = Path.Combine(Path.GetFullPath(vnOrigDir), "EF2D3920D0D151BBD8655026E60E3D029B4F4747");
            if (File.Exists(orig61103File))
            {
                var fsbIndex = new Fsb5BankIndex();
                int count = fsbIndex.RegisterBankFile("LocalVisualNovel_JP/Local_Char061103_JP.bytes", orig61103File);
                Assert(count == 742, $"Expected 742 FSB5 samples in Local_Char061103_JP, got {count}");
                Assert(fsbIndex.TryResolve("Dialog_611030002", out Fsb5SampleRef s0), "Expected Dialog_611030002 in Fsb5BankIndex");
                Assert(s0.SubsoundIndex == 0 && s0.FsbOffset == 8704 && s0.FsbLength == 43972224,
                    $"Unexpected FSB5 metadata for Dialog_611030002: sub={s0.SubsoundIndex}, off={s0.FsbOffset}, len={s0.FsbLength}");
                Assert(fsbIndex.TryResolve("Dialog_611030002_R18", out Fsb5SampleRef s0Stripped), "Expected _R18 suffix stripping in Fsb5BankIndex");
                Assert(s0Stripped.SubsoundIndex == 0, "Stripped lookup returned wrong subsound index");
                fsbIndex.UnregisterBank("LocalVisualNovel_JP/Local_Char061103_JP.bytes");
                Assert(fsbIndex.SampleCount == 0, $"Expected 0 samples after unregister, got {fsbIndex.SampleCount}");
                Console.WriteLine("[PASS] Fsb5BankIndex verified against real 061103 bank (742 samples, offset/length/unregister)");
            }

            // 4. HybridFallback mode: verify exact counts (74 per-file + 021001 folder-bundled gutted -> orig, 13 real R18 -> R18)
            int hybridRestored = 0;
            int hybridKeptR18 = 0;
            foreach (string file in jpR18Chars)
            {
                string r18Input = "LocalVoice_JP_R18/" + file;
                string resolved = index.ResolveBankPath(r18Input, VoiceRestoreMode.HybridFallback, 51200, out _, out string companionOriginal);
                if (resolved.StartsWith("LocalVoice_JP/", StringComparison.OrdinalIgnoreCase))
                {
                    hybridRestored++;
                    Assert(companionOriginal == null, $"Unexpected companionOriginalPath when restored to original: {r18Input}");
                }
                else if (resolved.StartsWith("LocalVoice_JP_R18/", StringComparison.OrdinalIgnoreCase))
                {
                    hybridKeptR18++;
                    Assert(!string.IsNullOrEmpty(companionOriginal), $"Expected companionOriginalPath for kept R18 bank: {r18Input}");
                }
                else
                {
                    Assert(false, $"Unexpected HybridFallback output: {resolved}");
                }
                AssertSymmetry(index, r18Input, VoiceRestoreMode.HybridFallback);
            }
            Assert(hybridRestored == 75, $"Expected 75 HybridFallback restored JP char banks (74 per-file + 021001 folder-bundled), got {hybridRestored}");
            Assert(hybridKeptR18 == 13, $"Expected 13 HybridFallback kept real R18 JP char banks, got {hybridKeptR18}");
            Console.WriteLine($"[PASS] HybridFallback: {hybridRestored} stubbed JP char banks restored + {hybridKeptR18} real R18 char banks preserved with companion originals");

            // 5. NPC / ETC & TitleVoice checks
            Assert(index.ResolveBankPath("LocalVoice_JP_R18/Local_NPC_JP_R18.bytes", VoiceRestoreMode.FullOriginal, 51200, out _)
                == "LocalVoice_JP/Local_NPC_JP.bytes", "Local_NPC_JP FullOriginal failed");
            Assert(index.ResolveBankPath("LocalVoice_JP_R18/Local_Common_NPC_JP_R18.bytes", VoiceRestoreMode.HybridFallback, 51200, out _)
                == "LocalVoice_JP_R18/Local_Common_NPC_JP_R18.bytes", "Local_Common_NPC_JP HybridFallback should keep R18");
            Assert(index.ResolveBankPath("LocalVoice_JP_R18/Local_Common_ETC_JP_R18.bytes", VoiceRestoreMode.HybridFallback, 51200, out _)
                == "LocalVoice_JP/Local_Common_ETC_JP.bytes", "Local_Common_ETC_JP HybridFallback should restore original");
            Assert(index.ResolveBankPath("TitleVoice_JP_R18/TitleVoice_JP_R18.bytes", VoiceRestoreMode.FullOriginal, 51200, out _)
                == "TitleVoice_JP/TitleVoice_JP.bytes", "TitleVoice_JP FullOriginal failed");
            Assert(index.ResolveBankPath("TitleVoice_JP/TitleVoice_JP.bytes", VoiceRestoreMode.HybridFallback, 51200, out _)
                == "TitleVoice_JP_R18/TitleVoice_JP_R18.bytes", "TitleVoice_JP HybridFallback should keep R18");
            Console.WriteLine("[PASS] NPC, ETC, and TitleVoice routing verified");

            // 6. OfficialR18 mode must leave all _R18 and non-R18 paths untouched
            string[] r18Samples =
            {
                "LocalVoice_JP_R18/Local_Common_000101_JP_R18.bytes",
                "LocalVisualNovel_JP_R18/Local_Char067902_JP_R18.bytes",
                "TitleVoice_JP_R18/TitleVoice_JP_R18.bytes",
                "LocalVoice_JP/Local_Common_000101_JP.bytes"
            };
            foreach (string p in r18Samples)
            {
                Assert(index.ResolveBankPath(p, VoiceRestoreMode.OfficialR18, 51200, out string r18Reason) == p,
                    $"OfficialR18 modified path: {p}");
                Assert(r18Reason == null, $"OfficialR18 unexpectedly returned reason {r18Reason} for {p}");
            }
            Console.WriteLine("[PASS] OfficialR18 mode passthrough verified");

            // 7. Non-voice banks must remain completely untouched
            string[] untouched =
            {
                "Sound/BGM_Field_Common.bytes",
                "SoundMaster/Master.bytes",
                "P18_LocalVoice_JP/P18_LocalVoice_JP.bytes",
                "LocalSound/LocalBGM_JP/LocalBGM_JP.bytes"
            };
            foreach (string p in untouched)
            {
                Assert(index.ResolveBankPath(p, VoiceRestoreMode.FullOriginal, 51200, out _) == p, $"Non-voice path altered: {p}");
                Assert(index.ResolveBankPath(p, VoiceRestoreMode.HybridFallback, 51200, out _) == p, $"Non-voice path altered: {p}");
                Assert(index.ResolveBankPath(p, VoiceRestoreMode.OfficialR18, 51200, out _) == p, $"Non-voice path altered: {p}");
            }
            Console.WriteLine("[PASS] Non-voice and pack voice paths untouched");

            // 8. Verify all Harmony target and hot-reload methods exist in Assembly-CSharp.dll + Addressables + FMODUnity APIs
            VerifyTargetMethods(assemblyCSharpPath);
            VerifyAddressablesApis(Path.GetDirectoryName(assemblyCSharpPath));
            VerifyFmodUnityApis(Path.GetDirectoryName(assemblyCSharpPath));
            Console.WriteLine("[PASS] All target, hot-reload, SettingUI, TooltipUI, Addressables & FMODUnity APIs verified");

            return 0;
        }

        private static void AssertSymmetry(VoiceBundleIndex index, string input, VoiceRestoreMode mode)
        {
            string once = index.ResolveBankPath(input, mode, 51200, out _);
            string twice = index.ResolveBankPath(once, mode, 51200, out _);
            Assert(once == twice, $"Load/Unload symmetry violated for {input} ({mode}): once={once}, twice={twice}");
        }

        private static List<string> CollectMatches(string content, string pattern)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in Regex.Matches(content, pattern, RegexOptions.IgnoreCase))
            {
                set.Add(m.Groups[1].Value);
            }
            return set.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static void VerifyTargetMethods(string dllPath)
        {
            var expected = new Dictionary<string, int>
            {
                { "CensorshipManager.get_VoiceVersion", 0 },
                { "CensorshipManager.get_IsVoiceActorNameTextDisable", 0 },
                { "CensorshipManager.GetVisualNovelVoiceBankAddress", 2 },
                { "SpineInteractionUI_VoiceSetting.IsCanPlayVoiceSound", 0 },
                { "SoundManager.AddBankSeqBatch", 1 },
                { "SoundManager.LoadBankSeq", 1 },
                { "SoundManager.UnloadBank", 2 },
                { "SoundManager.ResetBankSeqBatch", 0 },
                { "SoundManager.LoadLocalizeSound", 0 },
                { "SoundManager.BankSeqBatchStart", 1 },
                { "SoundManager.get_IsLoadingSounds", 0 },
                { "SoundManager.VoiceEventCallback", 3 },
                { "SettingUI.Init", 0 },
                { "SettingUI.RefreshUI", 0 },
                { "SettingUI.OnClickUI", 1 },
                { "SettingUI.OnClickBackButton", 0 },
                { "TooltipUI.Close", 0 }
            };

            var found = new Dictionary<string, int>();
            bool foundBtnGameVoiceKr = false;
            bool foundGoReverbPanel = false;
            bool foundTooltipBtnSoundLoad = false;
            bool foundTooltipSoundLoad = false;
            bool foundTooltipCloseSoundLoad = false;
            bool foundLocalTextConverter = false;
            bool foundTooltipSet3 = false;

            using var fs = File.OpenRead(dllPath);
            using var pe = new PEReader(fs);
            MetadataReader md = pe.GetMetadataReader();

            foreach (TypeDefinitionHandle tdh in md.TypeDefinitions)
            {
                TypeDefinition td = md.GetTypeDefinition(tdh);
                string typeName = md.GetString(td.Name);
                if (typeName == "LocalTextConverter")
                {
                    foundLocalTextConverter = true;
                }
                if (typeName == "SettingUI")
                {
                    foreach (FieldDefinitionHandle fh in td.GetFields())
                    {
                        string fn = md.GetString(md.GetFieldDefinition(fh).Name);
                        if (fn == "_btnGameVoiceKR") foundBtnGameVoiceKr = true;
                        if (fn == "_goReverbPanel") foundGoReverbPanel = true;
                        if (fn == "_buttonTooltipSoundLoad") foundTooltipBtnSoundLoad = true;
                        if (fn == "_tooltipSoundLoad") foundTooltipSoundLoad = true;
                        if (fn == "_buttonTooltipSoundLoadClose") foundTooltipCloseSoundLoad = true;
                    }
                }
                foreach (MethodDefinitionHandle mh in td.GetMethods())
                {
                    MethodDefinition m = md.GetMethodDefinition(mh);
                    string methodName = md.GetString(m.Name);
                    string key = typeName + "." + methodName;
                    if (typeName == "TooltipUI" && methodName == "SetTooltip")
                    {
                        int pc = 0;
                        foreach (ParameterHandle ph in m.GetParameters())
                        {
                            if (md.GetParameter(ph).SequenceNumber > 0) pc++;
                        }
                        if (pc == 3) foundTooltipSet3 = true;
                    }
                    if (expected.ContainsKey(key))
                    {
                        int paramCount = 0;
                        foreach (ParameterHandle ph in m.GetParameters())
                        {
                            if (md.GetParameter(ph).SequenceNumber > 0)
                            {
                                paramCount++;
                            }
                        }
                        Assert(!found.ContainsKey(key), $"Duplicate overload found for {key}");
                        found[key] = paramCount;
                        Assert((m.Attributes & MethodAttributes.Public) != 0, $"Target method is not public: {key}");
                        Assert(paramCount == expected[key], $"Parameter count mismatch for {key}: expected {expected[key]}, got {paramCount}");
                    }
                }
            }

            foreach (string key in expected.Keys)
            {
                Assert(found.ContainsKey(key), $"Target method missing in Assembly-CSharp.dll: {key}");
            }

            Assert(foundBtnGameVoiceKr, "SettingUI._btnGameVoiceKR field missing");
            Assert(foundGoReverbPanel, "SettingUI._goReverbPanel field missing");
            Assert(foundTooltipBtnSoundLoad, "SettingUI._buttonTooltipSoundLoad field missing");
            Assert(foundTooltipSoundLoad, "SettingUI._tooltipSoundLoad field missing");
            Assert(foundTooltipCloseSoundLoad, "SettingUI._buttonTooltipSoundLoadClose field missing");
            Assert(foundLocalTextConverter, "LocalTextConverter type missing");
            Assert(foundTooltipSet3, "TooltipUI.SetTooltip(3 args) overload missing");
        }

        private static Dictionary<string, string> LoadCatalogVoiceBundleMap(string catalogJsonPath)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(catalogJsonPath, Encoding.UTF8));
            JsonElement root = doc.RootElement;

            JsonElement idsEl = root.GetProperty("m_InternalIds");
            var ids = new string[idsEl.GetArrayLength()];
            int idx = 0;
            foreach (JsonElement el in idsEl.EnumerateArray())
            {
                ids[idx++] = el.GetString();
            }

            byte[] entryBytes = Convert.FromBase64String(root.GetProperty("m_EntryDataString").GetString());
            byte[] bucketBytes = Convert.FromBase64String(root.GetProperty("m_BucketDataString").GetString());
            byte[] keyBytes = Convert.FromBase64String(root.GetProperty("m_KeyDataString").GetString());

            int bucketCount = BitConverter.ToInt32(bucketBytes, 0);
            var bucketEntries = new int[bucketCount][];
            var bucketKeys = new string[bucketCount];
            int pos = 4;
            for (int b = 0; b < bucketCount; b++)
            {
                int dataOffset = BitConverter.ToInt32(bucketBytes, pos);
                pos += 4;
                int cnt = BitConverter.ToInt32(bucketBytes, pos);
                pos += 4;
                var arr = new int[cnt];
                for (int k = 0; k < cnt; k++)
                {
                    arr[k] = BitConverter.ToInt32(bucketBytes, pos);
                    pos += 4;
                }
                bucketEntries[b] = arr;

                byte keyType = keyBytes[dataOffset];
                if (keyType == 0)
                {
                    int len = BitConverter.ToInt32(keyBytes, dataOffset + 1);
                    bucketKeys[b] = Encoding.ASCII.GetString(keyBytes, dataOffset + 5, len);
                }
                else if (keyType == 1)
                {
                    int len = BitConverter.ToInt32(keyBytes, dataOffset + 1);
                    bucketKeys[b] = Encoding.Unicode.GetString(keyBytes, dataOffset + 5, len);
                }
            }

            for (int b = 0; b < bucketCount; b++)
            {
                string key = bucketKeys[b];
                if (string.IsNullOrEmpty(key))
                {
                    continue;
                }

                if (!(key.StartsWith("LocalVoice", StringComparison.OrdinalIgnoreCase) ||
                      key.StartsWith("LocalVisualNovel", StringComparison.OrdinalIgnoreCase) ||
                      key.StartsWith("TitleVoice", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                foreach (int eIdx in bucketEntries[b])
                {
                    int off = 4 + eIdx * 28;
                    int depKeyIdx = BitConverter.ToInt32(entryBytes, off + 8);
                    if (depKeyIdx < 0 || depKeyIdx >= bucketCount)
                    {
                        continue;
                    }

                    foreach (int depE in bucketEntries[depKeyIdx])
                    {
                        int depIntIdx = BitConverter.ToInt32(entryBytes, 4 + depE * 28);
                        string depId = ids[depIntIdx];
                        string bundleKey = VoiceBundleIndex.ExtractBundleKey(depId);
                        if (!string.IsNullOrEmpty(bundleKey))
                        {
                            result[key] = bundleKey;
                            break;
                        }
                    }
                    if (result.ContainsKey(key))
                    {
                        break;
                    }
                }
            }

            return result;
        }

        private static void VerifyAddressablesApis(string managedDir)
        {
            string addrDll = Path.Combine(managedDir, "Unity.Addressables.dll");
            string rmDll = Path.Combine(managedDir, "Unity.ResourceManager.dll");
            Assert(File.Exists(addrDll), $"Unity.Addressables.dll not found: {addrDll}");
            Assert(File.Exists(rmDll), $"Unity.ResourceManager.dll not found: {rmDll}");

            AssertMethodsExist(addrDll, new[]
            {
                "Addressables.get_ResourceLocators",
                "IResourceLocator.Locate"
            });

            AssertMethodsExist(rmDll, new[]
            {
                "IResourceLocation.get_Dependencies",
                "IResourceLocation.get_HasDependencies",
                "IResourceLocation.get_InternalId"
            });
        }

        private static void VerifyFmodUnityApis(string managedDir)
        {
            string fmodDll = Path.Combine(managedDir, "FMODUnity.dll");
            Assert(File.Exists(fmodDll), $"FMODUnity.dll not found: {fmodDll}");

            AssertMethodsExist(fmodDll, new[]
            {
                "RuntimeManager.LoadBankFile",
                "RuntimeManager.BeginLoadBankFileNonBlocking",
                "RuntimeManager.get_StudioSystem",
                "RuntimeManager.get_CoreSystem"
            });
        }

        private static void AssertMethodsExist(string dllPath, IEnumerable<string> required)
        {
            var remaining = new HashSet<string>(required, StringComparer.Ordinal);
            using var fs = File.OpenRead(dllPath);
            using var pe = new PEReader(fs);
            MetadataReader md = pe.GetMetadataReader();

            foreach (TypeDefinitionHandle tdh in md.TypeDefinitions)
            {
                TypeDefinition td = md.GetTypeDefinition(tdh);
                string typeName = md.GetString(td.Name);
                foreach (MethodDefinitionHandle mh in td.GetMethods())
                {
                    string methodName = md.GetString(md.GetMethodDefinition(mh).Name);
                    remaining.Remove(typeName + "." + methodName);
                }
            }

            Assert(remaining.Count == 0, $"Missing expected APIs in {Path.GetFileName(dllPath)}: {string.Join(", ", remaining)}");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("ASSERTION FAILED: " + message);
            }
        }
    }
}
