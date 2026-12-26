using Example.Core;
using Example.Meta;

namespace Example.UI
{
    /// <summary>All on-screen text, Indonesian and English side by side. Short sentences, no technical terms.</summary>
    static class Str
    {
        static string P(string id, string en) => L.Pick(id, en);
        static string N(int n) => L.Num(n);

        public static string Failed => P("Aduh, kebentur!", "Ouch, bonk!");
        public static string FailedHint => P("Nyawa habis. Hindari batu, kayu, dan peti.", "Out of lives. Dodge rocks, logs and crates.");

        // Home
        public static string Play => P("Meluncur", "Glide");
        public static string Map => P("Peta", "Map");
        public static string Wardrobe => P("Lemari", "Wardrobe");
        public static string Tools => P("Alat", "Gear");
        public static string Letter => P("Surat", "Letter");
        public static string New => P("Baru", "New");
        public static string MissionLine(MissionDefinition m) => P($"Misi {m.index} · {m.titleId}", $"Mission {m.index} · {m.titleEn}");
        public static string Title(MissionDefinition m) => P(m.titleId, m.titleEn);
        public static string Brief(MissionDefinition m) => P(m.briefId, m.briefEn);
        public static string World(int w) => w == 1 ? P("Sungai Pagi", "Morning River") : w == 2 ? P("Danau Awan", "Cloud Lake") : P("Teluk Senja", "Sunset Bay");

        public static string Npc(string id) => id switch
        {
            "otter" => P("Pak Berang", "Mr. Otter"), "tapir" => P("Kakek Tapir", "Grandpa Tapir"), "turtle" => P("Bu Penyu", "Mrs. Turtle"),
            "hornbill" => P("Enggang", "Hornbill"), "proboscis" => P("Bekantan", "Long-nose Monkey"), "dolphin" => P("Lumba", "Dolphin"), _ => id
        };

        public static string MissionType(string t) => t == "landing" ? P("Mendarat Tepat", "Precise Landing") : t == "kittens" ? P("Jemput Anak Kucing", "Pick Up Kittens") : P("Antar Paket", "Delivery");
        public static string TypeIcon(string t) => t == "landing" ? "t_landing" : t == "kittens" ? "t_kittens" : "t_delivery";

        public static string Goal(GoalDefinition g)
        {
            if (g == null || string.IsNullOrEmpty(g.type)) return "";
            string n = L.Num(g.count);
            return g.type switch
            {
                "smooth_landing" => P($"Mendarat mulus {n} kali", g.count == 1 ? "Land softly once" : $"Land softly {n} times"),
                "fish" => P($"Kumpulkan {n} ikan", $"Collect {n} fish"),
                "all_kittens" => P("Jemput semua anak kucing", "Pick up every kitten"),
                "bullseye" => P("Mendarat tepat di tengah sasaran", "Land right in the middle of the target"),
                "combo" => P($"Raih kombo {n}", $"Reach combo {n}"),
                "air_time" => P($"Terbang selama {n} detik", $"Stay in the air for {n} seconds"),
                "no_splash" => P("Sampai tanpa tercebur keras", "Arrive without a big splash"),
                _ => ""
            };
        }

        // Map
        public static string PawsOf(int have, int all) => P($"{have} dari {all} jejak kaki", $"{have} of {all} paw prints");
        public static string LockWorld(in LockInfo l) => P($"Butuh {l.need} jejak kaki dari {World(l.world)}. Kamu punya {l.have}.", $"Needs {l.need} paw prints from {World(l.world)}. You have {l.have}.");
        public static string Lock(in LockInfo l) => l.kind switch
        {
            LockKind.WorldPaws => LockWorld(l),
            LockKind.PreviousWorld => P($"Buka {World(l.world + 1)} dulu.", $"Open {World(l.world + 1)} first."),
            LockKind.PreviousMission => P($"Selesaikan misi {l.mission} dulu untuk membuka misi ini.", $"Finish mission {l.mission} first to open this one."),
            LockKind.ComingSoon => P("Misi ini belum tersedia.", "This mission is not available yet."),
            _ => ""
        };
        public static string PawArrive => P("Sampai di tujuan", "Reach the goal");
        public static string PawSecret => P("Temukan anak kucing yang bersembunyi", "Find the hidden kitten");
        public static string MissionNo(int i) => P("Misi " + i, "Mission " + i);
        public static string For(string npc) => P("Untuk " + Npc(npc), "For " + Npc(npc));
        public static string Reward => P("Hadiah", "Reward");

        // In a mission
        public static string Bonus(string goal) => P("Bonus: ", "Bonus: ") + goal;
        public static string Combo(int n) => P("Kombo ", "Combo ") + n;
        public static string KittenJoined(string name) => P(name + " ikut pulang!", name + " is coming home!");
        public static string SecretFound(string name) => P(name + " ditemukan! Rahasia terbuka", name + " found! Secret unlocked");
        public static string ThisWay => P("Ke sini", "This way");
        public static string HintSteer => P("Geser untuk belok", "Slide to steer");
        public static string HintHold => P("Tahan untuk melaju", "Hold to speed up");
        public static string HintRelease => P("Lepas untuk melompat", "Let go to jump");
        public static string HintDive => P("Tahan untuk menukik", "Hold to dive");
        public static string HintSwoop => P("Lepas untuk naik", "Let go to rise");
        public static string HintTapHold => P("Ketuk untuk melaju", "Tap to speed up");
        public static string HintTapRelease => P("Ketuk lagi untuk melompat", "Tap again to jump");
        public static string HintTapDive => P("Ketuk untuk menukik", "Tap to dive");
        public static string HintTapSwoop => P("Ketuk lagi untuk naik", "Tap again to rise");

        // Pause
        public static string Paused => P("Istirahat sebentar", "Taking a break");
        public static string Resume => P("Lanjut", "Continue");
        public static string Restart => P("Ulangi misi", "Restart mission");
        public static string Settings => P("Pengaturan", "Settings");
        public static string ToDock => P("Ke dermaga", "To the dock");

        // Result
        public static string Done(string type) => type == "landing" ? P("Mendarat di tujuan!", "Safe landing!") : type == "kittens" ? P("Semua sudah pulang!", "Home at last!") : P("Paket diterima!", "Delivered!");
        public static string KittensPartial => P("Sampai di tujuan!", "You made it!");
        public static string WorldOpen(int w) => P($"{World(w)} sekarang terbuka!", $"{World(w)} is now open!");
        public static string NeedPaws(int n, int w) => P($"{n} jejak kaki lagi untuk membuka {World(w)}", $"{n} more paw prints to open {World(w)}");
        public static string PawLabel(int i) => i == 0 ? P("Sampai", "Arrived") : i == 1 ? P("Tantangan", "Challenge") : P("Rahasia", "Secret");
        public static string RowBase => P("Hadiah misi", "Mission reward");
        public static string RowFish => P("Ikan terkumpul", "Fish collected");
        public static string RowCombo => P("Bonus kombo", "Combo bonus");
        public static string RowDaily => P("Surat Harian", "Daily Letter");
        public static string RowSupporter => P("Terima kasih, dukunganmu", "Thanks for your support");
        public static string NextMission => P("Misi berikutnya", "Next mission");
        public static string FindPaws => P("Cari jejak kaki lagi", "Find more paw prints");
        public static string PlayAgain => P("Main lagi", "Play again");
        public static string Dock => P("Dermaga", "Dock");
        public static string DoubleIt(int n) => P($"Tonton iklan, dapat +{N(n)} ikan", $"Watch an ad, get +{N(n)} fish");
        public static string Doubled => P("Ikan sudah digandakan", "Fish doubled");

        // Wardrobe
        public static string SlotName(Slot s) => s switch { Slot.Fur => P("Bulu", "Fur"), Slot.Board => P("Papan", "Board"), Slot.Canopy => P("Kanopi", "Canopy"), Slot.Hat => P("Topi", "Hat"), _ => P("Jejak", "Trail") };
        public static string Packs => P("Paket", "Packs");
        public static string Wear => P("Pakai", "Wear");
        public static string Wearing => P("Sedang dipakai", "Wearing now");
        public static string Buy(int n) => P($"Beli {N(n)} ikan", $"Buy for {N(n)} fish");
        public static string Short(int n) => P($"Kurang {N(n)} ikan lagi", $"You need {N(n)} more fish");
        public static string NeedPaw(int have, int need) => P($"Terbuka dengan {need} jejak kaki ({have}/{need})", $"Opens with {need} paw prints ({have}/{need})");
        public static string NeedKitten(int have, int need) => P($"Terbuka dengan {need} anak kucing ({have}/{need})", $"Opens with {need} kittens ({have}/{need})");
        public static string TryOnce => P("Coba 1 misi", "Try for 1 mission");
        public static string TryReady => P("Dipakai untuk satu misi berikutnya", "Yours for the next mission");
        public static string Owned => P("Milikmu", "Yours");
        public static string DragHint => P("Geser untuk memutar", "Drag to turn");
        public static string SupporterPerk => P("Hadiah misi selalu ganda, tanpa iklan", "Always double rewards, no ads");
        public static string Thanks => P("Terima kasih! Semua isinya sudah ada di lemari.", "Thank you! Everything is in your wardrobe.");

        // Gear
        public static string UpName(Upgrade u) => u switch { Upgrade.Board => P("Papan", "Board"), Upgrade.Canopy => P("Kanopi", "Canopy"), Upgrade.Swoop => P("Ayunan", "Swoop"), _ => P("Magnet", "Magnet") };
        public static string UpInfo(Upgrade u) => u switch
        {
            Upgrade.Board => P("Meluncur lebih kencang di air", "Glide faster on the water"),
            Upgrade.Canopy => P("Melayang lebih lama di udara", "Float longer in the air"),
            Upgrade.Swoop => P("Naik lebih tinggi setelah menukik", "Rise higher after a dive"),
            _ => P("Ikan tertarik dari lebih jauh", "Pull in fish from farther away")
        };
        public static string UpValue(Upgrade u, int level) => u switch
        {
            Upgrade.Board => "+" + L.Num(1.5f * level) + "%",
            Upgrade.Canopy => "+" + L.Num((1.2f / (1.2f - 0.03f * level) - 1f) * 100f, "0") + "%",
            Upgrade.Swoop => "+" + L.Num((0.7f + 0.01f * level) / 0.7f * 100f - 100f, "0") + "%",
            _ => L.Num(2f + 0.3f * level) + " m"
        };
        public static string Level(int n) => P("Tingkat ", "Level ") + n;
        public static string MaxLevel => P("Sudah penuh", "Maxed out");
        public static string ToolsNote => P("Semua misi bisa selesai tanpa ini. Alat membuat terbang lebih enak.", "Every mission can be finished without these. They just make flying nicer.");

        // Daily letter
        public static string DailyTitle => P("Surat Harian", "Daily Letter");
        public static string DailyWish => P("Permintaan hari ini", "Today's wish");
        public static string DailyBonus => P($"Bonus {Economy.DailyBonus} ikan", $"{Economy.DailyBonus} bonus fish");
        public static string DailyDone => P("Sudah terpenuhi. Surat baru datang besok.", "All done. A new letter comes tomorrow.");
        public static string DailyOpen => P("Antar sekarang", "Deliver now");

        // Album
        public static string Album => P("Anak Kucing", "Kittens");
        public static string AlbumNote => P("Yang sudah ditemukan tinggal di dermaga.", "The ones you find live at the dock.");
        public static string AlbumHidden(int world, int index) => P($"Masih bersembunyi. Cari di misi {index}, {World(world)}.", $"Still hiding. Look in mission {index}, {World(world)}.");
        public static string AlbumUnknown => P("Masih bersembunyi di suatu tempat.", "Still hiding somewhere.");

        // Settings
        public static string Sound => P("Suara", "Sound");
        public static string Music => P("Musik", "Music");
        public static string Haptics => P("Getar", "Vibration");
        public static string ReducedMotion => P("Kurangi gerakan", "Reduce motion");
        public static string ReducedMotionInfo => P("Kamera lebih tenang", "A calmer camera");
        public static string Steer => P("Kepekaan belok", "Steering");
        public static string SteerInfo => P("Makin tinggi, makin cepat berbelok", "Higher turns faster");
        public static string TapHold => P("Ketuk untuk mengunci", "Tap to lock");
        public static string TapHoldInfo => P("Ketuk sekali sebagai ganti menahan jari", "Tap once instead of holding");
        public static string Language => P("Bahasa", "Language");
        public static string Privacy => P("Privasi", "Privacy");
        public static string Share => P("Kirim catatan bermain", "Share play notes");
        public static string ShareInfo => P("Tanpa nama dan lokasi. Dipakai untuk memperbaiki game.", "No name or location. Used to improve the game.");
        public static string Restore => P("Pulihkan pembelian", "Restore purchases");
        public static string Restored(int n) => n > 0 ? P($"{n} pembelian dipulihkan", $"{n} purchases restored") : P("Tidak ada pembelian untuk dipulihkan", "Nothing to restore");
        public static string Erase => P("Hapus semua data", "Erase all data");
        public static string EraseAsk => P("Hapus semua data?", "Erase all data?");
        public static string EraseInfo => P("Ikan, jejak kaki, anak kucing, dan kostum akan hilang. Ini tidak bisa dibatalkan.", "Your fish, paw prints, kittens and outfits will be gone. This cannot be undone.");
        public static string EraseYes => P("Ya, hapus", "Yes, erase");
        public static string Cancel => P("Batal", "Cancel");
        public static string Credits => P("Huruf: Lilita One dan Nunito, lisensi SIL OFL 1.1", "Fonts: Lilita One and Nunito, SIL OFL 1.1 license");

        // Consent
        public static string ConsentTitle => P("Boleh kami belajar dari permainanmu?", "May we learn from how you play?");
        public static string ConsentBody => P("Kami ingin tahu bagian mana yang seru dan mana yang membingungkan. Tidak ada nama, lokasi, atau kontak yang dicatat.", "We would like to see which parts are fun and which are confusing. We never record your name, location or contacts.");
        public static string ConsentNote => P("Bisa diubah kapan saja di Pengaturan.", "You can change this any time in Settings.");
        public static string ConsentYes => P("Boleh", "Sure");
        public static string ConsentNo => P("Tidak", "No thanks");

        // Simulation (development builds)
        public static string SimAd => P("Simulasi iklan", "Simulated ad");
        public static string SimStore => P("Simulasi pembelian", "Simulated purchase");
        public static string SimInfo => P("Ini hanya ada di build pengembangan. Tidak ada iklan atau uang sungguhan.", "Development build only. No real ad and no real money.");
        public static string SimOk => P("Anggap selesai", "Pretend it finished");
        public static string SimCancel => P("Anggap batal", "Pretend it was cancelled");
    }

    /// <summary>Name, colour and habit of each kitten for the album.</summary>
    static class KittenBook
    {
        static readonly (string id, string color, string traitId, string traitEn)[] Rows =
        {
            ("marmalade", "F0964A", "Selalu lapar, bahkan setelah makan", "Always hungry, even after dinner"), ("grey", "9AA3AB", "Suka duduk di dalam kardus", "Loves sitting in boxes"),
            ("stripes", "B98A5A", "Mengejar ekornya sendiri", "Chases its own tail"), ("snow", "F3F1EC", "Tidur paling lama di dermaga", "The longest napper on the dock"),
            ("coffee", "7A5540", "Bangun sebelum matahari", "Up before the sun"), ("sesame", "D8C39A", "Bintiknya bertambah tiap minggu", "Grows a new spot every week"),
            ("ginger", "D98348", "Hangat kalau dipeluk", "Warm to cuddle"), ("cloudy", "7F8C9B", "Bersin setiap akan hujan", "Sneezes before the rain"),
            ("honey", "EDB64C", "Berteman dengan lebah", "Friends with the bees"), ("charcoal", "45434D", "Tidak terlihat di malam hari", "Invisible at night"),
            ("milk", "FFF6E4", "Kumisnya selalu belepotan", "Always has a milk moustache"), ("caramel", "C98240", "Bulunya paling lembut", "Has the softest fur"),
            ("ash", "8D8F96", "Pura-pura tidak peduli", "Pretends not to care"), ("rice", "FAF3E1", "Tidur menggulung seperti kepalan nasi", "Curls up like a rice ball"),
            ("turmeric", "E8A72E", "Meninggalkan jejak kuning", "Leaves yellow footprints"), ("clove", "6A4636", "Kecil tapi paling berisik", "Small but the loudest"),
            ("cloud", "DCE7EE", "Melompat paling tinggi", "Jumps the highest"), ("spots", "CDB497", "Menghitung ikan sebelum tidur", "Counts fish before bed"),
            ("jasmine", "FFF9EE", "Menyimpan bunga di telinga", "Keeps a flower behind its ear"), ("meatball", "A8836A", "Bulat dan suka menggelinding", "Round and loves to roll"),
            ("sunset", "DE7F5E", "Menunggu matahari terbenam", "Waits for every sunset"), ("sand", "E0C38E", "Menggali lubang di mana saja", "Digs holes everywhere"),
            ("salt", "E9E9E6", "Suka angin laut", "Loves the sea breeze"), ("pepper", "57525A", "Mudah kaget", "Easily startled"),
            ("coconut", "8A6247", "Tidur di dalam batok", "Sleeps in a coconut shell"), ("wave", "88AEBF", "Tidak takut air", "Not afraid of water"),
            ("coral", "E79084", "Mengoleksi kerang", "Collects seashells"), ("tempeh", "C4A47A", "Mencuri camilan Hero", "Steals Hero's snacks"),
            ("squid", "A99BB0", "Kakinya seperti ada delapan", "Runs as if it had eight legs"), ("moon", "D9D3E6", "Bernyanyi saat malam terang", "Sings on moonlit nights")
        };

        public static string Name(string id) => string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id.Substring(1);
        public static string Color(string id) { foreach (var r in Rows) if (r.id == id) return r.color; return "D8C39A"; }
        public static string Trait(string id) { foreach (var r in Rows) if (r.id == id) return L.Pick(r.traitId, r.traitEn); return ""; }
    }
}
