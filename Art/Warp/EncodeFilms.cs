// Run after ReviewWarp.cs. Joins the pictures it took of a shot, leaving and then arriving, into one film with the sounds
// the game plays for it, as WarpSounds would: Logs/Warp/films/<shot>.mp4.
//
// Logs/Warp/encode.txt says what to do, one line each: the shots, comma separated, and the pictures per second they were
// taken at. Take them from before the first light to after the last, so that all of it is heard.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Squadra;
using Squadra.Warp;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;

const int Rate = 48000;
const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
var culture = CultureInfo.InvariantCulture;
string[] run = File.ReadAllLines("Logs/Warp/encode.txt");
int fps = int.Parse(run[1], culture);
var look = AssetDatabase.LoadAssetAtPath<WarpLook>("Assets/Squadra/Warp/WarpLook.asset");
var said = "";

float[] Clip(string name)
{
    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Squadra/Warp/Sounds/" + name + ".wav");
    clip.LoadAudioData();
    var own = new float[clip.samples * clip.channels];
    if (!clip.GetData(own, 0)) throw new System.Exception(name + " cannot be read.");
    // Both ears, at the film's rate.
    var both = new float[(int)((long)clip.samples * Rate / clip.frequency) * 2];
    for (int i = 0; i < both.Length / 2; i++)
    {
        int at = (int)((long)i * clip.frequency / Rate) * clip.channels;
        both[2 * i] = own[at];
        both[2 * i + 1] = own[at + clip.channels - 1];
    }

    return both;
}

void Mix(float[] into, float[] sound, double at, float volume, float pan)
{
    int from = (int)(at * Rate);
    for (int i = 0; i < sound.Length / 2; i++)
    {
        int to = 2 * (from + i);
        if (to < 0 || to + 1 >= into.Length) continue;
        into[to] += sound[2 * i] * volume * Mathf.Min(1f, 1f - pan);
        into[to + 1] += sound[2 * i + 1] * volume * Mathf.Min(1f, 1f + pan);
    }
}

// As ReviewWarp.cs flies them.
int DartsOf(string shot) => shot.StartsWith("fleet") || shot == "base" ? 25 : 1;
System.Numerics.Vector2[] Formation(int count)
{
    var places = new List<System.Numerics.Vector2>();
    for (int row = 0; places.Count < count; row++)
        for (int i = -row; i <= row && places.Count < count; i++)
            places.Add(new System.Numerics.Vector2(-0.95f * i, -1.35f * row - 0.25f * Mathf.Abs(i)));
    return places.ToArray();
}

foreach (string shot in run[0].Split(',').Select(name => name.Trim()))
{
    var frames = new List<string>();
    var sounds = new List<float[]>();
    foreach (WarpWay way in new[] { WarpWay.Leaving, WarpWay.Arriving })
    {
        bool leaves = way == WarpWay.Leaving;
        string dir = "Logs/Warp/films/" + shot + (leaves ? "-leaving" : "-arriving");
        var taken = Directory.GetFiles(dir, "*.jpg").Select(path => (at: double.Parse(Path.GetFileNameWithoutExtension(path), culture), path)).OrderBy(one => one.at).ToArray();
        frames.AddRange(taken.Select(one => one.path));
        var heard = new float[taken.Length * Rate / fps * 2];
        double start = taken[0].at;
        Mix(heard, Clip(leaves ? "WarpGather" : "WarpHerald"), -look.Timing.Before(way) - start, 0.9f * 0.7f, 0f);
        var wave = new WarpWave(Formation(DartsOf(shot)), look.WaveSecondsPerLength, look.LongestWave, look.Uneven);
        string[] next = leaves ? new[] { "WarpPass1", "WarpPass2", "WarpPass3", "WarpPass4" } : new[] { "WarpFall1", "WarpFall2", "WarpFall3" };
        double last = double.NegativeInfinity;
        int played = 0;
        foreach (int dart in Enumerable.Range(0, wave.Count).OrderBy(wave.DelayOf))
        {
            double at = wave.DelayOf(dart);
            if (at - last < 0.05) continue;
            last = at;
            if (dart == wave.Leader) Mix(heard, Clip(leaves ? "WarpJump" : "WarpArrive"), -start, 0.9f * 0.9f, 0f);
            else Mix(heard, Clip(next[played++ % next.Length]), at - start, 0.9f * 0.4f, played % 2 == 0 ? 0.25f : -0.25f);
        }

        sounds.Add(heard);
    }

    var picture = new Texture2D(2, 2, TextureFormat.RGB24, false);
    picture.LoadImage(File.ReadAllBytes(frames[0]));
    var video = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 15, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
    {
        frameRate = new MediaRational(fps),
        width = (uint)picture.width,
        height = (uint)picture.height,
        targetBitRate = 14000000,
    };
    var audio = new AudioTrackAttributes { sampleRate = new MediaRational(Rate), channelCount = 2, language = "" };
    string output = "Logs/Warp/films/" + shot + ".mp4";
    float[] all = sounds.SelectMany(part => part).ToArray();
    float loudest = all.Max(Mathf.Abs);
    int step = Rate / fps * 2;
    var frame = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false);
    using (var encoder = new MediaEncoder(output, video, audio))
        for (int i = 0; i < frames.Count; i++)
        {
            picture.LoadImage(File.ReadAllBytes(frames[i]));
            frame.SetPixels32(picture.GetPixels32());
            frame.Apply();
            encoder.AddFrame(frame);
            using (var samples = new NativeArray<float>(all.Skip(i * step).Take(step).ToArray(), Allocator.Temp)) encoder.AddSamples(samples);
        }

    Object.DestroyImmediate(picture);
    Object.DestroyImmediate(frame);
    said += shot + ": " + frames.Count + " pictures, loudest " + loudest.ToString("F2", culture) + ", " + new FileInfo(output).Length / 1000000 + " MB\n";
}

return said;
