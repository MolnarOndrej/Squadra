// Start in fresh Sandbox play. Run the cost and hull checks before exiting play.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Squadra;
using Squadra.Simulation;
using Squadra.Visuals;
using Obj = UnityEngine.Object;
using Random = UnityEngine.Random;

var sandbox = Obj.FindAnyObjectByType<SandboxRun>();
if (!Application.isPlaying || !sandbox || !sandbox.enabled) return "Start a fresh Sandbox play session.";
var layer = Obj.FindAnyObjectByType<FleetLayer>();
var worlds = sandbox.Worlds;
var camera = Camera.main;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var style = (FleetStyle)typeof(FleetLayer).GetField("style", flags).GetValue(layer);
var shape = style.Look.BattlefieldModel;
var filters = layer.GetComponentsInChildren<MeshFilter>();
object Read(object src, string name) =>
    src.GetType().GetField(name, flags | System.Reflection.BindingFlags.Public).GetValue(src);
var planes = Read(layer, "bodies");
// Parked Darts beyond their world are drawn apart, at the same two heights.
var hulls = new[] { "upper", "lower", "farUpper", "farLower" }.Select(p => Read(Read(planes, p), "hulls")).ToArray();
var instances = hulls.Select(h => Read(h, "instances")).ToArray();
var counts = instances.Select(h => h?.GetType().GetField("count", flags)).ToArray();
var drives = filters.Where(f => f.name == "Dart Drives").Select(f => f.sharedMesh).ToArray();
if (worlds.Count != 4 || drives.Length != 4) return "Expected four worlds and four planes.";
var output = "Recordings/DartStress/Optimized/";
Directory.CreateDirectory(output);
File.WriteAllText(output + "system.txt", $"{Application.unityVersion} {SystemInfo.processorType} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} AA {QualitySettings.antiAliasing} vSync {QualitySettings.vSyncCount} target {Application.targetFrameRate} vertices {shape.vertexCount} indices {shape.GetIndexCount(0)}");
sandbox.SetPaused(true);
sandbox.enabled = false;
foreach (var doc in Obj.FindObjectsByType<UnityEngine.UIElements.UIDocument>()) doc.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
const float dt = 1f / 60;
var timing = new FrameTiming[1];
var rows = new System.Collections.Generic.List<string>();
rows.Add("case,target,frame,stamp,frame_ms,main_ms,render_ms,gpu_ms,wall_ms,advance_ms,tick_ms,advance_B,tick_B,expected,upper,lower,far,quads,shots,sparks");
double Ms(long start, long end) => (end - start) * 1000.0 / Stopwatch.Frequency;
int Count(int index)
{
    if (counts[index] != null && style.Look.BattlefieldHull.enableInstancing)
        return (int)counts[index].GetValue(instances[index]);
    var mesh = (Mesh)Read(hulls[index], "mesh");
    int n = mesh.vertexCount / shape.vertexCount;
    if (mesh.vertexCount != n * shape.vertexCount || mesh.GetIndexCount(0) != n * shape.GetIndexCount(0))
        throw new Exception("Incomplete geometry");
    return n;
}
// Darts that were shot down but still fly on, burning.
int Burning() => ((Array)Read(layer, "garrisons")).Cast<object>()
    .Sum(garrison => ((System.Collections.ICollection)Read(garrison, "Leaving")).Count);
void CheckFraming()
{
    void Check(Vector3 v)
    {
        var p = camera.WorldToViewportPoint(v);
        if (!(p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1 && p.z > 0))
            throw new Exception($"Out of frame {v} at {p}");
    }
    var points = shape.vertices;
    for (int i = 0; i < hulls.Length; i++)
    {
        if (!(bool)Read(hulls[i], "instanced"))
        {
            foreach (var v in ((Mesh)Read(hulls[i], "mesh")).vertices) Check(v);
            continue;
        }
        int remaining = Count(i);
        foreach (var chunk in (System.Collections.IEnumerable)Read(instances[i], "chunks"))
        {
            var poses = (Matrix4x4[])chunk.GetType().GetField("Poses").GetValue(chunk);
            for (int k = 0; k < Math.Min(remaining, poses.Length); k++)
                foreach (var point in points) Check(poses[k].MultiplyPoint3x4(point));
            remaining -= poses.Length;
        }
        if (remaining > 0) throw new Exception("Missing instance data");
    }
}
foreach (string mode in new[] { "orbit", "flight", "battle", "loss", "repeat" })
foreach (int target in new[] { 100, 500, 1000, 2000 })
{
    bool flight = mode == "flight";
    bool losses = mode == "loss" || mode == "repeat";
    bool fight = mode == "battle" || losses;
    int n = target / (flight ? 2 : 4);
    int actual = mode == "battle" ? n * 3 : n;
    Random.InitState(71);
    var config = new MatchConfig { EndsOnElimination = false };
    config.Players.Add(new MatchPlayer(Faction.Blue));
    config.Players.Add(new MatchPlayer(Faction.Red));
    for (int i = 0; i < 4; i++)
    {
        float x = i % 2 == 0 ? -8.5f : 8.5f;
        if (flight) x = i % 2 == 0 ? -12 : 12;
        float y = fight ? (i < 2 ? 0 : 30) : (i < 2 ? -6 : 6);
        if (!fight && !flight) y = i < 2 ? -8 : 8;
        var t = worlds[i].transform;
        t.position = new Vector3(x, y, t.position.z);
        var node = NodeConfig.Planet(new MapPoint(x, y), i % 2 == 0 ? Faction.Blue : Faction.Red,
            flight || (fight && i >= 2) ? 0 : actual);
        node.ProductionInterval = 0;
        config.Nodes.Add(node);
    }
    var match = new Match(config);
    if (fight)
    {
        for (int i = 0; i < 2; i++)
            if (!match.TryStageBattle(i, i == 0 ? Faction.Red : Faction.Blue, actual, out var error))
                throw new Exception(error);
    }
    if (flight)
    {
        if (!match.TryPlaceFleet(Faction.Blue, n, 0, 1, .64, out _, out var error)
            || !match.TryPlaceFleet(Faction.Red, n, 3, 2, .64, out _, out error))
            throw new Exception(error);
    }
    var display = new DartDisplay(null, n, n, n);
    layer.Bind(match, worlds, null, display, new[] { 0f, Mathf.PI, 0f, 0f });
    match.BattleCasualties += layer.BattleCasualties;
    match.BattleEnded += layer.BattleEnded;
    float half = fight ? 10f : flight ? 11f : 17f;
    camera.GetComponent<CameraRig>().Frame(new Rect(-10, -half, 20, 2 * half), Squadra.Viewpoint.CoveredEdges.None);
    var records = new (int frame, FrameTiming t, double wall, double advance, double tick,
        long advanceBytes, long tickBytes, int expected, int upper, int lower, int far, int quads, int shots, int sparks)[120];
    // How many hulls the battles are to show: as many of the first ones as there still are of the Darts. A hull may fall a
    // moment before or after its Dart, with the shot that hits it, so this can also say how many there are to be.
    int Hulls(float ahead)
    {
        int hulls = 0;
        foreach (var battle in match.Battles)
        {
            int falls = 0;
            while (battle.TimeToLoss(battle.Stationed, falls + 1) <= ahead) falls++;
            hulls += 2 * (int)Math.Ceiling(n * Math.Max(0, battle.StationedDarts - falls - (ahead > 0f ? 1 : 0)) / (double)actual - 1e-6);
        }
        return Math.Min(target, hulls);
    }
    var earlier = new Queue<int>(new[] { target });
    long previous = 0;
    for (int i = -48; i < 120; i++)
    {
        await Awaitable.NextFrameAsync();
        long now = Stopwatch.GetTimestamp();
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, timing) == 0 && i >= 0) throw new Exception("Missing frame timing");
        var f = timing[0];
        // Warm movement without consuming the initial one-to-one casualty sample.
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        if (!losses || i >= 0) match.Advance(dt);
        long end = Stopwatch.GetTimestamp();
        long b1 = GC.GetAllocatedBytesForCurrentThread();
        for (int j = 0; j < 4; j++) worlds[j].Refresh(match.Nodes[j], dt, false, false);
        long b2 = GC.GetAllocatedBytesForCurrentThread();
        long beginTick = Stopwatch.GetTimestamp();
        layer.Tick(dt);
        long endTick = Stopwatch.GetTimestamp();
        long b3 = GC.GetAllocatedBytesForCurrentThread();
        int expected = target, fewest = target, most = target;
        if (fight)
        {
            expected = Hulls(0f);
            fewest = Hulls(BattleLosses.Foresees);
            earlier.Enqueue(expected);
            most = earlier.Peek();
            if (earlier.Count > BattleLosses.Foresees / dt) earlier.Dequeue();
        }
        int upper = Count(0), lower = Count(1), far = Count(2) + Count(3), drawn = upper + lower + far;
        if (drawn < fewest || drawn > most || match.Battles.Count != (fight ? 2 : 0))
            throw new Exception($"{mode} {target} frame {i}: expected {expected} from {fewest} to {most}, found {upper}+{lower}+{far}");
        int fighting = layer.StationedDots(0) + layer.ArrivingDots(0) + layer.StationedDots(1) + layer.ArrivingDots(1), burning = Burning();
        if (fight && drawn != fighting + burning)
            throw new Exception($"{mode} {target} frame {i}: not every hull is drawn: {drawn} of {fighting} and {burning} burning");
        if (i == -32 || i == -16 || i == 119) CheckFraming();
        if (i >= 0)
        {
            int quads = drives.Sum(d => d.vertexCount) / 4;
            records[i] = (Time.frameCount, f, Ms(previous, now), Ms(start, end), Ms(beginTick, endTick),
                b1 - b0, b3 - b2, expected, upper, lower, far, quads, layer.ShotsInFlight, layer.SparkCount);
        }
        previous = now;
    }
    foreach (var r in records)
    {
        var f = r.t;
        rows.Add(FormattableString.Invariant($"{mode},{target},{r.frame},{f.frameStartTimestamp},{f.cpuFrameTime},{f.cpuMainThreadFrameTime},{f.cpuRenderThreadFrameTime},{f.gpuFrameTime},{r.wall},{r.advance},{r.tick},{r.advanceBytes},{r.tickBytes},{r.expected},{r.upper},{r.lower},{r.far},{r.quads},{r.shots},{r.sparks}"));
    }
    File.WriteAllLines(output + "frames.csv", rows);
    if (mode != "repeat") ScreenCapture.CaptureScreenshot(output + mode + target + ".png");
    await Awaitable.NextFrameAsync();
    await Awaitable.NextFrameAsync();
}
return $"Saved {rows.Count - 1} samples. Run the cost and hull checks or exit play.";
