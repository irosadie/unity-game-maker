using System;
using System.Collections.Generic;
using Example.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Example.Gameplay.Vehicle
{
    /// <summary>
    /// The cab seen from the driver's seat: swaps it in for the truck's body while the camera is inside, and works its
    /// steering wheel, instruments, wipers and mirrors. The model comes from ArtSource/cockpit.py.
    /// </summary>
    [DefaultExecutionOrder(100)] // After the camera has decided where it is.
    public sealed class CockpitView : MonoBehaviour
    {
        private const float WheelDegrees = 110f;
        private const float WiperDegrees = 105f;
        private const float WiperSeconds = 1.3f;
        private const float WipesFromRain = 0.05f;
        private const float TopOfDialKmh = 140f;
        private const float RainClearMeters = 2.2f;

        // The axes the parts turn about, each pointing at the driver, as seen from the truck.
        private static readonly Vector3 WheelAxis = new(0f, 0.819f, -0.574f);
        private static readonly Vector3 DialAxis = new(0f, 0.342f, -0.940f);
        private static readonly Vector3 GlassAxis = new(0f, -0.557f, -0.830f);

        // One camera looking back serves all three mirrors, each showing its own slice of the picture, flipped.
        private static readonly (string part, Vector2 size, Vector2 corner)[] Mirrors =
        {
            ("MirrorRight", new Vector2(-0.30f, 1f), new Vector2(0.42f, 0f)),
            ("MirrorLeft", new Vector2(-0.30f, 1f), new Vector2(0.88f, 0f)),
            ("MirrorCentre", new Vector2(-0.60f, 0.29f), new Vector2(0.80f, 0.47f))
        };

        // Name in the model: colour, smoothness, metal, glow. The same looks as in cockpit.py.
        private static readonly Dictionary<string, (Color color, float smooth, float metal, float glow)> Looks = new()
        {
            ["Soft"] = (new Color(0.030f, 0.032f, 0.035f), 0.22f, 0f, 0f),
            ["Trim2"] = (new Color(0.085f, 0.088f, 0.094f), 0.45f, 0f, 0f),
            ["Gloss"] = (new Color(0.006f, 0.006f, 0.007f), 0.70f, 0f, 0f),
            ["Silver"] = (new Color(0.55f, 0.56f, 0.58f), 0.75f, 1f, 0f),
            ["Fabric"] = (new Color(0.34f, 0.33f, 0.30f), 0.10f, 0f, 0f),
            ["Panel"] = (new Color(0.055f, 0.056f, 0.060f), 0.35f, 0f, 0f),
            ["Mark"] = (new Color(0.80f, 0.80f, 0.78f), 0.45f, 0f, 0.35f), // Readable in the shade of the hood.
            ["Needle"] = (new Color(0.75f, 0.045f, 0.02f), 0.55f, 0f, 0.6f),
            ["Glow"] = (new Color(0.02f, 0.10f, 0.16f), 0.80f, 0f, 1.6f),
            ["Mirror"] = (new Color(0.45f, 0.52f, 0.60f), 0.95f, 1f, 0f) // Replaced by the view behind.
        };

        private readonly List<(Renderer renderer, ShadowCastingMode shadows)> _hidden = new();
        private readonly List<Material> _materials = new();
        private VehicleController _vehicle;
        private FollowCamera _camera;
        private Func<float> _fuel, _rain;
        private GameObject _cab;
        private (Transform part, Quaternion rest) _wheel, _speed, _level, _wiperRight, _wiperLeft;
        private float _swept;
        private Camera _rear;
        private RenderTexture _behind;

        public bool Shown { get; private set; }

        /// <param name="fuel">Share of a full tank, 0 to 1.</param>
        /// <param name="rain">How hard it rains, 0 to 1.</param>
        public void Setup(FollowCamera camera, Func<float> fuel, Func<float> rain)
        {
            _vehicle = GetComponent<VehicleController>();
            _camera = camera;
            _fuel = fuel;
            _rain = rain;
        }

        private void LateUpdate()
        {
            if (!_camera) return;
            if (_camera.Inside != Shown) Show(_camera.Inside);
            if (!Shown) return;

            _rear.enabled = Time.frameCount % 2 == 0; // Every other frame is plenty in a glass this small.

            Turn(_wheel, _vehicle.SteerAmount * WheelDegrees, WheelAxis);
            // The speed dial runs three quarters of a turn from the lower left, the fuel dial a short arc over the top.
            Turn(_speed, -135f + 270f * Mathf.Clamp01(_vehicle.SpeedKmh / TopOfDialKmh), DialAxis);
            Turn(_level, -50f + 100f * Mathf.Clamp01(_fuel()), DialAxis);

            // A sweep once begun is finished, so the blades always come to rest.
            if (_rain() > WipesFromRain || _swept > 0f) _swept += Time.deltaTime / WiperSeconds;
            if (_swept >= 1f) _swept = 0f;
            var wipe = WiperDegrees * Mathf.Sin(_swept * Mathf.PI);
            Turn(_wiperRight, wipe, GlassAxis);
            Turn(_wiperLeft, wipe, GlassAxis);
        }

        private void Show(bool inside)
        {
            Shown = inside;
            if (inside && !_cab) Build();
            WeatherSystem.Shelter = inside ? RainClearMeters : 0f;
            if (_cab) _cab.SetActive(inside);
            if (_rear) _rear.enabled = false;
            if (!inside)
            {
                foreach (var (part, shadows) in _hidden)
                    if (part) part.shadowCastingMode = shadows;
                _hidden.Clear();
                return;
            }

            // The body still throws its shadow on the road, it is just not drawn from within.
            foreach (var part in GetComponentsInChildren<Renderer>(true))
            {
                if (part is not (MeshRenderer or SkinnedMeshRenderer) || part.transform.IsChildOf(_cab.transform)) continue;
                _hidden.Add((part, part.shadowCastingMode));
                part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        private void Build()
        {
            _cab = Instantiate(Resources.Load<GameObject>("Cockpit"), transform, false);
            _cab.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // The export leaves the model facing backwards.
            var shader = Shader.Find("Road/World");
            var made = new Dictionary<string, Material>();
            foreach (var part in _cab.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = part.sharedMaterials;
                for (var i = 0; i < materials.Length; i++) materials[i] = Make(materials[i].name);
                part.sharedMaterials = materials;
                part.shadowCastingMode = ShadowCastingMode.Off; // The shading is baked into the model.
                part.receiveShadows = false;
            }
            _wheel = Part("SteeringWheel");
            _speed = Part("NeedleSpeed");
            _level = Part("NeedleFuel");
            _wiperRight = Part("WiperRight");
            _wiperLeft = Part("WiperLeft");
            HangMirrors();

            Material Make(string name)
            {
                if (made.TryGetValue(name, out var material)) return material;
                var look = Looks[name];
                material = new Material(shader) { name = name };
                material.EnableKeyword("_PLAIN");
                material.SetFloat("_Plain", 1f);
                material.SetColor("_BaseColor", look.color.gamma);
                material.SetFloat("_Smoothness", look.smooth);
                material.SetFloat("_Metallic", look.metal);
                material.SetColor("_EmissionColor", look.color * look.glow);
                _materials.Add(material);
                return made[name] = material;
            }

            // The import gives every part a rotation of its own, so turning starts from there.
            (Transform, Quaternion) Part(string name)
            {
                var part = _cab.transform.Find(name);
                if (!part) throw new MissingReferenceException($"The cab has no part named {name}.");
                return (part, part.localRotation);
            }
        }

        private void HangMirrors()
        {
            _behind = new RenderTexture(512, 256, 16, RenderTextureFormat.DefaultHDR) { name = "Behind" };
            _rear = new GameObject("Mirror camera").AddComponent<Camera>();
            _rear.transform.SetParent(transform, false);
            _rear.transform.SetLocalPositionAndRotation(new Vector3(0f, 1.8f, -0.4f), Quaternion.Euler(5f, 180f, 0f));
            _rear.fieldOfView = 40f;
            _rear.nearClipPlane = 0.3f;
            _rear.farClipPlane = 120f;
            _rear.depth = -10f;
            _rear.allowMSAA = false;
            _rear.targetTexture = _behind;
            var data = _rear.GetUniversalAdditionalCameraData();
            data.renderShadows = false; // Not worth their cost in a glass this small.
            data.renderPostProcessing = false; // The main camera grades the glass along with the rest.

            var shader = Shader.Find("Road/Mirror");
            foreach (var (part, size, corner) in Mirrors)
            {
                var glass = _cab.transform.Find(part);
                if (!glass) throw new MissingReferenceException($"The cab has no part named {part}.");
                var material = new Material(shader) { name = part };
                material.SetTexture("_BaseMap", _behind);
                material.SetTextureScale("_BaseMap", size);
                material.SetTextureOffset("_BaseMap", corner);
                glass.GetComponent<MeshRenderer>().sharedMaterial = material;
                _materials.Add(material);
            }
        }

        private void Turn((Transform part, Quaternion rest) turning, float degrees, Vector3 axis) =>
            turning.part.localRotation = Quaternion.AngleAxis(degrees, Quaternion.Inverse(_cab.transform.localRotation) * axis) * turning.rest;

        private void OnDestroy()
        {
            foreach (var material in _materials) Destroy(material);
            if (_behind) Destroy(_behind);
        }
    }
}
