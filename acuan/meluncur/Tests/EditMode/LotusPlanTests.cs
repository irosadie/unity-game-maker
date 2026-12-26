using System.Linq;
using NUnit.Framework;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Tests
{
    public class LotusPlanTests
    {
        [Test]
        public void EveryLotusFieldIsLushAndLeavesOpenWaterToSurf()
        {
            var missions = MissionCatalog.All.Where(m => m.target != null && m.target.Exists).ToList();
            Assert.That(missions.Count, Is.EqualTo(6));
            foreach (var m in missions)
            {
                var route = new RouteProfile(m); var plan = new LotusPlan(route);
                Debug.Log($"TERATAI {m.id}: {plan.Spots.Count} rumpun, jari-jari {plan.Radius:0}, " + string.Join(" ", plan.Spots.GroupBy(s => s.kind).Select(g => g.Key + "=" + g.Count())));
                Assert.That(plan.Spots.Count, Is.InRange(150, 600), m.id);
                Assert.That(plan.Spots.Count(s => s.kind != LotusKind.Pads), Is.GreaterThan(40), m.id);
                for (int lane = -1; lane <= 1; lane++)
                    for (float z = plan.Centre.z - plan.Radius; z <= plan.Centre.z + plan.Radius; z += 0.5f)
                    {
                        float x = plan.LaneX(lane, z), half = lane == 0 ? LotusPlan.MainLane : LotusPlan.SideLane;
                        foreach (var s in plan.Spots)
                            Assert.That(Vector2.Distance(new Vector2(x, z), new Vector2(s.position.x, s.position.z)), Is.GreaterThanOrEqualTo(half + s.Reach - 0.3f), $"{m.id} jalur {lane} z={z}");
                        Assert.That(route.IsWater(x, z) && Mathf.Abs(x - route.CenterX(z)) < route.HalfWidth(z), Is.True, $"{m.id} jalur {lane} z={z} keluar sungai");
                    }
            }
        }

        [Test]
        public void LotusMeshesStayInsideTheirReach()
        {
            var names = new[] { "teratai_daun", "teratai_hias", "teratai_putih", "teratai_mekar", "teratai_mekar_putih" };
            for (int i = 0; i < names.Length; i++)
                for (int lod = 0; lod < 2; lod++)
                {
                    var mesh = Resources.Load<Mesh>($"World/Scan/{names[i]}_{lod}");
                    Assert.That(mesh, Is.Not.Null, names[i]);
                    Assert.That(mesh.vertices.Max(v => new Vector2(v.x, v.z).magnitude), Is.LessThanOrEqualTo(LotusPlan.Reach((LotusKind)i)), names[i] + lod);
                }
        }
    }
}
