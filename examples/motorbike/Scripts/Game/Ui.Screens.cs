using System;
using System.Collections.Generic;
using Example.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Game
{
    /// <summary>Screens outside of riding: title, sign-up, base, briefing, recap, installment, ending, settings.</summary>
    public partial class Ui
    {
        public void Clear() { screen.Clear(); Close(); }
        VisualElement Sheet(string title, string sub)
        {
            Clear(); game.rig.menuSide = .98f; var s = Box("side"); s.style.paddingRight = 26 + sideInset; s.style.width = 560 + sideInset; s.style.right = 0; screen.Add(s); if (title != null) s.Add(Box("row between", Txt(title, "h1", 3), Txt(sub, "num", 3))); return s;
        }
        public void Title(SaveData d)
        {
            Clear(); game.rig.menuSide = -.8f; var w = Box("titlewrap"); w.Add(Txt("EXAMPLE", "logo", 3)); var t = Txt("Thirty days, one motorbike, four installments.", "num", 1); t.style.whiteSpace = WhiteSpace.Normal; t.style.marginBottom = 20; w.Add(t);
            var go = Btn(!d.registered ? "Become a driver" : d.inShift ? "Continue shift" : "Continue, day " + d.day, () => game.FromTitle()); go.style.width = 320; w.Add(go); var set = Btn("Settings", () => Settings(() => Title(d)), "dark small gap"); set.style.width = 320; w.Add(set); screen.Add(w); bot = () => game.FromTitle();
        }
        public void Register(SaveData d)
        {
            var s = Sheet("Join as a driver", ""); s.Add(Txt("This name and plate appear in your customers' app.", "p", 0)); s.Add(Txt("Nickname", "p", 1)); var f = new TextField { maxLength = 14, value = d.name }; f.AddToClassList("field"); s.Add(f); s.Add(Txt("Jacket color", "p", 1));
            var names = new[] { "Blue", "Orange", "Red" }; var row = Box("row"); var bs = new List<Button>(); for (int i = 0; i < 3; i++) { int k = i; var b = Raw(names[i], () => { d.jacket = k; game.DressUp(); for (int j = 0; j < 3; j++) bs[j].EnableInClassList("cell", j == k); }, "item"); b.style.marginRight = 8; bs.Add(b); row.Add(b); } bs[d.jacket].AddToClassList("cell"); s.Add(row);
            s.Add(Txt(Content.StoryBeat(1), "chat gap", 0)); void Go(string n) { d.name = n; d.registered = true; game.sfx.Play("good", .5f); game.ToGarage(); } s.Add(Btn("Take the jacket", () => { var n = f.value.Trim(); if (n.Length < 2) { Notice("Enter a name of at least 2 letters."); return; } Go(n); })); bot = () => Go("Ujang");
        }
        public void Notice(string t) { var l = Txt(t, "toast enter"); var h = Box("toasts", l); h.style.top = 24; h.pickingMode = PickingMode.Ignore; root.Add(h); l.schedule.Execute(() => l.RemoveFromClassList("enter")).StartingIn(20); l.schedule.Execute(() => h.RemoveFromHierarchy()).StartingIn(2400); }

        int tab;
        public void Garage(SaveData d)
        {
            var s = Sheet("Markas " + d.name, Rp(d.money)); int due = d.installment < 4 ? Mathf.Max(Balance.InstallmentDays[d.installment], d.postponeDay) : 0; s.Add(Txt("Day " + d.day + "  ·  Level " + d.Level + "  ·  " + d.Stars.ToString("0.0").Replace('.', ',') + " stars" + (d.installment < 4 ? "  ·  Installment " + Rp(Economy.InstallmentCost(d)) + (due <= d.day ? " today" : " in " + (due - d.day) + " days") : "  ·  Motorbike paid off"), "p", 0));
            var tabs = Box("row"); var tn = new[] { "Motorbike", "Upgrade", "Gear", "Change motorbike" }; for (int i = 0; i < 4; i++) { int k = i; tabs.Add(Raw(tn[i], () => { tab = k; Garage(d); }, "tab" + (tab == i ? " on" : ""))); } tabs.style.marginBottom = 8; s.Add(tabs); var body = new ScrollView(); body.AddToClassList("grow"); s.Add(body);
            if (tab == 0)
            {
                var g = Box("row between"); g.style.flexWrap = Wrap.Wrap; foreach (var (n, v) in new[] { ("Fuel", d.fuel), ("Engine", d.engine), ("Brake", d.brakes), ("Tire", d.tire) }) { var b = Bar(v / 100, Health(v), "light"); b.style.backgroundColor = (Color)new Color32(221, 209, 184, 255); g.Add(Box("stat", Box("row between", Txt(n), Txt(Mathf.RoundToInt(v) + "%", "", 2)), b)); } body.Add(g);
                int sv = Economy.ServiceCost(d), fl = Balance.RefuelCost(d.fuel, 100, false); var b1 = Btn(sv < 500 ? "The motorbike is in good shape" : "Service everything  " + Rp(sv), () => { if (sv < 500) return; if (Economy.Service(d)) { sfx.Play("coin", .5f); game.Save(); } else Notice("Your money and workshop credit are not enough."); Garage(d); }, sv < 500 ? "off small" : "small"); var b2 = Btn(fl < 500 ? "Tank full" : "Fill up  " + Rp(fl), () => { if (fl < 500) return; int pay = Mathf.Min(fl, d.money); if (pay < 1000) { Notice("You are out of money. Do a shift first."); return; } d.fuel = Mathf.Min(100, d.fuel + (100 - d.fuel) * pay / fl); d.money -= pay; sfx.Play("coin", .5f); game.Save(); Garage(d); }, fl < 500 ? "off small" : "small alt"); b1.style.width = b2.style.width = Length.Percent(48.5f); body.Add(Box("row between", b1, b2)); if (d.debt > 0) body.Add(Txt("Workshop debt " + Rp(d.debt) + ", 25% is deducted from shift income.", "p gap", 0));
                if (!Economy.CanRide(d)) { body.Add(Txt("The motorbike is not safe to ride yet. Mas Tejo can patch it up for free.", "chat gap", 0)); body.Add(Btn("Ask Mas Tejo for help", () => { Economy.Mercy(d); game.Save(); Garage(d); }, "alt small")); }
            }
            else if (tab == 1) for (int i = 0; i < 4; i++) { int k = i, lv = d.upgrades[i], c = Economy.UpgradeCost(i, lv); body.Add(Line(Content.UpgradeNames[i] + "  " + lv + "/3", Content.UpgradeNotes[i], c < 0 ? "Max" : Rp(c), c < 0 || d.money < c, () => { if (c > 0 && Economy.Pay(d, c)) { d.upgrades[k]++; sfx.Play("good", .5f); game.Save(); Garage(d); } else if (c > 0) Notice("Not enough money yet."); })); }
            else if (tab == 2) { void Gear(string n, string note, int c, bool own, Action buy) => body.Add(Line(n, note, own ? "Owned" : Rp(c), own || d.money < c, () => { if (own) return; if (Economy.Pay(d, c)) { buy(); sfx.Play("good", .5f); game.Save(); Garage(d); } else Notice("Not enough money yet."); })); Gear("Patch kit", "Patch it yourself for Rp4,000, no need to find a workshop", 20000, d.patchKit, () => d.patchKit = true); Gear("Passenger raincoat", "Passengers stay dry in a storm", 25000, d.rainSuit, () => d.rainSuit = true); Gear("Windbreaker", "Less push from the wind", 30000, d.windJacket, () => d.windJacket = true); Gear("Thermal bag", "Food handles shaking better", 40000, d.thermal, () => d.thermal = true); }
            else foreach (var b in Content.Bikes) { bool own = d.owned.Contains(b.id), cur = d.bike == b.id, lv = d.Level < b.level; body.Add(Line(b.name, b.note, cur ? "In use" : own ? "Use" : lv ? "Level " + b.level : Rp(b.price), cur || (!own && (lv || d.money < b.price)), () => { if (cur) return; if (d.loaner) { Notice("Your motorbike is held until the installment is paid."); return; } if (own) d.bike = b.id; else { if (lv) { Notice("Unlocks at level " + b.level + "."); return; } if (!Economy.Pay(d, b.price)) { Notice("Not enough money yet."); return; } d.owned.Add(b.id); d.bike = b.id; sfx.Play("good", .5f); } game.Save(); game.RebuildBike(); Garage(d); })); }
            var go = Btn("Start riding", () => { if (!Economy.CanRide(d)) { tab = 0; Garage(d); Notice(d.fuel < 5 ? "Refuel before you leave." : "The motorbike needs service first."); } else Briefing(d); }); go.AddToClassList("gap"); s.Add(go); var set = Btn("Settings", () => Settings(() => Garage(d)), "alt small"); set.AddToClassList("gap"); s.Add(set);
            bot = () => { if (d.engine < 60 || d.brakes < 60 || d.tire < 60) Economy.Service(d); int c = Balance.RefuelCost(d.fuel, 100, false); if (d.fuel < 50 && d.money >= c) { d.money -= c; d.fuel = 100; } if (!Economy.CanRide(d)) Economy.Mercy(d); Briefing(d); };
        }
        VisualElement Line(string t, string note, string price, bool off, Action a) { var n = Txt(note, "dim", 0); n.style.fontSize = 15; n.style.whiteSpace = WhiteSpace.Normal; var b = Btn(price, a, off ? "small off" : "small"); b.style.minWidth = 128; b.style.marginLeft = 10; return Box("line", Box("grow", Txt(t, "", 2), n), b); }

        public void Briefing(SaveData d)
        {
            var plan = game.PreparePlan(); var s = Sheet("Choose your shift", "Day " + d.day); var beat = Content.StoryBeat(d.day); if (d.day > 1 && beat != "") s.Add(Txt(beat, "chat", 0)); var info = Txt("", "p gap", 0); var row = Box("row between"); var bs = new List<Button>(); int cur = d.shiftSlot; void Pick(int k) { cur = k; for (int j = 0; j < 4; j++) bs[j].EnableInClassList("on", j == k); info.text = Content.SlotNotes[k]; }
            for (int i = 0; i < 4; i++) { int k = i; var b = Raw("", () => Pick(k), "slot"); b.Add(Txt(Content.Slots[i], "num", 2)); b.Add(Txt("Fare x" + Content.SlotFare[i].ToString("0.00").Replace('.', ','), "dim", 1)); bs.Add(b); row.Add(b); } s.Add(row); s.Add(info); Pick(cur);
            s.Add(Box("line", Box("row", new Ico(plan.storm ? "rain" : plan.fog ? "eye" : "check", 24, plan.storm ? Coral : Teal), Txt(plan.storm ? "  Storm possible. Brake earlier, avoid low roads." : plan.fog ? "  Fog up high. Short visibility." : "  Clear weather.", "", 1)))); s.Add(Box("line", Box("row", new Ico("star", 24, Teal), Txt("  Mission: " + game.mission.text, "", 1)), Txt("+" + Rp(Balance.MissionPay), "", 2))); if (d.fuel < 32) s.Add(Box("line", Box("row", new Ico("fuel", 24, Coral), Txt("  Fuel " + Mathf.RoundToInt(d.fuel) + "%, may run out on the way.", "", 1))));
            var sp = Box("grow"); s.Add(sp); s.Add(Btn("Set off", () => game.StartShift(cur, 0))); s.Add(Btn("Back", () => Garage(d), "alt small gap")); bot = () => game.StartShift(game.botSlot >= 0 ? game.botSlot : cur, 0);
        }
        public void PauseMenu(Action resume)
        {
            var c = Card(); c.style.width = 420; c.Add(Txt("Take a break", "h1", 3)); c.Add(Txt("Mission: " + game.mission.text, "p", 0)); c.Add(Btn("Continue", () => { Close(); resume(); })); c.Add(Btn("Settings", () => { Close(); Settings(() => { screen.Clear(); PauseMenu(resume); }); }, "alt gap")); c.Add(Btn("End shift", () => { Close(); game.EndShift(true); }, "alt gap")); bot = () => { Close(); resume(); };
        }
        public void Settings(Action back)
        {
            var d = game.save; var s = Sheet("Settings", ""); void Row(string t, string[] o, int cur, Action<int> set) { var r = Box("row"); for (int i = 0; i < o.Length; i++) { int k = i; r.Add(Raw(o[i], () => { set(k); game.ApplySettings(); game.Save(); Settings(back); }, "tab" + (k == cur ? " on" : ""))); } s.Add(Box("line", Txt(t), r)); }
            Row("Steering", new[] { "Relaxed", "Manual" }, d.control, k => d.control = k); s.Add(Txt(d.control == 0 ? "Relaxed: automatic gas and help following the road. You still turn and brake." : "Manual: gas, brake, and turning are entirely in your hands.", "p", 0)); Row("Graphics", new[] { "Low", "High" }, Mathf.Max(0, d.quality), k => d.quality = k); Row("Sound", new[] { "Off", "Slow", "Full" }, d.volume < .05f ? 0 : d.volume < .6f ? 1 : 2, k => d.volume = k == 0 ? 0 : k == 1 ? .4f : .8f); Row("Hand", new[] { "Right", "Left-handed" }, d.leftHanded ? 1 : 0, k => d.leftHanded = k == 1); Row("Camera shake", new[] { "On", "Off" }, d.noShake ? 1 : 0, k => d.noShake = k == 1);
            s.Add(Box("grow")); s.Add(Btn("Done", back)); var r2 = Box("row between gap", Btn("Credits", () => Credits(back), "alt small"), Btn("Delete data", () => Dialog("Delete all data?", "Your days, money, and motorbike will be lost and cannot be restored.", new Opt("Cancel", null, "alt"), new Opt("Delete everything", () => game.Wipe(), "danger")), "alt small")); r2[0].style.width = r2[1].style.width = Length.Percent(48.5f); s.Add(r2); bot = back;
        }
        void Credits(Action back) { var s = Sheet("Credits", ""); var v = new ScrollView(); v.style.flexGrow = 1; v.style.flexShrink = 1; v.style.flexBasis = 0; v.style.minHeight = 0; v.Add(Txt("\"Asia 3D Assets\" by PandhuWibowo, https://github.com/PandhuWibowo/asia-3d-assets, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified.\n\nCharacters based on Microsoft Rocketbox (MIT License).\n\nThe data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.\n\nTextures, skies, and props: Poly Haven (CC0).\n\nFonts: Plus Jakarta Sans and Lilita One (SIL Open Font License).\n\nSoftware: glTFast (Apache-2.0), UnityMeshSimplifier (MIT).\n\nPlace names, brands, and apps in the game are fictional.", "p", 0)); s.Add(v); s.Add(Btn("License text", () => { v.Clear(); foreach (var p in Resources.Load<TextAsset>("licenses").text.Split("\n\n")) { var l = Txt(p.Trim().Replace("\n", " "), "p", 0); l.style.fontSize = 13; l.enableRichText = false; v.Add(l); } v.scrollOffset = Vector2.zero; }, "alt small")); s.Add(Btn("Back", () => Settings(back))); foreach (var e in s.Children()) if (e != v) e.style.flexShrink = 0; }

        public void Recap(SaveData d, ShiftStats st, bool mission, int cut, Action next)
        {
            var s = Sheet("Recap of day " + d.day, Content.Slots[d.shiftSlot]); var stars = Box("row"); var rc = d.ratings; int n = Mathf.Min(st.done, rc.Count); s.Add(Box("row between", Box("", Txt("Take-home", "p", 0), Txt(Rp(st.gross + st.bonus - cut), "hold", 3)), Box("", Txt(st.done + " order", "num", 3), Txt(Ui.Dist(st.meters) + " driven", "dim", 0))));
            void L(string a, int v) { if (v != 0) s.Add(Box("line", Txt(a, "", 0), Txt(Rp(v), "", 2))); } L("Fares and tips", st.gross); L("Mission bonus", st.bonus); L("Workshop debt deduction", -cut); L("Spent on the road (already paid)", -st.spent); s.Add(Box("line", Box("row", new Ico(mission ? "check" : "star", 24, mission ? Teal : Grey), Txt("  " + game.mission.text, "", 1)), Txt(mission ? "Success" : "Not yet", "", 2)));
            s.Add(Box("line", Txt("Five stars " + st.five + "  ·  Crashes " + st.crashes + "  ·  Violations " + st.violations, "", 1), Txt("+" + st.xp + " XP", "", 2))); s.Add(Txt(st.done == 0 ? "No completed orders yet. Tomorrow, try taking the nearby ones first." : st.crashes > 2 ? "The motorbike is all scratched up. Brake before the bend, not in the middle of it." : "Wallet: " + Rp(d.money) + ".", "p gap", 0)); s.Add(Box("grow")); s.Add(Btn("Continue", next)); bot = next;
        }
        public void Installment(SaveData d, Action next)
        {
            int c = Economy.InstallmentCost(d); bool ok = d.money >= c; var s = Sheet("Installment " + (d.installment + 1), Rp(d.money)); s.Add(Txt("Due today", "p", 0)); s.Add(Txt(Rp(c), "hold", 3)); s.Add(Txt(d.postponeDay > 0 ? "This is the last extension. Postpone again and your motorbike is swapped for a loaner until it is paid off." : "If you do not have enough, you can ask for 3 more days with a 10% penalty.", "chat gap", 0)); s.Add(Box("grow")); s.Add(Btn(ok ? "Pay " + Rp(c) : "Short by " + Rp(c - d.money), () => { if (Economy.PayInstallment(d)) { sfx.Play("good", .6f); game.Save(); next(); } }, ok ? "" : "off")); s.Add(Btn("Ask for 3 days", () => { Economy.Postpone(d); game.Save(); game.RebuildBike(); next(); }, "alt gap")); bot = () => { if (!Economy.PayInstallment(d)) Economy.Postpone(d); next(); };
        }
        public void Ending(SaveData d, int kind, Action next)
        {
            var s = Sheet("This motorbike is paid off", ""); s.Add(Txt(kind == 1 ? "Thirty days without a single late payment, and there are savings left. Your sibling is officially enrolling with the money you earned." : kind == 2 ? "Every installment was paid on time. The ownership papers now carry your name. Tonight you will sleep better." : "Late once, on a borrowed motorbike for a while. But it got paid off in the end, and that is what Dad remembers.", "chat", 0)); s.Add(Box("line", Txt("Orders completed", "", 0), Txt(d.totalOrders.ToString(), "", 2))); s.Add(Box("line", Txt("Total income", "", 0), Txt(Rp(d.totalEarned), "", 2))); s.Add(Box("line", Txt("Average stars", "", 0), Txt(d.Stars.ToString("0.0").Replace('.', ','), "", 2))); s.Add(Box("grow")); s.Add(Btn("Continue in free mode", next)); bot = next;
        }
    }
}
