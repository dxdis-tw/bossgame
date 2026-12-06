using UnityEngine;

// Ground effects stay at the sword socket. The ember uses the hand pixels from the current pose.
internal sealed class DuelAwakeningFx : MonoBehaviour
{
    internal enum Beat { Dormant, Answer, Grip, Release, Return }
    internal Beat Current { get; private set; }
    internal const float Pullback = .52f;
    static Sprite[] ink;

    static Material pigment;
    static AudioClip stone;
    readonly SpriteRenderer[] splinters = new SpriteRenderer[3];
    MaterialPropertyBlock properties;
    SpriteRenderer dust, palm;
    Material stageMaterial;
    float ignition;
    DuelSwordRig rig;
    Camera shot;
    CameraShake shake;
    Vector3 floor, cameraStart;
    float start, releaseAt, returnAt, originalSize, facing, height;
    float noticedAt = float.PositiveInfinity, closeSize, shotDuration;
    Vector3 closeCenter;
    int layer, order;
    static float Ease(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

    void Awake()
    {
        properties = new MaterialPropertyBlock();
    }

    public static void Preload()
    {
        DuelMoonlight.Preload();
        if (pigment && ink != null && ink[0]) return;
        var atlas = Resources.Load<Texture2D>("DuelTrial/AwakeningFx");
        var shader = Resources.Load<Shader>("DuelTrial/AwakeningInk");
        pigment = new Material(shader);
        stone = Resources.Load<AudioClip>("DuelTrial/StoneRelease");
        ink = new Sprite[4];
        int size = atlas.width / 2;
        for (int i = 0; i < ink.Length; i++)
        {
            var rect = new Rect(i % 2 * size, (1 - i / 2) * size, size, size);
            ink[i] = Sprite.Create(atlas, rect, Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
        }
    }

    public void Begin(DuelSwordRig sword, SpriteRenderer actor, Vector3 stonePoint, float direction, float duration)
    {
        rig = sword;
        floor = stonePoint;
        facing = direction;
        height = Mathf.Abs(actor.transform.lossyScale.y);
        layer = actor.sortingLayerID;
        order = actor.sortingOrder;
        stageMaterial = actor.sharedMaterial;
        dust = Layer("Socket dust", ink[0], -1);
        for (int i = 0; i < splinters.Length; i++)
            splinters[i] = Layer("Loose slate", ink[i + 1], 1);
        palm = Layer("Casting palm light", null, 3);
        palm.sharedMaterial = pigment;
        ignition = -1f;
        shot = Camera.main;
        if (shot != null && shot.orthographic)
        {
            shake = shot.GetComponent<CameraShake>();
            if (shake != null && shake.enabled) shake.enabled = false;
            else shake = null;
            originalSize = shot.orthographicSize;
            cameraStart = shot.transform.position;
            // Compose the closest shot once so teleporting the actor cannot yank the camera.
            float originX = actor.transform.position.x;
            float span = Mathf.Abs(stonePoint.x - originX) * .5f + height;
            closeSize = Mathf.Min(originalSize, Mathf.Max(originalSize * .33f, height * 1.35f, span / shot.aspect));
            float margin = originalSize - closeSize;
            closeCenter = new Vector3(
                Mathf.Clamp((originX + stonePoint.x) * .5f, cameraStart.x - margin * shot.aspect, cameraStart.x + margin * shot.aspect),
                Mathf.Clamp(stonePoint.y + height * 1.12f, cameraStart.y - margin, cameraStart.y + margin), cameraStart.z);
        }
        start = Time.time;
        shotDuration = duration;
        Current = Beat.Answer;
        LateUpdate();
    }

    SpriteRenderer Layer(string label, Sprite sprite, int offset)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.enabled = false;
        sr.sprite = sprite;
        sr.sharedMaterial = stageMaterial;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order + offset;
        return sr;
    }

    public void NoticeSword() => noticedAt = Time.time;

    public DuelMoonlight BeginMoon(DuelSwordRig sword, SpriteRenderer actor, float direction, PlayerHealth target, float arenaEdge)
    {
        var moon = gameObject.AddComponent<DuelMoonlight>();
        moon.Begin(sword, actor, direction, target, arenaEdge);
        return moon;
    }

    public void Grip()
    {
        Current = Beat.Grip;
    }

    public void Release()
    {
        releaseAt = Time.time;
        Current = Beat.Release;
        SoundManager.Play(stone, .50f);
    }

    public void ReturnToCombat()
    {
        returnAt = Time.time;
        Current = Beat.Return;
    }

    void LateUpdate()
    {
        if (Current == Beat.Dormant) return;
        float age = Time.time - start;
        bool freed = Current >= Beat.Release;
        float after = freed ? Time.time - releaseAt : 0;

        // Two short reflections on the steel itself: the planted sword, then the exposed edge.
        float sweep = freed ? after / .26f : (Time.time - noticedAt) / .48f;
        float strength = sweep > 0 && sweep < 1 ? Mathf.Sin(Mathf.PI * sweep) : 0;
        rig.SteelReflection(Mathf.Lerp(.21f, .76f, Ease(sweep)), strength);
        if (freed)
        {
            ScatterSlate(after);
            LightCastingHand();
        }
        FrameShot(age);
    }

    void Place(SpriteRenderer sr, Vector3 pos, Vector2 size, float angle)
    {
        sr.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
        var parentScale = transform.lossyScale;
        sr.transform.localScale = new Vector3(size.x / parentScale.x, size.y / parentScale.y, 1);
    }

    void ScatterSlate(float after)
    {
        float haze = Mathf.Clamp01(after / .42f);
        dust.enabled = haze > 0 && haze < 1;
        if (dust.enabled)
        {
            float spread = 1 - (1 - haze) * (1 - haze);
            float rise = Mathf.Lerp(.045f, .16f, spread) * height;
            var center = floor + new Vector3(facing * .11f * spread * height, rise * .47f);
            Place(dust, center, new Vector2((.26f + .34f * spread) * height, rise), 0);
            dust.color = new Color(.70f,.68f,.62f, .50f * Ease(haze / .13f) * (1 - Ease(haze)));
        }

        for (int i = 0; i < splinters.Length; i++)
        {
            float t = Mathf.Clamp01((after - i * .017f) / (.24f + .055f * i));
            var chip = splinters[i];
            chip.enabled = t > 0 && t < 1;
            if (!chip.enabled) continue;
            float throwX = i == 1 ? -.23f : .28f + .09f * i;
            float peak = .13f + .033f * i;
            var offset = new Vector3(facing * throwX * t, .024f + 4 * peak * t * (1 - t));
            float scale = (.045f + .008f * i) * height;
            Place(chip, floor + offset * height, new Vector2(scale, scale * 1.55f), facing * (29 + t * 102 - 33 * i));
            chip.color = new Color(.74f,.75f,.72f, 1 - Ease((t - .67f) / .33f));
        }
    }

    void LightCastingHand()
    {
        if (!rig.TryGetCastingPalm(out var patch, out var center, out float sign))
        {
            palm.enabled = false;
            return;
        }
        if (ignition < 0f) ignition = Time.time;
        float age = Time.time - ignition;
        float strength = Ease(age / .16f);
        if (Current == Beat.Return) strength *= 1 - Ease((Time.time - returnAt) / .14f);
        palm.enabled = strength > .005f;
        if (!palm.enabled) return;
        palm.sprite = patch;
        Place(palm, center, new Vector2(sign * height, height), 0);
        var rect = patch.textureRect;
        var tex = patch.texture;
        properties.SetVector("_Patch", new Vector4(rect.x / tex.width, rect.y / tex.height,
            tex.width / rect.width, tex.height / rect.height));
        properties.SetFloat("_Heat", strength);
        properties.SetFloat("_Age", age);
        palm.SetPropertyBlock(properties);
    }

    void FrameShot(float age)
    {
        if (!shot || originalSize <= 0f) return;
        const float approach = DuelSwordRig.RiseStartFrame / (float)DuelSwordRig.MotionFps;
        float close = age < approach ? Ease(age / approach) : 1f - Ease(Mathf.InverseLerp(approach, shotDuration, age));
        shot.orthographicSize = Mathf.Lerp(originalSize, closeSize, close);
        shot.transform.position = Vector3.Lerp(cameraStart, closeCenter, close);
    }

    public void Finish()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnDisable()
    {
        // GameFlow pauses individual behaviours while their stage stays active.
        if (!gameObject.activeInHierarchy) RestoreCamera();
    }

    void OnDestroy() => RestoreCamera();

    void RestoreCamera()
    {
        if (Current == Beat.Dormant) return;
        if (shot != null && originalSize > 0)
        {
            shot.transform.position = cameraStart;
            shot.orthographicSize = originalSize;
        }
        if (rig != null) { rig.SteelReflection(0, 0); rig.Moonlight(0f); }
        if (shake != null) shake.enabled = true;
        Current = Beat.Dormant;
    }
}
