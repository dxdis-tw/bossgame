using UnityEngine;

internal sealed class RisingCutEffects : MonoBehaviour
{
    SpriteRenderer plane;
    TrailRenderer edge;
    Material material, edgeMaterial;
    Sprite quad;
    Vector2 start, end;
    float since;
    int stoneOrder, contactOrder;
    public bool HasBackdrop { get; private set; }
    public bool Broken { get; private set; }

    public static RisingCutEffects Create(SpriteRenderer body)
    {
        var root = new GameObject("Rising cut");
        root.transform.SetParent(body.transform.parent, false);
        var effect = root.AddComponent<RisingCutEffects>();
        var surface = new GameObject("Displaced arcade stone");
        surface.transform.SetParent(root.transform, false);
        effect.plane = surface.AddComponent<SpriteRenderer>();
        effect.plane.sortingLayerID = body.sortingLayerID;
        effect.stoneOrder = body.sortingOrder - 3;
        effect.contactOrder = Mathf.Max(body.sortingOrder + 6, 30);
        var texture = Texture2D.whiteTexture;
        effect.quad = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0, .5f), texture.width, 0, SpriteMeshType.FullRect);
        effect.plane.sprite = effect.quad;
        effect.material = new Material(Resources.Load<Shader>("DuelTrial/RisingCut"));
        effect.plane.sharedMaterial = effect.material;
        for (var parent = body.transform.parent; parent; parent = parent.parent)
        {
            var art = parent.Find("Arena Backdrop");
            if (!art || !art.TryGetComponent<SpriteRenderer>(out var backdrop) || !backdrop.sprite) continue;
            var sprite = backdrop.sprite;
            var image = sprite.texture;
            var scale = art.lossyScale;
            var uv = new Vector2(sprite.pixelsPerUnit / (scale.x * image.width), sprite.pixelsPerUnit / (scale.y * image.height));
            var offset = sprite.rect.position + sprite.pivot;
            effect.material.SetTexture("_Backdrop", image);
            effect.material.SetColor("_SceneTint", backdrop.color);
            effect.material.SetVector("_SceneUV", new Vector4(uv.x, uv.y, offset.x / image.width - art.position.x * uv.x, offset.y / image.height - art.position.y * uv.y));
            effect.HasBackdrop = effect.material.shader.isSupported;
            effect.material.SetFloat("_HasBackdrop", 1);
            break;
        }
        var tip = new GameObject("Silver edge");
        tip.transform.SetParent(root.transform, false);
        effect.edge = tip.AddComponent<TrailRenderer>();
        effect.edgeMaterial = new Material(Shader.Find("Sprites/Default"));
        effect.edge.sharedMaterial = effect.edgeMaterial;
        effect.edge.sortingLayerID = body.sortingLayerID;
        effect.edge.sortingOrder = body.sortingOrder + 3;
        effect.edge.time = .078f;
        effect.edge.minVertexDistance = .02f;
        effect.edge.startWidth = .064f; effect.edge.endWidth = .006f;
        effect.edge.startColor = new Color(.84f,.93f,1,.95f);
        effect.edge.endColor = new Color(.56f,.67f,.83f,0);
        effect.edge.emitting = false;
        effect.Clear();
        return effect;
    }

    public void Arm(Vector2 a, Vector2 b) { Clear(); start = a; end = b; }
    public void Trace(Vector2 tip) { edge.AddPosition(tip); }
    public void Split() { Show(end); }
    public void BreakAt(Vector2 contact) { Broken = true; Show(contact); edge.Clear(); }
    void Show(Vector2 endpoint)
    {
        Vector2 line = endpoint - start;
        float length = Mathf.Max(.02f, line.magnitude);
        Vector2 axis = line / length;
        plane.transform.SetPositionAndRotation(start, Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg));
        var scale = transform.lossyScale;
        plane.transform.localScale = new Vector3((length+.9f)/scale.x, 2.6f/scale.y, 1);
        material.SetVector("_Stroke", new Vector4(length, axis.x, axis.y, Broken ? 1 : 0));
        plane.sortingOrder = Broken ? contactOrder : stoneOrder;
        since = Time.time;
        material.SetFloat("_Age", 0);
        plane.enabled = true;
    }
    void LateUpdate()
    {
        if (!plane.enabled) return;
        float age = Time.time - since;
        material.SetFloat("_Age", age);
        if (age >= (Broken ? .29f : .47f)) Clear();
    }
    public void Clear() { Broken = false; plane.enabled = false; edge.Clear(); }
    void OnDestroy() { Destroy(quad); Destroy(material); Destroy(edgeMaterial); }
}
