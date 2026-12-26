using System;
using System.Collections.Generic;

namespace Acuan.Core
{
    public class BikeInfo { public string id, name, note, model; public int price, level; public float power, top, brake, turn, comfort, fuel; }

    public static class Content
    {
        public static readonly BikeInfo[] Bikes =
        {
            new BikeInfo { id="bebek", name="Bebek Warisan 110", note="Irit dan bandel, tapi ngos-ngosan di tanjakan.", model="r_bebek", power=18, top=23, brake=7.4f, turn=1.05f, comfort=1, fuel=.95f },
            new BikeInfo { id="maxi", name="Maxi 155", note="Kuat nanjak dan empuk. Penumpang betah.", model="r_maxi", price=280000, level=3, power=27, top=29, brake=8.8f, turn=1, comfort=1.35f, fuel=1.2f },
        };
        public static BikeInfo Bike(string id) => Array.Find(Bikes, b => b.id == id) ?? Bikes[0];
        public static readonly string[] UpgradeNames = { "Mesin", "Rem", "Ban", "Suspensi" };
        public static readonly string[] UpgradeNotes = { "Tarikan +8% per tingkat", "Pengereman +10%, lebih tahan panas", "Cengkeraman basah +6%, lebih tahan bocor", "Guncangan berkurang 12%" };
        public static readonly string[] Slots = { "Pagi", "Siang", "Sore", "Malam" };
        public static readonly float[] SlotJam = { .85f, .5f, 1f, .35f }, SlotFare = { 1.05f, 1f, 1.15f, 1.1f };
        public static readonly string[] SlotNotes = { "Orang berangkat kerja, jalan bawah padat.", "Orderan makanan deras, panas terik.", "Jam pulang, paling macet, tarif paling tinggi.", "Lengang dan gelap. Awas lubang." };

        public static readonly CustomerType[] Customers =
        {
            new CustomerType { id="santai", kind=OrderKind.Penumpang, weight=3, label="Penumpang", time=1.1f, tip=.3f, chat="Bang, saya sudah di depan ya. Pakai baju yang paling kelihatan.", lines=new[]{"Adem ya di atas sini.","Enak nih bawanya, Bang.","Lewat mana aja boleh, Bang."} },
            new CustomerType { id="telat", kind=OrderKind.Penumpang, weight=2, label="Buru-buru", time=.82f, tip=.75f, sens=.7f, fare=1.2f, chat="Bang tolong agak cepat, saya telat interview!", lines=new[]{"Bang, bisa lebih cepat dikit?","Aduh, HRD-nya udah nelepon...","Selip kiri bisa tuh, Bang!"} },
            new CustomerType { id="takut", kind=OrderKind.Penumpang, weight=2, label="Takut ngebut", time=1.35f, tip=.5f, sens=1.7f, slowKmh=40, chat="Mas, pelan-pelan aja ya. Saya gampang kagetan.", lines=new[]{"Pelan-pelan ya, Mas...","Tikungannya tajam banget...","Saya merem aja deh."} },
            new CustomerType { id="belanja", kind=OrderKind.Penumpang, weight=1.5f, label="Bawa belanjaan", time=1.2f, tip=.45f, sens=1.1f, heavy=true, chat="Bang, saya bawa belanjaan agak banyak. Muat kan?", lines=new[]{"Cabai naik lagi, Bang. Pusing.","Telurnya aman kan ya?","Berat ya, Bang, nanjaknya?"} },
            new CustomerType { id="curhat", kind=OrderKind.Penumpang, weight=1.5f, label="Suka ngobrol", time=1.15f, tip=.6f, chat="Bang, jemput ya. Lagi butuh teman ngobrol nih.", lines=new[]{"Dia balas chat saya cuma \"ok\", Bang.","Menurut Abang, saya salah nggak?","Makasih udah dengerin, Bang."} },
            new CustomerType { id="biasa", kind=OrderKind.Makanan, weight=3, label="Makanan", time=1.15f, tip=.3f, sens=.9f, chat="Pesanan sesuai aplikasi ya, Kak.", items=new[]{"Ayam geprek","Es teh manis","Nasi goreng","Tahu crispy","Ayam bakar","Sambal ekstra","Kerupuk","Sate ayam"} },
            new CustomerType { id="kuah", kind=OrderKind.Makanan, weight=2.5f, label="Penuh kuah", time=1.25f, tip=.45f, sens=1.6f, note="Kuahnya penuh, jangan sampai tumpah.", chat="Baksonya kuahnya yang banyak ya, Kak.", items=new[]{"Bakso urat","Soto ayam","Mie ayam","Sop buntut","Es campur","Kerupuk","Seblak","Es jeruk"} },
            new CustomerType { id="kue", kind=OrderKind.Makanan, weight=1, label="Kue ulang tahun", time=1.4f, tip=.9f, sens=2, fare=1.3f, note="Krimnya gampang geser. Bawa sehalus mungkin.", chat="Kuenya buat kejutan, tolong hati-hati ya!", items=new[]{"Kue tart cokelat","Lilin angka","Pisau kue","Kartu ucapan","Puding","Donat"} },
            new CustomerType { id="paket", kind=OrderKind.Paket, weight=1.2f, label="Paket", time=1.25f, tip=.2f, sens=.8f, chat="Paketnya sudah siap di depan, Bang." },
            new CustomerType { id="dokumen", kind=OrderKind.Paket, weight=.8f, label="Dokumen penting", time=.88f, tip=.5f, sens=.5f, fare=1.2f, note="Harus sampai sebelum kantor tutup.", chat="Dokumen lelang, Bang. Jangan sampai telat ya." },
            new CustomerType { id="kaca", kind=OrderKind.Paket, weight=.7f, label="Pecah belah", time=1.4f, tip=.6f, sens=2.1f, fare=1.25f, note="Isinya gelas. Hindari lubang.", chat="Isinya gelas semua, Bang. Pelan-pelan ya." },
        };
        public static readonly string[] Names = { "Rina","Dewi","Agus","Budi","Sari","Fajar","Putri","Yoga","Nadia","Rizky","Wulan","Hendra","Maya","Bayu","Intan","Doni","Siska","Eko","Lestari","Tono","Ayu","Galih","Mega","Arif","Citra","Joko" };

        public class Chat { public string q; public string[] a; public int best; public Chat(string q, int best, params string[] a) { this.q = q; this.best = best; this.a = a; } }
        public static readonly Chat[] Chats =
        {
            new Chat("Bang, udah sampai mana?", 0, "Sebentar lagi sampai, Kak. Mohon tunggu ya.", "Sabar dong, jalannya nanjak!"),
            new Chat("Titik jemputnya sesuai peta ya, Bang?", 1, "Ya lihat aja di aplikasi.", "Siap, sesuai titik ya, Kak."),
            new Chat("Bang, bisa bawa helm yang bersih nggak?", 0, "Bisa, Kak. Baru saya cuci kemarin.", "Bawa sendiri aja, Kak."),
        };
        public static readonly Chat[] Talks =
        {
            new Chat("Bang, mending resign atau bertahan ya?", 0, "Siapkan tabungan dulu, Kak, baru resign.", "Nggak tahu, saya fokus nyetir."),
            new Chat("Saya barusan diputusin, Bang...", 1, "Wajar sih.", "Yang sabar, Kak. Nanti ada gantinya."),
            new Chat("Pernah dapat penumpang aneh nggak, Bang?", 0, "Banyak! Ada yang bawa ayam jago.", "Ya ini, sekarang."),
        };
        public static readonly string[] DropNotes = { "Ketuk aja, saya di rumah.", "Tolong titip di pos satpam ya.", "Gantung di pagar, bayi lagi tidur. Jangan bel." };
        public static readonly string[] DropOptions = { "Ketuk dan serahkan", "Titip satpam", "Gantung di pagar" };

        public class Mission { public string text; public Func<ShiftStats, bool> done; }
        public static readonly Mission[] Missions =
        {
            new Mission { text="Selesaikan 3 order", done=s=>s.done>=3 },
            new Mission { text="Dapat 2 bintang lima", done=s=>s.five>=2 },
            new Mission { text="Antar 2 penumpang", done=s=>s.riders>=2 },
            new Mission { text="Antar makanan tanpa tumpah", done=s=>s.perfectFood>=1 },
            new Mission { text="2 order tanpa tabrakan", done=s=>s.done>=2&&s.crashes==0 },
            new Mission { text="2 order tanpa pelanggaran", done=s=>s.done>=2&&s.violations==0 },
            new Mission { text="Kumpulkan tip Rp6.000", done=s=>s.tips>=6000 },
        };
        public static string StoryBeat(int day)
        {
            switch (day)
            {
                case 1: return "Motor ini dibeli kredit. Empat cicilan dalam 30 hari, dan semuanya harus dari hasil narik.";
                case 4: return "Bapak telepon: \"Jangan lupa makan. Motor bisa dicicil, badan nggak.\"";
                case 7: return "Teman lama mengajakmu masuk grup driver Lereng Hijau. Sekarang ada yang mengabari kalau jalan ditutup.";
                case 14: return "Adik mengirim foto surat kelulusan. Ia diterima kuliah di kota.";
                case 21: return "Badai besar diperkirakan datang malam ini. Warga atas mungkin butuh banyak bantuan.";
                case 28: return "Cicilan terakhir. Tangannya agak gemetar waktu memegang amplop.";
                default: return "";
            }
        }
    }

    public class ShiftStats { public int done, five, riders, perfectFood, crashes, violations, tips, gross, spent, bonus, failed, xp; public float meters; }
}
