using System;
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

    public GameFlowState State { get; private set; } = GameFlowState.Title;
    public GameObject ActiveStage { get; private set; }
    public GameObject SelectedWeaponPrefab { get; private set; }
    public bool CanStartBattle => battleTemplate != null &&
        (simulationMode || (bossPrefab != null && SelectedWeaponPrefab != null));
    public event Action StateChanged;

    GameFlowState resumeState;
    InputAction pauseAction;
    InputActionMap playerMap;
    bool originalInputEnabled;
    float originalTimeScale;
    float runningTimeScale;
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
        RestoreBehaviours();
        Time.timeScale = originalTimeScale;
        if (originalInputEnabled) playerMap?.Enable(); else playerMap?.Disable();
    }

    void OnDestroy()
    {
        pauseAction?.Dispose();
        ClearStage();
    }

    public void StartRun()
    {
        if (State != GameFlowState.Title || corridorTemplate == null) return;
        SelectedWeaponPrefab = null;
        ReplaceStage(corridorTemplate);
        if (weaponSelectionPrefab != null)
            Instantiate(weaponSelectionPrefab, FindMount("WeaponSelectionSpawn"));
        SetState(GameFlowState.Corridor);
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
        if (bossPrefab != null) Instantiate(bossPrefab, FindMount("BossSpawn"));
        SetState(GameFlowState.Battle);
    }

    public void ReturnToTitle()
    {
        ClearStage();
        SelectedWeaponPrefab = null;
        GameEvents.ResetSessionState();
        SetState(GameFlowState.Title);
    }

    public void TogglePause()
    {
        if (State == GameFlowState.Paused) SetState(resumeState);
        else if (State == GameFlowState.Battle || State == GameFlowState.Corridor)
        {
            resumeState = State;
            runningTimeScale = Time.timeScale;
            SetState(GameFlowState.Paused);
        }
    }

    void Win() { if (State == GameFlowState.Battle) SetState(GameFlowState.Victory); }
    void Lose() { if (State == GameFlowState.Battle) SetState(GameFlowState.Defeat); }

    void SetState(GameFlowState next)
    {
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
        else
        {
            playerMap?.Disable();
            // A 的彈刀有獨立 InputAction，因此同時暫停關卡內已啟用的行為元件。
            if (ActiveStage != null && suspended.Count == 0)
                foreach (var behaviour in ActiveStage.GetComponentsInChildren<MonoBehaviour>())
                    if (behaviour.enabled) { suspended.Add(behaviour); behaviour.enabled = false; }
        }
        bool frozen = State == GameFlowState.Paused || State == GameFlowState.Victory || State == GameFlowState.Defeat;
        Time.timeScale = frozen ? 0f : runningTimeScale;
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
        ActiveStage.SetActive(true);
    }

    void ClearStage()
    {
        suspended.Clear();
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
