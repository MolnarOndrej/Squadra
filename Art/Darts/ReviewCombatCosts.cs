// Run after ReviewStress.cs in Sandbox play. Measure private methods without timing reflection.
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
using Unity.Collections;
using System.Reflection;

var sandbox = Obj.FindAnyObjectByType<SandboxRun>();
if (!Application.isPlaying || !sandbox || sandbox.enabled) return "Run ReviewStress first.";
var layer = Obj.FindAnyObjectByType<FleetLayer>();
var worlds = sandbox.Worlds;
var flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public | BindingFlags.Static;
object Read(object src, string field) => src.GetType().GetField(field, flags).GetValue(src);
var style = (FleetStyle)Read(layer, "style");
var ranks = Read(layer, "ranks");
var slots = (NativeArray<int>)Read(ranks, "slots");
var assign = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), ranks, "Assign");
var contacts = Read(layer, "contacts");
T Bind<T>(string name) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), contacts, name);
var set = Bind<Action<int, Vector2, Vector2, bool, Vector2>>("Set");
var enemy = Bind<Action<int, Vector2>>("Enemy");
var aim = Bind<Action<int, int>>("Aim");
var direction = Bind<Func<int, Vector2>>("Direction");
var separate = Bind<Action<int, float, float>>("Separate");
var read = contacts.GetType().GetMethod("Read");
var data = new List<string> { "total,sample,aim_ms,separate_ms,assign_one_side_ms" };
double Measure(Action work)
{
    long before = Stopwatch.GetTimestamp();
    work();
    return (Stopwatch.GetTimestamp() - before) * 1000.0 / Stopwatch.Frequency;
}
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
    // Each run removes one pair per battle, leaving exactly n Darts on each side.
    config.Nodes[0].Darts = config.Nodes[1].Darts = n + 1;
    var display = new DartDisplay(null, n + 1, n + 1, n + 1);
    for (int j = -4; j < 20; j++)
    {
        await Awaitable.NextFrameAsync();
        var match = new Match(config);
        match.TryStageBattle(0, Faction.Red, n + 1, out _);
        match.TryStageBattle(1, Faction.Blue, n + 1, out _);
        layer.Bind(match, worlds, null, display, new[] { 0f, Mathf.PI, 0f, 0f });
        match.BattleCasualties += layer.BattleCasualties;
        match.Advance(match.Battles[0].Remaining * 1.01 / (n + 1));
        layer.Tick(1f / 60);
        var garrisons = (Array)Read(layer, "garrisons");
        var sides = Enumerable.Range(0, 4).Select(i => (IList)Read(garrisons.GetValue(i / 2),
            i % 2 == 0 ? "Stationed" : "Arriving")).ToArray();
        if (sides.Any(s => s.Count != n)) throw new Exception("Expected one pair lost per battle");

        // Assign leaves starts and targets intact for the last side. Reset the permutation
        // just as Start does and verify that replaying this casualty produces the same slots.
        var expected = slots.ToArray().Take(n).ToArray();
        for (int i = 0; i < n; i++) slots[i] = i;
        double rankMs = Measure(() => assign(n));
        if (!expected.SequenceEqual(slots.ToArray().Take(n))) throw new Exception("Rank replay changed");
        double aimMs = 0, separateMs = 0;
        for (int k = 0; k < 4; k++)
        {
            var friends = sides[k];
            var enemies = sides[k ^ 1];
            var dots = friends.Cast<object>().ToArray();
            var positions = dots.Select(d => (Vector2)Read(d, "Position")).ToArray();
            var shifts = dots.Select(d => (Vector2)Read(d, "Separation")).ToArray();
            var low = dots.Select(d => (bool)Read(d, "Low")).ToArray();
            var targets = enemies.Cast<object>().Select(d => (Vector2)Read(d, "Position")).ToArray();
            var forward = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float heading = (float)Read(dots[i], "Heading");
                forward[i] = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
                set(i, positions[i], shifts[i], low[i], forward[i]);
                enemy(i, targets[i]);
            }
            aimMs += Measure(() => aim(n, n));
            separateMs += Measure(() => separate(n, style.DartLength, 1f / 60));

            // Independently check against the unpruned ordered scans. Include the
            // accumulated separation as well as positions, since it affects later ticks.
            if (j != 0) continue;
            float share = 0.5f * (1f - Mathf.Exp(-60f * (1f / 60)));
            for (int i = 0; i < n; i++)
            {
                float best = float.PositiveInfinity;
                Vector2 wanted = default;
                foreach (var point in targets)
                {
                    Vector2 delta = point - positions[i];
                    if (delta.sqrMagnitude >= best || Vector2.Dot(forward[i], delta) <= 0f) continue;
                    best = delta.sqrMagnitude;
                    wanted = delta;
                }
                if (!wanted.Equals(direction(i))) throw new Exception($"Target changed at {i}");
                for (int b = 0; b < i; b++)
                {
                    Vector2 apart = positions[i] - positions[b];
                    float gap = style.DartLength * (low[i] == low[b] ? .9f : .51f);
                    if (apart.sqrMagnitude >= gap * gap) continue;
                    float distance = apart.magnitude;
                    Vector2 axis = distance > .0001f ? apart / distance : Vector2.up;
                    Vector2 shift = axis * ((gap - distance) * share);
                    positions[i] += shift;
                    shifts[i] += shift;
                    positions[b] -= shift;
                    shifts[b] -= shift;
                }
            }
            for (int i = 0; i < n; i++)
            {
                object[] values = { i, null, null };
                read.Invoke(contacts, values);
                if (!positions[i].Equals((Vector2)values[1]) || !shifts[i].Equals((Vector2)values[2]))
                    throw new Exception($"Separation changed at {i}");
            }
        }
        if (j >= 0) data.Add(FormattableString.Invariant($"{total},{j},{aimMs},{separateMs},{rankMs}"));
    }
}
File.WriteAllLines("Recordings/DartStress/Optimized/costs.csv", data);
var batch = (DartBatch)Read(Read(Read(layer, "bodies"), "upper"), "hulls");
var model = style.Look.BattlefieldModel;
int limit = (int)Read(batch, "MostVertices") / model.vertexCount;
var fallback = new Material(style.Look.BattlefieldHull) { enableInstancing = false };
batch.Begin(model, fallback);
for (int i = 0; i < limit; i++)
    if (!batch.Add(new Vector2(i % 60, i / 60) * 0.3f, Quaternion.identity, style.DartLength, Color.white))
        throw new Exception($"Missing body {i}");
batch.End();
var mesh = (Mesh)Read(batch,"mesh");
if (mesh.vertexCount != limit * model.vertexCount || mesh.GetIndexCount(0) != limit * model.GetIndexCount(0))
    throw new Exception("Incomplete batch");
string result = $"{limit} bodies, {mesh.vertexCount} vertices, {mesh.GetIndexCount(0)} indices, max index {mesh.triangles.Max()}";
layer.Tick(0);
Obj.DestroyImmediate(fallback);
return result;
