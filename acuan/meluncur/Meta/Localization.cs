using System.Globalization;
using UnityEngine;

namespace Acuan.Meta
{
    /// <summary>Bahasa aktif. Teks ditulis berpasangan (Indonesia, Inggris) agar tidak ada kunci yang tertinggal.</summary>
    public static class L
    {
        static readonly CultureInfo Id = Numbers(".", ","), En = Numbers(",", ".");
        public static bool Indonesian { get; private set; } = true;
        public static string Code => Indonesian ? "id" : "en";
        /// <summary>Berubah setiap kali bahasa berganti, supaya layar tahu harus dibangun ulang.</summary>
        public static int Revision { get; private set; }

        /// <summary>"id", "en", atau kosong untuk mengikuti bahasa ponsel.</summary>
        public static void Use(string code)
        {
            bool id = string.IsNullOrEmpty(code) ? Application.systemLanguage == SystemLanguage.Indonesian : code == "id";
            if (id == Indonesian) return;
            Indonesian = id; Revision++;
        }

        public static string Pick(string id, string en) => Indonesian ? id : en;
        public static string Num(int n) => n.ToString("#,0", Indonesian ? Id : En);
        public static string Num(float n, string format = "0.#") => n.ToString(format, Indonesian ? Id : En);

        static CultureInfo Numbers(string group, string point)
        {
            var c = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            c.NumberFormat.NumberGroupSeparator = group; c.NumberFormat.NumberDecimalSeparator = point;
            return c;
        }
    }
}
