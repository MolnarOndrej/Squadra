using System;
using Squadra;
using Squadra.Sandbox;
using Squadra.Simulation;
using UnityEditor.SceneManagement;
using Obj = UnityEngine.Object;
var sandbox = Obj.FindAnyObjectByType<SandboxRun>();
var mission = Obj.FindAnyObjectByType<GameController>();
var preview = Obj.FindAnyObjectByType<SandboxPreview>();
var layer = Obj.FindAnyObjectByType<FleetLayer>();
if (!sandbox && !mission) return "Open Sandbox or play Mission.";
bool edit = !Application.isPlaying;
if (edit && !preview) return "Open Sandbox or play Mission.";
if (edit) preview.Redraw();
else if (sandbox && !sandbox.Paused)
{
    sandbox.ResetSetup();
    sandbox.SetPaused(true);
    return "Starting layout paused. Run again after a frame.";
}
else if (mission && !mission.Paused) mission.SetPaused(true);
var cam = Camera.main;
var pos = cam.transform.position;
var size = cam.orthographicSize;
var rig = cam.GetComponent<CameraRig>();
var lens = rig.Lens;
var initial = lens.Shown;
var backdrop = Obj.FindAnyObjectByType<Backdrop>();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var place = lens.GetType().GetMethod("Place", flags);
var clamp = lens.GetType().GetMethod("Clamp", flags);
var folder = "Temp/DartIntegration/";
System.IO.Directory.CreateDirectory(folder);
var dir = folder + (edit ? "preview" : sandbox ? "sandbox" : "mission");
var active = RenderTexture.active;
var target = cam.targetTexture;
var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, 8);
var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
void Frame(Squadra.Viewpoint.MapPoint point, double height)
{
    place.Invoke(lens, new object[] { clamp.Invoke(lens, new object[] { point, height }), height });
    rig.Apply();
    backdrop.SendMessage("LateUpdate");
    if (mission && !edit) mission.Hud.SendMessage("LateUpdate");
}
void Shot(string name, Vector2 center, float height)
{
    cam.targetTexture = rt;
    Frame(new Squadra.Viewpoint.MapPoint(center.x, center.y), height);
    cam.Render();
    RenderTexture.active = rt;
    tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
    System.IO.File.WriteAllBytes(dir + "-" + name + ".png", tex.EncodeToPNG());
}
var result = "";
try
{
    if (!edit) layer.Tick(0);
    var meshes = Resources.FindObjectsOfTypeAll<MeshFilter>().Where(f => f.gameObject.activeInHierarchy && f.sharedMesh && f.name.StartsWith("Dart ")).ToArray();
    result += string.Join(", ", meshes.Select(f => $"{f.name} {f.sharedMesh.vertexCount} vertices, {f.sharedMesh.subMeshCount} submeshes"));
    if (meshes.Length != 8 || meshes.Any(f => f.sharedMesh.subMeshCount != 1))
        throw new Exception("Expected four hull and four drive batches.");
    var labels = Resources.FindObjectsOfTypeAll<TMPro.TextMeshPro>().Where(t => t.isActiveAndEnabled && t.name.StartsWith("Fleet Label")).ToArray();
    result += " / labels " + string.Join(", ", labels.Select(t => $"{t.text} at {t.transform.position}"));
    Shot("map", new Vector2((float)lens.WholeMap.Center.X, (float)lens.WholeMap.Center.Y), (float)lens.WholeMap.Height);
    Shot("normal", sandbox ? new Vector2(.35f, -.7f) : mission.Worlds[0].Position, 10);
    if (!edit)
    {
        object Read(object src, string name) => src.GetType().GetField(name, flags).GetValue(src);
        var planes = Read(layer, "bodies");
        foreach (var plane in new[] { "upper", "lower", "farUpper", "farLower" })
        {
            var hull = Read(Read(planes, plane), "hulls");
            result += $" / {plane} bodies {Read(hull, "drawn")} instanced {Read(hull, "instanced")}";
        }
        var worlds = sandbox ? sandbox.Worlds : mission.Worlds;
        var match = sandbox ? sandbox.Session.Match : mission.Match;
        result += " / " + string.Join(", ", worlds.Select((w, i) => $"{i} at {w.Position}: {match.Nodes[i].Darts}"));
        Shot("close", sandbox ? new Vector2(3.55f, -2.35f) : worlds[0].Position + Vector2.down * 1.38f, 3.5f);
        foreach (var label in labels) Shot(label.text, label.transform.position + Vector3.down * .7f, 3.5f);
        for (int i = 0; i < 32; i++) layer.Tick(0);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 320; i++) layer.Tick(0);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        result += $" / 320 paused ticks: {bytes} B / shots {layer.ShotsInFlight} sparks {layer.SparkCount}";
    }
}
finally
{
    cam.targetTexture = target;
    Frame(initial.Center, initial.Height);
    cam.transform.position = pos;
    cam.orthographicSize = size;
    RenderTexture.active = active;
    RenderTexture.ReleaseTemporary(rt);
    Obj.DestroyImmediate(tex);
}
if (edit)
{
    // Exercise a zero-time route without moving a world in the author's open scene.
    var copy = EditorSceneManager.OpenPreviewScene(preview.gameObject.scene.path);
    try
    {
        var layout = copy.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<SandboxPreview>()).Single();
        var worlds = new System.Collections.Generic.List<SandboxWorld>();
        var fleet = new SandboxSession(layout.Setup(worlds)).Match.Fleets.First();
        var targetWorld = worlds[fleet.TargetId].transform;
        targetWorld.position = worlds[fleet.SourceId].transform.position;
        layout.Redraw();
        var arrival = new SandboxSession(layout.Setup(worlds)).Match.Fleets.First();
        if (arrival.Duration != 0 || arrival.Progress != 1)
            throw new Exception("Expected a fleet already at its destination.");
        var label = copy.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<TMPro.TextMeshPro>())
            .First(t => t.name.StartsWith("Fleet Label") && t.text == arrival.Darts.ToString());
        Vector3 position = label.transform.position;
        if (!float.IsFinite(position.sqrMagnitude) || position.x >= targetWorld.position.x)
            throw new Exception("Expected the fleet at the incoming side of the target orbit.");
        result += $" / coincident worlds: {label.text} at {position}";
    }
    finally
    {
        EditorSceneManager.ClosePreviewScene(copy);
    }
}
return result;
