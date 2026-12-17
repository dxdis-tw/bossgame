using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 勝利舞：Boss 倒下後，主角在場上照配樂的節拍一格一格擺出誇張的姿勢（用真實時間，不受暫停、慢動作影響）。
/// 姿勢圖集 Cutscenes/VictoryPoses：8×5 格、每格 416×496，腳底中心在格子正中間、離格子底部 8 px，站姿身高 456 px。
/// 第 0～15 格是 16 個定格姿勢，第 16～39 格是換姿勢之間的過渡幀（在拍點前一下子閃過，動作才不會直接跳過去）。
/// 圖怎麼做的、怎麼重做：Art/Cutscenes~/VictoryPoses/README.md
/// </summary>
public sealed class VictoryCutscene : MonoBehaviour
{
    const string AtlasPath = "Cutscenes/VictoryPoses";
    const int Columns = 8, Rows = 5, PoseCount = Columns * Rows;
    const int FirstTween = 16;
    const float FootMarginPixels = 8f, StandingPixels = 456f;
    // 配樂 Cutscenes/VictoryGroove.wav：140 BPM、12 秒＝7 小節（鼓點從音檔量出來的）
    const float Beat = 60f / 140f;
    const float Duration = 12f;
    const float PushInDuration = 1.12f, PullbackDuration = .96f;
    // 換姿勢時的彈跳（先壓扁、再拉長一點、停住）、轉身、小跳
    const float PopSquash = .09f, PopStretch = .07f, PopDecay = .07f, PopPeriod = .2f;
    const float BeatBounce = .35f;
    const float HopTime = .28f, HopHeight = .1f;
    // 過渡幀比下一個定格姿勢早幾拍出現（0.25 拍 ≈ 0.11 秒；兩張的大動作是 0.3、0.15 拍）
    const float TweenLead = .25f, TweenLeadFirst = .3f, TweenLeadSecond = .15f;

    // 圖集裡的順序（Art/Cutscenes~/VictoryPoses 的 Codex 原圖 A1～A8、B1～B8）
    enum Pose
    {
        HandsOnHips, Point, Flamingo, CrouchReach, Present, DoubleFlex, KneeSquat, LeanBack,
        Groove, HandsOnHead, BowLegged, ArmsSpread, DanglingBow, WideSquat, Twist, TaDa,
    }

    readonly struct Step
    {
        public readonly float beat;
        public readonly int frame;
        public readonly bool mirror, hop, tween;
        Step(float beat, int frame, bool mirror, bool hop, bool tween)
        {
            this.beat = beat; this.frame = frame; this.mirror = mirror; this.hop = hop; this.tween = tween;
        }
        // 定格姿勢：落在拍點上，換上去時會彈一下
        public static Step Key(float beat, Pose pose, bool mirror = false, bool hop = false) => new(beat, (int)pose, mirror, hop, false);
        // 過渡幀 I01～I24（圖已經畫好左右方向；mirror 只在拿同一張當「往回擺」時用）
        public static Step Tween(float beat, int number, bool mirror = false) => new(beat, FirstTween + number - 1, mirror, false, true);
    }

    // 舞步：第幾拍換成哪個姿勢。mirror＝左右相反，hop＝換姿勢時小跳一下。
    // 第 0 小節鏡頭還在推近，先插腰跟著拍子點頭；最後在 10.93 秒的大重音張開雙臂，一路停到鏡頭拉回。
    // 每個定格姿勢前面有一張過渡幀（第一個和最後一個大動作各兩張），數字是過渡幀的編號 I01～I24。
    // 12-17 使用者：拿掉蹲、彎腰類的姿勢（往前彎腰、蹲手放膝蓋、外八蹲、彎腰垂手、大蹲、扭身）和它們前後的過渡幀，
    // 空出來的拍子由前一個姿勢多停。圖都還在圖集裡（Pose 的順序沒變），要加回來只改下面這張表。
    // 過渡幀是照「前一個 → 下一個」畫的，前一個被拿掉時：還算順的照用（I06、I20），
    // 半蹲的 I12（原本從蹲接往後仰）不用；最後的大動作只留 I24（I23 還是彎腰）。tween 0＝不放過渡幀。
    // 12-17 使用者：握拳擺臂停太久（原本第 17～22 拍都是它）→ 第 18、19 拍再左右擺一次（往回擺用 I15 翻過來），
    // 第 20、21 拍左右各指一次（呼應開場，I02、I03）。
    static readonly Step[] Dance = BuildDance();

    static Step[] BuildDance()
    {
        var steps = new List<Step> { Step.Key(0, Pose.HandsOnHips) };
        void Hit(float beat, Pose pose, int tween, bool mirror = false, bool hop = false, bool tweenMirror = false)
        {
            if (tween > 0) steps.Add(Step.Tween(beat - TweenLead, tween, tweenMirror));
            steps.Add(Step.Key(beat, pose, mirror, hop));
        }
        void Hit2(float beat, Pose pose, int firstTween, int secondTween, bool hop = false)
        {
            steps.Add(Step.Tween(beat - TweenLeadFirst, firstTween));
            steps.Add(Step.Tween(beat - TweenLeadSecond, secondTween));
            steps.Add(Step.Key(beat, pose, false, hop));
        }
        Hit2(4, Pose.Point, 1, 2); Hit(5, Pose.Point, 3, mirror: true); Hit(6, Pose.Flamingo, 4, hop: true);
        Hit(8, Pose.Present, 6); Hit(9, Pose.Present, 7, mirror: true); Hit(10, Pose.DoubleFlex, 8); Hit(11, Pose.HandsOnHead, 9);
        Hit(14, Pose.LeanBack, 0); Hit(15, Pose.LeanBack, 13, mirror: true);
        Hit(16, Pose.Groove, 14); Hit(17, Pose.Groove, 15, mirror: true);
        Hit(18, Pose.Groove, 15, tweenMirror: true); Hit(19, Pose.Groove, 15, mirror: true);
        Hit(20, Pose.Point, 2); Hit(21, Pose.Point, 3, mirror: true);
        Hit(22, Pose.Flamingo, 20, mirror: true, hop: true); Hit(23, Pose.TaDa, 21);
        Hit(25.5f, Pose.ArmsSpread, 24, hop: true);
        return steps.ToArray();
    }

    readonly List<Renderer> hidden = new List<Renderer>();
    Sprite[] poses;
    SpriteRenderer dancer;
    Transform body;
    Camera shot;
    CameraShake shake;
    Vector3 originalCamera, closeCamera, startFeet, floorFeet;
    float originalSize, closeSize, height;
    double startTime;
    bool synced;
    Text hint;
    AudioSource music;
    public bool IsFinished { get; private set; }

    // Boss 倒地時就開始讀圖，開始跳舞時不用等硬碟
    public static ResourceRequest[] LoadAtlases() => new[] { Resources.LoadAsync<Texture2D>(AtlasPath) };

    public static VictoryCutscene Play(GameObject stage, Font font, ResourceRequest[] pages)
    {
        var actor = stage != null ? stage.GetComponentInChildren<PlayerAnimator>() : null;
        var camera = Camera.main;
        if (actor == null || actor.visual == null || camera == null || !camera.orthographic) return null;
        if (pages == null || pages.Length < 1 || !(pages[0]?.asset is Texture2D atlas)) return null;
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
        var collider = actor.GetComponent<Collider2D>();
        startFeet = new Vector3(actor.transform.position.x, collider != null ? collider.bounds.min.y : source.bounds.min.y, source.transform.position.z);
        floorFeet = startFeet;
        // 弓箭可能在跳起來時打倒 Boss：讓主角落到最近的地面上再跳
        foreach (var hit in Physics2D.RaycastAll(startFeet + Vector3.up * .08f, Vector2.down, originalSize * 2f))
        {
            if (hit.collider.isTrigger || hit.normal.y < .65f || hit.collider.transform.IsChildOf(actor.transform)) continue;
            if (hit.rigidbody != null && hit.rigidbody.bodyType != RigidbodyType2D.Static) continue;
            floorFeet.y = hit.point.y;
            break;
        }
        height = actor.idleSprite != null ? actor.idleSprite.bounds.size.y * Mathf.Abs(actor.transform.lossyScale.y) : source.bounds.size.y;
        height = Mathf.Max(.1f, height);
        // 站著的主角約佔畫面高度 28%，腳在畫面下方三分之一附近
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
        // 縮放、小跳都以腳底為中心，所以另外放一個子物件
        body = new GameObject("Dancer").transform;
        body.SetParent(transform, false);
        dancer = body.gameObject.AddComponent<SpriteRenderer>();
        dancer.sharedMaterial = source.sharedMaterial;
        dancer.sortingLayerID = source.sortingLayerID;
        dancer.sortingOrder = source.sortingOrder;
        // 每格同一個腳底 pivot、同一個比例：站姿 456 px＝主角站立圖的高度
        int w = atlas.width / Columns, h = atlas.height / Rows;
        var pivot = new Vector2(.5f, FootMarginPixels / h);
        float pixelsPerUnit = StandingPixels / height;
        poses = new Sprite[PoseCount];
        for (int i = 0; i < PoseCount; i++)
        {
            var rect = new Rect(i % Columns * w, (Rows - 1 - i / Columns) * h, w, h);
            poses[i] = Sprite.Create(atlas, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
        dancer.sprite = poses[Dance[0].frame];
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
        SyncToMusic();
        float t = (float)(Time.unscaledTimeAsDouble - startTime);
        if (shot == null || t >= Duration || (t >= .4f && SkipPressed())) { Finish(); return; }
        Sample(t);
    }

    // 開始那一格要讀配樂、做 40 張圖，音樂比計時晚一點才出聲。
    // 音樂真的開始播之後，照它播到哪裡把計時對齊一次，換姿勢才會準準落在鼓點上。
    void SyncToMusic()
    {
        if (synced || music == null || music.clip == null) return;
        if ((float)(Time.unscaledTimeAsDouble - startTime) > 1f) { synced = true; return; }
        if (!music.isPlaying || music.timeSamples <= 0) return;
        startTime = Time.unscaledTimeAsDouble - (double)music.timeSamples / music.clip.frequency;
        synced = true;
    }

    void Sample(float t)
    {
        float beats = t / Beat;
        int index = 0;
        while (index + 1 < Dance.Length && Dance[index + 1].beat <= beats) index++;
        var step = Dance[index];
        float sincePose = (beats - step.beat) * Beat;
        float sinceBeat = (beats - Mathf.Floor(beats)) * Beat;

        dancer.sprite = poses[step.frame];
        dancer.flipX = step.mirror;
        // 定格姿勢落下那一下彈最大；停著時每拍輕輕點一下；過渡幀是動作途中，完全不壓扁
        float pop = Spring(sincePose);
        float bounce = BeatBounce * Spring(sinceBeat);
        float k = step.tween ? 0f : Mathf.Abs(pop) >= Mathf.Abs(bounce) ? pop : bounce;
        float sx = 1f + PopStretch * k, sy = 1f - PopSquash * k;
        float lift = 0f;
        if (step.hop && sincePose < HopTime)
        {
            float u = sincePose / HopTime;
            lift = HopHeight * height * 4f * u * (1f - u);
        }
        body.localScale = new Vector3(sx, sy, 1f);
        body.localPosition = new Vector3(0f, lift, 0f);

        transform.position = Vector3.Lerp(startFeet, floorFeet, Mathf.SmoothStep(0, 1, t / .45f));
        float zoom = Mathf.SmoothStep(0, 1, t / PushInDuration) * (1f - Mathf.SmoothStep(0, 1, (t - (Duration - PullbackDuration)) / PullbackDuration));
        shot.orthographicSize = Mathf.Lerp(originalSize, closeSize, zoom);
        shot.transform.position = Vector3.Lerp(originalCamera, closeCamera, zoom);
        var tint = hint.color;
        tint.a = .78f * Mathf.Clamp01((t - .85f) / .35f);
        hint.color = tint;
    }

    // 1 → 很快晃回 0（壓扁 → 拉長一點 → 停住）
    static float Spring(float seconds) =>
        seconds < 0f ? 0f : Mathf.Exp(-seconds / PopDecay) * Mathf.Cos(2f * Mathf.PI * seconds / PopPeriod);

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
        if (poses != null) foreach (var pose in poses) if (pose != null) Destroy(pose);
    }

    void OnDestroy() => Restore();
}
