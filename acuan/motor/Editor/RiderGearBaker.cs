using System;
using System.Collections.Generic;
using System.Linq;
using Acuan.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Acuan.EditorTools
{
    /// <summary>Memperbarui perlengkapan driver tanpa membangun ulang prefab dunia.</summary>
    public static class RiderGearBaker
    {
        const string Root = "Assets/_Acuan/";
        const string Baked = Root + "Baked/";

        [MenuItem("Tools/ACUAN/Bake Rider Gear")]
        public static void Bake()
        {
            const string path = Baked + "Prefab/c_rider.prefab";
            var catalog = AssetDatabase.LoadAssetAtPath<Catalog>(Baked + "Catalog.asset");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Models/c_rider_L0.glb");
            var rider = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var bones = rider.GetComponentsInChildren<Transform>();
                var head = bones.First(t => t.name == "head");
                var originalBody = AssetDatabase.LoadAssetAtPath<Mesh>(Baked + "Mesh/c_rider_badan.asset");
                rider.transform.Find("badan").GetComponent<SkinnedMeshRenderer>().sharedMesh =
                    SaveMesh(BodyWithoutShoes(originalBody), "c_rider_badan_detail");
                var shoe = SaveMesh(MakeShoe(), "c_rider_sepatu");
                foreach (string side in new[] { "_l", "_r" })
                {
                    var foot = bones.First(t => t.name == "foot" + side);
                    var ball = bones.First(t => t.name == "ball" + side);
                    var shoeRenderer = Mount(foot, "sepatu", shoe, catalog.vertexMaterial);
                    shoeRenderer.transform.localRotation = RiderRig.ShoeFrame(foot, ball, rider.transform.up);
                }
                var visor = Mount(head, "visor", SaveMesh(MakeVisor(source), "c_rider_visor"), VisorMaterial());
                visor.shadowCastingMode = ShadowCastingMode.Off;
                PrefabUtility.SaveAsPrefabAsset(rider, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(rider); }
            AssetDatabase.SaveAssets();
            Debug.Log("ACUAN perlengkapan driver: sepatu dan visor selesai.");
        }

        static Mesh BodyWithoutShoes(Mesh original)
        {
            var body = Object.Instantiate(original);
            var vertices = body.vertices;
            var uv = body.uv;
            // Pulau UV upper dan sol berada terpisah dari keliman celana pada GLB driver.
            int sole = Array.FindIndex(vertices, vertex => vertex.y < .002f);
            if (sole < 0) throw new InvalidOperationException("Sol sepatu driver tidak ditemukan.");
            bool flipped = uv[sole].y < .5f;
            bool Shoe(int i)
            {
                float u = Mathf.Abs(uv[i].x - .5f);
                float v = flipped ? 1 - uv[i].y : uv[i].y;
                return u > .106f && u < .293f && v > .729f && vertices[i].y < .11f;
            }
            int removed = 0;
            for (int s = 0; s < body.subMeshCount; s++)
            {
                var triangles = body.GetTriangles(s);
                var keep = new List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    if (Shoe(triangles[i]) && Shoe(triangles[i + 1]) && Shoe(triangles[i + 2])) { removed++; continue; }
                    keep.Add(triangles[i]); keep.Add(triangles[i + 1]); keep.Add(triangles[i + 2]);
                }
                body.SetTriangles(keep, s, false);
            }
            if (removed < 100) throw new InvalidOperationException("Pulau UV sepatu driver tidak ditemukan.");
            for (int i = 0; i < vertices.Length; i++)
            {
                // Angkat keliman yang sebelumnya turun sampai sisi sol.
                if (vertices[i].y < .12f && !Shoe(i))
                    vertices[i].y = Mathf.Lerp(.073f, .12f, Mathf.InverseLerp(.024f, .12f, vertices[i].y));
            }
            body.vertices = vertices;
            return body;
        }

        static Mesh MakeVisor(GameObject source)
        {
            var renderer = source.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .FirstOrDefault(r => r.sharedMaterials.Any(m => m && m.name == "glass_clear"));
            if (!renderer) throw new InvalidOperationException("Material kaca helm driver tidak ditemukan.");
            var original = renderer.sharedMesh;
            int glass = Array.FindIndex(renderer.sharedMaterials, m => m && m.name == "glass_clear");
            int head = Array.FindIndex(renderer.bones, bone => bone.name == "head");
            var headSpace = original.bindposes[head];
            var visor = new Mesh
            {
                vertices = original.vertices.Select(p => headSpace.MultiplyPoint3x4(p)).ToArray(),
                normals = original.normals.Select(n => headSpace.MultiplyVector(n).normalized).ToArray(),
                triangles = original.GetTriangles(glass)
            };
            visor.RecalculateBounds();
            return visor;
        }

        static Material VisorMaterial()
        {
            const string path = Baked + "Mat/c_rider_visor.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_Smoothness", .94f);
            material.SetColor("_BaseColor", new Color(.58f, .74f, .82f, .20f));
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = Baked + "Mesh/" + name + ".asset";
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        static MeshRenderer Mount(Transform parent, string name, Mesh mesh, Material material)
        {
            var piece = parent.Find(name);
            if (!piece)
            {
                piece = new GameObject(name).transform;
                piece.SetParent(parent, false);
                piece.gameObject.AddComponent<MeshFilter>();
                piece.gameObject.AddComponent<MeshRenderer>();
            }
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        static readonly (float Z, float Width, float Crown)[] Profile =
        {
            (-.081f, 0, -.067f), (-.074f, .036f, .010f), (-.058f, .048f, .033f),
            (-.026f, .050f, .046f), (.006f, .053f, .043f), (.037f, .055f, .018f),
            (.070f, .057f, -.008f), (.101f, .062f, -.025f), (.135f, .061f, -.037f),
            (.163f, .052f, -.045f), (.182f, .034f, -.050f), (.191f, 0, -.067f)
        };

        static Mesh MakeShoe()
        {
            var mesh = new ShoeMesh();
            const float soleTop = -.065f;
            float soleBottom = -RiderRig.ShoeSoleDepth;
            var perimeter = Profile.Select(p => new Vector2(p.Width, p.Z)).Concat(
                Profile.Skip(1).Take(Profile.Length - 2).Reverse().Select(p => new Vector2(-p.Width, p.Z))).ToArray();
            var rubber = new Color32(42, 48, 53, 255);
            var midsole = new Color32(126, 135, 138, 255);
            var welt = new Color32(59, 72, 81, 255);
            var lower = mesh.Ring(perimeter, soleBottom, .96f, rubber);
            mesh.SoleCap(lower, perimeter.Length, soleBottom, rubber);
            var edge = mesh.Ring(perimeter, soleBottom + .008f, 1.05f, rubber);
            var mid = mesh.Ring(perimeter, soleTop - .008f, 1.04f, midsole);
            var top = mesh.Ring(perimeter, soleTop, 1, welt);
            mesh.Join(lower, edge, perimeter.Length, true);
            mesh.Join(edge, mid, perimeter.Length, true);
            mesh.Join(mid, top, perimeter.Length, true);

            const int arcSteps = 12;
            var canvas = new Color32(47, 64, 77, 255);
            var toeCap = new Color32(67, 84, 96, 255);
            for (int i = 0; i < Profile.Length; i++)
            {
                var station = Profile[i];
                int first = mesh.Count;
                for (int j = 0; j <= arcSteps; j++)
                {
                    float angle = Mathf.PI * j / arcSteps;
                    float x = station.Width * Mathf.Cos(angle);
                    float y = Mathf.Lerp(soleTop, station.Crown, Mathf.Pow(Mathf.Max(0, Mathf.Sin(angle)), .68f));
                    mesh.Add(new Vector3(x, y, station.Z), station.Z >= .13f ? toeCap : canvas, .24f);
                }
                if (i > 0) mesh.Join(first, first - arcSteps - 1, arcSteps + 1, false);
            }
            var stitch = new Color32(115, 143, 154, 255);
            foreach (float side in new[] { -1f, 1f })
            {
                var seam = Profile.Where(p => p.Z >= -.058f && p.Z <= .135f)
                    .Select(p => new Vector3(side * (p.Width * .87f + .002f), Mathf.Lerp(soleTop, p.Crown, .60f) + .002f, p.Z)).ToArray();
                mesh.Cord(seam, .0018f, stitch);
            }
            var lace = new Color32(180, 190, 191, 255);
            foreach (var z in new[] { .044f, .060f, .076f, .092f })
            {
                int i = Array.FindIndex(Profile, p => p.Z >= z);
                float crown = Mathf.Lerp(Profile[i - 1].Crown, Profile[i].Crown, Mathf.InverseLerp(Profile[i - 1].Z, Profile[i].Z, z));
                mesh.Cord(new[] { new Vector3(-.024f, crown - .002f, z - .004f), new Vector3(0, crown + .003f, z), new Vector3(.024f, crown - .001f, z + .004f) }, .0025f, lace);
            }
            return mesh.Build();
        }

        sealed class ShoeMesh
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<Vector4> surface = new List<Vector4>();
            readonly List<int> triangles = new List<int>();
            public int Count => vertices.Count;

            public void Add(Vector3 p, Color32 color, float smoothness)
            {
                vertices.Add(p); colors.Add(color); surface.Add(new Vector4(0, smoothness, 0, 0));
            }

            public int Ring(Vector2[] outline, float y, float scale, Color32 color)
            {
                int first = Count;
                foreach (var p in outline) Add(new Vector3(p.x * scale, y, p.y * scale), color, .18f);
                return first;
            }

            public void SoleCap(int ring, int count, float y, Color32 color)
            {
                int center = Count;
                Add(new Vector3(0, y, .03f), color, .18f);
                for (int i = 0; i < count; i++)
                {
                    int a = ring + i, b = ring + (i + 1) % count;
                    triangles.Add(center); triangles.Add(a); triangles.Add(b);
                }
            }

            public void Join(int a, int b, int count, bool closed)
            {
                int length = closed ? count : count - 1;
                for (int i = 0; i < length; i++)
                {
                    int j = (i + 1) % count;
                    triangles.Add(a + i); triangles.Add(b + j); triangles.Add(a + j);
                    triangles.Add(a + i); triangles.Add(b + i); triangles.Add(b + j);
                }
            }

            public void Cord(Vector3[] path, float radius, Color32 color)
            {
                const int sides = 6;
                for (int i = 0; i < path.Length; i++)
                {
                    var axis = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                    var right = Vector3.Cross(Vector3.up, axis).normalized;
                    var up = Vector3.Cross(axis, right);
                    int first = Count;
                    for (int j = 0; j < sides; j++)
                    {
                        float angle = j * Mathf.PI * 2 / sides;
                        Add(path[i] + radius * (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)), color, .35f);
                    }
                    if (i > 0) Join(first, first - sides, sides, true);
                }
            }

            public Mesh Build()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetUVs(1, surface);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
