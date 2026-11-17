using UnityEngine;

/// <summary>
/// 走廊右邊的競技場出口。玩家走進出口範圍就交給 GameFlowController 轉場進入戰鬥。
/// 由 GameFlowController 在走廊產生時掛到 ArenaGate 掛點上，不需要放在場景或 Prefab 裡。
/// </summary>
public sealed class CorridorArenaGate : MonoBehaviour
{
    public enum GateStatus { Open, NeedsWeapon, Sealed }

    [Tooltip("玩家走到出口左緣多少距離內就進入戰鬥（世界單位，從出口中心往左算）")]
    public float triggerReach = .6f;
    [Tooltip("玩家離出口多近時顯示提示（世界單位）")]
    public float promptDistance = 3.2f;
    [Tooltip("出口光柱的寬度與高度（世界單位）")]
    public Vector2 glowSize = new Vector2(3.2f, 6.4f);

    GameFlowController flow;
    Transform player;
    SpriteRenderer glow;
    Texture2D glowTexture;

    /// <summary>出口目前能不能通過；給 HUD 顯示提示用。</summary>
    public GateStatus Status
    {
        get
        {
            if (flow == null) return GateStatus.Sealed;
            if (flow.CanStartBattle) return GateStatus.Open;
            bool teamPrefabsMissing = flow.battleTemplate == null || (!flow.simulationMode && flow.bossPrefab == null);
            return teamPrefabsMissing ? GateStatus.Sealed : GateStatus.NeedsWeapon;
        }
    }

    /// <summary>玩家是否靠近出口（用來決定要不要顯示「先選武器」之類的提示）。</summary>
    public bool PlayerNear => player != null &&
        Mathf.Abs(player.position.x - transform.position.x) <= promptDistance &&
        Mathf.Abs(player.position.y - transform.position.y) < 4f;

    /// <summary>提示文字在世界中的位置（出口上方）。</summary>
    public Vector3 PromptAnchor => transform.position + new Vector3(-.6f, 2.9f, 0f);

    public void Initialize(GameFlowController owner, Transform playerTransform)
    {
        flow = owner;
        player = playerTransform;
        BuildGlow();
    }

    void Update()
    {
        if (flow == null || flow.State != GameFlowState.Corridor) return;
        if (glow != null)
        {
            // 可以通過時光柱比較亮、會呼吸；還不能通過時暗一點。
            float strength = Status == GateStatus.Open ? .55f + .12f * Mathf.Sin(Time.unscaledTime * 2.2f) : .22f;
            glow.color = new Color(1f, .84f, .58f, strength);
        }
        if (player == null) return;
        bool reachedGate = player.position.x >= transform.position.x - triggerReach &&
            Mathf.Abs(player.position.y - transform.position.y) < 4f;
        if (reachedGate) flow.TryEnterArenaThroughGate();
    }

    void BuildGlow()
    {
        if (glow != null) return;
        // 程式產生一張由左往右變亮、上下淡出的光柱，不用另外放美術檔。
        const int width = 64, height = 128;
        glowTexture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Arena Gate Glow" };
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float v = (float)y / (height - 1);
            float vertical = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / .18f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - v) / .45f));
            for (int x = 0; x < width; x++)
            {
                float h = (float)x / (width - 1);
                float alpha = Mathf.Pow(h, 1.8f) * vertical;
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        glowTexture.SetPixels32(pixels);
        glowTexture.Apply(false, true);

        var go = new GameObject("Arena Gate Glow");
        go.transform.SetParent(transform, false);
        // 光柱右緣貼著出口右側、底部貼地面。
        go.transform.localPosition = new Vector3(1.2f - glowSize.x * .5f, glowSize.y * .5f - 1.2f, 0f);
        glow = go.AddComponent<SpriteRenderer>();
        glow.sprite = Sprite.Create(glowTexture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), width / glowSize.x);
        go.transform.localScale = new Vector3(1f, glowSize.y / glowSize.x * width / height, 1f);
        glow.sortingOrder = 5;
        glow.color = new Color(1f, .84f, .58f, .22f);
    }

    void OnDestroy()
    {
        if (glow != null && glow.sprite != null) Destroy(glow.sprite);
        if (glowTexture != null) Destroy(glowTexture);
    }
}
