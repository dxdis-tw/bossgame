using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 背景音樂和共用音效。D 的 GameFlowController 會自動建立，聽遊戲流程和 GameEvents 播放，
/// 不用放進場景，各組也不用改程式。
///
/// 音檔放在 Assets/_Game/Audio/Resources/Sounds/，檔名（不含副檔名）要跟下面的名字一樣，
/// .ogg／.wav／.mp3 都可以。缺哪個檔就不播那個聲音，不會出錯；想換聲音，用同檔名的新檔蓋掉即可。
///
/// 其他人想播自己的聲音（例如 B 的揮刀、C 的槍聲）：
///   SoundManager.Play(myClip);            // 直接給 AudioClip（Inspector 拖進來的）
///   SoundManager.Play("sfx_parry");       // 或用 Sounds 資料夾裡的檔名
/// </summary>
[DisallowMultipleComponent]
public sealed class SoundManager : MonoBehaviour
{
    // ── 檔名（放在 Audio/Resources/Sounds/）──
    public const string MenuMusic = "bgm_menu";            // 標題、走廊
    public const string BattleMusic = "bgm_battle";        // Boss 戰
    public const string BattleMusicPhase2 = "bgm_battle2"; // Boss 二階段（沒有這個檔就繼續播 bgm_battle）
    public const string VictoryJingle = "jingle_victory";
    public const string DefeatJingle = "jingle_defeat";
    public const string Parry = "sfx_parry";
    public const string PlayerHurt = "sfx_player_hurt";
    public const string BossHit = "sfx_boss_hit";
    public const string BossPhase2 = "sfx_phase2";
    public const string BossDie = "sfx_boss_die";
    public const string PlayerDie = "sfx_player_die";
    public const string GateWhoosh = "sfx_gate";
    public const string UiClick = "ui_click";
    // 武器（A 的弓、B 的打刀程式裡呼叫 PlayEffect）
    public const string BowDraw = "sfx_bow_draw";          // 開始拉弓
    public const string BowShoot = "sfx_bow_shoot";        // 放箭
    public const string SwordSwing = "sfx_sword_swing";    // 打刀普攻每一刀
    public const string SwordHeavy = "sfx_sword_heavy";    // 打刀第 5 段、大招每一刀
    // Boss 專用（12-07 D）：合成＋加工的音效，來源見 Audio/SOURCES.md
    public const string BossSlash = "sfx_boss_slash";           // Boss 揮刀（突進斬、近身快斬、開場第一刀、上挑斬）
    public const string BossSlashHeavy = "sfx_boss_slash_heavy"; // Boss 重斬（跳砍落地、開場第二刀爆開）
    public const string BossSwordDraw = "sfx_boss_sword_draw";  // 二階段拔劍（劍刃刮過石頭）
    public const string BossMoonSlash = "sfx_moon_slash";       // 月光大斬放出去
    public const string LaserCharge = "sfx_laser_charge";       // 雷射瞄準（紅線跟著玩家）
    public const string LaserFire = "sfx_laser_fire";           // 雷射開火

    const string MusicVolumeKey = "BossGame.MusicVolume";
    const string SfxVolumeKey = "BossGame.SfxVolume";

    static SoundManager instance;

    [Header("音量（暫停選單的滑桿會改這兩個，並記在這台電腦上）")]
    [Tooltip("背景音樂音量 0～1")]
    [Range(0f, 1f)] public float musicVolume = .6f;
    [Tooltip("音效音量 0～1")]
    [Range(0f, 1f)] public float sfxVolume = .8f;

    [Header("細節")]
    [Tooltip("換背景音樂時淡入淡出的秒數")]
    public float musicFadeTime = .8f;
    [Tooltip("暫停時背景音樂降到原本的多少（0～1）")]
    [Range(0f, 1f)] public float pausedMusicLevel = .35f;
    [Tooltip("打中 Boss 的聲音最短間隔（秒），避免連段時疊成一團")]
    public float bossHitMinInterval = .06f;
    [Tooltip("打擊類音效每次隨機改變音高的幅度（0.05 = ±5%），聽起來比較不單調")]
    [Range(0f, .2f)] public float pitchVariation = .05f;

    // 每個聲音自己的大小（相對於音效音量）
    static readonly Dictionary<string, float> ClipVolume = new Dictionary<string, float>
    {
        { Parry, 1f }, { PlayerHurt, .8f }, { BossHit, .6f }, { BossPhase2, 1f },
        { BossDie, 1f }, { PlayerDie, .9f }, { GateWhoosh, .7f }, { UiClick, .5f },
        { VictoryJingle, 1f }, { DefeatJingle, 1f },
        { BowDraw, .45f }, { BowShoot, .8f }, { SwordSwing, .65f }, { SwordHeavy, .9f },
        { BossSlash, .75f }, { BossSlashHeavy, .9f }, { BossSwordDraw, .7f }, { BossMoonSlash, 1f },
        { LaserCharge, .55f }, { LaserFire, .9f },
    };

    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    readonly HashSet<string> missingLogged = new HashSet<string>();
    AudioSource[] music;          // 兩個輪流用，做淡入淡出
    int activeMusic;
    AudioSource sfx;
    string currentMusic;
    float musicFade = 1f;
    float lastBossHitTime = -1f;
    float lastPlayerHealth = -1f, lastBossHealth = -1f;
    int lastPhase = 1;
    bool wasEnteringArena;
    GameFlowController flow;

    // 關閉 Domain Reload 時，不沿用上一輪 Play 的物件。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    /// <summary>播放一個音效（AudioClip）。volume 是相對大小（0～1）。</summary>
    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (instance != null && clip != null) instance.sfx.PlayOneShot(clip, volume * instance.sfxVolume);
    }

    /// <summary>用 Sounds 資料夾裡的檔名播放音效（不含副檔名）。</summary>
    public static void Play(string clipName, float volume = 1f)
    {
        if (instance != null) instance.PlaySfx(clipName, volume, false);
    }

    /// <summary>
    /// 播放上面列出的音效（例：SoundManager.PlayEffect(SoundManager.SwordSwing)）：
    /// 用表裡每個聲音自己的大小，每次音高稍微不同，連續揮刀聽起來才不單調。
    /// volumeScale 可以再乘一個倍率（例：拉越滿的箭越大聲）。場景裡沒有 SoundManager（例如 Test_A）時什麼都不做。
    /// </summary>
    public static void PlayEffect(string clipName, float volumeScale = 1f)
    {
        if (instance == null) return;
        float volume = ClipVolume.TryGetValue(clipName, out var v) ? v : 1f;
        instance.PlaySfx(clipName, volume * volumeScale, true);
    }

    /// <summary>選單按鈕的點擊聲（D 的 HUD 用）。</summary>
    public static void PlayClick() => Play(UiClick, ClipVolume[UiClick]);

    public static float MusicVolume
    {
        get => instance != null ? instance.musicVolume : 0f;
        set { if (instance != null) { instance.musicVolume = Mathf.Clamp01(value); instance.SaveVolumes(); } }
    }

    public static float SfxVolume
    {
        get => instance != null ? instance.sfxVolume : 0f;
        set { if (instance != null) { instance.sfxVolume = Mathf.Clamp01(value); instance.SaveVolumes(); } }
    }

    public static bool Exists => instance != null;

    public void Initialize(GameFlowController owner)
    {
        if (flow != null) flow.StateChanged -= OnStateChanged;
        flow = owner;
        if (flow != null) flow.StateChanged += OnStateChanged;
        OnStateChanged();
    }

    void Awake()
    {
        music = new AudioSource[2];
        for (int i = 0; i < music.Length; i++)
        {
            music[i] = gameObject.AddComponent<AudioSource>();
            music[i].loop = true;
            music[i].playOnAwake = false;
            music[i].ignoreListenerPause = true;
        }
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.ignoreListenerPause = true;
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume);
    }

    void OnEnable()
    {
        instance = this;
        GameEvents.PlayerParried += OnParried;
        GameEvents.PlayerHealthChanged += OnPlayerHealth;
        GameEvents.BossHealthChanged += OnBossHealth;
        GameEvents.BossPhaseChanged += OnBossPhase;
        GameEvents.BossDied += OnBossDied;
        GameEvents.PlayerDied += OnPlayerDied;
        if (flow != null) { flow.StateChanged -= OnStateChanged; flow.StateChanged += OnStateChanged; }
    }

    void OnDisable()
    {
        if (instance == this) instance = null;
        GameEvents.PlayerParried -= OnParried;
        GameEvents.PlayerHealthChanged -= OnPlayerHealth;
        GameEvents.BossHealthChanged -= OnBossHealth;
        GameEvents.BossPhaseChanged -= OnBossPhase;
        GameEvents.BossDied -= OnBossDied;
        GameEvents.PlayerDied -= OnPlayerDied;
        if (flow != null) flow.StateChanged -= OnStateChanged;
    }

    void SaveVolumes()
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
    }

    // ── 遊戲流程 → 背景音樂 ──
    void OnStateChanged()
    {
        if (flow == null) return;
        switch (flow.State)
        {
            case GameFlowState.Title:
            case GameFlowState.Corridor:
                PlayMusic(MenuMusic);
                break;
            case GameFlowState.Battle:
                // Boss 剛倒下、勝利舞播放中（舞步有獨立配樂）：先把戰鬥音樂淡掉；勝利視窗出來時才響勝利音效
                if (flow.IsWinning) PlayMusic(null);
                else PlayMusic(GameEvents.BossPhase >= 2 && Load(BattleMusicPhase2) != null ? BattleMusicPhase2 : BattleMusic);
                break;
            case GameFlowState.Victory:
                PlayMusic(null);
                PlaySfx(VictoryJingle, ClipVolume[VictoryJingle], false);
                break;
            case GameFlowState.Defeat:
                PlayMusic(null);
                PlaySfx(DefeatJingle, ClipVolume[DefeatJingle], false);
                break;
        }
        // 新的一場開始時重新記血量和階段（不然回滿血會被當成「沒受傷」以外的變化）
        if (flow.State != GameFlowState.Battle && flow.State != GameFlowState.Paused)
        {
            lastPlayerHealth = lastBossHealth = -1f;
            lastPhase = 1;
        }
    }

    void PlayMusic(string clipName)
    {
        if (clipName == currentMusic) return;
        currentMusic = clipName;
        var clip = clipName != null ? Load(clipName) : null;
        activeMusic = 1 - activeMusic;           // 換到另一個 AudioSource，舊的淡出
        var next = music[activeMusic];
        next.clip = clip;
        next.volume = 0f;
        if (clip != null) next.Play(); else next.Stop();
        musicFade = 0f;
    }

    float duckUntil;
    public static void DuckForSwordDraw()
    {
        if (instance != null) instance.duckUntil = Time.time + .52f;
    }

    void Update()
    {
        // 背景音樂淡入淡出；暫停時降低音量。用不受暫停影響的時間。
        if (musicFade < 1f) musicFade = musicFadeTime > 0f ? Mathf.Min(1f, musicFade + Time.unscaledDeltaTime / musicFadeTime) : 1f;
        float level = musicVolume * (flow != null && flow.State == GameFlowState.Paused ? pausedMusicLevel : 1f);
        if (flow != null && flow.State == GameFlowState.Battle)
            level *= 1f - .82f * Mathf.Clamp01((duckUntil - Time.time) / .14f);
        var current = music[activeMusic];
        var previous = music[1 - activeMusic];
        current.volume = level * musicFade;
        previous.volume = level * (1f - musicFade);
        if (musicFade >= 1f && previous.isPlaying) previous.Stop();

        // 走進走廊出口的那一下
        bool entering = flow != null && flow.IsEnteringArena;
        if (entering && !wasEnteringArena) PlaySfx(GateWhoosh, ClipVolume[GateWhoosh], false);
        wasEnteringArena = entering;
    }

    // ── GameEvents → 音效 ──
    void OnParried() => PlaySfx(Parry, ClipVolume[Parry], true);
    void OnBossDied() => PlaySfx(BossDie, ClipVolume[BossDie], false);
    void OnPlayerDied() => PlaySfx(PlayerDie, ClipVolume[PlayerDie], false);

    void OnPlayerHealth(float current, float max)
    {
        if (lastPlayerHealth >= 0f && current < lastPlayerHealth - .01f && current > 0f)
            PlaySfx(PlayerHurt, ClipVolume[PlayerHurt], true);
        lastPlayerHealth = current;
    }

    void OnBossHealth(float current, float max)
    {
        if (lastBossHealth >= 0f && current < lastBossHealth - .01f && current > 0f &&
            Time.unscaledTime - lastBossHitTime >= bossHitMinInterval)
        {
            lastBossHitTime = Time.unscaledTime;
            PlaySfx(BossHit, ClipVolume[BossHit], true);
        }
        lastBossHealth = current;
    }

    void OnBossPhase(int phase)
    {
        if (phase >= 2 && phase > lastPhase)
        {
            PlaySfx(BossPhase2, ClipVolume[BossPhase2], false);
            if (flow != null && flow.State == GameFlowState.Battle && Load(BattleMusicPhase2) != null) PlayMusic(BattleMusicPhase2);
        }
        lastPhase = phase;
    }

    void PlaySfx(string clipName, float volume, bool varyPitch)
    {
        var clip = Load(clipName);
        if (clip == null) return;
        if (varyPitch && pitchVariation > 0f)
        {
            // PlayOneShot 不能各自設音高，打擊聲改用暫時的 AudioSource
            var oneShot = gameObject.AddComponent<AudioSource>();
            oneShot.playOnAwake = false;
            oneShot.ignoreListenerPause = true;
            oneShot.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            oneShot.PlayOneShot(clip, volume * sfxVolume);
            Destroy(oneShot, clip.length / Mathf.Max(.5f, oneShot.pitch) + .1f);
        }
        else sfx.PlayOneShot(clip, volume * sfxVolume);
    }

    AudioClip Load(string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return null;
        if (cache.TryGetValue(clipName, out var clip)) return clip;
        clip = Resources.Load<AudioClip>("Sounds/" + clipName);
        cache[clipName] = clip;
        if (clip == null && missingLogged.Add(clipName))
            Debug.Log($"[SoundManager] 還沒有音檔 Audio/Resources/Sounds/{clipName}，先不播這個聲音。");
        return clip;
    }
}
