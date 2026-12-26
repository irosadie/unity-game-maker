using System.IO;
using Example.Core;
using Example.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.EditorTools
{
    /// <summary>Photographs the rider's pose from several sides and prints the distance from the hands to the grips. Output: Example/Shots/pose.png</summary>
    public static class PoseCheck
    {
        public static void Run()
        {
            var cat = AssetDatabase.LoadAssetAtPath<Catalog>("Assets/_Example/Baked/Catalog.asset"); var l = new GameObject("l").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f; l.transform.rotation = Quaternion.Euler(42, 150, 0); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.5f, .52f, .56f); ShaderUtil.allowAsyncCompilation = false;
            const int W = 640, H = 400; var o = new Texture2D(W * 4, H * 2, TextureFormat.RGB24, false); var cam = new GameObject("c").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.55f, .6f, .65f); var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt;
            for (int k = 0; k < 2; k++)
            {
                var b = new GameObject("motorbike").AddComponent<Bike>(); b.Setup(cat.Get(k == 0 ? "r_underbone" : "r_maxi"), Content.Bikes[k], null, new SaveData(), k == 1); b.rider = RiderRig.Attach(cat.Get("c_rider"), b.visual, cat.sitPose, b.seat, true); for (int i = 0; i < 3; i++) b.rider.Solve(b);
                foreach (var left in new[] { true, false }) { var h = b.rider.b[left ? "hand_l" : "hand_r"].position; Debug.Log($"EXAMPLE {b.info.id} {(left ? "left" : "right")} grip {b.GripWorld(left):F3} hand {h:F3} distance {Vector3.Distance(h, b.GripWorld(left)):F3} shoulder {b.rider.b[left ? "upperarm_l" : "upperarm_r"].position:F3} elbow {b.rider.b[left ? "lowerarm_l" : "lowerarm_r"].position:F3} foot {b.rider.b[left ? "foot_l" : "foot_r"].position:F3}"); }
                var views = new[] { (new Vector3(2.1f, 1.2f, .3f), new Vector3(0, .8f, 0), 40f), (new Vector3(.9f, 1.9f, 1.3f), new Vector3(0, 1, .2f), 40f), (b.seat + new Vector3(0, .69f, .15f), b.seat + new Vector3(0, .38f, 1.15f), 82f), (new Vector3(-1.1f, 1.5f, -1.5f), new Vector3(0, .9f, 0), 40f) };
                for (int v = 0; v < 4; v++) { cam.fieldOfView = views[v].Item3; cam.nearClipPlane = .1f; cam.transform.position = views[v].Item1; cam.transform.LookAt(views[v].Item2); b.rider.ShowHead(v != 2); for (int i = 0; i < 3; i++) cam.Render(); RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, W, H), v * W, (1 - k) * H); }
                Object.DestroyImmediate(b.gameObject);
            }
            foreach (var r in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None)) r.transform.root.gameObject.SetActive(false); l.gameObject.SetActive(true);
            var ids = new[] { "c_woman", "c_worker", "c_man", "c_police" }; var o2 = new Texture2D(W * 4, H, TextureFormat.RGB24, false); cam.fieldOfView = 34;
            for (int i = 0; i < 4; i++)
            {
                for (int k = 0; k < 2; k++) { var g = Object.Instantiate(cat.Get(ids[i])); g.transform.position = new Vector3(k == 0 ? -.6f : .6f, 0, 0); g.transform.rotation = Quaternion.Euler(0, k == 0 ? 0 : 20, 0); var an = g.GetComponentInChildren<Animation>(); foreach (AnimationState st in an) if (st.clip && st.name.EndsWith(k == 0 ? "_idle" : "_talk")) st.clip.SampleAnimation(an.gameObject, st.length * .4f); g.name = "people"; }
                cam.transform.position = new Vector3(0, 1.1f, 3.1f); cam.transform.LookAt(new Vector3(0, .9f, 0)); for (int q = 0; q < 3; q++) cam.Render(); RenderTexture.active = rt; o2.ReadPixels(new Rect(0, 0, W, H), i * W, 0); foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t && t.name == "people") Object.DestroyImmediate(t.gameObject);
            }
            Directory.CreateDirectory("Shots"); o2.Apply(); File.WriteAllBytes("Shots/people.png", o2.EncodeToPNG());
            o.Apply(); Directory.CreateDirectory("Shots"); File.WriteAllBytes("Shots/pose.png", o.EncodeToPNG());
        }
    }
}
