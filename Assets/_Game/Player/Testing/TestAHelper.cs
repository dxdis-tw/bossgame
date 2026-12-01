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
///   - 隨時按 R 重新開始
///   - 按 B 叫出 C 的 Boss：編輯器裡用 C 的正式 Boss.prefab（有動畫，12-01 改）；找不到時用紅色方塊＋C 的 BossController。
///     射擊台會先關掉；左上角顯示 Boss 血量
///   - 按 2：Boss 還在一階段時直接扣到剩一半血 → 進二階段（測跳砍、近身快斬、突進斬用，12-01 加）
///   - 按 3：叫 Boss 馬上跳砍（看 12-01 新的跳砍動畫用，一階段也可以）
///   - 按 I：無敵開關。被打到照常判定（彈刀、衝刺躲開都照舊），只是馬上補滿血、不會死；
///     左上角顯示「被打到了」，看得出有沒有躲掉（測 Boss 招式用，12-01 加）
///   - 【手把測試】左上角顯示 Unity 讀到的手把、剛按的手把鍵、彈刀按鍵對應到哪些鍵；
///     也寫進 Console（開頭「[手把測試]」，Claude 可以從 Logs/Editor.log 讀）。11-20 查 PS5 手把 L1 不能彈刀時加的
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (SceneManager.GetActiveScene().name != SceneName || instance != null) return;
        var go = new GameObject("TestAHelper（測試用）");
        instance = go.AddComponent<TestAHelper>();
        DontDestroyOnLoad(go);  // 重新載入場景時保留自己
    }

    void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;
    void OnDisable() => InputSystem.onDeviceChange -= OnDeviceChange;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        if (player == null) player = FindAnyObjectByType<PlayerHealth>();
        if (parry == null) parry = FindAnyObjectByType<PlayerParry>();
        LogPadSetupOnce();
        ScanPadButtons();

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { Restart(); return; }
        if (keyboard != null && keyboard.bKey.wasPressedThisFrame) SpawnBoss();
        if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame) ForcePhaseTwo();
        if (keyboard != null && keyboard.digit3Key.wasPressedThisFrame) ForceJumpSlam();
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
    /// Boss 用 "Player" 標籤找玩家（Player.prefab 11-17 起有這個標籤）。已經有 Boss 就不重複叫
    /// </summary>
    void SpawnBoss()
    {
        if (FindAnyObjectByType<BossController>() != null) return;

        // 射擊台先關掉，才不會跟 Boss 的子彈混在一起
        foreach (var shooter in FindObjectsByType<TestShooter>()) shooter.enabled = false;

#if UNITY_EDITOR
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (prefab != null)
        {
            // Boss 的腳底在中心下方 0.8（D 的 Main 也是照這個放）
            var boss = Instantiate(prefab, new Vector3(BossSpawnX, FloorTop + 0.8f, 0f), Quaternion.identity);
            boss.name = "C 的 Boss（測試用，按 B 叫出）";
            return;
        }
#endif

        var go = new GameObject("C 的 Boss（測試用，按 B 叫出）");
        go.transform.position = new Vector3(BossSpawnX, -1.3f, 0f);  // 站在 Test_A 地板上（地板頂端 y = -2.5，Boss 高 2.4）
        go.transform.localScale = new Vector3(1.6f, 2.4f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        sr.color = new Color(0.55f, 0.2f, 0.2f);
        sr.sortingOrder = 5;
        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<BossController>();
    }

    /// <summary>
    /// 按 2：Boss 還在一階段時，直接扣到剩一半血 → 進二階段（做法跟 D 的 Test_D「PHASE II」按鈕一樣）。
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

    /// <summary>按 3：叫 Boss 馬上跳砍（進二階段的紅光演出中按沒反應，等演出完再按）</summary>
    void ForceJumpSlam()
    {
        var boss = FindAnyObjectByType<BossController>();
        if (boss != null) boss.ForceAttack(BossState.JumpSlam);
    }

    void Restart()
    {
        deadTimer = 0f;
        player = null;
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
        text += "\nR：重新開始　B：叫出 C 的 Boss　2：Boss 直接進二階段　3：Boss 馬上跳砍";
        text += godMode ? "\nI：無敵【開】被打到不扣血、不會死" : "\nI：無敵【關】";
        if (godMode && Time.unscaledTime - lastHitTime < 1.5f) text += "\n" + lastHitText;
        if (FindBow() != null)
            text += bow.gameObject.activeSelf ? "\n武器：弓（不能彈刀）　△ 或 Q：收起弓" : "\n武器：空手（可以彈刀）　△ 或 Q：拿出弓";
        if (FindAnyObjectByType<BossController>() != null && GameEvents.BossHealth.HasValue)
            text += $"\nBoss 血量 {GameEvents.BossHealth.Current:0} / {GameEvents.BossHealth.Maximum:0}";
        if (player != null && player.IsDead) text += "\n\n你死了！馬上自動重來…";

        text += "\n\n【手把測試】" + PadSummary();
        text += "\n剛按的手把鍵：" + (Time.unscaledTime - lastPadTime < 3f ? lastPadText : "（按手把的鍵試試）");
        if (parry != null) text += "\n彈刀按鍵對應到：" + ParryControls();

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
