using __NS__.Core;
using __NS__.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace __NS__.Tests
{
    public sealed class DrawMathTests
    {
        /// <summary>Two independent ways: angles here, the six planes of the engine there.</summary>
        [Test] public void SphereInViewAgreesWithTheEnginesPlanes()
        {
            var go = new GameObject("eye"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.aspect = 9f / 19.5f; cam.nearClipPlane = 0.2f; cam.farClipPlane = 300f; go.transform.SetPositionAndRotation(new Vector3(4f, 3f, -2f), Quaternion.Euler(12f, 130f, 0f));
            var planes = GeometryUtility.CalculateFrustumPlanes(cam); var r = new System.Random(5); int seen = 0;
            for (int i = 0; i < 5000; i++)
            {
                var at = go.transform.position + new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * 700f; float size = 1f + 20f * (float)r.NextDouble(); bool engine = true, close = false;
                foreach (var p in planes) { float d = p.GetDistanceToPoint(at); engine &= d >= -size; close |= Mathf.Abs(d + size) < 0.01f; }
                if (close) continue; if (engine) seen++;
                Assert.AreEqual(engine, DrawMath.SphereVisible(go.transform.position, go.transform.rotation, 60f, cam.aspect, 0.2f, 300f, at, size), $"{at} radius {size}");
            }
            Assert.Greater(seen, 50, "the test must also meet visible ones"); Object.DestroyImmediate(go);
        }

        [Test] public void HeightOnScreenAgreesWithTheCamera()
        {
            var go = new GameObject("eye"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 47f; cam.aspect = 1.6f;
            float top = cam.WorldToViewportPoint(new Vector3(0f, 1.5f, 37f)).y, bottom = cam.WorldToViewportPoint(new Vector3(0f, -1.5f, 37f)).y;
            Assert.AreEqual(top - bottom, DrawMath.ScreenHeight(3f, 37f, 47f), 1e-4f); Object.DestroyImmediate(go);
            Assert.AreEqual(37f, DrawMath.DistanceAtHeight(3f, DrawMath.ScreenHeight(3f, 37f, 47f, 1.4f), 47f, 1.4f), 1e-3f);
            Assert.AreEqual(1.5f, DrawMath.Pixels(0.02f, DrawMath.DistanceForError(0.02f, 1.5f, 60f, 1080), 60f, 1080), 1e-3f);
        }

        /// <summary>Plays a spawner second by second instead of trusting rate x lifetime.</summary>
        [TestCase(12f, 2.5f, 0)] [TestCase(3f, 0.4f, 9)] public void ThePoolIsLargeEnoughAndNotWasteful(float rate, float life, int burst)
        {
            var dies = new System.Collections.Generic.List<float>(); float next = 0f; int peak = 0;
            for (float t = 0f; t < 60f; t += 0.01f) { dies.RemoveAll(d => d <= t); while (next <= t) { dies.Add(next + life); next += 1f / rate; } if (burst > 0 && Mathf.Abs(t % 20f - 10f) < 0.005f) for (int i = 0; i < burst; i++) dies.Add(t + life); peak = Mathf.Max(peak, dies.Count); }
            int size = DrawMath.PoolSize(rate, life, burst); Assert.That(size, Is.InRange(peak - 1, peak + 2)); // one more or less: whether an object leaves just before or after the next arrives
        }

        [Test] public void FogAndShadowsAndPieces()
        {
            float end = DrawMath.FogEnd(0.004f); Assert.AreEqual(0.003f, Mathf.Exp(-Mathf.Pow(0.004f * end, 2f)), 1e-5f);
            Assert.AreEqual(2f, DrawMath.ShadowReach(2f, 45f), 1e-4f);
            for (float cam = 0f; cam < 300f; cam += 0.7f) { int n = 0; for (int i = -5; i < 40; i++) if ((i + 1) * 50f > cam - 10f && i * 50f < cam + 320f) n++; Assert.LessOrEqual(n, DrawMath.PiecesInView(320f, 10f, 50f)); }
            Assert.AreEqual(29.8f / 360f, DrawMath.ShareInView(60f, 9f / 19.5f), 1e-3f);
        }

        [Test] public void LightmapSizes()
        {
            Assert.AreEqual(144000f, DrawMath.LightmapTexels(1000f, 12f)); Assert.AreEqual(1, DrawMath.LightmapCount(144000f, 1024)); Assert.AreEqual(4, DrawMath.LightmapCount(DrawMath.LightmapTexels(4000f, 24f), 1024));
            Assert.AreEqual(1.3333f, DrawMath.Megabytes(1024, 1024, 8f), 1e-3f); Assert.AreEqual(0.593f, DrawMath.Megabytes(1024, 1024, 3.56f), 1e-3f);
        }

        [Test] public void ATriangleBudgetFollowsTheAreaOnScreen()
        {
            Assert.AreEqual(4f, DrawMath.TriangleBudget(0.4f, 1080) / (float)DrawMath.TriangleBudget(0.2f, 1080), 0.01f);
            Assert.AreEqual(DrawMath.TriangleBudget(1f, 1080), DrawMath.TriangleBudget(3f, 1080), "nothing outside the picture counts");
        }

        [Test] public void LevelsInMetresBecomeFallingHeights()
        {
            var root = new GameObject("tree"); root.transform.localScale = Vector3.one * 2f; Renderer Part() { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetParent(root.transform, false); return g.GetComponent<Renderer>(); }
            var group = Detail.Levels(root, 60f, (20f, new[] { Part() }), (60f, new[] { Part() }), (float.PositiveInfinity, new[] { Part() })); var l = group.GetLODs();
            Assert.AreEqual(20f, DrawMath.DistanceAtHeight(group.size * 2f, l[0].screenRelativeTransitionHeight, 60f), 0.01f); Assert.AreEqual(60f, DrawMath.DistanceAtHeight(group.size * 2f, l[1].screenRelativeTransitionHeight, 60f), 0.01f);
            Assert.AreEqual(0f, l[2].screenRelativeTransitionHeight, "the last level is never hidden"); Object.DestroyImmediate(root);
        }

        [Test] public void APoolReusesItsObjects()
        {
            var home = new GameObject("home").transform; int made = 0, late = ScenePool.MadeLate; var pool = new ScenePool(() => { made++; return new GameObject("x"); }, home, 3);
            Assert.AreEqual(3, made); GameObject a = null;
            for (int i = 0; i < 50; i++) { a = pool.Get(Vector3.one * i, Quaternion.identity); Assert.IsTrue(a.activeSelf); Assert.AreEqual(Vector3.one * i, a.transform.position); pool.Release(a); Assert.IsFalse(a.activeSelf); }
            Assert.AreEqual(3, made); Assert.AreEqual(late, ScenePool.MadeLate); Assert.AreEqual(1, pool.Peak); Assert.AreEqual(0, pool.Used);
            for (int i = 0; i < 4; i++) pool.Get(Vector3.zero, Quaternion.identity); Assert.AreEqual(late + 1, ScenePool.MadeLate, "the fourth was not prepared"); Object.DestroyImmediate(home.gameObject);
        }
    }
}
