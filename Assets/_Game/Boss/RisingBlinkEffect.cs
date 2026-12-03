using UnityEngine;

internal sealed class RisingBlinkEffect : MonoBehaviour
{
    readonly SpriteRenderer[] slits = new SpriteRenderer[2];
    readonly float[] births = new float[2];
    MaterialPropertyBlock properties;
    Sprite quad;
    AudioClip foldSound;
    public Material Silhouette { get; private set; }
    public bool Ready => Silhouette && Silhouette.shader.isSupported;

    void Awake()
    {
        properties = new MaterialPropertyBlock();
    }

    public static RisingBlinkEffect Create(SpriteRenderer actor)
    {
        var root = new GameObject("Rising cut blink");
        root.transform.SetParent(actor.transform.parent, false);
        var effect = root.AddComponent<RisingBlinkEffect>();
        effect.Silhouette = new Material(Resources.Load<Shader>("DuelTrial/BlinkFold"));
        effect.foldSound = Resources.Load<AudioClip>("DuelTrial/BlinkFoldSound");
        var tex = Texture2D.whiteTexture;
        effect.quad = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, 0), tex.width, 0, SpriteMeshType.FullRect);
        for (int i = 0; i < effect.slits.Length; i++)
        {
            var slit = new GameObject(i == 0 ? "Closing tear" : "Opening tear").AddComponent<SpriteRenderer>();
            slit.transform.SetParent(root.transform, false);
            slit.sprite = effect.quad;
            slit.sharedMaterial = effect.Silhouette;
            slit.sortingLayerID = actor.sortingLayerID;
            slit.sortingOrder = actor.sortingOrder + 3;
            slit.enabled = false;
            effect.slits[i] = slit;
        }
        return effect;
    }
    public void Fold(float x, float floor, float sign, float height, float amount)
    {
        Silhouette.SetVector("_Anchor", new Vector4(x, floor, sign, height));
        Silhouette.SetFloat("_Fold", amount);
    }
    public void Mark(float x, float floor, float sign, float height, bool arriving)
    {
        int index = arriving ? 1 : 0;
        var slit = slits[index];
        slit.transform.position = new Vector3(x, floor, transform.position.z);
        var scale = transform.lossyScale;
        slit.transform.localScale = new Vector3(2.4f / scale.x, height * 1.16f / scale.y, 1);
        properties.Clear();
        properties.SetVector("_Anchor", new Vector4(x, floor, sign, height));
        properties.SetFloat("_Mark", arriving ? 2 : 1);
        properties.SetFloat("_Age", 0);
        slit.SetPropertyBlock(properties);
        slit.enabled = true;
        births[index] = Time.time;
        if (!arriving) SoundManager.Play(foldSound, .62f);
    }
    void LateUpdate()
    {
        for (int i = 0; i < slits.Length; i++)
        {
            var slit = slits[i];
            if (!slit.enabled) continue;
            float t = (Time.time - births[i]) / (i == 0 ? .32f : .225f);
            if (t >= 1) { slit.enabled = false; continue; }
            slit.GetPropertyBlock(properties);
            properties.SetFloat("_Age", t);
            slit.SetPropertyBlock(properties);
        }
    }
    public void Clear() { foreach (var slit in slits) slit.enabled = false; }
    void OnDestroy() { Destroy(Silhouette); Destroy(quad); }
}
