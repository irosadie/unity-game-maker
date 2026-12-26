using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Example.Gameplay.Characters;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Editor
{
    /// <summary>
    /// Turns the files from ArtSource/people.py into people the game can use: cuts the clips out of the
    /// recorded motion, dresses the officer in his vest and puts together the prefabs. Run it again after
    /// the art has changed; whatever refers to the results stays connected.
    /// </summary>
    internal static class CharacterBuilder
    {
        private const string Art = "Assets/_Project/Art/Characters/";
        private const string Materials = "Assets/_Project/Art/Materials/";
        private const string Prefabs = "Assets/_Project/Prefabs/Characters/";
        private const string Clips = Art + "Clips/";
        private const string Head = "Bip01 Head";

        /// <summary>A piece of recorded motion, in frames.</summary>
        private readonly struct Cut
        {
            public readonly string Name, Source;
            public readonly int From, To, Blend;
            public readonly bool Loop, InPlace;

            public Cut(string name, string source, int from, int to, bool loop = false, int blend = 0, bool inPlace = false)
            {
                Name = name;
                Source = source;
                From = from;
                To = to;
                Loop = loop;
                Blend = blend; // Frames at the end that lead back to the beginning.
                InPlace = inPlace;
            }
        }

        private static readonly Cut[] Motions =
        {
            new("Sit", "Sit", 0, 2, loop: true),
            new("StandUp", "StandUp", 0, 95),
            new("Walk", "Walk", 0, 36, loop: true, inPlace: true),
            new("Idle", "Idle", 60, 240, loop: true, blend: 25),
            new("Writing", "Write", 152, 227, loop: true, blend: 12)
        };

        [MenuItem("Example/Build Characters")]
        public static void Build()
        {
            foreach (var folder in new[] { Clips, Prefabs }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var clips = Motions.Select(MakeClip).ToArray();

            var officer = Person("Officer", 0.96f, clips, body =>
            {
                body.sharedMaterials = new[] { Skin("Officer_Body"), Skin("Officer_Head") };
                Vest(body);
            });
            Hold(officer, "Bip01 L Hand", "Notebook", new Vector3(-0.085f, 0.030f, 0f), Quaternion.Euler(0f, 90f, 0f),
                (new Vector3(0f, 0f, 0f), new Vector3(0.105f, 0.010f, 0.155f), Plain("Leather", new Color(0.035f, 0.032f, 0.030f), 0.45f)),
                (new Vector3(0f, 0.007f, 0.002f), new Vector3(0.096f, 0.006f, 0.142f), Plain("Paper", new Color(0.86f, 0.85f, 0.80f), 0.12f)));
            Hold(officer, "Bip01 R Hand", "Pen", new Vector3(-0.115f, 0.045f, 0.030f), Quaternion.Euler(0f, 0f, 55f),
                (new Vector3(0f, 0f, 0f), new Vector3(0.008f, 0.135f, 0.008f), Plain("PenBlue", new Color(0.02f, 0.05f, 0.22f), 0.75f)));
            Save(officer);

            Save(Person("Driver", 0.94f, clips.Take(1).ToArray(), body => Dress(body, "Driver")));
            Save(Person("DriverSari", 0.92f, clips.Take(1).ToArray(), body => Dress(body, "DriverSari")));
            AssetDatabase.SaveAssets();
        }

        // ---- Motion -------------------------------------------------------------------------

        private static (string name, AnimationClip clip) MakeClip(Cut cut)
        {
            var source = AssetDatabase.LoadAllAssetsAtPath($"{Art}Motion/{cut.Source}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
            var rate = source.frameRate;
            var clip = new AnimationClip { name = cut.Name, frameRate = rate };
            var frames = cut.To - cut.From;
            var curves = AnimationUtility.GetCurveBindings(source).ToDictionary(b => (b.path, b.propertyName), b => AnimationUtility.GetEditorCurve(source, b));

            foreach (var path in curves.Keys.Select(k => k.path).Distinct().ToArray())
            {
                // The face stays as modelled; the game moves the jaw.
                if (path.Contains(Head + "/") || path.EndsWith("Footsteps")) continue;
                float At(string property, float frame) => curves[(path, property)].Evaluate(frame / rate);
                Quaternion Turn(float frame) => new Quaternion(At("m_LocalRotation.x", frame), At("m_LocalRotation.y", frame), At("m_LocalRotation.z", frame), At("m_LocalRotation.w", frame)).normalized;
                Vector3 Place(float frame) => new(At("m_LocalPosition.x", frame), At("m_LocalPosition.y", frame), At("m_LocalPosition.z", frame));

                var turns = new Quaternion[frames + 1];
                var places = new Vector3[frames + 1];
                var moves = path == "Bip01";
                var travelled = moves ? Place(cut.To) - Place(cut.From) : Vector3.zero;
                for (var i = 0; i <= frames; i++)
                {
                    var back = cut.Blend > 0 ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(frames - cut.Blend, frames, i)) : 0f;
                    turns[i] = Turn(cut.From + i);
                    if (back > 0f) turns[i] = Quaternion.Slerp(turns[i], Turn(cut.From + i - frames), back);
                    if (!moves) continue;
                    places[i] = Place(cut.From + i);
                    if (back > 0f) places[i] = Vector3.Lerp(places[i], Place(cut.From + i - frames), back);
                    if (cut.InPlace) places[i] -= Vector3.ProjectOnPlane(travelled, Vector3.up) * ((float)i / frames);
                }
                for (var i = 1; i <= frames; i++)
                    if (Quaternion.Dot(turns[i - 1], turns[i]) < 0f) turns[i] = new Quaternion(-turns[i].x, -turns[i].y, -turns[i].z, -turns[i].w);

                for (var axis = 0; axis < 4; axis++) Write(clip, path, "localRotation." + "xyzw"[axis], rate, turns.Select(q => q[axis]).ToArray());
                for (var axis = 0; axis < 3 && moves; axis++) Write(clip, path, "localPosition." + "xyz"[axis], rate, places.Select(p => p[axis]).ToArray());
            }
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = cut.Loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return (cut.Name, Keep(clip, $"{Clips}{cut.Name}.anim"));
        }

        private static void Write(AnimationClip clip, string path, string property, float rate, float[] values)
        {
            var steady = values.All(v => Mathf.Abs(v - values[0]) < 0.0001f);
            var keys = values.Select((v, i) => new Keyframe(i / rate, v)).Where((_, i) => !steady || i == 0 || i == values.Length - 1).ToArray();
            var curve = new AnimationCurve(keys);
            for (var i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
            clip.SetCurve(path, typeof(Transform), property, curve);
        }

        // ---- Bodies -------------------------------------------------------------------------

        private static GameObject Person(string name, float size, (string name, AnimationClip clip)[] clips, Action<SkinnedMeshRenderer> dress)
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}{name}.fbx"));
            PrefabUtility.UnpackPrefabInstance(person, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            person.name = name;
            person.transform.localScale = Vector3.one * size;
            var animator = person.TryGetComponent<Animator>(out var there) ? there : person.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var actor = new SerializedObject(person.AddComponent<Actor>());
            var motions = actor.FindProperty("motions");
            motions.arraySize = clips.Length;
            for (var i = 0; i < clips.Length; i++)
            {
                var motion = motions.GetArrayElementAtIndex(i);
                motion.FindPropertyRelative("name").stringValue = clips[i].name;
                motion.FindPropertyRelative("clip").objectReferenceValue = clips[i].clip;
            }
            actor.ApplyModifiedPropertiesWithoutUndo();

            var body = person.GetComponentInChildren<SkinnedMeshRenderer>();
            body.name = "Body";
            body.updateWhenOffscreen = true; // Seated and saluting bodies leave the box they were modelled in.
            dress(body);
            return person;
        }

        // The vest is the shirt's own surface, a finger's width further out, so it bends with him.
        private static void Vest(SkinnedMeshRenderer body)
        {
            const float thickness = 0.011f;
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes(Art + "Officer_Vest_Base.png"));

            var from = body.sharedMesh;
            var uv = from.uv;
            var normals = from.normals;
            var positions = from.vertices;
            var used = new Dictionary<int, int>();
            var triangles = new List<int>();
            var shirt = from.GetTriangles(0);
            for (var i = 0; i < shirt.Length; i += 3)
            {
                var corners = new[] { shirt[i], shirt[i + 1], shirt[i + 2] };
                if (!corners.All(c => uv[c].x is > 0.33f and < 0.67f && uv[c].y is > 0.255f and < 0.92f)) continue;
                var middle = (uv[corners[0]] + uv[corners[1]] + uv[corners[2]]) / 3f;
                if (!corners.Select(c => uv[c]).Append(middle).Any(p => picture.GetPixelBilinear(p.x, p.y).a > 0.05f)) continue;
                foreach (var corner in corners)
                {
                    if (!used.TryGetValue(corner, out var index)) used[corner] = index = used.Count;
                    triangles.Add(index);
                }
            }
            UnityEngine.Object.DestroyImmediate(picture);

            // Seams have two vertices in one place: they must move the same way.
            var outward = new Dictionary<Vector3Int, Vector3>();
            static Vector3Int Cell(Vector3 p) => Vector3Int.RoundToInt(p * 5000f);
            foreach (var v in used.Keys) outward[Cell(positions[v])] = outward.GetValueOrDefault(Cell(positions[v])) + normals[v];

            var order = used.OrderBy(p => p.Value).Select(p => p.Key).ToArray();
            var tangents = from.tangents;
            var weights = from.boneWeights;
            var vest = new Mesh
            {
                name = "Officer_Vest",
                vertices = order.Select(v => positions[v] + outward[Cell(positions[v])].normalized * thickness).ToArray(),
                normals = order.Select(v => normals[v]).ToArray(),
                tangents = order.Select(v => tangents[v]).ToArray(),
                uv = order.Select(v => uv[v]).ToArray(),
                boneWeights = order.Select(v => weights[v]).ToArray(),
                bindposes = from.bindposes,
                triangles = triangles.ToArray()
            };
            vest.RecalculateBounds();

            var holder = new GameObject("Vest");
            holder.transform.SetParent(body.transform.parent, false);
            holder.transform.SetLocalPositionAndRotation(body.transform.localPosition, body.transform.localRotation);
            var skin = holder.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = Keep(vest, Art + "Officer_Vest.asset");
            skin.bones = body.bones;
            skin.rootBone = body.rootBone;
            skin.localBounds = body.localBounds;
            skin.updateWhenOffscreen = true;
            skin.sharedMaterial = Cutout("Officer_Vest");
        }

        private static void Hold(GameObject person, string bone, string name, Vector3 at, Quaternion turned, params (Vector3 at, Vector3 size, Material material)[] parts)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(person.GetComponentsInChildren<Transform>().First(t => t.name == bone), false);
            holder.SetLocalPositionAndRotation(at, turned);
            foreach (var (place, size, material) in parts)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
                part.name = material.name;
                part.transform.SetParent(holder, false);
                part.transform.localPosition = place;
                part.transform.localScale = size;
                part.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            holder.gameObject.SetActive(false);
        }

        private static void Save(GameObject person)
        {
            PrefabUtility.SaveAsPrefabAsset(person, $"{Prefabs}{person.name}.prefab");
            UnityEngine.Object.DestroyImmediate(person);
        }

        // ---- Materials ----------------------------------------------------------------------

        // Each model lists its parts in its own order, so they are told apart by the names they came with.
        private static void Dress(SkinnedMeshRenderer body, string who)
        {
            Debug.Log($"{who} parts: {string.Join(", ", body.sharedMaterials.Select(m => m.name))}");
            body.sharedMaterials = body.sharedMaterials.Select(part =>
                part.name.Contains("head") ? Skin(who + "_Head") :
                part.name.Contains("body") ? Skin(who + "_Body") : Cutout(who + "_Hair")).ToArray();
        }

        private static Material Skin(string name) => Skin(name, name);

        /// <param name="relief">Whose normal and mask maps to use, for the same clothes in another colour.</param>
        internal static Material Skin(string name, string relief)
        {
            var material = World(name);
            Map(material, "_BaseMap", name + "_Base");
            Map(material, "_BumpMap", relief + "_Normal");
            Map(material, "_MaskMap", relief + "_Mask");
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            return material;
        }

        private static Material Cutout(string name)
        {
            var material = World(name);
            Map(material, "_BaseMap", name + "_Base");
            Map(material, "_MaskMap", name + "_Mask");
            material.EnableKeyword("_FOLIAGE");
            material.SetFloat("_Foliage", 1f);
            foreach (var off in new[] { "_Wind", "_Fade", "_EdgeFade", "_Translucency", "_Metallic" }) material.SetFloat(off, 0f);
            material.SetFloat("_Smoothness", 0.35f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            return material;
        }

        private static Material Plain(string name, Color linear, float smoothness)
        {
            var material = World(name);
            material.EnableKeyword("_PLAIN");
            material.SetFloat("_Plain", 1f);
            material.SetFloat("_Smoothness", smoothness);
            material.SetColor("_BaseColor", linear.gamma);
            return material;
        }

        private static Material World(string name)
        {
            var path = $"{Materials}{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Road/World"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Map(Material material, string property, string file)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}{file}.png");
            if (texture) material.SetTexture(property, texture);
        }

        // Overwrites what is there, so that its references survive.
        private static T Keep<T>(T made, string path) where T : UnityEngine.Object
        {
            var there = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!there)
            {
                AssetDatabase.CreateAsset(made, path);
                return made;
            }
            EditorUtility.CopySerialized(made, there);
            EditorUtility.SetDirty(there);
            return there;
        }
    }
}
