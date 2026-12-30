using System.Text; using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using Squadra; using Squadra.Warp;
using Obj = UnityEngine.Object;
// Run in Play Mode: how a whole fleet's warp looks and what it costs from above on the battlefield, which the game's 2D
// renderer draws. It loads the Sandbox and draws the light alone (WarpEffects), as the battlefield's Darts are no models
// that a SquadronWarp could warp. Writes
// Logs/Warp/battlefield-<Darts>-<detail>-<tenths of a second>.png.
if (!Application.isPlaying) return "Play a scene first.";
var load = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Squadra/Sandbox/Scenes/Sandbox.unity", new LoadSceneParameters(LoadSceneMode.Single));
while (!load.isDone) await Awaitable.NextFrameAsync();
for (int i = 0; i < 20; i++) await Awaitable.NextFrameAsync();
var sb = new StringBuilder();
var look = AssetDatabase.LoadAssetAtPath<WarpLook>("Assets/Squadra/Warp/WarpLook.asset");
Camera view = Camera.main;
float length = 0.02f * 2f * view.orthographicSize;
sb.AppendLine($"{view.name} orthographic {view.orthographic} size {view.orthographicSize}, a Dart {length:F2} long, {Screen.width}x{Screen.height}");
Vector3 centre = view.transform.position; centre.z = 0f;
Quaternion lies = Quaternion.LookRotation(Vector3.right, Vector3.back);
var timings = new FrameTiming[1];

async Awaitable<(double cpu, double gpu)> Frames(WarpEffects effects, int count, double since, WarpWay way, int frames)
{
    double c = 0, g = 0; int n = 0;
    var jump = new WarpJump(look.Timing, way);
    int side = Mathf.CeilToInt(Mathf.Sqrt(count));
    for (int f = 0; f < frames; f++)
    {
        await Awaitable.NextFrameAsync();
        for (int i = 0; effects != null && i < count; i++)
        {
            int row = i / side, column = i % side;
            float back = 0.6f * row;
            Vector3 at = centre + new Vector3((0.5f * side - row) * 1.7f * length - 0.15f * view.orthographicSize, (column - 0.5f * side + 0.5f * (row % 2)) * 1.1f * length, -0.5f);
            var place = new WarpPlace(at, lies, length);
            effects.Add(place, place, jump.At(since - Mathf.Min(row * 0.09f, 1.6f)), Palette.Blue, i, look.OwnInSquadron);
        }

        effects?.Draw();
        FrameTimingManager.CaptureFrameTimings();
        if (f > 4 && FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0) { c += timings[0].cpuMainThreadFrameTime; g += timings[0].gpuFrameTime; n++; }
    }

    return (c / Mathf.Max(n, 1), g / Mathf.Max(n, 1));
}

var idle = await Frames(null, 0, 0, WarpWay.Leaving, 40);
sb.AppendLine($"nothing warps: cpu {idle.cpu:F2} gpu {idle.gpu:F2} ms");
foreach (int count in new[] { 100, 300 })
    foreach (bool close in new[] { true, false })
    {
        var effects = new WarpEffects(look, count, close ? look.Close : look.Far, 0);
        foreach (double since in new[] { 0.1, 0.8 })
        {
            var m = await Frames(effects, count, since, WarpWay.Leaving, 30);
            sb.AppendLine($"{count} Darts, {(close ? "close" : "far")} detail at {since}: cpu {m.cpu:F2} gpu {m.gpu:F2} ms");
            string path = $"Logs/Warp/battlefield-{count}-{(close ? "close" : "far")}-{(int)(since * 10)}.png";
            ScreenCapture.CaptureScreenshot(path);
            await Frames(effects, count, since, WarpWay.Leaving, 3);
        }

        effects.Destroy();
    }

return sb.ToString();
