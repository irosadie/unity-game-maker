using System;
using System.Collections.Generic;
using System.Globalization;
using Example.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Game
{
    /// <summary>24x24 line icons. Commands: M x y, L x y, C (bezier, 6 numbers), O cx cy r, Z.</summary>
    public class Ico : VisualElement
    {
        static readonly Dictionary<string, string> P = new Dictionary<string, string>
        {
            {"motorbike","O 5.5 17 3 O 18.5 17 3 M 5.5 17 L 10 12 L 15 12 L 18.5 17 M 15 12 L 13.5 6 L 16.5 6 M 4 10.5 L 9.5 10.5 L 11 12"},{"food","M 4 11 L 20 11 C 20 16 17 19 12 19 C 7 19 4 16 4 11 Z M 9 7.5 C 8 6 10 5.5 9 4 M 14 7.5 C 13 6 15 5.5 14 4"},{"box","M 4 8 L 12 4 L 20 8 L 20 16.5 L 12 20.5 L 4 16.5 Z M 4 8 L 12 12 L 20 8 M 12 12 L 12 20.5"},
            {"fuel","M 5 20 L 5 5 L 13 5 L 13 20 M 3.5 20 L 14.5 20 M 5 11 L 13 11 M 13 13 L 16 13 L 16 17 C 16 19 19.5 19 19.5 17 L 19.5 9.5 L 16.5 6.5"},{"wrench","M 14.5 7 C 14.5 4.5 17 3 19 3.8 L 16.8 6 L 18 7.2 L 20.2 5 C 21 7 19.5 9.5 17 9.5 L 8 18.8 C 6.5 20.2 4 18 5.3 16.3 Z"},{"star","M 12 3.5 L 14.6 9 L 20.5 9.7 L 16.1 13.8 L 17.3 19.8 L 12 16.8 L 6.7 19.8 L 7.9 13.8 L 3.5 9.7 L 9.4 9 Z"},
            {"drone","O 5 6 2.6 O 19 6 2.6 O 5 18 2.6 O 19 18 2.6 M 7 8 L 10 10.5 M 17 8 L 14 10.5 M 7 16 L 10 13.5 M 17 16 L 14 13.5 M 10 10.5 L 14 10.5 L 14 13.5 L 10 13.5 Z"},{"eye","M 2.5 12 C 6 5.5 18 5.5 21.5 12 C 18 18.5 6 18.5 2.5 12 Z O 12 12 3"},{"horn","M 4 10 L 4 14 L 8 14 L 14 18 L 14 6 L 8 10 Z M 17 9.5 C 18.4 11 18.4 13 17 14.5 M 19.2 7 C 22 10 22 14 19.2 17"},
            {"pause","M 8.5 5.5 L 8.5 18.5 M 15.5 5.5 L 15.5 18.5"},{"left","M 14.5 5 L 7.5 12 L 14.5 19"},{"right","M 9.5 5 L 16.5 12 L 9.5 19"},{"tleft","M 18 20 L 18 13 C 18 10 16 9 14 9 L 5 9 M 9 4.5 L 4.5 9 L 9 13.5"},{"tright","M 6 20 L 6 13 C 6 10 8 9 10 9 L 19 9 M 15 4.5 L 19.5 9 L 15 13.5"},{"tup","M 12 20.5 L 12 4 M 6.5 9.5 L 12 4 L 17.5 9.5"},{"uturn","M 17 20 L 17 10 C 17 3.5 7 3.5 7 10 L 7 16 M 3 12 L 7 16.5 L 11 12"},{"pin","M 12 21 C 5 14 5 11 5 10 C 5 1 19 1 19 10 C 19 11 19 14 12 21 Z O 12 10 2.6"},
            {"warn","M 12 4 L 21 19.5 L 3 19.5 Z M 12 10 L 12 14 M 12 16.8 L 12 17"},{"rain","M 7 14 C 2 14 2.5 8 7 8 C 8 3.5 16 3.5 17 8 C 21.5 8 22 14 17 14 Z M 8 17 L 7 20 M 12.5 17 L 11.5 20 M 17 17 L 16 20"},{"gear","O 12 12 3.2 O 12 12 7 M 12 2.5 L 12 5 M 12 19 L 12 21.5 M 2.5 12 L 5 12 M 19 12 L 21.5 12 M 5.3 5.3 L 7 7 M 17 17 L 18.7 18.7 M 18.7 5.3 L 17 7 M 7 17 L 5.3 18.7"},{"tire","O 12 12 8.5 O 12 12 4"},{"check","M 5 12.5 L 10 17.5 L 19.5 7"},{"phone","M 7.5 3 L 16.5 3 L 16.5 21 L 7.5 21 Z M 11 18 L 13 18"},{"heart","M 12 20 C 2 13 3 5 8 5 C 10 5 11.4 6.4 12 7.6 C 12.6 6.4 14 5 16 5 C 21 5 22 13 12 20 Z"},
        };
        string n; Color c; float w; bool fill; public Ico(string name, float size, Color col, float width = 2, bool filled = false) { n = name; c = col; w = width; fill = filled; style.width = style.height = size; style.flexShrink = 0; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        public void Set(string name) { if (n == name) return; n = name; MarkDirtyRepaint(); } public void Tint(Color col) { if (c == col) return; c = col; MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext m)
        {
            var g = m.painter2D; float k = contentRect.width / 24; g.strokeColor = c; g.fillColor = c; g.lineWidth = w * k; g.lineCap = LineCap.Round; g.lineJoin = LineJoin.Round; if (!P.TryGetValue(n, out var d)) return; var t = d.Split(' '); int i = 0; float F() => float.Parse(t[i++], CultureInfo.InvariantCulture) * k; g.BeginPath();
            while (i < t.Length) { switch (t[i++]) { case "M": g.MoveTo(new Vector2(F(), F())); break; case "L": g.LineTo(new Vector2(F(), F())); break; case "C": g.BezierCurveTo(new Vector2(F(), F()), new Vector2(F(), F()), new Vector2(F(), F())); break; case "Z": g.ClosePath(); break; case "O": { float x = F(), y = F(), r = F(); g.MoveTo(new Vector2(x + r, y)); g.Arc(new Vector2(x, y), r, 0, 360); break; } } }
            if (fill) g.Fill(); g.Stroke();
        }
    }

    public class Opt { public string text, cls = ""; public Action act; public Opt(string t, Action a, string c = "") { text = t; act = a; cls = c; } }

    /// <summary>The whole UI. Built from code so a single style source (Example.uss) applies everywhere.</summary>
    public partial class Ui : MonoBehaviour
    {
        public static readonly Color Ink = new Color32(19, 34, 48, 255), Paper = new Color32(251, 246, 234, 255), Amber = new Color32(255, 178, 26, 255), Coral = new Color32(232, 73, 43, 255), Teal = new Color32(15, 125, 120, 255), Grey = new Color32(75, 91, 104, 255);
        static readonly CultureInfo ID = CultureInfo.GetCultureInfo("id-ID"); public static string Rp(int v) => (v < 0 ? "-Rp" : "Rp") + Mathf.Abs(v).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
        public static string Dist(float m) { m *= Balance.Scale; return m >= 950 ? (m / 1000).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " km" : Mathf.Max(10, Mathf.Round(m / 10) * 10) + " m"; }
        public static string Clock(float s) { int t = Mathf.Max(0, Mathf.CeilToInt(s)); return t / 60 + ":" + (t % 60).ToString("00"); }
        FontDefinition fMed, fBold, fX, fDisp; public VisualElement root, hud, screen, dialogs, over; public Sfx sfx; public GameMain game; Rect safe = new Rect(-1, 0, 0, 0); public Action bot; Action<float> tick; VisualElement safeBox;
        UIDocument doc;

        public void Setup(PanelSettings panel, StyleSheet css, Font[] f)
        {
            fMed = FontDefinition.FromFont(f[0]); fBold = FontDefinition.FromFont(f[1]); fX = FontDefinition.FromFont(f[2]); fDisp = FontDefinition.FromFont(f[3]); doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = panel; root = doc.rootVisualElement; root.styleSheets.Add(css); root.AddToClassList("root"); root.style.unityFontDefinition = fBold; root.pickingMode = PickingMode.Ignore;
            safeBox = Layer(root); hud = Layer(safeBox); over = Layer(safeBox); screen = Layer(root); dialogs = Layer(root); BuildHud();
        }
        static VisualElement Layer(VisualElement p) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.AddToClassList("fill"); p.Add(e); return e; }
        public static VisualElement Box(string cls, params VisualElement[] ch) { var e = new VisualElement(); foreach (var c in cls.Split(' ')) if (c != "") e.AddToClassList(c); foreach (var c in ch) if (c != null) e.Add(c); return e; }
        public Label Txt(string t, string cls = "", int f = 1) { var l = new Label(t); foreach (var c in cls.Split(' ')) if (c != "") l.AddToClassList(c); if (f != 1) l.style.unityFontDefinition = f == 0 ? fMed : f == 2 ? fX : fDisp; l.pickingMode = PickingMode.Ignore; return l; }
        public Button Btn(string t, Action a, string cls = "", string snd = "tap") { var b = new Button { text = t }; b.RemoveFromClassList("unity-button"); b.AddToClassList("btn"); foreach (var c in cls.Split(' ')) if (c != "") b.AddToClassList(c); b.style.unityFontDefinition = fX; b.clicked += () => { sfx?.Play(snd, .5f); a?.Invoke(); }; return b; }
        Button Raw(string t, Action a, string cls) { var b = new Button { text = t }; b.RemoveFromClassList("unity-button"); foreach (var c in cls.Split(' ')) b.AddToClassList(c); b.clicked += () => { sfx?.Play("tap", .5f); a?.Invoke(); }; return b; }
        public static VisualElement Bar(float v, Color c, string cls = "") { var f = Box("bar-fill"); f.style.width = Length.Percent(Mathf.Clamp01(v) * 100); f.style.backgroundColor = c; return Box("bar " + cls, f); }
        static void SetBar(VisualElement bar, float v, Color c) { var f = bar[0]; f.style.width = Length.Percent(Mathf.Clamp01(v) * 100); f.style.backgroundColor = c; }
        static void Show(VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }
        public static Color Health(float v) => v < 25 ? Coral : v < 45 ? Amber : Teal;

        // ---------- HUD ----------
        VisualElement mapBox, mapMove, mapInner, routeLayer, mapRing, me, goalDot, order, turnBox, topRight, pad, knob, speedBox, gasV, brakeV, hornV, reverseV, fuelBar, orderTime, orderCond, toasts, bubble, alertBox, offerBox; Label turnDist, turnStreet, oTitle, oSub, oInfo, money, clock, speed, bubbleT, alertT, alertS, viewL; Ico turnIco, orderIco, viewIco; Button act; Action actFn; float bubbleTime, alertTime, offerTime, offerMax; VisualElement offerBar; Action offerNo; const float MapPx = 620;
        void BuildHud()
        {
            mapBox = Box("hud-map"); mapMove = new VisualElement(); mapMove.style.position = Position.Absolute; mapMove.style.left = 69; mapMove.style.top = 69; mapMove.style.width = mapMove.style.height = 0; mapBox.Add(mapMove); mapInner = new VisualElement(); mapInner.style.position = Position.Absolute; mapInner.style.width = mapInner.style.height = MapPx; mapMove.Add(mapInner); routeLayer = new VisualElement(); routeLayer.AddToClassList("fill"); routeLayer.generateVisualContent += DrawRoute; mapInner.Add(routeLayer);
            goalDot = new VisualElement(); goalDot.style.position = Position.Absolute; goalDot.style.width = goalDot.style.height = 16; goalDot.style.left = goalDot.style.top = 61; Round(goalDot, 8, Coral); goalDot.style.borderTopWidth = goalDot.style.borderBottomWidth = goalDot.style.borderLeftWidth = goalDot.style.borderRightWidth = 3; goalDot.style.borderTopColor = goalDot.style.borderBottomColor = goalDot.style.borderLeftColor = goalDot.style.borderRightColor = Paper; mapBox.Add(goalDot);
            me = new VisualElement(); me.style.position = Position.Absolute; me.style.left = me.style.top = 57; me.style.width = me.style.height = 24; me.generateVisualContent += m => { var g = m.painter2D; g.fillColor = Amber; g.strokeColor = Ink; g.lineWidth = 2; g.lineJoin = LineJoin.Round; g.BeginPath(); g.MoveTo(new Vector2(12, 1)); g.LineTo(new Vector2(21, 21)); g.LineTo(new Vector2(12, 16)); g.LineTo(new Vector2(3, 21)); g.ClosePath(); g.Fill(); g.Stroke(); }; mapBox.Add(me); mapRing = Box("hud-ring"); hud.Add(mapBox); hud.Add(mapRing);
            turnIco = new Ico("tup", 36, Amber, 2.6f); turnDist = Txt("", "turn-dist", 3); turnStreet = Txt("", "turn-street"); turnBox = Box("turn", Box("plate", turnIco, turnDist, turnStreet)); hud.Add(turnBox);
            orderIco = new Ico("motorbike", 24, Amber); oTitle = Txt("", "order-title", 2); oSub = Txt("", "order-sub"); oInfo = Txt("", "", 2); orderTime = Bar(1, Amber); orderCond = Bar(1, Teal); var tr = Box("row between", Box("row grow", orderIco, oTitle), oInfo); oTitle.style.marginLeft = 7; oTitle.style.maxWidth = 118; order = Box("order plate", tr, oSub, orderTime, orderCond); hud.Add(order);
            money = Txt("Rp0", "money", 3); clock = Txt("", "clock"); viewIco = new Ico("drone", 28, Paper); viewL = Txt("Drone", ""); viewL.style.marginLeft = 8; var vb = Raw("", () => game.ToggleView(), "viewbtn"); vb.Add(viewIco); vb.Add(viewL); var pb = Raw("", () => game.Pause(), "round"); pb.Add(new Ico("pause", 28, Paper, 2.6f)); topRight = Box("top-right", Box("plate", money, clock), vb, pb); hud.Add(topRight);
            speed = Txt("0", "speed-num", 3); fuelBar = Bar(1, Paper); speedBox = Box("speed", speed, Txt("km/h", "speed-unit"), Box("row fuel", new Ico("fuel", 20, Paper), fuelBar)); hud.Add(speedBox);
            pad = Box("pad", new Ico("left", 34, Paper, 2.6f), new Ico("right", 34, Paper, 2.6f)); knob = Box("knob"); pad.Add(knob); gasV = Box("pedal gas", Txt("GAS", "", 2)); brakeV = Box("pedal", Txt("BRAKE", "", 2)); hornV = Box("pedal small", new Ico("horn", 32, Paper)); hud.Add(pad); hud.Add(gasV); hud.Add(brakeV); hud.Add(hornV);
            reverseV = Box("pedal reverse", Txt("REVERSE", "", 2)); hud.Add(reverseV); Pass(reverseV);
            act = Raw("", () => actFn?.Invoke(), "act"); act.style.unityFontDefinition = fX; hud.Add(act); foreach (var e in new[] { speedBox, turnBox, pad, gasV, brakeV, hornV, order, mapBox, mapRing }) Pass(e);
            toasts = Box("toasts"); bubbleT = Txt("", "", 0); bubble = Box("bubble", bubbleT); alertT = Txt("", "alert-title", 3); alertS = Txt("", "alert-sub"); var ai = Box("alert-in", new Ico("warn", 36, Paper, 2.4f), Box("", alertT, alertS)); ai[1].style.marginLeft = 12; alertBox = Box("alert", ai); over.Add(alertBox); over.Add(bubble); over.Add(toasts); Pass(toasts); Pass(bubble); Pass(alertBox); Show(bubble, false); Show(alertBox, false); Show(act, false); HudOn(false);
        }
        static void Pass(VisualElement e) { e.pickingMode = PickingMode.Ignore; foreach (var c in e.Children()) Pass(c); }
        static void Round(VisualElement e, float r, Color c) { e.style.backgroundColor = c; e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        public void HudOn(bool on) { Show(hud, on); Show(over, on); }
        public void SetView(View v) { viewIco.Set(v == View.Drone ? "eye" : "drone"); viewL.text = v == View.Drone ? "Rider view" : "Drone"; speedBox.EnableInClassList("side-left", v == View.Eye); speedBox.EnableInClassList("lefty", game.save.leftHanded); PlaceOffer(); }
        public static string Short(string n) { int i = n.IndexOf(','); return i < 0 ? n : n.Substring(0, i); }

        void DrawRoute(MeshGenerationContext m)
        {
            var n = game.nav; if (n == null || n.lane.Count < 2) return; var g = m.painter2D; for (int k = 0; k < 2; k++) { g.strokeColor = k == 0 ? new Color(.05f, .2f, .42f) : new Color(.2f, .62f, 1); g.lineWidth = k == 0 ? 9 : 5.5f; g.lineCap = LineCap.Round; g.lineJoin = LineJoin.Round; g.BeginPath(); for (int i = 0; i < n.lane.Count; i += i + 4 < n.lane.Count || i == n.lane.Count - 1 ? 3 : 1) { var q = ToMap(n.lane[i]); if (i == 0) g.MoveTo(q); else g.LineTo(q); } g.Stroke(); }
        }
        Vector2 ToMap(Vector3 p) { float e = game.map.extent; return new Vector2((p.x + e) / (2 * e) * MapPx, (1 - (p.z + e) / (2 * e)) * MapPx); }
        public void RouteDirty() => routeLayer?.MarkDirtyRepaint();
        /// <summary>Draws the map to a texture once; the HUD only has to pan and rotate it.</summary>
        public void BakeMap(MapData map)
        {
            const int W = 1024; float e = map.extent; var px = new Color32[W * W]; var bg = new Color32(174, 190, 158, 255); for (int i = 0; i < px.Length; i++) px[i] = bg; void Blob(Vector3 p, float r, Color32 c) { float u = (p.x + e) / (2 * e) * W, v = (p.z + e) / (2 * e) * W, rr = r / (2 * e) * W; int R = Mathf.CeilToInt(rr); for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) if (x * x + y * y <= rr * rr) { int X = (int)u + x, Y = (int)v + y; if (X >= 0 && Y >= 0 && X < W && Y < W) px[Y * W + X] = c; } }
            foreach (var pl in map.places) Blob(pl.door + (pl.door - pl.stop) * 1.6f, 6, new Color32(216, 206, 184, 255)); for (int k = 0; k < 2; k++) foreach (var E in map.edges) { float w = (E.kind == RoadKind.Alley ? 3.2f : E.kind == RoadKind.Local ? 5.4f : 7.4f) + (k == 0 ? 1.6f : 0); Color32 c = k == 0 ? new Color32(120, 128, 118, 255) : E.kind == RoadKind.Main ? new Color32(255, 226, 158, 255) : new Color32(252, 250, 244, 255); foreach (var p in E.p) Blob(p, w, c); }
            foreach (var pl in map.places) if (pl.kind == PlaceKind.GasStation || pl.kind == PlaceKind.Workshop) { Blob(pl.door, 9, new Color32(255, 255, 255, 255)); Blob(pl.door, 7, pl.kind == PlaceKind.GasStation ? new Color32(215, 60, 40, 255) : new Color32(20, 40, 60, 255)); }
            var t = new Texture2D(W, W, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(false, true); mapInner.style.backgroundImage = t; mapInner.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
        }

        void Layout()
        {
            var s = Screen.safeArea; if (s.width < 10) s = new Rect(0, 0, Screen.width, Screen.height); if (s == safe && lastW == Screen.width) return; safe = s; lastW = Screen.width; float k = Controls.Scale, l = s.xMin * k, r = (Screen.width - s.xMax) * k; screen.style.paddingLeft = l; screen.style.paddingRight = r; mapBox.style.left = l + 18; mapBox.style.top = 16; mapRing.style.left = l + 14; mapRing.style.top = 12; order.style.left = l + 172; topRight.style.right = r + 14; sideInset = r; game.input.Layout(s); Place();
            PlaceOffer();
        }
        float lastW, sideInset; public void Relayout() { safe = new Rect(-1, 0, 0, 0); }
        void Place() { var c = game.input; Put(pad, c.padC, 108, 44); Put(gasV, c.gasC, 62, 62); Put(brakeV, c.brakeC, 62, 62); Put(hornV, c.hornC, 34, 34); Put(reverseV, c.reverseC, Controls.ReverseR, Controls.ReverseR); Show(gasV, c.manual); PlaceAction(); }
        void PlaceAction(float offerRoom = 0)
        {
            var c = game.input;
            bool besideOffer = offerRoom > 28;
            float left = besideOffer ? safe.xMin * Controls.Scale + 16 : c.brakeC.x - 62;
            float right = besideOffer ? sideInset + 16 : Controls.Width - c.brakeC.x - (c.manual ? 210 : 62);
            act.style.bottom = 192;
            act.style.left = c.left ? left : StyleKeyword.Auto;
            act.style.right = c.left ? StyleKeyword.Auto : right;
            act.style.maxWidth = besideOffer ? offerRoom - 28 : StyleKeyword.Null;
            act.EnableInClassList("beside-offer", besideOffer);
        }
        static void Put(VisualElement e, Vector2 c, float hw, float hh) { e.style.left = c.x - hw; e.style.top = c.y - hh; }
        /// <summary>True when this point hits a button, so the touch is not taken as steering or camera.</summary>
        public bool Hits(Vector2 p) { if (dialogs.childCount > 0) return true; var e = root.panel?.Pick(p); return e != null && e != root; }

        public void Tick(float dt)
        {
            Layout(); tick?.Invoke(dt); if (bubbleTime > 0 && (bubbleTime -= dt) <= 0) Show(bubble, false); if (alertTime > 0 && (alertTime -= dt) <= 0) Show(alertBox, false);
            float tt = alertTime > 0 ? 156 : 84; if (toasts.style.top != tt) toasts.style.top = tt;
            if (offerBox != null) { offerTime -= dt; offerBar[0].style.width = Length.Percent(Mathf.Clamp01(offerTime / offerMax) * 100); if (offerTime <= 0) { var n = offerNo; CloseOffer(); n?.Invoke(); } }
        }
        string cSpeed, cClock, cMoney, cTurn;
        static void Text(Label l, ref string cache, string v) { if (cache == v) return; cache = v; l.text = v; }
        public void Hud(Bike b, Nav n, Shift s, CameraRig rig)
        {
            Text(speed, ref cSpeed, Mathf.RoundToInt(b.Kmh).ToString()); float f = b.save.fuel / 100; SetBar(fuelBar, f, f < .1f && Time.time % .6f < .3f ? Coral : f < .22f ? Amber : Paper); Text(clock, ref cClock, s.TimeLeft > 0 ? "Order until " + Clock(s.TimeLeft) : "Finish this order"); Text(money, ref cMoney, Rp(b.save.shiftEarned));
            knob.style.left = 70 + game.input.padX * 66; gasV.EnableInClassList("on", game.input.gas > .2f); brakeV.EnableInClassList("on", b.brake > .2f); hornV.EnableInClassList("on", game.input.horn);
            reverseV.EnableInClassList("on", b.reverse);
            // the map follows the motorbike's heading
            var m = ToMap(b.transform.position); const float Z = 1.55f; float head = b.yaw * Mathf.Rad2Deg; mapInner.style.transformOrigin = new TransformOrigin(m.x, m.y, 0); mapInner.style.translate = new Translate(-m.x, -m.y, 0); mapInner.style.rotate = new Rotate(-head); mapInner.style.scale = new Scale(new Vector2(Z, Z));
            Show(goalDot, n.has); Show(turnBox, n.has); if (n.has) { var d = n.GoalPoint - b.transform.position; float px = MapPx / (2 * game.map.extent) * Z; var q = Quaternion.Euler(0, -head, 0) * new Vector3(d.x, 0, d.z) * px; var v = new Vector2(q.x, -q.z); if (v.magnitude > 60) v = v.normalized * 60; goalDot.style.translate = new Translate(v.x, v.y, 0); turnIco.Set(n.uturn ? "uturn" : n.turn == 0 ? "pin" : n.turn == 1 ? "tright" : n.turn == -1 ? "tleft" : "tup"); string td = n.uturn ? "Make a U-turn" : Dist(n.turn == 0 ? n.remain : n.turnDist), st = n.uturn ? "" : n.turn == 0 ? Short(n.target?.name ?? "") : n.street; if (cTurn != td + st) { cTurn = td + st; turnDist.text = td; turnStreet.text = st; } }
            s.HudOrder(this);
        }
        string oc; public void OrderStrip(string icon, string title, string sub, string info, float time, float cond, bool showCond) { Show(order, icon != null); if (icon == null) return; var k = icon + title + sub + info; if (k != oc) { oc = k; orderIco.Set(icon); oTitle.text = title; oSub.text = sub; oInfo.text = info; } SetBar(orderTime, time, time < .2f ? Coral : Amber); Show(orderCond, showCond); SetBar(orderCond, cond, cond < .4f ? Coral : cond < .7f ? Amber : new Color(.45f, .82f, .72f)); }
        string actKey = ""; public string ActKey => actKey; public void ActInvoke() => actFn?.Invoke();
        public void Action(string text, Action fn) { actFn = fn; if (actKey == (text ?? "")) return; actKey = text ?? ""; act.text = actKey; Show(act, text != null); }

        public void Toast(string t, string cls = "") { while (toasts.childCount > 1) toasts.RemoveAt(0); var l = Txt(t, "toast enter " + cls); toasts.Add(l); l.schedule.Execute(() => l.RemoveFromClassList("enter")).StartingIn(20); l.schedule.Execute(() => l.AddToClassList("enter")).StartingIn(2600); l.schedule.Execute(() => l.RemoveFromHierarchy()).StartingIn(2900); }
        public void Say(string t, float sec = 3.4f) { bubbleT.text = t; bubbleTime = sec; Show(bubble, true); }
        public void Alert(string t, string s, float sec = 4) { alertT.text = t; alertS.text = s; alertTime = sec; Show(alertBox, true); }
        public void ClearOver() { bubbleTime = alertTime = 0; Show(bubble, false); Show(alertBox, false); toasts.Clear(); CloseOffer(); Action(null, null); }

        // ---------- offers ----------
        public bool Offering => offerBox != null;
        public void Offer(string icon, string kind, string tag, bool warn, int fare, string l1, string l2, string pay, float sec, Action yes, Action no)
        {
            CloseOffer();
            offerMax = offerTime = sec;
            offerNo = no;
            offerBar = Bar(1, Coral, "light");

            var title = Box("row offer-kind", new Ico(icon, 30, Ink), Txt(kind, "offer-title", 2));
            var header = Box("row between offer-header", title, Txt(Rp(fare), "offer-price", 3));
            var badge = string.IsNullOrEmpty(tag) || tag == kind ? null : Txt(tag, warn ? "tag warn wrap" : "tag wrap");
            var route = Box("row offer-route", new Ico("pin", 20, Grey), Txt(l1 + "  ·  " + l2, "offer-line dim grow wrap"));
            var reject = Btn("Decline", () => { CloseOffer(); no(); }, "alt");
            var accept = Btn("Accept", () => { CloseOffer(); yes(); }, "accept", "coin");
            offerBox = Box("offer enter", header, badge, route, Txt(pay, "offer-line dim wrap"),
                offerBar, Box("row gap offer-actions", reject, accept));
            over.Add(offerBox);
            PlaceOffer();
            var card = offerBox;
            card.schedule.Execute(() => card.RemoveFromClassList("enter")).StartingIn(20);
            bot = () => { CloseOffer(); yes(); };
        }

        void PlaceOffer()
        {
            if (offerBox == null || safe.width <= 0) return;

            // Leave room for the steering, horn, and pedals on both sides of the card.
            var c = game.input;
            float safeLeft = safe.xMin * Controls.Scale;
            float safeRight = safe.xMax * Controls.Scale;
            float left = c.left ? c.hornC.x + 46 : c.padC.x + 120;
            float right = c.left ? c.padC.x - 120 : c.hornC.x - 46;
            float bottom = 102;
            if (right - left < 340)
            {
                // On narrow screens, raise the card above the pedals and leave the Reverse button uncovered.
                left = c.left ? c.reverseC.x + Controls.ReverseR + 12 : safeLeft + 16;
                right = c.left ? safeRight - 16 : c.reverseC.x - Controls.ReverseR - 12;
                bottom = 170;
                if (right - left < 260)
                {
                    left = safeLeft + 16;
                    right = safeRight - 16;
                }
            }

            float width = Mathf.Min(game.rig.view == View.Eye ? 430 : 520, right - left);
            float x = Mathf.Clamp((Controls.Width - width) * .5f, left, right - width);
            offerBox.style.width = width;
            offerBox.style.left = x;
            offerBox.style.bottom = bottom + safe.yMin * Controls.Scale;
            PlaceAction(c.left ? x - safeLeft : safeRight - x - width);
        }

        public void CloseOffer()
        {
            if (offerBox == null) return;
            offerBox.RemoveFromHierarchy();
            offerBox = null;
            PlaceAction();
        }

        // ---------- dialogs & minigame ----------
        public bool Busy => dialogs.childCount > 0;
        VisualElement Card() { dialogs.Clear(); tick = null; var c = Box("card"); var sh = Box("fill shade", c); dialogs.Add(sh); return c; }
        public void Close() { dialogs.Clear(); tick = null; bot = null; }
        public void Dialog(string title, string body, params Opt[] o)
        {
            var c = Card(); if (title != "") c.Add(Txt(title, "h2", 2)); if (!string.IsNullOrEmpty(body)) c.Add(Txt(body, "p", 0)); foreach (var x in o) { var b = Btn(x.text, () => { Close(); x.act?.Invoke(); }, x.cls); if (x != o[0]) b.AddToClassList("gap"); c.Add(b); } bot = () => { Close(); o[0].act?.Invoke(); };
        }
        public void ChatAsk(string who, string q, string[] a, int best, Action<bool> done)
        {
            var c = Card(); c.Add(Txt(who, "h2", 2)); c.Add(Txt(q, "chat", 0)); for (int i = 0; i < a.Length; i++) { int k = i; var b = Btn(a[i], () => { Close(); done(k == best); }, "alt left"); if (i > 0) b.AddToClassList("gap"); b.style.whiteSpace = WhiteSpace.Normal; c.Add(b); } bot = () => { Close(); done(true); };
        }
        public void PickItems(string title, List<string> want, List<string> all, float limit, Action<int> done)
        {
            var c = Card(); c.Add(Txt(title, "h2", 2)); c.Add(Txt("Order: " + string.Join(", ", want), "chat", 0)); var cell = new HashSet<string>(); var g = Box("row"); g.style.flexWrap = Wrap.Wrap; g.style.justifyContent = Justify.SpaceBetween; bool end = false; Button ok = null; void Finish() { if (end) return; end = true; int bad = 0; foreach (var w in want) if (!cell.Contains(w)) bad++; foreach (var s in cell) if (!want.Contains(s)) bad++; Close(); done(bad); }
            foreach (var n in all) { Button b = null; b = Raw(n, () => { if (!cell.Remove(n)) cell.Add(n); b.EnableInClassList("cell", cell.Contains(n)); ok.EnableInClassList("off", cell.Count != want.Count); }, "item"); g.Add(b); } var bar = Bar(1, Coral, "light"); ok = Btn("Take the order", () => { if (cell.Count == want.Count) Finish(); }, "off"); ok.AddToClassList("gap"); c.Add(g); c.Add(bar); c.Add(ok); float t = limit; tick = dt => { t -= dt; bar[0].style.width = Length.Percent(Mathf.Clamp01(t / limit) * 100); if (t <= 0) Finish(); }; bot = () => { foreach (var w in want) cell.Add(w); Finish(); };
        }
        static readonly Color32[] NoteCol = { new Color32(46, 125, 80, 255), new Color32(126, 72, 142, 255), new Color32(176, 112, 40, 255), new Color32(96, 108, 116, 255), new Color32(150, 142, 60, 255), new Color32(120, 120, 120, 255) };
        public void Change(int total, int paid, Action<int> done)
        {
            int need = paid - total, sum = 0; var c = Card(); c.Add(Txt("Change", "h2", 2)); c.Add(Txt("Fare " + Rp(total) + ", paid with " + Rp(paid) + ".", "p", 0)); var big = Txt("Rp0 of " + Rp(need), "h1", 3); big.style.unityTextAlign = TextAnchor.MiddleCenter; c.Add(big); var g = Box("row gap"); g.style.flexWrap = Wrap.Wrap; g.style.justifyContent = Justify.SpaceBetween; bool end = false; float t = 10; var bar = Bar(1, Coral, "light"); void Up() => big.text = Rp(sum) + " of " + Rp(need); void Fin() { if (end) return; end = true; int d = sum - need; Close(); done(d); }
            for (int i = 0; i < Cash.Notes.Length; i++) { int v = Cash.Notes[i]; var b = Raw(Rp(v), () => { sum += v; Up(); sfx.Play("tick", .5f); if (sum == need) Fin(); }, "note"); b.style.backgroundColor = (Color)NoteCol[i]; g.Add(b); } c.Add(g); c.Add(bar); var r1 = Btn("Reset", () => { sum = 0; Up(); }, "alt small"); var r2 = Btn("Hand over", Fin, "small"); r1.style.width = Length.Percent(38); r2.style.width = Length.Percent(59); c.Add(Box("row between gap", r1, r2)); tick = dt => { t -= dt; bar[0].style.width = Length.Percent(Mathf.Clamp01(t / 10) * 100); if (t <= 0) Fin(); }; bot = () => { sum = need; Fin(); };
        }
        /// <summary>Stop the needle in the green zone n times. Returns the number of misses.</summary>
        public void Needle(string title, string body, string[] steps, float width, float speed0, Action<int> done)
        {
            int step = 0, miss = 0; float x = 0, dir = 1, z = .55f; var c = Card(); c.Add(Txt(title, "h2", 2)); c.Add(Txt(body, "p", 0)); var lab = Txt(steps[0], "h1", 3); lab.style.unityTextAlign = TextAnchor.MiddleCenter; c.Add(lab); var g = Box("gauge"); var zone = Box("zone"); var nd = Box("needle"); g.Add(zone); g.Add(nd); c.Add(g); void Zone() { z = UnityEngine.Random.Range(.08f, .92f - width); zone.style.left = Length.Percent(z * 100); zone.style.width = Length.Percent(width * 100); } Zone(); float lim = 14;
            void Hit(bool force) { bool ok = force || (x >= z - .015f && x <= z + width + .015f); sfx.Play(ok ? "good" : "bad", .4f); if (!ok) { miss++; if (miss >= 4) { Close(); done(miss); } return; } step++; if (step >= steps.Length) { Close(); done(miss); return; } lab.text = steps[step]; Zone(); }
            var b = Btn("Now!", () => Hit(false), "", "tick"); c.Add(b); tick = dt => { x += dir * dt * (speed0 + step * .12f); if (x > 1) { x = 1; dir = -1; } if (x < 0) { x = 0; dir = 1; } nd.style.left = Length.Percent(x * 98.5f); lim -= dt; if (lim <= 0) { Close(); done(Mathf.Max(2, miss)); } }; bot = () => { step = steps.Length - 1; Hit(true); };
        }
        public void Wait(string title, string body, float sec, Action done) { var c = Card(); c.Add(Txt(title, "h2", 2)); c.Add(Txt(body, "p", 0)); var bar = Bar(0, Teal, "light"); bar.style.height = 14; c.Add(bar); float t = 0; tick = dt => { t += dt; bar[0].style.width = Length.Percent(t / sec * 100); if (t >= sec) { Close(); done(); } }; bot = null; }
        public void Receipt(int stars, string title, List<(string, int)> lines, int total, Action done)
        {
            var c = Card(); c.style.width = 460; var s = Box("row"); s.style.justifyContent = Justify.Center; for (int i = 0; i < 5; i++) s.Add(new Ico("star", 44, i < stars ? Amber : new Color32(221, 209, 184, 255), 2, i < stars)); c.Add(s); var h = Txt(title, "h2 gap", 2); h.style.unityTextAlign = TextAnchor.MiddleCenter; c.Add(h); foreach (var (a, v) in lines) c.Add(Box("line", Txt(a, "", 0), Txt(Rp(v), "", 2))); c.Add(Box("line", Txt("Into the wallet", "", 2), Txt(Rp(total), "offer-price", 3))); var b = Btn("Keep riding", () => { Close(); done(); }); b.AddToClassList("gap"); c.Add(b); float t = 5; tick = dt => { t -= dt; if (t <= 0) { Close(); done(); } }; bot = () => { Close(); done(); };
        }
    }
}
