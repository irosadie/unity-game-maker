using System.Collections.Generic;
using __NS__.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace __NS__.Gameplay
{
    /// <summary>Game flow. Visuals here are still a grey box: replace them through the World and Characters modules.</summary>
    public sealed class GameDirector : MonoBehaviour
    {
        public static GameDirector Instance { get; private set; }
        public static bool Autoplay;
        /// <summary>Input as a function of time since the level started, for the audit: the same input at any frame rate.</summary>
        public static System.Func<float, ControlInput> Script;
        float played;
        public float Played => played;
        /// <summary>Where the player is drawn: between the last two steps, so it moves smoothly at any frame rate.</summary>
        public Vector3 Shown => Vector3.Lerp(before, Motor.State.position, carry / Motor.StepSize);
        public Tuning tuning;
        public Camera cam;
        public GameScreen Screen { get; private set; } = GameScreen.Boot;
        public Motor Motor { get; private set; }
        Route route; Autopilot pilot; Transform stage, body; float carry; Vector2 touchStart; bool touching;
        Vector3 before; readonly List<Object> made = new List<Object>();

        void Awake() { Instance = this; Application.targetFrameRate = 60; }
        void Start() => StartLevel(LevelCatalog.All[0].id);

        public void StartLevel(string id)
        {
            if (stage != null) Destroy(stage.gameObject); foreach (var m in made) Destroy(m); made.Clear(); // meshes made in code are not removed with their object
            var level = LevelCatalog.Get(id);
            route = new Route(level); Motor = new Motor(route, tuning); pilot = new Autopilot(route); carry = played = 0f;
            Motor.Boosted += GameEvents.RaiseBoosted;
            Motor.Finished += () => { SetScreen(GameScreen.Results); GameEvents.RaiseLevelFinished(); };
            stage = new GameObject("Stage").transform;
            BuildGreybox();
            before = Motor.State.position; SnapCamera();
            SetScreen(GameScreen.Playing); GameEvents.RaiseLevelStarted(level);
            Debug.Log($"GAME LEVEL {id} length {route.Length:0}");
        }

        /// <summary>Advances the simulation without drawing, to photograph any part of the level.</summary>
        public void FastForward(float z)
        {
            for (int guard = 0; Motor.State.position.z < z && !Motor.State.finished && guard < 400000; guard++) Motor.Step(pilot.Decide(Motor.State), Motor.StepSize);
            before = Motor.State.position; SnapCamera();
        }

        void SetScreen(GameScreen s) { Screen = s; GameEvents.RaiseScreenChanged(s); }

        void Update()
        {
            if (Screen != GameScreen.Playing) return;
            var input = Script != null ? Script(played) : Autoplay ? pilot.Decide(Motor.State) : ReadInput();
            carry += Mathf.Min(Time.deltaTime, 0.1f); played += Time.deltaTime;
            while (carry >= Motor.StepSize) { before = Motor.State.position; Motor.Step(input, Motor.StepSize); carry -= Motor.StepSize; }
        }

        void LateUpdate()
        {
            if (Motor == null || body == null) return;
            var s = Motor.State;
            body.SetPositionAndRotation(Shown + Vector3.up, Quaternion.Euler(0f, s.yaw, s.bank));
            float follow = 1f - Mathf.Exp(-7f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, CameraSpot(), follow);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, CameraAim(), follow);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(60f, 75f, s.speed / tuning.boostSpeed), follow);
        }

        Vector3 CameraSpot() => body.position - Motor.State.Forward * 7f + Vector3.up * 3.2f;
        Quaternion CameraAim() => Quaternion.LookRotation(body.position + Motor.State.Forward * 6f + Vector3.up * 0.6f - cam.transform.position);
        void SnapCamera() { body.position = Motor.State.position + Vector3.up; cam.transform.position = CameraSpot(); cam.transform.rotation = CameraAim(); }

        /// <summary>Hold = go fast, drag = turn, Space / two fingers = boost. Dragging is relative: the thumb may start anywhere.</summary>
        ControlInput ReadInput()
        {
            var k = Keyboard.current; var p = Pointer.current; var input = new ControlInput();
            if (k != null)
            {
                input.steer = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                input.hold = k.wKey.isPressed || k.upArrowKey.isPressed;
                if (k.spaceKey.wasPressedThisFrame) Motor.TryBoost();
            }
            var touch = Touchscreen.current;
            if (touch != null && touch.touches.Count > 1 && touch.touches[1].press.wasPressedThisFrame) Motor.TryBoost();
            if (p == null || !p.press.isPressed) { touching = false; return input; }
            var at = p.position.ReadValue();
            if (!touching) { touching = true; touchStart = at; }
            float full = UnityEngine.Screen.width * 0.2f, dx = at.x - touchStart.x;
            if (Mathf.Abs(dx) > full) touchStart.x = at.x - Mathf.Sign(dx) * full;
            input.steer = Mathf.Clamp(dx / full, -1f, 1f); input.hold = true;
            return input;
        }

        // ---------- grey box ----------
        void BuildGreybox()
        {
            var shader = Resources.Load<Shader>("Surface");
            Material Mat(Color c) { var m = new Material(shader); m.SetColor("_BaseColor", c); made.Add(m); return m; }
            // In pieces: the camera can only leave out whole objects, so one long mesh would always be drawn from start to finish.
            var ground = Mat(new Color(0.25f, 0.55f, 0.6f)); const float step = 4f, piece = 80f;
            for (float start = -40f; start < route.Length + 80f; start += piece)
            {
                var v = new List<Vector3>(); var t = new List<int>();
                for (float z = start; z <= start + piece; z += step)
                {
                    float x = route.CenterX(z), w = route.HalfWidth(z); int q = v.Count;
                    v.Add(new Vector3(x - w, 0f, z)); v.Add(new Vector3(x + w, 0f, z));
                    if (q > 0) t.AddRange(new[] { q - 2, q, q - 1, q - 1, q, q + 1 });
                }
                var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.UploadMeshData(!Debug.isDebugBuild); // test builds keep it readable for the audit
                var road = new GameObject("Route", typeof(MeshFilter), typeof(MeshRenderer)); road.transform.SetParent(stage);
                road.GetComponent<MeshFilter>().sharedMesh = mesh; road.GetComponent<MeshRenderer>().sharedMaterial = ground; made.Add(mesh);
            }
            var post = Mat(new Color(0.85f, 0.75f, 0.5f)); const float gap = 25f; var size = new Vector3(0.6f, 2f, 0.6f);
            foreach (float side in new[] { -1f, 1f }) PathStream.Create(stage, "Posts", () => Box(post, Vector3.zero, size).gameObject, i => new Vector3(route.CenterX(i * gap) + side * (route.HalfWidth(i * gap) + 1f), 1f, i * gap), Mathf.CeilToInt(route.Length / gap), gap, cam.farClipPlane, 10f);
            body = new GameObject("Player").transform; body.SetParent(stage);
            Box(Mat(new Color(1f, 0.55f, 0.15f)), Vector3.zero, new Vector3(1.2f, 1.2f, 1.8f)).SetParent(body, false);
        }

        Transform Box(Material m, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(stage, false); go.transform.localPosition = at; go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m; return go.transform;
        }
    }
}
