using UnityEngine;

// The displaced image samples the same painting as the active arena. The silver edge
// is a separate pass so the thread remains legible in front of both combatants.
internal sealed class SilverThreadDisplay
{
    readonly GameObject root;
    readonly Material ink;
    readonly SpriteRenderer field, edge;
    readonly MaterialPropertyBlock parameters = new MaterialPropertyBlock();
    readonly AudioClip drawSound, snapSound;
    readonly Sprite fallback;
    public float Left { get; private set; }
    public float Right { get; private set; }
    public float Elapsed { get; private set; } = -1;
    public float Height { get; private set; }
    public bool Ready => field && ink.shader.isSupported && !fallback;

    public SilverThreadDisplay(SpriteRenderer actor)
    {
        SpriteRenderer art = null;
        for (var parent=actor.transform.parent; parent && !art; parent=parent.parent)
        {
            var node = parent.Find("Arena Backdrop");
            if (node) node.TryGetComponent(out art);
        }
        root = new GameObject("Silver thread across the arcade");
        root.transform.SetParent(art ? art.transform : actor.transform.parent, false);
        ink = new Material(Resources.Load<Shader>("DuelTrial/SilverThread"));
        Sprite sprite;
        if (art && art.sprite)
        {
            sprite = art.sprite;
            var bounds = art.bounds;
            Left = bounds.min.x; Right = bounds.max.x;
            ink.SetVector("_WorldUV", new Vector4(sprite.rect.width / sprite.texture.width / bounds.size.x,
                sprite.rect.height / sprite.texture.height / bounds.size.y, 0, 0));
            ink.SetColor("_StoneTint",art.color);
        }
        else
        {
            var tex=Texture2D.whiteTexture;
            fallback=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.width,0,SpriteMeshType.FullRect);
            sprite=fallback;
            root.transform.position=new Vector3(actor.transform.position.x,actor.transform.position.y,0);
            root.transform.localScale=new Vector3(80,25,1);
            Left=root.transform.position.x-40; Right=Left+80;
        }
        ink.SetVector("_Arena",new Vector4(Left,Right,0,0));
        field = Layer("Split pillars", sprite, art?art.sortingLayerID:actor.sortingLayerID, art?art.sortingOrder+1:actor.sortingOrder-4);
        edge = Layer("Suspended dust and silver edge", sprite, actor.sortingLayerID, Mathf.Max(26,actor.sortingOrder+5));
        parameters.SetFloat("_Foreground",1);
        edge.SetPropertyBlock(parameters);
        drawSound=Resources.Load<AudioClip>("DuelTrial/SilverDraw");
        snapSound=Resources.Load<AudioClip>("DuelTrial/SilverSnap");
        Clear();
    }
    SpriteRenderer Layer(string name, Sprite sprite, int layer, int order)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root.transform,false);
        var sr=child.AddComponent<SpriteRenderer>();
        sr.sprite=sprite; sr.sharedMaterial=ink; sr.sortingLayerID=layer; sr.sortingOrder=order;
        return sr;
    }
    public void Begin()
    {
        field.enabled=!fallback; edge.enabled=true;
        SoundManager.Play(drawSound,.64f);
    }
    public void Show(float time, float targetX, float height, Vector3 fingers, float facing, float locked, float snap)
    {
        Elapsed=time; Height=height;
        ink.SetVector("_Cue",new Vector4(time,locked,snap,facing));
        ink.SetVector("_Marks",new Vector4(fingers.x,fingers.y,targetX,height));
    }
    public bool Reflected { get; private set; }
    public void Reflect(Vector2 contact, float age)
    {
        Reflected=true;
        edge.enabled=true;
        ink.SetVector("_Return", new Vector4(contact.x,contact.y,age,1));
    }
    public void Snap() => SoundManager.Play(snapSound,.84f);
    public void Clear()
    {
        ink.SetVector("_Return", Vector4.zero);
        Reflected=false; field.enabled=false; edge.enabled=false; Elapsed=-1;
    }
    public void Dispose()
    {
        Object.Destroy(root); Object.Destroy(ink);
        if (fallback) Object.Destroy(fallback);
    }
}
