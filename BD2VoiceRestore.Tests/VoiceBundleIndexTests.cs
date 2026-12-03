using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

namespace BD2VoiceRestore.Tests
{
    public static class VoiceBundleIndexTests
    {
        public static int Run(string fileJsonPath, string assemblyCSharpPath)
        {
            Assert(File.Exists(fileJsonPath), $"file.json not found: {fileJsonPath}");
            Assert(File.Exists(assemblyCSharpPath), $"Assembly-CSharp.dll not found: {assemblyCSharpPath}");

            var index = new VoiceBundleIndex();
            Assert(index.LoadFromFile(fileJsonPath), "LoadFromFile returned false");
            Assert(index.EntryCount > 10000, $"Expected > 10000 entries, got {index.EntryCount}");
            Console.WriteLine($"[PASS] Loaded {index.EntryCount} entries from file.json");

            string content = File.ReadAllText(fileJsonPath);
            var jpOrigChars = CollectMatches(content, @"localvoice_jp_assets_localvoice_jp/(local_common_\d+_jp\.bytes)""");
            var jpR18Chars = CollectMatches(content, @"localvoice_jp_assets_localvoice_jp_r18/(local_common_\d+_jp_r18\.bytes)""");
            var vnJpChars = CollectMatches(content, @"_assets_localvisualnovel_jp/(local_char\d+_jp\.bytes)""");

            Assert(jpOrigChars.Count == 87, $"Expected 87 original JP character bundles, got {jpOrigChars.Count}");
            Assert(jpR18Chars.Count == 88, $"Expected 88 R18 JP character bundles, got {jpR18Chars.Count}");
            Assert(vnJpChars.Count == 16, $"Expected 16 original JP VisualNovel bundles, got {vnJpChars.Count}");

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

            // 2. New-only character (021001) has no non-R18 bundle -> must safely fall back to _R18
            string newOnlyJp = index.ResolveBankPath("LocalVoice_JP/Local_Common_021001_JP.bytes", VoiceRestoreMode.FullOriginal, 51200, out string rNewJp);
            Assert(newOnlyJp == "LocalVoice_JP_R18/Local_Common_021001_JP_R18.bytes", $"021001 JP fallback failed: {newOnlyJp}");
            Assert(rNewJp == "FallbackNoOriginal", $"Unexpected reason for 021001 JP: {rNewJp}");
            AssertSymmetry(index, "LocalVoice_JP/Local_Common_021001_JP.bytes", VoiceRestoreMode.FullOriginal);

            string newOnlyKr = index.ResolveBankPath("LocalVoice/Local_Common_021001.bytes", VoiceRestoreMode.FullOriginal, 51200, out string rNewKr);
            Assert(newOnlyKr == "LocalVoice_R18/Local_Common_021001_R18.bytes", $"021001 KR fallback failed: {newOnlyKr}");
            Assert(rNewKr == "FallbackNoOriginal", $"Unexpected reason for 021001 KR: {rNewKr}");
            Console.WriteLine("[PASS] New-only character 021001 safely falls back to _R18 in FullOriginal mode");

            // 3. VisualNovel JP (all 16)
            foreach (string file in vnJpChars)
            {
                string origInput = "LocalVisualNovel_JP/" + file;
                string r18Input = "LocalVisualNovel_JP_R18/" + file.Replace("_jp.bytes", "_jp_r18.bytes");
                string resolved = index.ResolveBankPath(r18Input, VoiceRestoreMode.FullOriginal, 51200, out _);
                Assert(resolved.Equals(origInput, StringComparison.OrdinalIgnoreCase), $"VN JP mismatch: {r18Input} -> {resolved}");
                AssertSymmetry(index, r18Input, VoiceRestoreMode.FullOriginal);

                string hybridResolved = index.ResolveBankPath(r18Input, VoiceRestoreMode.HybridFallback, 51200, out _);
                Assert(hybridResolved.Equals(origInput, StringComparison.OrdinalIgnoreCase), $"VN JP Hybrid mismatch: {r18Input} -> {hybridResolved}");
            }
            Console.WriteLine($"[PASS] VisualNovel JP: all {vnJpChars.Count} bundles resolve cleanly in both modes");

            // 4. HybridFallback mode: verify exact counts (80 gutted -> orig, 7 real R18 -> R18, 1 new-only -> R18)
            int hybridRestored = 0;
            int hybridKeptR18 = 0;
            foreach (string file in jpR18Chars)
            {
                string r18Input = "LocalVoice_JP_R18/" + file;
                string resolved = index.ResolveBankPath(r18Input, VoiceRestoreMode.HybridFallback, 51200, out _);
                if (resolved.StartsWith("LocalVoice_JP/", StringComparison.OrdinalIgnoreCase))
                {
                    hybridRestored++;
                }
                else if (resolved.StartsWith("LocalVoice_JP_R18/", StringComparison.OrdinalIgnoreCase))
                {
                    hybridKeptR18++;
                }
                else
                {
                    Assert(false, $"Unexpected HybridFallback output: {resolved}");
                }
                AssertSymmetry(index, r18Input, VoiceRestoreMode.HybridFallback);
            }
            Assert(hybridRestored == 80, $"Expected 80 HybridFallback restored JP char banks, got {hybridRestored}");
            Assert(hybridKeptR18 == 8, $"Expected 8 HybridFallback kept R18 JP char banks (7 real + 021001), got {hybridKeptR18}");
            Console.WriteLine($"[PASS] HybridFallback: {hybridRestored} stubbed JP char banks restored + {hybridKeptR18} real/new R18 char banks preserved");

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

            // 8. Verify all Harmony target and hot-reload methods exist in Assembly-CSharp.dll with exact parameter counts
            VerifyTargetMethods(assemblyCSharpPath);
            Console.WriteLine("[PASS] All 17 target, hot-reload, SettingUI & TooltipUI methods + fields verified in Assembly-CSharp.dll");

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

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("ASSERTION FAILED: " + message);
            }
        }
    }
}
