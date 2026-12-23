// Run after ReviewStress.cs in the same Sandbox session.
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Squadra;
using Squadra.Simulation;
using Obj = UnityEngine.Object;
using Random = UnityEngine.Random;
using UnityEditor;
using UnityEngine.Rendering;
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
var renderers = batches.Select(b => (MeshRenderer)Read(b, "renderer")).ToArray();
var output = "Recordings/DartStress/";
var shaderText = File.ReadAllText(AssetDatabase.GetAssetPath(paint.shader))
    .Replace("Squadra/BattlefieldDart", "Hidden/Squadra/Stress")
    .Replace("#pragma vertex Vert", "#pragma vertex Vert\n            #pragma multi_compile_instancing")
    .Replace("struct Varyings", @"UNITY_INSTANCING_BUFFER_START(Ships)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Owner)
            UNITY_INSTANCING_BUFFER_END(Ships)
            struct InstanceInput { UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings")
    .Replace("float4 tint : COLOR", "InstanceInput input")
    .Replace("Varyings o;", "UNITY_SETUP_INSTANCE_ID(input); Varyings o;")
    .Replace("tint.rgb", "UNITY_ACCESS_INSTANCED_PROP(Ships, _Owner).rgb");
var shader = ShaderUtil.CreateShaderAsset(shaderText, false);
var material = new Material(paint) { shader = shader, enableInstancing = true };
var samples = new List<string>();
samples.Add("mode,count,frame,stamp,hull_ms,bytes,main_ms,gpu_ms,frame_ms");
var props = new MaterialPropertyBlock();
var rp = new RenderParams(material) { camera = camera, matProps = props, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.Off };
var timing = new FrameTiming[1];
const int chunk = 250;
var matrices = new Matrix4x4[chunk];
var colors = new Vector4[chunk];
var level = Quaternion.AngleAxis(180f, Vector3.up);
int owner = Shader.PropertyToID("_Owner");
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
        var depths = renderers.Select(r => r.transform.position.z).ToArray();
        var scale = Vector3.one * style.DartLength;
        foreach (bool instanced in new[] { false, true })
        {
            string mode = instanced ? "instances" : "batch";
            foreach (var renderer in renderers) renderer.enabled = !instanced;
            var records = new (int frame, FrameTiming t, double ms, long bytes)[90];
            for (int f = -32; f < 90; f++)
            {
                await Awaitable.NextFrameAsync();
                FrameTimingManager.CaptureFrameTimings();
                FrameTimingManager.GetLatestTimings(1, timing);
                var t = timing[0];
                long before = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                if (instanced)
                {
                    int used = 0;
                    for (int k = 0; k < ships.Length; k++)
                    {
                        var s = ships[k];
                        var pos = new Vector3(s.point.x, s.point.y, depths[s.plane]);
                        matrices[used] = Matrix4x4.TRS(pos, s.rotation * level, scale);
                        colors[used++] = s.tint;
                        if (used < chunk && k + 1 != ships.Length && ships[k + 1].plane == s.plane) continue;
                        props.SetVectorArray(owner, colors);
                        Graphics.RenderMeshInstanced(rp, model, 0, matrices, used);
                        used = 0;
                    }
                }
                else
                {
                    foreach (var b in batches) b.Begin(model, paint);
                    foreach (var s in ships) batches[s.plane].Add(s.point, s.rotation, scale.x, s.tint);
                    foreach (var b in batches) b.End();
                }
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
            if (ShaderUtil.ShaderHasError(shader)) throw new Exception(string.Join(" / ", ShaderUtil.GetShaderMessages(shader).Select(m => m.message)));
        }
    }
}
finally
{
    foreach (var renderer in renderers) renderer.enabled = true;
    Obj.DestroyImmediate(material);
    Obj.DestroyImmediate(shader);
}
return samples.Count - 1;
