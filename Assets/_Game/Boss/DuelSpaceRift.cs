using System.Collections.Generic;
using UnityEngine;

// The wound lives on the arena. The short fan uses the real grip and tip from consecutive render frames.
internal sealed class DuelSpaceRift : MonoBehaviour
{
    public enum Stage { None, Cutting, Afterstroke, Scar, Rupture }
    public Stage Current { get; private set; }
    internal bool SamplesBackdrop => hasScene>0 && ink && ink.shader.isSupported;
    static Material ink;
    static Sprite quad;
    static readonly int Shape = Shader.PropertyToID("_Shape");
    static readonly int Details = Shader.PropertyToID("_Details");
    MaterialPropertyBlock wound;
    struct Sample { public Vector3 grip,tip; public float time; }
    readonly List<Sample> samples = new List<Sample>(16);
    readonly List<Vector3> vertices = new List<Vector3>(32);
    readonly List<Vector2> uv = new List<Vector2>(32);
    readonly List<int> faces = new List<int>(90);
    Mesh ribbon;
    MeshRenderer fan;
    SpriteRenderer seam;
    DuelSwordRig sword;
    Transform actor;
    Vector2 origin, axis;
    float span, reveal, since, startX, direction, hasScene;
    bool echo;
    const float TrailTime=.105f;

    void Awake()
    {
        wound = new MaterialPropertyBlock();
    }

    public static DuelSpaceRift Create(SpriteRenderer body,DuelSwordRig rig)
    {
        if (!ink)
        {
            ink=new Material(Resources.Load<Shader>("DuelTrial/SpaceRift"));
            var tex=Texture2D.whiteTexture;
            quad=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(0,.5f),tex.width,0,SpriteMeshType.FullRect);
        }
        var go=new GameObject("Duel space rift");
        go.transform.SetParent(body.transform.parent,false);
        var fx=go.AddComponent<DuelSpaceRift>();
        fx.sword=rig; fx.actor=body.transform;
        fx.seam=new GameObject("Split stone and sky").AddComponent<SpriteRenderer>();
        fx.seam.transform.SetParent(go.transform,false);
        fx.seam.sprite=quad; fx.seam.sharedMaterial=ink;
        fx.seam.sortingLayerID=body.sortingLayerID; fx.seam.sortingOrder=body.sortingOrder-3;
        fx.ribbon=new Mesh { name="Swept sword edge" }; fx.ribbon.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh=fx.ribbon;
        fx.fan=go.AddComponent<MeshRenderer>(); fx.fan.sharedMaterial=ink;
        fx.fan.sortingLayerID=body.sortingLayerID; fx.fan.sortingOrder=body.sortingOrder-1;
        var pass=new MaterialPropertyBlock();
        pass.SetVector(Details,new Vector4(1,0,0,1)); fx.fan.SetPropertyBlock(pass);
        fx.BindBackdrop(body);
        fx.Clear();
        return fx;
    }

    void BindBackdrop(SpriteRenderer body)
    {
        for (Transform parent=body.transform.parent; parent; parent=parent.parent)
        {
            var art=parent.Find("Arena Backdrop");
            if (!art || !art.TryGetComponent<SpriteRenderer>(out var sr) || !sr.sprite) continue;
            var sprite=sr.sprite; var tex=sprite.texture;
            var scale=art.lossyScale; var pos=art.position;
            var uvScale=new Vector2(sprite.pixelsPerUnit/(scale.x*tex.width),sprite.pixelsPerUnit/(scale.y*tex.height));
            var offset=sprite.rect.position+sprite.pivot;
            wound.SetVector("_SceneUV",new Vector4(uvScale.x,uvScale.y,
                offset.x/tex.width-pos.x*uvScale.x,offset.y/tex.height-pos.y*uvScale.y));
            wound.SetTexture("_Backdrop",tex); wound.SetColor("_SceneTint",sr.color); hasScene=1;
            return;
        }
    }

    void SetSpan(Vector2 a,Vector2 b)
    {
        origin=a; span=Mathf.Max(.05f,Vector2.Distance(a,b)); axis=(b-a)/span;
        seam.transform.SetPositionAndRotation(new Vector3(a.x,a.y,actor.position.z),
            Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg));
        var scale=transform.lossyScale;
        seam.transform.localScale=new Vector3(span/scale.x,2.2f/scale.y,1);
    }

    public void Cut(Vector2 a,Vector2 b,bool keepScar)
    {
        Clear(); SetSpan(a,b); echo=keepScar;
        startX=actor.position.x; direction=Mathf.Sign(b.x-a.x);
        Current=Stage.Cutting; since=Time.time; SampleEdge();
    }

    public void EndCut()
    {
        Current=Stage.Afterstroke; since=Time.time;
    }

    public void Impact(Vector2 a,Vector2 b)
    {
        Cut(a,b,false); reveal=1; EndCut();
    }

    public void Rupture()
    {
        Current=Stage.Rupture; since=Time.time; reveal=1;
    }

    void LateUpdate()
    {
        if (Current==Stage.None) return;
        float age=Time.time-since;
        float width,opacity=1,burst=0;
        switch (Current)
        {
            case Stage.Cutting:
                if ((actor.position.x-startX)*direction<.02f && reveal==0) return;
                float front=Vector2.Dot((Vector2)sword.Tip-origin,axis)/span;
                reveal=Mathf.Max(reveal,Mathf.Clamp01(front));
                SampleEdge();
                width=.20f+.13f*Mathf.SmoothStep(0,1,reveal);
                break;
            case Stage.Afterstroke:
                reveal=Mathf.MoveTowards(reveal,1,Time.deltaTime*12);
                if (age<TrailTime) SampleEdge();
                width=Mathf.Lerp(.33f,echo?.035f:0,Mathf.SmoothStep(0,1,age/.30f));
                if (!echo) opacity=1-Mathf.SmoothStep(0,1,(age-.12f)/.19f);
                if (age>.32f)
                {
                    if (!echo) { Clear(); return; }
                    Current=Stage.Scar;
                }
                break;
            case Stage.Scar:
                width=.034f; opacity=.66f; break;
            default:
                float open=Mathf.SmoothStep(0,1,age/.055f);
                float close=Mathf.SmoothStep(0,1,(age-.095f)/.22f);
                width=Mathf.Lerp(.035f,.48f,open)*(1-close);
                burst=open*(1-close); opacity=1-close;
                if (age>.315f) { Clear(); return; }
                break;
        }
        seam.enabled=reveal>.01f;
        wound.SetVector(Shape,new Vector4(reveal,width,opacity,Time.time));
        wound.SetVector(Details,new Vector4(span,burst,hasScene,0));
        seam.SetPropertyBlock(wound);
        DrawFan();
    }

    void SampleEdge()
    {
        var grip=sword.BladeBase; var tip=sword.Tip; var localTip=transform.InverseTransformPoint(tip);
        if (samples.Count>0 && (samples[samples.Count-1].tip-localTip).sqrMagnitude<.0001f) return;
        samples.Add(new Sample {grip=transform.InverseTransformPoint(Vector3.Lerp(grip,tip,.15f)),
            tip=localTip,time=Time.time});
    }

    void DrawFan()
    {
        while(samples.Count>0 && Time.time-samples[0].time>TrailTime) samples.RemoveAt(0);
        fan.enabled=samples.Count>=2; if (!fan.enabled) return;
        vertices.Clear();uv.Clear();faces.Clear();
        for (int i=0;i<samples.Count;i++)
        {
            var s=samples[i]; float t=(Time.time-s.time)/TrailTime;
            vertices.Add(s.grip);vertices.Add(s.tip);uv.Add(new Vector2(t,0));uv.Add(new Vector2(t,1));
            if (i==0) continue;
            int k=i*2; faces.Add(k-2);faces.Add(k-1);faces.Add(k);faces.Add(k);faces.Add(k-1);faces.Add(k+1);
        }
        ribbon.Clear();ribbon.SetVertices(vertices);ribbon.SetUVs(0,uv);ribbon.SetTriangles(faces,0);
    }

    public void Clear()
    {
        Current=Stage.None; reveal=0; samples.Clear(); seam.enabled=false; fan.enabled=false;
    }

    void OnDestroy() { if (ribbon) Destroy(ribbon); }
}
