using System;
using System.Collections.Generic;
using System.IO;
using Example.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Characters.EditorTools
{
    /// <summary>Photo studio: renders characters from several angles to Captures/table_*.png for checking by eye.</summary>
    public static class Turntable
    {
        const int Size = 640;
        static Camera cam; static RenderTexture rt;

        static void Studio()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f); RenderSettings.ambientEquatorColor = new Color(0.62f, 0.60f, 0.62f); RenderSettings.ambientGroundColor = new Color(0.42f, 0.40f, 0.38f);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1f, 0.95f, 0.86f); sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(44f, 150f, 0f);
            cam = new GameObject("Camera").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.72f, 0.78f); cam.fieldOfView = 30f; cam.nearClipPlane = 0.1f;
            rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>The Editor only computes skinning once per frame, so each photo uses a frozen copy.</summary>
        static List<(SkinnedMeshRenderer, GameObject)> Freeze()
        {
            var list = new List<(SkinnedMeshRenderer, GameObject)>(); var block = new MaterialPropertyBlock();
            foreach (var skin in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                var mesh = new Mesh(); skin.BakeMesh(mesh, true); var go = new GameObject("Frozen", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(skin.transform, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = skin.sharedMaterial; skin.GetPropertyBlock(block); r.SetPropertyBlock(block); skin.enabled = false; list.Add((skin, go));
            }
            return list;
        }

        /// <summary>Contact sheet: one row per step, one column per angle.</summary>
        static void Sheet(string file, int rows, (float yaw, float pitch)[] views, Func<int, (Vector3 aim, float dist)> setup)
        {
            var tex = new Texture2D(Size * views.Length, Size * rows, TextureFormat.RGB24, false);
            for (int r = 0; r < rows; r++)
            {
                var (aim, dist) = setup(r); var frozen = Freeze();
                for (int c = 0; c < views.Length; c++)
                {
                    Quaternion q = Quaternion.Euler(views[c].pitch, views[c].yaw, 0f); cam.transform.SetPositionAndRotation(aim - q * Vector3.forward * dist, q);
                    cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, Size, Size), c * Size, (rows - 1 - r) * Size);
                }
                foreach (var (skin, copy) in frozen) { skin.enabled = true; UnityEngine.Object.DestroyImmediate(copy.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(copy); }
            }
            tex.Apply(); Directory.CreateDirectory("Captures"); File.WriteAllBytes($"Captures/table_{file}.png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("EXAMPLE PHOTO " + file);
        }

        static readonly (float, float)[] Four = { (180f, 6f), (215f, 8f), (90f, 5f), (0f, 14f) };

        static GameObject Rig(string prefab, Palette palette)
        {
            var go = (GameObject)UnityEngine.Object.Instantiate(Resources.Load("Characters/" + prefab)); if (palette == null) return go;
            var skin = go.GetComponent<SkinnedMeshRenderer>(); skin.sharedMesh = UnityEngine.Object.Instantiate(skin.sharedMesh); MeshPainter.Paint(skin.sharedMesh, palette); return go;
        }

        static void Kittens()
        {
            var ids = new[] { "otter", "tapir", "turtle", "hornbill", "proboscis", "dolphin" }; GameObject last = null;
            Sheet("npc", 6, new[] { (180f, 6f), (222f, 8f), (90f, 5f), (10f, 12f) }, i => { if (last != null) UnityEngine.Object.DestroyImmediate(last); last = Rig("npc_" + ids[i], null); return (new Vector3(0f, 0.92f, 0f), 4.4f); });
            UnityEngine.Object.DestroyImmediate(last);
            var row = new List<GameObject>(); var all = Example.Core.KittenIds.All;
            Sheet("cat", 6, new[] { (180f, 8f) }, r =>
            {
                foreach (var g in row) UnityEngine.Object.DestroyImmediate(g); row.Clear();
                for (int k = 0; k < 5; k++) { var look = Coats.Kitten(all[r * 5 + k]); var g = Rig("kitten", look.palette); g.transform.position = Vector3.right * (2 - k) * 0.95f; row.Add(g);
                    var a = new GameObject("acc", typeof(MeshFilter), typeof(MeshRenderer)); a.transform.SetParent(g.transform, false); var m = UnityEngine.Object.Instantiate(Resources.Load<Mesh>("Characters/acc_" + look.accessory)); MeshPainter.Paint(m, look.palette); a.GetComponent<MeshFilter>().sharedMesh = m; a.GetComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("Characters/Fur"); }
                return (new Vector3(0f, 0.42f, 0f), 9.2f);
            });
            foreach (var g in row) UnityEngine.Object.DestroyImmediate(g);
        }

        public static void Bind()
        {
            Studio(); var go = (GameObject)UnityEngine.Object.Instantiate(Resources.Load("Characters/hero")); go.transform.rotation = Quaternion.identity;
            var skin = go.GetComponent<SkinnedMeshRenderer>(); skin.sharedMesh = UnityEngine.Object.Instantiate(skin.sharedMesh); MeshPainter.Paint(skin.sharedMesh, Coats.Hero("orange"));
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("happy") || t.name == "mouth") t.localScale = Vector3.zero;
            Sheet("ikat", 1, Four, _ => (new Vector3(0f, 0.95f, 0f), 4.6f));
            UnityEngine.Object.DestroyImmediate(go);
            go = (GameObject)UnityEngine.Object.Instantiate(Resources.Load("Characters/canopy")); skin = go.GetComponent<SkinnedMeshRenderer>(); skin.sharedMesh = UnityEngine.Object.Instantiate(skin.sharedMesh); MeshPainter.Paint(skin.sharedMesh, Coats.CanopyFor("caramel"));
            Sheet("canopy", 1, new[] { (180f, 5f), (40f, -25f), (90f, 5f), (0f, 10f) }, _ => (new Vector3(0f, 4f, 0f), 13f));
            UnityEngine.Object.DestroyImmediate(go);
            var names = new[] { "board_coconut", "board_watermelon", "board_fish", "board_cloud", "board_wood", "hat_courier_cap", "hat_caping", "hat_leaf_crown", "hat_pilot_goggles", "package" };
            var made = new GameObject[1]; Kittens();
            Sheet("gear", names.Length, new[] { (200f, 35f), (0f, 50f), (90f, 5f) }, i =>
            {
                if (made[0] != null) UnityEngine.Object.DestroyImmediate(made[0]); made[0] = new GameObject(names[i], typeof(MeshFilter), typeof(MeshRenderer)); var m = Resources.Load<Mesh>("Characters/" + names[i]);
                made[0].GetComponent<MeshFilter>().sharedMesh = m; made[0].GetComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("Characters/Gear"); return (m.bounds.center, m.bounds.size.magnitude * 2.1f);
            });
        }

        sealed class FakeReadout : IGlideReadout
        {
            public GlideState s; public GlideTuning tuning;
            public GlideState State => s; public GlideTuning Tuning => tuning; public float Progress => 0f; public int Combo => 0; public int Fish => 0; public bool Paused => false;
        }

        /// <summary>All main poses with a made-up state, simulated at 60 steps per second.</summary>
        /// <summary>Time to create characters, written to the log.</summary>
        public static void Speed()
        {
            var f = new CharacterFactory(); var root = new GameObject("Test").transform; var clock = System.Diagnostics.Stopwatch.StartNew(); double Lap() { double t = clock.Elapsed.TotalMilliseconds; clock.Restart(); return t; }
            for (int i = 0; i < 3; i++)
            {
                var p = (HeroView)f.CreatePlayer(root); p.Build(); double player = Lap(); foreach (var id in NpcIds.All) f.CreateNpc(id, root); double npc = Lap(); foreach (var id in KittenIds.All) f.CreateKitten(id, root); double kitten = Lap();
                Debug.Log($"EXAMPLE TIME round {i}: Hero {player:0.0} ms, 6 NPCs {npc:0.0} ms, 30 kittens {kitten:0.0} ms");
            }
        }

/// <summary>Time sequences: splash and shake, canopy opening, folding, and the package handover.</summary>
        public static void Sequences()
        {
            Studio(); var read = new FakeReadout { tuning = ScriptableObject.CreateInstance<GlideTuning>() }; const float dt = 1f / 60f;
            var view = new GameObject("Hero").AddComponent<HeroView>(); view.Build(); view.Bind(read); float clock = 0f; Action<float> drive = null; NpcView npc = null;
            void To(float t) { while (clock < t) { clock += dt; drive(clock); view.Tick(dt); if (npc != null) npc.Tick(dt); } }
            void Strip(string file, float[] times, float yaw, float pitch, Vector3 aim, float dist)
            {
                clock = 0f; var tex = new Texture2D(Size * times.Length, Size, TextureFormat.RGB24, false); Quaternion q = Quaternion.Euler(pitch, yaw, 0f); cam.transform.SetPositionAndRotation(aim - q * Vector3.forward * dist, q);
                for (int i = 0; i < times.Length; i++) { To(times[i]); var frozen = Freeze(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, Size, Size), i * Size, 0); foreach (var (skin, copy) in frozen) { skin.enabled = true; UnityEngine.Object.DestroyImmediate(copy); } }
                tex.Apply(); File.WriteAllBytes($"Captures/sequence_{file}.png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex); Debug.Log("EXAMPLE PHOTO sequence " + file);
            }
            var air = new GlideState { mode = GlideMode.Glide, speed = 24f, pitch = -55f, canopy = 1f }; read.s = air; for (int i = 0; i < 60; i++) view.Tick(dt);
            drive = t => { read.s = new GlideState { mode = GlideMode.Surf, speed = 12f, stun = Mathf.Max(0f, 0.6f - t), canopy = Mathf.Max(0f, 1f - t / 0.3f), overWater = true }; };
            Strip("splash", new[] { 0.03f, 0.08f, 0.17f, 0.32f, 0.38f, 0.44f, 0.7f, 1.6f }, 25f, 12f, new Vector3(0f, 1.1f, 0f), 6.5f);
            drive = t => { read.s = t < 0.35f ? new GlideState { mode = GlideMode.Launch, speed = 20f, pitch = 10f - t * 60f } : new GlideState { mode = GlideMode.Glide, speed = 18f, pitch = -6f, canopy = Mathf.Clamp01((t - 0.35f) / 0.35f) }; };
            Strip("open", new[] { 0.3f, 0.42f, 0.5f, 0.58f, 0.68f, 0.8f, 0.95f, 1.6f }, 0f, 14f, new Vector3(0f, 3.4f, 0f), 15f);
            drive = t => { read.s = new GlideState { mode = GlideMode.Surf, speed = 16f, canopy = Mathf.Max(0f, 1f - t / 0.3f), overWater = true }; };
            Strip("fold", new[] { 0.03f, 0.1f, 0.18f, 0.25f, 0.32f, 0.42f, 0.6f, 1f }, 0f, 14f, new Vector3(0f, 2.6f, 0f), 12f);
            view.ResetPose(); view.AddPassenger("stripes"); read.s = new GlideState { mode = GlideMode.Finished }; var go = new GameObject("Otter"); npc = go.AddComponent<NpcView>(); npc.Build("otter"); go.transform.SetPositionAndRotation(new Vector3(2.6f, 0f, 3.6f), Quaternion.LookRotation(new Vector3(-2.6f, 0f, -3.6f)));
            view.PlayFinish(go.transform.position); bool given = false; drive = t => { if (!given && t >= 0.9f) { given = true; npc.ReceivePackage(); } };
            Strip("deliver", new[] { 0.2f, 0.5f, 0.72f, 0.95f, 1.15f, 1.4f, 1.8f, 2.6f }, 165f, 12f, new Vector3(1.4f, 1f, 1.8f), 11f);
            UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(view.gameObject);
        }

        public static void Poses()
        {
            Studio(); var read = new FakeReadout { tuning = ScriptableObject.CreateInstance<GlideTuning>() };
            var view = new GameObject("Hero").AddComponent<HeroView>(); view.Build(); view.Bind(read);
            void Run(float seconds, GlideState s) { read.s = s; for (float t = 0f; t < seconds; t += 1f / 60f) { read.s.modeTime += 1f / 60f; view.Tick(1f / 60f); foreach (var k in view.GetComponentsInChildren<KittenView>()) k.Tick(1f / 60f); } }
            GlideState Surf(float steer = 0f, bool press = false) => new GlideState { mode = GlideMode.Surf, speed = 16f, steer = steer, bank = steer * 40f, diving = press, overWater = true };
            GlideState Air(GlideMode m, float pitch, float steer = 0f, float v = 14f) => new GlideState { mode = m, speed = v, steer = steer, bank = steer * 40f, pitch = pitch, canopy = m == GlideMode.Launch ? 0f : 1f, diving = m == GlideMode.Dive };
            var steps = new (string, Action)[]
            {
                ("neutral", () => Run(1.2f, Surf())), ("turn", () => Run(1f, Surf(1f))), ("press", () => Run(0.9f, Surf(0f, true))), ("jump", () => Run(0.25f, Air(GlideMode.Launch, 25f))),
                ("hang", () => Run(2f, Air(GlideMode.Glide, -5f))), ("air turn", () => Run(1.2f, Air(GlideMode.Glide, -5f, 1f))), ("dive", () => Run(1f, Air(GlideMode.Dive, -46f, 0f, 30f))), ("swing", () => Run(0.5f, Air(GlideMode.Swoop, 30f, 0f, 24f))),
                ("splash", () => { var s = Surf(); s.stun = 0.6f; Run(0.55f, s); }), ("loaf", () => { view.AddPassenger("stripes"); view.AddPassenger("grey"); view.AddPassenger("honey"); var s = Surf(); s.speed = 11f; Run(7f, s); })
            };
            var views = new[] { (0f, 14f), (150f, 8f), (270f, 6f) };
            Sheet("pose", steps.Length, views, i => { steps[i].Item2(); return i >= 4 && i < 8 ? (new Vector3(0f, 1.35f, 0f), 6.2f) : (new Vector3(0f, 0.95f, 0f), 5f); });
            Run(2f, Air(GlideMode.Glide, -5f)); Sheet("hang", 1, new[] { (0f, 11f), (150f, 5f), (270f, 6f) }, _ => (new Vector3(0f, 3.6f, 0f), 15f));
            view.PlayIdle(); read.s = default; for (int i = 0; i < 120; i++) view.Tick(1f / 60f);
            Sheet("relaxed", 1, new[] { (180f, 8f), (215f, 8f), (90f, 8f) }, _ => (new Vector3(0f, 0.95f, 0f), 5f));
            var furs = new[] { "orange", "grey", "black", "white", "calico", "siam" }; var hats = new[] { "none", "courier_cap", "caping", "leaf_crown", "pilot_goggles", "none" }; var boards = new[] { "coconut", "watermelon", "fish", "cloud", "wood", "coconut" }; var wings = new[] { "caramel", "strawberry", "matcha", "sky", "sunset", "batik" };
            Sheet("costumes", 6, new[] { (180f, 8f), (20f, 10f) }, i => { view.SetCosmetics(new CosmeticLoadout { fur = furs[i], hat = hats[i], board = boards[i], canopy = wings[i] }); for (int k = 0; k < 75; k++) view.Tick(1f / 60f); return (new Vector3(0f, 1.15f, 0f), 6f); });
            view.ResetPose(); Sheet("wings", 6, new[] { (180f, -8f), (20f, 14f) }, i => { view.SetCosmetics(new CosmeticLoadout { fur = furs[i], hat = hats[i], board = boards[i], canopy = wings[i] }); Run(1.5f, Air(GlideMode.Glide, -5f)); return (new Vector3(0f, 3.6f, 0f), 15f); });
            UnityEngine.Object.DestroyImmediate(view.gameObject);
        }
    }
}
