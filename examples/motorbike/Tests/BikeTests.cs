using Example.Core;
using Example.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BikeTests
{
    const float Dt = .02f;
    static readonly Vector3 TestPosition = new Vector3(8000, 0, 8000);
    Catalog catalog;
    MapData map;
    GameObject ground, motor;

    [SetUp]
    public void SetUp()
    {
        catalog = AssetDatabase.LoadAssetAtPath<Catalog>("Assets/_Example/Baked/Catalog.asset");
        map = ScriptableObject.CreateInstance<MapData>();
        ground = new GameObject("Test road") { layer = 8 };
        ground.transform.position = TestPosition + Vector3.down * .5f;
        ground.AddComponent<BoxCollider>().size = new Vector3(40, 1, 40);
        motor = new GameObject("Test bike");
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(motor);
        Object.DestroyImmediate(ground);
        Object.DestroyImmediate(map);
    }

    Bike CreateBike(int model = 0)
    {
        var bike = motor.AddComponent<Bike>();
        var info = Content.Bikes[model];
        bike.Setup(catalog.Get(info.model), info, map, new SaveData(), model == 1);
        bike.rider = RiderRig.Attach(catalog.Get("c_rider"), bike.visual, catalog.sitPose, bike.seat, true);
        Physics.SyncTransforms();
        bike.Place(TestPosition, 0);
        return bike;
    }

    [Test]
    public void ReverseBrakesBeforeMovingBackwardAndStopsOnRelease()
    {
        var bike = CreateBike();
        bike.speed = 6;
        bike.reverse = true;
        bike.Tick(Dt);
        Assert.That(bike.speed, Is.LessThan(6));
        Assert.That(bike.Velocity.z, Is.Positive);

        for (int i = 0; i < 100; i++) bike.Tick(Dt);
        Assert.That(bike.BackingUp, Is.True);
        Assert.That(bike.Velocity.z, Is.InRange(-1.16f, -1f));
        var position = bike.transform.position;
        var fuel = bike.save.fuel;
        for (int i = 0; i < 50; i++) bike.Tick(Dt);
        Assert.That(bike.transform.position.z, Is.LessThan(position.z - 1));
        Assert.That(bike.save.fuel, Is.EqualTo(fuel));

        bike.reverse = false;
        for (int i = 0; i < 10; i++) bike.Tick(Dt);
        Assert.That(bike.BackingUp, Is.False);
        Assert.That(bike.speed, Is.Zero);
        bike.reverse = bike.locked = true;
        bike.Tick(Dt);
        Assert.That(bike.speed, Is.Zero);
    }

    [TestCase(0)]
    [TestCase(1)]
    public void FeetFollowTheRoadAtRestAndReturnToThePegsAtSpeed(int model)
    {
        ground.transform.rotation = Quaternion.Euler(0, 0, 9);
        var bike = CreateBike(model);
        for (int i = 0; i < 12; i++) bike.rider.Solve(bike, Dt);
        foreach (var side in new[] { "_l", "_r" })
        {
            var ankle = bike.rider.b["foot" + side].position;
            Assert.That(Physics.Raycast(ankle + Vector3.up, Vector3.down, out var hit, 2, Bike.GroundMask), Is.True);
            Assert.That(ankle.y - hit.point.y, Is.InRange(.055f, .115f), side);
            var toe = bike.rider.b["ball" + side].position;
            Assert.That(Vector3.Dot(toe - ankle, Vector3.forward), Is.GreaterThan(.12f), side);
            var shoe = bike.rider.b["foot" + side].Find("shoes");
            Assert.That(shoe, Is.Not.Null);
            Assert.That(Vector3.Dot(shoe.up, hit.normal), Is.GreaterThan(.999f), side);
            var sole = shoe.TransformPoint(Vector3.down * RiderRig.ShoeSoleDepth);
            Assert.That(Vector3.Dot(sole - hit.point, hit.normal), Is.InRange(-.003f, .01f), side);
        }

        bike.throttle = 1;
        bike.speed = 5;
        for (int i = 0; i < 12; i++) bike.rider.Solve(bike, Dt);
        Assert.That(bike.rider.b["foot_l"].position.y - bike.transform.position.y, Is.GreaterThan(.29f));
        Assert.That(bike.rider.b["foot_r"].position.y - bike.transform.position.y, Is.GreaterThan(.29f));
    }

    [Test]
    public void FirstPersonHidesTheVisorAndThirdPersonRestoresIt()
    {
        var bike = CreateBike();
        var visor = bike.rider.Head.Find("visor").GetComponent<Renderer>();
        var camera = motor.AddComponent<CameraRig>();
        camera.bike = bike;
        camera.Set(View.Eye);
        Assert.That(visor.enabled, Is.False);
        camera.Set(View.Drone);
        Assert.That(visor.enabled, Is.True);
    }

    [Test]
    public void ParkedBikeFacesTheSameWayAsItsRiderFootTargets()
    {
        var bike = CreateBike();
        bike.Place(TestPosition, 1.2f);
        Assert.That(Vector3.Dot(bike.transform.forward, bike.Forward), Is.GreaterThan(.999f));
    }
}
