using UnityEngine;

// A world-space projection anchored to the stone, with the final wisp anchored to the casting hand.
internal sealed class DuelAwakeningFx : MonoBehaviour
{
    internal enum Beat { Dormant, Answer, Grip, Release, Return }
    internal Beat Current { get; private set; }
    internal const float Pullback = .52f;
    static Sprite[] ink;
    static Sprite slate;
    static Material pigment;
    static AudioClip stone;
    readonly SpriteRenderer[] rose = new SpriteRenderer[4];
    readonly SpriteRenderer[] splinters = new SpriteRenderer[6];
    readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
    SpriteRenderer seal, dust, ribbon;
    DuelSwordRig rig;
    Camera shot;
    CameraShake shake;
    Vector3 floor, cameraStart;
    float start, gripAt, releaseAt, returnAt, originalSize, facing, height;
    int layer, order;
    static float Ease(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

    public static void Preload()
    {
        if (ink != null) return;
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
        // Isolate the long piece of slate at the top of the dust painting.
        var chip = new Rect(size * (1 + 226f/512f), size * 266f/512f, size * 95f/512f, size * 239f/512f);
        slate = Sprite.Create(atlas, chip, Vector2.one * .5f, chip.width, 0, SpriteMeshType.FullRect);
    }

    public void Begin(DuelSwordRig sword, SpriteRenderer actor, Vector3 stonePoint, float direction)
    {
        rig = sword;
        floor = stonePoint;
        facing = direction;
        height = Mathf.Abs(actor.transform.lossyScale.y);
        layer = actor.sortingLayerID;
        order = actor.sortingOrder;
        for (int i = 0; i < rose.Length; i++) rose[i] = Layer("Rose tracery", 0, -2);
        seal = Layer("Seal in the stone", 1, -1);
        ribbon = Layer("Left-hand ember", 2, 3);
        dust = Layer("Scattered slate", 3, 3);
        for (int i = 0; i < splinters.Length; i++)
        {
            var chip = Layer("Loose slate", 3, 2);
            chip.sprite = slate;
            chip.enabled = false;
            splinters[i] = chip;
        }
        shot = Camera.main;
        if (shot != null && shot.orthographic)
        {
            shake = shot.GetComponent<CameraShake>();
            if (shake != null && shake.enabled) shake.enabled = false;
            else shake = null;
            originalSize = shot.orthographicSize;
            cameraStart = shot.transform.position;
        }
        start = Time.time;
        Current = Beat.Answer;
        LateUpdate();
    }

    SpriteRenderer Layer(string label, int cell, int offset)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ink[cell];
        sr.sharedMaterial = pigment;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order + offset;
        return sr;
    }

    public void Grip()
    {
        gripAt = Time.time;
        Current = Beat.Grip;
    }

    public void Release()
    {
        releaseAt = Time.time;
        Current = Beat.Release;
        SoundManager.Play(stone, .76f);
    }

    public void ReturnToCombat()
    {
        returnAt = Time.time;
        Current = Beat.Return;
    }

    void Draw(SpriteRenderer sr, Vector3 pos, Vector2 size, float angle, float alpha, int mode, float reveal, int section = 0)
    {
        sr.enabled = alpha > .008f;
        if (!sr.enabled) return;
        sr.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
        var parentScale = transform.lossyScale;
        sr.transform.localScale = new Vector3(size.x / parentScale.x, size.y / parentScale.y, 1);
        sr.color = new Color(1, 1, 1, Mathf.Clamp01(alpha));
        sr.GetPropertyBlock(properties);
        properties.SetFloat("_Mode",mode);
        properties.SetFloat("_Section",section);
        properties.SetFloat("_Reveal",Mathf.Clamp01(reveal));
        sr.SetPropertyBlock(properties);
    }

    void LateUpdate()
    {
        if (Current == Beat.Dormant) return;
        float age = Time.time - start;
        bool held = Current >= Beat.Grip, freed = Current >= Beat.Release;
        float grip = held ? Ease((Time.time - gripAt) / .24f) : 0;
        float after = freed ? Mathf.Max(0,Time.time - releaseAt) : 0;
        float burst = 1 - Mathf.Exp(-6 * after);
        float clear = Current == Beat.Return ? 1 - Ease((Time.time - returnAt) / Pullback) : 1;

        Vector3 center = floor + Vector3.up * (1.34f * height);
        float diameter = (1.85f + .38f * Ease(age / .72f) - .19f * grip) * height;
        for (int i = 0; i < rose.Length; i++)
        {
            float azimuth = (45 + i * 90) * Mathf.Deg2Rad;
            var outward = new Vector3(Mathf.Sin(azimuth), Mathf.Cos(azimuth), 0);
            var drift = outward * (burst * .42f * height) + Vector3.up * (.16f * burst);
            float twist = facing * (5 - 8 * Ease(age / 1.2f) + (i % 2 == 0 ? 14 : -10) * burst);
            Draw(rose[i], center + drift, Vector2.one * diameter, twist,
                (.76f + .24f * grip) * (1 - Ease(after / .55f)) * clear, 0, (age - .10f) / .71f, i);
        }
        float width = (1.60f + .68f * Ease(age / .7f) + .45f * burst) * height;
        Draw(seal, floor + Vector3.up * (.045f * height), new Vector2(width, .31f * height), 0,
            (1 - Ease(after / .72f)) * clear, 1, age / .50f);

        if (freed)
        {
            ScatterSlate(after, clear);
            float fan = Ease(after / .31f);
            float plumeHeight = (.12f + .69f * fan) * height;
            Draw(dust, floor + Vector3.up * (plumeHeight * .48f), new Vector2((.55f + fan * 1.63f) * height, plumeHeight), 0,
                (1 - Ease((after - .08f) / .44f)) * clear, 3, 1);
            float collect = Ease((after - .06f) / .40f);
            Vector3 source = Vector3.Lerp(rig.Tip, rig.CastingHand, collect);
            float curl = Mathf.Lerp(.97f,.48f,collect) * height;
            Draw(ribbon, source, new Vector2(curl * .94f, curl), facing * (20 - 74 * collect - after * 12),
                Ease(after / .10f) * (1 - Ease((after - .39f) / .47f)) * clear, 2, after / .23f);
        }
        else dust.enabled = ribbon.enabled = false;
        FrameShot(age, after, clear);
    }

    void ScatterSlate(float after, float clear)
    {
        // Pairs travel different distances and drop back into the seam under gravity.
        for (int i = 0; i < splinters.Length; i++)
        {
            int pair = i / 2;
            float t = Mathf.Clamp01((after - pair * .021f) / (.42f + pair * .065f));
            float side = i % 2 == 0 ? -1 : 1;
            float x = side * (.08f + t * (.72f + pair * .26f));
            float y = (.86f + .14f * (i % 3)) * 4 * t * (1 - t);
            float width = (.072f + .012f * (i % 3)) * height;
            Draw(splinters[i], floor + new Vector3(x, y + .04f, 0) * height,
                Vector2.one * width, side * (24 + 131 * t + 37 * pair),
                Ease(t / .08f) * (1 - Ease((t - .62f) / .38f)) * clear, 3, 1);
        }
    }

    void FrameShot(float age, float after, float clear)
    {
        if (shot == null || originalSize <= 0) return;
        float mix = Ease(age / .95f) * clear;
        float size = Mathf.Lerp(originalSize, Mathf.Min(originalSize, Mathf.Max(originalSize * .55f,height * 1.85f)), mix);
        Vector3 target = floor + Vector3.up * (height * 1.04f);
        float margin = originalSize - size;
        Vector3 pos = Vector3.Lerp(cameraStart, target, mix);
        pos.x = Mathf.Clamp(pos.x, cameraStart.x - margin * shot.aspect, cameraStart.x + margin * shot.aspect);
        pos.y = Mathf.Clamp(pos.y, cameraStart.y - margin, cameraStart.y + margin);
        pos.z = cameraStart.z;
        if (after > 0 && after < .16f)
            pos.y += .044f * Mathf.Sin(after * 67) * (1 - Ease(after / .16f)) * (shake == null ? 0 : shake.intensity);
        shot.orthographicSize = size;
        shot.transform.position = pos;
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
        if (shake != null) shake.enabled = true;
        Current = Beat.Dormant;
    }
}
