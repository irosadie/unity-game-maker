using System;
using System.IO;
using System.Text;
using Example.Core;
using UnityEngine;

namespace Example.Game
{
    /// <summary>JSON with a checksum. Write to a temporary file first, keep one backup, then swap.</summary>
    public static class SaveFile
    {
        public static string Folder = Application.persistentDataPath; static string P => Path.Combine(Folder, "example.json");
        static uint Sum(string s) { uint h = 2166136261; foreach (byte b in Encoding.UTF8.GetBytes(s)) { h ^= b; h *= 16777619; } return h; }
        public static string Pack(SaveData d) { var j = JsonUtility.ToJson(d); return Sum(j).ToString("x8") + "\n" + j; }
        public static SaveData Unpack(string t) { int i = t.IndexOf('\n'); if (i != 8) return null; var j = t.Substring(9); if (Sum(j).ToString("x8") != t.Substring(0, 8)) return null; try { var d = JsonUtility.FromJson<SaveData>(j); if (d.upgrades == null || d.upgrades.Length != 4) d.upgrades = new int[4]; return d; } catch (Exception) { return null; } }
        public static void Write(SaveData d)
        {
            try { var tmp = P + ".tmp"; File.WriteAllText(tmp, Pack(d)); if (File.Exists(P)) File.Copy(P, P + ".bak", true); if (File.Exists(P)) File.Delete(P); File.Move(tmp, P); } catch (Exception e) { Debug.LogWarning("Failed to save: " + e.Message); }
        }
        public static SaveData Load() { foreach (var f in new[] { P, P + ".bak" }) if (File.Exists(f)) { try { var d = Unpack(File.ReadAllText(f)); if (d != null) return d; } catch (IOException) { } } return new SaveData(); }
        public static void Erase() { foreach (var f in new[] { P, P + ".bak" }) if (File.Exists(f)) File.Delete(f); }
    }
}
