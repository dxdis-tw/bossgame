using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>武器走廊左側的練習室。玩家、武器和大招條沿用走廊的同一份，開戰仍由 GameFlow 建立新的一場。</summary>
[DefaultExecutionOrder(-75)] // 在近戰武器（-50）讀取左鍵前，先排除按鈕點擊。
public sealed class CorridorPracticeRoom : MonoBehaviour
{
    // 兩個房間之間留空，避免在走廊射出的箭碰到砲台。
    static readonly Vector3 RoomOffset = Vector3.left * 32f;
    const float DoorReach = 1f;
    const float FadeTime = .16f;

    GameFlowController flow;
    PlayerController player;
    Rigidbody2D body;
    Camera view;
    CorridorWeaponSelection selection;
    InputAction attack;
    GameObject room;
    PracticeTurret turret;
    PracticeRoomHud hud;
    float leftWall, rightWall;
    bool inside;
    float fade;
    bool changingRoom;

    internal static void TryAttach(PlayerController player)
    {
        // Start 時 GameFlow 已經建好走廊出口。戰鬥、Test_A 與 D 的模擬模式都不建立。
        var stage = player.transform.parent;
        if (stage == null) return;
        var gate = stage.GetComponentInChildren<CorridorArenaGate>();
        if (gate == null) return;
        var flow = FindAnyObjectByType<GameFlowController>();
        if (flow == null || flow.simulationMode || flow.ArenaGate != gate || flow.ActiveStage != stage.gameObject) return;

        var left = stage.Find("Left Boundary")?.GetComponent<BoxCollider2D>();
        var right = stage.Find("Right Boundary")?.GetComponent<BoxCollider2D>();
        var floor = stage.Find("Ground")?.GetComponent<BoxCollider2D>();
        var selection = stage.GetComponentInChildren<CorridorWeaponSelection>();
        var view = Camera.main;
        if (left == null || right == null || floor == null || selection == null || view == null) return;

        var texture = Resources.Load<Texture2D>(PracticeTurret.TextureName);
        if (texture == null)
        {
            Debug.LogWarning("找不到練習砲台的圖片，略過練習室。", player);
            return;
        }

        var practice = stage.gameObject.AddComponent<CorridorPracticeRoom>();
        practice.flow = flow;
        practice.player = player;
        practice.body = player.GetComponent<Rigidbody2D>();
        practice.view = view;
        practice.selection = selection;
        practice.attack = InputSystem.actions.FindAction("Player/Attack");
        practice.leftWall = left.bounds.max.x;
        practice.rightWall = right.bounds.min.x;
        practice.BuildRoom(floor.bounds.max.y, texture);
        practice.hud = new PracticeRoomHud(FindAnyObjectByType<GameHud>(), view, practice.ToggleShooting, practice.FillUltimate);
    }

    void BuildRoom(float floorY, Texture2D texture)
    {
        room = new GameObject("Training Room");
        room.transform.SetParent(transform, false);
        room.transform.localPosition = RoomOffset;
        // 只複製地形與美術，不帶入另一套玩家、選武器或開戰邏輯。
        foreach (string part in new[] { "Ground", "Left Boundary", "Right Boundary", "Arena Foundation",
                                        "Stone Platform Facing", "Arena Backdrop" })
        {
            var source = transform.Find(part);
            if (source == null) continue;
            var copy = Instantiate(source, room.transform, false);
            if (part == "Arena Backdrop" && copy.TryGetComponent<SpriteRenderer>(out var wall))
            {
                wall.flipX = !wall.flipX;
                wall.color = new Color(.48f, .59f, .64f);
            }
        }

        // 用競技場出口的同一張光柱，左門翻面，回程的門維持朝右。
        var glow = flow.ArenaGate.GetComponentInChildren<SpriteRenderer>();
        if (glow != null)
        {
            var exit = Instantiate(glow, room.transform, true);
            exit.transform.position = glow.transform.position + RoomOffset;
            exit.color = new Color(1f, .83f, .51f, .55f);
            var entry = Instantiate(glow, transform, true);
            entry.transform.position = new Vector3(leftWall + rightWall - glow.transform.position.x,
                glow.transform.position.y, glow.transform.position.z);
            entry.flipX = true;
            entry.color = new Color(.55f, .86f, 1f, .55f);
        }

        turret = new GameObject("Practice Turret").AddComponent<PracticeTurret>();
        turret.transform.SetParent(room.transform, false);
        turret.transform.position = new Vector3((leftWall + rightWall) * .5f + RoomOffset.x, floorY, 0f);
        turret.Initialize(texture, player.GetComponentInChildren<SpriteRenderer>().sharedMaterial, player.transform);
        room.SetActive(false);
    }

    bool CanUseControls => inside && isActiveAndEnabled && !changingRoom && fade <= 0f &&
                           flow.State == GameFlowState.Corridor && !flow.IsEnteringArena;

    void ToggleShooting()
    {
        if (CanUseControls) turret.ToggleShooting();
    }

    /// <summary>
    /// 大招條一鍵加滿。走武器平常累積的同一條路（GameEvents.PlayerDamageDealt），
    /// 弓、打刀、大劍各自把自己的大招條加滿再通知 HUD；施放大招中武器本來就不收，按了沒反應。
    /// 開戰時 GameFlow 會歸零，不會帶進 Boss 戰。
    /// </summary>
    void FillUltimate()
    {
        if (!CanUseControls) return;
        var before = GameEvents.UltimateCharge;
        if (before.Maximum <= 0f || before.Current >= before.Maximum) return;
        GameEvents.RaisePlayerDamageDealt(before.Maximum);
        if (GameEvents.UltimateCharge.Current > before.Current) SoundManager.PlayClick();
    }

    void Update()
    {
        if (!inside || flow.State != GameFlowState.Corridor) return;
        var mouse = Mouse.current;
        // 點房裡的按鈕時不要順便揮刀、拉弓。只在攻擊鍵是這一下才按下去時清掉：
        // 手把 R1、鍵盤 Enter 早就按著在拉弓時不清，弓才不會被提早放掉（那時點滑鼠也不會多出一次攻擊）。
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && hud.OverButton(mouse.position.ReadValue())
            && attack != null && attack.WasPressedThisFrame())
            attack.Reset();

        // 走廊選武器的元件在房裡已停用，沿用同一組互動鍵。
        if (Keyboard.current?.fKey.wasPressedThisFrame == true || Gamepad.current?.buttonNorth.wasPressedThisFrame == true)
            ToggleShooting();
        // 一鍵充能：鍵盤 U（跟 Test_A 的「大招條加滿」同一個鍵）、手把 L2（遊戲裡沒有別的用途）。
        if (Keyboard.current?.uKey.wasPressedThisFrame == true || Gamepad.current?.leftTrigger.wasPressedThisFrame == true)
            FillUltimate();
    }

    void LateUpdate()
    {
        if (flow.State != GameFlowState.Corridor || flow.IsEnteringArena || view == null) return;

        float x = body.position.x - (inside ? RoomOffset.x : 0f);
        bool atDoor = inside ? x >= rightWall - DoorReach : x <= leftWall + DoorReach;
        bool armed = flow.SelectedWeaponPrefab != null;
        if (!changingRoom && fade <= 0f && atDoor && armed && player.CanMove)
            changingRoom = true;

        if (changingRoom || fade > 0f)
        {
            fade = Mathf.MoveTowards(fade, changingRoom ? 1f : 0f, Time.deltaTime / FadeTime);
            if (changingRoom && fade >= 1f)
            {
                SwitchRoom();
                changingRoom = false;
            }
        }

        hud.Refresh(inside, armed, turret, fade);
    }

    void SwitchRoom()
    {
        inside = !inside;
        // 暫停會停用所有啟用中的元件，恢復時也只開回這些元件。
        selection.enabled = !inside;
        if (inside) turret.ResetPractice();
        else turret.StopShooting();
        room.SetActive(inside);

        // 出門後留一段距離，長按方向鍵或衝刺都不會立刻被送回去。
        float destination = inside ? RoomOffset.x + rightWall - 4f : leftWall + 2.5f;
        Vector2 point = new Vector2(destination, body.position.y);
        body.position = point;
        player.transform.position = new Vector3(point.x, point.y, player.transform.position.z);
        player.Face(inside ? -1 : 1);
        view.transform.position += inside ? RoomOffset : -RoomOffset;
    }

    void OnDestroy()
    {
        // 暫停選單直接回標題時，這個元件已停用，仍須把鏡頭移回走廊。
        if (inside && view != null) view.transform.position -= RoomOffset;
        hud?.Dispose();
    }
}
