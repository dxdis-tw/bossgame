using UnityEngine;

/// <summary>
/// 12-14 A：二階段的脫身招式（翻身倒射、裂地騰躍）和投技要擺的姿勢。D 的 DuelSwordRig.cs 沒有改，這裡是另一個 partial 檔。
/// - 脫身招式：用一階段的 Boss_Escape 圖（Boss 本體的圖），劍疊在握劍的手上、畫在身體後面（照 D 的 FollowReaction）。
/// - 投技：Resources/DuelTrial/DuelThrowPoses.png（Codex 畫的 8 格，每格 384×256，Boss/Tools~/build_duel_throw.ps1 切的，見 Boss/PROMPTS.md），
///   圖上沒有畫劍，劍由這裡疊在拳頭上（跟 D 的 DuelPoses 一樣）。
///   一階段（劍還插在地上，12-14 起一階段也有投技）也用這套圖：不疊劍、插在地上的劍不動，做完用 EndThrowUnarmed 換回 Boss 本體的圖。
/// 劍的角度：0 = 刀尖朝下、90 = 朝前、180 = 朝上、超過 180 = 往後。
/// </summary>
internal sealed partial class DuelSwordRig
{
    // Boss_Escape_01～08 握劍的手（原圖像素，左上角原點；360×360）和劍的角度（12-14 疊圖量的）
    static readonly Vector2[] escapeGrip = {
        new Vector2(140,253), new Vector2(123,162), new Vector2(222,190), new Vector2(198,190),
        new Vector2(155,150), new Vector2(240,175), new Vector2(197,167), new Vector2(155,168)
    };
    static readonly float[] escapeAngle = { 250f, 265f, 150f, 210f, 215f, 160f, 20f, 268f };

    // DuelThrowPoses 每格：握劍的拳頭、抓人的手（從靴底中心算，單位）、劍的角度（12-14 疊圖量的）
    // 1 劈開天空、2 伸手、3 抓住、4 甩、5 翻、6 砸地、7 丟出去、8 起身
    const int ThrowCellWidth = 384, ThrowCellHeight = 256;
    static readonly Vector2[] throwGrips = {
        new Vector2(.10f,1.83f), new Vector2(-.22f,.61f), new Vector2(-.19f,.60f), new Vector2(-.37f,.71f),
        new Vector2(-.86f,.93f), new Vector2(-.65f,.76f), new Vector2(-.24f,.69f), new Vector2(-.22f,.98f)
    };
    static readonly Vector2[] throwHolds = {
        new Vector2(-.14f,.62f), new Vector2(.16f,1.78f), new Vector2(.12f,1.66f), new Vector2(.85f,.69f),
        new Vector2(-.17f,-.16f), new Vector2(.38f,.06f), new Vector2(.66f,1.37f), new Vector2(.28f,.64f)
    };
    static readonly float[] throwAngles = { 180f, 340f, 340f, 260f, 210f, 225f, 60f, 75f };
    static Sprite[] throwPoses, throwPalms, throwGrabs;
    static bool throwMissing;

    // 關掉 Domain Reload 時，上一次 Play 讀不到圖的紀錄不要留到這一次（Codex 審查建議）
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetThrowMissing() => throwMissing = false;

    /// <summary>投技的姿勢圖有沒有讀到（沒有的話 Boss 改成直接扣血、不抓人）</summary>
    public static bool HasThrowArt
    {
        get { LoadThrow(); return throwPoses != null; }
    }

    static void LoadThrow()
    {
        // 讀好了就不再讀；上一次 Play 做的圖被 Unity 清掉時（Domain Reload 關著）重讀（照 D 的 TraceSilverEdge）
        if (throwPoses != null && throwPoses[0] && throwPalms[0] && throwGrabs[0]) return;
        throwPoses = throwPalms = throwGrabs = null;
        if (throwMissing) return;
        var tex = Resources.Load<Texture2D>("DuelTrial/DuelThrowPoses");
        int n = throwGrips.Length, rows = (n + 3) / 4;
        if (tex == null || tex.width < 4 * ThrowCellWidth || tex.height < rows * ThrowCellHeight)
        {
            throwMissing = true;
            Debug.LogWarning(tex == null
                ? "[Boss] 找不到 Resources/DuelTrial/DuelThrowPoses，二階段的裂地騰躍改成掉進裂隙就直接扣血（沒有投技）"
                : $"[Boss] Resources/DuelTrial/DuelThrowPoses 是 {tex.width}×{tex.height}，要至少 {4 * ThrowCellWidth}×{rows * ThrowCellHeight}（4 欄 × {rows} 排、每格 {ThrowCellWidth}×{ThrowCellHeight}）。" +
                  "二階段的裂地騰躍改成掉進裂隙就直接扣血（沒有投技）");
            return;
        }
        var poses = new Sprite[n];
        var palms = new Sprite[n];
        var grabs = new Sprite[n];
        for (int j = 0; j < n; j++)
        {
            var cell = new Rect(j % 4 * ThrowCellWidth, (rows - 1 - j / 4) * ThrowCellHeight, ThrowCellWidth, ThrowCellHeight);
            var feet = cell.position + new Vector2(ThrowCellWidth * .5f, 33f);
            poses[j] = Sprite.Create(tex, cell, new Vector2(.5f, 33f / ThrowCellHeight), 100f, 0, SpriteMeshType.FullRect);
            // 握劍的拳頭：小塊補丁畫在劍柄前面（跟 D 的 palms 一樣）
            var grip = feet + throwGrips[j] * 100f;
            palms[j] = Sprite.Create(tex, new Rect(Mathf.Round(grip.x) - 6, Mathf.Round(grip.y) - 5, 12, 10), Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect);
            // 抓人的手：補丁畫在玩家前面，看起來是抓著玩家的腳
            var hold = feet + throwHolds[j] * 100f;
            var patch = new Rect(Mathf.Round(hold.x) - 11, Mathf.Round(hold.y) - 10, 22, 20);
            patch.x = Mathf.Clamp(patch.x, cell.xMin, cell.xMax - patch.width);
            patch.y = Mathf.Clamp(patch.y, cell.yMin, cell.yMax - patch.height);
            var pivot = new Vector2((hold.x - patch.x) / patch.width, (hold.y - patch.y) / patch.height);
            grabs[j] = Sprite.Create(tex, patch, pivot, 100f, 0, SpriteMeshType.FullRect);
        }
        throwPoses = poses;
        throwPalms = palms;
        throwGrabs = grabs;
    }

    /// <summary>
    /// 二階段的脫身招式：Boss 本體顯示 Boss_Escape 的第 frame 格（1～8，呼叫前已經用 HoldFrame 換好），劍疊在握劍的手上、畫在身體後面。
    /// sign：面向（1 = 右）。照 D 的 FollowReaction 寫：手的位置用目前這張圖的大小、基準點換算。
    /// </summary>
    public void FollowEscape(int frame, float sign)
    {
        int i = Mathf.Clamp(frame - 1, 0, escapeGrip.Length - 1);
        Vector2 pixel = escapeGrip[i];
        var sprite = original.sprite;
        float x, y;
        if (sprite && sprite.name.StartsWith("Boss_Escape_", System.StringComparison.Ordinal))
        {
            x = (pixel.x - sprite.pivot.x) / sprite.pixelsPerUnit;
            y = (sprite.rect.height - pixel.y - sprite.pivot.y) / sprite.pixelsPerUnit;
        }
        else
        {
            // 還沒換到 Boss_Escape 的圖（不應該發生）：用 360×360、基準點在正中間、100 PPU 算
            x = (pixel.x - 180f) / 100f;
            y = (180f - pixel.y) / 100f;
        }
        trackedHand = root.InverseTransformPoint(original.transform.TransformPoint(new Vector3(x * sign, y)));
        original.forceRenderingOff = false;
        original.flipX = sign < 0;
        actor.enabled = glove.enabled = false;
        facing = sign;
        blade.sortingOrder = original.sortingOrder - 1;
        if (InHand) PlaceBlade(Hand, sign * escapeAngle[i], sign);
    }

    /// <summary>
    /// 投技的第 cell 格（1～8）。angle：劍的角度（null = 這一格量好的角度）。
    /// 姿勢圖沒讀到時擺 D 的 Guard，回傳 false。
    /// </summary>
    public bool ShowThrow(int cell, float sign, float? angle = null)
    {
        LoadThrow();
        if (throwPoses == null)
        {
            Held(Pose.Guard, sign, 71f);
            return false;
        }
        int j = Mathf.Clamp(cell - 1, 0, throwPoses.Length - 1);
        facing = sign;
        trackedHand = new Vector3(throwGrips[j].x * sign, throwGrips[j].y, 0f);
        if (InHand) blade.sortingOrder = original.sortingOrder + 1;  // 一階段插在地上的劍不動
        original.forceRenderingOff = true;
        actor.enabled = true;
        actor.sprite = throwPoses[j];
        actor.flipX = sign < 0;
        glove.sprite = throwPalms[j];
        glove.flipX = actor.flipX;
        glove.enabled = InHand;
        glove.transform.position = Hand;
        if (InHand) PlaceBlade(Hand, sign * (angle ?? throwAngles[j]), sign);
        return true;
    }

    /// <summary>
    /// 一階段（劍還插在地上）的投技做完、或被打斷（12-14 A）：換回 Boss 本體的圖，手的位置不再跟著投技的姿勢。
    /// 拿著劍（二階段）時不理會：D 的 SyncDuelPresentation 會擺下一個姿勢。
    /// </summary>
    public void EndThrowUnarmed()
    {
        if (InHand) return;
        trackedHand = null;
        ShowNative();
    }

    /// <summary>投技第 cell 格抓人的手在世界座標的位置（玩家的腳黏在這裡）</summary>
    public Vector3 ThrowHold(int cell, float sign)
    {
        int j = Mathf.Clamp(cell - 1, 0, throwHolds.Length - 1);
        return root.TransformPoint(new Vector3(throwHolds[j].x * sign, throwHolds[j].y, 0f));
    }

    /// <summary>靴底中心（root）相對 Boss 本體中心的位置，事先算 Boss 飛到某處時手會在哪裡用</summary>
    public Vector3 RootOffset => root.position - original.transform.position;

    /// <summary>
    /// 抓人的手的補丁（畫在玩家前面）：第 cell 格的圖、在世界座標的位置。姿勢圖沒讀到時回傳 false。
    /// 補丁的 SpriteRenderer 由呼叫的人建（放在招式的預告物件裡，換招時一起清掉）。
    /// </summary>
    public bool TryGetGrabHand(int cell, float sign, out Sprite patch, out Vector3 position)
    {
        LoadThrow();
        if (throwGrabs == null)
        {
            patch = null;
            position = default;
            return false;
        }
        int j = Mathf.Clamp(cell - 1, 0, throwGrabs.Length - 1);
        patch = throwGrabs[j];
        position = ThrowHold(cell, sign);
        return true;
    }

    /// <summary>Boss 本體圖用的材質（抓人的手的補丁要用同一個）</summary>
    public Material BodyMaterial => original.sharedMaterial;
}
