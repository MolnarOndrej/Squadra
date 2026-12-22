using System;
using Squadra;
using Squadra.Simulation;
using Object = UnityEngine.Object;

var sandbox = Object.FindAnyObjectByType<SandboxRun>();
var mission = Object.FindAnyObjectByType<GameController>();
if (!Application.isPlaying || (!sandbox && !mission)) return "Play Sandbox or Mission first.";
if (mission && (!mission.Paused || mission.Mission.Name != "First Contact" || mission.Match.Nodes[0].Darts != 30))
    return "Pause First Contact at the start (30 Darts).";
if (sandbox && !sandbox.Paused)
{
    sandbox.ResetSetup();
    sandbox.SetPaused(true);
    return "Starting layout paused. Run again after a frame.";
}
var worlds = sandbox ? sandbox.Worlds : mission.Worlds;
var match = sandbox ? sandbox.Session.Match : mission.Match;
var layer = Object.FindAnyObjectByType<FleetLayer>();
var oldBodies = layer.transform.Find("Dart Bodies").GetComponent<MeshRenderer>();
var oldTrails = layer.GetComponent<MeshRenderer>();
var dots = oldBodies.GetComponent<MeshFilter>().sharedMesh;
var labels = Object.FindObjectsByType<TMPro.TextMeshPro>().Where(t => t.enabled && t.name.StartsWith("Fleet")).ToArray();
var anchors = Object.FindObjectsByType<TMPro.TextMeshPro>().ToDictionary(t => t, t => t.transform.position);
var cam = Camera.main;
var pos = cam.transform.position;
var size = cam.orthographicSize;
var rig = cam.GetComponent<CameraRig>();
var lens = rig.Lens;
var map = lens.WholeMap;
var initial = lens.Shown;
var backdrop = Object.FindAnyObjectByType<Backdrop>();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var place = lens.GetType().GetMethod("Place", flags);
var clamp = lens.GetType().GetMethod("Clamp", flags);
void Frame(Squadra.Viewpoint.MapPoint point, double height)
{
    var clamped = clamp.Invoke(lens, new object[] { point, height });
    place.Invoke(lens, new object[] { clamped, height });
    rig.Apply();
    backdrop.SendMessage("LateUpdate");
    if (mission) mission.Hud.SendMessage("LateUpdate");
}
var dir = "Temp/DartFormations/" + (sandbox ? "sandbox-" : "mission-");
System.IO.Directory.CreateDirectory("Temp/DartFormations");
var result = FormattableString.Invariant($"View {pos} h={2*size}, whole {map.Height}, frame {Time.frameCount}");
var counts = typeof(FleetLayer).Assembly.GetType("Squadra.DartFormations");
int Count(int n, bool moving = false) => (int)counts.GetMethod(moving ? "TravellingDots" : "StationedDots")
    .Invoke(null, new object[] { n, DartDisplay.Default });

// Insert lighting setup
group.name = "Formation review";
shape.uv = litCodes;
fields.FindProperty("dartMaterial").objectReferenceValue = finish;
fields.ApplyModifiedPropertiesWithoutUndo();
batch = new DartBatch(filter, renderer);
var wake = new GameObject("Review trails");
wake.transform.position = new Vector3(0, 0, -1.9f);
var dotsRenderer = wake.AddComponent<MeshRenderer>();
dotsRenderer.sharedMaterial = oldTrails.sharedMaterial;
dotsRenderer.sortingOrder = oldTrails.sortingOrder;
var trails = new DotBatch(wake.AddComponent<MeshFilter>());
var active = RenderTexture.active;
var target = cam.targetTexture;
var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, 8);
var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
float length = .24f;
// A second review batch puts the lower flight plane behind the upper one.
// Keep both reliefs opaque, with the approved length and the same light direction.
var lower = new GameObject("Lower flight plane");
lower.transform.position = group.transform.position + Vector3.forward * .15f;
var lowerFilter = lower.AddComponent<MeshFilter>();
var lowerBatch = new DartBatch(lowerFilter, lower.AddComponent<MeshRenderer>());
var lowerStyle = Object.Instantiate(style);
var dim = new Material(finish);
dim.SetFloat("_PaintLight", .32f * finish.GetFloat("_PaintLight"));
dim.SetFloat("_Polish", .38f * finish.GetFloat("_Polish"));
dim.SetColor("_Eye", .5f * finish.GetColor("_Eye"));
using (var edit = new SerializedObject(lowerStyle))
{
    edit.FindProperty("dartMaterial").objectReferenceValue = dim;
    edit.ApplyModifiedPropertiesWithoutUndo();
}
string layout = "";
bool layered = false;
bool independent = false;
var beneath = new System.Collections.Generic.HashSet<int>();
var poses = new System.Collections.Generic.List<(Vector2 point, float angle, Color paint)>();
Vector2 Unit(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
void Add(Vector2 point, float angle, Faction faction) => poses.Add((point, angle, Palette.Of(faction).linear));

void Low(Vector2 point, float angle, Faction faction)
{
    beneath.Add(poses.Count);
    Add(point, angle, faction);
}

// Unequal populations prevent all ships from passing in pairs at once.
// In two seconds the nearer layer advances two places and the further layer one.
void Flyover(WorldView world, int count, Faction faction, float phase)
{
    int inner = Mathf.RoundToInt(count * .44f);
    for (int ring = 0; ring < 2; ring++)
    {
        int total = ring == 0 ? inner : count - inner;
        float radius = world.OrbitRadius + (ring == 0 ? -.14f : .19f);
        for (int plane = 0; plane < 2; plane++)
        {
            int upper = total / 2 + 1;
            int n = plane == 0 ? upper : total - upper;
            float separation = independent ? .108f : .078f;
            float r = radius + (plane == 0 ? .5f : -.5f) * separation;
            for (int i = 0; i < n; i++)
            {
                float a = (i + .4f * ring + phase * (2 - plane)) * 2 * Mathf.PI / n + .21f;
                if (plane == 1) a -= .074f / r;
                float drift = .012f * Mathf.Sin(3 * a + ring);
                if (independent)
                {
                    // Vary the spacing along each path. The pass repeats after a whole number of slots.
                    a += .036f * Mathf.Sin(5 * a + plane + ring);
                    drift = .017f * Mathf.Sin(4 * a + 2.4f * plane + ring);
                }
                var p = world.Position + Unit(a) * (r + drift);
                if (plane == 1) Low(p, a + Mathf.PI / 2, faction);
                else Add(p, a + Mathf.PI / 2, faction);
            }
        }
    }
    world.GetComponentInChildren<TMPro.TextMeshPro>().transform.position =
        world.Position + Vector2.down * (world.OrbitRadius + .72f);
}

void Orbit(WorldView world, int count, Faction faction)
{
    if (layered && count > 32)
    {
        Flyover(world, count, faction, 0);
        return;
    }
    // Keep three lanes. Share the load by circumference once the inner one fills.
    const float pitch = .32f;
    float inner = world.OrbitRadius - .15f;
    const float laneGap = .285f;
    int Capacity(float r) => Mathf.FloorToInt(2 * Mathf.PI * r / pitch);
    while (Capacity(inner) + Capacity(inner + laneGap) + Capacity(inner + 2 * laneGap) < count)
        inner += .02f;
    // A rotating lane reserves its full envelope so the count stays still.
    if (count > 0)
    {
        var label = world.GetComponentInChildren<TMPro.TextMeshPro>();
        float outer = inner + Mathf.Min(count - 1, 2) * laneGap;
        label.transform.position = world.Position + Vector2.down * Mathf.Max(world.OrbitRadius + .62f, outer + .48f);
    }
    int left = count;
    for (int lane = 0; lane < 3; lane++)
    {
        float r = inner + lane * laneGap;
        int n = Mathf.Min(Mathf.CeilToInt(left / (3f - lane)), Capacity(r));

        left -= n;
        for (int i = 0; i < n; i++)
        {
            float step = 2 * Mathf.PI / n;
            float a = step * (i + lane * .35f + .11f) + .29f;
            float spare = Mathf.Max(0, step - pitch / r);
            a += .32f * spare * Mathf.Sin(i * 2.4f + lane * 3);
            Add(world.Position + Unit(a) * (r + .012f * Mathf.Sin(i * 1.7f + lane)), a + Mathf.PI / 2, faction);
        }
    }
}

void Fronts(WorldView world, float axis, WorldState state)
{
    // Grow the rows outwards. Allocate more columns where the arc is longer.
    const float row = .34f, pitch = .26f, maxArc = 2.66f;
    float first = world.BodyRadius + .20f;
    if (layered && Count(state.Darts) > 32) first += independent ? .12f : .08f;
    float Capacity(float r, int rows) => rows * (r + (rows - 1) * row * .5f) * maxArc / pitch;
    float front = 0;
    for (int side = 0; side < 2; side++)
    {
        int count = Count(side == 0 ? state.Darts : state.ArrivingDarts);
        int lowCount = layered && count > 32 ? Mathf.RoundToInt(count * .47f) : 0;
        if (independent && lowCount > 0)
        {
            // Give each height its own arc and population. Spread the rear rows into the gaps.
            const float stride = .40f;
            for (int level = 0; level < 2; level++)
            {
                int remaining = level == 0 ? count - lowCount : lowCount;
                float back = level == 0 ? 0 : (side == 0 ? -.15f : .15f);
                for (int j = 0; j < 3; j++)
                {
                    float r = first + stride * j + back;
                    int n = Mathf.RoundToInt(remaining * r / ((3 - j) * (r + .5f * (2 - j) * stride)));
                    remaining -= n;
                    float gap = level == 0 ? .274f : .302f;
                    for (int i = 0; i < n; i++)
                    {
                        float arc = (i - (n - 1) * .5f) * gap + .022f * Mathf.Sin(2.4f * i + j + level);
                        float a = axis + arc / r;
                        float shift = .012f * Mathf.Cos(i * 1.8f - j * 2.3f + level);
                        var p = world.Position + Unit(a) * (r + shift);
                        var faction = side == 0 ? state.Occupant : state.Arriving;
                        if (level == 0) Add(p, a + side * Mathf.PI, faction);
                        else Low(p, a + side * Mathf.PI, faction);
                    }
                }
            }
            first += 2 * stride + .62f;
            continue;
        }
        int paired = 0;
        count -= lowCount;
        int rows = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count / 6f)));
        while (Capacity(first, rows) < count) rows++;
        if (side == 0)
        {
            first = Mathf.Max(first, world.OrbitRadius - (rows - 1) * row);
            front = first + (rows - 1) * row;
        }
        int left = count;
        for (int j = 0; j < rows; j++)
        {
            float r = first + row * j;
            int n = Mathf.RoundToInt(left * r / ((rows - j) * (r + .5f * (rows - j - 1) * row)));
            left -= n;
            for (int i = 0; i < n; i++)
            {
                float a = axis + (i - (n - 1) * .5f) * pitch / r;
                var faction = side == 0 ? state.Occupant : state.Arriving;
                Add(world.Position + Unit(a) * r, a + side * Mathf.PI, faction);
                if (paired < (count - left - n + i + 1) * lowCount / count)
                {
                    float offset = .088f + .022f * Mathf.Cos(i * 1.52f + j);
                    float behind = r + (side == 0 ? -offset : offset);
                    float slip = .089f + .021f * Mathf.Sin(i * 1.5f + j);
                    float b = a + (j % 2 == 0 ? slip : -slip) / behind;
                    Low(world.Position + Unit(b) * behind, b + side * Mathf.PI, faction);
                    paired++;
                }
            }
        }
        first = front + .62f;
    }
}

void ClearCount(WorldView world, int start)
{
    var t = world.GetComponentInChildren<TMPro.TextMeshPro>();
    float y = anchors[t].y;
    for (int i = start; i < poses.Count; i++)
    {
        var p = poses[i].point;
        if (Mathf.Abs(p.x - world.Position.x) < t.bounds.extents.x + .18f)
            y = Mathf.Min(y, p.y - .48f);
    }
    t.transform.position = new Vector2(world.Position.x, y);
}

void Swarm(Fleet fleet, Vector2 center, TMPro.TextMeshPro label)
{
    Vector2 course = (worlds[fleet.TargetId].Position - worlds[fleet.SourceId].Position).normalized;
    Vector2 normal = new Vector2(-course.y, course.x);
    int count = Count(fleet.Darts, true);
    int lowCount = layered && count > 32 ? Mathf.RoundToInt(count * .41f) : 0;
    int paired = 0;
    count -= lowCount;
    // Staggered files. Take the nearest slots to the centre of a tapered ellipse.
    var slots = new System.Collections.Generic.List<Vector2>();
    int span = Mathf.CeilToInt(Mathf.Sqrt(count));
    for (int i = -span; i <= span; i++)
        for (int j = -span; j <= span; j++)
            slots.Add(new Vector2(.412f * (i + .5f * (j & 1)) + .096f * Mathf.Sin(j * 2.26f), .244f * j));
    float Weight(Vector2 v) => v.x * v.x + Mathf.Pow(1.68f * v.y / Mathf.Clamp(1 + .52f * v.x, .38f, 1.24f), 2);
    var random = new System.Random(fleet.Id * 7919 + 17);
    float Jitter() => (float)random.NextDouble() - .5f;
    float top = center.y;
    // Keep the rear trail clear of the other formations in this snapshot.
    int existing = poses.Count;
    bool Clear(Vector2 slot)
    {
        var point = center + course * slot.x + normal * slot.y;
        for (int i = 0; i < existing; i++)
            if ((point - poses[i].point).sqrMagnitude < .50f * .50f) return false;
        return true;
    }
    if (independent && lowCount > 0)
    {
        // Choose independent positions on each level. Reserve more space along the course
        // than across it so each sensor and its two trail dots have room.
        var chosen = new System.Collections.Generic.List<Vector2>();
        for (int index = 0; index < count + lowCount; index++)
        {
            bool low = index >= count;
            float best = float.MaxValue;
            Vector2 point = default;
            for (int k = 0; k < 1500; k++)
            {
                var candidate = new Vector2(Jitter() * 3.2f, Jitter() * 2.2f);
                float score = Weight(candidate) + .36f * Jitter();
                if (score >= best || !Clear(candidate)) continue;
                bool fits = true;
                for (int j = 0; j < chosen.Count; j++)
                {
                    var d = candidate - chosen[j];
                    bool same = (j >= count) == low;
                    float dx = d.x / (same ? .428f : .390f);
                    float dy = d.y / (same ? .238f : .119f);
                    if (dx * dx + dy * dy < 1) { fits = false; break; }
                }
                if (!fits) continue;
                point = candidate;
                best = score;
            }
            if (best == float.MaxValue) throw new Exception("No clear swarm position");
            chosen.Add(point);
            var p = center + course * point.x + normal * point.y;
            float heading = Mathf.Atan2(course.y, course.x);
            if (low) Low(p, heading, fleet.Faction);
            else Add(p, heading, fleet.Faction);
            top = Mathf.Max(top, p.y);
            Trail(p);
        }
        label.transform.position = new Vector2(center.x, top + .40f);
        return;
    }
    void Trail(Vector2 p)
    {
        Vector4 tint = Palette.Of(fleet.Faction).linear;
        tint.w = .38f;
        trails.Add(p - course * .163f, .043f, tint);
        tint.w = .16f;
        trails.Add(p - course * .207f, .029f, tint);
    }
    foreach (var slot in slots.OrderBy(Weight).Where(Clear).Take(count))
    {
        var p = center + course * (slot.x + .044f * Jitter()) + normal * (slot.y + .051f * Jitter());
        float heading = Mathf.Atan2(course.y, course.x);
        Add(p, heading, fleet.Faction);
        if (paired < (poses.Count - existing - paired) * lowCount / count)
        {
            var q = p - course * (.084f + .055f * Mathf.Sin(paired * 1.73f))
                + normal * (.087f + .02f * Mathf.Cos(paired * 2.4f));
            Low(q, heading, fleet.Faction);
            Vector4 faint = Palette.Of(fleet.Faction).linear;
            faint.w = .18f;
            trails.Add(q - course * .163f, .043f, faint);
            faint.w = .08f;
            trails.Add(q - course * .207f, .029f, faint);
            top = Mathf.Max(top, q.y);
            paired++;
        }
        top = Mathf.Max(top, p.y);
        Trail(p);
    }
    label.transform.position = new Vector2(center.x, top + .40f);
}

void Upload()
{
    batch.Begin(style);
    lowerBatch.Begin(layout == "layers" ? lowerStyle : style);
    for (int i = 0; i < poses.Count; i++)
    {
        var pose = poses[i];
        (beneath.Contains(i) ? lowerBatch : batch).Add(pose.point, pose.angle, length, pose.paint);
    }
    batch.End();
    lowerBatch.End();
    if (filter.sharedMesh.vertexCount + lowerFilter.sharedMesh.vertexCount != poses.Count * shape.vertexCount)
        throw new Exception("Batch clipped");
}

void Draw(string name)
{
    Upload();
    if (layered)
        System.IO.File.WriteAllLines(dir + name + "-low.csv", beneath.Select(i => i.ToString()));
    // Save the projected geometry and label bounds for the clearance check.
    if (name == "24")
        System.IO.File.WriteAllLines(dir + "shape.csv", shape.vertices.Select(p =>
            FormattableString.Invariant($"{-p.x},{p.y}")));
    var bounds = new System.Collections.Generic.List<string>();
    foreach (var t in labels)
    {
        if (!t.enabled || t.text.Length == 0) continue;
        t.ForceMeshUpdate(true, true);
        var min = t.transform.TransformPoint(t.bounds.min);
        var max = t.transform.TransformPoint(t.bounds.max);
        bounds.Add(FormattableString.Invariant($"{min.x},{min.y},{max.x},{max.y}"));
    }
    System.IO.File.WriteAllLines(dir + name + "-labels.csv", bounds);
    result += $" / {name} {poses.Count}";
    System.IO.File.WriteAllLines(dir + name + ".csv", poses.Select(p =>
        FormattableString.Invariant($"{p.point.x},{p.point.y},{p.angle}")));
}

void Shot(string name, Vector2 center, float height)
{
    cam.targetTexture = rt;
    Frame(new Squadra.Viewpoint.MapPoint(center.x, center.y), height);
    if (name.StartsWith("24")) result += $" {name} {cam.transform.position}";
    // The opaque review batch writes depth at -2. Keep the scene text in front of it.
    foreach (var t in anchors.Keys)
    {
        if (!t.enabled) continue;
        var p = t.transform.position;
        t.transform.position = new Vector3(p.x, p.y, -2.5f);
        t.ForceMeshUpdate(true, true);
    }
    cam.Render();
    RenderTexture.active = rt;
    tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
    System.IO.File.WriteAllBytes(dir + name + ".png", tex.EncodeToPNG());
}

void OrbitLoop(WorldView moon, WorldState state)
{
    // Crop from the centre of the same 1080p target. No resampling.
    var crop = new Texture2D(820, 820, TextureFormat.RGB24, false);
    try
    {
        Frame(new Squadra.Viewpoint.MapPoint(moon.Position.x, moon.Position.y), 3.5);
        for (int frame = 0; frame < 60; frame++)
        {
            beneath.Clear();
            poses.Clear();
            Flyover(moon, Count(state.Darts), state.Occupant, frame / 60f);
            Upload();
            cam.Render();
            RenderTexture.active = rt;
            crop.ReadPixels(new Rect(550, 130, 820, 820), 0, 0);
            System.IO.File.WriteAllBytes(dir + "pass-" + frame + ".png", crop.EncodeToPNG());
            System.IO.File.WriteAllLines(dir + "pass-" + frame + ".csv", poses.Select(p =>
                FormattableString.Invariant($"{p.point.x},{p.point.y},{p.angle}")));
        }
    }
    finally { Object.Destroy(crop); }
}

void Views(string prefix)
{
    Draw(prefix);
    Shot(prefix + "-map", new Vector2((float)map.Center.X, (float)map.Center.Y), (float)map.Height);
    Shot(prefix + "-opening", sandbox ? new Vector2(.35f, -.7f) : worlds[0].Position, 10);
    Shot(prefix + "-closest", sandbox ? new Vector2(3.55f, -2.35f) : worlds[0].Position + new Vector2(-.26f, -1.38f), 3.5f);
}

try
{
    // Show fully settled rings even if the opening was paused on its first frame.
    for (int i = 0; i < worlds.Count; i++)
        worlds[i].Refresh(match.Nodes[i], 3, false, false);
    oldBodies.enabled = false;
    // The dot mesh is a quad. Read the actual centres and courses of the paused scene.
    var v = dots.vertices;
    var c = dots.colors;
    for (int i = 0; i < v.Length; i += 4)
    {
        Vector2 axis = v[i + 3] - v[i];
        var faction = c[i].b > 1 ? Faction.Blue : c[i].r > 1 ? Faction.Red : Faction.Green;
        Add((v[i] + v[i + 2]) / 2, Mathf.Atan2(axis.y, axis.x), faction);
    }
    Views("control");
    oldTrails.enabled = false;
    foreach (var sample in sandbox ? new[] { "", "layers", "light", "free" } : new[] { "" })
    {
        layout = sample;
        layered = layout.Length > 0;
        independent = layout == "free";
        beneath.Clear();
        poses.Clear();
        trails.Begin();
        for (int i = 0; i < worlds.Count; i++)
        {
            var state = WorldState.Of(match.Nodes[i]);
            int start = poses.Count;
            if (state.Fighting)
            {
                Fronts(worlds[i], worlds[i].GetComponent<SandboxWorld>().FrontAngle, state);
                ClearCount(worlds[i], start);
            }
            else Orbit(worlds[i], Count(state.Darts), state.Occupant);
        }
        var current = AssetDatabase.LoadAssetAtPath<FleetStyle>(root + "Styles/FleetStyle.asset");
        foreach (var fleet in match.Fleets)
        {
            var label = labels.Single(t => t.text == fleet.Darts.ToString() && t.name.StartsWith("Fleet Label"));
            var sourceWorld = worlds[fleet.SourceId];
            var targetWorld = worlds[fleet.TargetId];
            var direction = (targetWorld.Position - sourceWorld.Position).normalized;
            var node = match.Nodes[fleet.TargetId];
            bool outside = node.Battle != null ? node.Battle.Arriving == fleet.Faction
                : node.Darts > 0 && node.Occupant != fleet.Faction;
            var standoff = outside ? current.FrontGap + current.RowSpacing : 0;
            var swarmCenter = Vector2.Lerp(sourceWorld.Position + direction * sourceWorld.OrbitRadius,
                targetWorld.Position - direction * (targetWorld.OrbitRadius + standoff), fleet.Progress);
            Swarm(fleet, swarmCenter, label);
        }
        trails.End();
        if (poses.Count * 4 != v.Length) throw new Exception("Control count changed");
        foreach (int units in layered ? new[] { 24 } : new[] { 21, 24, 28 })
        {
            length = units * .01f;
            Views(layered ? layout : units.ToString());
        }
        if (sandbox)
        {
            var moon = worlds.Single(w => w.name == "Lune");
            var label = moon.GetComponentInChildren<TMPro.TextMeshPro>();
            var stress = new WorldState { Owner = Faction.Blue, Occupant = Faction.Blue, Darts = 300,
                Arriving = Faction.Red, ArrivingDarts = 300 };
            dotsRenderer.enabled = false;
            foreach (var t in labels) if (t != label) t.enabled = false;
            foreach (bool fighting in new[] {false, true})
            {
                stress.Fighting = fighting;
                moon.ShowSample(stress, false, false);
                beneath.Clear();
                poses.Clear();
                if (fighting) Fronts(moon, -Mathf.PI / 2, stress);
                else Orbit(moon, Count(stress.Darts), stress.Occupant);
                label.ForceMeshUpdate(true, true);
                if (fighting) ClearCount(moon, 0);
                foreach (int units in layered ? new[] { 24 } : new[] { 21, 24, 28 })
                {
                    length = units * .01f;
                    string prefix = (layered ? layout : units.ToString()) + (fighting ? "-battle" : "-orbit");
                    Draw(prefix);
                    Shot(prefix, moon.Position + Vector2.down * 1.4f, 10);
                    Shot(prefix + "-closest", moon.Position + Vector2.down * (fighting ? 2.81f : .245f), 3.5f);
                }
                if (layout == "light" && !fighting) OrbitLoop(moon, stress);
            }
            moon.ShowSample(WorldState.Of(match.Nodes[worlds.ToList().IndexOf(moon)]), false, false);
            foreach (var t in labels)
            {
                t.enabled = true;
                t.transform.position = anchors[t];
            }
            dotsRenderer.enabled = true;
        }
    }
}
finally
{
    Frame(initial.Center, initial.Height);
    foreach (var entry in anchors)
    {
        entry.Key.transform.position = entry.Value;
        if (labels.Contains(entry.Key)) entry.Key.enabled = true;
    }
    oldBodies.enabled = oldTrails.enabled = true;
    cam.targetTexture = target;
    cam.transform.position = pos;
    cam.orthographicSize = size;
    RenderTexture.active = active;
    RenderTexture.ReleaseTemporary(rt);
    group.SetActive(false);
    wake.SetActive(false);
    lower.SetActive(false);
    lowerBatch.Dispose();
    batch.Dispose();
    trails.Dispose();
    fields.Dispose();
    foreach (var obj in new Object[] {group, wake, style, shape, baseline, tex, lower, lowerStyle, dim}) Object.Destroy(obj);
}
return result;
