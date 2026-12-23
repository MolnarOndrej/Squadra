// Run after ReviewStress.cs in the same Sandbox session.
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Squadra;
using Squadra.Simulation;
using Obj = UnityEngine.Object;
using Random = UnityEngine.Random;
using System.Collections;
using System.Collections.Generic;

var sandbox = Obj.FindAnyObjectByType<SandboxRun>();
if (!Application.isPlaying || !sandbox || sandbox.enabled) return "Run ReviewStress first.";
var layer = Obj.FindAnyObjectByType<FleetLayer>();
var worlds = sandbox.Worlds;
var camera = Camera.main;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
object Read(object src, string field) => src.GetType().GetField(field, flags).GetValue(src);
var style = (FleetStyle)Read(layer, "style");
var model = style.Look.BattlefieldModel;
var paint = style.Look.BattlefieldHull;
var planes = Read(layer, "bodies");
var batches = new[] { "upper", "lower" }.Select(p => (DartBatch)Read(Read(planes, p), "hulls")).ToArray();
var output = "Recordings/DartStress/Optimized/";
var fallback = new Material(paint) { enableInstancing = false };
if (!SystemInfo.supportsInstancing || !paint.enableInstancing) return "Instancing unavailable.";
var samples = new List<string>();
samples.Add("mode,count,frame,stamp,hull_ms,bytes,main_ms,gpu_ms,frame_ms");
var timing = new FrameTiming[1];
try
{
    foreach (int total in new[] { 100, 500, 1000, 2000 })
    {
        int n = total / 4;
        Random.InitState(71);
        var config = new MatchConfig { EndsOnElimination = false };
        for (int i = 0; i < 4; i++)
        {
            var p = worlds[i].Position;
            config.Nodes.Add(NodeConfig.Planet(new MapPoint(p.x, p.y), i % 2 == 0 ? Faction.Blue : Faction.Red, i < 2 ? n : 0));
        }
        var match = new Match(config);
        match.TryStageBattle(0, Faction.Red, n, out _);
        match.TryStageBattle(1, Faction.Blue, n, out _);
        layer.Bind(match, worlds, null, new DartDisplay(null, n, n, n), new[] { 0f, Mathf.PI, 0f, 0f });
        for (int i = 0; i < 4; i++) worlds[i].Refresh(match.Nodes[i], 0, false, false);
        for (int j = 0; j < 32; j++) layer.Tick(1f / 60);
        var garrisons = (Array)Read(layer, "garrisons");
        var poses = new List<(Vector2 point, Quaternion rotation, Color tint, int plane)>();
        for (int i = 0; i < 2; i++)
        foreach (string side in new[] { "Stationed", "Arriving" })
        {
            var faction = side == "Stationed" ? match.Nodes[i].Occupant : match.Nodes[i].Battle.Arriving;
            foreach (object dot in (IList)Read(garrisons.GetValue(i), side))
            {
                var q = Quaternion.AngleAxis((float)Read(dot, "Heading") * Mathf.Rad2Deg, Vector3.forward)
                    * Quaternion.AngleAxis((float)Read(dot, "Roll"), Vector3.right);
                poses.Add(((Vector2)Read(dot, "Position"), q, Palette.Of(faction).linear, (bool)Read(dot, "Low") ? 1 : 0));
            }
        }
        if (poses.Count != total) throw new Exception("Pose count mismatch");
        var ships = poses.OrderBy(p => p.plane).ToArray();
        foreach (bool instanced in new[] { false, true })
        {
            string mode = instanced ? "instances" : "batch";
            var material = instanced ? paint : fallback;
            var records = new (int frame, FrameTiming t, double ms, long bytes)[90];
            for (int f = -32; f < 90; f++)
            {
                await Awaitable.NextFrameAsync();
                FrameTimingManager.CaptureFrameTimings();
                FrameTimingManager.GetLatestTimings(1, timing);
                var t = timing[0];
                long before = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                foreach (var b in batches) b.Begin(model, material);
                foreach (var s in ships) batches[s.plane].Add(s.point, s.rotation, style.DartLength, s.tint);
                foreach (var b in batches) b.End();
                double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                if (f >= 0) records[f] = (Time.frameCount, t, ms, bytes);
            }
            ScreenCapture.CaptureScreenshot(output + mode + total + ".png");
            await Awaitable.NextFrameAsync();
            foreach (var r in records)
            {
                var t = r.t;
                samples.Add(FormattableString.Invariant($"{mode},{total},{r.frame},{t.frameStartTimestamp},{r.ms},{r.bytes},{t.cpuMainThreadFrameTime},{t.gpuFrameTime},{t.cpuFrameTime}"));
            }
            File.WriteAllLines(output + "hulls.csv", samples);
            if (batches.Any(b => (bool)Read(b, "instanced") != instanced))
                throw new Exception("Wrong render path");
        }
    }
}
finally
{
    layer.Tick(0);
    Obj.DestroyImmediate(fallback);
}
return samples.Count - 1;
