using System;
using UnityEngine;

// Anchors are normalized coordinates on the BattleArcade painting. All timings use scaled combat time.
internal sealed class ArchfallDisplay
{
    static readonly float[] BayCenters = { .177f, .398f, .617f, .837f };
    static Sprite blade, quad;
    static Material ink;
    const float FirstDrop=1.18f, BetweenBays=.32f, FallTime=.29f, WithinBay=.052f;
    public const float Duration=FirstDrop+2*BetweenBays+2*WithinBay+FallTime+.78f;
    public readonly float SafeX, TargetX;
    public int Landed { get; private set; }
    public float Elapsed { get; private set; }
    public bool Ready => ink && ink.shader.isSupported;
    readonly GameObject root;
    readonly int layer, order;
    readonly float floor;
    readonly AudioClip impact;
    readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
    readonly Bay[] bays=new Bay[3];

    sealed class Bay
    {
        public SpriteRenderer lintel;
        public readonly Drop[] blades=new Drop[3];
        public float release;
        public bool sounded;
    }

    sealed class Drop
    {
        public SpriteRenderer sword, mark, wake, chips;
        public float x, spawnTip, lastTip, length, delay;
        public bool struck;
    }

    public ArchfallDisplay(SpriteRenderer actor, float floorY, float playerX, float left, float right)
    {
        if (!ink)
        {
            ink=new Material(Resources.Load<Shader>("DuelTrial/Archfall"));
            var steel=Resources.Load<Texture2D>("DuelTrial/OathBlade");
            var crop=new Rect(66,71,89,370);
            blade=Sprite.Create(steel,crop,new Vector2(28f/89f,6f/370f),100,0,SpriteMeshType.FullRect);
            ink.SetVector("_BladeUV",new Vector4(crop.x/steel.width,crop.y/steel.height,steel.width/crop.width,steel.height/crop.height));
            var white=Texture2D.whiteTexture;
            quad=Sprite.Create(white,new Rect(0,0,white.width,white.height),Vector2.one*.5f,white.width,0,SpriteMeshType.FullRect);
        }
        impact=Resources.Load<AudioClip>("DuelTrial/StoneRelease");
        floor=floorY;layer=actor.sortingLayerID;order=actor.sortingOrder;
        root=new GameObject("Archfall blades");
        root.transform.SetParent(actor.transform.parent,true);
        var background=FindPainting(actor.transform);
        float width=background ? background.bounds.size.x : right-left;
        float xMin=background ? background.bounds.min.x : left;
        float spring=background ? background.bounds.min.y+.568f*background.bounds.size.y : floor+3.5f;
        float rise=background ? background.bounds.size.y*.133f : width*.077f;
        float radius=width*.078f;
        int nearest=0;
        for(int i=1;i<4;i++)
            if(Mathf.Abs(xMin+width*BayCenters[i]-playerX)<Mathf.Abs(xMin+width*BayCenters[nearest]-playerX)) nearest=i;
        int safe=nearest<2 ? nearest+1 : nearest-1;
        SafeX=xMin+width*BayCenters[safe];TargetX=xMin+width*BayCenters[nearest];
        int rank=0;
        for(int i=0;i<4;i++)
        {
            int index=nearest>=2 ? i : 3-i;
            if(index==safe) continue;
            float center=xMin+width*BayCenters[index];
            var bay=bays[rank]=new Bay {release=FirstDrop+rank*BetweenBays};
            bay.lintel=Surface("Stone tracing",quad,-3);
            Place(bay.lintel,center,spring+.46f*rise,2.14f*radius,1.08f*rise);
            for(int k=0;k<3;k++)
            {
                float dx=(k-1)*radius*.57f;
                float top=spring+rise*Mathf.Sqrt(1-dx*dx/(radius*radius))-.06f;
                var drop=bay.blades[k]=new Drop();
                drop.x=center+dx;
                drop.length=k==1?2.28f:1.82f;
                drop.spawnTip=top-drop.length;drop.lastTip=drop.spawnTip;
                drop.delay=bay.release+(k==1?0:k==0?WithinBay:WithinBay*2);
                drop.sword=Surface("Hanging oath blade",blade,1);
                drop.mark=Surface("Landing notch",quad,-1);
                drop.wake=Surface("Falling edge",quad,-2);
                drop.chips=Surface("Chipped stone",quad,2);
                Place(drop.chips,drop.x,floor+.32f,1.72f,.78f);
                Place(drop.mark,drop.x,floor+.054f,1.06f,.34f);
                Place(drop.sword,drop.x,drop.spawnTip,.91f,drop.length);
                drop.sword.transform.rotation=Quaternion.Euler(0,0,5.5f);
            }
            rank++;
        }
    }

    static SpriteRenderer FindPainting(Transform where)
    {
        for(var p=where.parent;p;p=p.parent)
        {
            var art=p.Find("Arena Backdrop");
            if(art && art.TryGetComponent<SpriteRenderer>(out var sr) && sr.sprite) return sr;
        }
        return null;
    }

    SpriteRenderer Surface(string label,Sprite sprite,int offset)
    {
        var go=new GameObject(label);go.transform.SetParent(root.transform,false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=ink;
        sr.sortingLayerID=layer;sr.sortingOrder=order+offset;sr.enabled=false;
        return sr;
    }

    void Place(SpriteRenderer sr,float x,float y,float width,float height)
    {
        sr.transform.position=new Vector3(x,y,root.transform.position.z);
        sr.transform.localScale=new Vector3(width/sr.sprite.bounds.size.x,height/sr.sprite.bounds.size.y,1);
    }

    void Paint(SpriteRenderer sr,int mode,float reveal,float fall,float age,float alpha)
    {
        sr.enabled=alpha>.005f && reveal>.003f;
        if(!sr.enabled) return;
        props.SetFloat("_Mode",mode);props.SetFloat("_Floor",floor+.005f);
        props.SetVector("_Beat",new Vector4(reveal,fall,age,alpha));
        sr.SetPropertyBlock(props);
    }

    public void Step(float time,Action<float,float,float> sweep)
    {
        Elapsed=time;
        foreach(var bay in bays)
        {
            float lead=bay.release-FirstDrop;
            float trace=Mathf.SmoothStep(0,1,(time-lead*.31f)/.53f);
            float fade=1-Mathf.SmoothStep(0,1,(time-bay.release)/.40f);
            Paint(bay.lintel,0,trace,0,0,fade);
            if(!bay.sounded && time>=bay.release)
            {
                bay.sounded=true;SoundManager.PlayEffect(SoundManager.SwordSwing,.46f);
            }
            for(int k=0;k<bay.blades.Length;k++)
            {
                var d=bay.blades[k];
                float age=Mathf.Max(0,time-d.delay-FallTime);
                float reveal=Mathf.Clamp01((time-.12f-lead*.36f-.045f*Mathf.Abs(k-1))/.40f);
                float t=Mathf.Clamp01((time-d.delay)/FallTime);
                float tip=Mathf.Lerp(d.spawnTip,floor-.13f,t*t*(.60f+.40f*t));
                d.sword.transform.position=new Vector3(d.x,tip,root.transform.position.z);
                Paint(d.sword,1,reveal,t,age,1-Mathf.SmoothStep(0,1,(age-.49f)/.25f));
                Paint(d.mark,2,reveal,t,age,1-Mathf.SmoothStep(0,1,age/.32f));
                float trailHeight=Mathf.Max(.01f,d.spawnTip+d.length-tip);
                Place(d.wake,d.x,tip+trailHeight*.52f,.55f,trailHeight);
                Paint(d.wake,3,reveal,t,age,t*t*(1-Mathf.SmoothStep(0,1,age/.115f)));
                Paint(d.chips,4,1+Mathf.Repeat(d.x*.71f,1),0,age,
                    age>0 ? 1-Mathf.SmoothStep(0,1,(age-.23f)/.17f) : 0);
                if(t>0 && !d.struck)
                {
                    sweep(d.x,Mathf.Max(floor,tip),d.lastTip+d.length);
                    if(t>=1)
                    {
                        d.struck=true;Landed++;
                        if(k==1){SoundManager.Play(impact,.51f);CameraShake.Shake(.13f);}
                    }
                }
                d.lastTip=tip;
            }
        }
    }

    public void Dispose() {if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}}
}
