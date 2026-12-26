using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Editor
{
    /// Renders stills of the course without entering play mode, for visual checks and for the menu cards.
    static class PhotoBooth
    {
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        /// -rk-shots "name,x,y,z,targetX,targetY,targetZ,fov[,carX,carZ,carYaw];..."
        public static void Shoot()
        {
            string[] args = Environment.GetCommandLineArgs();
            string list = args[Array.IndexOf(args, "-rk-shots") + 1];
            Open(out Camera camera, out VehicleRig car);
            Directory.CreateDirectory("Logs/Photo");
            foreach (string shot in list.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = shot.Trim().Split(',');
                float[] n = parts.Skip(1).Select(p => float.Parse(p, Plain)).ToArray();
                if (n.Length > 9) Park(car, new Vector3(n[7], 0, n[8]), n[9]);
                // Names starting with "cabin" look out from inside, without the tinted outer glass.
                camera.cullingMask = parts[0].StartsWith("cabin") ? ~(1 << 8) : ~0;
                Vector3 origin = Vector3.zero;
                // "void" shots hang the car in a magenta void; their coordinates are relative to the car.
                if (parts[0].StartsWith("void")) Void(camera, car, out origin);
                Save(camera, origin + new Vector3(n[0], n[1], n[2]), origin + new Vector3(n[3], n[4], n[5]), n[6], 1280, 720, "Logs/Photo/" + parts[0] + ".png");
            }
        }

        /// Lifts the car into an empty magenta void and photographs every direction the player can look,
        /// plus a ring outside, so cracks and stray pieces of the models stand out. Output: Logs/Sweep.
        public static void Sweep()
        {
            Open(out Camera camera, out VehicleRig car);
            Directory.CreateDirectory("Logs/Sweep");
            Void(camera, car, out _);
            Transform coach = car.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Instructor"));
            if (coach) coach.gameObject.SetActive(false);

            camera.cullingMask = ~(1 << 8);
            Vector3 eye = car.cabinEye.position;
            foreach (int pitch in new[] { -18, 4, 26 })
            foreach (int yaw in new[] { -107, -55, 0, 55, 107 })
                Save(camera, eye, eye + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward, 69, 1600, 720, $"Logs/Sweep/inside_{pitch + 18:00}_{yaw + 107:000}.png");

            camera.cullingMask = ~0;
            Vector3 middle = car.transform.position + Vector3.up * .8f;
            foreach (int height in new[] { 5, 35 })
            foreach (int around in new[] { 0, 45, 90, 135, 180, 225, 270, 315 })
                Save(camera, middle + Quaternion.Euler(height, around, 0) * new Vector3(0, 0, -5.2f), middle, 38, 1280, 800, $"Logs/Sweep/outside_{height:00}_{around:000}.png");

            void Close(string name, Vector3 at, int height, int around, float distance)
            {
                Vector3 target = car.transform.position + at;
                Save(camera, target + Quaternion.Euler(height, around, 0) * new Vector3(0, 0, -distance), target, 40, 1280, 800, $"Logs/Sweep/close_{name}.png");
            }
            Close("wheelFrontLeft", new Vector3(-.72f, .5f, 1.23f), 8, 105, 1.9f);
            Close("wheelFrontRight", new Vector3(.72f, .5f, 1.23f), 8, 255, 1.9f);
            Close("wheelRearLeft", new Vector3(-.72f, .5f, -1.23f), 8, 75, 1.9f);
            Close("wheelRearRight", new Vector3(.72f, .5f, -1.23f), 8, 285, 1.9f);
            Close("bumperRear", new Vector3(0, .55f, -1.7f), 14, 0, 2.4f);
            Close("bumperFront", new Vector3(0, .6f, 1.75f), 14, 180, 2.4f);
        }

        static void Void(Camera camera, VehicleRig car, out Vector3 origin)
        {
            origin = new Vector3(0, 400, 0);
            Park(car, origin, 0);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            camera.farClipPlane = 30;
        }

        public static void MenuPhotos()
        {
            Open(out Camera camera, out VehicleRig car);
            string folder = "Assets/Driving/Resources/Hud/";
            void Card(int index, Vector3 park, float yaw, Vector3 from, Vector3 to, float fov)
            {
                Park(car, park, yaw);
                Save(camera, from, to, fov, 540, 400, folder + $"Photo{index}.png");
            }
            Park(car, new Vector3(-55, 0, -63), 21);
            Transform eye = car.cabinEye;
            int everything = camera.cullingMask;
            camera.cullingMask = ~(1 << 8);
            Vector3 up = car.transform.up, ahead = car.transform.forward, right = car.transform.right;
            Save(camera, eye.position - ahead * .10f - right * .10f + up * .02f, eye.position + ahead * .62f - up * .40f - right * .16f, 46, 540, 400, folder + "Photo0.png");
            camera.cullingMask = everything;
            Card(1, new Vector3(53, 0, -78), 0, new Vector3(57.6f, 2.0f, -70.6f), new Vector3(52.7f, .8f, -78), 40);
            Card(2, new Vector3(-69, 0, -46.6f), 180, new Vector3(-74.6f, 4.0f, -54.2f), new Vector3(-68.9f, .5f, -45.4f), 42);
            Card(3, new Vector3(-2.6f, 0, -42), 0, new Vector3(.6f, 2.5f, -50.5f), new Vector3(-1.3f, 1.4f, -28), 48);
            AssetDatabase.Refresh();
            foreach (int index in new[] { 0, 1, 2, 3 })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(folder + $"Photo{index}.png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            Debug.Log("Example: menu photo saved.");
        }

        static void Open(out Camera camera, out VehicleRig car)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            car = UnityEngine.Object.FindAnyObjectByType<VehicleRig>();
            camera = UnityEngine.Object.FindAnyObjectByType<DriveCamera>().GetComponent<Camera>();
            // Lenses are switched on at run time; show green for north-south in stills.
            var junction = UnityEngine.Object.FindAnyObjectByType<TrafficJunction>();
            for (int i = 0; i < junction.northSouthLamps.Length; i++) junction.northSouthLamps[i].enabled = i % 3 == (int)SignalColor.Green;
            for (int i = 0; i < junction.eastWestLamps.Length; i++) junction.eastWestLamps[i].enabled = i % 3 == (int)SignalColor.Red;
        }

        static void Park(VehicleRig car, Vector3 position, float yaw) => car.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));

        static void Save(Camera camera, Vector3 from, Vector3 to, float fov, int width, int height, string path)
        {
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            camera.fieldOfView = fov;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            var request = new RenderPipeline.StandardRequest { destination = target };
            // The first frame after a scene load can miss its shadow map.
            for (int i = 0; i < 2; i++) RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = before;
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
