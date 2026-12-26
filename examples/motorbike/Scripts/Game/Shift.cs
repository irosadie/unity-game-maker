using System;
using System.Collections.Generic;
using Example.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Example.Game
{
    public enum Stage { ToPickup, ToDropoff }
    public class Order { public CustomerType type; public string who; public Place pick, drop; public int fare; public float len1, len2, time, limit, cond = 100, lateSec, talk = 9; public Stage stage; public int mistakes, violations; public bool cash; public string note = ""; public int noteBest; }

    /// <summary>One work shift: offers, pickup, drop-off, payment, incidents, and the end of the shift.</summary>
    public class Shift
    {
        readonly GameMain g; SaveData S => g.save; Bike B => g.bike; public ShiftStats st = new ShiftStats(); public float time; public Order order; public ShiftPlan plan; readonly System.Random R; float offerIn = 3, bigTry, askT, avg = 8.2f; int smallAt; bool bigDone, stormDone, ended, wasLate; Place detour; readonly List<GameObject> props = new List<GameObject>(); GameObject customer; RiderRig passenger; GameObject bag; public int slot;
        float zoneT, wrongT, wrongCd, floodCd, leanT, fuelWarn = 101; bool fuelDialog; float lastToEnd = 99; int lastEdge = -1; Vector3 lastPos; readonly List<(Vector3 p, bool done)> policeCheck = new List<(Vector3, bool)>();
        public float TimeLeft => Balance.StopOffers - time; public bool Ended => ended; public Place Goal => detour ?? (order == null ? null : order.stage == Stage.ToPickup ? order.pick : order.drop);
        public Shift(GameMain g, ShiftPlan p, int slot, float startAt, int seed) { this.g = g; plan = p; this.slot = slot; time = startAt; R = new System.Random(seed); lastPos = B.transform.position; if (startAt > plan.bigAt) bigDone = true; if (startAt > plan.stormAt) stormDone = true; while (smallAt < plan.small.Count && plan.small[smallAt].at < startAt) smallAt++; }
        float Rnd(float a, float b) => a + (float)R.NextDouble() * (b - a);
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

        public void Tick(float dt)
        {
            if (ended) return; time += dt; S.shiftTime = time; st.meters += Vector3.Distance(lastPos, B.transform.position); lastPos = B.transform.position; if (!B.locked) { Rules(dt); Ride(dt); Incidents(dt); Water(dt); Fuel(); }
            if (order == null && !g.ui.Busy) { if (time >= Balance.StopOffers) { g.EndShift(false); return; } if (!g.ui.Offering && detour == null && !B.flat && !B.stalled) { offerIn -= dt; if (offerIn <= 0) MakeOffer(); } } else if (time > Balance.HardCap + 60 && !g.ui.Busy) { g.EndShift(false); return; }
            Arrive(dt); ActionButton();
        }

        // ---------- order ----------
        bool Suits(Place p, OrderKind k, bool pick) { if (p.kind == PlaceKind.GasStation || p.kind == PlaceKind.Workshop) return false; if (g.map.blocked.Contains(p.edge)) return false; return k == OrderKind.Food ? pick ? p.food : !p.food && p.kind != PlaceKind.Mosque : k == OrderKind.Package ? !p.food : true; }
        (Place p, Route r) Find(RoadPos from, OrderKind k, bool pick, float lo, float hi, Place not) { Place best = null; Route br = null; float score = 1e9f; for (int i = 0; i < 26; i++) { var p = g.map.places[R.Next(g.map.places.Count)]; if (p == not || !Suits(p, k, pick)) continue; float air = Flat(g.map.At(from.edge, from.s), p.stop); if (air > hi) continue; var r = g.map.Plan(from, g.map.PosOf(p)); if (!r.ok) continue; float d = r.length < lo ? lo - r.length : r.length > hi ? (r.length - hi) * 2 : 0; if (d < score) { score = d; best = p; br = r; } if (d == 0) break; } return (best, br); }
        void MakeOffer()
        {
            float max = Dispatch.MaxRoute(time, avg); if (max < 170) { offerIn = 999; time = Mathf.Max(time, Balance.StopOffers); return; } var from = B.road.ok ? B.road : g.map.Nearest(B.transform.position, 200); if (!from.ok) { offerIn = 1; return; }
            float tot = 0; foreach (var c in Content.Customers) tot += W(c); float x = (float)R.NextDouble() * tot; CustomerType t = Content.Customers[0]; foreach (var c in Content.Customers) { x -= W(c); if (x <= 0) { t = c; break; } }
            bool first = !S.tutorialDone && st.done == 0; if (first) t = Content.Customers[0]; float hi1 = Mathf.Min(first ? 170 : 330, max * .4f); var (p, r1) = Find(from, t.kind, true, 55, hi1, null); if (p == null) { offerIn = 1; return; } float hi2 = Mathf.Min(first ? 420 : 820, max - r1.length); var (d, r2) = Find(g.map.PosOf(p), t.kind, false, Mathf.Min(260, hi2 * .7f), hi2, p); if (d == null || r1.length + r2.length > max * 1.15f) { offerIn = 1; return; }
            int fare = Balance.Fare(r2.length + r1.length * .25f, g.map.fare * Content.SlotFare[slot], t.fare); var o = new Order { type = t, who = Content.Names[R.Next(Content.Names.Length)], pick = p, drop = d, fare = fare, len1 = r1.length, len2 = r2.length, cash = t.kind == OrderKind.Passenger && R.NextDouble() < .55 }; o.noteBest = R.Next(Content.DropNotes.Length); S.offers++;
            string kind = t.kind == OrderKind.Passenger ? "Passenger" : t.kind == OrderKind.Food ? "Food" : "Package"; g.sfx.Play("offer", .55f); g.ui.Offer(Icon(t.kind), kind, t.label, t.sens > 1.4f || t.time < .9f, fare, Ui.Dist(r1.length) + " to " + Ui.Short(p.name), "then " + Ui.Dist(r2.length), (o.cash ? "Pay cash" : "Pay by app") + (t.note != "" ? "  ·  " + t.note : ""), 8, () => Accept(o), () => { offerIn = Rnd(2, 4.5f); g.sfx.Play("tick", .3f); });
        }
        float W(CustomerType c) { float w = c.weight; if (c.kind == OrderKind.Food && slot == 1) w *= 2; if (c.kind == OrderKind.Passenger && (slot == 0 || slot == 2)) w *= 1.5f; return w; }
        public static string Icon(OrderKind k) => k == OrderKind.Passenger ? "motorbike" : k == OrderKind.Food ? "food" : "box";
        void Accept(Order o)
        {
            S.accepted++; order = o; o.stage = Stage.ToPickup; o.limit = o.time = Dispatch.Deadline(o.len1, avg, 1.25f); detour = null; g.nav.Set(o.pick); g.beacon.Show(o.pick.stop, new Color(1, .7f, .1f, .95f), Zone(o.pick)); if (o.type.kind == OrderKind.Passenger) SpawnCustomer(o.pick); g.ui.Say(o.who + ": " + o.type.chat, 4.5f); if (!S.tutorialDone) g.ui.Toast("Follow the blue line, then stop in the circle.");
        }
        void SpawnCustomer(Place p) { Object.Destroy(customer); string id = new[] { "c_woman", "c_worker", "c_man" }[order.type.id == "groceries" ? 0 : R.Next(3)]; customer = Object.Instantiate(g.catalog.Get(id)); customer.name = id; var dir = p.stop - p.door; dir.y = 0; var pos = Vector3.Lerp(p.stop, p.door, .72f); if (Physics.Raycast(pos + Vector3.up * 3, Vector3.down, out var h, 8, Bike.GroundMask)) pos = h.point; customer.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir)); GameMain.Anim(customer, "idle"); }
        public float Zone(Place p) => Mathf.Max(6.2f, g.map.edges[p.edge].half * 2 + 1.8f);

        void Arrive(float dt)
        {
            if (order != null && !B.locked) { order.time -= dt; if (order.time < 0) order.lateSec += dt; if (order.time < 0 && !wasLate) { wasLate = true; g.ui.Toast("Past the promised time!", "bad"); } if (order.time > 0) wasLate = false; if (order.time < -Balance.GraceAfterDeadline) { Cancel(order.who + " cancelled the order because it took too long."); return; } }
            var goal = Goal; if (goal == null || B.locked || B.fallen || g.ui.Busy) return; if (!B.BackingUp && Flat(B.transform.position, goal.stop) < Zone(goal) && B.speed < 1.1f) zoneT += dt; else zoneT = 0; if (zoneT < .22f) return; zoneT = 0; if (detour != null) return; if (order.stage == Stage.ToPickup) Pickup(); else Drop();
        }
        void Pickup()
        {
            B.locked = true; var o = order; if (o.time < 0) { o.mistakes++; }
            if (o.type.kind == OrderKind.Food) { var all = new List<string>(o.type.items); for (int i = all.Count - 1; i > 0; i--) { int j = R.Next(i + 1); (all[i], all[j]) = (all[j], all[i]); } all = all.GetRange(0, 6); var want = all.GetRange(0, 2 + R.Next(2)); var show = new List<string>(all); for (int i = 5; i > 0; i--) { int j = R.Next(i + 1); (show[i], show[j]) = (show[j], show[i]); } g.ui.PickItems("Match the order " + o.who, want, show, 10, bad => { if (bad > 0) { o.mistakes++; g.ui.Toast("One of the items is wrong.", "bad"); } else g.sfx.Play("good", .4f); Depart(); }); }
            else if (o.type.kind == OrderKind.Package) g.ui.Wait("Package for " + o.who, "Strapping the package to the back seat.", 2.2f, Depart);
            else { var c = o.type.id == "chatty" ? Content.Talks[R.Next(Content.Talks.Length)] : Content.Chats[1 + R.Next(2)]; g.ui.ChatAsk(o.who, c.q, c.a, c.best, ok => { if (!ok) { o.mistakes++; g.ui.Toast(o.who + " is not very happy."); } Depart(); }); }
        }
        void Depart()
        {
            var o = order; o.stage = Stage.ToDropoff; float extra = 0; var r = g.map.Plan(g.map.PosOf(o.pick), g.map.PosOf(o.drop)); if (r.ok) extra = Mathf.Max(0, r.length - o.len2); o.limit = o.time = Dispatch.Deadline(o.len2 + extra, avg, o.type.time); wasLate = false; g.nav.Set(o.drop); g.beacon.Show(o.drop.stop, new Color(1, .33f, .2f, .95f), Zone(o.drop)); B.load = o.type.kind == OrderKind.Passenger ? o.type.heavy ? .19f : .13f : .04f;
            if (o.type.kind == OrderKind.Passenger) { var id = customer ? customer.name : "c_woman"; Object.Destroy(customer); customer = null; passenger = RiderRig.Attach(g.catalog.Get(id), B.visual, g.catalog.sitPose, B.seatBack, false); g.passenger = passenger; } else { bag = g.MakeBag(o.type.kind == OrderKind.Food); }
            B.locked = false; if (o.type.note != "") g.ui.Toast(o.type.note);
        }
        void Drop()
        {
            var o = order; B.locked = true; if (o.type.kind == OrderKind.Passenger) { Alight(); if (o.cash) { int paid = Cash.PaidFor(o.fare, R); if (paid > o.fare) { g.ui.Change(o.fare, paid, diff => { if (diff < 0) o.mistakes++; Pay(diff > 0 ? -diff : 0, diff); }); return; } } Pay(0, 0); }
            else { int b = o.noteBest; g.ui.ChatAsk("Note " + o.who, Content.DropNotes[b], Content.DropOptions, b, ok => { if (!ok) o.mistakes++; Pay(0, 0); }); }
        }
        void Alight() { if (!passenger) return; var id = passenger.name.Replace("(Clone)", ""); Object.Destroy(passenger.gameObject); passenger = null; g.passenger = null; var p = order.drop; Object.Destroy(customer); customer = Object.Instantiate(g.catalog.Get(id)); var pos = B.transform.position + (p.door - p.stop).normalized * 1.5f; if (Physics.Raycast(pos + Vector3.up * 3, Vector3.down, out var h, 8, Bike.GroundMask)) pos = h.point; var look = B.transform.position - pos; look.y = 0; customer.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look)); GameMain.Anim(customer, "talk"); var c = customer; customer = null; Object.Destroy(c, 25); props.Add(c); }
        void Pay(int loss, int diff)
        {
            var o = order; int stars = Rating.Stars(o.lateSec, o.cond, o.mistakes, o.violations), tip = stars >= 4 ? Balance.Round500(o.fare * o.type.tip * (stars == 5 ? .5f : .2f)) : 0, total = o.fare + tip + loss; st.done++; st.gross += total; st.tips += tip; if (stars == 5) st.five++; if (o.type.kind == OrderKind.Passenger) st.riders++; if (o.type.kind == OrderKind.Food && o.cond >= 90) st.perfectFood++; int xp = 6 + stars * 2; st.xp += xp; S.xp += xp; S.Rate(stars); S.totalOrders++; S.shiftEarned += total; S.shiftDone = st.done; S.tutorialDone = true;
            var L = new List<(string, int)> { ("Fare", o.fare) }; if (tip > 0) L.Add(("Tip", tip)); if (loss != 0) L.Add(("Gave too much change", loss)); string title = stars == 5 ? "A smooth ride!" : o.lateSec > 3 ? "Arrived, but late by " + Mathf.CeilToInt(o.lateSec) + " seconds" : o.cond < 70 ? (o.type.kind == OrderKind.Passenger ? o.who + " was a bit uncomfortable" : "The contents are a mess") : o.mistakes > 0 ? "Something went wrong earlier" : "Arrived at the destination";
            g.sfx.Play(stars >= 4 ? "coin" : "bad", .6f); g.ui.Receipt(stars, title, L, total, () => { Release(); offerIn = Rnd(2.5f, 5); }); Clean(); g.Save();
        }
        void Release() { B.locked = false; }
        void Clean() { order = null; g.nav.Clear(); g.beacon.gameObject.SetActive(false); B.load = 0; Object.Destroy(bag); if (customer) Object.Destroy(customer); if (passenger) { Object.Destroy(passenger.gameObject); passenger = null; g.passenger = null; } }
        void Cancel(string why) { st.failed++; S.Rate(1); g.ui.Toast(why, "bad"); g.sfx.Play("bad", .5f); Clean(); offerIn = 4; }

        // ---------- comfort & rules ----------
        public void Jolt(float amt, string why)
        {
            if (amt > 3) { g.sfx.Play("bump", Mathf.Clamp01(amt / 18)); g.rig.shake = Mathf.Max(g.rig.shake, amt / 16); } if (why == "Flat tire") { Flat(); return; } if (order == null || order.stage != Stage.ToDropoff) return; float k = amt * order.type.sens * .62f / (order.type.kind == OrderKind.Passenger ? B.info.comfort : 1); if (order.type.kind == OrderKind.Food && S.thermal) k *= .72f; order.cond = Mathf.Max(0, order.cond - k); if (k > 5 && time - askT > 3) { askT = time; g.ui.Say(order.type.kind == OrderKind.Passenger ? new[] { "Ouch! Slow down!", "Watch out for the potholes!", "My back..." }[R.Next(3)] : order.type.id == "soup" ? "Some of the soup spilled..." : "The cargo got shaken.", 2.2f); }
        }
        public void Crash(float v) { bool hard = v > 5.2f; g.sfx.Play("crash", Mathf.Clamp01(v / 8)); g.rig.shake = hard ? 1.6f : .7f; st.crashes++; S.engine = Mathf.Max(0, S.engine - (hard ? 7 : 2)); S.brakes = Mathf.Max(0, S.brakes - (hard ? 4 : 1)); if (order != null && order.stage == Stage.ToDropoff) { order.cond = Mathf.Max(0, order.cond - (hard ? 42 : 13) * Mathf.Lerp(1, order.type.sens, .4f)); if (hard) order.mistakes++; } if (hard) g.ui.Toast("You fell! Keep your distance and brake earlier.", "bad"); }
        public void NearMiss() { st.xp += 1; S.xp += 1; g.ui.Toast("Close call! +1 XP"); }
        void Violate(string w) { st.violations++; if (order != null) order.violations++; g.ui.Toast("Violation: " + w, "bad"); g.sfx.Play("bad", .45f); }
        void Rules(float dt)
        {
            var r = B.road; if (!r.ok || r.dist > 9) { lastEdge = -1; return; } var E = g.map.edges[r.edge]; int dir = B.roadDir, node = dir > 0 ? E.b : E.a; float toEnd = dir > 0 ? E.len - E.trimB - r.s : r.s - E.trimA; if (r.edge == lastEdge && lastToEnd > 0 && toEnd <= 0 && B.speed > 2 && g.map.nodes[node].signal && g.traffic.Light(node, r.edge, out _) == 0) Violate("ran a red light"); lastEdge = r.edge; lastToEnd = toEnd;
            wrongCd -= dt; bool wrong = E.kind != RoadKind.Alley && r.lat * dir < -.9f && r.dist < E.half && B.speed > 4 && toEnd > 8; wrongT = wrong ? wrongT + dt : 0; if (wrongT > 5 && wrongCd <= 0) { wrongT = 0; wrongCd = 18; Violate("rode against traffic"); }
            if (order != null && order.stage == Stage.ToDropoff) { if (Mathf.Abs(B.lean) > 34) { leanT += dt; if (leanT > .5f) { leanT = -1.2f; Jolt(4, "Lean"); } } else leanT = Mathf.Min(leanT, 0); if (order.type.slowKmh > 0 && B.Kmh > order.type.slowKmh + 4) { order.cond = Mathf.Max(0, order.cond - 2.4f * dt); if (time - askT > 6) { askT = time; g.ui.Say(order.who + ": Hey, too fast...", 2.4f); } } }
        }
        void Ride(float dt) { if (order == null || order.stage != Stage.ToDropoff || order.type.lines.Length == 0) return; order.talk -= dt; if (order.talk <= 0) { order.talk = Rnd(14, 20); g.ui.Say(order.type.lines[R.Next(order.type.lines.Length)]); } }
        public void HudOrder(Ui ui)
        {
            var o = order; if (o == null) { ui.OrderStrip(null, "", "", "", 0, 0, false); return; } ui.OrderStrip(Icon(o.type.kind), o.who, detour != null ? "Stop at: " + Ui.Short(detour.name) : (o.stage == Stage.ToPickup ? "Pick up at " : "Drop off at ") + Ui.Short((o.stage == Stage.ToPickup ? o.pick : o.drop).name), o.time >= 0 ? Ui.Clock(o.time) : "Late", o.time / o.limit, o.cond / 100, o.stage == Stage.ToDropoff);
        }

        // ---------- fuel, tires, water ----------
        Place Near(Func<Place, bool> f, float r) { foreach (var p in g.map.places) if (f(p) && Flat(p.stop, B.transform.position) < Mathf.Max(r, Zone(p))) return p; return null; }
        Place Closest(Func<Place, bool> f) { Place b = null; float d = 1e9f; foreach (var p in g.map.places) { if (!f(p) || Flat(p.stop, B.transform.position) > 420) continue; var r = g.map.Plan(B.road.ok ? B.road : g.map.Nearest(B.transform.position, 200), g.map.PosOf(p)); if (r.ok && r.length < d) { d = r.length; b = p; } } return b; }
        static bool Seller(Place p) => p.kind == PlaceKind.GasStation || p.bottle; static bool Shop(Place p) => p.kind == PlaceKind.Workshop;
        public void Detour(Place p) { if (p == null) return; detour = p; g.nav.Set(p); g.beacon.Show(p.stop, new Color(.25f, .75f, 1, .95f), Zone(p)); g.ui.Toast("Stop by " + p.name); }
        void BackToOrder() { detour = null; if (order == null) { g.nav.Clear(); g.beacon.gameObject.SetActive(false); return; } var p = Goal; g.nav.Set(p); g.beacon.Show(p.stop, order.stage == Stage.ToPickup ? new Color(1, .7f, .1f, .95f) : new Color(1, .33f, .2f, .95f), Zone(p)); }
        void Spend(int c) { if (!Economy.PayOrOwe(S, c)) { S.money = 0; } st.spent += c; S.shiftSpent = st.spent; g.sfx.Play("coin", .5f); }
        void ActionButton()
        {
            var ui = g.ui; if (B.locked || ui.Busy || B.fallen) { ui.Action(null, null); return; } bool slow = B.speed < 1.6f;
            if (B.StuckTime > 3) { ui.Action("Back to the road", g.Unstick); return; }
            if (B.stalled) { if (slow) ui.Action("Start the engine", Restart); else ui.Action(null, null); return; }
            if (B.flat && slow) { if (Near(Shop, 9) != null) { ui.Action("Repair tire  " + Ui.Rp(Balance.PatchShop), PatchShop); return; } if (S.patchKit) { ui.Action("Patch it yourself", PatchSelf); return; } }
            if (B.flat && (detour == null || !Shop(detour))) { ui.Action("Find tire repair", () => Detour(Closest(Shop))); return; }
            if (slow && S.fuel < 88) { var p = Near(Seller, 8); if (p != null) { ui.Action("Refuel", () => Refuel(p)); return; } }
            if (S.fuel < 20 && detour == null) { ui.Action("Find fuel", () => Detour(Closest(Seller))); return; } if (detour != null) { ui.Action("Cancel the stop", BackToOrder); return; } ui.Action(null, null);
        }
        void Refuel(Place p)
        {
            bool bottle = p.kind != PlaceKind.GasStation; B.locked = true; var o = new List<Opt>(); void Fill(float to, int cost) => g.ui.Wait(p.name, bottle ? "Pouring bottled fuel." : "Starting from zero.", 2.5f, () => { Spend(cost); S.fuel = Mathf.Max(S.fuel, to); fuelDialog = false; fuelWarn = 101; B.locked = false; if (detour != null) BackToOrder(); }); float last = 0; foreach (float to in new[] { Mathf.Min(100, S.fuel + 25), Mathf.Min(100, S.fuel + 50), 100f }) { float T = to; int c = Balance.RefuelCost(S.fuel, T, bottle); if (o.Count > 0 && (T - S.fuel < 27 || T < last + 4)) continue; last = T; if (c > S.money && o.Count > 0) continue; o.Add(new Opt((T >= 99.5f ? "Full" : "Up to " + Mathf.RoundToInt(T) + "%") + "  " + Ui.Rp(c), () => Fill(T, c), o.Count == 0 ? "" : "alt")); } o.Add(new Opt("Later", () => B.locked = false, "alt")); g.ui.Dialog(p.name, "Fuel is down to " + Mathf.RoundToInt(S.fuel) + "%. Cash in your wallet " + Ui.Rp(S.money) + ".", o.ToArray());
        }
        void Fuel()
        {
            foreach (var w in new[] { 20f, 8f }) if (S.fuel < w && fuelWarn > w) { fuelWarn = w; g.ui.Alert(w > 10 ? "Fuel is low" : "Almost out of fuel", "Look for a gas station or a stall with bottled fuel.", 3.5f); g.sfx.Play("bad", .4f); }
            if (S.fuel <= 0 && B.speed < .7f && !fuelDialog && !g.ui.Busy) { fuelDialog = true; B.locked = true; var p = Closest(Seller); var o = new List<Opt>(); o.Add(new Opt("Call a driver friend  " + Ui.Rp(Balance.FriendFuel), () => g.ui.Wait("Waiting for a friend", "Bang Jali arrives with a bottle of fuel.", 5, () => { Spend(Balance.FriendFuel); S.fuel = 15; fuelDialog = false; fuelWarn = 101; B.locked = false; }))); if (p != null) o.Add(new Opt("Push to " + p.name, () => { B.locked = false; B.pushing = true; Detour(p); }, "alt")); g.ui.Dialog("Out of fuel", "The engine died at the roadside. What now?", o.ToArray()); }
        }
        public void Flat() { B.flat = B.flatDone = true; g.sfx.Play("pop", .8f); g.ui.Alert("Flat tire!", S.patchKit ? "Stop at the side, then patch it yourself." : "Ride slowly to a tire repairer.", 4.5f); }
        void FixTire(bool shop) { B.flat = false; if (B.flatMeters > 150) { Spend(35000); g.ui.Toast("The rim got bent from riding on a flat: " + Ui.Rp(35000), "bad"); } S.tire = Mathf.Max(S.tire, shop ? 55 : 40); B.flatMeters = 0; B.locked = false; if (detour != null) BackToOrder(); g.ui.Toast("Tire fixed. Off we go!", "good"); }
        void PatchShop() { B.locked = true; g.ui.Wait("Tire repair", "The inner tube comes out, the leak is found, then patched.", 5, () => { Spend(Balance.PatchShop); FixTire(true); }); }
        void PatchSelf() { B.locked = true; g.ui.Needle("Patch it yourself", "Tap when the needle is in the green zone.", new[] { "Pry off the tire", "Apply the patch", "Pump it up" }, .24f, .75f, miss => { if (miss >= 4) { B.locked = false; g.ui.Toast("The patch came off. Try again.", "bad"); return; } Spend(Balance.PatchDiy); FixTire(false); }); }
        void Restart() { B.locked = true; g.ui.Needle("The motorbike stalled", "Dry the spark plug, then kick-start in the green zone.", new[] { "Wipe the spark plug", "Fit the spark plug", "Kick-start!" }, .26f, .7f, miss => { B.locked = false; if (miss >= 4) { g.sfx.Play("starter", .5f); g.ui.Toast("Still stalled. Try again."); return; } B.stalled = false; g.sfx.Play("starter", .6f); }); }
        void Water(float dt)
        {
            floodCd -= dt; float w = g.weather.WaterAt(B.transform.position); B.water = w; if (w > .1f && floodCd <= 0 && !B.stalled && B.speed > 1) { floodCd = 7; float p = w > .3f ? .7f : B.Kmh > 30 ? .45f : .15f; g.ui.Toast(w > .3f ? "The flood is deep!" : "Puddle, keep the gas low."); if (R.NextDouble() < p) { B.stalled = true; g.ui.Alert("The motorbike stalled", "Water got into the spark plug. Stop and start the engine again."); g.sfx.Play("starter", .5f); S.engine = Mathf.Max(0, S.engine - 3); } if (order != null && order.stage == Stage.ToDropoff) order.cond = Mathf.Max(0, order.cond - 5 * order.type.sens); }
        }
        public void Storm(StormStage s)
        {
            if (s == StormStage.Warning) g.ui.Alert("Storm coming", "The asphalt will be slippery. Brake earlier.", 5); else if (s == StormStage.Peak) { g.ui.Alert("Storm at the summit", "Watch out for crosswinds and puddles.", 4); if (order != null && order.stage == Stage.ToDropoff && order.type.kind == OrderKind.Passenger && !S.rainSuit) { order.cond -= 14; g.ui.Say(order.who + ": Do you have a raincoat? I'm soaked.", 4); } } else if (s == StormStage.Easing) g.ui.Toast("The rain is easing.", "good");
        }

        // ---------- incidents ----------
        void Incidents(float dt)
        {
            if (!stormDone && plan.storm && time >= plan.stormAt) { stormDone = true; g.weather.StartStorm(); }
            if (!bigDone && plan.big != Big.None && time >= plan.bigAt) { bigTry -= dt; if (bigTry <= 0) { bigTry = 1; if (Do(plan.big) || time > plan.bigAt + 70) bigDone = true; } }
            if (smallAt < plan.small.Count && time >= plan.small[smallAt].at) { var k = plan.small[smallAt]; if (DoSmall(k.kind) || time > k.at + 30) smallAt++; }
            for (int i = 0; i < policeCheck.Count; i++) if (!policeCheck[i].done) { float d = Flat(policeCheck[i].p, B.transform.position); if (d < 9) { policeCheck[i] = (policeCheck[i].p, true); if (B.Kmh > 28) { Violate("did not slow down at the checkpoint"); Spend(5000); g.ui.Say("Officer: The papers are fine, but that was fast. Rp5,000 fine.", 4); } else { g.ui.Say("Officer: Papers complete, helmet on. Go ahead, take care up there.", 4); st.xp += 3; S.xp += 3; } } }
        }
        public bool Do(Big b)
        {
            if (b == Big.FlatTire) { if (B.speed < 4 || B.flat || B.flatDone) return false; S.lastBig = b.ToString(); Flat(); return true; }
            if (!g.nav.has) return false; var at = g.nav.EdgeAhead(65, 190); if (at == null) return false; var (e, s) = at.Value; var d = g.map.Dir(e, s); var r = MapData.Right(d); var c = g.map.At(e, s); var E = g.map.edges[e]; S.lastBig = b.ToString(); float old = g.nav.route.eta;
            if (b == Big.FallenTree) { var t = Object.Instantiate(g.catalog.Get("n_rain_tree")); float h = Height(t); t.transform.localScale = Vector3.one * (E.half * 2 + 6) / h; t.transform.SetPositionAndRotation(c + r * (E.half + 2) + Vector3.up * .5f, Quaternion.LookRotation(d, -r + Vector3.up * .06f)); Add(t); Block(c + Vector3.up, d, E.half * 2 + 3, 2.4f, 1.6f); }
            else if (b == Big.Landslide) { var m = GameMain.Mound(g.mud, E.half + 3.4f, 1.9f, R.Next()); m.transform.SetPositionAndRotation(c + r * 1.2f - Vector3.up * .15f, Quaternion.LookRotation(d)); Add(m); for (int i = 0; i < 16; i++) { var k = Object.Instantiate(g.catalog.Get(i % 2 == 0 ? "p_rock_07" : "p_rock_09")); k.transform.SetPositionAndRotation(c + r * Rnd(-E.half, E.half) + d * Rnd(-4.5f, 4.5f) + Vector3.up * Rnd(.35f, 1.5f), UnityEngine.Random.rotation); k.transform.localScale *= Rnd(.7f, 1.8f); Add(k); } Block(c + Vector3.up * .7f, d, E.half * 2 + 4, 5, 1.8f); }
            if (b == Big.Accident)
            {
                g.traffic.obstacles.Add((e, s, true)); var p = g.map.Lane(e, s, 1, 1.5f); Car("v_mpv", p, Quaternion.LookRotation(d + r * .5f)); Car("v_underbone", p - d * 4.5f, Quaternion.LookRotation(r - d * .2f) * Quaternion.Euler(0, 0, 78), .25f); Person("c_police", g.map.Lane(e, s - 8, 1, -.1f), -d); Person("c_man", g.map.Lane(e, s + 4, 1, E.half + .6f), -d); foreach (float q in new[] { -9f, 7f }) Cone(g.map.Lane(e, s + q, 1, 1.7f), d); g.map.jam[e] = Mathf.Min(1, g.map.jam[e] + .5f);
                g.ui.Alert("Accident ahead", "One lane is closed. Pass slowly.", 4.5f); return true;
            }
            g.map.blocked.Add(e); g.traffic.obstacles.Add((e, s, false)); foreach (float q in new[] { -11f, 11f }) Cone(g.map.At(e, s + q), d); g.nav.Replan(); if (g.nav.route != null && g.nav.route.ok && order != null) { float add = Mathf.Max(0, g.nav.route.eta - old) * 1.45f + 6; order.time += add; order.limit += add; order.lateSec = Mathf.Max(0, order.lateSec - add); }
            g.ui.Alert(b == Big.Landslide ? "Landslide!" : "Fallen tree!", E.name + " is closed. Rerouting.", 5); g.sfx.Play("crash", .35f, .6f); return true;
        }
        bool DoSmall(Small k)
        {
            if (k == Small.WrongPin) { if (order == null || order.stage != Stage.ToPickup || g.nav.remain < 45 || detour != null) return false; foreach (var p in g.map.places) { float d = Flat(p.stop, order.pick.stop); if (p == order.pick || d < 35 || d > 130 || !Suits(p, order.type.kind, true) || order.type.kind == OrderKind.Food) continue; order.pick = p; g.nav.Set(p); g.beacon.Show(p.stop, new Color(1, .7f, .1f, .95f), Zone(p)); if (order.type.kind == OrderKind.Passenger) SpawnCustomer(p); order.time += 12; order.limit += 12; g.ui.Say(order.who + ": The pin is off. I'm at " + p.name + " ya.", 4.5f); return true; } return false; }
            if (k == Small.WaitingMinibus) { var a = g.traffic.Ahead("v_minibus", 14, 75); if (!a) return false; a.stop = 15; g.ui.Toast("A minibus is waiting for passengers ahead."); return true; }
            var at = g.nav.has ? g.nav.EdgeAhead(60, 170) : null; if (at == null) return false; var (e, s) = at.Value; var dd = g.map.Dir(e, s); if (g.map.edges[e].kind == RoadKind.Alley) return false; int way = Vector3.Dot(g.nav.route.pts[g.nav.route.pts.Count - 1] - B.transform.position, dd) > 0 ? 1 : -1;
            if (k == Small.Roadworks) { g.traffic.obstacles.Add((e, s, true)); for (int i = -1; i <= 1; i++) Cone(g.map.Lane(e, s + i * 3.4f, 1, 1.7f), i == 0 ? MapData.Right(dd) : dd); g.ui.Toast("Cable works ahead, one lane."); return true; }
            var q2 = g.map.Lane(e, s, way, g.map.edges[e].half - .2f); policeCheck.Add((g.map.At(e, s), false)); Person("c_police", q2, -dd * way); Person("c_police", g.map.Lane(e, s + 5 * way, way, g.map.edges[e].half + .5f), -dd * way); Cone(g.map.Lane(e, s - 7 * way, way, g.map.edges[e].half - .3f), dd); g.ui.Alert("Police checkpoint ahead", "Slow down to below 25 km/h.", 4.5f); return true;
        }
        static float Height(GameObject x) { float h = 1; foreach (var r in x.GetComponentsInChildren<Renderer>()) h = Mathf.Max(h, r.bounds.size.y); return h; }
        void Add(GameObject x) { props.Add(x); }
        void Car(string id, Vector3 p, Quaternion q, float up = .04f) { var x = Object.Instantiate(g.catalog.Get(id)); x.transform.SetPositionAndRotation(p + Vector3.up * up, q); x.layer = 10; var b = x.AddComponent<BoxCollider>(); b.size = id == "v_mpv" ? new Vector3(1.7f, 1.6f, 4.3f) : new Vector3(.7f, 1, 1.8f); b.center = Vector3.up * .8f; Add(x); }
        void Cone(Vector3 p, Vector3 d) { var x = Object.Instantiate(g.catalog.Get("p_concrete_road_barrier_02")); foreach (var t in x.GetComponentsInChildren<Transform>()) t.gameObject.layer = 10; x.transform.SetPositionAndRotation(p + Vector3.up * .02f, Quaternion.LookRotation(d)); Add(x); }
        void Person(string id, Vector3 p, Vector3 look) { var x = Object.Instantiate(g.catalog.Get(id)); look.y = 0; if (Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 8, Bike.GroundMask)) p = h.point; x.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look)); x.layer = 10; var c = x.AddComponent<CapsuleCollider>(); c.height = 1.7f; c.radius = .22f; c.center = Vector3.up * .85f; GameMain.Anim(x, "talk"); Add(x); }
        void Block(Vector3 c, Vector3 d, float w, float t, float h) { var x = new GameObject("Barrier") { layer = 10 }; x.transform.SetPositionAndRotation(c, Quaternion.LookRotation(d)); x.AddComponent<BoxCollider>().size = new Vector3(w, h, t); Add(x); }
        public void Finish() { ended = true; Clean(); foreach (var p in props) Object.Destroy(p); props.Clear(); g.map.blocked.Clear(); g.ui.ClearOver(); B.locked = false; }
    }
}
