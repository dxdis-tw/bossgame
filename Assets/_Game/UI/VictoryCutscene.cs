using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 勝利舞：Boss 倒下後全螢幕播放主角跳舞的影片（含音樂），播完（或玩家按任意鍵跳過）才呼叫 onFinished。
/// 影片放在 Art/Resources/Cutscenes/victory_dance.mp4；沒有這個檔案時 GameFlowController 直接跳出勝利視窗。
/// 影片是使用者用 AI 影片工具生的（12-01），D 用 Art/Cutscenes~/prepare_ai_video.sh 裁成 16:9、調音量、轉成 Unity 友善的編碼。
/// 由 D 的 GameFlowController 在 Boss 倒下的演出之後呼叫，不用放進場景。
/// </summary>
public sealed class VictoryCutscene : MonoBehaviour
{
    public const string ResourcePath = "Cutscenes/victory_dance";
    const float SkipAfter = .4f;            // 剛開始的這段時間不接受跳過，避免打倒 Boss 的那一下順便按掉

    VideoPlayer player;
    RenderTexture texture;
    Text hint;
    Action finished;
    float startTime;
    float timeout;
    bool done;

    public static VideoClip LoadClip() => Resources.Load<VideoClip>(ResourcePath);

    /// <summary>開始播放。回傳的物件播完會自己刪掉。</summary>
    public static VictoryCutscene Play(VideoClip clip, Font font, Action onFinished)
    {
        var go = new GameObject("Victory Cutscene", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var cutscene = go.AddComponent<VictoryCutscene>();
        cutscene.Build(clip, font, onFinished);
        return cutscene;
    }

    void Build(VideoClip clip, Font font, Action onFinished)
    {
        finished = onFinished;
        startTime = Time.unscaledTime;
        // 影片壞掉、播不出來時也不會卡住：最多等影片長度再多 3 秒
        timeout = (float)clip.length + 3f;

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;              // 蓋在 HUD（0）上面
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1600, 900);

        // 黑底：影片還沒出第一格、或螢幕不是 16:9 時露出來的地方
        var back = NewChild("Black", transform).AddComponent<Image>();
        back.color = Color.black;
        Stretch(back.rectTransform);

        texture = new RenderTexture((int)clip.width, (int)clip.height, 0) { name = "Victory Cutscene" };
        var screen = NewChild("Video", transform).AddComponent<RawImage>();
        screen.texture = texture;
        Stretch(screen.rectTransform);
        var fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = clip.height > 0 ? (float)clip.width / clip.height : 16f / 9f;

        hint = NewChild("Skip Hint", transform).AddComponent<Text>();
        hint.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hint.text = "PRESS ANY KEY TO SKIP";
        hint.fontSize = 18;
        hint.alignment = TextAnchor.LowerRight;
        hint.color = new Color(.8f, .67f, .41f, 0f);
        var rect = hint.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-28f, 20f);
        rect.sizeDelta = new Vector2(420f, 40f);

        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.source = VideoSource.VideoClip;
        player.clip = clip;
        player.isLooping = false;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;
        // 影片自帶跳舞音樂（舞步跟拍子對齊）；音量跟玩家的音樂音量設定
        player.audioOutputMode = VideoAudioOutputMode.Direct;
        if (clip.audioTrackCount > 0)
        {
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetDirectAudioVolume(0, SoundManager.Exists ? SoundManager.MusicVolume : 1f);
        }
        player.timeUpdateMode = VideoTimeUpdateMode.DSPTime;    // 跟著音效時鐘走（遊戲時間暫停也照播、音畫不會跑掉）
        player.skipOnDrop = true;
        player.loopPointReached += _ => Finish();
        player.errorReceived += (_, message) => { Debug.LogWarning("[VictoryCutscene] 影片播放失敗：" + message); Finish(); };
        player.prepareCompleted += p => p.Play();
        player.Prepare();
    }

    void Update()
    {
        if (done) return;
        float elapsed = Time.unscaledTime - startTime;
        if (hint != null)
        {
            var c = hint.color;
            c.a = .75f * Mathf.Clamp01((elapsed - 1f) / .6f);
            hint.color = c;
        }
        if (elapsed >= timeout) { Finish(); return; }
        if (elapsed >= SkipAfter && SkipPressed()) Finish();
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

    /// <summary>立刻結束（播完、跳過、回標題時都會走這裡）。</summary>
    public void Finish()
    {
        if (done) return;
        done = true;
        var callback = finished;
        finished = null;
        Destroy(gameObject);
        callback?.Invoke();
    }

    void OnDestroy()
    {
        if (player != null) player.Stop();
        if (texture != null) { texture.Release(); Destroy(texture); }
        // 被外部刪掉（例如回標題）時也要通知，GameFlowController 才不會一直等
        if (!done) { done = true; finished?.Invoke(); finished = null; }
    }

    static GameObject NewChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
