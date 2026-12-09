using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Plays the victory dance on the live arena floor using unscaled time.</summary>
public sealed class VictoryCutscene : MonoBehaviour
{
    const int Columns = 12, Rows = 10;
    const int FramesPerSecond = 60, PageCount = 6;
    const int FramesPerPage = Columns * Rows;
    const float Duration = PageCount * FramesPerPage / (float)FramesPerSecond;
    const float PushInDuration = 1.12f, PullbackDuration = .96f;
    static readonly int[] SourceAtTick = BuildDanceTiming();
    readonly List<Renderer> hidden = new List<Renderer>();
    Sprite[] frames;
    SpriteRenderer dancer;
    VictoryDanceInsert cutaways;
    Camera shot;
    CameraShake shake;
    Vector3 originalCamera, closeCamera, startFeet, floorFeet;
    float originalSize, closeSize;
    double startTime;
    Text hint;
    AudioSource music;
    public bool IsFinished { get; private set; }

    static int[] BuildDanceTiming()
    {
        // Inclusive source cel numbers, counted across the six atlases in reading order.
        Vector2Int[] cuts =
        {
            new(43, 45), new(58, 64), new(100, 103), new(149, 153),
            new(170, 175), new(191, 194), new(216, 220), new(238, 242),
            new(249, 252), new(267, 268), new(294, 296), new(307, 317),
            new(328, 331), new(369, 374), new(416, 418), new(431, 435),
            new(442, 445), new(473, 474), new(489, 494), new(504, 508),
            new(517, 519), new(534, 539), new(549, 551), new(557, 558),
            new(575, 583), new(589, 598), new(617, 622), new(637, 640),
            new(644, 646), new(660, 662), new(675, 679),
        };
        var timing = new int[PageCount * FramesPerPage];
        for (int tick = 0; tick < timing.Length; tick++) timing[tick] = tick;

        // Spread each removed span across its nearby clean drawings. The endpoints stay on beat.
        const int margin = 8;
        for (int i = 0; i < cuts.Length; i++)
        {
            int first = cuts[i].x;
            int last = cuts[i].y;
            int start = Mathf.Max(0, first - margin);
            int end = Mathf.Min(timing.Length - 1, last + margin);
            if (i > 0) start = Mathf.Max(start, (cuts[i - 1].y + first) / 2 + 1);
            if (i + 1 < cuts.Length) end = Mathf.Min(end, (last + cuts[i + 1].x) / 2);

            int removed = last - first + 1;
            int span = end - start;
            for (int tick = start; tick <= end; tick++)
            {
                int source = start + ((tick - start) * (span - removed) + span / 2) / span;
                timing[tick] = source < first ? source : source + removed;
            }
        }
        return timing;
    }

    // Begin loading all pages during the boss death animation so no frame boundary waits for disk.
    public static ResourceRequest[] LoadAtlases()
    {
        var pages = new ResourceRequest[PageCount + VictoryDanceInsert.PaintingCount];
        for (int i = 0; i < PageCount; i++)
        {
            string suffix = i == 0 ? "" : (i + 1).ToString();
            pages[i] = Resources.LoadAsync<Texture2D>("Cutscenes/WandererVictory" + suffix);
        }
        VictoryDanceInsert.RequestPaintings(pages, PageCount);
        return pages;
    }

    public static VictoryCutscene Play(GameObject stage, Font font, ResourceRequest[] pages)
    {
        var actor = stage != null ? stage.GetComponentInChildren<PlayerAnimator>() : null;
        var camera = Camera.main;
        if (actor == null || actor.visual == null || camera == null || !camera.orthographic) return null;
        if (pages == null || pages.Length < PageCount) return null;
        for (int i = 0; i < PageCount; i++)
            if (!(pages[i]?.asset is Texture2D)) return null;
        var take = new GameObject("Victory Cutscene").AddComponent<VictoryCutscene>();
        take.Begin(actor, camera, pages, font);
        return take;
    }

    void Begin(PlayerAnimator actor, Camera camera, ResourceRequest[] pages, Font font)
    {
        shot = camera;
        shake = shot.GetComponent<CameraShake>();
        if (shake != null && shake.enabled) shake.enabled = false;
        else shake = null;
        originalCamera = shot.transform.position;
        originalSize = shot.orthographicSize;

        var source = actor.visual;
        var body = actor.GetComponent<Collider2D>();
        startFeet = new Vector3(actor.transform.position.x, body != null ? body.bounds.min.y : source.bounds.min.y, source.transform.position.z);
        floorFeet = startFeet;
        // An arrow can win mid-jump. Land the dancer on the nearest solid surface.
        foreach (var hit in Physics2D.RaycastAll(startFeet + Vector3.up * .08f, Vector2.down, originalSize * 2f))
        {
            if (hit.collider.isTrigger || hit.normal.y < .65f || hit.collider.transform.IsChildOf(actor.transform)) continue;
            if (hit.rigidbody != null && hit.rigidbody.bodyType != RigidbodyType2D.Static) continue;
            floorFeet.y = hit.point.y;
            break;
        }
        float height = actor.idleSprite != null ? actor.idleSprite.bounds.size.y * Mathf.Abs(actor.transform.lossyScale.y) : source.bounds.size.y;
        height = Mathf.Max(.1f, height);
        // Frame a standing dancer at roughly 28% of the screen height, feet near the lower third.
        closeSize = Mathf.Min(originalSize, height * 1.8f);
        float margin = (originalSize - closeSize) * shot.aspect;
        closeCamera = new Vector3(Mathf.Clamp(floorFeet.x, originalCamera.x - margin, originalCamera.x + margin),
            floorFeet.y + closeSize * .38f, originalCamera.z);

        foreach (var item in actor.GetComponentsInChildren<Renderer>(true))
        {
            if (item.forceRenderingOff) continue;
            hidden.Add(item);
            item.forceRenderingOff = true;
        }
        dancer = gameObject.AddComponent<SpriteRenderer>();
        dancer.sharedMaterial = source.sharedMaterial;
        dancer.sortingLayerID = source.sortingLayerID;
        dancer.sortingOrder = source.sortingOrder;
        // Common foot pivot and drawing scale keep weight shifts and bent knees intact.
        frames = new Sprite[PageCount * FramesPerPage];
        var pivot = new Vector2(.5f, 8f / 352f);
        foreach (int sourceFrame in SourceAtTick)
        {
            if (frames[sourceFrame] != null) continue;
            var atlas = (Texture2D)pages[sourceFrame / FramesPerPage].asset;
            int cell = sourceFrame % FramesPerPage;
            int w = atlas.width / Columns, h = atlas.height / Rows;
            float pixelsPerUnit = h * (326f / 352f) / height;
            var rect = new Rect(cell % Columns * w, (Rows - 1 - cell / Columns) * h, w, h);
            frames[sourceFrame] = Sprite.Create(atlas, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
        dancer.sprite = frames[0];
        cutaways = VictoryDanceInsert.Create(transform, dancer, pages, PageCount);
        transform.position = startFeet;
        BuildHint(font);
        var beat = Resources.Load<AudioClip>("Cutscenes/VictoryGroove");
        if (beat != null)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.clip = beat;
            music.volume = SoundManager.MusicVolume;
            music.Play();
        }
        startTime = Time.unscaledTimeAsDouble;
    }

    void BuildHint(Font font)
    {
        var overlay = new GameObject("Skip", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var label = new GameObject("Skip Hint", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(overlay.transform, false);
        hint = label.GetComponent<Text>();
        hint.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hint.text = "Press any key to skip";
        hint.fontSize = 22;
        hint.alignment = TextAnchor.LowerRight;
        hint.raycastTarget = false;
        hint.color = new Color(.86f, .81f, .69f, 0);
        var rect = hint.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.right;
        rect.anchoredPosition = new Vector2(-32f, 22f);
        rect.sizeDelta = new Vector2(360, 50);
    }

    void LateUpdate()
    {
        if (IsFinished) return;
        float t = (float)(Time.unscaledTimeAsDouble - startTime);
        if (shot == null || t >= Duration || (t >= .4f && SkipPressed())) { Finish(); return; }
        Sample(t);
    }

    void Sample(float t)
    {
        int tick = Mathf.Clamp((int)(t * FramesPerSecond), 0, SourceAtTick.Length - 1);
        dancer.sprite = frames[SourceAtTick[tick]];
        transform.position = Vector3.Lerp(startFeet, floorFeet, Mathf.SmoothStep(0, 1, t / .45f));
        float zoom = Mathf.SmoothStep(0, 1, t / PushInDuration) * (1f - Mathf.SmoothStep(0, 1, (t - (Duration - PullbackDuration)) / PullbackDuration));
        shot.orthographicSize = Mathf.Lerp(originalSize, closeSize, zoom);
        shot.transform.position = Vector3.Lerp(originalCamera, closeCamera, zoom);
        if (cutaways != null) cutaways.Sample(shot, t);
        var tint = hint.color;
        tint.a = .78f * Mathf.Clamp01((t - .85f) / .35f);
        hint.color = tint;
    }

    static bool SkipPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
        var pad = Gamepad.current;
        return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
            pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.startButton.wasPressedThisFrame ||
            pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame);
    }

    public void Finish()
    {
        Restore();
        Destroy(gameObject);
    }

    void Restore()
    {
        if (IsFinished) return;
        IsFinished = true;
        if (shot != null) { shot.orthographicSize = originalSize; shot.transform.position = originalCamera; }
        if (shake != null) shake.enabled = true;
        foreach (var item in hidden) if (item != null) item.forceRenderingOff = false;
        if (dancer != null) dancer.enabled = false;
        if (cutaways != null) cutaways.gameObject.SetActive(false);
        if (hint != null) hint.enabled = false;
        if (music != null) music.Stop();
        if (frames != null) foreach (var frame in frames) if (frame != null) Destroy(frame);
    }

    void OnDestroy() => Restore();
}
