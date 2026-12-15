using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.SceneManagement;

/// <summary>
/// 【測試用】只在 Test_A 場景自動出現，不用手動掛，也不會影響 D 的場景和正式遊戲。
///   - 左上角顯示血量
///   - 死掉時顯示提示，幾秒後自動重來
///   - 隨時按 T 重新開始（12-03 從 R 改成 T：R 是大招鍵）
///   - 按 U：大招條直接加滿，測弓的大招（R／手把 R2 放）用；左上角顯示大招條（Test_A 沒有 D 的 HUD，12-03 加）
///   - 場地（12-15）：一開始就換成 Main 的 Boss 戰場地（D 的手繪背景、石台、地板寬 25、鏡頭 6.8），見 TestAArena
///   - 按 B 叫出 C 的 Boss：編輯器裡用 C 的正式 Boss.prefab（有動畫，12-01 改）；找不到時用紅色方塊＋C 的 BossController。
///     射擊台會先關掉；地板兩端加看不見的牆（12-13，跟 Main 一樣，Boss 才不會跳到地板外面）；左上角顯示 Boss 血量。
///     12-15 起叫出來的 Boss 站著不動（只轉身面向玩家），用數字鍵叫它出招；按 M 切換成自己出招（跟正式戰鬥一樣）
///   - 數字鍵：Boss 出招（12-15 重排）。一階段、二階段各一張表（BossMovesPhase1／BossMovesPhase2），
///     Boss 在哪個階段就用哪一張，左上角會列出來。只在 Boss 站著待機時有反應，不會打斷出到一半的招。
///     一階段：1 扇形彈 2 連射 3 雷射 4 後跳 5 翻身倒射 6 裂地騰躍＋投技
///     二階段：1 五發扇形 2 彈幕 3 雷射 4 後跳接突進斬 5 翻身倒射 6 裂地騰躍＋投技 7 突進斬 8 近身快斬 9 跳砍
///            先按 0 再按 0～4：開場兩刀、上挑斬、拱門落劍、銀線、殘影追斬。支援右側數字鍵盤
///     月光大斬只在進二階段的轉場裡出（一階段按 7 或 P 看）
///   - 按 P：Boss 還在一階段時直接扣到剩一半血 → 進二階段（12-15 從 2 改成 P）
///   - 按 M：Boss 自己出招 開／關（12-15 加；預設關＝站著不動）
///   - 按 L：換難度 Easy → Normal → Hard → Hell（Test_A 沒有標題畫面，12-04 加；12-15 從 0 改成 L）；左上角顯示目前難度
///   - 按 I：無敵開關。被打到照常判定（彈刀、衝刺躲開都照舊），只是馬上補滿血、不會死；
///     左上角顯示「被打到了」，看得出有沒有躲掉（測 Boss 招式用，12-01 加）
///   - 【手把測試】左上角顯示 Unity 讀到的手把、剛按的手把鍵、彈刀按鍵對應到哪些鍵；
///     也寫進 Console（開頭「[手把測試]」，Claude 可以從 Logs/Editor.log 讀）。11-20 查 PS5 手把 L1 不能彈刀時加的
///   - 搖桿回彈（12-03）：PlayerController 把「快速撥搖桿放開時衝過頭到另一邊」擋掉時，Console 記一筆「[手把測試] 搖桿回彈已忽略」，
///     左上角也顯示 2 秒
///   - 按 △（或鍵盤 Q）收起／拿出弓。Test_A 的角色手上有弓（11-17 用選單放的），拿弓時不能彈刀，
///     要測彈刀就先收起弓（11-20 查出 L1 不能彈刀就是因為這個）
/// </summary>
public class TestAHelper : MonoBehaviour
{
    const string SceneName = "Test_A";
    const float RestartDelay = 1.5f;
    const float BossSpawnX = 5f;  // 玩家在 x = -3、射擊台在 x = 8
    const float FloorTop = -2.5f; // Test_A 地板頂端的 y
    const string BossPrefabPath = "Assets/_Game/Boss/Boss.prefab";
    const string ArenaWallName = "Test_A 地板邊的牆（看不見，叫 Boss 時加）";

    static TestAHelper instance;

    PlayerHealth player;
    float deadTimer;
    GUIStyle style;

    // ===== 無敵（按 I 開關，12-01 加）=====
    bool godMode;
    string lastHitText = "";
    float lastHitTime = -10f;

    // ===== 手把測試 =====
    const string PadLogTag = "[手把測試]";
    PlayerParry parry;
    BowWeapon bow;  // Test_A 的角色手上的弓（收起時 GameObject 會關掉，所以要連關掉的一起找）
    string lastPadText = "";
    float lastPadTime = -10f;
    bool loggedSetup;

    // ===== Boss 測試（12-15）=====
    Transform arena;              // Main 的背景（TestAArena）；Boss 放這底下，D 的招才找得到背景
    bool bossAutoAttack;          // M：Boss 自己出招（預設關＝站著不動，用數字鍵叫它出招）
    bool choosingExtraMove;   // 二階段按 0 後，用下一個數字選第 10～14 招
    string bossKeyText = "";
    float bossKeyTime = -10f;

    /// <summary>一階段（手上沒劍）的招式：數字鍵 → 招式</summary>
    static readonly (string name, BossState move)[] BossMovesPhase1 =
    {
        ("扇形彈（3 發）", BossState.Phase1Attack),
        ("連射（3 發）", BossState.BurstAttack),
        ("雷射", BossState.SnipeAttack),
        ("後跳（落地接雷射或連射）", BossState.Backstep),
        ("翻身倒射", BossState.VaultShot),
        ("裂地騰躍＋投技（裂隙短）", BossState.BlastJump),
        ("轉場・月光大斬", BossState.Phase2Transition),
    };

    /// <summary>二階段（拿著劍）的招式。1～6 跟一階段同類的招放在同一個數字</summary>
    static readonly (string name, BossState move)[] BossMovesPhase2 =
    {
        ("五發扇形", BossState.Phase2Attack),
        ("彈幕（3 波）", BossState.UltimateAttack),
        ("雷射", BossState.SnipeAttack),
        ("後跳接突進斬", BossState.Backstep),
        ("翻身倒射", BossState.VaultShot),
        ("裂地騰躍＋投技（整片地板）", BossState.BlastJump),
        ("突進斬", BossState.Phase2SlashAttack),
        ("近身快斬", BossState.QuickSlash),
        ("跳砍", BossState.JumpSlam),
        ("開場兩刀", BossState.DuelOpening),
        ("上挑斬", BossState.RisingCut),
        ("拱門落劍", BossState.Archfall),
        ("銀線", BossState.SilverThread),
        ("殘影追斬", BossState.DuelAftercut),
    };

    // 搖桿回彈保護（12-03）：PlayerController 擋掉回彈時記一筆，確認「快速撥搖桿會轉回去」是不是回彈造成的
    PlayerController controller;
    int loggedSnapbacks;
    string lastSnapbackText = "";
    float lastSnapbackTime = -10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (SceneManager.GetActiveScene().name != SceneName || instance != null) return;
        var go = new GameObject("TestAHelper（測試用）");
        instance = go.AddComponent<TestAHelper>();
        DontDestroyOnLoad(go);  // 重新載入場景時保留自己
    }

    AudioSource music;
    bool encounterEnded;

    void OnEnable()
    {
        InputSystem.onDeviceChange += OnDeviceChange;
        GameEvents.BossPhaseChanged += PlayPhaseMusic;
        GameEvents.BossDied += PlayVictory;
        GameEvents.PlayerDied += PlayDefeat;
    }

    void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        GameEvents.BossPhaseChanged -= PlayPhaseMusic;
        GameEvents.BossDied -= PlayVictory;
        GameEvents.PlayerDied -= PlayDefeat;
    }

    // ===== 跟 Main 一樣的聲音和鏡頭震動（12-15）=====
    // 音效：Test_A 的 Main Camera 掛了 D 的 SoundManager，彈刀、受傷、打中 Boss、Boss 的招式、武器的聲音都照 Main 播。
    // 音樂：D 的 SoundManager 要有 GameFlowController（Main 的流程）才會換音樂，Test_A 沒有，所以這裡照它的做法自己播：
    //   沒叫 Boss＝走廊的音樂、叫出 Boss（一階段）＝戰鬥音樂、進二階段＝二階段音樂、Boss 倒下／玩家死掉＝勝利／失敗音效。
    //   換曲時交叉淡化 musicFadeTime 秒（跟 Main 一樣），音量用遊戲設定裡的音樂音量。
    // 鏡頭震動：D 的 GameFlowController 開場會在 Main Camera 掛 CameraShake，Test_A 這裡自己掛。
    // （打擊手感 HitFeedback：頓幀、Boss 閃白、傷害數字、手把震動，要 D 的 GameFlowController 才會作用，Test_A 沒有）
    const float MusicFadeTime = 0.8f;
    AudioSource[] musicSources;   // 兩個輪流用，做淡入淡出（跟 SoundManager 一樣）
    int activeMusic;
    float musicFade = 1f;

    // 音源跟著場景的攝影機，按 T 重來時會一起重建。
    void UpdateMusic()
    {
        var camera = Camera.main;
        if (camera != null && camera.GetComponent<CameraShake>() == null) camera.gameObject.AddComponent<CameraShake>();

        if (music == null)
        {
            if (camera == null) return;
            musicSources = new AudioSource[2];
            for (int i = 0; i < musicSources.Length; i++)
            {
                musicSources[i] = camera.gameObject.AddComponent<AudioSource>();
                musicSources[i].playOnAwake = false;
                musicSources[i].loop = true;
                musicSources[i].volume = 0f;
            }
            activeMusic = 0;
            music = musicSources[0];
            musicFade = 1f;
            encounterEnded = false;
            PlayMusic(SoundManager.MenuMusic);
        }

        // 淡入淡出用真實時間（頓幀、慢動作時也照常）
        if (musicFade < 1f) musicFade = Mathf.Min(1f, musicFade + Time.unscaledDeltaTime / MusicFadeTime);
        float level = SoundManager.MusicVolume;
        var previous = musicSources[1 - activeMusic];
        music.volume = level * musicFade;
        previous.volume = level * (1f - musicFade);
        if (musicFade >= 1f && previous.isPlaying) previous.Stop();
    }

    /// <summary>換背景音樂；name 是 null 時淡掉、不播</summary>
    void PlayMusic(string name)
    {
        if (musicSources == null || music == null) return;   // 按 T 重來、攝影機重建前（下一格 UpdateMusic 會重新建）
        var clip = name != null ? Resources.Load<AudioClip>("Sounds/" + name) : null;
        if (music.clip == clip && (clip == null || music.isPlaying)) return;
        // 換到另一個音源，舊的淡出
        activeMusic = 1 - activeMusic;
        music = musicSources[activeMusic];
        music.clip = clip;
        music.volume = 0f;
        if (clip != null) music.Play(); else music.Stop();
        musicFade = 0f;
    }

    void PlayPhaseMusic(int phase)
    {
        encounterEnded = false;
        PlayMusic(phase >= 2 ? SoundManager.BattleMusicPhase2 : SoundManager.BattleMusic);
    }

    void PlayVictory() => EndMusic(SoundManager.VictoryJingle);
    void PlayDefeat() => EndMusic(SoundManager.DefeatJingle);

    void EndMusic(string jingle)
    {
        if (encounterEnded) return;
        encounterEnded = true;
        PlayMusic(null);   // 戰鬥音樂淡掉（Main 也是淡掉再響勝利／失敗音效）
        // 掛在自己身上播：死掉 1.5 秒後自動重來會刪掉攝影機（和上面的 SoundManager），音效才不會播到一半斷掉
        var clip = Resources.Load<AudioClip>("Sounds/" + jingle);
        if (clip == null) return;
        if (jingleSource == null)
        {
            jingleSource = gameObject.AddComponent<AudioSource>();
            jingleSource.playOnAwake = false;
        }
        jingleSource.PlayOneShot(clip, SoundManager.SfxVolume);
    }

    AudioSource jingleSource;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        UpdateMusic();
        if (player == null) player = FindAnyObjectByType<PlayerHealth>();
        if (parry == null) parry = FindAnyObjectByType<PlayerParry>();
        if (controller == null)
        {
            controller = FindAnyObjectByType<PlayerController>();
            if (controller != null) loggedSnapbacks = controller.SnapbackIgnoredCount;  // 重來後是新的玩家，從頭算
        }
        LogPadSetupOnce();
        ScanPadButtons();
        LogSnapback();

        if (arena == null) arena = TestAArena.Build();   // 12-15：Main 的背景（按 T 重來、場景重新載入後再建一次）

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.tKey.wasPressedThisFrame) { Restart(); return; }   // 12-03 從 R 改成 T（R 是大招鍵）
        if (keyboard != null && keyboard.uKey.wasPressedThisFrame) FillUltimate();
        if (keyboard != null && keyboard.bKey.wasPressedThisFrame) SpawnBoss();
        if (keyboard != null && keyboard.pKey.wasPressedThisFrame) ForcePhaseTwo();          // 12-15 從 2 改成 P
        if (keyboard != null && keyboard.mKey.wasPressedThisFrame) ToggleBossAutoAttack();   // 12-15
        if (keyboard != null && keyboard.lKey.wasPressedThisFrame) BossDifficulty.Step(1);   // 換難度（12-04；12-15 從 0 改成 L）
        if (keyboard != null) ReadBossMoveKeys(keyboard);                                     // 數字鍵：Boss 出招（12-15）
        if (keyboard != null && keyboard.iKey.wasPressedThisFrame)
        {
            godMode = !godMode;
            if (godMode && player != null && !player.IsDead) player.Heal(player.maxHealth);  // 打開時先補滿，免得誤報「被打到」
        }
        if (godMode) KeepAlive();

        // △ 或 Q：收起／拿出弓（弓的 OnDisable 會把「允許彈刀」打開，OnEnable 再關掉）
        bool toggleBow = (keyboard != null && keyboard.qKey.wasPressedThisFrame) ||
                         Gamepad.all.Any(pad => pad.buttonNorth.wasPressedThisFrame);
        if (toggleBow && FindBow() != null) bow.gameObject.SetActive(!bow.gameObject.activeSelf);

        if (player != null && player.IsDead)
        {
            deadTimer += Time.deltaTime;
            if (deadTimer >= RestartDelay) Restart();
        }
        else deadTimer = 0f;
    }

    /// <summary>
    /// 叫出 C 的 Boss。編輯器裡用 C 的正式 Boss.prefab（有動畫、圖、碰撞框）；
    /// 找不到 Prefab（或在 Build 裡）時，改用紅色方塊＋碰撞框＋C 的 BossController。
    /// Boss 用 "Player" 標籤找玩家（Player.prefab 11-17 起有這個標籤）。已經有 Boss 就不重複叫。
    /// 12-15：Boss 放在場地（TestAArena）底下，D 的招才找得到背景；一出生就設成站著不動（按 M 才自己出招）。
    /// HoldAttacksForTest 在 Instantiate 之後馬上設，Boss 的 Start（第一次選招）在那之後才跑，不會先出一招
    /// </summary>
    void SpawnBoss()
    {
        if (FindAnyObjectByType<BossController>() != null) return;

        bossAutoAttack = false;
        choosingExtraMove = false;
        // 射擊台先關掉，才不會跟 Boss 的子彈混在一起
        foreach (var shooter in FindObjectsByType<TestShooter>()) shooter.enabled = false;
        // Boss 一出生就往左右找牆，決定能移動的範圍，所以牆要先放好（12-13）
        AddArenaWalls();

#if UNITY_EDITOR
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (prefab != null)
        {
            // Boss 的腳底在中心下方 0.8（D 的 Main 也是照這個放）
            var boss = Instantiate(prefab, new Vector3(BossSpawnX, FloorTop + 0.8f, 0f), Quaternion.identity, arena);
            boss.name = "C 的 Boss（測試用，按 B 叫出）";
            if (boss.TryGetComponent<BossController>(out var controller)) controller.HoldAttacksForTest = !bossAutoAttack;
            return;
        }
#endif

        var go = new GameObject("C 的 Boss（測試用，按 B 叫出）");
        go.transform.SetParent(arena, false);
        go.transform.position = new Vector3(BossSpawnX, -1.3f, 0f);  // 站在 Test_A 地板上（地板頂端 y = -2.5，Boss 高 2.4）
        go.transform.localScale = new Vector3(1.6f, 2.4f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        sr.color = new Color(0.55f, 0.2f, 0.2f);
        sr.sortingOrder = 5;
        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<BossController>().HoldAttacksForTest = !bossAutoAttack;
    }

    /// <summary>
    /// 在地板左右兩端放看不見的牆，跟 Main 一樣（12-13，Codex 審查建議）。
    /// Test_A 沒有牆時，Boss 把出生點左右各 8 格當邊界（x 約 -2.2～12.2），右邊界在地板（到 x = 10）外面，
    /// 後跳、脫身招式會落到地板外、站在半空。牆只在叫 Boss 時加，之後玩家也走不出地板；按 T 重來時跟著場景一起消失
    /// </summary>
    void AddArenaWalls()
    {
        if (GameObject.Find(ArenaWallName) != null) return;
        var ground = GameObject.Find("Ground");
        var floor = ground != null ? ground.GetComponent<Collider2D>() : null;
        if (floor == null) return;
        Bounds b = floor.bounds;
        for (int side = -1; side <= 1; side += 2)
        {
            // 先放好位置再加碰撞框：碰撞框建立時就在這裡，Boss 同一格往左右找牆也找得到
            var wall = new GameObject(ArenaWallName);
            wall.transform.position = new Vector3(side < 0 ? b.min.x - 0.25f : b.max.x + 0.25f, b.max.y + 10f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 20f);
        }
    }

    /// <summary>
    /// 按 P（12-15 以前是 2）：Boss 還在一階段時，直接扣到剩一半血 → 進二階段（做法跟 D 的 Test_D「PHASE II」按鈕一樣）。
    /// 不會累積大招（沒有發 PlayerDamageDealt）
    /// </summary>
    void ForcePhaseTwo()
    {
        var boss = FindAnyObjectByType<BossController>();
        if (boss == null || !GameEvents.BossHealth.HasValue) return;
        float half = GameEvents.BossHealth.Maximum * 0.5f;
        float current = GameEvents.BossHealth.Current;
        if (current > half) boss.TakeDamage(new DamageInfo(current - half, gameObject));
    }

    /// <summary>
    /// 無敵（按 I 開關）：不改玩家的正式程式。被打到還是照常判定（衝刺無敵、彈刀、受傷後的短暫無敵都照舊），
    /// 這裡發現少血就馬上補滿，所以永遠不會死；同時記下「被打到了」給左上角顯示。
    /// </summary>
    void KeepAlive()
    {
        if (player == null || player.IsDead) return;
        float lost = player.maxHealth - player.CurrentHealth;
        if (lost <= 0f) return;
        lastHitText = $"被打到了 -{lost:0}（無敵中，沒扣血）";
        lastHitTime = Time.unscaledTime;
        player.Heal(lost);
    }

    /// <summary>Boss 現在用哪一張招式表（還沒拿劍＝一階段，拿著劍＝二階段）</summary>
    static (string name, BossState move)[] BossMoves(BossController boss) =>
        boss.TestInPhaseTwo ? BossMovesPhase2 : BossMovesPhase1;

    // 上排與右側數字鍵盤共用一張表。先按 0 再按 2 就是第 12 招。
    static int PressedDigit(Keyboard keyboard)
    {
        for (int digit = 0; digit <= 9; digit++)
        {
            Key top = digit == 0 ? Key.Digit0 : Key.Digit1 + (digit - 1);
            if (keyboard[top].wasPressedThisFrame || keyboard[Key.Numpad0 + digit].wasPressedThisFrame)
                return digit;
        }
        return -1;
    }

    void ReadBossMoveKeys(Keyboard keyboard)
    {
        int digit = PressedDigit(keyboard);
        if (digit < 0) return;
        var boss = FindAnyObjectByType<BossController>();
        if (boss == null) return;
        if (!boss.TestStandingIdle)
        {
            choosingExtraMove = false;
            ShowBossKey(boss.TestInTransition ? "轉場中，請等 Boss 拿劍站好" : "Boss 還在出招，請等它站好");
            return;
        }
        if (boss.TestInPhaseTwo && digit == 0 && !choosingExtraMove)
        {
            choosingExtraMove = true;
            return;
        }
        int number = choosingExtraMove ? 10 + digit : digit;
        choosingExtraMove = false;
        var moves = BossMoves(boss);
        if (number < 1 || number > moves.Length)
        {
            ShowBossKey($"這個階段沒有第 {number} 招");
            return;
        }
        var (name, move) = moves[number - 1];
        if (move == BossState.Phase2Transition) ForcePhaseTwo();
        else boss.ForceAttack(move);
        ShowBossKey(boss.TestStandingIdle ? $"「{name}」現在出不了" : $"第 {number} 招　{name}");
    }

    /// <summary>按 M：Boss 自己出招 開／關。站著不動的那一格關掉後，Boss 照正式戰鬥的方式選下一招</summary>
    void ToggleBossAutoAttack()
    {
        var boss = FindAnyObjectByType<BossController>();
        if (boss == null) return;
        choosingExtraMove = false;
        bossAutoAttack = !bossAutoAttack;
        boss.HoldAttacksForTest = !bossAutoAttack;
        // 若正式選招的倒數已經開始，重新進入待機才會立即停下。
        if (!bossAutoAttack && boss.TestStandingIdle) boss.TransitionToState(BossState.Idle);
        ShowBossKey(bossAutoAttack ? "Boss 自己出招【開】（跟正式戰鬥一樣）" : "Boss 自己出招【關】（打完這招就站著不動）");
    }

    void ShowBossKey(string text)
    {
        bossKeyText = text;
        bossKeyTime = Time.unscaledTime;
    }

    /// <summary>按 U：弓的大招條直接加滿（弓收起來時也可以按，拿出弓就能放）</summary>
    void FillUltimate()
    {
        if (FindBow() == null) return;
        var ultimate = bow.GetComponent<BowUltimate>();
        if (ultimate != null) ultimate.DebugFillCharge();
    }

    void Restart()
    {
        deadTimer = 0f;
        choosingExtraMove = false;
        bossAutoAttack = false;
        bossKeyText = string.Empty;
        player = null;
        GameEvents.ResetSessionState();   // 大招條、Boss 血量等等歸零（Test_A 沒有 D 的 GameFlow 幫忙清）
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(18, Screen.height / 40) };
            style.normal.textColor = Color.white;
        }

        string text = player == null
            ? "找不到玩家"
            : $"血量 {player.CurrentHealth:0} / {player.maxHealth:0}";
        text += "\nT：重新開始　B：叫出 C 的 Boss　P：Boss 直接進二階段";
        text += $"\nM：Boss 自己出招【{(bossAutoAttack ? "開" : "關")}】　L：換難度【{BossDifficulty.Current}】";
        var boss = FindAnyObjectByType<BossController>();
        if (boss == null) text += "\n叫出 Boss 後用數字鍵叫它出招（一、二階段各一張表）";
        else
        {
            text += boss.TestInPhaseTwo ? "\n【二階段招式】Boss 站著時按：" : "\n【一階段招式】Boss 站著時按：";
            if (boss.TestInPhaseTwo) text += "\n第 10～14 招先按 0，再按個位數（例：第 12 招按 0 → 2）";
            var moves = BossMoves(boss);
            for (int i = 0; i < moves.Length; i++)
                text += (i % 3 == 0 ? "\n　" : "　") + (i + 1) + " " + moves[i].name;
            if (choosingExtraMove) text += "\n已按 0，請再按 0～4 選第 10～14 招";
            else if (Time.unscaledTime - bossKeyTime < 2.5f) text += "\n→ " + bossKeyText;
        }
        text += "\nU：大招條加滿　R 或手把 R2：放大招（要拿著弓）";
        if (GameEvents.UltimateCharge.HasValue)
        {
            var meter = GameEvents.UltimateCharge;
            text += meter.Current >= meter.Maximum
                ? "\n大招條 READY！按 R 或 R2"
                : $"\n大招條 {meter.Current:0} / {meter.Maximum:0}";
        }
        text += godMode ? "\nI：無敵【開】被打到不扣血、不會死" : "\nI：無敵【關】";
        if (godMode && Time.unscaledTime - lastHitTime < 1.5f) text += "\n" + lastHitText;
        if (FindBow() != null)
            text += bow.gameObject.activeSelf ? "\n武器：弓（不能彈刀）　△ 或 Q：收起弓" : "\n武器：空手（可以彈刀）　△ 或 Q：拿出弓";
        if (boss != null && GameEvents.BossHealth.HasValue)
            text += $"\nBoss 血量 {GameEvents.BossHealth.Current:0} / {GameEvents.BossHealth.Maximum:0}（" +
                    (boss.TestInTransition ? "進二階段的轉場中" : boss.TestStandingIdle ? "站著" : "出招中") + "）";
        if (player != null && player.IsDead) text += "\n\n你死了！馬上自動重來…";

        text += "\n\n【手把測試】" + PadSummary();
        text += "\n剛按的手把鍵：" + (Time.unscaledTime - lastPadTime < 3f ? lastPadText : "（按手把的鍵試試）");
        if (parry != null) text += "\n彈刀按鍵對應到：" + ParryControls();
        if (Time.unscaledTime - lastSnapbackTime < 2f) text += "\n" + lastSnapbackText;

        GUI.Label(new Rect(20, 20, Screen.width, Screen.height), text, style);
    }

    // ===== 手把測試用的小工具 =====

    void LateUpdate()
    {
        // 放在 LateUpdate：這時 PlayerParry 的 Update 已經跑完，看得出它有沒有開始彈刀
        if (parry == null) return;
        foreach (var pad in Gamepad.all)
        {
            if (!pad.leftShoulder.wasPressedThisFrame) continue;
            var action = parry.parryAction;
            Debug.Log($"{PadLogTag} L1 按下 → 彈刀按鍵有收到：{action.WasPressedThisFrame()}，正在彈刀：{parry.IsParrying}" +
                      $"（彈刀元件開著：{parry.enabled}，彈刀按鍵開著：{action.enabled}，允許彈刀：{parry.AllowParry}）" +
                      (parry.AllowParry ? "" : " → 手上拿著弓，所以不能彈刀（按 △ 或 Q 收起弓）"));
        }
    }

    void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device is Gamepad || device is Joystick)
            Debug.Log($"{PadLogTag} 裝置 {change}：{Describe(device)}");
    }

    /// <summary>第一次找到玩家時，把所有裝置和彈刀按鍵寫進 Console（只寫一次）</summary>
    void LogPadSetupOnce()
    {
        if (loggedSetup || parry == null) return;
        loggedSetup = true;
        foreach (var device in InputSystem.devices) Debug.Log($"{PadLogTag} 裝置：{Describe(device)}");
        var unsupported = new List<InputDeviceDescription>();
        InputSystem.GetUnsupportedDevices(unsupported);
        int unnamed = 0;
        foreach (var d in unsupported)
        {
            if (string.IsNullOrEmpty(d.product)) { unnamed++; continue; }
            Debug.Log($"{PadLogTag} Unity 不支援的裝置：{d.manufacturer} {d.product}（{d.interfaceName}）");
        }
        if (unnamed > 0) Debug.Log($"{PadLogTag} 另外有 {unnamed} 個沒有名字的 HID 裝置 Unity 不支援（電腦內建的東西，不用管）");
        Debug.Log($"{PadLogTag} 彈刀按鍵設定：{string.Join("、", parry.parryAction.bindings.Select(b => b.effectivePath))}" +
                  $"；實際對應到：{ParryControls()}");
    }

    /// <summary>手把（或 Unity 不認得型號的一般搖桿）上剛按下的鍵，顯示在畫面上並寫進 Console</summary>
    void ScanPadButtons()
    {
        foreach (var device in InputSystem.devices)
        {
            if (device is not Gamepad && device is not Joystick) continue;
            foreach (var control in device.allControls)
            {
                if (control is not ButtonControl button || control.synthetic || !button.wasPressedThisFrame) continue;
                string name = control.path.Substring(device.path.Length + 1);  // 例：leftShoulder、dpad/up
                lastPadText = $"{PsName(name)}（{name}）";
                lastPadTime = Time.unscaledTime;
                Debug.Log($"{PadLogTag} {device.displayName} 按下 {lastPadText}");
            }
        }

        // 鍵盤、滑鼠也記：Steam 之類的程式可能把手把的鍵「翻譯」成鍵盤／滑鼠鍵（例如 ✕ 變 Enter），
        // 只按手把卻出現鍵盤／滑鼠的紀錄，就是被翻譯了（11-20 驗證 Steam「支援 PlayStation 控制器」時加的）
        var keyboard = Keyboard.current;
        if (keyboard != null)
            foreach (var key in keyboard.allKeys)
                if (key != null && key.wasPressedThisFrame) Debug.Log($"{PadLogTag} 鍵盤 按下 {key.displayName}（{key.name}）");
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) Debug.Log($"{PadLogTag} 滑鼠 按下 左鍵");
            if (mouse.rightButton.wasPressedThisFrame) Debug.Log($"{PadLogTag} 滑鼠 按下 右鍵");
            if (mouse.middleButton.wasPressedThisFrame) Debug.Log($"{PadLogTag} 滑鼠 按下 中鍵");
        }
    }

    /// <summary>PlayerController 把搖桿回彈擋掉時，寫進 Console（開頭「[手把測試]」）並在左上角顯示一下</summary>
    void LogSnapback()
    {
        if (controller == null || controller.SnapbackIgnoredCount == loggedSnapbacks) return;
        loggedSnapbacks = controller.SnapbackIgnoredCount;
        lastSnapbackText = $"搖桿回彈已忽略：讀到左右 {controller.LastSnapbackInput:0.00}（剛剛往另一邊推到底，這一下當作沒推）";
        lastSnapbackTime = Time.unscaledTime;
        Debug.Log($"{PadLogTag} {lastSnapbackText}");
    }

    BowWeapon FindBow()
    {
        if (bow == null) bow = FindAnyObjectByType<BowWeapon>(FindObjectsInactive.Include);
        return bow;
    }

    string PadSummary()
    {
        var pads = InputSystem.devices.Where(d => d is Gamepad || d is Joystick).Select(Describe).ToList();
        return pads.Count == 0 ? "Unity 沒讀到手把" : string.Join("、", pads);
    }

    string ParryControls()
    {
        var controls = parry.parryAction.controls;
        return controls.Count == 0 ? "（沒有）" : string.Join("、", controls.Select(c => c.path));
    }

    static string Describe(InputDevice device)
    {
        string kind = device is Gamepad ? "手把" : device is Joystick ? "一般搖桿：Unity 不認得型號" :
            device is Keyboard ? "鍵盤" : device is Mouse ? "滑鼠" : "其他";
        return $"{device.displayName}（{device.layout}，{kind}）";
    }

    /// <summary>Unity 內部的按鍵名稱 → PS 手把上印的字</summary>
    static string PsName(string control) => control switch
    {
        "buttonSouth" => "✕ 叉",
        "buttonEast" => "○ 圈",
        "buttonWest" => "□ 方塊",
        "buttonNorth" => "△ 三角",
        "leftShoulder" => "L1",
        "rightShoulder" => "R1",
        "leftTrigger" or "leftTriggerButton" => "L2",
        "rightTrigger" or "rightTriggerButton" => "R2",
        "start" => "OPTIONS",
        "select" => "Create",
        "leftStickPress" => "L3（按下左搖桿）",
        "rightStickPress" => "R3（按下右搖桿）",
        "dpad/up" => "十字鍵 上",
        "dpad/down" => "十字鍵 下",
        "dpad/left" => "十字鍵 左",
        "dpad/right" => "十字鍵 右",
        "systemButton" => "PS 鍵",
        "touchpadButton" => "觸控板",
        "micButton" => "麥克風鍵",
        _ => control
    };
}
