// Run in Showcase Play Mode. Films the warp at a fixed step, for pack_films.py to lay out and pack.
//
// Logs/Warp/run.txt says what to do, one line each: the output folder, the shots (names from the list below, or "all"),
// which way ("leaving", "arriving"), from and to which second round the first jump, pictures per second, and the
// picture's height.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Squadra;
using Squadra.Visuals;
using Squadra.Warp;
using UnityEditor;
using Obj = UnityEngine.Object;

var showcase = Obj.FindAnyObjectByType<Showcase>(FindObjectsInactive.Include);
if (!Application.isPlaying || !showcase) return "Play the Showcase first.";
const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
var culture = CultureInfo.InvariantCulture;

string[] run = File.ReadAllLines("Logs/Warp/run.txt");
string folder = run[0].Trim().TrimEnd('/') + "/";
var ways = run[2].Split(',').Select(w => w.Trim() == "arriving" ? WarpWay.Arriving : WarpWay.Leaving).ToArray();
float[] span = run[3].Split(',').Select(v => float.Parse(v, culture)).ToArray();
float rate = float.Parse(run[4], culture);
int high = int.Parse(run[5]), wide = high * 16 / 9;

var orbit = (ShowcaseCamera)typeof(Showcase).GetField("orbit", Any).GetValue(showcase);
var backdrop = (Camera)typeof(ShowcaseCamera).GetField("drawnOver", Any).GetValue(orbit);
Camera view = orbit.Camera;
GameObject prefab = showcase.Models[0].Model;
showcase.enabled = false; // which takes its own model away
foreach (var doc in Obj.FindObjectsByType<UnityEngine.UIElements.UIDocument>())
    doc.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;

// Behind the leader in rows of 1, 3, 5... Darts, seen as the battlefield lies: front along +X, top along -Z.
Vector3[] Arrow(int count)
{
    var places = new List<Vector3>();
    for (int row = 0; places.Count < count; row++)
        for (int i = -row; i <= row && places.Count < count; i++)
            places.Add(new Vector3(-1.35f * row - 0.25f * Mathf.Abs(i), 0.95f * i, 0.12f * Mathf.Sin(row * 2.1f + i * 1.7f)));
    Vector3 middle = places.Aggregate(Vector3.zero, (sum, p) => sum + p) / places.Count;
    return places.Select(p => p - middle).ToArray();
}

// How many Darts, where the camera stands, where it looks, and its field of view; at 0 the view's height without perspective.
var shots = new (string name, int darts, Vector3 eye, Vector3 at, float fov, float height)[]
{
    ("rear", 1, new Vector3(-3.6f, -3.3f, -2.1f), new Vector3(0.9f, 0f, 0f), 34f, 0f),
    ("side", 1, new Vector3(0.9f, -6.4f, -0.9f), new Vector3(0.9f, 0f, 0f), 34f, 0f),
    ("front", 1, new Vector3(4.6f, -3.0f, -1.5f), new Vector3(0.7f, 0f, 0f), 34f, 0f),
    ("top", 1, new Vector3(1f, 0f, -20f), new Vector3(1f, 0f, 0f), 0f, 4.5f),
    ("fleet", 25, new Vector3(-14.5f, -9f, -7.5f), new Vector3(3.2f, 0f, 0f), 34f, 0f),
    ("fleetside", 25, new Vector3(1f, -22f, -5f), new Vector3(1f, 0f, 0f), 34f, 0f),
    ("fleettop", 25, new Vector3(2f, 0f, -40f), new Vector3(2f, 0f, 0f), 0f, 15f),
    ("three", 3, new Vector3(-5.2f, -4.4f, -2.6f), new Vector3(0.9f, 0f, 0f), 34f, 0f),
};

var look = AssetDatabase.LoadAssetAtPath<WarpLook>("Assets/Squadra/Warp/WarpLook.asset");
int layer = LayerMask.NameToLayer(Showcase.ModelLayer);
var target = new RenderTexture(wide, high, 24, RenderTextureFormat.Default) { antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing) };
var image = new Texture2D(wide, high, TextureFormat.RGB24, false);
var format = image.graphicsFormat;
var saving = new Queue<System.Threading.Tasks.Task>();
var said = new StringBuilder();
float volume = AudioListener.volume;
AudioListener.volume = 0f;
var warp = new GameObject("Reviewed Warp").AddComponent<SquadronWarp>();
warp.Look = look;
warp.View = view;
try
{
    foreach (var shot in shots)
    {
        if (run[1].Trim() != "all" && !run[1].Split(',').Select(n => n.Trim()).Contains(shot.name)) continue;
        var darts = new List<GameObject>();
        foreach (Vector3 place in Arrow(shot.darts))
        {
            var holder = new GameObject("Reviewed Dart");
            holder.transform.position = place;
            GameObject dart = Obj.Instantiate(prefab, holder.transform);
            foreach (Transform part in dart.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
            var engine = dart.GetComponentInChildren<IEngineControl>();
            if (engine != null) engine.EngineCastsLight = shot.darts <= 3;
            holder.layer = layer;
            darts.Add(holder);
        }

        view.transform.SetPositionAndRotation(shot.eye, Quaternion.LookRotation(shot.at - shot.eye, shot.fov > 0f ? Vector3.back : Vector3.up));
        view.orthographic = shot.fov <= 0f;
        view.orthographicSize = 0.5f * shot.height;
        view.fieldOfView = Mathf.Max(shot.fov, 1f);
        view.nearClipPlane = 0.05f;
        view.farClipPlane = 1000f;
        view.ResetProjectionMatrix();
        view.aspect = (float)wide / high;
        await Awaitable.NextFrameAsync();

        foreach (WarpWay way in ways)
        {
            string name = shot.name + "-" + (way == WarpWay.Leaving ? "leaving" : "arriving");
            string dir = folder + name + "/";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            if (!warp.Begin(way, darts)) return "It would not begin.";
            said.AppendLine(name + ": first jump at " + warp.FirstJumpAt.ToString("F2", culture) + ", last at "
                + warp.LastJumpAt.ToString("F2", culture) + ", all over at " + warp.Seconds.ToString("F2", culture));
            float from = Mathf.Max(-(float)warp.FirstJumpAt, span[0]), to = Mathf.Min((float)(warp.Seconds - warp.FirstJumpAt), span[1]);
            // The effects of the Dart get their run up.
            for (float t = 0f; t < from + (float)warp.FirstJumpAt; t += 0.1f) warp.Show(t, 0.1f);
            for (int i = 0; from + i / rate <= to + 1e-4f; i++)
            {
                await Awaitable.NextFrameAsync();
                warp.Show(warp.FirstJumpAt + from + i / rate, 1f / rate);
                backdrop.targetTexture = target;
                backdrop.Render();
                RenderTexture active = RenderTexture.active;
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
                RenderTexture.active = active;
                backdrop.targetTexture = null;
                byte[] raw = image.GetRawTextureData();
                string file = dir + (from + i / rate).ToString("+0.000;-0.000", culture) + ".jpg";
                while (saving.Count >= 8) saving.Dequeue().Wait();
                saving.Enqueue(System.Threading.Tasks.Task.Run(() => File.WriteAllBytes(file,
                    ImageConversion.EncodeArrayToJPG(raw, format, (uint)wide, (uint)high, 0, 93))));
            }

            warp.Stop();
            foreach (GameObject dart in darts) dart.SetActive(true);
        }

        foreach (GameObject dart in darts) Obj.Destroy(dart);
    }
}
finally
{
    while (saving.Count > 0) saving.Dequeue().Wait();
    AudioListener.volume = volume;
    Obj.Destroy(warp.gameObject);
    Obj.Destroy(target);
    Obj.Destroy(image);
    view.ResetAspect();
}

return said.ToString();
