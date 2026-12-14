using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家被抓住（12-14 A：Boss「裂地騰躍」的投技，一、二階段都有）。遊戲執行時由 Boss 加到玩家身上，放開時自己刪掉，不用放進 Prefab。
/// 抓住的時候：
///   - 鎖住操作（PlayerController 的過場鎖，誰鎖誰解）
///   - 關掉物理（不會被重力拉；子彈、刀、爆炸都找不到玩家的碰撞框，只有抓的人直接扣血）
///   - 暫停 PlayerAnimator 和武器底下的程式（它們的 OnDisable 會把角色圖、攻擊動作還原，跟 D 的暫停一樣）
///   - 角色圖改由抓的人每一格擺（腳的位置、角度、透明度），武器和其他圖先藏起來
/// 摔到地上之後，抓的人呼叫 GetUp：玩家自己爬起來（躺著 → 撐起來蹲著 → 站好），站好才放開。
/// 放開（Release）時全部照原樣還回去，站回地上。
/// 抓的人換招、死掉時要自己馬上呼叫 Release（Boss：TransitionToState → ReleaseRiftGrab）；玩家死掉時 PlayerHealth 會先放開。
/// 保險：抓的人不見了、繫在抓的人那邊的物件（tether）被刪掉、或 0.6 秒沒更新（自己爬起來的時候不算），下一格就自己放開。
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerGrabbed : MonoBehaviour
{
    const float MaxSilence = 0.6f;   // 抓的人超過這麼久沒有 Hold（遊戲時間）就自己放開
    const float DefaultHeight = 1.5f;

    Object owner;
    GameObject tether;
    bool hasTether;
    float floorY;
    bool released;
    float lastHold;

    PlayerController controller;
    PlayerAnimator animator;
    PlayerHealth health;
    Rigidbody2D body;

    SpriteRenderer visual;
    Transform visualT;
    Vector3 visualPos, visualScale;
    Quaternion visualRot;
    Color visualColor;
    Sprite visualSprite, poseSprite, crouchSprite, standSprite;
    bool visualHidden;

    // 自己爬起來（GetUp，12-14）
    const float PushShare = 0.6f;    // 爬起來的時間：撐起來蹲著佔前 6 成，站直佔後 4 成
    bool gettingUp;
    float getUpStart, getUpLie, getUpRise, getUpAngle;
    Vector2 getUpFeet;
    SpriteMaskInteraction visualMask;

    bool animatorWasEnabled;
    bool wasSimulated;
    RigidbodyInterpolation2D interpolation;
    float rootAboveFeet;
    float bodyHeight = DefaultHeight;
    readonly List<Behaviour> pausedBehaviours = new List<Behaviour>();
    readonly List<Renderer> hiddenRenderers = new List<Renderer>();

    static Sprite maskSprite;
    SpriteMask clip;

    /// <summary>放開了沒有（放開後這個元件會被刪掉，拿著舊參考的人用這個判斷）</summary>
    public bool Released => released;
    /// <summary>玩家死了沒有</summary>
    public bool IsDead => health == null || health.IsDead;
    /// <summary>腳底現在在哪裡（世界座標）</summary>
    public Vector2 Feet => visualT != null ? (Vector2)visualT.position : (Vector2)transform.position;
    /// <summary>角色大約多高（站立圖的高度，單位）</summary>
    public float BodyHeight => bodyHeight;
    /// <summary>角色圖的 sortingOrder（抓人的手要畫在它前面）</summary>
    public int VisualOrder => visual != null ? visual.sortingOrder : 10;
    /// <summary>角色圖的 sortingLayer</summary>
    public int VisualLayer => visual != null ? visual.sortingLayerID : 0;

    /// <summary>
    /// 抓住玩家。已經被抓、死了、在過場中（過場鎖已經有人用）、缺元件時回傳 null（抓不到）。
    /// owner：抓的人；tether：抓的人那邊的物件，被刪掉就在下一格自己放開（保險）；floor：地板的高度（放開時不會站到地板下面）。
    /// </summary>
    public static PlayerGrabbed Begin(GameObject player, Object owner, GameObject tether, float floor)
    {
        if (player == null || player.GetComponent<PlayerGrabbed>() != null) return null;
        var controller = player.GetComponent<PlayerController>();
        var health = player.GetComponent<PlayerHealth>();
        var body = player.GetComponent<Rigidbody2D>();
        if (controller == null || health == null || body == null || health.IsDead || controller.CinematicLock) return null;
        var animator = player.GetComponent<PlayerAnimator>();
        var visual = animator != null && animator.visual != null ? animator.visual : player.GetComponentInChildren<SpriteRenderer>();
        if (visual == null) return null;

        var grab = player.AddComponent<PlayerGrabbed>();
        grab.Setup(owner, tether, floor, controller, health, body, animator, visual);
        return grab;
    }

    void Setup(Object who, GameObject line, float floor, PlayerController c, PlayerHealth h, Rigidbody2D b, PlayerAnimator a, SpriteRenderer v)
    {
        owner = who;
        floorY = floor;
        controller = c; health = h; body = b; animator = a; visual = v;
        visualT = visual.transform;
        controller.LockForCinematic(this);

        // 1. 武器底下的程式先停（打刀、大劍、弓、彈刀動畫：它們的 OnDisable 會把角色圖、移動鎖、格擋還原）
        Transform mount = animator != null ? animator.weaponMount : null;
        if (mount != null)
            foreach (var behaviour in mount.GetComponentsInChildren<MonoBehaviour>())
                if (behaviour != null && behaviour.enabled) { behaviour.enabled = false; pausedBehaviours.Add(behaviour); }

        // 2. PlayerAnimator 停（OnDisable 會把 Visual 的位置、大小、角度還原、收掉淡化的圖）
        if (animator != null && animator.enabled) { animator.enabled = false; animatorWasEnabled = true; }

        // 3. 記住 Visual 原本的樣子，放開時還原
        visualPos = visualT.localPosition;
        visualScale = visualT.localScale;
        visualRot = visualT.localRotation;
        visualColor = visual.color;
        visualSprite = visual.sprite;
        visualHidden = visual.forceRenderingOff;
        visualMask = visual.maskInteraction;
        visual.forceRenderingOff = false;
        poseSprite = FirstSprite(animator != null ? animator.fallSprite : null, animator != null ? animator.apexSprite : null,
                                 animator != null ? animator.jumpSprite : null, animator != null ? animator.idleSprite : null, visual.sprite);
        standSprite = FirstSprite(animator != null ? animator.idleSprite : null, visual.sprite);
        crouchSprite = FirstSprite(animator != null ? animator.landSprite : null, standSprite);  // 爬起來時撐著的姿勢（落地蹲姿）
        if (standSprite != null) bodyHeight = Mathf.Max(.5f, standSprite.bounds.size.y * Mathf.Abs(visualScale.y));

        // 4. 其他的圖（武器、淡化的圖、武器的動作圖）先藏起來
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            if (r != null && r != visual && !r.forceRenderingOff) { r.forceRenderingOff = true; hiddenRenderers.Add(r); }

        // 5. 物理停掉（腳離碰撞框底的距離要在關掉之前量）
        var box = GetComponent<Collider2D>();
        rootAboveFeet = box != null ? transform.position.y - box.bounds.min.y : -visualPos.y;
        wasSimulated = body.simulated;
        interpolation = body.interpolation;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.interpolation = RigidbodyInterpolation2D.None;
        body.simulated = false;

        lastHold = Time.time;
        tether = line;
        hasTether = line != null;
    }

    static Sprite FirstSprite(params Sprite[] sprites)
    {
        foreach (var s in sprites) if (s != null) return s;
        return null;
    }

    /// <summary>
    /// 每一格擺一次：腳在 feet（世界座標），整個人轉 worldAngle 度（以腳為軸，正 = 逆時針），
    /// alpha 透明度，stretch 沿著身體方向拉長／壓扁。圖固定用往下掉的圖（沒有就借最高點、往上跳、站立）。
    /// 已經開始自己爬起來（GetUp）之後不理會。
    /// </summary>
    public void Hold(Vector2 feet, float worldAngle, float alpha = 1f, float stretch = 1f)
    {
        if (released || gettingUp || visualT == null) return;
        lastHold = Time.time;
        Place(feet, worldAngle, alpha, stretch, poseSprite);
    }

    void Place(Vector2 feet, float worldAngle, float alpha, float stretch, Sprite sprite)
    {
        Vector3 offset = transform.TransformVector(visualPos);
        var p = new Vector3(feet.x - offset.x, feet.y - offset.y, transform.position.z);
        transform.position = p;
        if (body != null) body.position = p;
        visualT.localPosition = visualPos;
        // 根物件的 scale.x 是 ±1（面向），子物件的角度要跟著鏡像，世界上看起來才是 worldAngle
        visualT.localRotation = Quaternion.Euler(0f, 0f, worldAngle * Mathf.Sign(transform.lossyScale.x));
        visualT.localScale = new Vector3(visualScale.x, visualScale.y * stretch, visualScale.z);
        if (sprite != null) visual.sprite = sprite;
        // 只改透明度：被砸到時 PlayerHealth 的受傷閃紅改的顏色要看得到（Codex 審查建議）
        Color c = visual.color;
        c.a = visualColor.a * Mathf.Clamp01(alpha);
        visual.color = c;
        visual.forceRenderingOff = false;
    }

    /// <summary>
    /// 被摔到地上之後自己爬起來（12-14 使用者：「摔到地板上後角色自己再爬起來，爬起來後 boss 才繼續攻擊」）。
    /// feet、worldAngle：現在躺著的腳的位置和角度（跟 Hold 一樣）。
    /// 躺 lieTime 秒 → 撐起來蹲著（落地蹲姿的圖，從半躺轉直）→ 站好（站立的圖）→ 放開（Released 變成 true）。
    /// 站起來的地方在躺著的身體中間。從這裡開始抓的人不用再 Hold；放開之前一樣打不到、不能動。
    /// 回傳到放開為止要幾秒（抓的人等 Released 變成 true 再出下一招）。
    /// </summary>
    public float GetUp(Vector2 feet, float worldAngle, float lieTime, float riseTime)
    {
        if (released || visualT == null) return 0f;
        gettingUp = true;
        getUpStart = Time.time;
        getUpFeet = feet;
        getUpAngle = worldAngle;
        getUpLie = Mathf.Max(0f, lieTime);
        getUpRise = Mathf.Max(0.05f, riseTime);
        StepGetUp();
        return getUpLie + getUpRise;
    }

    void StepGetUp()
    {
        float t = Time.time - getUpStart;
        // 站起來的地方：躺著的身體中間（從腳往頭那邊挪 0.4 個身高），站在地板上
        float headSide = -Mathf.Sin(getUpAngle * Mathf.Deg2Rad);
        var stand = new Vector2(getUpFeet.x + headSide * bodyHeight * 0.4f, floorY);
        if (t < getUpLie)
        {
            Place(getUpFeet, getUpAngle, 1f, 1f, poseSprite);  // 躺著
            return;
        }
        float k = (t - getUpLie) / getUpRise;
        if (k >= 1f)
        {
            // 站好了：放開時留在站立的圖（不要閃回被抓之前的圖，例如跑步；Codex 審查建議），接著交給 PlayerAnimator
            if (standSprite != null) visualSprite = standSprite;
            Release(stand);
            return;
        }
        if (k < PushShare)
        {
            // 撐起來：蹲姿，從躺著的位置、角度接著慢慢轉直、挪到站起來的地方，從壓扁慢慢撐開（Codex 審查建議：不要跳一格）
            float u = Mathf.SmoothStep(0f, 1f, k / PushShare);
            Place(Vector2.Lerp(getUpFeet, stand, u), getUpAngle * (1f - u), 1f, Mathf.Lerp(0.75f, 1f, u), crouchSprite);
        }
        else
        {
            // 站直：站立的圖，從有點壓扁彈回原本的高度
            float u = Mathf.SmoothStep(0f, 1f, (k - PushShare) / (1f - PushShare));
            Place(stand, 0f, 1f, Mathf.Lerp(0.9f, 1f, u), standSprite);
        }
    }

    /// <summary>面向（1 = 右、-1 = 左）</summary>
    public void Face(float dir)
    {
        if (controller != null) controller.Face(dir >= 0f ? 1 : -1);
    }

    /// <summary>線 lineY 以下的部分看不到（掉進地板的裂隙）</summary>
    public void ClipBelow(float lineY) => Clip(lineY, true);

    /// <summary>線 lineY 以上的部分看不到（從天上的裂隙掉出來）</summary>
    public void ClipAbove(float lineY) => Clip(lineY, false);

    void Clip(float lineY, bool below)
    {
        if (visual == null || released) return;
        if (maskSprite == null)
            maskSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4f);
        if (clip == null)
        {
            var go = new GameObject("Grab clip（投技遮罩，A）");
            go.transform.SetParent(transform.parent, false);
            clip = go.AddComponent<SpriteMask>();
            clip.sprite = maskSprite;
            // 只遮玩家的角色圖（專案裡沒有別的圖設遮罩互動，這裡再限定 sortingOrder 保險）
            clip.isCustomRangeActive = true;
            clip.frontSortingLayerID = visual.sortingLayerID;
            clip.backSortingLayerID = visual.sortingLayerID;
            clip.frontSortingOrder = visual.sortingOrder;
            clip.backSortingOrder = visual.sortingOrder - 1;
        }
        const float Size = 60f;
        Transform t = clip.transform;
        Vector3 parentScale = t.parent != null ? t.parent.lossyScale : Vector3.one;
        t.localScale = new Vector3(Size / parentScale.x, Size / parentScale.y, 1f);
        t.position = new Vector3(Feet.x, below ? lineY - Size / 2f : lineY + Size / 2f, transform.position.z);
        visual.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
    }

    /// <summary>拿掉遮罩</summary>
    public void Unclip()
    {
        if (clip != null) Destroy(clip.gameObject);
        clip = null;
        if (visual != null) visual.maskInteraction = visualMask;
    }

    /// <summary>
    /// 放開：角色圖、武器、物理、操作全部還原，腳站在 standFeet（沒給就站在現在的位置），不會站到地板下面。
    /// 放開後這個元件會刪掉自己。可以重複呼叫（第二次不理會）。
    /// </summary>
    public void Release(Vector2? standFeet = null)
    {
        if (released) return;
        released = true;
        Restore(standFeet);
        if (this != null) Destroy(this);
    }

    void Restore(Vector2? standFeet)
    {
        Vector2 feet = standFeet ?? Feet;
        Unclip();
        // 還在閃紅的話先停掉，不然 0.1 秒後會把抓住時的顏色（可能是透明的）寫回去（Codex 審查建議）
        if (health != null) health.CancelHurtFlash();

        if (visual != null)
        {
            visualT.localPosition = visualPos;
            visualT.localScale = visualScale;
            visualT.localRotation = visualRot;
            visual.color = visualColor;
            visual.sprite = visualSprite;
            visual.forceRenderingOff = visualHidden;
        }
        foreach (var r in hiddenRenderers) if (r != null) r.forceRenderingOff = false;
        hiddenRenderers.Clear();

        if (body != null)
        {
            Vector3 offset = transform.TransformVector(visualPos);
            var p = new Vector3(feet.x - offset.x, Mathf.Max(feet.y, floorY) + rootAboveFeet, transform.position.z);
            transform.position = p;
            body.simulated = wasSimulated;
            body.interpolation = interpolation;
            body.position = p;
            body.linearVelocity = Vector2.zero;
        }

        if (animator != null && animatorWasEnabled) animator.enabled = true;
        foreach (var behaviour in pausedBehaviours) if (behaviour != null) behaviour.enabled = true;
        pausedBehaviours.Clear();
        if (controller != null) controller.UnlockCinematic(this);
    }

    void Update()
    {
        if (released) return;
        // 保險：抓的人不見了、繫線被刪掉 → 在原地放開
        if (owner == null || (hasTether && tether == null)) { Release(); return; }
        // 自己爬起來：自己擺，抓的人不用再更新
        if (gettingUp) { StepGetUp(); return; }
        // 保險：抓的人太久沒更新（例如它的程式出錯停了）→ 在原地放開
        if (Time.time - lastHold > MaxSilence) Release();
    }

    void OnDestroy()
    {
        // 沒有經過 Release 就被刪掉：只有玩家本身被刪掉時（場景結束、停止 Play、D 清掉場地）才會這樣，
        // 沒有程式會單獨刪這個元件。玩家都要不見了，只收掉遮罩、解開過場鎖；
        // 不把動畫、武器程式打開（免得它們在刪除途中跑 OnEnable）
        if (released) return;
        released = true;
        if (clip != null) Destroy(clip.gameObject);
        if (controller != null) controller.UnlockCinematic(this);
    }
}
