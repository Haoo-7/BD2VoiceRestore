using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BD2VoiceRestore
{
    public struct Fsb5SampleRef
    {
        public string SourceBankName;
        public string FilePath;
        public uint FsbOffset;
        public uint FsbLength;
        public int SubsoundIndex;
    }

    /// <summary>
    /// Lightweight header-only parser and registry for FSB5 sample tables embedded inside
    /// FMOD Studio .bank files. Stores only metadata (~tens of KB per bank), zero audio data.
    /// </summary>
    public sealed class Fsb5BankIndex
    {
        private const int Fsb5HeaderSize = 60;

        private readonly object _sync = new object();
        private readonly Dictionary<string, List<string>> _bankSampleKeys =
            new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Fsb5SampleRef> _sampleMap =
            new Dictionary<string, Fsb5SampleRef>(StringComparer.OrdinalIgnoreCase);

        public int BankCount
        {
            get
            {
                lock (_sync)
                {
                    return _bankSampleKeys.Count;
                }
            }
        }

        public int SampleCount
        {
            get
            {
                lock (_sync)
                {
                    return _sampleMap.Count;
                }
            }
        }

        /// <summary>
        /// Parses the embedded FSB5 header and name table from an FMOD .bank file on disk.
        /// </summary>
        public static bool TryParseBankFile(string bankName, string filePath, out List<KeyValuePair<string, Fsb5SampleRef>> samples)
        {
            samples = null;
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return false;
            }

            try
            {
                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var br = new BinaryReader(fs, Encoding.UTF8, leaveOpen: false);

                if (fs.Length < 12 + Fsb5HeaderSize)
                {
                    return false;
                }

                // Walk RIFF chunks to find the SND chunk containing FSB5.
                byte[] riff = br.ReadBytes(4);
                if (riff.Length != 4 || riff[0] != (byte)'R' || riff[1] != (byte)'I' || riff[2] != (byte)'F' || riff[3] != (byte)'F')
                {
                    return false;
                }

                fs.Position = 12;
                long fsbOffset = -1;
                long sndEnd = -1;

                while (fs.Position + 8 <= fs.Length)
                {
                    byte[] chunkId = br.ReadBytes(4);
                    if (chunkId.Length != 4)
                    {
                        break;
                    }

                    uint chunkSize = br.ReadUInt32();
                    long dataStart = fs.Position;
                    long dataEnd = dataStart + chunkSize;
                    if (dataEnd > fs.Length)
                    {
                        break;
                    }

                    if (chunkId[0] == (byte)'S' && chunkId[1] == (byte)'N' && chunkId[2] == (byte)'D' && chunkId[3] == (byte)' ')
                    {
                        sndEnd = dataEnd;
                        fsbOffset = FindFsb5Magic(fs, dataStart, Math.Min(dataEnd, dataStart + 4096));
                        break;
                    }

                    long nextPos = dataEnd + (chunkSize & 1);
                    if (nextPos <= dataStart)
                    {
                        break;
                    }
                    fs.Position = nextPos;
                }

                if (fsbOffset < 0 || fsbOffset + Fsb5HeaderSize > fs.Length)
                {
                    return false;
                }

                fs.Position = fsbOffset + 4; // skip "FSB5"
                uint version = br.ReadUInt32();
                uint numSamples = br.ReadUInt32();
                uint sampleHeadersSize = br.ReadUInt32();
                uint nameTableSize = br.ReadUInt32();
                uint dataSize = br.ReadUInt32();
                // skip mode (4 bytes)

                if (version != 1 || numSamples == 0 || nameTableSize == 0 || numSamples > 100000)
                {
                    return false;
                }

                long totalFsbLength = (long)Fsb5HeaderSize + sampleHeadersSize + nameTableSize + dataSize;
                if (totalFsbLength <= Fsb5HeaderSize || fsbOffset + totalFsbLength > fs.Length)
                {
                    return false;
                }

                if (fsbOffset > uint.MaxValue || totalFsbLength > uint.MaxValue)
                {
                    return false;
                }

                if (sndEnd > 0 && fsbOffset + totalFsbLength > sndEnd)
                {
                    return false;
                }

                long nameTableStart = fsbOffset + Fsb5HeaderSize + sampleHeadersSize;
                if (nameTableStart + nameTableSize > fs.Length || nameTableSize < numSamples * 4L)
                {
                    return false;
                }

                fs.Position = nameTableStart;
                byte[] nameTable = br.ReadBytes((int)nameTableSize);
                if (nameTable.Length != (int)nameTableSize)
                {
                    return false;
                }

                var list = new List<KeyValuePair<string, Fsb5SampleRef>>((int)numSamples);
                uint uOffset = (uint)fsbOffset;
                uint uLength = (uint)totalFsbLength;

                for (int i = 0; i < (int)numSamples; i++)
                {
                    uint relOffset = BitConverter.ToUInt32(nameTable, i * 4);
                    if (relOffset >= nameTable.Length)
                    {
                        continue;
                    }

                    int start = (int)relOffset;
                    int end = Array.IndexOf(nameTable, (byte)0, start);
                    if (end <= start)
                    {
                        continue;
                    }

                    string name = Encoding.UTF8.GetString(nameTable, start, end - start);
                    if (string.IsNullOrEmpty(name))
                    {
                        continue;
                    }

                    list.Add(new KeyValuePair<string, Fsb5SampleRef>(
                        name,
                        new Fsb5SampleRef
                        {
                            SourceBankName = bankName ?? string.Empty,
                            FilePath = filePath,
                            FsbOffset = uOffset,
                            FsbLength = uLength,
                            SubsoundIndex = i
                        }));
                }

                samples = list;
                return list.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        public int RegisterBankFile(string bankName, string filePath)
        {
            if (string.IsNullOrEmpty(bankName) || string.IsNullOrEmpty(filePath))
            {
                return 0;
            }

            if (!TryParseBankFile(bankName, filePath, out List<KeyValuePair<string, Fsb5SampleRef>> samples))
            {
                return 0;
            }

            lock (_sync)
            {
                UnregisterBankNoLock(bankName);

                var keys = new List<string>(samples.Count);
                for (int i = 0; i < samples.Count; i++)
                {
                    string key = samples[i].Key;
                    _sampleMap[key] = samples[i].Value;
                    keys.Add(key);
                }

                _bankSampleKeys[bankName] = keys;
                return keys.Count;
            }
        }

        public void UnregisterBank(string bankName)
        {
            if (string.IsNullOrEmpty(bankName))
            {
                return;
            }

            lock (_sync)
            {
                UnregisterBankNoLock(bankName);
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                _bankSampleKeys.Clear();
                _sampleMap.Clear();
            }
        }

        public bool TryResolve(string soundKey, out Fsb5SampleRef sampleRef)
        {
            sampleRef = default;
            if (string.IsNullOrEmpty(soundKey))
            {
                return false;
            }

            lock (_sync)
            {
                if (_sampleMap.TryGetValue(soundKey, out sampleRef))
                {
                    return true;
                }

                if (soundKey.EndsWith("_R18", StringComparison.OrdinalIgnoreCase))
                {
                    string stripped = soundKey.Substring(0, soundKey.Length - 4);
                    if (_sampleMap.TryGetValue(stripped, out sampleRef))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private void UnregisterBankNoLock(string bankName)
        {
            if (!_bankSampleKeys.TryGetValue(bankName, out List<string> keys))
            {
                return;
            }

            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                if (_sampleMap.TryGetValue(key, out Fsb5SampleRef current) &&
                    string.Equals(current.SourceBankName, bankName, StringComparison.OrdinalIgnoreCase))
                {
                    _sampleMap.Remove(key);
                }
            }

            _bankSampleKeys.Remove(bankName);
        }

        private static long FindFsb5Magic(FileStream fs, long start, long end)
        {
            int len = (int)(end - start);
            if (len < 4)
            {
                return -1;
            }

            fs.Position = start;
            byte[] buf = new byte[len];
            int read = fs.Read(buf, 0, len);
            for (int i = 0; i <= read - 4; i++)
            {
                if (buf[i] == (byte)'F' && buf[i + 1] == (byte)'S' && buf[i + 2] == (byte)'B' && buf[i + 3] == (byte)'5')
                {
                    return start + i;
                }
            }

            return -1;
        }
    }
}
