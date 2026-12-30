using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Example.Meta
{
    /// <summary>
    /// Local save with atomic writes: write to a temporary file, flush to disk, then swap.
    /// The old file becomes the backup. The first line holds a CRC so truncated or corrupt files are detected.
    /// </summary>
    public sealed class SaveStore
    {
        const string Header = "EXAMPLE ";
        readonly string main, temp, backup;

        public enum Source { New, Main, Backup }
        public Source LoadedFrom { get; private set; }
        public string MainPath => main;
        public string BackupPath => backup;

        public SaveStore(string directory)
        {
            Directory.CreateDirectory(directory);
            main = Path.Combine(directory, "save.dat");
            temp = main + ".tmp";
            backup = main + ".bak";
        }

        public SaveData Load()
        {
            SaveData data = TryRead(main);
            if (data != null) { LoadedFrom = Source.Main; return data; }
            // The app died right between delete and rename: the temporary file is complete and the newest.
            if (!File.Exists(main) && (data = TryRead(temp)) != null) { LoadedFrom = Source.Main; return data; }
            data = TryRead(backup);
            if (data != null)
            {
                LoadedFrom = Source.Backup;
                // A corrupt one is set aside so it does not replace a healthy backup on the next write.
                TryDelete(main);
                Debug.LogWarning("The main save is corrupt or missing; using the backup.");
                return data;
            }
            LoadedFrom = Source.New;
            if (File.Exists(main)) { try { File.Copy(main, main + ".corrupt", true); } catch (IOException) { } TryDelete(main); }
            return new SaveData();
        }

        public bool Save(SaveData data)
        {
            data.version = Math.Max(data.version, SaveData.CurrentVersion);
            string json = JsonUtility.ToJson(data);
            byte[] bytes = Encoding.UTF8.GetBytes(Header + Crc(json).ToString("x8") + "\n" + json);
            try
            {
                using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write)) { f.Write(bytes, 0, bytes.Length); f.Flush(true); }
                if (!File.Exists(main)) { File.Move(temp, main); return true; }
                try { File.Replace(temp, main, backup); }
                catch (Exception e) when (e is PlatformNotSupportedException || e is IOException || e is UnauthorizedAccessException)
                {
                    // The backup is always written in full before the main file is touched.
                    File.Copy(main, backup, true);
                    File.Delete(main);
                    File.Move(temp, main);
                }
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Failed to save: " + e.Message);
                return false;
            }
        }

        public void DeleteAll() { TryDelete(main); TryDelete(backup); TryDelete(temp); }

        static SaveData TryRead(string path)
        {
            try { return File.Exists(path) ? Parse(File.ReadAllText(path, Encoding.UTF8)) : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
        }

        /// <summary>Null when corrupt. Version 1 saves are plain JSON without a CRC.</summary>
        internal static SaveData Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string json = text;
            if (text.StartsWith(Header, StringComparison.Ordinal))
            {
                int nl = text.IndexOf('\n');
                if (nl < 0) return null;
                json = text.Substring(nl + 1);
                if (text.Substring(Header.Length, nl - Header.Length).Trim() != Crc(json).ToString("x8")) return null;
            }
            else if (json[0] != '{') return null;
            try
            {
                // No "version" field means version 1; JsonUtility would keep the default value when the field is missing.
                var data = new SaveData { version = 1 };
                JsonUtility.FromJsonOverwrite(json, data);
                Migrate(data);
                data.Repair();
                return data;
            }
            catch (ArgumentException) { return null; }
        }

        internal static void Migrate(SaveData d)
        {
            if (d.version < 2)
            {
                // v1 only stored the number of badges; the first one is always "reached the destination".
                if (d.missions != null) foreach (var m in d.missions)
                {
                    if (m == null || m.badges <= 0) continue;
                    m.badgeBits |= m.badges >= 3 ? 7 : m.badges == 2 ? 3 : 1;
                    m.completions = Math.Max(1, m.completions);
                    m.badges = 0;
                }
                d.version = 2;
            }
        }

        static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } }

        internal static uint Crc(string s)
        {
            uint crc = 0xffffffff;
            foreach (byte b in Encoding.UTF8.GetBytes(s))
            {
                crc ^= b;
                for (int i = 0; i < 8; i++) crc = (crc >> 1) ^ (0xedb88320 & (uint)-(int)(crc & 1));
            }
            return ~crc;
        }
    }
}
