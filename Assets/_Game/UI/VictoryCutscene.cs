using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Plays the victory dance on the live arena floor using unscaled time.</summary>
public sealed class VictoryCutscene : MonoBehaviour
{
    const int Columns = 12, Rows = 8, FramesPerSecond = 24;
    const float Duration = Columns * Rows / (float)FramesPerSecond;
    readonly List<Renderer> hidden = new List<Renderer>();
    Sprite[] frames;
    SpriteRenderer dancer;
    Camera shot;
    CameraShake shake;
    Vector3 originalCamera, closeCamera, startFeet, floorFeet;
    float originalSize, closeSize, startTime;
    Text hint;
    AudioSource music;
    public bool IsFinished { get; private set; }

    public static VictoryCutscene Play(GameObject stage, Font font)
    {
        var actor = stage != null ? stage.GetComponentInChildren<PlayerAnimator>() : null;
        var camera = Camera.main;
        if (actor == null || actor.visual == null || camera == null || !camera.orthographic) return null;
        var atlas = Resources.Load<Texture2D>("Cutscenes/WandererVictory");
        if (atlas == null) return null;
        var take = new GameObject("Victory Cutscene").AddComponent<VictoryCutscene>();
        take.Begin(actor, camera, atlas, font);
        return take;
    }

    void Begin(PlayerAnimator actor, Camera camera, Texture2D atlas, Font font)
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
        closeSize = Mathf.Min(originalSize, height * 1.03f);
        float margin = (originalSize - closeSize) * shot.aspect;
        closeCamera = new Vector3(Mathf.Clamp(floorFeet.x, originalCamera.x - margin, originalCamera.x + margin),
            floorFeet.y + height * .53f, originalCamera.z);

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
        int w = atlas.width / Columns, h = atlas.height / Rows;
        frames = new Sprite[Columns * Rows];
        var pivot = new Vector2(.5f, 8f / 352f);
        float pixelsPerUnit = h * (326f / 352f) / height;
        for (int i = 0; i < frames.Length; i++)
        {
            var rect = new Rect(i % Columns * w, (Rows - 1 - i / Columns) * h, w, h);
            frames[i] = Sprite.Create(atlas, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
        dancer.sprite = frames[0];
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
        startTime = Time.unscaledTime;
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
        float t = Time.unscaledTime - startTime;
        if (shot == null || t >= Duration || (t >= .4f && SkipPressed())) { Finish(); return; }
        dancer.sprite = frames[Mathf.Min((int)(t * FramesPerSecond), frames.Length - 1)];
        transform.position = Vector3.Lerp(startFeet, floorFeet, Mathf.SmoothStep(0, 1, t / .45f));
        float zoom = Mathf.SmoothStep(0, 1, t / .65f) * (1f - Mathf.SmoothStep(0, 1, (t - 3.55f) / .45f));
        shot.orthographicSize = Mathf.Lerp(originalSize, closeSize, zoom);
        shot.transform.position = Vector3.Lerp(originalCamera, closeCamera, zoom);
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
        if (hint != null) hint.enabled = false;
        if (music != null) music.Stop();
        if (frames != null) foreach (var frame in frames) if (frame != null) Destroy(frame);
    }

    void OnDestroy() => Restore();
}
