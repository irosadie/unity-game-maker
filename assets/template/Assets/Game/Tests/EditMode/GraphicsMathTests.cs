using System;
using __NS__.Core;
using NUnit.Framework;
using UnityEngine;

namespace __NS__.Tests
{
    /// <summary>The auditor is checked too: against known values, or against a second way to get the same number.</summary>
    public sealed class GraphicsMathTests
    {
        static readonly Vector3[] directions = { Vector3.right, Vector3.up, new Vector3(0.3f, 0.5f, -0.8f), new Vector3(-0.7f, -0.2f, 0.1f) };

        [Test] public void FresnelRunsFromF0ToOne()
        {
            Assert.AreEqual(0.04f, GraphicsMath.Fresnel(0.04f, 1f), 1e-6f); Assert.AreEqual(1f, GraphicsMath.Fresnel(0.04f, 0f), 1e-6f); Assert.AreEqual(0.07f, GraphicsMath.Fresnel(0.04f, 0.5f), 1e-4f); // 0.04 + 0.96 / 32
        }

        [Test] public void TranslucencyIsStrongestWithTheLightBehind()
        {
            float last = float.MaxValue;
            for (int deg = 0; deg <= 180; deg += 15) { float t = GraphicsMath.Translucency(Vector3.back, Quaternion.Euler(0f, deg, 0f) * Vector3.forward, 4f); Assert.LessOrEqual(t, last + 1e-6f); last = t; }
            Assert.AreEqual(1f, GraphicsMath.Translucency(Vector3.back, Vector3.forward, 4f), 1e-6f); Assert.AreEqual(0f, last);
        }

        [Test] public void DensityOfAKnownSquare()
        {
            var m = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, new Vector3(1f, 1f), Vector3.up }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
            Assert.AreEqual(512f, GraphicsMath.TexelDensity(m, Matrix4x4.Scale(Vector3.one * 2f), Vector2.one, 1024, 1024), 0.01f); // 1024 pixels over 2 m
            Assert.AreEqual(1024f, GraphicsMath.TexelDensity(m, Matrix4x4.Scale(Vector3.one * 2f), Vector2.one * 2f, 1024, 1024), 0.01f);
        }

        [Test] public void TheGreenDirectionOfANormalMapIsFound()
        {
            const int n = 64; float H(float x, float y) => 3f * Mathf.Sin(x * 0.4f + y * 0.23f) + 2f * Mathf.Sin(x * 0.17f - y * 0.5f);
            Color[] Make(float green)
            {
                var p = new Color[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var v = new Vector3(-(H(x + 0.5f, y) - H(x - 0.5f, y)), -(H(x, y + 0.5f) - H(x, y - 0.5f)) * green, 1f).normalized * 0.5f + Vector3.one * 0.5f; p[y * n + x] = new Color(v.x, v.y, v.z); }
                return p;
            }
            Assert.Less(GraphicsMath.GreenDirection(Make(1f), n, n), 0.2f, "OpenGL"); Assert.Greater(GraphicsMath.GreenDirection(Make(-1f), n, n), 5f, "DirectX");
        }

        [Test] public void SkyPositionAndDirectionAreEachOthersInverse()
        {
            foreach (var d in directions) { var back = GraphicsMath.SkyDirection(GraphicsMath.SkyUv(d)); if (d != Vector3.up) Assert.Less(Vector3.Angle(d, back), 0.05f); }
            Assert.AreEqual(1f, GraphicsMath.SkyUv(Vector3.up).y, 1e-5f);
        }

        [Test] public void TheSunIsFoundWhereItWasPainted()
        {
            const int w = 256, h = 128; var px = new Color[w * h]; var want = new Vector3(0.5f, 0.35f, -0.6f).normalized; var uv = GraphicsMath.SkyUv(want);
            for (int i = 0; i < px.Length; i++) px[i] = Color.gray; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) px[((int)(uv.y * h) + y) * w + (int)(uv.x * w) + x] = new Color(900f, 700f, 400f);
            Assert.Less(Vector3.Angle(want, GraphicsMath.SunInSky(px, w, h, out var c)), 1.5f); Assert.AreEqual(1f, c.r, 1e-4f); Assert.AreEqual(0.777f, c.g, 0.01f);
        }

        [Test] public void MirroringTwiceComesBackAndReflectionKeepsItsLength()
        {
            var n = new Vector3(0.2f, 2f, -0.4f); foreach (var p in directions) Assert.Less((GraphicsMath.Mirror(GraphicsMath.Mirror(p, n, -0.7f), n, -0.7f) - p).magnitude, 1e-5f);
            Assert.AreEqual(new Vector3(3f, -5f, 1f), GraphicsMath.Mirror(new Vector3(3f, 3f, 1f), Vector3.up, 1f)); // water level at y = -1
            foreach (var d in directions) { var r = GraphicsMath.Reflect(d, n); Assert.AreEqual(d.magnitude, r.magnitude, 1e-5f); Assert.AreEqual(-Vector3.Dot(d, n), Vector3.Dot(r, n), 1e-5f); }
        }

        [Test] public void ProjectingMatchesUnitysCameraAndRefusesWhatIsBehind()
        {
            var go = new GameObject("c"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 40f; cam.aspect = 1.7f; go.transform.SetPositionAndRotation(new Vector3(1f, 2f, 3f), Quaternion.Euler(10f, 35f, 4f)); int seen = 0;
            for (int i = 0; i < 200; i++)
            {
                var r = new System.Random(i); Vector3 p = go.transform.position + new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * 40f; var v = cam.WorldToViewportPoint(p); bool inside = v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f;
                Assert.AreEqual(inside, GraphicsMath.Project(go.transform.position, go.transform.rotation, 40f, 1.7f, p, out var uv)); if (inside) { seen++; Assert.Less(((Vector2)v - uv).magnitude, 1e-3f); }
            }
            Assert.Greater(seen, 5); UnityEngine.Object.DestroyImmediate(go);
        }

        [Test] public void SpriteFramesNeverReachTheCount()
        {
            for (double t = 0; t < 100000; t += 377.123) { int f = GraphicsMath.SpriteFrame(t, 18, 36); Assert.That(f >= 0 && f < 36); } Assert.AreEqual(0, GraphicsMath.SpriteFrame(2, 18, 36));
        }

        [Test] public void SmoothingGivesTheSameResultAtAnyFrameRate()
        {
            float Run(int fps) { float x = 0f; for (int i = 0; i < fps; i++) x = GraphicsMath.Smooth(x, 10f, 5f, 1f / fps); return x; } Assert.AreEqual(Run(30), Run(120), 1e-3f); Assert.AreEqual(10f * (1f - Mathf.Exp(-5f)), Run(60), 1e-3f);
        }

        [Test] public void BlurIsZeroInFocusAndWhenStill()
        {
            float f = 0.05f, a = f / 4f; Assert.AreEqual(0f, GraphicsMath.CircleOfConfusion(a, f, 3f, 3f)); Assert.AreEqual(a * f * 3f / 6f / 2.95f, GraphicsMath.CircleOfConfusion(a, f, 6f, 3f), 1e-7f);
            Assert.AreEqual(0f, GraphicsMath.MotionBlurLength(0f, 180f)); Assert.AreEqual(5f, GraphicsMath.MotionBlurLength(10f, 180f)); Assert.AreEqual(0f, GraphicsMath.BloomInput(0.9f, 1f));
            Assert.AreEqual(0.02f, GraphicsMath.Penumbra(3f, 1.5f, 0.02f), 1e-6f); Assert.AreEqual(0.25f, GraphicsMath.ParallaxShift(0.5f, 1f, 2f));
        }

        [Test] public void AWalkIsCleanAndASkatingFootIsCaught()
        {
            float Worst(float drift)
            {
                var s = new FootSlide(); const float dt = 1f / 60f; // half a second on the ground, half a second in the air
                for (int i = 0; i < 240; i++) { float t = i * dt, p = t % 1f; float x = Mathf.Floor(t) * 1.4f + (p < 0.5f ? drift * p * 2f : (p - 0.5f) * 2.8f), y = p < 0.5f ? 0.05f : 0.05f + 0.15f * Mathf.Sin((p - 0.5f) * 2f * Mathf.PI); s.Add(new Vector3(x, y, 0f), dt); }
                Assert.GreaterOrEqual(s.Steps, 3); return s.Worst;
            }
            Assert.Less(Worst(0f), GraphicsMath.FootSlideMeters); Assert.Greater(Worst(0.1f), 0.08f);
        }
    }
}
