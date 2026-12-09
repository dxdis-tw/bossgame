using UnityEngine;

// Illustrated cutaways use the dance's unscaled clock, including when gameplay is paused.
internal sealed class VictoryDanceInsert : MonoBehaviour
{
    MeshRenderer panel;
    Material ink;
    Mesh canvas;
    Texture boots, portrait;

    internal static VictoryDanceInsert Create(Transform owner, GameObject stage, PlayerAnimator actor, SpriteRenderer dancer)
    {
        var backdrop = stage.transform.Find("Arena Backdrop")?.GetComponent<SpriteRenderer>();
        var shader = Resources.Load<Shader>("VictoryDanceInsert");
        if (shader == null || !shader.isSupported || backdrop == null || backdrop.sprite == null ||
            actor.runSprite2 == null || actor.idleSprite == null) return null;

        var child = new GameObject("Victory dance cutaways");
        child.layer = dancer.gameObject.layer;
        child.transform.SetParent(owner, false);
        var insert = child.AddComponent<VictoryDanceInsert>();
        insert.boots = actor.runSprite2.texture;
        insert.portrait = actor.idleSprite.texture;
        insert.ink = new Material(shader);
        insert.ink.SetTexture("_Arcade", backdrop.sprite.texture);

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
        bool footwork = t < 8f;
        float start = footwork ? 6.95f : 9.48f;
        float end = footwork ? 7.64f : 10.67f;
        panel.enabled = t > start && t < end;
        if (!panel.enabled) return;

        float travel = Mathf.InverseLerp(start, end, t);
        float open = Mathf.SmoothStep(0f, 1f, (t - start) / .17f) *
            Mathf.SmoothStep(0f, 1f, (end - t) / .19f);
        float direction = footwork ? -1f : 1f;
        float viewHeight = 2f * shot.orthographicSize;
        transform.SetPositionAndRotation(shot.transform.position + shot.transform.forward *
            (shot.nearClipPlane + .15f), shot.transform.rotation);
        transform.localScale = new Vector3(viewHeight * shot.aspect, viewHeight, 1f);
        ink.SetTexture("_Drawing", footwork ? boots : portrait);
        // UV crops of the square source paintings, centered on the landing boot and hood.
        ink.SetVector("_Crop", footwork
            ? new Vector4(.49f, .175f, .81f, .48f)
            : new Vector4(.535f, .865f, .59f, .50f));
        ink.SetVector("_Shot", new Vector4(shot.aspect, open, travel, direction));
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas);
        if (ink != null) Destroy(ink);
    }
}
