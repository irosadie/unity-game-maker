using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Example.Core;
using Example.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Example.EditorTools
{
    /// <summary>Builds the Hills map from a list of points: spline roads, ground, buildings, props, and road data.</summary>
    public static class MapBuilder
    {
        const string Root = "Assets/_Example/", Out = Root + "Baked/Map/"; public const float Half = 520;
        static MapData map; static Catalog cat; static Random R; static Transform world; static List<(Vector2 c, float r, float h, float w)> pads; static List<(Vector2 p, float r)> used;
        public const int LRoad = 8, LGround = 9, LObstacle = 10, LVehicle = 11;
        static float Rnd(float a, float b) => a + (float)R.NextDouble() * (b - a);

        // ---------- map layout ----------
        static readonly (string n, float x, float y, float z)[] Nodes =
        {
            ("Lower Market",-380,0,-400),("Terminal",-120,1,-410),("Paddy Junction",150,2,-390),("East Roundabout",390,4,-380),("Field",-350,5,-200),("Coffee Five-Way",-90,6,-230),
            ("Post Crossing",170,8,-210),("Bamboo Bend",400,12,-170),("West Village",-300,22,30),("Foothill",0,15,-20),("Tea Factory",310,30,60),("Upper Villas",-270,54,285),("Summit",25,64,305),
            ("Lookout",310,58,290),("Pine Forest",20,76,440),("Food Stall Junction",-130,58,318),("Alley Entrance",12,1.5f,-372),("Alley Exit",40,7,-258),("Behind the Market",-235,5.5f,-188),("Riverside",-250,.5f,-428),
        };
        static readonly (int a, int b, RoadKind k, string n, float[] via)[] Edges =
        {
            (0,19,RoadKind.Main,"Valley Main St.",new float[]{-315,-428}),(19,1,RoadKind.Main,"Valley Main St.",new float[]{-185,-398}),(1,16,RoadKind.Main,"Valley Main St.",new float[]{-55,-398}),(16,2,RoadKind.Main,"Valley Main St.",new float[]{80,-362}),(2,3,RoadKind.Main,"Valley Main St.",new float[]{215,-425, 310,-418}),
            (0,4,RoadKind.Local,"Sandalwood St.",new float[]{-428,-330, -395,-255}),(1,5,RoadKind.Local,"Old Station St.",new float[]{-142,-340, -80,-292}),(2,6,RoadKind.Local,"Luhur Paddy St.",new float[]{205,-330, 150,-268}),(3,7,RoadKind.Main,"East Ring Rd.",new float[]{440,-300, 385,-240}),
            (4,18,RoadKind.Local,"Jl. Coffee",new float[]{-290,-168}),(18,5,RoadKind.Local,"Jl. Coffee",new float[]{-165,-215}),(5,17,RoadKind.Main,"Jl. Coffee",new float[]{-20,-262}),(17,6,RoadKind.Main,"Jl. Coffee",new float[]{105,-238}),(6,7,RoadKind.Local,"Yellow Bamboo St.",new float[]{240,-168, 320,-205}),
            (4,8,RoadKind.Local,"West Tegal St.",new float[]{-405,-120, -330,-60, -355,0}),(5,9,RoadKind.Main,"Foothill Rd.",new float[]{-55,-165, -85,-100, -30,-60}),(9,10,RoadKind.Local,"Tea Garden St.",new float[]{70,30, 140,-25, 205,15, 255,75}),(7,10,RoadKind.Local,"Factory St.",new float[]{450,-90, 385,-20, 395,50}),
            (8,9,RoadKind.Local,"Lower Slope Rd.",new float[]{-225,-5, -160,-55, -80,-10}),
            (9,12,RoadKind.Local,"Five Bends Climb",new float[]{70,18, 128,42, 136,72, 100,88, 10,80, -88,92, -122,118, -98,146, -10,142, 82,156, 122,182, 100,208, 20,204, -48,220, -72,248, -40,272}),
            (8,11,RoadKind.Local,"West Slope Rd.",new float[]{-385,80, -345,140, -395,205, -330,255}),(11,15,RoadKind.Local,"Jl. Vila",new float[]{-200,340}),(15,12,RoadKind.Local,"Jl. Vila",new float[]{-75,282, -30,318}),
            (10,13,RoadKind.Local,"East Slope Rd.",new float[]{385,105, 405,150, 345,175, 300,205, 345,245}),(12,13,RoadKind.Local,"Ridge Rd.",new float[]{95,345, 165,295, 235,325}),
            (11,14,RoadKind.Local,"Jl. Pinus",new float[]{-265,365, -190,425, -90,400}),(14,13,RoadKind.Local,"Jl. Pinus",new float[]{110,470, 215,430, 300,380}),(12,14,RoadKind.Local,"Summit Rd.",new float[]{55,350, -5,390}),
            (8,15,RoadKind.Alley,"Steep Shortcut",new float[]{-245,95, -215,150, -235,205, -170,255}),(16,17,RoadKind.Alley,"Rose Alley",new float[]{-8,-330, 38,-300}),(19,18,RoadKind.Alley,"Haji Naim Alley",new float[]{-285,-370, -225,-310, -262,-250}),
        };
        static readonly string[] Foods = { "Uncle's Meatball Soup", "Bu Sri's Smashed Chicken", "Hillside Soto", "Mang Ujang's Satay", "Euis's Spicy Crackers", "Bang Jali's Fried Rice", "Martabak Terminal", "Mang Dadeng's Noodles" };

        public static void Build()
        {
            R = new Random(20261226); pads = new List<(Vector2, float, float, float)>(); used = new List<(Vector2, float)>(); cat = AssetDatabase.LoadAssetAtPath<Catalog>(Root + "Baked/Catalog.asset");
            AssetDatabase.DeleteAsset(Out.TrimEnd('/')); AssetDatabase.CreateFolder(Root + "Baked", "Map");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); world = new GameObject("World").transform;
            map = ScriptableObject.CreateInstance<MapData>(); map.title = "Hills"; map.fare = 1.25f; map.extent = Half; AssetDatabase.CreateAsset(map, Out + "Hills.asset");
            Roads(); RoadMaterials(); Buildings(); Hazards(); var terrain = Ground(); RoadMeshes(); Props(terrain); Trees(terrain); Crops(terrain, "Tea", TeaZone, 1.75f, -40, 330, 1, TeaTex("Tea", new Color(.26f, .43f, .14f), 6.28f)); Crops(terrain, "Paddy", RiceZone, 1.15f, -Half - 40, -100, .55f, TeaTex("Paddy", new Color(.36f, .49f, .15f), .5f)); Validate();
            EditorUtility.SetDirty(map); EditorUtility.SetDirty(cat);
            var boot = new GameObject("Example"); var g = boot.AddComponent<GameMain>(); g.map = map; g.catalog = cat; g.fonts = new[] { "PJS-Medium", "PJS-Bold", "PJS-ExtraBold", "LilitaOne" }.Select(f => AssetDatabase.LoadAssetAtPath<Font>(Root + "Art/Fonts/" + f + ".ttf")).ToArray();
            g.panel = PanelAsset(); g.overlay = Asset(new Material(Shader.Find("Example/Overlay")), "Overlay"); g.text3d = Asset(new Material(Shader.Find("Example/Text3D")), "Text"); { var mud = new Material(Shader.Find("Universal Render Pipeline/Lit")); mud.SetTexture("_BaseMap", Surf("brown_mud_03_diff")); mud.SetColor("_BaseColor", new Color(.8f, .66f, .52f)); mud.SetFloat("_Smoothness", .16f); g.mud = Asset(mud, "Mud"); } g.style = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.StyleSheet>(Root + "UI/Example.uss");
            EditorSceneManager.SaveScene(scene, Root + "Scenes/Hills.unity"); typeof(PlayerSettings).GetMethod("SetBatchingForPlatform", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { EditorUserBuildSettings.activeBuildTarget, 0, 0 }); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Root + "Scenes/Hills.unity", true) }; AssetDatabase.SaveAssets();
            Debug.Log($"EXAMPLE map: {map.edges.Count} roads, {map.edges.Sum(e => e.len) / 1000:F2} km, {map.places.Count} places, {map.hazards.Count} potholes, {map.floods.Count} puddles");
        }
        static Material Asset(Material m, string n) { AssetDatabase.CreateAsset(m, Out + n + ".mat"); return m; }
        static UnityEngine.UIElements.PanelSettings PanelAsset()
        {
            string p = Root + "UI/Panel.asset"; var s = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(p); if (s == null) { s = ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>(); AssetDatabase.CreateAsset(s, p); }
            s.scaleMode = UnityEngine.UIElements.PanelScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2Int(1280, 590); s.screenMatchMode = UnityEngine.UIElements.PanelScreenMatchMode.MatchWidthOrHeight; s.match = 1;
            s.themeStyleSheet = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>(Root + "UI/Example.tss"); EditorUtility.SetDirty(s); return s;
        }

        // ---------- spline ----------
        static Vector2 Catmull(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float k(Vector2 p, Vector2 q) => Mathf.Max(.01f, Mathf.Pow(Vector2.Distance(p, q), .5f)); float t0 = 0, t1 = k(a, b), t2 = t1 + k(b, c), t3 = t2 + k(c, d), u = Mathf.Lerp(t1, t2, t);
            Vector2 A1 = (t1 - u) / (t1 - t0) * a + (u - t0) / (t1 - t0) * b, A2 = (t2 - u) / (t2 - t1) * b + (u - t1) / (t2 - t1) * c, A3 = (t3 - u) / (t3 - t2) * c + (u - t2) / (t3 - t2) * d;
            Vector2 B1 = (t2 - u) / (t2 - t0) * A1 + (u - t0) / (t2 - t0) * A2, B2 = (t3 - u) / (t3 - t1) * A2 + (u - t1) / (t3 - t1) * A3; return (t2 - u) / (t2 - t1) * B1 + (u - t1) / (t2 - t1) * B2;
        }
        static void Roads()
        {
            foreach (var n in Nodes) map.nodes.Add(new RoadNode { pos = new Vector3(n.x, n.y, n.z), name = n.n }); map.nodes[5].signal = map.nodes[2].signal = map.nodes[6].signal = true;
            foreach (var e in Edges)
            {
                var c = new List<Vector2> { new Vector2(Nodes[e.a].x, Nodes[e.a].z) }; for (int i = 0; i < e.via.Length; i += 2) c.Add(new Vector2(e.via[i], e.via[i + 1])); c.Add(new Vector2(Nodes[e.b].x, Nodes[e.b].z));
                c.Insert(0, c[0] * 2 - c[1]); c.Add(c[c.Count - 1] * 2 - c[c.Count - 2]);
                var d = new List<Vector2>(); for (int i = 1; i < c.Count - 2; i++) for (int k = 0; k < 40; k++) d.Add(Catmull(c[i - 1], c[i], c[i + 1], c[i + 2], k / 40f)); d.Add(c[c.Count - 2]);
                float L = 0; for (int i = 1; i < d.Count; i++) L += Vector2.Distance(d[i], d[i - 1]); int cnt = Mathf.Max(6, Mathf.RoundToInt(L / 2)); float st = L / cnt;
                var q = new List<Vector2> { d[0] }; float acc = 0; for (int i = 1; i < d.Count && q.Count < cnt; i++) { float s = Vector2.Distance(d[i], d[i - 1]); while (acc + s >= st * q.Count && q.Count < cnt) q.Add(Vector2.Lerp(d[i - 1], d[i], (st * q.Count - acc) / s)); acc += s; } while (q.Count <= cnt) q.Add(d[d.Count - 1]);
                float h0 = Nodes[e.a].y, h1 = Nodes[e.b].y, ph = Rnd(0, 6); var E = new RoadEdge { a = e.a, b = e.b, kind = e.k, name = e.n, half = e.k == RoadKind.Main ? 4.5f : e.k == RoadKind.Local ? 3.5f : 1.75f, p = new Vector3[cnt + 1] };
                const float flat = 9; for (int i = 0; i <= cnt; i++) { float s = i * st, t = Mathf.Clamp01((s - flat) / Mathf.Max(1, L - 2 * flat)); float ease = Mathf.Lerp(t, t * t * (3 - 2 * t), .35f); float y = Mathf.Lerp(h0, h1, ease) + Mathf.Sin(s * .045f + ph) * 1.1f * Mathf.Sin(t * Mathf.PI) * (h1 > 10 || h0 > 10 ? 1 : .35f); E.p[i] = new Vector3(q[i].x, y, q[i].y); }
                E.len = L; E.step = st; int id = map.edges.Count; map.edges.Add(E); map.nodes[e.a].edges.Add(id); map.nodes[e.b].edges.Add(id);
            }
            foreach (var n in map.nodes) { float r = n.edges.Max(i => map.edges[i].half); foreach (int i in n.edges) { var E = map.edges[i]; bool minor = n.edges.Count(x => map.edges[x].kind != RoadKind.Alley) < 3; float t = r + (minor ? 1.6f : 4.2f); if (map.nodes[E.a] == n) E.trimA = t; if (map.nodes[E.b] == n) E.trimB = t; } }
        }

        // ---------- buildings ----------
        static bool Free(Vector2 p, float r) { foreach (var u in used) if ((u.p - p).sqrMagnitude < (u.r + r) * (u.r + r)) return false; var q = map.Nearest(new Vector3(p.x, 0, p.y), 40); return !q.ok || q.dist > map.edges[q.edge].half + r * .92f; }
        static Vector2 Size(string id) { var b = new Bounds(); bool f = true; foreach (var r in cat.Get(id).GetComponentsInChildren<Renderer>()) { if (f) b = r.bounds; else b.Encapsulate(r.bounds); f = false; } return new Vector2(b.size.x, b.size.z); }
        static bool Put(string id, int e, float s, int side, PlaceKind kind, string name, bool food = false, bool bottle = false, float gap = 1.6f)
        {
            var E = map.edges[e]; if (s < E.trimA + 7 || s > E.len - E.trimB - 7) return false; var sz = Size(id); var c = map.At(e, s); var right = MapData.Right(map.Dir(e, s)) * side; float rad = Mathf.Max(sz.x, sz.y) * .52f, d = E.half + Mathf.Max(gap + sz.y / 2, rad * .92f + .3f); var p = c + right * d;
            if (!Free(new Vector2(p.x, p.z), rad)) return false; used.Add((new Vector2(p.x, p.z), rad));
            var g = (GameObject)PrefabUtility.InstantiatePrefab(cat.Get(id), world); g.transform.SetPositionAndRotation(new Vector3(p.x, c.y + .02f, p.z), Quaternion.LookRotation(-right)); SetLayer(g, LObstacle); g.isStatic = true; foreach (Transform t in g.transform) t.gameObject.isStatic = true;
            pads.Add((new Vector2(p.x, p.z), Mathf.Max(sz.x, sz.y) * .56f, c.y, 9));
            map.places.Add(new Place { name = name, kind = kind, edge = e, s = s, side = side, stop = c + right * (E.half - .9f), door = c + right * (E.half + 1.1f), food = food, bottle = bottle }); return true;
        }
        static void SetLayer(GameObject g, int l) { foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = l; }
        static void Must(string id, PlaceKind k, string name, int[] es, bool food = false, bool bottle = false) { for (int t = 0; t < 400; t++) { int e = es[R.Next(es.Length)]; if (Put(id, e, Rnd(12, map.edges[e].len - 12), R.Next(2) * 2 - 1, k, name, food, bottle, id == "b_fuel_station" ? .4f : 1.6f)) return; } Debug.LogWarning("EXAMPLE failed to place " + name); }
        static void Buildings()
        {
            int[] low = { 0, 1, 2, 3, 4, 11, 12 }, town = { 5, 6, 7, 9, 10, 11, 12 }, mid = { 14, 15, 16, 18 }, top = { 21, 22, 24, 27 }, hill = { 20, 23, 19 };
            Must("b_fuel_station", PlaceKind.GasStation, "Baranaga Lower Gas Station", new[] { 2, 3, 4 }); Must("b_fuel_station", PlaceKind.GasStation, "Baranaga Upper Gas Station", new[] { 24, 21, 22 });
            Must("b_closed_kiosk", PlaceKind.Workshop, "Mas Tejo's Workshop", town); Must("b_closed_kiosk", PlaceKind.Workshop, "Bang Jarwo's Tire Repair", mid); Must("b_closed_kiosk", PlaceKind.Workshop, "Kang Asep's Workshop", top);
            Must("b_guard_post", PlaceKind.BoardingHouse, "Green Slope Rider Post", new[] { 15, 11 });
            Must("b_small_mosque", PlaceKind.Mosque, "Al-Ikhlas Prayer Room", town); Must("b_small_mosque", PlaceKind.Mosque, "Summit Prayer Room", top); Must("b_minimarket", PlaceKind.Minimarket, "Kilato 24 Hours", new[] { 1, 2, 11 }); Must("b_minimarket", PlaceKind.Minimarket, "Kilato Summit", new[] { 24, 22, 21 });
            Must("b_pavilion", PlaceKind.Pavilion, "Village Pavilion", mid); Must("b_pavilion", PlaceKind.Pavilion, "Pavilion Sari Restaurant", top, true);
            for (int i = 0; i < 4; i++) Must("b_market_stall", PlaceKind.Market, "Market Stand " + "ABCD"[i], new[] { 0, 1, 5 });
            for (int i = 0; i < Foods.Length; i++) Must("b_stall", PlaceKind.Stall, Foods[i], i < 3 ? low : i < 6 ? town : i == 6 ? low : mid, true, i % 2 == 0);
            string[] w = { "Second Bend Stall", "Fourth Bend Stall", "Grilled Corn Stall", "Pulled Tea Stall", "Bu Imas's Stall" }; int[][] we = { new[] { 19 }, new[] { 19 }, new[] { 23, 24 }, new[] { 16, 17 }, new[] { 20 } }; for (int i = 0; i < 5; i++) Must("b_stall", PlaceKind.Stall, w[i], we[i], i > 1, true);
            var fuelW = new (string n, int[] e)[] { ("Pine Stall", new[] { 25 }), ("Bamboo Stall", new[] { 8, 13 }), ("Tea Factory Stall", new[] { 17 }), ("Tegal Stall", new[] { 14 }), ("Ridge Stall", new[] { 26, 24 }), ("East Slope Stall", new[] { 23 }) }; foreach (var f in fuelW) Must("b_stall", PlaceKind.Stall, f.n, f.e, false, true);
            Must("b_coffee_kiosk", PlaceKind.Coffee, "Larung Coffee", town, true); Must("b_coffee_kiosk", PlaceKind.Coffee, "Larung Coffee Summit", new[] { 24, 27, 22 }, true);
            string[] fam = { "Mrs. Tini", "Block Leader", "Mrs. Naim", "Mr. Slamet", "Ms. Yuni", "Mr. Dedi", "Mrs. Ratna", "Jasmine Boarding House", "Village Head", "Mrs. Wati", "Mas Anto", "Mrs. Endah", "The Teacher", "Ms. Lia", "Mr. Ujang", "Mrs. Iis" }; int hn = 0;
            for (int e = 0; e < map.edges.Count; e++)
            {
                var E = map.edges[e]; float dens = town.Contains(e) || low.Contains(e) ? .82f : mid.Contains(e) ? .5f : top.Contains(e) ? .5f : E.kind == RoadKind.Alley ? .5f : hill.Contains(e) ? .16f : .2f;
                for (int side = -1; side <= 1; side += 2) for (float s = 14; s < E.len - 14; s += Rnd(9, 14))
                {
                    if (R.NextDouble() > dens) continue; bool up = E.p[0].y + E.p[E.p.Length - 1].y > 70; double k = R.NextDouble();
                    string id = E.kind == RoadKind.Main ? (k < .62 ? "b_shophouse" : k < .85 ? "b_village_house" : "b_closed_kiosk") : up ? (k < .5 ? "b_cluster_house" : "b_village_house") : (k < .3 ? "b_shophouse" : k < .8 ? "b_village_house" : "b_cluster_house"); if (hill.Contains(e) && id == "b_shophouse") id = "b_village_house";
                    bool shophouse = id == "b_shophouse" || id == "b_closed_kiosk"; string nm = shophouse ? "Shophouse " + E.name.Replace("Jl. ", "") + " No. " + (int)(s / 3 + 1) : (id == "b_cluster_house" ? "Vila " : "House ") + fam[hn++ % fam.Length] + ", " + E.name; Put(id, e, s, side, shophouse ? PlaceKind.Shophouse : id == "b_cluster_house" ? PlaceKind.Villa : PlaceKind.House, nm);
                }
            }
        }

        static void Hazards()
        {
            for (int e = 0; e < map.edges.Count; e++)
            {
                var E = map.edges[e]; for (float s = 30; s < E.len - 26; s += Rnd(38, 95)) { float lat = Rnd(.5f, E.half - .9f) * (R.Next(2) * 2 - 1); if (E.kind == RoadKind.Alley) lat *= .5f; map.hazards.Add(new Hazard { edge = e, s = s, lat = lat, size = Rnd(.45f, .8f), pos = map.Lane(e, s, 1, lat) }); }
                if (E.kind == RoadKind.Alley) for (float s = 35; s < E.len - 20; s += 62) map.hazards.Add(new Hazard { edge = e, s = s, size = E.half, bump = true, pos = map.At(e, s) });
            }
            // Puddles at the lowest points of the lower roads
            foreach (var (e, d) in new[] { (1, .34f), (3, .5f), (7, .3f), (10, .26f), (16, .28f) }) { var E = map.edges[e]; int lo = 12; for (int i = 12; i < E.p.Length - 12; i++) if (E.p[i].y < E.p[lo].y) lo = i; float mid = E.p[lo].y; for (int i = 0; i < E.p.Length; i++) { float x = Mathf.Abs(i - lo) * E.step; if (x < 20) E.p[i].y -= .55f * Mathf.Pow(Mathf.Cos(x / 20 * Mathf.PI / 2), 2); } map.floods.Add(new Flood { pos = E.p[lo], radius = 13, depth = d }); }
            foreach (var h in map.hazards) h.pos = map.Lane(h.edge, h.s, 1, h.lat);
        }

        // ---------- ground ----------
        static Terrain Ground()
        {
            const int N = 513; float size = Half * 2 + 360, org = -size / 2, minY = -30, rangeY = 190; var S = new List<(Vector2 p, float y, float half)>();
            foreach (var E in map.edges) for (int i = 0; i < E.p.Length; i += 3) S.Add((new Vector2(E.p[i].x, E.p[i].z), E.p[i].y, E.half));
            var arr = S.ToArray(); var H = new float[N, N]; var D = new float[N, N]; var pad = pads.ToArray();
            System.Threading.Tasks.Parallel.For(0, N, j =>
            {
                for (int i = 0; i < N; i++)
                {
                    float x = org + size * i / (N - 1), z = org + size * j / (N - 1), sw = 0, sy = 0, best = 1e9f, by = 0, bh = 0;
                    for (int k = 0; k < arr.Length; k++) { float dx = arr[k].p.x - x, dz = arr[k].p.y - z, d2 = dx * dx + dz * dz; float w = 1 / ((d2 + 30) * (d2 + 30)); sw += w; sy += w * arr[k].y; if (d2 < best) { best = d2; by = arr[k].y; bh = arr[k].half; } }
                    best = Mathf.Sqrt(best); float far = Mathf.Clamp01((best - 14) / 60), y = sy / sw;
                    float n = (Mathf.PerlinNoise(x * .011f + 40, z * .011f + 9) - .45f) * 17 + (Mathf.PerlinNoise(x * .04f, z * .04f) - .5f) * 4; y += n * far * (z > -120 ? 1 : .25f);
                    float edge = Mathf.Clamp01((Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half + 30) / 190); if (z > -200) y += edge * edge * 62 * (.6f + Mathf.PerlinNoise(x * .008f, z * .008f));
                    float pw = 0, py = 0; foreach (var p in pad) { float d = Vector2.Distance(p.c, new Vector2(x, z)); float w = 1 - Mathf.Clamp01((d - p.r) / p.w); if (w > pw) { pw = w; py = p.h; } } pw = pw * pw * (3 - 2 * pw); y = Mathf.Lerp(y, py - .06f, pw);
                    H[j, i] = y; D[j, i] = best - bh;
                }
            });
            // Cut the ground under the roadbed using the precise distance
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) if (D[j, i] < 9) { var q = map.Nearest(new Vector3(org + size * i / (N - 1), 0, org + size * j / (N - 1)), 14); if (!q.ok) continue; float dd = q.dist - map.edges[q.edge].half, ry = map.At(q.edge, q.s).y; float t = Mathf.Clamp01((dd - 2.4f) / 6f); t = t * t * (3 - 2 * t); H[j, i] = Mathf.Lerp(ry - (dd < 1.2f ? .42f : .12f), H[j, i], t); }
            var h01 = new float[N, N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) h01[j, i] = Mathf.Clamp01((H[j, i] - minY) / rangeY);
            var td = new TerrainData { heightmapResolution = N, baseMapResolution = 512, alphamapResolution = 512 }; td.size = new Vector3(size, rangeY, size); AssetDatabase.CreateAsset(td, Out + "Ground.asset");
            td.terrainLayers = new[] { ("aerial_grass_rock", 9f, new Color(.64f, .98f, .42f)), ("forrest_ground_01", 5f, Color.white), ("brown_mud_03", 4f, Color.white), ("gravel_floor", 3f, Color.white) }.Select(l => { var t = new TerrainLayer { diffuseTexture = Surf(l.Item1 + "_diff"), tileSize = Vector2.one * l.Item2, diffuseRemapMax = l.Item3, smoothness = 0, metallic = 0 }; AssetDatabase.CreateAsset(t, Out + "L_" + l.Item1 + ".terrainlayer"); return t; }).ToArray();
            td.SetHeights(0, 0, h01); const int A = 512; var am = new float[A, A, 4];
            for (int j = 0; j < A; j++) for (int i = 0; i < A; i++)
            {
                float u = (i + .5f) / A, v = (j + .5f) / A, x = org + size * u, z = org + size * v, d = D[(int)(v * (N - 1)), (int)(u * (N - 1))], sl = td.GetSteepness(u, v), n = Mathf.PerlinNoise(x * .05f, z * .05f);
                float mud = Mathf.Clamp01(1 - (d - .8f) / 2.6f) * .95f + Mathf.Clamp01((sl - 30) / 14) * .8f, forest = Mathf.Clamp01((n - .42f) * 3) * Mathf.Clamp01((d - 10) / 14), grav = 0; foreach (var p in pad) { float dd = Vector2.Distance(p.c, new Vector2(x, z)); grav = Mathf.Max(grav, 1 - Mathf.Clamp01((dd - p.r * .8f) / 2.5f)); } grav *= .8f;
                mud = Mathf.Clamp01(mud) * (1 - grav); forest *= (1 - mud) * (1 - grav); float gr = Mathf.Max(0, 1 - mud - forest - grav); am[j, i, 0] = gr; am[j, i, 1] = forest; am[j, i, 2] = mud; am[j, i, 3] = grav;
            }
            td.SetAlphamaps(0, 0, am); var go = Terrain.CreateTerrainGameObject(td); go.name = "Ground"; go.transform.SetParent(world); go.transform.position = new Vector3(org, minY, org); go.layer = LGround;
            var ter = go.GetComponent<Terrain>(); var mt = new Material(Shader.Find("Example/Ground")); mt.SetColor("_T0", new Color(.64f, .98f, .42f).gamma); AssetDatabase.CreateAsset(mt, Out + "Ground.mat"); ter.materialTemplate = mt; ter.drawInstanced = false; ter.heightmapPixelError = 5; ter.basemapDistance = 2000; ter.shadowCastingMode = ShadowCastingMode.Off; return ter;
        }
        static Texture2D Surf(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/Textures/Surface/" + n + ".jpg");

        // ---------- road materials and meshes ----------
        static Color[] Pixels(string n, int W) { var t = new Texture2D(2, 2, TextureFormat.RGB24, false, n.EndsWith("_nor")); t.LoadImage(File.ReadAllBytes(Root + "Art/Textures/Surface/" + n + ".jpg")); var o = new Color[W * W]; for (int y = 0; y < W; y++) for (int x = 0; x < W; x++) o[y * W + x] = t.GetPixel(x * t.width / W, y * t.height / W); return o; }
        static Texture2D RoadTex(string name, string src, float tiles, Func<float, float, Color, Color> paint)
        {
            const int W = 1024; var a = Pixels(src + "_diff", W); var o = new Texture2D(W, W, TextureFormat.RGB24, false); var c = new Color[W * W];
            for (int y = 0; y < W; y++) for (int x = 0; x < W; x++) { int sx = (int)(x * tiles) % W, sy = (int)(y * tiles) % W; c[y * W + x] = paint((x + .5f) / W, (y + .5f) / W, a[sy * W + sx]); }
            o.SetPixels(c); string p = Out + name + ".png"; File.WriteAllBytes(p, o.EncodeToPNG()); AssetDatabase.ImportAsset(p); var im = (TextureImporter)AssetImporter.GetAtPath(p); im.anisoLevel = 6; im.wrapMode = TextureWrapMode.Repeat; im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_6x6 }); im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static Material mMain, mLocal, mAlley, mPlain, mWalk;
        static Material RoadMat(string n, Texture2D t, string nor, Color tint, float smooth, float puddle, Vector2 scale) { var m = new Material(Shader.Find("Example/Road")); m.SetTexture("_BaseMap", t); m.SetTexture("_BumpMap", Surf(nor)); m.SetColor("_Tint", tint); m.SetFloat("_Smooth", smooth); m.SetFloat("_Puddle", puddle); AssetDatabase.CreateAsset(m, Out + n + ".mat"); return m; }
        static void RoadMaterials()
        {
            Color white = new Color(.86f, .86f, .83f), yel = new Color(.9f, .7f, .2f); float Worn(float u, float v) => .55f + .45f * Mathf.PerlinNoise(u * 60, v * 60);
            Color Line(Color b, Color l, float d, float w, float u, float v) => Mathf.Abs(d) < w ? Color.Lerp(b, l, .85f * Worn(u, v)) : b;
            Color Asph(Color b, float g) { float l = b.grayscale; return Color.Lerp(b, new Color(l, l, l * 1.02f), .7f) * g; }
            // 9 m x 9 m: edge lines and a dashed center marking
            var main = RoadTex("MainRoad", "asphalt_02", 3, (u, v, b) => { float x = u * 9; b = Asph(b, .8f); b = Line(b, white, x - .35f, .06f, u, v); b = Line(b, white, x - 8.65f, .06f, u, v); if (v < .45f) b = Line(b, yel, x - 4.5f, .07f, u, v); return b; });
            var local = RoadTex("LocalRoad", "asphalt_02", 3, (u, v, b) => { float x = u * 7; b = Asph(b, .9f); if (v < .4f) b = Line(b, white, x - 3.5f, .055f, u, v); float e = Mathf.Min(x, 7 - x); float gr = Mathf.PerlinNoise(v * 24, x > 3 ? 7 : 1) * .5f; return Color.Lerp(b, new Color(.36f, .3f, .22f), Mathf.Clamp01((gr - e) * 3) * .8f); });
            var alley = RoadTex("Alley", "concrete_pavement", 2, (u, v, b) => { float l = b.grayscale; return Color.Lerp(b, new Color(l, l * .98f, l * .93f), .6f) * .92f; });
            mMain = RoadMat("MainRoad", main, "asphalt_02_nor", Color.white, .2f, 1, Vector2.one); mLocal = RoadMat("LocalRoad", local, "asphalt_02_nor", Color.white, .18f, 1, Vector2.one); mAlley = RoadMat("Alley", alley, "concrete_pavement_nor", Color.white, .2f, .7f, Vector2.one);
            mPlain = RoadMat("Junction", Surf("asphalt_02_diff"), "asphalt_02_nor", new Color(.74f, .75f, .78f), .2f, 1, Vector2.one); mWalk = RoadMat("Sidewalk", Surf("concrete_pavement_diff"), "concrete_pavement_nor", new Color(.92f, .9f, .86f), .25f, .3f, Vector2.one);
            cat.roadMaterial = mMain; cat.alleyMaterial = mAlley; cat.walkMaterial = mWalk;
            Material M(string n, string sh) { var m = new Material(Shader.Find(sh)); AssetDatabase.CreateAsset(m, Out + n + ".mat"); return m; }
            cat.rainMaterial = M("Rain", "Example/Rain"); var sky = cat.skyMaterial = M("Sky", "Example/Sky");
            foreach (var f in Directory.GetFiles(Root + "Art/Sky", "*.hdr")) { var im = (TextureImporter)AssetImporter.GetAtPath(f); im.mipmapEnabled = false; im.maxTextureSize = 2048; im.wrapMode = TextureWrapMode.Repeat; im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_HDR_6x6 }); im.SaveAndReimport(); }
            Texture2D Sky(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/Sky/" + n + "_2k.hdr"); sky.SetTexture("_A", Sky("kloofendal_48d_partly_cloudy_puresky")); sky.SetTexture("_B", Sky("kloofendal_overcast_puresky"));
        }

        class MB { public List<Vector3> v = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>(); public List<Color32> c = new List<Color32>(); public List<Vector4> m = new List<Vector4>(); }
        static GameObject Emit(MB b, string name, Material m, int layer, bool collider, bool shadow = false)
        {
            if (b.v.Count == 0) return null; var me = new Mesh { name = name, indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; me.SetVertices(b.v); if (b.uv.Count == b.v.Count) me.SetUVs(0, b.uv); if (b.c.Count == b.v.Count) { me.SetColors(b.c); me.SetUVs(1, b.m); }
            me.SetTriangles(b.t, 0); me.RecalculateNormals(); if (b.uv.Count == b.v.Count) me.RecalculateTangents(); me.RecalculateBounds(); AssetDatabase.CreateAsset(me, Out + name + ".asset");
            var g = new GameObject(name) { layer = layer }; g.transform.SetParent(world); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; if (collider) g.AddComponent<MeshCollider>().sharedMesh = me; g.isStatic = true; return g;
        }
        static void RoadMeshes()
        {
            var plain = new MB(); var walk = new MB(); var urban = new HashSet<int> { 0, 1, 2, 3, 4, 5, 6, 7, 9, 10, 11, 12 };
            for (int e = 0; e < map.edges.Count; e++)
            {
                var E = map.edges[e]; var b = new MB(); float s0 = E.trimA, s1 = E.len - E.trimB, uvL = E.half * 2; int n = Mathf.Max(2, Mathf.CeilToInt((s1 - s0) / 1.6f));
                for (int i = 0; i <= n; i++)
                {
                    float s = Mathf.Lerp(s0, s1, i / (float)n); var c = map.At(e, s); var r = MapData.Right(map.Dir(e, s));
                    for (int k = 0; k <= 4; k++) { float x = (k - 2) / 2f; b.v.Add(c + r * x * E.half + Vector3.up * (.05f * (1 - x * x))); b.uv.Add(new Vector2(k / 4f, s / uvL)); }
                    if (i > 0) for (int k = 0; k < 4; k++) { int a = i * 5 + k, p = a - 5; b.t.AddRange(new[] { p, a, a + 1, p, a + 1, p + 1 }); }
                    if (urban.Contains(e)) foreach (int sd in new[] { -1, 1 })
                    {
                        float[,] pr = { { 0, 0 }, { 0, .15f }, { 1.5f, .15f }, { 1.7f, -.25f } }; int bs = walk.v.Count; for (int k = 0; k < 4; k++) { walk.v.Add(c + r * sd * (E.half + pr[k, 0]) + Vector3.up * pr[k, 1]); walk.uv.Add(new Vector2((pr[k, 0] + pr[k, 1]) / 1.5f, s / 1.5f)); }
                        if (i > 0) for (int k = 0; k < 3; k++) { int a = bs + k, p = a - 8; if (sd > 0) walk.t.AddRange(new[] { p, a, a + 1, p, a + 1, p + 1 }); else walk.t.AddRange(new[] { p, a + 1, a, p, p + 1, a + 1 }); }
                    }
                }
                Emit(b, "Road" + e, E.kind == RoadKind.Main ? mMain : E.kind == RoadKind.Local ? mLocal : mAlley, LRoad, true);
            }
            foreach (var nd in map.nodes)
            {
                var arms = nd.edges.Select(i => { var E = map.edges[i]; bool a = map.nodes[E.a] == nd; float s = a ? E.trimA : E.len - E.trimB; return (c: map.At(i, s), d: map.Dir(i, s) * (a ? 1 : -1), h: E.half); }).OrderBy(a => Mathf.Atan2((a.c - nd.pos).x, (a.c - nd.pos).z)).ToList(); var ring = new List<Vector3>();
                for (int i = 0; i < arms.Count; i++)
                {
                    var A = arms[i]; var B = arms[(i + 1) % arms.Count]; Vector3 al = A.c - MapData.Right(A.d) * A.h, ar = A.c + MapData.Right(A.d) * A.h, bl = B.c - MapData.Right(B.d) * B.h; ring.Add(al); ring.Add(ar); float gapAng = Vector3.SignedAngle(A.d, B.d, Vector3.up); if (gapAng < 0) gapAng += 360;
                    Vector3 ctrl = nd.pos; if (gapAng > 25 && gapAng < 155) { float den = A.d.x * B.d.z - A.d.z * B.d.x; float t = ((bl.x - ar.x) * B.d.z - (bl.z - ar.z) * B.d.x) / den; ctrl = ar + A.d * t; } else ctrl = (ar + bl) / 2 + (gapAng >= 155 ? Vector3.zero : Vector3.zero); ctrl.y = nd.pos.y; for (int k = 1; k < 6; k++) { float t = k / 6f; ring.Add((1 - t) * (1 - t) * ar + 2 * t * (1 - t) * ctrl + t * t * bl); }
                }
                int o = plain.v.Count; plain.v.Add(nd.pos + Vector3.up * .05f); plain.uv.Add(new Vector2(nd.pos.x, nd.pos.z) / 3); foreach (var q in ring) { plain.v.Add(q + Vector3.up * .012f); plain.uv.Add(new Vector2(q.x, q.z) / 3); } for (int i = 0; i < ring.Count; i++) plain.t.AddRange(new[] { o, o + 1 + i, o + 1 + (i + 1) % ring.Count });
            }
            Emit(plain, "Junction", mPlain, LRoad, true); Emit(walk, "SidewalkMesh", mWalk, LRoad, true); PotholesAndPaint();
        }
        static void Quad(MB b, Vector3 a, Vector3 c, Vector3 d, Vector3 e, Color32 col, Vector4 m) { int o = b.v.Count; b.v.AddRange(new[] { a, c, d, e }); for (int i = 0; i < 4; i++) { b.c.Add(col); b.m.Add(m); } b.t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
        static void Box(MB b, Vector3 c, Vector3 x, Vector3 y, Vector3 z, Color32 col, float smooth = .2f, float metal = 0, float emis = 0)
        {
            var m = new Vector4(metal, smooth, emis, 0); Vector3 P(int i, int j, int k) => c + x * i + y * j + z * k;
            void F(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { if (Vector3.Dot(Vector3.Cross(q - p, r - p), (p + r) / 2 - c) < 0) Quad(b, p, s, r, q, col, m); else Quad(b, p, q, r, s, col, m); }
            F(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1)); F(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1)); F(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1)); F(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1)); F(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
        }
        static void PotholesAndPaint()
        {
            var b = new MB(); foreach (var h in map.hazards)
            {
                var d = map.Dir(h.edge, h.s); var r = MapData.Right(d); float crown(float lat) { float x = lat / map.edges[h.edge].half; return .05f * (1 - x * x); }
                if (h.bump) { for (int k = 0; k < 8; k++) { var c = h.pos + r * ((k + .5f) / 8 * 2 - 1) * (h.size - .1f); Box(b, c + Vector3.up * .06f, r * (h.size / 8), Vector3.up * .045f, d * .2f, k % 2 == 0 ? new Color32(225, 180, 40, 255) : new Color32(40, 40, 42, 255)); } continue; }
                int o = b.v.Count; float y = crown(h.lat) + .022f; const int n = 14; b.v.Add(h.pos + Vector3.up * y); b.c.Add(new Color32(38, 33, 28, 255)); b.m.Add(new Vector4(0, .35f, 0, 0));
                for (int ring = 0; ring < 2; ring++) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, q = h.size * (ring == 0 ? .72f : 1.12f) * (.82f + .36f * Mathf.PerlinNoise(h.pos.x + Mathf.Cos(a) * 2, h.pos.z + Mathf.Sin(a) * 2)); b.v.Add(h.pos + (r * Mathf.Cos(a) * .85f + d * Mathf.Sin(a) * 1.15f) * q + Vector3.up * y); b.c.Add(ring == 0 ? new Color32(52, 46, 40, 255) : new Color32(98, 95, 91, 255)); b.m.Add(new Vector4(0, .2f, 0, 0)); }
                for (int i = 0; i < n; i++) { int j = (i + 1) % n; b.t.AddRange(new[] { o, o + 1 + j, o + 1 + i, o + 1 + i, o + 1 + j, o + 1 + n + j, o + 1 + i, o + 1 + n + j, o + 1 + n + i }); }
            }
            foreach (var nd in map.nodes.Where(x => x.signal)) foreach (int e in nd.edges) if (map.edges[e].kind != RoadKind.Alley)
            { // zebra crossing and stop line
                var E = map.edges[e]; bool a = map.nodes[E.a] == nd; float sgn = a ? 1 : -1, s0 = a ? E.trimA : E.len - E.trimB; var w = new Color32(225, 225, 218, 255); var m = new Vector4(0, .3f, 0, 0);
                void Stripe(float s, float lat, float hw, float hl) { var c = map.At(e, s); var d = map.Dir(e, s); var r = MapData.Right(d); float x = lat / E.half; c += r * lat + Vector3.up * (.05f * (1 - x * x) + .02f); Quad(b, c - r * hw - d * hl, c - r * hw + d * hl, c + r * hw + d * hl, c + r * hw - d * hl, w, m); }
                for (float lat = -E.half + .6f; lat < E.half - .3f; lat += .95f) Stripe(s0 + sgn * 2.2f, lat, .24f, 1.3f); float side = a ? -1 : 1; for (int k = 0; k < 4; k++) Stripe(s0 + sgn * 4.6f, side * -(k + .5f) / 4 * (E.half - .4f), (E.half - .4f) / 8, .16f);
            }
            Emit(b, "Pothole", cat.vertexMaterial, 0, false).GetComponent<MeshRenderer>().sharedMaterial = DecalMat();
        }
        static Material DecalMat() { var m = new Material(cat.vertexMaterial) { renderQueue = 2010 }; AssetDatabase.CreateAsset(m, Out + "Marking.mat"); return m; }

        // ---------- props ----------
        static GameObject Spawn(string id, Vector3 p, Quaternion q, float s = 1, bool solid = false) { var g = (GameObject)PrefabUtility.InstantiatePrefab(cat.Get(id), world); g.transform.SetPositionAndRotation(p, q); g.transform.localScale = Vector3.one * s; g.isStatic = true; foreach (Transform t in g.transform) t.gameObject.isStatic = true; if (solid) SetLayer(g, LObstacle); return g; }
        static float GroundY(Terrain t, float x, float z) => t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y;
        static void Props(Terrain ter)
        {
            var b = new MB(); var cable = new MB(); Color32 conc = new Color32(168, 165, 158, 255), dark = new Color32(28, 28, 30, 255), steel = new Color32(170, 176, 180, 255), red = new Color32(196, 40, 34, 255), wht = new Color32(232, 232, 226, 255), lamp = new Color32(255, 226, 170, 255); var lamps = new List<Vector3>();
            for (int e = 0; e < map.edges.Count; e++)
            {
                var E = map.edges[e]; if (E.kind == RoadKind.Alley) continue; int side = e % 2 == 0 ? 1 : -1; Vector3? prev = null; float off = E.half + 1.95f;
                for (float s = E.trimA + 6; s < E.len - E.trimB - 4; s += 31)
                {
                    var c = map.At(e, s); var d = map.Dir(e, s); var r = MapData.Right(d) * side; var p = c + r * off; bool clash = map.places.Any(pl => pl.edge == e && pl.side == side && Mathf.Abs(pl.s - s) < 2.2f); if (clash) { p = c + r * (E.half + 1.25f); }
                    p.y = c.y - .3f; Box(b, p + Vector3.up * 3.7f, r * .11f, Vector3.up * 3.7f, d * .11f, conc); Box(b, p + Vector3.up * 6.9f, r * .75f, Vector3.up * .05f, d * .05f, conc); used.Add((new Vector2(p.x, p.z), .8f));
                    var arm = p + Vector3.up * 5.9f - r * 1.1f; Box(b, p + Vector3.up * 5.9f - r * .55f, r * .6f, Vector3.up * .03f, d * .03f, steel); Box(b, arm, r * .32f, Vector3.up * .05f, d * .1f, steel); Box(b, arm - Vector3.up * .055f, r * .26f, Vector3.up * .02f, d * .08f, lamp, .5f, 0, 1.6f); lamps.Add(arm);
                    var co = new GameObject("Pole") { layer = LObstacle }; co.transform.SetParent(world); co.transform.position = p + Vector3.up; var cc = co.AddComponent<CapsuleCollider>(); cc.radius = .16f; cc.height = 3; co.isStatic = true;
                    var topP = p + Vector3.up * 6.98f; if (prev.HasValue) foreach (float o in new[] { -.7f, -.25f, .3f, .7f }) { Vector3 A = prev.Value + r * o, B = topP + r * o, last = A; float sag = .5f + Mathf.Abs(o) * .5f + Rnd(0, .3f); for (int k = 1; k <= 6; k++) { float t = k / 6f; var q = Vector3.Lerp(A, B, t) - Vector3.up * sag * 4 * t * (1 - t); Box(cable, (last + q) / 2, Vector3.Cross(Vector3.up, (q - last).normalized) * .013f, Vector3.up * .013f, (q - last) / 2, dark); last = q; } } prev = topP;
                }
                // Guard rails and signs on sharp bends
                for (int i = 8; i < E.p.Length - 8; i++)
                {
                    Vector3 d0 = (E.p[i] - E.p[i - 4]).normalized, d1 = (E.p[i + 4] - E.p[i]).normalized; float ang = Vector3.SignedAngle(d0, d1, Vector3.up); float rad = E.step * 4 / Mathf.Max(.001f, Mathf.Abs(ang) * Mathf.Deg2Rad); if (rad > 34 || E.p[i].y < 9) continue;
                    var c = E.p[i]; var c2 = E.p[i + 1]; int sd = ang > 0 ? -1 : 1; var r = MapData.Right(d1) * sd; var r2 = MapData.Right((E.p[Mathf.Min(E.p.Length - 1, i + 2)] - c2).normalized) * sd; if (map.Nearest(c + r * (E.half + .9f)).edge != e || map.places.Any(pl => pl.edge == e && pl.side == sd && Mathf.Abs(pl.s - i * E.step) < 7)) continue;
                    Vector3 A = c + r * (E.half + .7f), B = c2 + r2 * (E.half + .7f); var dd = (B - A) / 2; Box(b, (A + B) / 2 + Vector3.up * .55f, r * .03f, Vector3.up * .15f, dd * 1.02f, i % 6 < 3 ? wht : red, .45f, .3f); if (i % 2 == 0) Box(b, A + Vector3.up * .25f, r * .05f, Vector3.up * .45f, dd.normalized * .05f, steel);
                    var w = new GameObject("Fence") { layer = LObstacle }; w.transform.SetParent(world); w.transform.SetPositionAndRotation((A + B) / 2 + Vector3.up * .4f, Quaternion.LookRotation(dd)); var bc = w.AddComponent<BoxCollider>(); bc.size = new Vector3(.12f, 1.1f, dd.magnitude * 2.1f); w.isStatic = true;
                    if (i % 8 == 0) { var q = A + r * .35f; Box(b, q + Vector3.up * .8f, r * .03f, Vector3.up * .9f, d1 * .03f, steel); for (int k = -1; k <= 1; k++) Box(b, q + Vector3.up * (1.55f) + d1 * k * .24f, r * .02f, Vector3.up * .28f, d1 * .115f, k % 2 == 0 ? red : wht, .5f, 0, .15f); }
                }
            }
            Emit(b, "Props", cat.vertexMaterial, 0, false, true); Emit(cable, "Cable", cat.vertexMaterial, 0, false); map.lamps = lamps.ToArray();
            foreach (var nd in map.nodes.Where(n => n.signal)) foreach (int e in nd.edges) if (map.edges[e].kind != RoadKind.Alley)
            {
                var E = map.edges[e]; bool a = map.nodes[E.a] == nd; float s = a ? E.trimA + 1 : E.len - E.trimB - 1; int dir = a ? -1 : 1; var d = map.Dir(e, s) * dir; var p = map.Lane(e, s, dir, E.half + .7f); var g = new GameObject("Lamp_" + map.nodes.IndexOf(nd) + "_" + e); g.transform.SetParent(world); g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-d));
                var m = new MB(); Box(m, new Vector3(0, 1.7f, 0), Vector3.right * .06f, Vector3.up * 1.7f, Vector3.forward * .06f, new Color32(60, 62, 64, 255)); Box(m, new Vector3(0, 3.1f, .1f), Vector3.right * .19f, Vector3.up * .5f, Vector3.forward * .1f, dark); var body = Emit(m, "BodyLight" + e + "_" + (a ? 0 : 1), cat.vertexMaterial, 0, false, true); body.transform.SetParent(g.transform, false); body.isStatic = false;
                for (int k = 0; k < 3; k++) { var l = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.DestroyImmediate(l.GetComponent<Collider>()); l.name = "MKH"[k].ToString(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0, 3.42f - k * .32f, .2f); l.transform.localScale = new Vector3(.24f, .24f, .08f); l.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
            }
            foreach (var pl in map.places.ToArray())
            {
                var E = map.edges[pl.edge]; var d = map.Dir(pl.edge, pl.s); var r = MapData.Right(d) * pl.side; Vector3 At(float along, float o) { var q = map.At(pl.edge, pl.s) + d * along + r * (E.half + o); q.y += .05f; return q; }
                if (pl.kind == PlaceKind.Workshop) { for (int i = 0; i < 4; i++) Spawn("p_old_tyre", At(1.9f + (i % 2) * .1f, 1.4f) + Vector3.up * (.02f + i * .2f), Quaternion.Euler(90, i * 40, 0)); Spawn("p_tire_pump", At(-1.7f, 1.2f), Quaternion.identity); Sign(pl, "TIRE REPAIR"); }
                if (pl.kind == PlaceKind.Stall) { Spawn("p_plastic_monobloc_chair_01", At(-2.6f, 1.1f), Quaternion.Euler(0, Rnd(0, 360), 0)); Spawn("p_plastic_monobloc_chair_01", At(2.7f, 1.2f), Quaternion.Euler(0, Rnd(0, 360), 0)); if (pl.bottle) for (int i = 0; i < 2; i++) Spawn("p_plastic_jerrycan", At(1.6f + i * .35f, .9f), Quaternion.LookRotation(r)); }
                if (pl.kind == PlaceKind.Market) { Spawn("p_sack", At(2.2f, 1), Quaternion.identity); Spawn("p_plastic_crate_02", At(-2.1f, 1), Quaternion.Euler(0, 20, 0)); Spawn("p_umbrella", At(3.2f, 1.6f), Quaternion.identity); }
            }
        }
        static void Sign(Place pl, string text) { var d = map.Dir(pl.edge, pl.s); var r = MapData.Right(d) * pl.side; var g = new GameObject("Board"); g.transform.SetParent(world); g.transform.SetPositionAndRotation(map.At(pl.edge, pl.s) + r * (map.edges[pl.edge].half + 1.5f) + Vector3.up * 2.75f, Quaternion.LookRotation(r)); map.signs.Add(new SignText { pos = g.transform.position, rot = g.transform.rotation, text = text }); UnityEngine.Object.DestroyImmediate(g); }

        static void Trees(Terrain ter)
        {
            string[] low = { "n_mango_tree", "n_rain_tree", "n_coconut_palm", "n_banana_plant" }, high = { "n_rain_tree", "n_mango_tree", "n_bamboo_clump", "n_rain_tree" }; int made = 0;
            for (int t = 0; t < 9000 && made < 560; t++)
            {
                float x = Rnd(-Half - 60, Half + 60), z = Rnd(-Half - 40, Half + 80); var q = map.Nearest(new Vector3(x, 0, z), 90); if (!q.ok) continue; float d = q.dist - map.edges[q.edge].half; if (d < 3.4f || (d > 34 && R.NextDouble() < .72) || (TeaZone(x, z) || RiceZone(x, z)) && d > 6) continue; if (!Free(new Vector2(x, z), 2.6f)) continue;
                bool clear = false; foreach (var u in used) if ((u.p - new Vector2(x, z)).magnitude < 4) clear = true; if (clear) continue; float y = GroundY(ter, x, z); var set = y > 30 ? high : low; var g = Spawn(set[R.Next(4)], new Vector3(x, y - .1f, z), Quaternion.Euler(0, Rnd(0, 360), 0), Rnd(.75f, 1.2f)); used.Add((new Vector2(x, z), 2.4f)); made++;
                if (d < 9) { var c = new GameObject("Trunk") { layer = LObstacle }; c.transform.SetParent(g.transform, false); c.transform.localPosition = Vector3.up; var cc = c.AddComponent<CapsuleCollider>(); cc.radius = .28f; cc.height = 3; }
            }
            int gr = 0; for (int t = 0; t < 4000 && gr < 900; t++) { int e = R.Next(map.edges.Count); var E = map.edges[e]; float s = Rnd(8, E.len - 8); int sd = R.Next(2) * 2 - 1;  var c = map.At(e, s) + MapData.Right(map.Dir(e, s)) * sd * (E.half + Rnd(1.1f, 5)); if (used.Any(u => (u.p - new Vector2(c.x, c.z)).sqrMagnitude < u.r * u.r) || map.Nearest(c).dist < map.edges[map.Nearest(c).edge].half + 1) continue; var g = Spawn(R.NextDouble() < .06 ? "n_boulders" : "n_grass_clump", new Vector3(c.x, GroundY(ter, c.x, c.z) - .05f, c.z), Quaternion.Euler(0, Rnd(0, 360), 0), Rnd(.6f, 1.2f)); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; gr++; }
            Debug.Log($"EXAMPLE trees {made}, grass {gr}");
        }
        static bool TeaZone(float x, float z) => (x > 40 && x < 460 && z > -10 && z < 300 && Mathf.PerlinNoise(x * .006f + 3, z * .006f + 8) > .36f) || (x > -420 && x < -120 && z > 60 && z < 250 && Mathf.PerlinNoise(x * .007f, z * .007f) > .46f);
        /// <summary>Tea rows following the contour, merged per cell so they are cheap to draw.</summary>
        static bool RiceZone(float x, float z) => z < -115 && Mathf.PerlinNoise(x * .0085f + 21, z * .0085f + 4) > .40f && Mathf.Abs(x % 19) > .9f && Mathf.Abs(z % 27) > 1.1f;
        static void Crops(Terrain ter, string name, Func<float, float, bool> zone, float gap, float z0, float z1, float tall, Texture2D tex)
        {
            const float cell = 105; int parts = 0, rows = 0; var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetTexture("_BaseMap", tex); mat.SetFloat("_Smoothness", .1f); AssetDatabase.CreateAsset(mat, Out + name + ".mat");
            for (float cx = -Half; cx < Half; cx += cell) for (float cz = z0; cz < z1; cz += cell)
            {
                var b = new MB(); for (float z = cz; z < cz + cell; z += gap)
                {
                    int run = 0; for (float x = cx; x <= cx + cell; x += 2.4f)
                    {
                        float zz = z + Mathf.Sin(x * .04f) * 5; bool ok = zone(x, zz); if (ok) { var q = map.Nearest(new Vector3(x, 0, zz), 14); ok = !q.ok || q.dist > map.edges[q.edge].half + 3.2f; } if (ok) foreach (var u in used) if ((u.p - new Vector2(x, zz)).sqrMagnitude < (u.r + .8f) * (u.r + .8f)) { ok = false; break; } if ((int)((x + 1000) / 26) % 5 == 0 && (x + 1000) % 26 < 2.6f) ok = false;
                        if (!ok) { run = 0; continue; } float y = GroundY(ter, x, zz), h = (.72f + .16f * Mathf.PerlinNoise(x * .8f, z)) * tall; float[,] pr = { { -.62f * gap / 1.75f, -.15f }, { -.55f * gap / 1.75f, h * .72f }, { -.2f * gap / 1.75f, h }, { .2f * gap / 1.75f, h }, { .55f * gap / 1.75f, h * .72f }, { .62f * gap / 1.75f, -.15f } }; for (int k = 0; k < 6; k++) { b.v.Add(new Vector3(x, y + pr[k, 1], zz + pr[k, 0])); b.uv.Add(new Vector2(x / 2.2f, k * .32f + z)); }
                        if (run > 0) for (int k = 0; k < 5; k++) { int a = b.v.Count - 6 + k, p = a - 6; b.t.AddRange(new[] { p, p + 1, a + 1, p, a + 1, a }); } run++;
                    }
                    rows++;
                }
                if (b.t.Count > 0) { var g = Emit(b, name + parts++, mat, 0, false); g.AddComponent<LODGroup>().SetLODs(new[] { new LOD(.06f, new Renderer[] { g.GetComponent<MeshRenderer>() }) }); g.GetComponent<LODGroup>().RecalculateBounds(); }
            }
            Debug.Log($"EXAMPLE tile {name} {parts}");
        }
        static Texture2D TeaTex(string name, Color leaf, float spread)
        {
            const int W = 256; var c = new Color[W * W]; for (int i = 0; i < c.Length; i++) c[i] = leaf * .39f; for (int k = 0; k < 2600; k++) { float x = Rnd(0, W), y = Rnd(0, W), a = 1.57f + Rnd(-.5f, .5f) * spread, L = Rnd(5, 11) * (spread < 1 ? 1.7f : 1), w = Rnd(1.6f, 3.2f), br = Rnd(.5f, 1.15f); var col = new Color(leaf.r * br, leaf.g * br, leaf.b * br); for (float t = -1; t <= 1; t += .12f) for (float u = -1; u <= 1; u += .34f) { float ww = w * (1 - t * t); int px = ((int)(x + Mathf.Cos(a) * t * L - Mathf.Sin(a) * u * ww) % W + W) % W, py = ((int)(y + Mathf.Sin(a) * t * L + Mathf.Cos(a) * u * ww) % W + W) % W; c[py * W + px] = Color.Lerp(col, col * 1.25f, u * .5f + .5f); } }
            var tx = new Texture2D(W, W, TextureFormat.RGB24, false); tx.SetPixels(c); string p = Out + name + "_tex.png"; File.WriteAllBytes(p, tx.EncodeToPNG()); AssetDatabase.ImportAsset(p); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        // ---------- checks of the rules in PRD chapter 9 ----------
        static void Validate()
        {
            for (int e = 0; e < map.edges.Count; e++)
            {
                var E = map.edges[e]; float g = 0, rad = 999; for (int i = 4; i < E.p.Length; i++) { var d = E.p[i] - E.p[i - 4]; g = Mathf.Max(g, Mathf.Abs(d.y) / new Vector2(d.x, d.z).magnitude); if (i > 8 && i < E.p.Length - 4) rad = Mathf.Min(rad, E.step * 4 / Mathf.Max(.0001f, Vector3.Angle(E.p[i] - E.p[i - 4], E.p[i + 4] - E.p[i]) * Mathf.Deg2Rad)); }
                Debug.Log($"EXAMPLE road {e:00} {E.name} {E.kind} {E.len:F0} m, max slope {g:P0}, min radius {rad:F0} m"); if (g > .175f) Debug.LogError($"EXAMPLE FAILED slope of edge {e}: {g:P0}"); if (rad < 8) Debug.LogError($"EXAMPLE FAILED road radius {e}: {rad:F1}");
            }
            int bad = 0; var P = map.places; for (int x = 0; x < map.edges.Count; x++) for (int i = 0; i < P.Count; i += 7) for (int j = 3; j < P.Count; j += 11) if (P[i].edge != x && P[j].edge != x && !map.Plan(map.PosOf(P[i]), map.PosOf(P[j]), true, x).ok) bad++;
            if (bad > 0) Debug.LogError($"EXAMPLE FAILED {bad} pairs cut off when one edge is closed"); else Debug.Log("EXAMPLE passed: every destination stays connected when one edge is closed");
            var fuel = P.Where(p => p.kind == PlaceKind.GasStation || p.bottle).ToList(); float worst = 0; for (int e = 0; e < map.edges.Count; e++) for (float s = 0; s < map.edges[e].len; s += 25) worst = Mathf.Max(worst, fuel.Min(f => map.Plan(new RoadPos { ok = true, edge = e, s = s }, map.PosOf(f), true).length)); Debug.Log($"EXAMPLE farthest distance to a fuel seller {worst:F0} m");
        }
    }
}
