using System;
using System.Collections.Generic;
using Example.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Example.Game
{
    /// <summary>Entry point and main flow: title, sign-up, base, briefing, shift, recap, installment, ending.</summary>
    public class GameMain : MonoBehaviour
    {
        public MapData map; public Catalog catalog; public Font[] fonts; public PanelSettings panel; public StyleSheet style; public Material overlay, text3d, mud;
        [NonSerialized] public SaveData save; [NonSerialized] public Bike bike; [NonSerialized] public CameraRig rig; [NonSerialized] public Traffic traffic; [NonSerialized] public Weather weather; [NonSerialized] public Ui ui; [NonSerialized] public Sfx sfx; [NonSerialized] public Nav nav; [NonSerialized] public Beacon beacon;
        public readonly Controls input = new Controls(); [NonSerialized] public Shift shift; [NonSerialized] public RiderRig passenger; [NonSerialized] public Content.Mission mission; ShiftPlan plan; bool paused; float saveT; Material jacketMat; Bot bot; [NonSerialized] public int botSlot = -1; GameObject pools; readonly List<GameObject> folks = new List<GameObject>(); float folkT; Material bagMat; public bool Riding => shift != null && !shift.Ended;

        void Awake()
        {
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; QualitySettings.vSyncCount = 0; map = Instantiate(map); map.blocked = new HashSet<int>(); map.jam = new float[map.edges.Count]; save = SaveFile.Load();
            if (save.quality < 0) save.quality = SystemInfo.systemMemorySize < 5200 || SystemInfo.graphicsMemorySize < 900 ? 0 : 1; input.Init();
            var sunG = new GameObject("Sun"); var sun = sunG.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowBias = .6f; sun.shadowNormalBias = .5f;
            var cg = new GameObject("Camera") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); cam.farClipPlane = 900; cam.allowMSAA = true; cg.AddComponent<AudioListener>(); rig = cg.AddComponent<CameraRig>(); rig.cam = cam;
            sfx = new GameObject("Sound").AddComponent<Sfx>(); sfx.Setup(); ui = new GameObject("Look").AddComponent<Ui>(); ui.sfx = sfx; ui.game = this; ui.Setup(panel, style, fonts); ui.BakeMap(map);
            bike = new GameObject("Motorbike").AddComponent<Bike>(); rig.bike = bike; RebuildBike(); traffic = new GameObject("Traffic").AddComponent<Traffic>(); traffic.map = map; traffic.cat = catalog; traffic.player = bike; traffic.overlay = overlay; traffic.Honk = p => { if (Vector3.Distance(p, bike.transform.position) < 40) sfx.Play("horn", .16f, .92f); }; traffic.Setup();
            weather = new GameObject("Weather").AddComponent<Weather>(); weather.sun = sun; weather.cam = cam; weather.sky = catalog.skyMaterial; weather.rain = catalog.rainMaterial; weather.map = map; weather.vertexMat = catalog.vertexMaterial; weather.Setup(); weather.Thunder = d => sfx.Thunder(d); weather.Stage = s => { if (Riding) shift.Storm(s); };
            nav = new GameObject("GPS").AddComponent<Nav>(); nav.map = map; nav.bike = bike; nav.Setup(overlay); nav.Changed = () => ui.RouteDirty(); beacon = Beacon.Make(overlay, transform);
            bike.Jolt += (a, w) => { if (Riding) shift.Jolt(a, w); }; bike.Crash += v => { if (Riding) shift.Crash(v); }; bike.NearMiss += () => { if (Riding) shift.NearMiss(); }; bike.OutOfFuel += () => { if (Riding) { ui.Alert("Out of fuel", "Pull over first.", 4); sfx.Play("bad", .5f); } };
            foreach (var s in map.signs) Sign(s); Pools(); Post(cam); ApplySettings(); Lineup(); var a = Environment.GetCommandLineArgs(); if ((Debug.isDebugBuild || Application.isEditor) && Array.IndexOf(a, "-bot") >= 0) { bot = gameObject.AddComponent<Bot>(); bot.Init(this, a); } ToTitle();
        }
        static void Post(Camera cam)
        {
            var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None; var v = new GameObject("Effects").AddComponent<Volume>(); v.isGlobal = true; var p = v.profile = ScriptableObject.CreateInstance<VolumeProfile>(); var t = p.Add<Tonemapping>(true); t.mode.Override(TonemappingMode.Neutral); var b = p.Add<Bloom>(true); b.threshold.Override(1.05f); b.intensity.Override(.5f); b.scatter.Override(.55f); var c = p.Add<ColorAdjustments>(true); c.contrast.Override(9); c.saturation.Override(8); c.postExposure.Override(.12f); var g = p.Add<Vignette>(true); g.intensity.Override(.2f); g.smoothness.Override(.5f);
        }
        void Sign(SignText s) { var g = new GameObject("Text " + s.text); g.transform.SetParent(transform); g.transform.SetPositionAndRotation(s.pos - s.rot * Vector3.forward * .035f, s.rot); var t = g.AddComponent<TextMesh>(); t.font = fonts[2]; t.text = s.text; t.fontSize = 72; t.characterSize = .036f; t.anchor = TextAnchor.MiddleCenter; t.color = new Color(1, .95f, .82f); var m = new Material(text3d); m.mainTexture = fonts[2].material.mainTexture; signMats.Add(m); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; }
        readonly List<Material> signMats = new List<Material>(); void OnEnable() => Font.textureRebuilt += Rebuilt; void OnDisable() => Font.textureRebuilt -= Rebuilt; void Rebuilt(Font f) { if (fonts != null && f == fonts[2]) foreach (var m in signMats) m.mainTexture = f.material.mainTexture; }
        /// <summary>Light circles below the lamp posts: one mesh, only shown when dark.</summary>
        void Pools()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); const int n = 14; foreach (var l in map.lamps) { if (!Physics.Raycast(l, Vector3.down, out var h, 12, Bike.GroundMask)) continue; int o = v.Count; var q = Quaternion.FromToRotation(Vector3.up, h.normal); v.Add(h.point + h.normal * .09f); c.Add(new Color(1, .72f, .36f, .30f)); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v.Add(h.point + h.normal * .09f + q * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 6.5f); c.Add(new Color(1, .66f, .3f, 0)); t.AddRange(new[] { o, o + 1 + i, o + 1 + (i + 1) % n }); } }
            pools = new GameObject("Lamp light"); pools.transform.SetParent(transform); var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0); pools.AddComponent<MeshFilter>().sharedMesh = m; var r = pools.AddComponent<MeshRenderer>(); r.sharedMaterial = overlay; r.shadowCastingMode = ShadowCastingMode.Off; pools.SetActive(false);
        }

        // ---------- motorbike & people ----------
        public void RebuildBike()
        {
            var i = Content.Bike(save.bike); var pos = bike.transform.position; float y = bike.yaw; if (bike.rider) DestroyImmediate(bike.rider.gameObject); bool maxi = i.id == "maxi"; bike.Setup(catalog.Get(i.model), i, map, save, maxi); bike.rider = RiderRig.Attach(catalog.Get("c_rider"), bike.visual, catalog.sitPose, bike.seat, true); DressUp(); rig.Set(rig.view);
            var hl = new GameObject("Lamp").AddComponent<Light>(); hl.transform.SetParent(bike.steering, false); hl.transform.localPosition = maxi ? new Vector3(0, .22f, .3f) : new Vector3(0, .326f, .045f); hl.transform.localRotation = Quaternion.Euler(4.5f, 0, 0); hl.type = LightType.Spot; hl.range = 60; hl.spotAngle = 66; hl.innerSpotAngle = 18; hl.color = new Color(1, .93f, .8f); hl.shadows = LightShadows.None; hl.enabled = false; if (weather) weather.headlight = hl; headlight = hl; bike.transform.position = pos; bike.yaw = y;
        }
        Light headlight;
        static readonly Color[] JacketTint = { new Color(.03f, .20f, .55f), new Color(.86f, .33f, .05f), new Color(.68f, .06f, .09f) };
        public void DressUp()
        {
            foreach (var r in bike.rider.GetComponentsInChildren<Renderer>()) { var ms = r.materials; foreach (var m in ms) { if (m.HasProperty("_Paint")) m.SetColor("_Paint", JacketTint[save.jacket]); if (!m.HasProperty("_BaseMap")) continue; var t = m.GetTexture("_BaseMap"); if (t && (t.name.Contains("rider_body") || t.name.Contains("jacket"))) m.SetTexture("_BaseMap", catalog.jackets[save.jacket]); } r.materials = ms; } if (bagMat) bagMat.SetColor("_Paint", JacketTint[save.jacket]);
        }
        public static void Anim(GameObject g, string clip) { var a = g.GetComponentInChildren<Animation>(); if (!a) return; string Find(string k) { foreach (AnimationState s in a) if (s.clip && s.name.EndsWith("_" + k)) return s.name; return null; } clip = Find(clip) ?? Find("idle"); if (clip == null) { Debug.LogError("Animation clip missing: " + g.name); return; } a.cullingType = AnimationCullingType.BasedOnRenderers; a[clip].wrapMode = WrapMode.Loop; a[clip].time = UnityEngine.Random.value * a[clip].length; a.Play(clip); }
        public GameObject MakeBag(bool food)
        {
            var g = Instantiate(catalog.Get(food ? "p_bag" : "p_plastic_crate_02"), bike.visual); if (food) { if (!bagMat) { bagMat = new Material(catalog.vertexMaterial); bagMat.SetColor("_Paint", JacketTint[save.jacket]); } foreach (var r in g.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] == catalog.vertexMaterial) ms[i] = bagMat; r.sharedMaterials = ms; } }
            var b = new Bounds(); bool f = true; g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; foreach (var r in g.GetComponentsInChildren<MeshFilter>()) { if (f) b = r.sharedMesh.bounds; else b.Encapsulate(r.sharedMesh.bounds); f = false; } float s = .4f / Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); g.transform.localScale = Vector3.one * s; g.transform.localPosition = new Vector3(-b.center.x * s, .82f - b.min.y * s, -.56f - b.center.z * s); return g;
        }
        public static GameObject Mound(Material mat, float r, float h, int seed)
        {
            const int N = 40; var v = new Vector3[(N + 1) * (N + 1)]; var c = new Vector2[v.Length]; var t = new List<int>(); for (int z = 0; z <= N; z++) for (int x = 0; x <= N; x++) { float px = x / (float)N * 2 - 1, pz = z / (float)N * 2 - 1, d = Mathf.Sqrt(px * px + pz * pz), n = Mathf.PerlinNoise(px * 3 + seed % 97, pz * 3 + 9), f = Mathf.PerlinNoise(px * 11 + seed % 53, pz * 11) - .5f, y = Mathf.Max(0, 1 - d * d) * (.5f + .7f * n + f * .55f) * h * (1 + px * .5f) - .12f; int i = z * (N + 1) + x; v[i] = new Vector3(px * r, y, pz * r * .85f); c[i] = new Vector2(px * r / 2.6f, pz * r / 2.6f); if (x < N && z < N) t.AddRange(new[] { i, i + N + 1, i + 1, i + 1, i + N + 1, i + N + 2 }); }
            var m = new Mesh { vertices = v, uv = c, triangles = t.ToArray() }; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); var g = new GameObject("Landslide debris"); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g;
        }
        /// <summary>Locals around the food stalls: a few, only the nearby ones, to stay light.</summary>
        void Folks(float dt)
        {
            folkT -= dt; if (folkT > 0) return; folkT = 1.2f; if (folks.Count == 0) { foreach (var id in new[] { "c_woman", "c_man", "c_worker", "c_man", "c_woman" }) { var x = Instantiate(catalog.Get(id), transform); x.SetActive(false); x.name = "-1"; folks.Add(x); } if (save.quality == 0) while (folks.Count > 3) { Destroy(folks[folks.Count - 1]); folks.RemoveAt(folks.Count - 1); } }
            var p = bike.transform.position; var near = new List<(float d, int i)>(); for (int i = 0; i < map.places.Count; i++) { if (!map.places[i].food) continue; float d = Vector3.Distance(map.places[i].door, p); if (d < 95) near.Add((d, i)); } near.Sort((a, b) => a.d.CompareTo(b.d));
            for (int k = 0; k < folks.Count; k++) { var f = folks[k]; if (k >= near.Count) { f.SetActive(false); f.name = "-1"; continue; } bool taken = false; string id = near[k].i.ToString(); foreach (var o in folks) if (o.name == id) taken = true; if (taken) continue; bool keep = false; for (int q = 0; q < Mathf.Min(folks.Count, near.Count); q++) if (near[q].i.ToString() == f.name) keep = true; if (keep) continue; var pl = map.places[near[k].i]; var side = MapData.Right(map.Dir(pl.edge, pl.s)); var pos = pl.door + side * 0 + map.Dir(pl.edge, pl.s) * 1.5f; if (Physics.Raycast(pos + Vector3.up * 3, Vector3.down, out var h, 8, Bike.GroundMask)) pos = h.point; f.name = id; f.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.ProjectOnPlane(map.Dir(pl.edge, pl.s) + (pl.stop - pl.door) * .3f, Vector3.up))); f.SetActive(true); Anim(f, k % 2 == 0 ? "talk" : "idle"); }
        }

        // ---------- flow ----------
        public void Lineup() { var p = map.places.Find(x => x.kind == PlaceKind.Workshop) ?? map.places[0]; var d = map.Dir(p.edge, p.s) * -p.side; bike.Place(p.stop, Mathf.Atan2(d.x, d.z)); rig.Cut(); }
        void Menu(bool on) { rig.menu = on; rig.Set(rig.view); input.active = !on; ui.HudOn(!on); nav.Visible(!on); if (on) { sfx.Silence(); bike.locked = true; bike.reverse = false; bike.throttle = bike.brake = bike.speed = 0; } }
        public void ToTitle() { shift = null; traffic.Clear(); weather.Begin(2, false); Lineup(); Menu(true); ui.Title(save); }
        public void FromTitle() { if (!save.registered) ui.Register(save); else if (save.inShift && save.shiftTime < Balance.StopOffers - 20) { PreparePlan(); StartShift(save.shiftSlot, save.shiftTime); } else ToGarage(); }
        public void ToGarage() { if (save.inShift) { save.inShift = false; save.money += save.shiftEarned; save.shiftEarned = 0; } shift = null; traffic.Clear(); weather.Begin(1, false); Lineup(); Menu(true); Save(); ui.Garage(save); }
        public ShiftPlan PreparePlan() { var r = new System.Random(save.seed * 7919 + save.day * 131); plan = IncidentDirector.Plan(r, .55f, save.lastBig, save.shiftsBad, !save.tutorialDone, save.day == 21); if (bot) bot.Patch(plan); mission = !save.tutorialDone ? new Content.Mission { text = "Complete your first order", done = s => s.done >= 1 } : Content.Missions[r.Next(Content.Missions.Length)]; return plan; }
        public void StartShift(int slot, float at)
        {
            ui.Clear(); save.shiftSlot = slot; save.inShift = true; save.shiftTime = at; if (at <= 0) { save.shiftEarned = save.shiftDone = save.shiftSpent = 0; } var r = new System.Random(save.seed + save.day * 31 + slot); for (int i = 0; i < map.edges.Count; i++) map.jam[i] = Content.SlotJam[slot] * (map.edges[i].kind == RoadKind.Main ? 1 : map.edges[i].kind == RoadKind.Local ? .5f : 0) * (float)(.35 + .65 * r.NextDouble());
            map.blocked.Clear(); traffic.Clear(); traffic.max = save.quality == 0 ? 14 : 24; weather.Begin(slot, plan.fog); Lineup(); bike.flat = bike.flatDone = bike.stalled = bike.fallen = bike.pushing = false; bike.heat = bike.load = bike.flatMeters = 0; bike.locked = false; shift = new Shift(this, plan, slot, at, save.seed * 13 + save.day * 97 + slot); shift.st.gross = save.shiftEarned; shift.st.done = save.shiftDone; shift.st.spent = save.shiftSpent; paused = false; Menu(false); bike.locked = false; ApplySettings(); rig.view = (View)save.camera; rig.Set(rig.view); ui.SetView(rig.view); rig.Cut(); Save();
            ui.Toast(save.control == 0 ? (save.leftHanded ? "Slide your right thumb to turn. Gas is automatic, brake on the left." : "Slide your left thumb to turn. Gas is automatic, brake on the right.") : save.leftHanded ? "Slide your right thumb to turn. Gas and brake on the left." : "Slide your left thumb to turn. Gas and brake on the right."); for (int i = 0; i < 40; i++) traffic.Tick(.1f);
        }
        public void EndShift(bool early)
        {
            if (shift == null || shift.Ended) return; var st = shift.st; shift.Finish(); bool ok = mission.done(st); if (ok) { st.bonus = Balance.MissionPay; st.xp += 15; save.xp += 15; sfx.Play("good", .5f); } int cut = Economy.Income(save, st.gross + st.bonus); float km = Balance.Km(st.meters); save.engine = Mathf.Max(0, save.engine - 1.5f - km * .22f); save.brakes = Mathf.Max(0, save.brakes - 1.5f - km * .22f); save.tire = Mathf.Max(0, save.tire - 1 - km * .15f); save.shiftsBad = st.done == 0 || st.crashes > 3 ? save.shiftsBad + 1 : 0; save.inShift = false; save.shiftEarned = 0; Save(); weather.Begin(save.shiftSlot, false); Menu(true); ui.Recap(save, st, ok, cut, NextDay); if (bot) bot.Note(st, shift.time, early);
        }
        void NextDay() { save.day++; Save(); if (Economy.InstallmentDue(save)) { ui.Installment(save, AfterPay); return; } AfterPay(); }
        void AfterPay() { int e = Economy.Ending(save); if (e > 0 && !save.ended) { save.ended = true; Save(); ui.Ending(save, e, ToGarage); return; } ToGarage(); }
        public void Save() { SaveFile.Write(save); } public void Wipe() { SaveFile.Erase(); int q = save.quality; save = new SaveData { quality = q, seed = UnityEngine.Random.Range(1, 99999) }; RebuildBike(); ApplySettings(); ToTitle(); }
        public void ApplySettings() { int q = Mathf.Max(0, save.quality); if (QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true); Application.targetFrameRate = q == 0 ? 30 : 60; sfx.master = save.volume; input.manual = save.control == 1; input.left = save.leftHanded; bike.assist = save.control == 0; rig.noShake = save.noShake; ui.Relayout(); ui.SetView(rig.view); }
        public void ToggleView() { rig.Set(rig.view == View.Drone ? View.Eye : View.Drone); save.camera = (int)rig.view; ui.SetView(rig.view); }
        public void Pause() { if (!Riding || paused || ui.Busy) return; paused = true; input.active = false; sfx.Silence(); ui.PauseMenu(() => { paused = false; input.active = true; }); }
        public void Unstick() { var r = map.Nearest(bike.transform.position, 200); if (!r.ok) return; var d = map.Dir(r.edge, r.s) * bike.roadDir; var E = map.edges[r.edge]; float lat = MapData.LaneLat(E.kind);
            // Move back until the motorbike's body is free and the 5 m ahead are empty, so it is not put in front of the obstacle again.
            Vector3 best = map.Lane(r.edge, r.s, bike.roadDir, lat); for (float back = 0; back <= 40; back += 4) { float s = r.s - back * bike.roadDir; if (s < 2 || s > E.len - 2) break; var f = map.Dir(r.edge, s) * bike.roadDir; var p = map.Lane(r.edge, s, bike.roadDir, lat) + Vector3.up * .8f; if (Physics.CheckSphere(p, 1.1f, Bike.SolidMask) || Physics.SphereCast(p, .6f, f, out _, 5, Bike.SolidMask)) continue; best = p - Vector3.up * .8f; d = f; break; }
            bike.Place(best, Mathf.Atan2(d.x, d.z)); rig.Cut(); }
        void OnApplicationPause(bool p) { if (!p || save == null) return; Save(); if (Riding && !bot) Pause(); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .25f); input.blocked = ui.Hits; input.Read(dt); if (input.viewKey) ToggleView(); if (input.pauseKey) Pause(); if (input.actKey) ui.ActInvoke(); ui.Tick(dt); if (bot) bot.Step(Time.unscaledDeltaTime);
            if (Riding && !paused) { Drive(dt); int n = Mathf.Max(1, Mathf.CeilToInt(dt / .034f)); for (int i = 0; i < n; i++) { traffic.Tick(dt / n); bike.windPush = weather.wind * (save.windJacket ? .6f : 1); bike.wet = weather.wet; if (bot && !bot.passive) bot.Drive(); bike.Tick(dt / n); } nav.Tick(dt); shift.Tick(dt); if (Riding) ui.Hud(bike, nav, shift, rig); Folks(dt); saveT += dt; if (saveT > 20) { saveT = 0; Save(); } }
            if (!paused) { weather.Tick(dt); sfx.Tick(dt, bike, weather, rig.view == View.Drone, Riding, input.horn); } if (pools.activeSelf != weather.Dark > .5f) pools.SetActive(weather.Dark > .5f); if (headlight) weather.headlight = headlight;
        }
        void LateUpdate() { if (!bike || !bike.rider) return; float dt = paused ? 0 : Mathf.Min(Time.deltaTime, .1f); bike.rider.Solve(bike, dt); if (passenger) passenger.Solve(bike); rig.Drag(input.drag); if (input.pinch != 1) rig.Zoom(input.pinch); rig.Tick(dt); weather.Follow(rig.transform.position); }

        /// <summary>Relaxed mode: automatic gas adapts to bends and stops by itself at the target point.</summary>
        void Drive(float dt)
        {
            bike.steerIn = input.steer; bike.guide = nav.has && save.control == 0 ? nav : null; if (input.horn) traffic.Scare(bike.transform.position, bike.Forward);
            bike.reverse = input.reverse && !bike.locked && !bike.fallen && !ui.Busy && (!bot || bot.passive);
            if (bike.reverse || bike.BackingUp)
            {
                bike.throttle = 0;
                bike.brake = input.brake;
                return;
            }
            if (save.control == 1) { bike.throttle = input.gas; bike.brake = input.brake; } else { float want = Cruise(out float slow); float v = bike.speed; bike.throttle = input.brake > .1f ? 0 : Mathf.Clamp01((want - v) * .9f + (v < want ? .18f : 0)); bike.brake = Mathf.Max(input.brake, slow); } if (bike.locked) bike.throttle = 0;
        }
        public float Cruise(out float slow)
        {
            var r = bike.road; float v = bike.speed, want = !r.ok ? 5 : map.edges[r.edge].kind == RoadKind.Main ? 14.5f : map.edges[r.edge].kind == RoadKind.Local ? 12.5f : 7.5f; slow = 0; if (r.ok) for (float d = 5; d < 34; d += 5) { float a = Curve(r, d); if (a < .012f) continue; float lim = Mathf.Sqrt(3.5f * bike.Grip / a); float allow = Mathf.Sqrt(lim * lim + 2 * 2.2f * Mathf.Max(0, d - 5)); if (allow < want) want = allow; }
            var goal = shift?.Goal; if (goal != null) { var g = goal.stop - bike.transform.position; g.y = 0; float d = Mathf.Max(0, g.magnitude - shift.Zone(goal) * .45f); if (d < 34 && nav.remain < 60) { float a = Mathf.Sqrt(2 * 2.1f * Mathf.Max(0, d - .5f)); if (a < want) want = a; if (d < 1) want = 0; } } if (bike.flat) want = Mathf.Min(want, 5);
            // Relaxed: the gas also eases off behind vehicles going the same way. Hard braking remains the player's job, and steering sideways means they want to overtake.
            foreach (var a in traffic.agents) { var rel = a.transform.position - bike.transform.position; float f = Vector3.Dot(rel, bike.Forward), side = Mathf.Abs(Vector3.Dot(rel, MapData.Right(bike.Forward))); if (f < 0 || f > 20 || side > a.half + .5f || Mathf.Abs(rel.y) > 3 || Vector3.Dot(a.transform.forward, bike.Forward) < -.3f) continue; float lead = Mathf.Max(0, Vector3.Dot(a.Velocity, bike.Forward)) + Mathf.Max(0, f - a.len / 2 - 2f) * .55f; if (Mathf.Abs(bike.steerIn) > .25f) lead = Mathf.Max(lead, 2.8f); if (lead < want) want = lead; } if (v > want + .5f) slow = Mathf.Clamp01((v - want) * .28f); if (want < .1f && v < 3) slow = .7f; return want;
        }
        float Curve(RoadPos r, float d)
        {
            if (nav.has && nav.lane.Count > 4 && !nav.uturn) { var a = nav.DirAhead(Mathf.Max(0, d - 4)); var b = nav.DirAhead(d + 4); return Vector3.Angle(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z)) * Mathf.Deg2Rad / 8; }
            float s = r.s + d * bike.roadDir; var E = map.edges[r.edge]; if (s < 5 || s > E.len - 5) return .02f; var x = map.Dir(r.edge, s - 4); var y = map.Dir(r.edge, s + 4); return Vector3.Angle(new Vector3(x.x, 0, x.z), new Vector3(y.x, 0, y.z)) * Mathf.Deg2Rad / 8;
        }
    }
}
