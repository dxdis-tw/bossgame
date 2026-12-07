using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Presentation for projectiles fired under the arena's BossSpawn mount.
internal sealed class MoonfireArena : MonoBehaviour
{
    internal Sprite[] Gold, Blood;
    internal Material Light;
    Sprite[] breaks;
    Transform effects;
    bool childrenChanged = true;
    SpriteRenderer backdrop;
    Material heat, originalBackdrop;
    internal sealed class Wake
    {
        public Vector2 origin, tip, direction;
        public float speed, life, stopped = float.PositiveInfinity;
    }
    const int MaxWakes = 24;
    readonly List<Wake> wakes = new List<Wake>();
    readonly Vector4[] segments = new Vector4[MaxWakes], ages = new Vector4[MaxWakes];
    readonly List<Sprite> ownedSprites = new List<Sprite>();

    internal void Open(Transform stage)
    {
        Gold = LoadStrip("MoonlitGold", .84f);
        Blood = LoadStrip("BloodMoon", .86f);
        breaks = LoadStrip("CrescentBreak", .5f);
        Light = new Material(Resources.Load<Shader>("DuelTrial/MoonlightCut"));
        effects = new GameObject("Moonfire effects").transform;
        effects.SetParent(stage, false);
        backdrop = stage.Find("Arena Backdrop")?.GetComponent<SpriteRenderer>();
        if (!backdrop || !backdrop.sprite) return;
        var shader = Resources.Load<Shader>("Moonfire/ArenaHeatWake");
        if (!shader || !shader.isSupported) return;
        originalBackdrop = backdrop.sharedMaterial;
        heat = new Material(shader);
        Vector2 size = backdrop.bounds.size;
        var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(backdrop.sprite);
        heat.SetVector("_WorldToUV", new Vector4((uv.z - uv.x) / size.x, (uv.w - uv.y) / size.y, 0, 0));
    }

    Sprite[] LoadStrip(string key, float pivotX)
    {
        var texture = Resources.Load<Texture2D>("Moonfire/" + key);
        var strip = new Sprite[6];
        int width = texture.width / 3, height = texture.height / 2;
        for (int i = 0; i < strip.Length; i++)
        {
            var rect = new Rect((i % 3) * width, (1 - i / 3) * height, width, height);
            strip[i] = Sprite.Create(texture, rect, new Vector2(pivotX, .5f), width, 0, SpriteMeshType.FullRect);
            ownedSprites.Add(strip[i]);
        }
        return strip;
    }

    void OnTransformChildrenChanged() => childrenChanged = true;
    void FixedUpdate() => BindNewBullets();

    void BindNewBullets()
    {
        if (!childrenChanged || !Light) return;
        childrenChanged = false;
        // The spawner parents a new object before adding its Rigidbody and BossBullet.
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = transform.GetChild(i);
            if (child.TryGetComponent<BossBullet>(out var shot) && !child.TryGetComponent<MoonfireFlight>(out _))
                child.gameObject.AddComponent<MoonfireFlight>().Bind(this, shot);
        }
    }

    internal Wake BeginWake(Vector2 tip, Vector2 velocity, bool gold)
    {
        var wake = new Wake { origin = tip, tip = tip, speed = velocity.magnitude, direction = velocity.normalized,
                              life = gold ? .24f : .29f };
        if (wakes.Count == MaxWakes) wakes.RemoveAt(0);
        wakes.Add(wake);
        return wake;
    }

    void LateUpdate()
    {
        BindNewBullets();
        for (int i = wakes.Count - 1; i >= 0; i--)
            if (Time.time - wakes[i].stopped >= wakes[i].life) wakes.RemoveAt(i);
        if (!heat || !backdrop) return;
        if (wakes.Count == 0)
        {
            if (backdrop.sharedMaterial == heat) backdrop.sharedMaterial = originalBackdrop;
            return;
        }
        for (int i = 0; i < wakes.Count; i++)
        {
            var w = wakes[i];
            segments[i] = new Vector4(w.tip.x, w.tip.y, w.direction.x, w.direction.y);
            ages[i] = new Vector4(Mathf.Max(0f, Time.time - w.stopped), w.life, w.speed,
                                  Vector2.Distance(w.origin, w.tip));
        }
        heat.SetInt("_WakeCount", wakes.Count);
        heat.SetFloat("_WakeTime", Time.time);
        heat.SetVectorArray("_Segments", segments);
        heat.SetVectorArray("_Ages", ages);
        if (backdrop.sharedMaterial != heat) backdrop.sharedMaterial = heat;
    }

    internal void BreakAt(Vector3 point, Color tint, int layer, int order)
    {
        if (isActiveAndEnabled && effects && effects.gameObject.activeInHierarchy)
            StartCoroutine(PlayBreak(point, tint, layer, order));
    }

    IEnumerator PlayBreak(Vector3 at, Color tint, int layer, int order)
    {
        var sr = new GameObject("Moonfire crescent").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(effects, true);
        sr.transform.position = at;
        sr.transform.localScale = Vector3.one * 1.65f;
        sr.sharedMaterial = Light;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order + 2;
        sr.color = tint;
        float began = Time.time;
        int frame;
        while ((frame = (int)((Time.time - began) * 20f)) < breaks.Length)
        {
            sr.sprite = breaks[frame];
            yield return null;
        }
        Destroy(sr.gameObject);
    }

    void OnDestroy()
    {
        if (backdrop && backdrop.sharedMaterial == heat) backdrop.sharedMaterial = originalBackdrop;
        if (effects) Destroy(effects.gameObject);
        foreach (var s in ownedSprites) Destroy(s);
        if (heat) Destroy(heat);
        if (Light) Destroy(Light);
    }
}
