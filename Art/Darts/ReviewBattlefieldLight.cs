// Run with unity command script eval -- --file Art/Darts/ReviewBattlefieldLight.cs in Sandbox Play Mode.
if (!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Sandbox")
    return "Play Sandbox first";

const string root = "Assets/Squadra/Visuals/";
var source = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Models/Dart/Battlefield.fbx")
    .GetComponentInChildren<MeshFilter>().sharedMesh;
var finish = AssetDatabase.LoadAssetAtPath<Material>(root + "Materials/Darts/Work/BattlefieldDart.mat");
var baseline = new Material(Shader.Find("Hidden/Squadra/BattlefieldReview"));
ShaderUtil.CompilePass(finish, 0, true);
ShaderUtil.CompilePass(baseline, 0, true);

var shape = Squadra.EditorTools.BattlefieldRelief.Prepare(source, out var originalCodes);
var litCodes = shape.uv;
var group = new GameObject("Battlefield lighting review");
group.transform.position = new Vector3(0, 0, -2);
var filter = group.AddComponent<MeshFilter>();
var renderer = group.AddComponent<MeshRenderer>();
Squadra.DartBatch batch = null;
var paints = new[] { Squadra.Palette.Blue, Squadra.Palette.Red, Squadra.Palette.Neutral };
var cam = Camera.main;
var pos = cam.transform.position;
var size = cam.orthographicSize;
var active = RenderTexture.active;
var target = cam.targetTexture;
var center = new Vector2(0, -.35f);
var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, 8);
var dir = "Temp/DartLight/";
System.IO.Directory.CreateDirectory(dir);
void Ship(float x, float y, float degrees, int team)
{
    batch.Add(center + new Vector2(x, y), degrees * Mathf.Deg2Rad, .24f, paints[team].linear);
}
void Shot(string name, float height, int w = 1920, int h = 1080)
{
    cam.targetTexture = rt;
    cam.transform.position = new Vector3(center.x, center.y, pos.z);
    cam.orthographicSize = height / 2;
    cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect((1920 - w) / 2, (1080 - h) / 2, w, h), 0, 0);
    System.IO.File.WriteAllBytes(dir + name + ".png", tex.EncodeToPNG());
    UnityEngine.Object.Destroy(tex);
}
var result = "";
try
{
    foreach (var material in new[] { baseline, finish })
    {
        batch?.Dispose();
        batch = new Squadra.DartBatch(filter, renderer);
        shape.uv = material == baseline ? originalCodes : litCodes;
        string prefix = material == baseline ? "before-" : "after-";
        center = new Vector2(0, -.35f);
        batch.Begin(shape, material);
        for (int k = 0; k < 3; k++)
        {
            Ship(-1.85f, .55f - .55f * k, 0, k);
            for (int i = 0; i < 9; i++)
            {
                float a = 120 * k + 10 * i;
                float r = .85f + .28f * (i % 2);
                Ship(r * Mathf.Cos(a * Mathf.Deg2Rad), r * Mathf.Sin(a * Mathf.Deg2Rad), a + 90, k);
            }
        }
        batch.End();
        result = (shape.vertexCount, filter.sharedMesh.vertexCount, filter.sharedMesh.subMeshCount, rt.antiAliasing).ToString();
        Shot(prefix + "opening", 10);
        Shot(prefix + "closest", 3.5f);
        if (material == finish)
        {
            // Control for the normal 8x target, without changing pipeline or camera settings.
            var multi = rt;
            rt = RenderTexture.GetTemporary(1920, 1080, 24);
            try { Shot("single-sample", 10); }
            finally
            {
                cam.targetTexture = multi;
                RenderTexture.active = multi;
                RenderTexture.ReleaseTemporary(rt);
                rt = multi;
            }
        }
        // Subpixel drift on empty sky at opening zoom, one pixel in sixteen steps.
        center = new Vector2(-2, -.35f);
        for (int step = 0; step <= 16; step++)
        {
            batch.Begin(shape, material);
            for (int k = 0; k < 3; k++)
                Ship((k - 1) * .44f + step / (16f * 108f), 0, 27, k);
            batch.End();
            Shot(prefix + "step-" + step, 10, 144, 44);
        }
        // Both rows in the same frame. The upper one crosses a planet, the lower one open space.
        center = new Vector2(-5.76f, -3.76f);
        for (int frame = 0; frame < 72; frame++)
        {
            float angle = frame * 5;
            float drift = .074f * Mathf.Sin(angle * Mathf.Deg2Rad);
            batch.Begin(shape, material);
            for (int k = 0; k < 3; k++)
            {
                Ship((k - 1) * .38f + drift, 1.45f, angle, k);
                Ship((k - 1) * .38f + drift, -1.45f, angle, k);
            }
            batch.End();
            Shot(prefix + "near-" + frame, 3.5f, 420, 1020);
            Shot(prefix + "far-" + frame, 10, 148, 356);
        }
    }
}
finally
{
    cam.targetTexture = target;
    cam.transform.position = pos;
    cam.orthographicSize = size;
    RenderTexture.active = active;
    RenderTexture.ReleaseTemporary(rt);
    group.SetActive(false);
    batch?.Dispose();
    foreach (var obj in new UnityEngine.Object[] { group, shape, baseline }) UnityEngine.Object.Destroy(obj);
}
return result;
