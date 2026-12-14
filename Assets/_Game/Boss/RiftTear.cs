using UnityEngine;

/// <summary>
/// 一條空間裂隙（12-14 A：「裂地騰躍」的地板裂隙、天上的裂隙、砸地的裂口；一階段的地板裂隙比較短，二階段牆到牆）。
/// 畫法借 D 的 DuelSpaceRift：同一個 shader（Resources/DuelTrial/SpaceRift），D 的檔案沒有改。
/// 跟 D 的不同：不跟著劍走，由呼叫的人直接給線段（SetLine）和每一格張開多少（Set），整片地板、天上都可以開。
/// shader 讀不到、或顯示卡不支援時 Create 回傳 null（招式照常，只是沒有裂隙的畫面）。
/// </summary>
internal sealed class RiftTear : MonoBehaviour
{
    static Material ink;
    static Sprite quad;
    static bool warned;

    // 關掉 Domain Reload 時，上一次 Play 的「已經警告過」不要留到這一次（12-14 Codex 審查建議）
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetWarning() => warned = false;
    static readonly int Shape = Shader.PropertyToID("_Shape");
    static readonly int Details = Shader.PropertyToID("_Details");

    SpriteRenderer seam;
    MaterialPropertyBlock block;
    float span = 1f, reveal, width, opacity = 1f, burst, hasScene;

    /// <summary>
    /// 建一條裂隙（一開始看不到，Set 之後才出現）。
    /// sceneFrom：往上找場景的「Arena Backdrop」（Main 的手繪背景），裂口邊緣會露出錯開的背景（跟 D 的一樣）；Test_A 沒有背景就只有顏色。
    /// </summary>
    public static RiftTear Create(Transform parent, SpriteRenderer sceneFrom, int sortingLayerId, int sortingOrder, string objectName)
    {
        if (!ink)
        {
            var shader = Resources.Load<Shader>("DuelTrial/SpaceRift");
            if (shader == null || !shader.isSupported)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("[Boss] 讀不到 Resources/DuelTrial/SpaceRift（或顯示卡不支援），裂地騰躍的裂隙不畫，招式照常。");
                }
                return null;
            }
            ink = new Material(shader) { name = "Rift tear (A)" };
            var tex = Texture2D.whiteTexture;
            quad = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, .5f), tex.width, 0, SpriteMeshType.FullRect);
        }
        var go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        var tear = go.AddComponent<RiftTear>();
        tear.block = new MaterialPropertyBlock();
        tear.seam = go.AddComponent<SpriteRenderer>();
        tear.seam.sprite = quad;
        tear.seam.sharedMaterial = ink;
        tear.seam.sortingLayerID = sortingLayerId;
        tear.seam.sortingOrder = sortingOrder;
        tear.seam.enabled = false;
        tear.BindBackdrop(sceneFrom);
        return tear;
    }

    /// <summary>照抄 D 的 DuelSpaceRift.BindBackdrop：算出世界座標 → 背景圖 UV，裂口邊緣才畫得出錯開的背景</summary>
    void BindBackdrop(SpriteRenderer body)
    {
        if (body == null) return;
        for (Transform parent = body.transform.parent; parent; parent = parent.parent)
        {
            var art = parent.Find("Arena Backdrop");
            if (!art || !art.TryGetComponent<SpriteRenderer>(out var sr) || !sr.sprite) continue;
            var sprite = sr.sprite;
            var tex = sprite.texture;
            var scale = art.lossyScale;
            var pos = art.position;
            var uvScale = new Vector2(sprite.pixelsPerUnit / (scale.x * tex.width), sprite.pixelsPerUnit / (scale.y * tex.height));
            var offset = sprite.rect.position + sprite.pivot;
            block.SetVector("_SceneUV", new Vector4(uvScale.x, uvScale.y,
                offset.x / tex.width - pos.x * uvScale.x, offset.y / tex.height - pos.y * uvScale.y));
            block.SetTexture("_Backdrop", tex);
            block.SetColor("_SceneTint", sr.color);
            hasScene = 1f;
            return;
        }
    }

    /// <summary>裂隙從 a 開到 b（reveal 0→1 時從 a 往 b 長出來）。裂口的上下範圍是線的兩邊各 1.1 單位</summary>
    public void SetLine(Vector2 a, Vector2 b)
    {
        span = Mathf.Max(.05f, Vector2.Distance(a, b));
        Vector2 axis = (b - a) / span;
        float z = transform.parent != null ? transform.parent.position.z : 0f;
        transform.SetPositionAndRotation(new Vector3(a.x, a.y, z), Quaternion.Euler(0f, 0f, Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg));
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(span / parentScale.x, 2.2f / parentScale.y, 1f);
    }

    /// <summary>
    /// 這一格的樣子。reveal：長出來多少（0～1）；width：張開多寬（D 的招最寬 0.48，0 = 一條細線）；
    /// alpha：整體透明度；flare：剛裂開的爆光（0～1，邊緣變紅、變亮）。
    /// </summary>
    public void Set(float revealAmount, float openWidth, float alpha = 1f, float flare = 0f)
    {
        reveal = Mathf.Clamp01(revealAmount);
        width = Mathf.Max(0f, openWidth);
        opacity = Mathf.Clamp01(alpha);
        burst = Mathf.Clamp01(flare);
        Apply();
    }

    // 每格更新一次（shader 用時間讓裂口裡的紋路流動）
    void LateUpdate() => Apply();

    void Apply()
    {
        if (seam == null) return;
        bool show = reveal > .01f && opacity > .001f;
        seam.enabled = show;
        if (!show) return;
        block.SetVector(Shape, new Vector4(reveal, width, opacity, Time.time));
        block.SetVector(Details, new Vector4(span, burst, hasScene, 0f));
        seam.SetPropertyBlock(block);
    }
}
