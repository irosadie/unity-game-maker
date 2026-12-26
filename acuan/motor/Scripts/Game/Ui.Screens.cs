using System;
using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Acuan.Game
{
    /// <summary>Layar di luar berkendara: judul, daftar, markas, briefing, rekap, cicilan, tamat, pengaturan.</summary>
    public partial class Ui
    {
        public void Clear() { screen.Clear(); Close(); }
        VisualElement Sheet(string title, string sub)
        {
            Clear(); game.rig.menuSide = .98f; var s = Box("side"); s.style.paddingRight = 26 + sideInset; s.style.width = 560 + sideInset; s.style.right = 0; screen.Add(s); if (title != null) s.Add(Box("row between", Txt(title, "h1", 3), Txt(sub, "num", 3))); return s;
        }
        public void Title(SaveData d)
        {
            Clear(); game.rig.menuSide = -.8f; var w = Box("titlewrap"); w.Add(Txt("ACUAN", "logo", 3)); var t = Txt("Tiga puluh hari, satu motor, empat cicilan.", "num", 1); t.style.whiteSpace = WhiteSpace.Normal; t.style.marginBottom = 20; w.Add(t);
            var go = Btn(!d.registered ? "Mulai jadi driver" : d.inShift ? "Lanjutkan shift" : "Lanjut, hari ke-" + d.day, () => game.FromTitle()); go.style.width = 320; w.Add(go); var set = Btn("Pengaturan", () => Settings(() => Title(d)), "dark small gap"); set.style.width = 320; w.Add(set); screen.Add(w); bot = () => game.FromTitle();
        }
        public void Register(SaveData d)
        {
            var s = Sheet("Daftar mitra", ""); s.Add(Txt("Nama dan pelat ini muncul di aplikasi pelangganmu.", "p", 0)); s.Add(Txt("Nama panggilan", "p", 1)); var f = new TextField { maxLength = 14, value = d.name }; f.AddToClassList("field"); s.Add(f); s.Add(Txt("Warna jaket", "p", 1));
            var names = new[] { "Biru", "Oranye", "Merah" }; var row = Box("row"); var bs = new List<Button>(); for (int i = 0; i < 3; i++) { int k = i; var b = Raw(names[i], () => { d.jacket = k; game.DressUp(); for (int j = 0; j < 3; j++) bs[j].EnableInClassList("sel", j == k); }, "item"); b.style.marginRight = 8; bs.Add(b); row.Add(b); } bs[d.jacket].AddToClassList("sel"); s.Add(row);
            s.Add(Txt(Content.StoryBeat(1), "chat gap", 0)); void Go(string n) { d.name = n; d.registered = true; game.sfx.Play("good", .5f); game.ToGarage(); } s.Add(Btn("Terima jaketnya", () => { var n = f.value.Trim(); if (n.Length < 2) { Notice("Isi nama minimal 2 huruf."); return; } Go(n); })); bot = () => Go("Ujang");
        }
        public void Notice(string t) { var l = Txt(t, "toast enter"); var h = Box("toasts", l); h.style.top = 24; h.pickingMode = PickingMode.Ignore; root.Add(h); l.schedule.Execute(() => l.RemoveFromClassList("enter")).StartingIn(20); l.schedule.Execute(() => h.RemoveFromHierarchy()).StartingIn(2400); }

        int tab;
        public void Garage(SaveData d)
        {
            var s = Sheet("Markas " + d.name, Rp(d.money)); int due = d.installment < 4 ? Mathf.Max(Balance.InstallmentDays[d.installment], d.postponeDay) : 0; s.Add(Txt("Hari " + d.day + "  ·  Level " + d.Level + "  ·  " + d.Stars.ToString("0.0").Replace('.', ',') + " bintang" + (d.installment < 4 ? "  ·  Cicilan " + Rp(Economy.InstallmentCost(d)) + (due <= d.day ? " hari ini" : " dalam " + (due - d.day) + " hari") : "  ·  Motor lunas"), "p", 0));
            var tabs = Box("row"); var tn = new[] { "Motor", "Upgrade", "Perlengkapan", "Ganti motor" }; for (int i = 0; i < 4; i++) { int k = i; tabs.Add(Raw(tn[i], () => { tab = k; Garage(d); }, "tab" + (tab == i ? " on" : ""))); } tabs.style.marginBottom = 8; s.Add(tabs); var body = new ScrollView(); body.AddToClassList("grow"); s.Add(body);
            if (tab == 0)
            {
                var g = Box("row between"); g.style.flexWrap = Wrap.Wrap; foreach (var (n, v) in new[] { ("Bensin", d.fuel), ("Mesin", d.engine), ("Rem", d.brakes), ("Ban", d.tire) }) { var b = Bar(v / 100, Health(v), "light"); b.style.backgroundColor = (Color)new Color32(221, 209, 184, 255); g.Add(Box("stat", Box("row between", Txt(n), Txt(Mathf.RoundToInt(v) + "%", "", 2)), b)); } body.Add(g);
                int sv = Economy.ServiceCost(d), fl = Balance.RefuelCost(d.fuel, 100, false); var b1 = Btn(sv < 500 ? "Kondisi motor bagus" : "Rawat semua  " + Rp(sv), () => { if (sv < 500) return; if (Economy.Service(d)) { sfx.Play("coin", .5f); game.Save(); } else Notice("Uang dan jatah utang bengkel tidak cukup."); Garage(d); }, sv < 500 ? "off small" : "small"); var b2 = Btn(fl < 500 ? "Bensin penuh" : "Isi penuh  " + Rp(fl), () => { if (fl < 500) return; int pay = Mathf.Min(fl, d.money); if (pay < 1000) { Notice("Uangmu habis. Acuan dulu, ya."); return; } d.fuel = Mathf.Min(100, d.fuel + (100 - d.fuel) * pay / fl); d.money -= pay; sfx.Play("coin", .5f); game.Save(); Garage(d); }, fl < 500 ? "off small" : "small alt"); b1.style.width = b2.style.width = Length.Percent(48.5f); body.Add(Box("row between", b1, b2)); if (d.debt > 0) body.Add(Txt("Utang bengkel " + Rp(d.debt) + ", dipotong 25% dari pendapatan shift.", "p gap", 0));
                if (!Economy.CanRide(d)) { body.Add(Txt("Motor belum aman dipakai. Mas Tejo bisa mengakali seadanya tanpa biaya.", "chat gap", 0)); body.Add(Btn("Minta tolong Mas Tejo", () => { Economy.Mercy(d); game.Save(); Garage(d); }, "alt small")); }
            }
            else if (tab == 1) for (int i = 0; i < 4; i++) { int k = i, lv = d.upgrades[i], c = Economy.UpgradeCost(i, lv); body.Add(Line(Content.UpgradeNames[i] + "  " + lv + "/3", Content.UpgradeNotes[i], c < 0 ? "Maksimal" : Rp(c), c < 0 || d.money < c, () => { if (c > 0 && Economy.Pay(d, c)) { d.upgrades[k]++; sfx.Play("good", .5f); game.Save(); Garage(d); } else if (c > 0) Notice("Uang belum cukup."); })); }
            else if (tab == 2) { void Gear(string n, string note, int c, bool own, Action buy) => body.Add(Line(n, note, own ? "Punya" : Rp(c), own || d.money < c, () => { if (own) return; if (Economy.Pay(d, c)) { buy(); sfx.Play("good", .5f); game.Save(); Garage(d); } else Notice("Uang belum cukup."); })); Gear("Alat tambal", "Tambal sendiri Rp4.000, tidak perlu cari bengkel", 20000, d.patchKit, () => d.patchKit = true); Gear("Jas hujan penumpang", "Penumpang tidak basah saat badai", 25000, d.rainSuit, () => d.rainSuit = true); Gear("Jaket angin", "Dorongan angin berkurang", 30000, d.windJacket, () => d.windJacket = true); Gear("Tas thermal", "Makanan lebih tahan guncangan", 40000, d.thermal, () => d.thermal = true); }
            else foreach (var b in Content.Bikes) { bool own = d.owned.Contains(b.id), cur = d.bike == b.id, lv = d.Level < b.level; body.Add(Line(b.name, b.note, cur ? "Dipakai" : own ? "Pakai" : lv ? "Level " + b.level : Rp(b.price), cur || (!own && (lv || d.money < b.price)), () => { if (cur) return; if (d.loaner) { Notice("Motormu ditahan sampai cicilan lunas."); return; } if (own) d.bike = b.id; else { if (lv) { Notice("Terbuka di level " + b.level + "."); return; } if (!Economy.Pay(d, b.price)) { Notice("Uang belum cukup."); return; } d.owned.Add(b.id); d.bike = b.id; sfx.Play("good", .5f); } game.Save(); game.RebuildBike(); Garage(d); })); }
            var go = Btn("Mulai narik", () => { if (!Economy.CanRide(d)) { tab = 0; Garage(d); Notice(d.fuel < 5 ? "Isi bensin dulu sebelum berangkat." : "Motor harus dirawat dulu."); } else Briefing(d); }); go.AddToClassList("gap"); s.Add(go); var set = Btn("Pengaturan", () => Settings(() => Garage(d)), "alt small"); set.AddToClassList("gap"); s.Add(set);
            bot = () => { if (d.engine < 60 || d.brakes < 60 || d.tire < 60) Economy.Service(d); int c = Balance.RefuelCost(d.fuel, 100, false); if (d.fuel < 50 && d.money >= c) { d.money -= c; d.fuel = 100; } if (!Economy.CanRide(d)) Economy.Mercy(d); Briefing(d); };
        }
        VisualElement Line(string t, string note, string price, bool off, Action a) { var n = Txt(note, "dim", 0); n.style.fontSize = 15; n.style.whiteSpace = WhiteSpace.Normal; var b = Btn(price, a, off ? "small off" : "small"); b.style.minWidth = 128; b.style.marginLeft = 10; return Box("line", Box("grow", Txt(t, "", 2), n), b); }

        public void Briefing(SaveData d)
        {
            var plan = game.PreparePlan(); var s = Sheet("Pilih jam narik", "Hari " + d.day); var beat = Content.StoryBeat(d.day); if (d.day > 1 && beat != "") s.Add(Txt(beat, "chat", 0)); var info = Txt("", "p gap", 0); var row = Box("row between"); var bs = new List<Button>(); int cur = d.shiftSlot; void Pick(int k) { cur = k; for (int j = 0; j < 4; j++) bs[j].EnableInClassList("on", j == k); info.text = Content.SlotNotes[k]; }
            for (int i = 0; i < 4; i++) { int k = i; var b = Raw("", () => Pick(k), "slot"); b.Add(Txt(Content.Slots[i], "num", 2)); b.Add(Txt("Tarif x" + Content.SlotFare[i].ToString("0.00").Replace('.', ','), "dim", 1)); bs.Add(b); row.Add(b); } s.Add(row); s.Add(info); Pick(cur);
            s.Add(Box("line", Box("row", new Ico(plan.storm ? "rain" : plan.fog ? "eye" : "check", 24, plan.storm ? Coral : Teal), Txt(plan.storm ? "  Potensi badai. Rem lebih awal, hindari jalan rendah." : plan.fog ? "  Kabut di atas. Jarak pandang pendek." : "  Cuaca cerah.", "", 1)))); s.Add(Box("line", Box("row", new Ico("star", 24, Teal), Txt("  Misi: " + game.mission.text, "", 1)), Txt("+" + Rp(Balance.MissionPay), "", 2))); if (d.fuel < 32) s.Add(Box("line", Box("row", new Ico("fuel", 24, Coral), Txt("  Bensin " + Mathf.RoundToInt(d.fuel) + "%, bisa habis di jalan.", "", 1))));
            var sp = Box("grow"); s.Add(sp); s.Add(Btn("Berangkat", () => game.StartShift(cur, 0))); s.Add(Btn("Kembali", () => Garage(d), "alt small gap")); bot = () => game.StartShift(game.botSlot >= 0 ? game.botSlot : cur, 0);
        }
        public void PauseMenu(Action resume)
        {
            var c = Card(); c.style.width = 420; c.Add(Txt("Istirahat sebentar", "h1", 3)); c.Add(Txt("Misi: " + game.mission.text, "p", 0)); c.Add(Btn("Lanjut", () => { Close(); resume(); })); c.Add(Btn("Pengaturan", () => { Close(); Settings(() => { screen.Clear(); PauseMenu(resume); }); }, "alt gap")); c.Add(Btn("Akhiri shift", () => { Close(); game.EndShift(true); }, "alt gap")); bot = () => { Close(); resume(); };
        }
        public void Settings(Action back)
        {
            var d = game.save; var s = Sheet("Pengaturan", ""); void Row(string t, string[] o, int cur, Action<int> set) { var r = Box("row"); for (int i = 0; i < o.Length; i++) { int k = i; r.Add(Raw(o[i], () => { set(k); game.ApplySettings(); game.Save(); Settings(back); }, "tab" + (k == cur ? " on" : ""))); } s.Add(Box("line", Txt(t), r)); }
            Row("Kemudi", new[] { "Santai", "Manual" }, d.control, k => d.control = k); s.Add(Txt(d.control == 0 ? "Santai: gas otomatis dan dibantu mengikuti jalan. Kamu tetap membelok dan mengerem." : "Manual: gas, rem, dan belokan sepenuhnya di tanganmu.", "p", 0)); Row("Grafis", new[] { "Rendah", "Tinggi" }, Mathf.Max(0, d.quality), k => d.quality = k); Row("Suara", new[] { "Mati", "Pelan", "Penuh" }, d.volume < .05f ? 0 : d.volume < .6f ? 1 : 2, k => d.volume = k == 0 ? 0 : k == 1 ? .4f : .8f); Row("Tangan", new[] { "Kanan", "Kidal" }, d.leftHanded ? 1 : 0, k => d.leftHanded = k == 1); Row("Guncangan kamera", new[] { "Nyala", "Mati" }, d.noShake ? 1 : 0, k => d.noShake = k == 1);
            s.Add(Box("grow")); s.Add(Btn("Selesai", back)); var r2 = Box("row between gap", Btn("Kredit", () => Credits(back), "alt small"), Btn("Hapus data", () => Dialog("Hapus semua data?", "Hari, uang, dan motormu akan hilang dan tidak bisa dikembalikan.", new Opt("Batal", null, "alt"), new Opt("Hapus semuanya", () => game.Wipe(), "danger")), "alt small")); r2[0].style.width = r2[1].style.width = Length.Percent(48.5f); s.Add(r2); bot = back;
        }
        void Credits(Action back) { var s = Sheet("Kredit", ""); var v = new ScrollView(); v.style.flexGrow = 1; v.style.flexShrink = 1; v.style.flexBasis = 0; v.style.minHeight = 0; v.Add(Txt("\"Asia 3D Assets\" by PandhuWibowo, https://github.com/PandhuWibowo/asia-3d-assets, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified.\n\nCharacters based on Microsoft Rocketbox (MIT License).\n\nThe data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.\n\nTekstur, langit, dan properti: Poly Haven (CC0).\n\nHuruf: Plus Jakarta Sans dan Lilita One (SIL Open Font License).\n\nPerangkat lunak: glTFast (Apache-2.0), UnityMeshSimplifier (MIT).\n\nNama tempat, merek, dan aplikasi di dalam game adalah rekaan.", "p", 0)); s.Add(v); s.Add(Btn("Teks lisensi", () => { v.Clear(); foreach (var p in Resources.Load<TextAsset>("lisensi").text.Split("\n\n")) { var l = Txt(p.Trim().Replace("\n", " "), "p", 0); l.style.fontSize = 13; l.enableRichText = false; v.Add(l); } v.scrollOffset = Vector2.zero; }, "alt small")); s.Add(Btn("Kembali", () => Settings(back))); foreach (var e in s.Children()) if (e != v) e.style.flexShrink = 0; }

        public void Recap(SaveData d, ShiftStats st, bool mission, int cut, Action next)
        {
            var s = Sheet("Rekap hari " + d.day, Content.Slots[d.shiftSlot]); var stars = Box("row"); var rc = d.ratings; int n = Mathf.Min(st.done, rc.Count); s.Add(Box("row between", Box("", Txt("Dibawa pulang", "p", 0), Txt(Rp(st.gross + st.bonus - cut), "hold", 3)), Box("", Txt(st.done + " order", "num", 3), Txt(Ui.Dist(st.meters) + " ditempuh", "dim", 0))));
            void L(string a, int v) { if (v != 0) s.Add(Box("line", Txt(a, "", 0), Txt(Rp(v), "", 2))); } L("Ongkos dan tip", st.gross); L("Bonus misi", st.bonus); L("Potongan utang bengkel", -cut); L("Belanja di jalan (sudah dibayar)", -st.spent); s.Add(Box("line", Box("row", new Ico(mission ? "check" : "star", 24, mission ? Teal : Grey), Txt("  " + game.mission.text, "", 1)), Txt(mission ? "Berhasil" : "Belum", "", 2)));
            s.Add(Box("line", Txt("Bintang lima " + st.five + "  ·  Tabrakan " + st.crashes + "  ·  Pelanggaran " + st.violations, "", 1), Txt("+" + st.xp + " XP", "", 2))); s.Add(Txt(st.done == 0 ? "Belum ada order yang selesai. Besok coba terima yang jaraknya dekat dulu." : st.crashes > 2 ? "Motor banyak lecet. Rem sebelum tikungan, bukan di tengahnya." : "Dompet: " + Rp(d.money) + ".", "p gap", 0)); s.Add(Box("grow")); s.Add(Btn("Lanjut", next)); bot = next;
        }
        public void Installment(SaveData d, Action next)
        {
            int c = Economy.InstallmentCost(d); bool ok = d.money >= c; var s = Sheet("Cicilan ke-" + (d.installment + 1), Rp(d.money)); s.Add(Txt("Jatuh tempo hari ini", "p", 0)); s.Add(Txt(Rp(c), "hold", 3)); s.Add(Txt(d.postponeDay > 0 ? "Ini perpanjangan terakhir. Kalau ditunda lagi, motormu ditukar motor pinjaman sampai lunas." : "Kalau belum cukup, kamu bisa minta waktu 3 hari dengan denda 10%.", "chat gap", 0)); s.Add(Box("grow")); s.Add(Btn(ok ? "Bayar " + Rp(c) : "Kurang " + Rp(c - d.money), () => { if (Economy.PayInstallment(d)) { sfx.Play("good", .6f); game.Save(); next(); } }, ok ? "" : "off")); s.Add(Btn("Minta waktu 3 hari", () => { Economy.Postpone(d); game.Save(); game.RebuildBike(); next(); }, "alt gap")); bot = () => { if (!Economy.PayInstallment(d)) Economy.Postpone(d); next(); };
        }
        public void Ending(SaveData d, int kind, Action next)
        {
            var s = Sheet("Motor ini lunas", ""); s.Add(Txt(kind == 1 ? "Tiga puluh hari, tanpa telat sekali pun, dan masih ada tabungan. Adik resmi mendaftar kuliah pakai uang hasil narikmu." : kind == 2 ? "Semua cicilan terbayar tepat waktu. BPKB sekarang ada namamu. Malam ini tidur lebih nyenyak." : "Sempat telat, sempat pinjam motor orang. Tapi akhirnya lunas juga, dan itu yang diingat Bapak.", "chat", 0)); s.Add(Box("line", Txt("Order selesai", "", 0), Txt(d.totalOrders.ToString(), "", 2))); s.Add(Box("line", Txt("Total pendapatan", "", 0), Txt(Rp(d.totalEarned), "", 2))); s.Add(Box("line", Txt("Rata-rata bintang", "", 0), Txt(d.Stars.ToString("0.0").Replace('.', ','), "", 2))); s.Add(Box("grow")); s.Add(Btn("Lanjut mode bebas", next)); bot = next;
        }
    }
}
