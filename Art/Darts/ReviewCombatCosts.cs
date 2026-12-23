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
using System.Linq.Expressions;
using System.Reflection;

var sandbox = Obj.FindAnyObjectByType<SandboxRun>();
if (!Application.isPlaying || !sandbox || sandbox.enabled) return "Run ReviewStress first.";
var layer = Obj.FindAnyObjectByType<FleetLayer>();
var worlds = sandbox.Worlds;
var flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public | BindingFlags.Static;
object Read(object src, string field) => src.GetType().GetField(field, flags).GetValue(src);
var style = (FleetStyle)Read(layer, "style");
var ranks = Read(layer, "ranks");
var slots = (int[])Read(ranks, "slots");
var assign = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), ranks, "Assign");
var aimMethod = typeof(FleetLayer).GetMethod("Aim", flags);
var separateMethod = typeof(FleetLayer).GetMethod("Separate", flags);
var dot = Expression.Parameter(typeof(object));
var side = Expression.Parameter(typeof(IList));
var heading = Expression.Parameter(typeof(float));
var list = Expression.Convert(side, separateMethod.GetParameters()[0].ParameterType);
var aim = Expression.Lambda<Func<object, IList, float, float>>(Expression.Call(aimMethod,
    Expression.Convert(dot, aimMethod.GetParameters()[0].ParameterType), list, heading), dot, side, heading).Compile();
var separate = Expression.Lambda<Action<IList>>(Expression.Call(Expression.Constant(layer), separateMethod,
    list, Expression.Constant(1f / 60)), side).Compile();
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
        var expected = slots.Take(n).ToArray();
        for (int i = 0; i < n; i++) slots[i] = i;
        double rankMs = Measure(() => assign(n));
        if (!expected.SequenceEqual(slots.Take(n))) throw new Exception("Rank replay changed");
        double aimMs = 0, separateMs = 0;
        for (int k = 0; k < 4; k++)
        {
            var friends = sides[k];
            var enemies = sides[k ^ 1];
            var dots = friends.Cast<object>().ToArray();
            var headings = dots.Select(d => (float)Read(d, "Heading")).ToArray();
            aimMs += Measure(() => { for (int i = 0; i < n; i++) aim(dots[i], enemies, headings[i]); });
            separateMs += Measure(() => separate(friends));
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
