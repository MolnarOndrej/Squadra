if (!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Sandbox") return "Play Sandbox first";
var template=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Squadra/Visuals/Models/Dart/Battlefield.fbx");
var mesh=template.GetComponentInChildren<MeshFilter>().sharedMesh;
var cam=Camera.main;
var pos=cam.transform.position;
var size=cam.orthographicSize;
var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,8);
var active=RenderTexture.active;
var target=cam.targetTexture;
var group=new GameObject("Review");
var paints=new[]{Squadra.Palette.Blue,Squadra.Palette.Red,Squadra.Palette.Neutral};
var mats=paints.Select(p=>new Material(Shader.Find("Hidden/Squadra/BattlefieldReview")){color=p}).ToArray();
var center=new Vector3(0,-.35f,-2);
void Ship(float x,float y,float a,int team,float length=.24f){
    var g=new GameObject("Interceptor");
    g.transform.SetParent(group.transform);
    g.transform.position=center+new Vector3(x,y,0);
    g.transform.rotation=Quaternion.Euler(0,0,a)*Quaternion.Euler(0,180,0);
    g.transform.localScale=Vector3.one*length;
    g.AddComponent<MeshFilter>().sharedMesh=mesh;
    g.AddComponent<MeshRenderer>().sharedMaterial=mats[team];
}
void Shot(string name,float height){
    cam.targetTexture=rt;
    cam.transform.position=new Vector3(center.x,center.y,pos.z);
    cam.orthographicSize=height/2;
    cam.Render();
    RenderTexture.active=rt;
    var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
    tex.ReadPixels(new Rect(0,0,1920,1080),0,0);
    System.IO.File.WriteAllBytes("Temp/"+name+".png",tex.EncodeToPNG());
    UnityEngine.Object.Destroy(tex);
}
try{
    for(int k=0;k<3;k++){
        Ship(-1.85f,.55f-.55f*k,0,k);
        for(int i=0;i<9;i++){
            float a=120*k+10*i;
            float t=a*Mathf.Deg2Rad;
            float r=.85f+.28f*(i%2);
            Ship(r*Mathf.Cos(t),r*Mathf.Sin(t),a+90,k);
        }
    }
    Shot("opening",10);
    Shot("closest",3.5f);
    group.SetActive(false);
    UnityEngine.Object.Destroy(group);
    group=new GameObject("Pair");
    center=new Vector3(-2,1,-2);
    Ship(.61f,0,0,0,1);
    var original=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Squadra/Visuals/Models/Dart/Dart.prefab"),group.transform);
    original.transform.position=center+Vector3.left*.61f;
    original.GetComponent<Squadra.DartCloseUp>().Paint=paints[0];
    var lamp=new GameObject("Key");
    lamp.transform.SetParent(group.transform);
    lamp.transform.rotation=Quaternion.Euler(38,-24,0);
    var light=lamp.AddComponent<Light>();
    light.type=LightType.Directional;
    light.intensity=1.5f;
    cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(1);
    Shot("pair",1.42f);
}finally{
    cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(-1);
    cam.targetTexture=target;
    cam.transform.position=pos;
    cam.orthographicSize=size;
    RenderTexture.active=active;
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(group);
    foreach(var mat in mats) UnityEngine.Object.Destroy(mat);
}
return mesh.vertexCount;


