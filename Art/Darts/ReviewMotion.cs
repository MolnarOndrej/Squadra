// Run in Sandbox Play Mode. Stages fights and trips at a fixed 1/60 s step, films them and records where every Dart
// is drawn in every frame, for check_motion.py to measure and pack.
//
// Logs/DartMotion/run.txt says what to do, one line each: the output folder, the scenarios (names from the list below,
// or "all"), and how many steps there are to a picture (0 for none).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Squadra;
using Squadra.Simulation;
using Squadra.Visuals;
using Obj = UnityEngine.Object;
using Random = UnityEngine.Random;

var sandbox = Obj.FindAnyObjectByType<SandboxRun>();
if (!Application.isPlaying || !sandbox) return "Play the Sandbox first.";
const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
object Read(object from, string name) => from.GetType().GetField(name, Any).GetValue(from);
object Get(object from, string name) => from.GetType().GetProperty(name, Any).GetValue(from);

string[] run = File.ReadAllLines("Logs/DartMotion/run.txt");
string folder = run[0].Trim().TrimEnd('/') + "/";
int every = int.Parse(run[2]);
var layer = (FleetLayer)Read(sandbox, "fleets");
var effects = (EffectsLayer)Read(sandbox, "effects");
var sounds = (SoundLayer)Read(sandbox, "sounds");
var worlds = sandbox.Worlds;
var camera = Camera.main;
var rig = camera.GetComponent<CameraRig>();
sandbox.enabled = false;
foreach (var doc in Obj.FindObjectsByType<UnityEngine.UIElements.UIDocument>())
    doc.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;

const float Dt = 1f / 60;
const int Wide = 1600, High = 1200;
Vector2 At(float x, float y) => new Vector2(x, y);

// Places by world, Darts and owners, how long it goes on, what happens when, and how high the picture is.
var blue = Faction.Blue;
var red = Faction.Red;
var none = Faction.Neutral;
var scenarios = new (string name, Vector2[] places, (Faction owner, int darts)[] fleets, float seconds, float height,
    Vector2 middle, (float at, Faction side, int from, int to)[] orders)[]
{
    // The usual fight: a fleet comes, fights and loses, and the defenders go home.
    ("skirmish", new[] { At(2.6f, 0.4f), At(-5.2f, -1.2f), At(30, 0), At(30, 10) },
        new[] { (red, 34), (blue, 24), (none, 0), (none, 0) }, 21f, 9.6f, At(-0.9f, 0f), new[] { (1f, blue, 1, 0) }),
    // The same from close by, to judge the guns, the wakes and the losses.
    ("close", new[] { At(2.6f, 0.4f), At(-5.2f, -1.2f), At(30, 0), At(30, 10) },
        new[] { (red, 34), (blue, 24), (none, 0), (none, 0) }, 13f, 3.9f, At(0.0f, 0.1f), new[] { (1f, blue, 1, 0) }),
    // The attackers win and settle in.
    ("conquest", new[] { At(-2.6f, -0.6f), At(4.6f, 2.0f), At(30, 0), At(30, 10) },
        new[] { (red, 16), (blue, 30), (none, 0), (none, 0) }, 21f, 9.6f, At(0.4f, 0.3f), new[] { (1f, blue, 1, 0) }),
    // A handful on either side, as at the start of a mission.
    ("handful", new[] { At(2.6f, -0.4f), At(-4.4f, 1.6f), At(30, 0), At(30, 10) },
        new[] { (red, 6), (blue, 9), (none, 0), (none, 0) }, 18f, 9.6f, At(-0.9f, 0f), new[] { (1f, blue, 1, 0) }),
    // As many as are ever drawn.
    ("large", new[] { At(2.8f, 0.4f), At(-6.0f, 0.4f), At(30, 0), At(30, 10) },
        new[] { (red, 210), (blue, 150), (none, 0), (none, 0) }, 22f, 11f, At(-0.9f, 0f), new[] { (1f, blue, 1, 0) }),
    // Lands at a free world, and comes back once it is taken.
    ("landing", new[] { At(3.4f, 1.0f), At(-4.2f, -1.0f), At(30, 0), At(30, 10) },
        new[] { (none, 0), (blue, 30), (none, 0), (none, 0) }, 24f, 9.6f, At(-0.4f, 0f), new[] { (1f, blue, 1, 0), (13f, blue, 0, 1) }),
    // More attackers come from elsewhere while the fight is on.
    ("joined", new[] { At(0.6f, 0.2f), At(-6.2f, 0.6f), At(1.4f, 5.6f), At(30, 10) },
        new[] { (red, 36), (blue, 24), (blue, 26), (none, 0) }, 22f, 12.4f, At(-1.2f, 1.8f), new[] { (1f, blue, 1, 0), (2.2f, blue, 2, 0) }),
    // A long way home in peace: there is time to turn over and brake, and everyone parked there gets new lanes.
    ("voyage", new[] { At(6.4f, 1.4f), At(-6.4f, -1.4f), At(30, 0), At(30, 10) },
        new[] { (blue, 14), (blue, 40), (none, 0), (none, 0) }, 22f, 12.4f, At(0f, 0f), new[] { (1f, blue, 1, 0) }),
};

var bodies = typeof(FleetLayer).GetField("bodies", Any);
var garrisonsOf = typeof(FleetLayer).GetField("garrisons", Any);
var transitsOf = typeof(FleetLayer).GetField("transits", Any);
Type feedbackType = typeof(FleetLayer).Assembly.GetType("Squadra.MatchFeedback");
var dotFields = new Dictionary<string, FieldInfo>();
object Dot(object dot, string name)
{
    if (!dotFields.TryGetValue(name, out var field)) dotFields[name] = field = dot.GetType().GetField(name, Any);
    return field.GetValue(dot);
}

var culture = CultureInfo.InvariantCulture;
var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.Default) { antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing) };
var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
var format = image.graphicsFormat;
var saving = new Queue<System.Threading.Tasks.Task>();
var done = new List<string>();
float volume = AudioListener.volume;
AudioListener.volume = 0f;
Time.captureDeltaTime = Dt;
try
{
    foreach (var s in scenarios)
    {
        if (run[1].Trim() != "all" && !run[1].Split(',').Select(n => n.Trim()).Contains(s.name)) continue;
        string dir = folder + s.name + "/";
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        Random.InitState(71);
        var config = new MatchConfig { EndsOnElimination = false };
        config.Players.Add(new MatchPlayer(blue));
        config.Players.Add(new MatchPlayer(red));
        for (int i = 0; i < 4; i++)
        {
            Transform t = worlds[i].transform;
            t.position = new Vector3(s.places[i].x, s.places[i].y, t.position.z);
            var node = NodeConfig.Planet(new MapPoint(s.places[i].x, s.places[i].y), s.fleets[i].owner, s.fleets[i].darts);
            node.ProductionInterval = 0;
            config.Nodes.Add(node);
        }
        var match = new Match(config);
        layer.Bind(match, worlds, sounds);
        object feedback = Activator.CreateInstance(feedbackType, Any, null, new object[] { worlds, layer, effects, sounds, rig }, null);
        feedbackType.GetMethod("Attach", Any).Invoke(feedback, new object[] { match });
        var log = new StringBuilder("frame,id,side,x,y,nx,ny,nz,tz,size,behind,main,lift,roll,heat,state\n");
        var events = new StringBuilder();
        void Note(int frame, string what) => events.Append(frame).Append(' ').Append(what).Append('\n');
        int now = 0;
        match.FleetLaunched += f => Note(now, $"launched {f.Faction} {f.Darts} to {f.TargetId} takes {f.Duration.ToString("F2", culture)}");
        match.FleetArrived += r => Note(now, $"arrived {r.Arriving} {r.ArrivingDarts} {r.Outcome}");
        match.BattleStarted += b => Note(now, $"battle {b.StationedDarts} v {b.ArrivingDarts} lasts {b.Remaining.ToString("F2", culture)}");
        match.BattleCasualties += (b, n) => Note(now, $"casualties {n} leaves {b.StationedDarts} v {b.ArrivingDarts}");
        match.BattleEnded += r => Note(now, $"ended {r.Winner} {r.Survivors}");
        var orders = new Queue<(float at, Faction side, int from, int to)>(s.orders);
        int frames = Mathf.RoundToInt(s.seconds / Dt), picture = 0;
        for (now = 0; now < frames; now++)
        {
            await Awaitable.NextFrameAsync();
            while (orders.Count > 0 && now * Dt >= orders.Peek().at)
            {
                var order = orders.Dequeue();
                if (!match.TryLaunch(order.side, order.from, order.to)) Note(now, "refused " + order);
            }
            match.Advance(Dt);
            for (int i = 0; i < 4; i++) worlds[i].Refresh(match.Nodes[i], Dt, false, false);
            layer.Tick(Dt);

            // What is really drawn, by place.
            var poses = new Dictionary<(float, float), (Vector3 nose, Vector3 top, float size)>();
            object planes = bodies.GetValue(layer);
            foreach (string plane in new[] { "upper", "lower", "farUpper", "farLower" })
            {
                object instances = Read(Read(Read(planes, plane), "hulls"), "instances");
                int left = (int)Read(instances, "count");
                foreach (object chunk in (IEnumerable)Read(instances, "chunks"))
                {
                    var matrices = (Matrix4x4[])Read(chunk, "Poses");
                    for (int k = 0; k < Math.Min(left, matrices.Length); k++)
                    {
                        Matrix4x4 m = matrices[k];
                        Vector3 along = m.GetColumn(0), up = m.GetColumn(2);
                        poses[(MathF.Round(m.m03, 4), MathF.Round(m.m13, 4))] = (-along.normalized, up.normalized, along.magnitude);
                    }
                    left -= matrices.Length;
                    if (left <= 0) break;
                }
            }
            void Row(string id, string side, Vector2 place, bool behind, DartThrust thrust, float heat, string state)
            {
                if (!poses.TryGetValue((MathF.Round(place.x, 4), MathF.Round(place.y, 4)), out var pose))
                    pose = (Vector3.zero, Vector3.zero, 0f);
                log.Append(now).Append(',').Append(id).Append(',').Append(side);
                foreach (float v in new[] { place.x, place.y, pose.nose.x, pose.nose.y, pose.nose.z, pose.top.z, pose.size })
                    log.Append(',').Append(v.ToString("F6", culture));
                log.Append(',').Append(behind ? 1 : 0);
                foreach (double v in new[] { thrust.Main, thrust.Lift, thrust.Roll, heat })
                    log.Append(',').Append(v.ToString("F3", culture));
                log.Append(',').Append(state).Append('\n');
            }
            var garrisons = (Array)garrisonsOf.GetValue(layer);
            for (int n = 0; n < garrisons.Length; n++)
            {
                object garrison = garrisons.GetValue(n);
                foreach (string list in new[] { "Stationed", "Arriving", "Coming", "Leaving" })
                {
                    foreach (object dot in (IEnumerable)Read(garrison, list))
                    {
                        object flown = Dot(dot, "Flown");
                        var flight = ((FlownDart)flown).Flight;
                        string state = list == "Leaving" ? "gone" : flight != null ? flight.Circles ? "circles" : flight.Task.ToString().ToLowerInvariant()
                            : (bool)Dot(dot, "Carrying") ? "carry" : "orbit";
                        string side = list == "Stationed" ? match.Nodes[n].Occupant.ToString() : list == "Arriving" ? Read(garrison, "ArrivingFaction").ToString() : "?";
                        Row(Dot(dot, "Id").ToString(), side, (Vector2)Dot(dot, "Position"), (bool)Dot(dot, "Behind"), (DartThrust)Dot(dot, "Thrust"),
                            (float)Dot(dot, "Heat"), state);
                    }
                }
            }
            foreach (DictionaryEntry pair in (IDictionary)transitsOf.GetValue(layer))
            {
                object transit = pair.Value;
                if ((bool)Read(transit, "Handed")) continue;
                object swarm = Read(transit, "Swarm");
                var fleet = (Fleet)Read(transit, "Fleet");
                var place = swarm.GetType().GetMethod("Position", Any);
                var heat = swarm.GetType().GetMethod("Heat", Any);
                var samples = (Array)Read(swarm, "samples");
                for (int i = 0; i < samples.Length; i++)
                {
                    var sample = (FlightSample)samples.GetValue(i);
                    Row("f" + fleet.Id + "-" + i, fleet.Faction.ToString(), (Vector2)place.Invoke(swarm, new object[] { i }), false, sample.Thrust,
                        (float)heat.Invoke(swarm, new object[] { i }), "trip" + sample.Phase);
                }
            }

            if (every <= 0 || now % every != 0) continue;
            float size = camera.orthographicSize, aspect = camera.aspect;
            Vector3 stood = camera.transform.position;
            camera.targetTexture = target;
            camera.orthographicSize = 0.5f * s.height;
            camera.transform.position = new Vector3(s.middle.x, s.middle.y, stood.z);
            camera.Render();
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = active;
            camera.targetTexture = null;
            camera.orthographicSize = size;
            camera.transform.position = stood;
            // Encoding takes longer than drawing, so it is left to a few other threads.
            byte[] raw = image.GetRawTextureData();
            string file = dir + (picture++).ToString("0000") + ".jpg";
            while (saving.Count >= 8) saving.Dequeue().Wait();
            saving.Enqueue(System.Threading.Tasks.Task.Run(() => File.WriteAllBytes(file,
                ImageConversion.EncodeArrayToJPG(raw, format, Wide, High, 0, 92))));
        }
        File.WriteAllText(dir + "darts.csv", log.ToString());
        File.WriteAllText(dir + "events.txt", events.ToString());
        File.WriteAllText(dir + "view.txt", FormattableString.Invariant($"{s.middle.x} {s.middle.y} {s.height} {Wide} {High} {every}"));
        done.Add($"{s.name}: {frames} steps, {picture} pictures");
    }
}
finally
{
    while (saving.Count > 0) saving.Dequeue().Wait();
    Time.captureDeltaTime = 0f;
    AudioListener.volume = volume;
    camera.targetTexture = null;
    Obj.Destroy(target);
    Obj.Destroy(image);
}
return string.Join("\n", done) + $"\nradii {string.Join(" ", worlds.Select(w => w.BodyRadius))}";
