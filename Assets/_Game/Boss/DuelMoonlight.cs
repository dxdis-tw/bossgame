using UnityEngine;

// The moon cut belongs to the phase-change film. It travels in world space as the camera reframes.
internal sealed class DuelMoonlight : MonoBehaviour
{
    const float StrikeTime = (float)DuelSwordRig.StrikeFrame / DuelSwordRig.MotionFps;
    static Sprite quad;
    static Material material;
    static Material trailMaterial;
    SpriteRenderer crown, crescent;
    TrailRenderer bladeWake;
    MaterialPropertyBlock ink;
    DuelSwordRig rig;
    float sign, scale, floor;
    Vector3 release;
    bool rang, struck;
    public float Lift { get; private set; }
    public float Lead { get; private set; }

    public void Begin(DuelSwordRig sword, SpriteRenderer actor, float direction, float ground)
    {
        rig = sword;
        sign = direction;
        scale = Mathf.Abs(actor.transform.lossyScale.y);
        floor = ground;
        if (!quad)
        {
            var white = Texture2D.whiteTexture;
            quad = Sprite.Create(white, new Rect(0,0,white.width,white.height), Vector2.one*.5f, white.width, 0, SpriteMeshType.FullRect);
        }
        if (!material) material = new Material(Resources.Load<Shader>("DuelTrial/MoonlightCut"));
        ink = new MaterialPropertyBlock();
        crown = Layer("Moon at sword tip", actor);
        crescent = Layer("Moonlight great slash", actor);
        bladeWake = new GameObject("Moonlit blade sweep").AddComponent<TrailRenderer>();
        bladeWake.transform.SetParent(transform, false);
        if (!trailMaterial) trailMaterial = new Material(Shader.Find("Sprites/Default"));
        bladeWake.sharedMaterial = trailMaterial;
        bladeWake.sortingLayerID = actor.sortingLayerID;
        bladeWake.sortingOrder = actor.sortingOrder + 1;
        bladeWake.time = .19f;
        bladeWake.minVertexDistance = .025f * scale;
        bladeWake.startWidth = .15f * scale;
        bladeWake.endWidth = 0f;
        bladeWake.startColor = new Color(.88f,.99f,1,.93f);
        bladeWake.endColor = new Color(.29f,.65f,.94f,0);
        bladeWake.emitting = false;
    }

    SpriteRenderer Layer(string label, SpriteRenderer actor)
    {
        var sr = new GameObject(label).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sortingLayerID = actor.sortingLayerID;
        sr.sortingOrder = actor.sortingOrder + 4;
        sr.sharedMaterial = material;
        sr.sprite = quad;
        sr.enabled = false;
        return sr;
    }

    void Draw(SpriteRenderer sr, Vector3 center, Vector2 size, float intensity, float phase, bool wave)
    {
        sr.enabled = intensity > .001f;
        if (!sr.enabled) return;
        sr.transform.position = center;
        var parentScale = transform.lossyScale;
        sr.transform.localScale = new Vector3(sign * size.x * scale / parentScale.x, size.y * scale / parentScale.y, 1);
        ink.SetVector("_Lunar", new Vector4(wave ? 1f : 0f, intensity, phase, 0));
        sr.SetPropertyBlock(ink);
    }

    public void Sample(float time)
    {
        float u = time - StrikeTime;
        float gather = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, 2.22f, time));
        float charge = gather * (1f - Mathf.SmoothStep(0, 1, (u+.15f)/.36f));
        if (!rang && time >= 1.75f) { rig.Ring(.40f); rang = true; }
        Lift = gather * (1f - Mathf.SmoothStep(0, 1, (u+.27f)/.56f));
        rig.Moonlight(charge);
        bladeWake.transform.position = rig.Tip;
        bladeWake.emitting = time >= 80f / DuelSwordRig.MotionFps && u < .51f;
        float radius = 1.05f + 1.18f*gather;
        Draw(crown, rig.Tip, new Vector2(radius,radius), charge, time, false);
        if (u < 0) return;
        if (!struck)
        {
            struck = true;
            release = rig.Hand;
            release.y = floor + 1.43f*scale;
            SoundManager.PlayEffect(SoundManager.SwordHeavy, .85f);
        }
        float progress = Mathf.Clamp01(u/1.16f);
        float opacity = Mathf.SmoothStep(0,1,u/.09f) * (1f-Mathf.SmoothStep(0,1,(progress-.53f)/.47f));
        Lead = sign * 1.45f * Mathf.Sin(Mathf.PI*progress) * Mathf.SmoothStep(0,1,u/.21f);
        float distance = .20f + 6.7f*progress*(1.65f-.65f*progress);
        Vector3 center = release + Vector3.right*(sign*scale*distance);
        float spread = Mathf.SmoothStep(0,1,u/.32f);
        Draw(crescent, center, new Vector2(1.55f + spread*1.25f, 1.25f + 1.85f*spread), opacity, progress, true);
    }

    public void Finish()
    {
        crown.enabled = crescent.enabled = false;
        bladeWake.emitting = false;
        bladeWake.Clear();
        Lift = Lead = 0f;
        rig.Moonlight(0f);
    }
}
