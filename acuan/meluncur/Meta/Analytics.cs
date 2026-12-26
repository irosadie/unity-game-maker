using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Acuan.Meta
{
    /// <summary>Tujuan akhir event. SDK pengirim nanti cukup mengganti atau membungkus antrean lokal ini.</summary>
    public interface IAnalyticsSink
    {
        void Write(string jsonLine);
        void Flush();
        void Clear();
    }

    /// <summary>Antrean JSON per baris di perangkat, dengan batas ukuran. Yang paling lama dibuang lebih dulu.</summary>
    public sealed class FileAnalyticsQueue : IAnalyticsSink
    {
        readonly string path;
        readonly int cap;
        readonly StringBuilder buffer = new StringBuilder();

        public FileAnalyticsQueue(string directory, int capBytes = 512 * 1024) { path = Path.Combine(directory, "analytics.jsonl"); cap = capBytes; }
        public string FilePath => path;

        public void Write(string line) { buffer.Append(line).Append('\n'); if (buffer.Length > 4096) Flush(); }

        public void Flush()
        {
            if (buffer.Length == 0) return;
            try
            {
                File.AppendAllText(path, buffer.ToString());
                if (new FileInfo(path).Length > cap) Trim();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("Antrean analitik: " + e.Message); }
            buffer.Clear();
        }

        void Trim()
        {
            var lines = new List<string>(File.ReadAllLines(path));
            int size = 0, keep = lines.Count;
            while (keep > 0 && size + Encoding.UTF8.GetByteCount(lines[keep - 1]) + 1 <= cap * 3 / 4) size += Encoding.UTF8.GetByteCount(lines[--keep]) + 1;
            File.WriteAllLines(path + ".tmp", lines.GetRange(keep, lines.Count - keep));
            File.Delete(path); File.Move(path + ".tmp", path);
        }

        public void Clear() { buffer.Clear(); try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } }
    }

    internal static class EventJson
    {
        public static string Build(string name, DateTime utc, int session, (string key, object value)[] props)
        {
            var sb = new StringBuilder(128);
            sb.Append("{\"event\":"); Str(sb, name);
            sb.Append(",\"time\":\"").Append(utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)).Append("\",\"session\":").Append(session);
            if (props != null) foreach (var (key, value) in props) { sb.Append(','); Str(sb, key); sb.Append(':'); Val(sb, value); }
            return sb.Append('}').ToString();
        }

        static void Val(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case float f: sb.Append(float.IsNaN(f) || float.IsInfinity(f) ? "null" : f.ToString("0.###", CultureInfo.InvariantCulture)); break;
                case double d: sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("0.###", CultureInfo.InvariantCulture)); break;
                case int i: sb.Append(i); break;
                case long l: sb.Append(l); break;
                default: Str(sb, Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }

        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }
    }
}
