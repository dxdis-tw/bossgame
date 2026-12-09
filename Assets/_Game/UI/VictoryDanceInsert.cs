using UnityEngine;

// Illustrated cutaways use the dance's unscaled clock, including when gameplay is paused.
internal sealed class VictoryDanceInsert : MonoBehaviour
{
    MeshRenderer panel;
    Material ink;
    Mesh canvas;
    // Shared order for preloading and playback. Focus is in bottom-left texture coordinates.
    static readonly (string name, float start, float end, Vector2 focus)[] Shots =
    {
        ("VictoryFootwork", 2.52f, 3.55f, new Vector2(.53f, .24f)),
        ("VictoryTurn",     6.83f, 7.94f, new Vector2(.44f, .61f)),
        ("VictorySalute",   9.45f, 11.57f, new Vector2(.45f, .68f))
    };
    readonly Texture2D[] paintings = new Texture2D[Shots.Length];
    internal static int PaintingCount => Shots.Length;

    internal static void RequestPaintings(ResourceRequest[] assets, int offset)
    {
        for (int i = 0; i < Shots.Length; i++)
            assets[offset + i] = Resources.LoadAsync<Texture2D>("Cutscenes/" + Shots[i].name);
    }

    internal static VictoryDanceInsert Create(Transform owner, SpriteRenderer dancer, ResourceRequest[] assets, int offset)
    {
        var shader = Resources.Load<Shader>("VictoryDanceInsert");
        if (shader == null || !shader.isSupported) return null;

        var child = new GameObject("Victory dance cutaways");
        child.layer = dancer.gameObject.layer;
        child.transform.SetParent(owner, false);
        var insert = child.AddComponent<VictoryDanceInsert>();
        for (int i = 0; i < Shots.Length && offset + i < assets.Length; i++)
            insert.paintings[i] = assets[offset + i]?.asset as Texture2D;
        insert.ink = new Material(shader);

        insert.canvas = new Mesh { name = "Victory cutaway canvas" };
        insert.canvas.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f),
            new Vector3(-.5f, .5f), new Vector3(.5f, .5f) };
        insert.canvas.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
        insert.canvas.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        child.AddComponent<MeshFilter>().sharedMesh = insert.canvas;
        insert.panel = child.AddComponent<MeshRenderer>();
        insert.panel.sharedMaterial = insert.ink;
        insert.panel.sortingLayerID = dancer.sortingLayerID;
        insert.panel.sortingOrder = short.MaxValue;
        insert.panel.enabled = false;
        return insert;
    }

    internal void Sample(Camera shot, float t)
    {
        const float barSize = .11f; // Same aperture as the boss's phase-two paintings.
        float bars = barSize * Mathf.SmoothStep(0f, 1f, (t - .18f) / .65f) *
            Mathf.SmoothStep(0f, 1f, (12f - t) / .48f);
        panel.enabled = bars > 0f;
        if (!panel.enabled) return;

        float viewHeight = 2f * shot.orthographicSize;
        transform.SetPositionAndRotation(shot.transform.position + shot.transform.forward *
            (shot.nearClipPlane + .15f), shot.transform.rotation);
        transform.localScale = new Vector3(viewHeight * shot.aspect, viewHeight, 1f);
        float exposure = 0f;
        for (int i = 0; i < Shots.Length; i++)
        {
            var cue = Shots[i];
            var art = paintings[i];
            if (art == null || t <= cue.start || t >= cue.end) continue;

            float progress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(cue.start, cue.end, t));
            exposure = Mathf.Min(Mathf.Clamp01((t - cue.start) / .22f), Mathf.Clamp01((cue.end - t) / .24f));
            float windowAspect = shot.aspect / (1f - 2f * bars);
            float ratio = windowAspect * art.height / art.width;
            var crop = new Vector2(Mathf.Min(1f, ratio), Mathf.Min(1f, 1f / ratio)) / (1f + .035f * progress);
            // A pivoted crop follows the painted subject without stretching the frame.
            var origin = Vector2.Scale(Vector2.one - crop, cue.focus);
            ink.SetTexture("_Drawing", art);
            ink.SetVector("_Crop", new Vector4(origin.x, origin.y, crop.x, crop.y));
            break;
        }
        ink.SetVector("_Aperture", new Vector4(bars, exposure, 0f, 0f));
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas);
        if (ink != null) Destroy(ink);
    }
}
