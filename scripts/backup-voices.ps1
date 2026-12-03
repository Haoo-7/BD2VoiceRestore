param(
    [string]$OutDir = '.\BD2_VoiceBackup',
    [ValidateSet('JP', 'KR', 'All')]
    [string]$Language = 'JP',
    [string]$FileJsonPath = "$env:USERPROFILE\AppData\LocalLow\Gamfs\BrownDust II\com.unity.addressables\file.json",
    [string]$CatalogJsonPath = "$env:USERPROFILE\AppData\LocalLow\Gamfs\BrownDust II\com.unity.addressables\catalog_alpha.json",
    [string]$CdnBaseUrl = 'https://cdn.bd2.pmang.cloud/ServerData/StandaloneWindows64',
    [string]$CdnVersion = '',
    [int]$Concurrency = 6
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Test-Path $FileJsonPath)) {
    throw "file.json not found: $FileJsonPath"
}

if ([string]::IsNullOrWhiteSpace($CdnVersion)) {
    $reg = Get-ItemProperty 'HKCU:\Software\Gamfs\BrownDust II' -ErrorAction SilentlyContinue
    if ($reg) {
        $prop = $reg.PSObject.Properties | Where-Object { $_.Name -like 'bundle_catalog_version_*' } | Select-Object -First 1
        if ($prop) {
            if ($prop.Value -is [byte[]]) {
                $CdnVersion = [System.Text.Encoding]::UTF8.GetString($prop.Value).TrimEnd([char]0)
            } else {
                $CdnVersion = [string]$prop.Value
            }
        }
    }
}

if ([string]::IsNullOrWhiteSpace($CdnVersion)) {
    throw "Could not auto-detect CdnVersion from registry. Please pass -CdnVersion (e.g. 'HD/20261202213817')."
}

$cdnRoot = $CdnBaseUrl.TrimEnd('/') + '/' + $CdnVersion.Trim('/') + '/'
Write-Host "CDN Root: $cdnRoot"
Write-Host "Language: $Language | OutDir: $OutDir | Concurrency: $Concurrency"

$pwshDir = Split-Path (Get-Process -Id $PID).Path
Add-Type -Path (Join-Path $pwshDir 'Microsoft.CodeAnalysis.dll')
Add-Type -Path (Join-Path $pwshDir 'Microsoft.CodeAnalysis.CSharp.dll')

$csharpSource = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace BD2VoiceBackup
{
    public sealed class BackupEntry
    {
        public string ReadableName;
        public string RelativeFolder;
        public string ExpectedFileName;
        public long ExpectedSize;
        public bool IsFolderBundle;
    }

    public sealed class ExtractedBank
    {
        public string AssetName;
        public byte[] Bytes;
    }

    public static class BackupRunner
    {
        private static readonly Regex EntryRegex = new Regex(
            "\"readableName\"\\s*:\\s*\"([^\"]+)\"[^{}]*?\"size\"\\s*:\\s*(\\d+)",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex PackRegex = new Regex(
            @"^pack(\d+)[-_]localvoice(_jp)?_assets_all$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static List<BackupEntry> CollectTargets(string fileJsonPath, string language)
        {
            string json = File.ReadAllText(fileJsonPath, Encoding.UTF8);
            var matches = EntryRegex.Matches(json);
            var list = new List<BackupEntry>();
            bool wantJp = language == "JP" || language == "All";
            bool wantKr = language == "KR" || language == "All";

            for (int i = 0; i < matches.Count; i++)
            {
                string rn = matches[i].Groups[1].Value;
                if (rn.IndexOf("_r18", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }
                if (!long.TryParse(matches[i].Groups[2].Value, out long sz))
                {
                    continue;
                }

                string relFolder = null;
                string expectedFile = null;
                bool isFolderBundle = false;

                if (wantJp)
                {
                    int idx = rn.IndexOf("_assets_localvoice_jp/", StringComparison.OrdinalIgnoreCase);
                    if (idx >= 0)
                    {
                        relFolder = "LocalVoice_JP";
                        expectedFile = NormalizeFileName(rn.Substring(idx + "_assets_localvoice_jp/".Length));
                    }
                    else if (rn.EndsWith("_assets_localvoice_jp", StringComparison.OrdinalIgnoreCase))
                    {
                        relFolder = "LocalVoice_JP";
                        expectedFile = "_folder_localvoice_jp.bytes";
                        isFolderBundle = true;
                    }
                    else if ((idx = rn.IndexOf("_assets_localvisualnovel_jp/", StringComparison.OrdinalIgnoreCase)) >= 0)
                    {
                        relFolder = "LocalVisualNovel_JP";
                        expectedFile = NormalizeFileName(rn.Substring(idx + "_assets_localvisualnovel_jp/".Length));
                    }
                    else if (rn.EndsWith("_assets_titlevoice_jp", StringComparison.OrdinalIgnoreCase))
                    {
                        relFolder = "TitleVoice_JP";
                        expectedFile = "TitleVoice_JP.bytes";
                    }
                    else
                    {
                        var pm = PackRegex.Match(rn);
                        if (pm.Success && pm.Groups[2].Success)
                        {
                            relFolder = "P" + pm.Groups[1].Value + "_LocalVoice_JP";
                            expectedFile = relFolder + ".bytes";
                        }
                    }
                }

                if (relFolder == null && wantKr)
                {
                    int idx = rn.IndexOf("_assets_localvoice/", StringComparison.OrdinalIgnoreCase);
                    if (idx >= 0)
                    {
                        relFolder = "LocalVoice";
                        expectedFile = NormalizeFileName(rn.Substring(idx + "_assets_localvoice/".Length));
                    }
                    else if (rn.EndsWith("_assets_localvoice", StringComparison.OrdinalIgnoreCase))
                    {
                        relFolder = "LocalVoice";
                        expectedFile = "_folder_localvoice.bytes";
                        isFolderBundle = true;
                    }
                    else if ((idx = rn.IndexOf("_assets_localvisualnovel/", StringComparison.OrdinalIgnoreCase)) >= 0)
                    {
                        relFolder = "LocalVisualNovel";
                        expectedFile = NormalizeFileName(rn.Substring(idx + "_assets_localvisualnovel/".Length));
                    }
                    else if (rn.EndsWith("_assets_titlevoice", StringComparison.OrdinalIgnoreCase))
                    {
                        relFolder = "TitleVoice";
                        expectedFile = "TitleVoice.bytes";
                    }
                    else
                    {
                        var pm = PackRegex.Match(rn);
                        if (pm.Success && !pm.Groups[2].Success)
                        {
                            relFolder = "P" + pm.Groups[1].Value + "_LocalVoice";
                            expectedFile = relFolder + ".bytes";
                        }
                    }
                }

                if (relFolder != null)
                {
                    list.Add(new BackupEntry
                    {
                        ReadableName = rn,
                        RelativeFolder = relFolder,
                        ExpectedFileName = expectedFile,
                        ExpectedSize = sz,
                        IsFolderBundle = isFolderBundle
                    });
                }
            }

            return list;
        }

        private static string NormalizeFileName(string name)
        {
            if (name.EndsWith(".bytes", StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
            return name + ".bytes";
        }

        public static int RunBackup(string fileJsonPath, string catalogJsonPath, string cdnRoot, string outDir, string language, int concurrency)
        {
            List<BackupEntry> targets = CollectTargets(fileJsonPath, language);
            Console.WriteLine($"Matched {targets.Count} bundles for language={language}.");
            if (targets.Count == 0)
            {
                return 1;
            }

            Directory.CreateDirectory(outDir);
            string metaDir = Path.Combine(outDir, "_metadata");
            Directory.CreateDirectory(metaDir);
            File.Copy(fileJsonPath, Path.Combine(metaDir, "file.json"), true);
            if (!string.IsNullOrEmpty(catalogJsonPath) && File.Exists(catalogJsonPath))
            {
                File.Copy(catalogJsonPath, Path.Combine(metaDir, "catalog_alpha.json"), true);
            }

            using var handler = new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
            };
            using var http = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromMinutes(10)
            };

            var sem = new SemaphoreSlim(concurrency, concurrency);
            int completed = 0;
            int skipped = 0;
            int downloaded = 0;
            int failed = 0;
            long totalExtractedBytes = 0;
            var manifestRecords = new List<string>();
            var sync = new object();

            var tasks = new List<Task>();
            for (int idx = 0; idx < targets.Count; idx++)
            {
                BackupEntry entry = targets[idx];
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync().ConfigureAwait(false);
                    try
                    {
                        string folderPath = Path.Combine(outDir, entry.RelativeFolder);
                        Directory.CreateDirectory(folderPath);

                        string expectedTarget = Path.Combine(folderPath, entry.ExpectedFileName);
                        if (!entry.IsFolderBundle && File.Exists(expectedTarget) && IsValidSingleFmodBankFile(expectedTarget))
                        {
                            long existingLen = new FileInfo(expectedTarget).Length;
                            Interlocked.Increment(ref skipped);
                            Interlocked.Add(ref totalExtractedBytes, existingLen);
                            int done = Interlocked.Increment(ref completed);
                            lock (sync)
                            {
                                manifestRecords.Add(FormatRecord(entry.ReadableName, entry.RelativeFolder + "/" + entry.ExpectedFileName, existingLen, "skipped_existing"));
                                if (done % 20 == 0 || done == targets.Count)
                                {
                                    Console.WriteLine($"[{done}/{targets.Count}] Progress: downloaded={downloaded}, skipped={skipped}, failed={failed}");
                                }
                            }
                            return;
                        }

                        string url = cdnRoot + entry.ReadableName + ".bundle";
                        byte[] bundleBytes = await DownloadWithRetry(http, url, 3).ConfigureAwait(false);
                        List<ExtractedBank> banks = ExtractFmodBanksFromUnityFs(bundleBytes);

                        if (banks.Count == 0)
                        {
                            string rawDir = Path.Combine(metaDir, "non_riff_bundles");
                            Directory.CreateDirectory(rawDir);
                            string safeName = entry.ReadableName.Replace('/', '_').Replace('\\', '_') + ".bundle";
                            File.WriteAllBytes(Path.Combine(rawDir, safeName), bundleBytes);
                            Interlocked.Increment(ref downloaded);
                            int doneEmpty = Interlocked.Increment(ref completed);
                            lock (sync)
                            {
                                manifestRecords.Add(FormatRecord(entry.ReadableName, "_metadata/non_riff_bundles/" + safeName, bundleBytes.Length, "no_riff_saved_raw"));
                                Console.WriteLine($"[{doneEmpty}/{targets.Count}] [NOTE] No RIFF bank in {entry.ReadableName} ({bundleBytes.Length} B) -> saved raw bundle");
                            }
                            return;
                        }

                        for (int b = 0; b < banks.Count; b++)
                        {
                            ExtractedBank bank = banks[b];
                            string outFileName;
                            if (!entry.IsFolderBundle &&
                                banks.Count == 1 &&
                                (entry.RelativeFolder == "LocalVoice_JP" ||
                                 entry.RelativeFolder == "LocalVoice" ||
                                 entry.RelativeFolder == "LocalVisualNovel_JP" ||
                                 entry.RelativeFolder == "LocalVisualNovel"))
                            {
                                outFileName = entry.ExpectedFileName;
                            }
                            else if (!string.IsNullOrEmpty(bank.AssetName))
                            {
                                outFileName = NormalizeFileName(Path.GetFileName(bank.AssetName));
                            }
                            else
                            {
                                outFileName = banks.Count == 1
                                    ? entry.ExpectedFileName
                                    : Path.GetFileNameWithoutExtension(entry.ExpectedFileName) + "_" + b + ".bytes";
                            }

                            string outPath = Path.Combine(folderPath, outFileName);
                            string tmpPath = outPath + ".tmp";
                            File.WriteAllBytes(tmpPath, bank.Bytes);
                            if (File.Exists(outPath))
                            {
                                File.Delete(outPath);
                            }
                            File.Move(tmpPath, outPath);
                            Interlocked.Add(ref totalExtractedBytes, bank.Bytes.Length);

                            lock (sync)
                            {
                                manifestRecords.Add(FormatRecord(entry.ReadableName, entry.RelativeFolder + "/" + outFileName, bank.Bytes.Length, "extracted"));
                            }
                        }

                        Interlocked.Increment(ref downloaded);
                        int doneNow = Interlocked.Increment(ref completed);
                        lock (sync)
                        {
                            if (doneNow % 10 == 0 || doneNow == targets.Count || banks.Count > 1)
                            {
                                Console.WriteLine($"[{doneNow}/{targets.Count}] {entry.RelativeFolder}/{entry.ExpectedFileName} (banks={banks.Count}, downloaded={downloaded}, skipped={skipped})");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Interlocked.Increment(ref failed);
                        int doneErr = Interlocked.Increment(ref completed);
                        lock (sync)
                        {
                            Console.Error.WriteLine($"[{doneErr}/{targets.Count}] [FAILED] {entry.ReadableName}: {ex.Message}");
                        }
                    }
                    finally
                    {
                        sem.Release();
                    }
                }));
            }

            Task.WaitAll(tasks.ToArray());

            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"createdAtUtc\": \"{DateTime.UtcNow:O}\",");
            sb.AppendLine($"  \"cdnRoot\": \"{EscapeJson(cdnRoot)}\",");
            sb.AppendLine($"  \"language\": \"{language}\",");
            sb.AppendLine($"  \"bundleCount\": {targets.Count},");
            sb.AppendLine($"  \"downloaded\": {downloaded},");
            sb.AppendLine($"  \"skipped\": {skipped},");
            sb.AppendLine($"  \"failed\": {failed},");
            sb.AppendLine($"  \"totalExtractedBytes\": {totalExtractedBytes},");
            sb.AppendLine("  \"files\": [");
            for (int i = 0; i < manifestRecords.Count; i++)
            {
                string comma = i < manifestRecords.Count - 1 ? "," : "";
                sb.AppendLine("    " + manifestRecords[i] + comma);
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            File.WriteAllText(Path.Combine(metaDir, "backup_manifest.json"), sb.ToString(), Encoding.UTF8);

            Console.WriteLine($"\nSummary: total={targets.Count}, downloaded={downloaded}, skipped={skipped}, failed={failed}, extractedMB={totalExtractedBytes / (1024.0 * 1024.0):F2}");
            return failed == 0 ? 0 : 2;
        }

        private static async Task<byte[]> DownloadWithRetry(HttpClient http, string url, int maxAttempts)
        {
            Exception last = null;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    using HttpResponseMessage resp = await http.GetAsync(url).ConfigureAwait(false);
                    resp.EnsureSuccessStatusCode();
                    return await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    last = ex;
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(500 * attempt).ConfigureAwait(false);
                    }
                }
            }
            throw last;
        }

        private static bool IsValidSingleFmodBankFile(string path)
        {
            using FileStream fs = File.OpenRead(path);
            if (fs.Length < 16) return false;
            byte[] hdr = new byte[16];
            if (fs.Read(hdr, 0, 16) != 16) return false;
            if (!IsRiffFevHeader(hdr, 0)) return false;
            uint riffSize = BitConverter.ToUInt32(hdr, 4);
            return 8L + riffSize == fs.Length;
        }

        private static bool IsRiffFevHeader(byte[] buf, int pos)
        {
            if (pos < 0 || pos + 16 > buf.Length) return false;
            return buf[pos] == (byte)'R' &&
                   buf[pos + 1] == (byte)'I' &&
                   buf[pos + 2] == (byte)'F' &&
                   buf[pos + 3] == (byte)'F' &&
                   buf[pos + 8] == (byte)'F' &&
                   buf[pos + 9] == (byte)'E' &&
                   buf[pos + 10] == (byte)'V' &&
                   buf[pos + 11] == (byte)' ' &&
                   buf[pos + 12] == (byte)'F' &&
                   buf[pos + 13] == (byte)'M' &&
                   buf[pos + 14] == (byte)'T' &&
                   buf[pos + 15] == (byte)' ';
        }

        public static List<ExtractedBank> ExtractFmodBanksFromUnityFs(byte[] bundle)
        {
            int pos = 0;
            string sig = ReadCString(bundle, ref pos);
            if (sig != "UnityFS")
            {
                throw new InvalidDataException($"Unsupported bundle signature: {sig}");
            }

            uint formatVersion = ReadUInt32BE(bundle, ref pos);
            ReadCString(bundle, ref pos); // unityVersion
            ReadCString(bundle, ref pos); // unityRevision
            long totalSize = ReadInt64BE(bundle, ref pos);
            int compInfoSize = ReadInt32BE(bundle, ref pos);
            int uncompInfoSize = ReadInt32BE(bundle, ref pos);
            uint flags = ReadUInt32BE(bundle, ref pos);

            if (formatVersion >= 7)
            {
                pos = (pos + 15) & ~15;
            }

            int infoOffset = (flags & 0x80) != 0 ? (int)(totalSize - compInfoSize) : pos;
            int dataStart = (flags & 0x80) != 0 ? pos : pos + compInfoSize;
            if ((flags & 0x200) != 0)
            {
                dataStart = (dataStart + 15) & ~15;
            }

            byte[] blocksInfo = DecompressBlock(bundle, infoOffset, compInfoSize, uncompInfoSize, (int)(flags & 0x3F));

            int ip = 16; // skip 16-byte hash
            int blockCount = ReadInt32BE(blocksInfo, ref ip);
            var blocks = new List<(int uncompSize, int compSize, ushort bFlags)>(blockCount);
            long totalUncompData = 0;
            for (int i = 0; i < blockCount; i++)
            {
                int uSz = ReadInt32BE(blocksInfo, ref ip);
                int cSz = ReadInt32BE(blocksInfo, ref ip);
                ushort bf = ReadUInt16BE(blocksInfo, ref ip);
                blocks.Add((uSz, cSz, bf));
                totalUncompData += uSz;
            }

            byte[] allData = new byte[totalUncompData];
            int srcOff = dataStart;
            int dstOff = 0;
            for (int i = 0; i < blocks.Count; i++)
            {
                var blk = blocks[i];
                int compMode = blk.bFlags & 0x3F;
                if (compMode == 0)
                {
                    Buffer.BlockCopy(bundle, srcOff, allData, dstOff, blk.uncompSize);
                }
                else
                {
                    byte[] dec = DecompressBlock(bundle, srcOff, blk.compSize, blk.uncompSize, compMode);
                    Buffer.BlockCopy(dec, 0, allData, dstOff, blk.uncompSize);
                }
                srcOff += blk.compSize;
                dstOff += blk.uncompSize;
            }

            var results = new List<ExtractedBank>();
            for (int i = 0; i <= allData.Length - 16;)
            {
                if (IsRiffFevHeader(allData, i))
                {
                    uint riffSize = BitConverter.ToUInt32(allData, i + 4);
                    long totalBankLen = 8L + riffSize;
                    if (totalBankLen >= 16 && i + totalBankLen <= allData.Length)
                    {
                        byte[] bankBytes = new byte[totalBankLen];
                        Buffer.BlockCopy(allData, i, bankBytes, 0, (int)totalBankLen);
                        string assetName = TryExtractPrecedingTextAssetName(allData, i, (int)totalBankLen);
                        results.Add(new ExtractedBank
                        {
                            AssetName = assetName,
                            Bytes = bankBytes
                        });
                        i += (int)totalBankLen;
                        continue;
                    }
                }
                i++;
            }

            return results;
        }

        private static string TryExtractPrecedingTextAssetName(byte[] data, int riffOffset, int bankLength)
        {
            if (riffOffset < 8) return null;
            int scriptLen = BitConverter.ToInt32(data, riffOffset - 4);
            if (scriptLen != bankLength) return null;

            int endOfName = riffOffset - 4;
            for (int pad = 0; pad <= 3; pad++)
            {
                int candidateEnd = endOfName - pad;
                if (pad > 0 && data[candidateEnd] != 0)
                {
                    break;
                }
                for (int len = 1; len <= 160; len++)
                {
                    int strStart = candidateEnd - len;
                    if (strStart < 4) break;
                    int recordedLen = BitConverter.ToInt32(data, strStart - 4);
                    if (recordedLen == len)
                    {
                        bool printable = true;
                        for (int k = 0; k < len; k++)
                        {
                            byte ch = data[strStart + k];
                            if (ch < 32 || ch > 126)
                            {
                                printable = false;
                                break;
                            }
                        }
                        if (printable)
                        {
                            return Encoding.ASCII.GetString(data, strStart, len);
                        }
                    }
                }
            }
            return null;
        }

        private static byte[] DecompressBlock(byte[] src, int srcOffset, int compSize, int uncompSize, int mode)
        {
            if (mode == 0)
            {
                byte[] copy = new byte[uncompSize];
                Buffer.BlockCopy(src, srcOffset, copy, 0, uncompSize);
                return copy;
            }
            if (mode == 2 || mode == 3)
            {
                return Lz4Decompress(src, srcOffset, compSize, uncompSize);
            }
            throw new NotSupportedException($"Unsupported UnityFS compression mode: {mode}");
        }

        private static byte[] Lz4Decompress(byte[] src, int srcOffset, int srcLen, int uncompLen)
        {
            byte[] dst = new byte[uncompLen];
            int sp = srcOffset;
            int sEnd = srcOffset + srcLen;
            int dp = 0;

            while (sp < sEnd)
            {
                int token = src[sp++];
                int litLen = token >> 4;
                if (litLen == 15)
                {
                    int add;
                    do
                    {
                        add = src[sp++];
                        litLen += add;
                    } while (add == 255);
                }

                if (litLen > 0)
                {
                    Buffer.BlockCopy(src, sp, dst, dp, litLen);
                    sp += litLen;
                    dp += litLen;
                }

                if (sp >= sEnd) break;

                int offset = src[sp] | (src[sp + 1] << 8);
                sp += 2;
                if (offset == 0 || offset > dp)
                {
                    throw new InvalidDataException($"Invalid LZ4 match offset={offset}, dp={dp}");
                }

                int matchLen = (token & 0x0F) + 4;
                if ((token & 0x0F) == 15)
                {
                    int add;
                    do
                    {
                        add = src[sp++];
                        matchLen += add;
                    } while (add == 255);
                }

                int matchPos = dp - offset;
                for (int i = 0; i < matchLen; i++)
                {
                    dst[dp++] = dst[matchPos++];
                }
            }

            if (dp != uncompLen)
            {
                throw new InvalidDataException($"LZ4 length mismatch: expected={uncompLen}, actual={dp}");
            }

            return dst;
        }

        private static string ReadCString(byte[] b, ref int pos)
        {
            int start = pos;
            while (b[pos] != 0) pos++;
            string s = Encoding.UTF8.GetString(b, start, pos - start);
            pos++;
            return s;
        }

        private static int ReadInt32BE(byte[] b, ref int pos)
        {
            int v = (b[pos] << 24) | (b[pos + 1] << 16) | (b[pos + 2] << 8) | b[pos + 3];
            pos += 4;
            return v;
        }

        private static uint ReadUInt32BE(byte[] b, ref int pos) => (uint)ReadInt32BE(b, ref pos);

        private static ushort ReadUInt16BE(byte[] b, ref int pos)
        {
            ushort v = (ushort)((b[pos] << 8) | b[pos + 1]);
            pos += 2;
            return v;
        }

        private static long ReadInt64BE(byte[] b, ref int pos)
        {
            uint hi = ReadUInt32BE(b, ref pos);
            uint lo = ReadUInt32BE(b, ref pos);
            return ((long)hi << 32) | lo;
        }

        private static string FormatRecord(string bundle, string localPath, long size, string status)
        {
            return $"{{\"bundle\":\"{EscapeJson(bundle)}\",\"path\":\"{EscapeJson(localPath)}\",\"size\":{size},\"status\":\"{status}\"}}";
        }

        private static string EscapeJson(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
'@

$parseOpts = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::new([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Latest)
$trees = [System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
$trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($csharpSource, $parseOpts))

$refs = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach ($asm in ([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { -not $_.IsDynamic -and $_.Location })) {
    $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($asm.Location))
}
$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile([System.Net.Http.HttpClient].Assembly.Location))

$comp = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
    'BD2VoiceBackup.InMemory',
    $trees,
    $refs,
    [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
)

$ms = [System.IO.MemoryStream]::new()
$emit = $comp.Emit($ms)
if (-not $emit.Success) {
    $emit.Diagnostics | ForEach-Object { Write-Host $_.ToString() }
    throw "Failed to compile backup tool."
}
$ms.Position = 0
$asm = [System.Reflection.Assembly]::Load($ms.ToArray())
$ms.Dispose()

$runnerType = $asm.GetType('BD2VoiceBackup.BackupRunner', $true)
$runMethod = $runnerType.GetMethod('RunBackup', [System.Reflection.BindingFlags]::Public -bor [System.Reflection.BindingFlags]::Static)
$exitCode = $runMethod.Invoke($null, @($FileJsonPath, $CatalogJsonPath, $cdnRoot, $OutDir, $Language, $Concurrency))
if ($exitCode -ne 0) {
    throw "Backup completed with failures (exitCode=$exitCode)."
}
