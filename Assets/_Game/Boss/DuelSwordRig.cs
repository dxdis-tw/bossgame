using UnityEngine;

// Artwork is anchored to the boots; the blade pivots about the grip in every pose.
internal sealed class DuelSwordRig
{
    public enum Pose { StepA, Pass, StepB, Reach, Guard, Lunge, Cast, Snap, PullA, PullB, PullC, DriveA, DriveB, Call, Close }
    static readonly Vector2[] Grips = {
        new Vector2(.026f,.704f), new Vector2(.005f,.724f), new Vector2(.041f,.719f),
        new Vector2(.219f,.388f), new Vector2(-.117f,.775f), new Vector2(.617f,.903f),
        new Vector2(-.153f,.729f), new Vector2(-.153f,.719f), new Vector2(.135f,.485f), new Vector2(.05f,.58f), new Vector2(-.033f,.68f), new Vector2(.13f,.818f), new Vector2(.37f,.86f), new Vector2(.232f,.82f), new Vector2(-.153f,.724f)
    };
    static Sprite[] poses, palms;
    static Sprite sword, reflection;
    static readonly Sprite[] castingPalms = new Sprite[3];
    // Centers of the spell hand, measured from the top-left of each 256 px pose.
    static readonly Vector2Int[] palmPixels = {
        new Vector2Int(186,115), new Vector2Int(186,100), new Vector2Int(186,100)
    };
    static readonly Pose[] castingPoses = { Pose.Call, Pose.Cast, Pose.Close };
    static AudioClip chime;
    public readonly Vector3 plantedGrip;
    readonly Transform root;
    readonly SpriteRenderer original, actor, glove, blade, glint;
    readonly Material bladeMaterial;
    public bool InHand { get; private set; }
    Pose pose;
    float facing = 1, relativeAngle;
    Vector3 baseBladeScale, nativeHand;
    bool followingReaction, freeOfStone;
    // Hand centers in the uncropped native frames, in pixels from the upper-left.
    static readonly Vector2[] fallGrip = {
        new Vector2(148,136), new Vector2(148,143), new Vector2(151,153), new Vector2(154,158),
        new Vector2(157,163), new Vector2(158,170), new Vector2(178,173), new Vector2(187,175)
    };
    static readonly Vector2[] staggerGrip = {
        new Vector2(148,118), new Vector2(147,125), new Vector2(151,129), new Vector2(157,132)
    };
    public bool BladeAtHand => InHand && blade.enabled && Vector3.Distance(blade.transform.position, Hand)<.025f;
    public Vector3 BladeBase => blade.transform.position;
    public Vector3 Hand => followingReaction ? nativeHand : root.TransformPoint(new Vector3(Grips[(int)pose].x * facing, Grips[(int)pose].y, 0f));
    // The last opaque pixel of OathBlade is (94, 434) in the source image.
    public Vector3 Tip => blade.transform.TransformPoint(new Vector3(-31f / 221f, -320f / 221f, 0));
    public Vector3 CastingHand => root.TransformPoint(new Vector3(.65f * facing,1.26f,0));

    public DuelSwordRig(SpriteRenderer sprite, float floor, float x)
    {
        Load();
        original = sprite;
        float feet = sprite.transform.position.y - floor;
        root = new GameObject("Duel poses").transform;
        root.SetParent(sprite.transform,false);
        root.localPosition = Vector3.down * (feet / sprite.transform.lossyScale.y);
        actor = Renderer("Duelist",root,sprite.sortingOrder);
        glove = Renderer("Sword hand",root,sprite.sortingOrder+2);
        blade = Renderer("Oath blade",sprite.transform.parent,sprite.sortingOrder+1);
        actor.sharedMaterial = glove.sharedMaterial = original.sharedMaterial;
        bladeMaterial = new Material(Resources.Load<Shader>("DuelTrial/BladeFloor"));
        bladeMaterial.SetFloat("_Floor",floor+.012f);
        blade.sharedMaterial = bladeMaterial;
        blade.sprite = sword;
        plantedGrip = new Vector3(x,floor+.388f*sprite.transform.lossyScale.y,sprite.transform.position.z);
        baseBladeScale = blade.transform.localScale;
        PlaceBlade(plantedGrip,61f,1f);
        glint = Renderer("Guard reflection",blade.transform,sprite.sortingOrder+2);
        glint.sharedMaterial = original.sharedMaterial;
        glint.sprite = reflection;
        glint.transform.localPosition = new Vector3(0,-.16f,0);
        ShowNative();
    }
    SpriteRenderer Renderer(string name, Transform parent, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent,false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerID = original.sortingLayerID;
        sr.sortingOrder = order;
        return sr;
    }
    static void Load()
    {
        if (sword != null) return;
        var sheet=Resources.Load<Texture2D>("DuelTrial/DuelPoses");
        var steel=Resources.Load<Texture2D>("DuelTrial/OathBlade");
        sword=Sprite.Create(steel,new Rect(0,0,256,512),new Vector2(125f/256f,397f/512f),221f,0,SpriteMeshType.FullRect);
        reflection=Sprite.Create(Resources.Load<Texture2D>("DuelTrial/HiltGlint"),new Rect(0,0,32,32),Vector2.one*.5f,82f,0,SpriteMeshType.FullRect);
        poses=new Sprite[Grips.Length]; palms=new Sprite[Grips.Length];
        for (int i=0;i<Grips.Length;i++)
        {
            var cell=new Rect(i%4*256,(3-i/4)*256,256,256);
            var pivot=new Vector2(.5f,33f/256f);
            poses[i]=Sprite.Create(sheet,cell,pivot,100f,0,SpriteMeshType.FullRect);
            var center=cell.position+new Vector2(128,33)+Grips[i]*100;
            palms[i]=Sprite.Create(sheet,new Rect(Mathf.Round(center.x)-6,Mathf.Round(center.y)-5,12,10),Vector2.one*.5f,100f,0,SpriteMeshType.FullRect);
        }
        for (int i = 0; i < castingPoses.Length; i++)
        {
            int cell = (int)castingPoses[i];
            Vector2Int center = palmPixels[i];
            var crop = new Rect(cell % 4 * 256 + center.x - 25,
                (3 - cell / 4) * 256 + 256 - center.y - 25, 50, 50);
            castingPalms[i] = Sprite.Create(sheet, crop, Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect);
        }
        chime=Resources.Load<AudioClip>("DuelTrial/GuardChime");
    }
    public bool TryGetCastingPalm(out Sprite patch, out Vector3 center, out float sign)
    {
        int index = System.Array.IndexOf(castingPoses, pose);
        sign = facing;
        if (index < 0)
        {
            patch = null;
            center = default;
            return false;
        }
        var pixel = palmPixels[index];
        patch = castingPalms[index];
        center = root.TransformPoint(new Vector3((pixel.x - 128) * facing / 100f, (223 - pixel.y) / 100f));
        return true;
    }

    static Sprite[] silverGestures;
    public Vector3 TraceSilverEdge(float t, float sign)
    {
        if (silverGestures == null || !silverGestures[0])
        {
            var sheet = Resources.Load<Texture2D>("DuelTrial/SilverThreadGesture");
            silverGestures = new Sprite[12];
            for (int i = 0; i < silverGestures.Length; i++)
            {
                var cell = new Rect(i % 4 * 256, (3 - i / 4) * 256, 256, 256);
                silverGestures[i] = Sprite.Create(sheet, cell, new Vector2(.5f, 33f / 256f), 100f, 0, SpriteMeshType.FullRect);
            }
        }
        int index = Mathf.RoundToInt(Mathf.Clamp01(t) * (silverGestures.Length - 1));
        float progress = index / (float)(silverGestures.Length - 1);
        // Match the rotating forearm in the gesture strip, measured in source pixels.
        float turn = Mathf.Lerp(71f, -3f, progress) * Mathf.Deg2Rad;
        float reach = Mathf.Lerp(.76f, 1.14f, progress);
        float pixelX = 145 + 5*progress + reach*(36*Mathf.Cos(turn) + 17*Mathf.Sin(turn));
        float pixelY = 119 - 2*progress + reach*(36*Mathf.Sin(turn) - 17*Mathf.Cos(turn));
        var palm = root.TransformPoint(new Vector3((pixelX-128)*.01f*sign, (223-pixelY)*.01f, 0));
        Held(Pose.Cast, sign, 90);
        Vector2 toPalm = palm-Hand;
        float angle = 97.4f + Mathf.Atan2(toPalm.y, toPalm.x*sign)*Mathf.Rad2Deg;
        Held(Pose.Cast,sign,angle);
        actor.sprite = silverGestures[index];
        blade.transform.localScale *= Mathf.Lerp(.90f,.65f,progress);
        SteelReflection(Mathf.Lerp(.58f,.16f,progress), .95f);
        return palm;
    }

    public void SteelReflection(float position, float strength)
    {
        if (bladeMaterial != null)
            bladeMaterial.SetVector("_Reflection", new Vector4(position, strength, 0f, 0f));
    }

    public void Ring(float volume) => SoundManager.Play(chime,volume);
    public void Show(Pose next,float sign,float angle)
    {
        followingReaction=false;
        facing=sign;pose=next;relativeAngle=angle*sign;
        blade.sortingOrder=original.sortingOrder+1;
        original.forceRenderingOff=true;
        actor.enabled=true;actor.sprite=poses[(int)next];actor.flipX=sign<0;
        glove.sprite=palms[(int)next];glove.flipX=actor.flipX;glove.enabled=InHand;
        glove.transform.position=Hand;
        if (InHand) PlaceBlade(Hand,angle,sign);
    }
    void PlaceBlade(Vector3 grip,float angle,float sign)
    {
        blade.transform.SetPositionAndRotation(grip,Quaternion.Euler(0,0,angle));
        var scale=baseBladeScale;
        scale.x *= sign * (freeOfStone ? 1.34f : 1f);
        if (freeOfStone) scale.y *= 1.07f;
        blade.transform.localScale=scale;
        blade.enabled=true;
    }
    public void LightHilt(float time,bool called)
    {
        float beat = .5f + .5f*Mathf.Cos(2*Mathf.PI*time/(called?.74f:2.1f));
        float light = Mathf.Pow(beat,6f);
        glint.color = new Color(1f,.82f,.48f,(called?.36f:.15f)+.63f*light);
        glint.transform.localScale = Vector3.one*(.65f+.56f*light);
    }
    public void Equip()
    {
        InHand=true;
        glint.enabled=false;
        blade.transform.SetParent(root,true);
        baseBladeScale=blade.transform.localScale;
    }
    public void Held(Pose next,float sign,float angle)
    {
        Show(next,sign,sign*angle);
    }
    public void ClearStone()
    {
        freeOfStone=true;
        bladeMaterial.SetFloat("_Floor",-100000);
        bladeMaterial.SetFloat("_Drawn",1);
    }

    public void SetBlinkMaterial(Material material)
    {
        actor.sharedMaterial = glove.sharedMaterial = material ? material : original.sharedMaterial;
        blade.sharedMaterial = material ? material : bladeMaterial;
    }

    public void HideForBlink(bool hidden)
    {
        actor.forceRenderingOff = blade.forceRenderingOff = glove.forceRenderingOff = hidden;
    }

    public bool HiddenForBlink => actor.forceRenderingOff && blade.forceRenderingOff && glove.forceRenderingOff;

    public void RisingPose(Pose next, float sign, float angle, float floor, bool tucked)
    {
        Held(next, sign, angle);
        // The blade turns towards the camera as it passes the boots.
        float drop = Hand.y - Tip.y;
        if (drop > .01f)
            blade.transform.localScale *= Mathf.Clamp01((Hand.y - floor - .065f) / drop);
        if (tucked) blade.sortingOrder = original.sortingOrder - 1;
    }

    public void TurnTo(float sign)
    {
        if (InHand && !followingReaction && sign!=facing) Held(pose,sign,relativeAngle);
    }

    public void FollowReaction(bool dying,float sign)
    {
        var sprite=original.sprite;
        string prefix=dying ? "Boss_Death_" : "Boss_Stagger_";
        if (!sprite || !sprite.name.StartsWith(prefix,System.StringComparison.Ordinal)) return;
        var grips=dying ? fallGrip : staggerGrip;
        int frame=Mathf.Clamp(sprite.name[sprite.name.Length-1]-'1',0,grips.Length-1);
        var pixel=grips[frame];
        float x=(pixel.x-sprite.pivot.x)/sprite.pixelsPerUnit;
        float y=(sprite.rect.height-pixel.y-sprite.pivot.y)/sprite.pixelsPerUnit;
        nativeHand=original.transform.TransformPoint(new Vector3(x*sign,y));
        original.forceRenderingOff=false;
        original.flipX=sign<0;
        actor.enabled=glove.enabled=false;
        followingReaction=true;
        facing=sign;
        blade.sortingOrder=original.sortingOrder-1;
        float angle=dying ? Mathf.Lerp(77f,96f,frame/7f) : 96f+frame*5f;
        PlaceBlade(nativeHand,sign*angle,sign);
    }

    public void ShowNative()
    {
        original.forceRenderingOff=false;
        actor.enabled=glove.enabled=false;
        blade.enabled=true;
    }
    public void Dispose()
    {
        if (original!=null) original.forceRenderingOff=false;
        if (blade!=null) Object.Destroy(blade.gameObject);
        if (bladeMaterial!=null) Object.Destroy(bladeMaterial);
        if (root!=null) Object.Destroy(root.gameObject);
    }
}
