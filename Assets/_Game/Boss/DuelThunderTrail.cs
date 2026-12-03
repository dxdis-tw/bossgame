using UnityEngine;

// A world-space trail shared by the outward and return strokes of the phase-two opener.
internal sealed class DuelThunderTrail : MonoBehaviour
{
    static Sprite[] strokes;
    static Material arcMaterial, sparkMaterial;
    static readonly int Front = Shader.PropertyToID("_Front");
    static readonly int Fade = Shader.PropertyToID("_Fade");
    static readonly int ReturnCut = Shader.PropertyToID("_ReturnCut");
    MaterialPropertyBlock ink;
    SpriteRenderer arc;
    Transform actor;
    DuelSwordRig rig;
    ParticleSystem sparks;
    float from, distance, direction, floor, lastX, tailStart;
    bool returning, tracking, landing, trailing;
    float landingRequested, progress;
    int sparkIndex;
    public int SparkCount => sparks.particleCount;
    public int VisibleCut => arc != null && arc.enabled ? (returning ? 2 : 1) : 0;

    void Awake()
    {
        ink = new MaterialPropertyBlock();
    }

    public static DuelThunderTrail Create(SpriteRenderer actor, DuelSwordRig rig)
    {
        if (!arcMaterial || !sparkMaterial || strokes == null || !strokes[0])
        {
            var texture = Resources.Load<Texture2D>("DuelTrial/ThunderCuts");
            var shader = Resources.Load<Shader>("DuelTrial/ThunderDraw");
            arcMaterial = new Material(shader);
            sparkMaterial = new Material(shader) { mainTexture = Resources.Load<Texture2D>("DuelTrial/ThunderSpark") };
            sparkMaterial.SetFloat("_Particle", 1);
            strokes = new Sprite[2];
            int h = texture.height / 2;
            for (int i=0; i<strokes.Length; i++)
                strokes[i] = Sprite.Create(texture, new Rect(0, (1-i)*h, texture.width, h),
                    new Vector2(0,.5f), texture.width, 0, SpriteMeshType.FullRect);
        }
        var go = new GameObject("Duel lightning");
        go.transform.SetParent(actor.transform.parent, false);
        var fx = go.AddComponent<DuelThunderTrail>();
        fx.actor = actor.transform;
        fx.rig = rig;
        fx.arc = new GameObject("Blade wake").AddComponent<SpriteRenderer>();
        fx.arc.transform.SetParent(go.transform, false);
        fx.arc.sharedMaterial = arcMaterial;
        fx.arc.sortingLayerID = actor.sortingLayerID;
        fx.arc.sortingOrder = actor.sortingOrder - 1;
        fx.arc.enabled = false;
        fx.PrepareSparks(actor);
        return fx;
    }

    void PrepareSparks(SpriteRenderer actor)
    {
        sparks = gameObject.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSize3D = true;
        main.maxParticles = 48;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var emission = sparks.emission; emission.enabled = false;
        var shape = sparks.shape; shape.enabled = false;
        var lifetime = sparks.colorOverLifetime;
        lifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(new Color(1,.73f,.39f),1) },
            new[] { new GradientAlphaKey(1,0), new GradientAlphaKey(.86f,.38f), new GradientAlphaKey(0,1) });
        lifetime.color = gradient;
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sparkMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingLayerID = actor.sortingLayerID;
        renderer.sortingOrder = actor.sortingOrder + 1;
    }

    public void Begin(float end, float y, float floorY, bool isReturn)
    {
        Clear();
        float start = actor.position.x;
        distance = Mathf.Abs(end-start);
        if (distance < .06f) return;
        returning = isReturn;
        direction = Mathf.Sign(end-start);
        from = lastX = start;
        floor = floorY;
        sparkIndex = returning ? 11 : 0;
        arc.sprite = strokes[returning ? 1 : 0];
        arc.transform.position = new Vector3(start,y,transform.position.z);
        var scale = transform.lossyScale;
        float bandHeight = Mathf.Clamp(distance * (returning ? .48f : .30f), .85f, 2.0f);
        arc.transform.localScale = new Vector3(direction*distance/scale.x, bandHeight/(arc.sprite.bounds.size.y*scale.y),1);
        tracking = true;
        progress = 0f;
        ink.SetFloat(ReturnCut, returning ? 1 : 0);
        SetInk(0,1);
    }

    void TrackBlade()
    {
        // Rigidbody2D interpolation can lag the physics destination by one render frame.
        float next = Mathf.Clamp01((actor.position.x-from)*direction/distance);
        if (!arc.enabled && next*distance > .022f)
        {
            arc.enabled = true;
            sparks.Play();
            Emit(new Vector2(from, floor+.16f), 6, 1.05f);
        }
        bool settled = landing && (next >= .995f || Time.time-landingRequested >= .10f);
        if (!arc.enabled)
        {
            if (settled) Clear();
            return;
        }
        progress = Mathf.Max(next,progress);
        float x = from + progress*direction*distance;
        SetInk(progress,1);
        int count = Mathf.Min(7,Mathf.CeilToInt(Mathf.Abs(x-lastX)*3.4f));
        for (int i=0; i<count; i++)
        {
            float px = Mathf.Lerp(lastX,x,(i+.5f)/count);
            Emit(new Vector2(px,rig.Hand.y-.16f),1,.64f);
        }
        lastX=x;
        if (settled)
        {
            tracking = false;
            tailStart = Time.time;
            trailing = true;
            Emit(new Vector2(x, floor+.18f), returning ? 5 : 7, 1.08f);
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    public void Land()
    {
        landing = true;
        landingRequested = Time.time;
    }

    void Emit(Vector2 origin, int count, float force)
    {
        for (int i=0; i<count; i++,sparkIndex++)
        {
            // A repeatable spread leaves Unity's combat random sequence untouched.
            float u = Mathf.Repeat((sparkIndex+1)*.618034f,1);
            float v = Mathf.Repeat((sparkIndex+2)*.414214f,1);
            var velocity = new Vector2(-direction * (1.2f + 4f*u), .42f + 2.6f*v) * force;
            var particle = new ParticleSystem.EmitParams {
                position = new Vector3(origin.x, origin.y + v * .11f, transform.position.z),
                velocity = velocity, startLifetime = .12f + v * .12f,
                startSize3D = new Vector3(.21f+.42f*u,.045f+.056f*v,1),
                startColor = Color.Lerp(new Color(1,.65f,.18f), new Color(1,.96f,.74f),u),
                rotation = -Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg
            };
            sparks.Emit(particle,1);
        }
    }

    void SetInk(float progress, float opacity)
    {
        ink.SetFloat(Front, progress);
        ink.SetFloat(Fade, opacity);
        arc.SetPropertyBlock(ink);
    }

    void LateUpdate()
    {
        if (tracking) TrackBlade();
        if (!trailing) return;
        // On the return stroke, give the red delayed hit its own clean read.
        float t = (Time.time-tailStart)/(returning ? .095f : .18f);
        if (t < 1f) SetInk(progress,1-Mathf.SmoothStep(0,1,t));
        else { arc.enabled = false; trailing = false; }
    }

    public void Clear()
    {
        tracking = landing = trailing = false;
        arc.enabled = false;
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
