using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameFlowState { Title, Corridor, Battle, Paused, Victory, Defeat }

/// <summary>D 的場景流程。每次重試重新產生整個戰鬥，避免沿用死亡、衝刺及子彈狀態。</summary>
[DefaultExecutionOrder(-100)]
public sealed class GameFlowController : MonoBehaviour
{
    [Tooltip("未啟用的走廊範本；開始遊戲時複製一份")]
    public GameObject corridorTemplate;
    [Tooltip("未啟用的戰鬥範本；重試時重新複製")]
    public GameObject battleTemplate;
    [Tooltip("C 交付的 Boss Prefab；放在戰鬥範本的 BossSpawn")]
    public GameObject bossPrefab;
    [Tooltip("B 交付的走廊選武器 Prefab；選好後呼叫 SelectWeapon")]
    public GameObject weaponSelectionPrefab;
    [Tooltip("只供 Test_D 測試 UI 事件；正式 Main 必須關閉")]
    public bool simulationMode;
    [Tooltip("走進走廊右邊出口後，畫面轉黑多久才進入戰鬥（秒）")]
    public float gateTransitionTime = .35f;

    [Header("勝利演出（Boss 倒下 → 播死亡動畫 → 才跳出勝利視窗）")]
    [Tooltip("Boss 倒下後等多久才跳出勝利視窗（真實秒數，包含下面的慢動作）。0 = 立刻跳出。\n" +
             "注意：C 的 Boss 死亡後約 1.5 秒（遊戲時間）會自己消失；消失時會直接跳出視窗，所以太長也不會更久")]
    public float victoryDelay = 1.6f;
    [Tooltip("Boss 倒下那一下的時間速度：1 = 不放慢，0.3 = 30% 速度，之後慢慢回到正常")]
    [Range(.05f, 1f)] public float victorySlowMotionScale = .3f;
    [Tooltip("慢動作花多久回到正常速度（真實秒數）")]
    public float victorySlowMotionTime = .6f;
    [Tooltip("Boss 倒下後，鏡頭推近場上的女劍客，播放十秒勝利舞。可按鍵、滑鼠或手把跳過。")]
    public bool playVictoryCutscene = true;

    public GameFlowState State { get; private set; } = GameFlowState.Title;
    public GameObject ActiveStage { get; private set; }
    public GameObject SelectedWeaponPrefab { get; private set; }
    public bool CanStartBattle => battleTemplate != null &&
        (simulationMode || (bossPrefab != null && SelectedWeaponPrefab != null));
    /// <summary>走廊右邊的競技場出口；不在走廊時為 null。</summary>
    public CorridorArenaGate ArenaGate { get; private set; }
    /// <summary>玩家剛走進出口、畫面正在轉黑。</summary>
    public bool IsEnteringArena { get; private set; }
    /// <summary>Boss 剛倒下、正在播死亡動畫，還沒跳出勝利視窗（State 仍是 Battle）。</summary>
    public bool IsWinning { get; private set; }
    /// <summary>正在播勝利 CG（IsWinning 也是 true）。</summary>
    public bool IsPlayingVictoryCutscene { get; private set; }
    /// <summary>這一場的 Boss（沒有 Boss Prefab 的測試場景是 null）。</summary>
    public GameObject ActiveBoss => activeBoss;
    public event Action StateChanged;

    GameFlowState resumeState;
    PhysicsMaterial2D levelSideMaterial;
    InputAction pauseAction;
    InputActionMap playerMap;
    bool originalInputEnabled;
    float originalTimeScale;
    float runningTimeScale;
    GameObject activeBoss;
    VictoryCutscene activeCutscene;
    readonly List<MonoBehaviour> suspended = new List<MonoBehaviour>();

    void Awake()
    {
        originalTimeScale = Time.timeScale;
        runningTimeScale = originalTimeScale > 0f ? originalTimeScale : 1f;
        playerMap = InputSystem.actions?.FindActionMap("Player", false);
        originalInputEnabled = playerMap != null && playerMap.enabled;
        pauseAction = new InputAction("IntegrationPause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
        if (corridorTemplate != null) corridorTemplate.SetActive(false);
        if (battleTemplate != null) battleTemplate.SetActive(false);
        // 鏡頭小震動：掛在 Main Camera 上，自己聽 GameEvents（彈刀、受傷、打中 Boss…）
        var mainCamera = Camera.main;
        if (mainCamera != null && mainCamera.GetComponent<CameraShake>() == null)
            mainCamera.gameObject.AddComponent<CameraShake>();
        // 背景音樂和共用音效：音檔放在 Audio/Resources/Sounds/，沒有檔案就不播
        var sound = GetComponentInChildren<SoundManager>();
        if (sound == null) sound = new GameObject("Sound").AddComponent<SoundManager>();
        sound.transform.SetParent(transform, false);
        sound.Initialize(this);
        // 打擊手感：頓幀、Boss 閃白、火花、傷害數字、手把震動、彈刀演出（12-01）
        var feedback = GetComponent<HitFeedback>();
        if (feedback == null) feedback = gameObject.AddComponent<HitFeedback>();
        feedback.Initialize(this);
    }

    void OnEnable()
    {
        playerMap = InputSystem.actions?.FindActionMap("Player", false);
        GameEvents.PlayerDied += Lose;
        GameEvents.BossDied += Win;
        pauseAction.Enable();
        ApplyInputAndTime();
    }

    void Start()
    {
        GameEvents.ResetSessionState();
        StateChanged?.Invoke();
    }

    void Update()
    {
        if (pauseAction.WasPressedThisFrame()) TogglePause();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && (State == GameFlowState.Battle || State == GameFlowState.Corridor))
            TogglePause();
    }

    void OnDisable()
    {
        GameEvents.PlayerDied -= Lose;
        GameEvents.BossDied -= Win;
        pauseAction?.Disable();
        StopAllCoroutines();
        StopCutscene();
        IsEnteringArena = false;
        IsWinning = false;
        RestoreBehaviours();
        Time.timeScale = originalTimeScale;
        if (originalInputEnabled) playerMap?.Enable(); else playerMap?.Disable();
    }

    void OnDestroy()
    {
        pauseAction?.Dispose();
        ClearStage();
        if (levelSideMaterial != null) Destroy(levelSideMaterial);
    }

    public void StartRun()
    {
        if (State != GameFlowState.Title || corridorTemplate == null) return;
        SelectedWeaponPrefab = null;
        ReplaceStage(corridorTemplate);
        if (weaponSelectionPrefab != null)
            Instantiate(weaponSelectionPrefab, FindMount("WeaponSelectionSpawn"));
        CreateArenaGate();
        SetState(GameFlowState.Corridor);
    }

    // 走廊右邊的出口取代原本的 ENTER ARENA 按鈕：往右走進去就開戰。
    void CreateArenaGate()
    {
        Transform mount = null;
        foreach (var child in ActiveStage.GetComponentsInChildren<Transform>(true))
            if (child.name == "ArenaGate") { mount = child; break; }
        if (mount == null)
        {
            // 舊場景沒有出口掛點時，放在右邊牆的內側。
            mount = new GameObject("ArenaGate").transform;
            mount.SetParent(ActiveStage.transform, false);
            var wall = ActiveStage.transform.Find("Right Boundary");
            mount.localPosition = new Vector3(wall != null ? wall.localPosition.x - 1.4f : 10.8f, -1.5f, 0f);
        }
        var player = ActiveStage.GetComponentInChildren<PlayerController>();
        ArenaGate = mount.gameObject.AddComponent<CorridorArenaGate>();
        ArenaGate.Initialize(this, player != null ? player.transform : null);
    }

    /// <summary>玩家走進走廊出口時呼叫。還不能開戰（沒選武器、缺 Boss）就回傳 false，玩家會被右邊的牆擋住。</summary>
    public bool TryEnterArenaThroughGate()
    {
        if (State != GameFlowState.Corridor || IsEnteringArena || !CanStartBattle) return false;
        StartCoroutine(EnterArenaRoutine());
        return true;
    }

    IEnumerator EnterArenaRoutine()
    {
        IsEnteringArena = true;
        StateChanged?.Invoke();
        // 用不受暫停影響的時間；轉場中不接受暫停（見 TogglePause），HUD 依 IsEnteringArena 轉黑。
        float until = Time.unscaledTime + Mathf.Max(0f, gateTransitionTime);
        while (Time.unscaledTime < until)
        {
            if (State != GameFlowState.Corridor) { IsEnteringArena = false; yield break; }
            yield return null;
        }
        IsEnteringArena = false;
        BeginBattle();
    }

    /// <summary>B 傳入要裝在玩家 WeaponMount 下的武器 Prefab。不得傳入場景中的暫時物件。</summary>
    public void SelectWeapon(GameObject prefab)
    {
        if (State != GameFlowState.Corridor || prefab == null || prefab.scene.IsValid()) return;
        SelectedWeaponPrefab = prefab;
        StateChanged?.Invoke();
    }

    public void BeginBattle()
    {
        if (State != GameFlowState.Corridor || !CanStartBattle) return;
        CreateBattle();
    }

    public void RetryBattle()
    {
        if (State != GameFlowState.Victory && State != GameFlowState.Defeat) return;
        if (!CanStartBattle) return;
        CreateBattle();
    }

    void CreateBattle()
    {
        ReplaceStage(battleTemplate);
        if (SelectedWeaponPrefab != null) Instantiate(SelectedWeaponPrefab, FindMount("WeaponMount"));
        activeBoss = bossPrefab != null ? Instantiate(bossPrefab, FindMount("BossSpawn")) : null;
        if (activeBoss != null)
        {
            FacePlayer(activeBoss);
            if (activeBoss.TryGetComponent<BossController>(out _))
                activeBoss.transform.parent.gameObject.AddComponent<MoonfireArena>().Open(ActiveStage.transform);
        }
        SetState(GameFlowState.Battle);
    }

    // C 的 Boss 圖預設面向右（他在 Test_C 是在場景裡勾 Flip X），但 Boss 站在場地右邊、子彈從左手邊射出，
    // 所以生成後讓圖面向玩家。之後 C 在 Prefab 本身勾好 Flip X，這裡算出來的結果也一樣。
    void FacePlayer(GameObject boss)
    {
        var sprite = boss.GetComponent<SpriteRenderer>();
        var player = ActiveStage.GetComponentInChildren<PlayerController>();
        if (sprite == null || player == null) return;
        sprite.flipX = player.transform.position.x < boss.transform.position.x;
    }

    public void ReturnToTitle()
    {
        StopAllCoroutines();
        StopCutscene();
        IsEnteringArena = false;
        IsWinning = false;
        ClearStage();
        SelectedWeaponPrefab = null;
        GameEvents.ResetSessionState();
        SetState(GameFlowState.Title);
    }

    public void TogglePause()
    {
        if (IsEnteringArena || IsWinning) return;
        if (State == GameFlowState.Paused) SetState(resumeState);
        else if (State == GameFlowState.Battle || State == GameFlowState.Corridor)
        {
            HitFeedback.CancelHitStop();   // 頓幀中按暫停：先還原時間速度，繼續時才不會卡住
            resumeState = State;
            runningTimeScale = Time.timeScale;
            SetState(GameFlowState.Paused);
        }
    }

    void Win()
    {
        if (State != GameFlowState.Battle || IsWinning) return;
        HitFeedback.CancelHitStop();
        if (victoryDelay <= 0f) SetState(GameFlowState.Victory);
        else StartCoroutine(VictoryRoutine());
    }

    // Boss 倒下後先讓死亡動畫播完（開頭放慢一下），再跳出勝利視窗。
    // 這段時間 State 還是 Battle，但不能暫停、玩家死掉也不算輸，剩下的 Boss 子彈直接清掉。
    IEnumerator VictoryRoutine()
    {
        IsWinning = true;
        ClearBossProjectiles();
        StateChanged?.Invoke();   // HUD 收起暫停鈕、音樂淡出
        var dancePages = playVictoryCutscene ? VictoryCutscene.LoadAtlases() : null;
        bool hadBoss = activeBoss != null;
        float start = Time.unscaledTime;
        while (true)
        {
            float elapsed = Time.unscaledTime - start;
            if (elapsed >= victoryDelay) break;
            if (State != GameFlowState.Battle) { IsWinning = false; yield break; }
            // C 的 Boss 消失了就不用再等（不然畫面上會空一下）
            if (hadBoss && activeBoss == null) break;
            float t = victorySlowMotionTime > 0f ? Mathf.Clamp01(elapsed / victorySlowMotionTime) : 1f;
            Time.timeScale = runningTimeScale * Mathf.Lerp(victorySlowMotionScale, 1f, t * t * (3f - 2f * t));
            yield return null;
        }

        if (playVictoryCutscene && dancePages != null)
        {
            SuspendStage();
            Time.timeScale = 0f;
            foreach (var page in dancePages)
                if (!page.isDone) yield return page;
            var hud = FindAnyObjectByType<GameHud>();
            activeCutscene = VictoryCutscene.Play(ActiveStage, hud != null ? hud.titleOptionFont : null, dancePages);
            if (activeCutscene != null)
            {
                IsPlayingVictoryCutscene = true;
                StateChanged?.Invoke();
                while (activeCutscene != null && !activeCutscene.IsFinished) yield return null;
                activeCutscene = null;
                IsPlayingVictoryCutscene = false;
            }
        }
        IsWinning = false;
        SetState(GameFlowState.Victory);
    }

    void StopCutscene()
    {
        IsPlayingVictoryCutscene = false;
        if (activeCutscene != null) activeCutscene.Finish();
        activeCutscene = null;
    }

    void ClearBossProjectiles()
    {
        foreach (var bullet in FindObjectsByType<BossBullet>())
            if (bullet != null) Destroy(bullet.gameObject);
    }

    void Lose() { if (State == GameFlowState.Battle && !IsWinning) SetState(GameFlowState.Defeat); }

    void SetState(GameFlowState next)
    {
        HitFeedback.CancelHitStop();
        State = next;
        ApplyInputAndTime();
        StateChanged?.Invoke();
    }

    void ApplyInputAndTime()
    {
        bool playing = State == GameFlowState.Corridor || State == GameFlowState.Battle;
        if (playing)
        {
            RestoreBehaviours();
            playerMap?.Enable();
        }
        else SuspendStage();
        bool frozen = State == GameFlowState.Paused || State == GameFlowState.Victory || State == GameFlowState.Defeat;
        Time.timeScale = frozen ? 0f : runningTimeScale;
    }

    void SuspendStage()
    {
        playerMap?.Disable();
        // A 的彈刀有獨立 InputAction，因此同時暫停關卡內已啟用的行為元件。
        if (ActiveStage != null && suspended.Count == 0)
            foreach (var behaviour in ActiveStage.GetComponentsInChildren<MonoBehaviour>())
                if (behaviour.enabled) { suspended.Add(behaviour); behaviour.enabled = false; }
    }

    void RestoreBehaviours()
    {
        foreach (var behaviour in suspended) if (behaviour != null) behaviour.enabled = true;
        suspended.Clear();
    }

    void ReplaceStage(GameObject template)
    {
        ClearStage();
        GameEvents.ResetSessionState();
        ActiveStage = Instantiate(template);
        ActiveStage.name = template.name.Replace("Template", "Live");
        SmoothLevelSides(ActiveStage);
        ActiveStage.SetActive(true);
    }

    // 武器台和左右牆不給摩擦力。玩家程式每格都把水平速度設成「往前走」，
    // 貼著武器台側面按方向鍵起跳時，預設摩擦力（0.4）會把往上的速度吃掉，看起來像卡住跳不過去。
    // 地板不改：Boss 或之後的道具可能靠地板摩擦力停下來。已經指定材質的碰撞框也不動。
    void SmoothLevelSides(GameObject stage)
    {
        if (levelSideMaterial == null)
            levelSideMaterial = new PhysicsMaterial2D("Level Side (No Friction)") { friction = 0f, bounciness = 0f };
        foreach (var collider in stage.GetComponentsInChildren<Collider2D>(true))
        {
            string objectName = collider.gameObject.name;
            bool side = objectName.StartsWith("Weapon Pedestal") || objectName.EndsWith("Boundary");
            if (side && !collider.isTrigger && collider.attachedRigidbody == null && collider.sharedMaterial == null)
                collider.sharedMaterial = levelSideMaterial;
        }
    }

    void ClearStage()
    {
        CameraShake.Stop();
        suspended.Clear();
        ArenaGate = null;
        if (ActiveStage == null) return;
        // Destroy 在影格結束才執行；先關閉，避免舊 Boss 同一影格繼續發事件。
        ActiveStage.SetActive(false);
        Destroy(ActiveStage);
        ActiveStage = null;
    }

    Transform FindMount(string mountName)
    {
        foreach (var child in ActiveStage.GetComponentsInChildren<Transform>(true))
            if (child.name == mountName) return child;
        return ActiveStage.transform;
    }
}
