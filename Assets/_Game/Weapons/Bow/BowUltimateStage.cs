using UnityEngine;

/// <summary>
/// 弓的大招的「暗場」和鏡頭推近（A，12-07，照使用者給的參考影片：施放時整個背景暗下來、鏡頭推近，爆炸時亮回來）。
///   - 暗場：一張跟著鏡頭的半透明黑色（中間淡、四周暗，像鏡頭暗角），排在背景之上、角色和 Boss 之下
///     （sortingOrder 3，跟二階段轉場的過場演出一樣），所以只有背景變暗，角色、Boss、子彈、大招的光照樣看得清楚
///   - 鏡頭推近：每一格呼叫 D 的 CameraShake.Punch（推近一下再彈回）；一直呼叫就一直停在推近的位置，
///     放箭後不再呼叫，鏡頭就自己彈回。只有有 CameraShake 的場景（Main、Test_D）才有，Test_A 沒反應
///   - 不改 Time.timeScale、不直接動鏡頭（D 的暫停、頓幀、勝利慢動作、鏡頭震動都靠它們）
/// BowUltimate 按下大招時建立；放箭時交給 UltimateArrow，爆炸時 FadeOut（亮回來）。被打斷也會 FadeOut。
/// 不管發生什麼事，最多 maxSeconds 秒（Begin 的參數：施放＋飛行＋引爆的秒數再多一點）後自己亮回來、刪掉自己。
/// D 的暫停、勝利舞會把場上的元件關掉（時間也停住）：已經在亮回來的直接收掉；還在用的先藏起來，恢復時再出現
/// （不然勝利舞的 12 秒會一直暗著）。
/// 掛在玩家的上一層（Main 的戰鬥場地）：重來、回標題時跟著被刪掉。
/// </summary>
public class BowUltimateStage : MonoBehaviour
{
    const int ShadeOrder = 3;            // 背景之上、Boss 和角色之下（跟 DuelCinematic 的暗場一樣）
    const float FadeInTime = 0.3f;       // 暗下來要幾秒
    const float ZoomInTime = 0.35f;      // 鏡頭推近要幾秒
    const float CoverScale = 1.4f;       // 暗場比畫面大幾倍（鏡頭震動、推近時也蓋得住）

    SpriteRenderer shade;
    float darkness, zoom;
    bool holdingZoom;
    float age;
    float failsafe = 6f;                 // 最多暗幾秒（保險）
    float fadeTime = -1f, fadeDuration = 0.5f, fadeFrom;

    /// <summary>
    /// 開始暗場（和鏡頭推近）。darkness = 畫面中間暗到多少（0～1），zoom = 鏡頭推近多少（0.06 = 拉近 6%），
    /// maxSeconds = 保險：最多暗幾秒（正常的話箭爆炸時就亮回來了）
    /// </summary>
    public static BowUltimateStage Begin(Transform parent, float darkness, float zoom, int sortingLayerID, float maxSeconds)
    {
        var go = new GameObject("幻想崩壞箭（暗場）");
        go.transform.SetParent(parent, false);
        var stage = go.AddComponent<BowUltimateStage>();
        stage.darkness = Mathf.Clamp01(darkness);
        stage.zoom = Mathf.Clamp(zoom, 0f, 0.3f);
        stage.holdingZoom = stage.zoom > 0f;
        stage.failsafe = Mathf.Max(1f, maxSeconds);
        stage.shade = BowUltimateFx.MakeChildRenderer("Shade（暗場）", BowUltimateFx.ShadeSprite, go.transform, sortingLayerID, ShadeOrder);
        stage.shade.color = new Color(0f, 0f, 0f, 0f);
        stage.Follow();
        return stage;
    }

    /// <summary>不再推近（放箭時呼叫）：鏡頭自己彈回原本的大小</summary>
    public void ReleaseZoom() => holdingZoom = false;

    /// <summary>亮回來（seconds 秒），然後刪掉自己。已經在亮回來了就不重來</summary>
    public void FadeOut(float seconds)
    {
        holdingZoom = false;
        if (fadeTime >= 0f) return;
        fadeTime = 0f;
        fadeDuration = Mathf.Max(0.01f, seconds);
        fadeFrom = shade != null ? shade.color.a : 0f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (holdingZoom) CameraShake.Punch(zoom * Smooth(age / ZoomInTime));

        float alpha;
        if (fadeTime < 0f)
        {
            // 暗場的圖中間不透明度是 ShadeCenter：除掉它，畫面正中間才會剛好是 darkness（四周更暗）
            alpha = darkness / BowUltimateFx.ShadeCenter * Smooth(age / FadeInTime);
            if (age >= failsafe) FadeOut(0.5f);
        }
        else
        {
            fadeTime += dt;
            alpha = fadeFrom * (1f - Smooth(fadeTime / fadeDuration));
            if (fadeTime >= fadeDuration)
            {
                Destroy(gameObject);
                return;
            }
        }
        if (shade != null) shade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
    }

    void LateUpdate() => Follow();

    // D 的暫停（GameFlowController.SuspendStage）會把場上所有元件關掉、時間停住，勝利舞也是（跳 12 秒）。
    // 元件被關掉時 Update 不會跑，暗場會停在當下的亮度 →
    //   已經在亮回來（大招結束或被打斷）：直接收掉
    //   還在用（箭還在飛）：先藏起來，恢復時再出現
    void OnDisable()
    {
        if (fadeTime >= 0f)
        {
            Destroy(gameObject);
            return;
        }
        if (shade != null) shade.enabled = false;
    }

    void OnEnable()
    {
        if (fadeTime >= 0f)
        {
            Destroy(gameObject);   // 藏起來的時候被要求亮回來了（例如暫停時大招被打斷）
            return;
        }
        if (shade != null) shade.enabled = true;
    }

    /// <summary>跟著鏡頭、蓋滿整個畫面</summary>
    void Follow()
    {
        Camera cam = Camera.main;
        if (cam == null || shade == null) return;
        float height = cam.orthographic ? cam.orthographicSize * 2f : 20f;
        Vector3 position = cam.transform.position;
        position.z = 0f;
        shade.transform.position = position;
        shade.transform.rotation = Quaternion.identity;
        Vector3 parentScale = transform.lossyScale;   // 戰鬥場地有縮放的話要扣掉
        shade.transform.localScale = new Vector3(height * cam.aspect * CoverScale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                                                 height * CoverScale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f);
    }

    static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }
}
