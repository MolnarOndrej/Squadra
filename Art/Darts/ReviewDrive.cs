using Squadra.Visuals;
using Point = System.Numerics.Vector2;
// Insert scene

bool loop = false;
var look = AssetDatabase.LoadAssetAtPath<DartLook>(root + "Models/Dart/DartLook.asset");
var mat = AssetDatabase.LoadAssetAtPath<Material>(root + "Materials/Darts/Work/DartDrive.mat");
ShaderUtil.CompilePass(mat, 0, true);
DartDriveBatch Drive(GameObject plane)
{
    var jets = new GameObject("Drives");
    jets.transform.SetParent(plane.transform, false);
    jets.AddComponent<MeshRenderer>().sharedMaterial = mat;
    return new DartDriveBatch(jets.AddComponent<MeshFilter>(), look);
}
var upper = Drive(group);
var under = Drive(lower);
var origin = new Vector2(3.35f, 1.1f);
Squadra.EditorTools.BattlefieldRelief.AddSections(shape);
var flight = look.Flight;
DartTrip Plan(int id) => new DartTrip(default, new FlightState(new Point(18, 0), 0), 7,
    flight, id, look.HeatSeconds);
var trip = Plan(0);
var blue = Palette.Blue.linear;
var red = Palette.Red.linear;
var neutral = Palette.Neutral.linear;
void Begin()
{
    batch.Begin(shape, finish);
    lowerBatch.Begin(shape, finish);
    upper.Begin();
    under.Begin();
}
void End()
{
    batch.End();
    lowerBatch.End();
    upper.End();
    under.End();
}
void Ship(Vector2 p, Quaternion rotation, Color paint, DartThrust thrust, float heat, bool low)
{
    (low ? lowerBatch : batch).Add(p, rotation, length, paint);
    (low ? under : upper).Add(p, rotation, length, paint, thrust, heat);
}
void Fly(Vector2 p, FlightSample sample, Color paint, float heading = 0, bool low = false)
{
    var q = sample.State.Rotation;
    var headingRotation = Quaternion.AngleAxis(heading * Mathf.Rad2Deg, Vector3.forward);
    var pose = headingRotation * new Quaternion(q.X, q.Y, q.Z, q.W);
    Ship(p, pose, paint, sample.Thrust, (float)sample.Heat, low);
}
void Move(Vector2 p, double time, float roll, float lift, Color paint)
{
    var move = new DartManoeuvre(time, lift, 0, roll);
    float angle = lift == 0 ? roll * (float)move.Amount : 57f;
    Ship(p, Quaternion.AngleAxis(angle, Vector3.right), paint, move.Thrust, 0, false);
}
void Shot(string name, float height, int w, int h)
{
    cam.targetTexture = rt;
    Frame(new Squadra.Viewpoint.MapPoint(origin.x, origin.y), height);
    cam.Render();
    RenderTexture.active = rt;
    var crop = new Texture2D(w, h, TextureFormat.RGB24, false);
    crop.ReadPixels(new Rect((1920-w)/2, (1080-h)/2, w, h), 0, 0);
    System.IO.File.WriteAllBytes(dir + name + ".png", crop.EncodeToPNG());
    Object.DestroyImmediate(crop);
}
try
{
    if (!sandbox) return "Play Sandbox first.";
    foreach (var r in live) r.enabled = false;
    foreach (var t in labels) t.enabled = false;
    var fleet = match.Fleets.Single(f => f.Darts == 40);
    var label = labels.Single(t => t.text == "40" && t.name.StartsWith("Fleet Label"));
    layered = true;
    Swarm(fleet, origin, label);
    var plans = Enumerable.Range(1, poses.Count).Select(Plan).ToArray();
    void FleetAt(double time)
    {
        Begin();
        for (int i = 0; i < poses.Count; i++)
        {
            var p = poses[i];
            Fly(p.point, plans[i].Sample(time), p.paint, p.angle, beneath.Contains(i));
        }
        End();
    }
    var times = new[] { .24, .52, 1.72, 3.18, trip.FlipAt + .15, trip.BrakeAt + .22, trip.FaceAt + .15, 9.0 };
    Begin();
    for (int i = 0; i < times.Length; i++)
    {
        Vector2 p = origin + Vector2.right * ((i - 3.5f) * .52f);
        var sample = trip.Sample(times[i]);
        Fly(p + Vector2.up * .72f, sample, blue);
        Fly(p + Vector2.up * .36f, sample, red);
        Fly(p, sample, neutral);
        double t = new[] { .33, .50, .64, .80, 1.01, 1.15, 1.4, 2.10 }[i];
        Move(p - Vector2.up * .36f, t, 90, 0, blue);
        Move(p - Vector2.up * .72f, t, 0, -1, red);
    }
    End();
    Shot("states", 3.5f, 1344, 580);
    Shot("standard", 10, 480, 208);
    foreach (int i in new[] {0, 3, 4, 5, 7})
    {
        FleetAt(times[i]);
        Shot("group" + i, 3.5f, 920, 580);
        Shot("small" + i, 10, 330, 208);
    }

    // Include both flight planes, their reliefs and drive effects in the allocation check.
    for (int i = 0; i < 32; i++) FleetAt(i * .3);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 320; i++) FleetAt((i % 32) * .3);
    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
    result += $" / {poses.Count} Darts, {beneath.Count} lower, 320 uploads: {bytes} B";
    if (bytes != 0) throw new Exception("Managed allocations in warmed drawing loop");
    var upperMesh = group.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
    var lowerMesh = lower.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
    foreach (double time in times)
    {
        FleetAt(time);
        if (upperMesh.subMeshCount > 1 || lowerMesh.subMeshCount > 1) throw new Exception("Extra drive batch");
        int n = (upperMesh.vertexCount + lowerMesh.vertexCount) / 4;
        result += $" / {trip.Sample(time).Phase} {n} quads";
        if (time == times[3] && n != 0) throw new Exception("Bad cold coast");
        if ((time == times[0] || time == times[5]) && n != 2 * poses.Count) throw new Exception("Missing burn");
        if (time == times[7] && n != 0) throw new Exception("Light at rest");
    }
    // At level, +Z is away from the viewer. Test the actual strip axes, including the reversal.
    void CheckJets(DartThrust push, params int[] signs)
    {
        Begin();
        Ship(origin, Quaternion.identity, blue, push, 0, false);
        End();
        var v = upperMesh.vertices;
        if (v.Length != signs.Length * 4) throw new Exception("Unexpected jet count");
        for (int i = 0; i < signs.Length; i++)
            if ((v[4*i+2].z - v[4*i].z) * signs[i] <= 0) throw new Exception("Reversed jet");
    }
    CheckJets(new DartManoeuvre(.4, 1, 0, 0).Thrust, 1, 1, 1);
    CheckJets(new DartManoeuvre(.9, 1, 0, 0).Thrust, -1, -1, -1);
    CheckJets(new DartManoeuvre(.4, 0, 0, 90).Thrust, -1, 1);
    CheckJets(new DartManoeuvre(.9, 0, 0, 90).Thrust, 1, -1);
    CheckJets(new DartManoeuvre(1.15, 0, 0, 90).Thrust);
    CheckJets(trip.Sample(trip.FlipAt + .1).Thrust, -1, -1, 1);
    CheckJets(trip.Sample(trip.BrakeAt - .1).Thrust, 1, 1, -1);
    if (loop)
    {
        for (int i = 0; i < 192; i++)
        {
            double t = i / 24.0;
            Begin();
            Fly(origin + Vector2.up * .32f, trip.Sample(t), blue);
            Move(origin, t % DartManoeuvre.Duration, 90, 0, red);
            Move(origin - Vector2.up * .32f, t % DartManoeuvre.Duration, 0, -1, neutral);
            End();
            Shot("step" + i, 3.5f, 280, 300);
        }
    }
}
finally
{
    Frame(initial.Center, initial.Height);
    foreach (var entry in anchors) entry.Key.transform.position = entry.Value;
    foreach (var t in labels) t.enabled = true;
    foreach (var r in live) r.enabled = true;
    cam.targetTexture = target;
    cam.transform.position = pos;
    cam.orthographicSize = size;
    RenderTexture.active = active;
    RenderTexture.ReleaseTemporary(rt);
    group.SetActive(false);
    lower.SetActive(false);
    upper.Dispose();
    under.Dispose();
    lowerBatch.Dispose();
    batch.Dispose();
    foreach (var obj in new Object[] {group, shape, baseline, tex, lower, dim}) Object.Destroy(obj);
}
return result;
