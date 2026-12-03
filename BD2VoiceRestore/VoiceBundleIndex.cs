using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace BD2VoiceRestore
{
    public enum VoiceRestoreMode
    {
        FullOriginal,
        HybridFallback,
        OfficialR18
    }

    /// <summary>
    /// Indexes bundle sizes from Unity Addressables file.json and resolves voice bank paths
    /// symmetrically for both loading and unloading.
    /// </summary>
    public sealed class VoiceBundleIndex
    {
        private static readonly Regex BundleEntryRegex = new Regex(
            "\"readableName\"\\s*:\\s*\"([^\"]+)\"[^{}]*?\"size\"\\s*:\\s*(\\d+)",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly HashSet<string> VoiceFolderNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "LocalVoice",
            "LocalVoice_R18",
            "LocalVoice_JP",
            "LocalVoice_JP_R18",
            "LocalVisualNovel",
            "LocalVisualNovel_R18",
            "LocalVisualNovel_JP",
            "LocalVisualNovel_JP_R18",
            "TitleVoice",
            "TitleVoice_R18",
            "TitleVoice_JP",
            "TitleVoice_JP_R18"
        };

        private readonly object _sync = new object();
        private Dictionary<string, long> _sizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private string _loadedPath = string.Empty;
        private DateTime _lastWriteUtc = DateTime.MinValue;
        private long _lastFileLength = -1;

        public bool IsLoaded
        {
            get
            {
                lock (_sync)
                {
                    return _sizes.Count > 0;
                }
            }
        }

        public int EntryCount
        {
            get
            {
                lock (_sync)
                {
                    return _sizes.Count;
                }
            }
        }

        public bool LoadFromFile(string fileJsonPath)
        {
            if (string.IsNullOrEmpty(fileJsonPath) || !File.Exists(fileJsonPath))
            {
                return false;
            }

            FileInfo info = new FileInfo(fileJsonPath);
            DateTime writeUtc = info.LastWriteTimeUtc;
            long fileLen = info.Length;

            lock (_sync)
            {
                if (string.Equals(_loadedPath, fileJsonPath, StringComparison.OrdinalIgnoreCase) &&
                    _lastWriteUtc == writeUtc &&
                    _lastFileLength == fileLen &&
                    _sizes.Count > 0)
                {
                    return true;
                }
            }

            string content = File.ReadAllText(fileJsonPath);
            var parsed = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = BundleEntryRegex.Matches(content);

            for (int i = 0; i < matches.Count; i++)
            {
                Match m = matches[i];
                string readableName = m.Groups[1].Value;
                if (!long.TryParse(m.Groups[2].Value, out long size))
                {
                    continue;
                }

                int assetsMarker = readableName.IndexOf("_assets_", StringComparison.OrdinalIgnoreCase);
                string key = assetsMarker >= 0
                    ? readableName.Substring(assetsMarker + "_assets_".Length)
                    : readableName;

                if (!string.IsNullOrEmpty(key))
                {
                    parsed[key] = size;
                }
            }

            lock (_sync)
            {
                _sizes = parsed;
                _loadedPath = fileJsonPath;
                _lastWriteUtc = writeUtc;
                _lastFileLength = fileLen;
                return _sizes.Count > 0;
            }
        }

        public bool TryGetSize(string key, out long size)
        {
            if (string.IsNullOrEmpty(key))
            {
                size = 0;
                return false;
            }

            lock (_sync)
            {
                return _sizes.TryGetValue(key, out size);
            }
        }

        public string ResolveBankPath(string bankPath, VoiceRestoreMode mode, long stubThresholdBytes, out string reason)
        {
            reason = null;
            if (string.IsNullOrEmpty(bankPath) || mode == VoiceRestoreMode.OfficialR18)
            {
                return bankPath;
            }

            string normalized = bankPath.Replace('\\', '/');
            int slashIndex = normalized.IndexOf('/');
            if (slashIndex <= 0 || slashIndex >= normalized.Length - 1)
            {
                return bankPath;
            }

            string folder = normalized.Substring(0, slashIndex);
            string fileName = normalized.Substring(slashIndex + 1);
            if (!VoiceFolderNames.Contains(folder))
            {
                return bankPath;
            }

            bool isTitleVoice = folder.StartsWith("TitleVoice", StringComparison.OrdinalIgnoreCase);
            string baseFolder = StripTrailingR18(folder);
            string r18Folder = baseFolder + "_R18";

            SplitExtension(fileName, out string stem, out string ext);
            string baseStem = StripTrailingR18(stem);
            string r18Stem = baseStem + "_R18";

            string basePath = baseFolder + "/" + baseStem + ext;
            string r18Path = r18Folder + "/" + r18Stem + ext;

            string baseKey = isTitleVoice ? baseFolder : basePath;
            string r18Key = isTitleVoice ? r18Folder : r18Path;

            if (!IsLoaded)
            {
                if (!string.Equals(normalized, basePath, StringComparison.Ordinal))
                {
                    reason = "IndexNotLoadedFallbackOriginal";
                }
                return basePath;
            }

            TryGetSize(baseKey, out long baseSize);
            TryGetSize(r18Key, out long r18Size);

            string chosen;
            string tag;

            if (mode == VoiceRestoreMode.FullOriginal)
            {
                if (baseSize > 0)
                {
                    chosen = basePath;
                    tag = "FullOriginal";
                }
                else if (r18Size > 0)
                {
                    chosen = r18Path;
                    tag = "FallbackNoOriginal";
                }
                else
                {
                    chosen = normalized;
                    tag = null;
                }
            }
            else
            {
                if (r18Size > stubThresholdBytes)
                {
                    chosen = r18Path;
                    tag = "HybridKeepR18";
                }
                else if (baseSize > 0)
                {
                    chosen = basePath;
                    tag = "HybridFallbackToOriginal";
                }
                else if (r18Size > 0)
                {
                    chosen = r18Path;
                    tag = "FallbackOnlyR18";
                }
                else
                {
                    chosen = normalized;
                    tag = null;
                }
            }

            if (tag != null && !string.Equals(chosen, normalized, StringComparison.Ordinal))
            {
                reason = tag;
            }

            return chosen;
        }

        private static string StripTrailingR18(string value)
        {
            return value.EndsWith("_R18", StringComparison.OrdinalIgnoreCase)
                ? value.Substring(0, value.Length - 4)
                : value;
        }

        private static void SplitExtension(string fileName, out string stem, out string ext)
        {
            int dotIndex = fileName.LastIndexOf('.');
            if (dotIndex > 0)
            {
                stem = fileName.Substring(0, dotIndex);
                ext = fileName.Substring(dotIndex);
            }
            else
            {
                stem = fileName;
                ext = string.Empty;
            }
        }
    }
}
