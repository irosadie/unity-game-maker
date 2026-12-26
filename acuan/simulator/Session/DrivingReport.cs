using System.Collections.Generic;
using UnityEngine;

namespace Acuan
{
    public enum Fault { Contact, RedLight, WrongSide, Speed, Signal, OffRoad, Belt, Stall }

    /// Collects what happened in a run and turns it into one strength, up to three fixes and one next step.
    public sealed class DrivingReport
    {
        readonly int[] counts = new int[8];
        public float Metres { get; set; }
        public float Seconds { get; set; }
        public int this[Fault fault] => counts[(int)fault];
        public int Violations => this[Fault.RedLight] + this[Fault.WrongSide] + this[Fault.Speed] + this[Fault.Signal] + this[Fault.OffRoad];

        public void Clear()
        {
            System.Array.Clear(counts, 0, counts.Length);
            Metres = Seconds = 0;
        }

        public void Add(Fault fault) => counts[(int)fault]++;

        public string Strength(Activity activity, int mirrors, bool manual)
        {
            if (activity == Activity.Parking && this[Fault.Contact] == 0)
                return mirrors == 3 ? "Ketiga spion dicek dan tidak ada yang tersentuh." : "Mobil masuk petak tanpa menyentuh apa pun.";
            if (activity == Activity.FreeDrive && Metres < 25) return "Sesi masih pendek. Belum cukup jarak untuk dinilai.";
            if (activity == Activity.Basics && this[Fault.Stall] + this[Fault.Contact] == 0) return "Jalan lurus dan berhenti di garis dengan terkendali.";
            if (activity == Activity.FreeDrive && Violations == 0) return "Rambu, lampu, dan batas kecepatan dipatuhi sepanjang sesi.";
            if (manual && this[Fault.Stall] == 0) return "Kopling terkendali. Mesin tidak pernah mati.";
            if (this[Fault.Contact] == 0) return "Jarak terjaga. Tidak ada yang tersentuh.";
            if (this[Fault.RedLight] == 0 && activity == Activity.FreeDrive) return "Lampu merah selalu dipatuhi.";
            if (this[Fault.Belt] == 0) return "Sabuk pengaman terpasang sejak awal.";
            return $"Kamu tetap menyelesaikan {Metres:0} meter latihan.";
        }

        public List<string> Improvements(Activity activity, int mirrors, int manoeuvres)
        {
            var list = new List<string>();
            for (int i = 0; i < counts.Length && list.Count < 3; i++)
                if (counts[i] > 0) list.Add(Describe((Fault)i, counts[i]));
            if (activity == Activity.Parking && list.Count < 3 && mirrors < 3) list.Add($"Baru {mirrors} dari 3 spion yang dicek sebelum bergerak.");
            if (activity == Activity.Parking && list.Count < 3 && manoeuvres > 3) list.Add($"{manoeuvres} kali ganti arah. Bidik posisi awal yang lebih sejajar.");
            return list;
        }

        static string Describe(Fault fault, int count) => fault switch
        {
            Fault.Contact => $"{count}× menyentuh rintangan. Pelan, dan cek sisi mobil lewat spion.",
            Fault.RedLight => $"{count}× melewati garis saat merah. Mulai mengerem lebih awal.",
            Fault.WrongSide => $"{count}× masuk jalur kanan. Jaga mobil di kiri garis tengah.",
            Fault.Speed => $"{count}× melewati batas kecepatan. Lihat rambu saat berganti zona.",
            Fault.Signal => $"{count}× berbelok tanpa sein. Nyalakan sein sebelum setir diputar.",
            Fault.OffRoad => $"{count}× roda keluar dari jalan. Pandang lebih jauh ke depan.",
            Fault.Belt => "Mobil sempat jalan sebelum sabuk terpasang.",
            _ => $"{count}× mesin mati. Tahan kopling sebentar di titik gigit."
        };

        public string NextStep(Activity activity, bool manual)
        {
            if (this[Fault.Contact] > 0) return activity == Activity.Parking ? "Tonton Contoh petak ini, lalu ulangi dengan mode Pandu." : "Latih kontrol pelan di Parkir maju tegak lurus.";
            if (manual && this[Fault.Stall] > 1) return "Ulangi latihan Dasar untuk mencari titik gigit kopling.";
            if (Violations > 0) return "Ulangi zona ini dengan lalu lintas Sepi.";
            return activity switch
            {
                Activity.Basics => "Lanjut ke Parkir maju tegak lurus.",
                Activity.Parking => "Coba petak berikutnya, atau ulangi dengan mode Mandiri.",
                _ => manual ? "Coba lalu lintas Ramai atau bantuan kopling Nyata." : "Coba lalu lintas Ramai, atau kemudikan mobil manual."
            };
        }
    }
}
