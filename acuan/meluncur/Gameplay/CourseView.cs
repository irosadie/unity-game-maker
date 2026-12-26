using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Gameplay
{
    /// <summary>Gambar rintangan dan cincin turbo, dirakit saat berjalan dengan bahan toon bersama.</summary>
    public sealed partial class CourseView : MonoBehaviour
    {
        const float ViewBehind = 20f, ViewAhead = 320f;
        readonly List<Transform> views = new List<Transform>();
        readonly Dictionary<CourseKind, Mesh> meshes = new Dictionary<CourseKind, Mesh>();
        PlayerController player;
        CourseField course;
        Material material, glow, portal;
        Mesh disc, arrows;
        Material arrowGlow;
        const int Variants = 4;
        readonly Mesh[] rocks = new Mesh[Variants], logs = new Mesh[Variants], lotus = new Mesh[2];
        readonly Material[] barks = new Material[Variants];
        Mesh rockFoam, logFoam;
        Material stone, leaves, foam, balloonSkin;
        Mesh balloon;
        /// <summary>Model balon setinggi 1 dengan titik nol di tengah.</summary>
        const float BalloonHeight = 4.6f;

        static Mesh Scan(string name) => Resources.Load<Mesh>("World/Scan/" + name);
        static Material ScanMaterial(string name) => Resources.Load<Material>("World/Scan/" + name);

        public void Build(CourseField field, PlayerController owner)
        {
            course = field; player = owner;
            material = new Material(Resources.Load<Material>("AcuanToon"));
            glow = new Material(material); glow.SetFloat("_Emission", 0.25f);
            portal = new Material(Resources.Load<Shader>("AcuanPortal"));
            disc = Disc(2.7f);
            arrows = Arrows();
            arrowGlow = new Material(material); arrowGlow.SetFloat("_Emission", 0.8f);
            meshes[CourseKind.Ramp] = Ramp();
            stone = ScanMaterial("batu_basah"); leaves = ScanMaterial("teratai");
            balloon = Scan("balon_0"); balloonSkin = ScanMaterial("balon");
            foam = new Material(Resources.Load<Shader>("AcuanFoam"));
            PreparePowerLine();
            for (int i = 0; i < Variants; i++)
            {
                rocks[i] = Scan("batu_rintang_" + i);
                // Selang-seling batang berakar dan dahan ramping.
                bool branch = i == 3;
                logs[i] = Scan(branch ? "dahan_rintang_0" : "batang_rintang_" + (i % 2));
                barks[i] = ScanMaterial(branch ? "dahan_basah" : "batang_basah");
            }
            for (int i = 0; i < lotus.Length; i++) lotus[i] = Scan("teratai_rintang_" + i);
            rockFoam = NaturalMeshes.Foam(0f, 0.6f, 1.9f);
            logFoam = NaturalMeshes.Foam(3.2f, 0.3f, 1.5f);
            meshes[CourseKind.Ring] = Ring();
            foreach (var item in course.Items)
            {
                var go = new GameObject(item.kind.ToString());
                go.transform.SetParent(transform, false);
                // Batang kayu digambar separuh tenggelam.
                go.transform.position = item.position + Vector3.down * (item.kind == CourseKind.Log ? 0.18f : 0f);
                go.transform.rotation = Quaternion.Euler(0f, item.yaw, 0f);
                if (item.kind == CourseKind.Rock) go.transform.localScale = new Vector3(item.halfWidth, item.halfHeight, item.halfDepth);
                if (item.kind == CourseKind.Rock) go.transform.rotation = Quaternion.Euler(0f, item.position.z * 37f, 0f);
                if (item.kind == CourseKind.MarkerBall)
                {
                    BuildPowerLine(go.transform);
                    go.SetActive(false);
                    views.Add(go.transform);
                    continue;
                }
                bool natureItem = item.kind == CourseKind.Rock || item.kind == CourseKind.Log;
                int variant = views.Count % Variants;
                Mesh mesh; Material look;
                switch (item.kind)
                {
                    case CourseKind.Rock: mesh = rocks[variant]; look = stone; break;
                    case CourseKind.Log: mesh = logs[variant]; look = barks[variant]; break;
                    case CourseKind.Weed: mesh = lotus[variant % lotus.Length]; look = leaves; break;
                    case CourseKind.Balloon: mesh = balloon; look = balloonSkin; go.transform.localScale = Vector3.one * BalloonHeight; break;
                    default: mesh = meshes[item.kind]; look = item.kind == CourseKind.Ring ? glow : material; break;
                }
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = look;
                if (natureItem)
                {
                    // Buih di garis air; letaknya sama dengan garis basah pada shader.
                    var wash = new GameObject("Buih");
                    wash.transform.SetParent(go.transform, false);
                    wash.transform.localPosition = new Vector3(0f, item.kind == CourseKind.Rock ? -0.57f : -0.15f, 0f);
                    wash.AddComponent<MeshFilter>().sharedMesh = item.kind == CourseKind.Rock ? rockFoam : logFoam;
                    var r = wash.AddComponent<MeshRenderer>();
                    r.sharedMaterial = foam; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (item.kind == CourseKind.Ring)
                {
                    var inside = new GameObject("Portal");
                    inside.transform.SetParent(go.transform, false);
                    inside.AddComponent<MeshFilter>().sharedMesh = disc;
                    inside.AddComponent<MeshRenderer>().sharedMaterial = portal;
                    var halo = new GameObject("Serpihan");
                    halo.transform.SetParent(go.transform, false);
                    halo.AddComponent<MeshFilter>().sharedMesh = meshes[CourseKind.Ring];
                    halo.AddComponent<MeshRenderer>().sharedMaterial = glow;
                    halo.transform.localScale = new Vector3(1.17f, 1.17f, 0.3f);
                }
                if (item.kind == CourseKind.Ramp)
                {
                    var sign = new GameObject("Panah");
                    sign.transform.SetParent(go.transform, false);
                    sign.AddComponent<MeshFilter>().sharedMesh = arrows;
                    sign.AddComponent<MeshRenderer>().sharedMaterial = arrowGlow;
                }
                go.SetActive(false);
                views.Add(go.transform);
            }
        }

        void LateUpdate()
        {
            if (player == null) return;
            float z = player.State.position.z;
            for (int i = 0; i < views.Count; i++)
            {
                var item = course.Items[i];
                float d = item.position.z - z;
                bool on = d > -ViewBehind && d < ViewAhead && (item.kind == CourseKind.Ramp || item.kind == CourseKind.MarkerBall || !player.Motor.Used(i));
                var v = views[i];
                if (v.gameObject.activeSelf != on) v.gameObject.SetActive(on);
                if (!on) continue;
                if (item.kind == CourseKind.Balloon) v.position = item.position + Vector3.up * (Mathf.Sin(Time.time * 2f + i) * 0.25f);
                else if (item.kind == CourseKind.Ring)
                {
                    v.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 6f + i));
                    if (v.childCount > 1) v.GetChild(1).localRotation = Quaternion.Euler(0f, 0f, Time.time * 90f);
                }
            }
        }

        void OnDestroy()
        {
            foreach (var m in meshes.Values) Destroy(m);
            DisposePowerLines();
            // Mesh dan material scan adalah aset bersama, tidak dihancurkan.
            Destroy(rockFoam); Destroy(logFoam); Destroy(foam);
            Destroy(material); Destroy(glow); Destroy(portal); Destroy(disc); Destroy(arrows); Destroy(arrowGlow);
        }

        static readonly Color Danger = new Color(0.95f, 0.16f, 0.12f);

        /// <summary>Balok berwarna, boleh dimiringkan.</summary>
        static void Box(List<Vector3> v, List<Color> c, List<int> t, Vector3 at, Vector3 size, Color color, Quaternion turn)
        {
            foreach (var n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 a = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(n, a);
                int q = v.Count;
                foreach (var corner in new[] { n - a - b, n + a - b, n + a + b, n - a + b })
                { v.Add(at + turn * Vector3.Scale(corner * 0.5f, size)); c.Add(color); }
                // Urutan menghadap keluar.
                bool flip = Vector3.Dot(Vector3.Cross(a, b), n) < 0f;
                t.Add(q); t.Add(q + (flip ? 2 : 1)); t.Add(q + (flip ? 1 : 2));
                t.Add(q); t.Add(q + (flip ? 3 : 2)); t.Add(q + (flip ? 2 : 3));
            }
        }

        /// <summary>Papan loncat miring dengan tiga panah >>> menghadap ke depan.</summary>
        static Mesh Ramp()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color plank = new Color(0.16f, 0.12f, 0.22f), dark = new Color(0.28f, 0.17f, 0.1f);
            for (int i = 0; i < 6; i++) Box(v, c, t, RampCentre + RampTilt * new Vector3(-2.5f + i, 0f, 0f), new Vector3(0.96f, 0.22f, 5.4f), i % 2 == 0 ? plank : plank * 1.2f, RampTilt);
            foreach (float x in new[] { -3.15f, 3.15f }) Box(v, c, t, RampCentre + RampTilt * new Vector3(x, 0.15f, 0f), new Vector3(0.3f, 0.45f, 5.6f), Danger, RampTilt);
            foreach (float x in new[] { -2.6f, 2.6f }) Box(v, c, t, new Vector3(x, 0.8f, 2.2f), new Vector3(0.35f, 2.6f, 0.35f), dark, Quaternion.identity);
            return Make(v, c, t);
        }

        static readonly Quaternion RampTilt = Quaternion.Euler(-26f, 0f, 0f);
        static readonly Vector3 RampCentre = new Vector3(0f, 1.15f, 0f);

        static Mesh Arrows()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            var arrow = new Color(1f, 0.82f, 0f);
            for (int k = 0; k < 3; k++)
                foreach (float side in new[] { -1f, 1f })
                    Box(v, c, t, RampCentre + RampTilt * new Vector3(side * 1.05f, 0.19f, -1.7f + k * 1.55f), new Vector3(2.7f, 0.1f, 0.6f), arrow, RampTilt * Quaternion.Euler(0f, side * 33f, 0f));
            return Make(v, c, t);
        }

        static Mesh Disc(float radius)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            v.Add(Vector3.zero); uv.Add(new Vector2(0.5f, 0.5f));
            const int n = 64;
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                v.Add(d * radius); uv.Add(d * 0.5f + Vector2.one * 0.5f);
                if (i > 0) { t.Add(0); t.Add(i + 1); t.Add(i); }
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        static Mesh Make(List<Vector3> v, List<Color> c, List<int> t)
        {
            var m = new Mesh();
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Bola berjari-jari 1; shape mengubah jari-jari per titik.</summary>
        static void Ball(List<Vector3> v, List<Color> c, List<int> t, Vector3 at, Vector3 size, System.Func<Vector3, float> shape, System.Func<Vector3, Color> paint, int rows = 8, int sides = 12)
        {
            int start = v.Count;
            for (int i = 0; i <= rows; i++)
                for (int k = 0; k <= sides; k++)
                {
                    float a = i * Mathf.PI / rows, b = k * Mathf.PI * 2f / sides;
                    var n = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    v.Add(at + Vector3.Scale(n, size) * shape(n)); c.Add(paint(n));
                }
            int w = sides + 1;
            for (int i = 0; i < rows; i++)
                for (int k = 0; k < sides; k++)
                {
                    int q = start + i * w + k;
                    t.Add(q); t.Add(q + 1); t.Add(q + w); t.Add(q + 1); t.Add(q + w + 1); t.Add(q + w);
                }
        }

        static Mesh Ring()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color gold = new Color(0.1f, 0.75f, 1f), white = new Color(0.75f, 0.45f, 1f);
            const int around = 96, sides = 20;
            for (int i = 0; i <= around; i++)
            {
                float a = i * Mathf.PI * 2f / around;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int k = 0; k <= sides; k++)
                {
                    float b = k * Mathf.PI * 2f / sides;
                    v.Add(dir * (2.8f + 0.35f * Mathf.Cos(b)) + Vector3.forward * (0.35f * Mathf.Sin(b)));
                    c.Add(Color.Lerp(gold, white, 0.5f + 0.5f * Mathf.Sin(a * 6f)));
                }
            }
            int w = sides + 1;
            for (int i = 0; i < around; i++)
                for (int k = 0; k < sides; k++)
                {
                    int q = i * w + k;
                    t.Add(q); t.Add(q + w); t.Add(q + 1); t.Add(q + 1); t.Add(q + w); t.Add(q + w + 1);
                }
            return Make(v, c, t);
        }
    }
}
