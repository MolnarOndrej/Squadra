// Run in Showcase Play Mode at 16:9. Samples the actual loop, model and camera stack.
using System.Reflection;
using System.IO;
using Squadra;
var s = UnityEngine.Object.FindAnyObjectByType<Showcase>();
if (!Application.isPlaying || !s) return "Play Showcase first.";
var camera = Camera.allCameras.First(c => c.name == "Backdrop Camera");
s.SetFlying(false);
s.ShowView(ShowcaseView.Top);
s.SetFlying(true);
var flags = BindingFlags.Instance | BindingFlags.NonPublic;
var clock = typeof(Showcase).GetField("flightTime", flags);
var fly = typeof(Showcase).GetMethod("Fly", flags);
var plan = (ShowcaseFlight)typeof(Showcase).GetField("flight", flags).GetValue(s);
var dart = (DartCloseUp)s.Drive;
dart.Place(dart.transform.position, dart.transform.rotation);
var old = RenderTexture.active;
var target = camera.targetTexture;
var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, QualitySettings.antiAliasing);
var image = new Texture2D(972, 720, TextureFormat.RGB24, false);
var dir = "Temp/DartFlight/";
Directory.CreateDirectory(dir);
var frames = (int)System.Math.Round(plan.Period * 24);
var info = new System.Collections.Generic.List<string>();
try
{
    camera.targetTexture = rt;
    for (int i = 0; i < frames; i++)
    {
        double time = plan.Period * i / frames;
        if (i == (frames + 1) / 2) s.ShowView(ShowcaseView.ThreeQuarter);
        clock.SetValue(s, time);
        fly.Invoke(s, null);
        var sample = plan.Sample(time, out float heat, out var pose);
        dart.Advance((float)(plan.Period / frames));
        camera.Render();
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
        File.WriteAllBytes(dir + i + ".png", image.EncodeToPNG());
        info.Add($"{i} {time:F3} {sample.Phase} {dart.Thrust.Main:F2} {dart.Thrust.Pitch:F2} {dart.Thrust.Lift:F2} {dart.Thrust.Roll:F2} {heat:F2} {pose.Manoeuvre} {pose.Amount:F3}");
    }
    File.WriteAllLines(dir + "frames.txt", info);
}
finally
{
    camera.targetTexture = target;
    RenderTexture.active = old;
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(image);
    s.SetFlying(false);
    s.ShowModel(0);
}
return (frames, plan.Period);
