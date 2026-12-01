using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public sealed class UchigatanaParryVisual : MonoBehaviour
{
    const float ReadyDuration = 0.045f;
    const float SlashDuration = 0.06f;
    const float SheatheDuration = 0.12f;
    const float FinishDuration = 3f;
    const float PoseWidthScale = 0.68f;
    const float PoseHeightScale = 0.95f;
    const float ParryAdvanceDistance = .65f;
    const float ParryAdvanceDuration = .10f;

    enum Phase { Idle, Ready, Slash, Sheathe, Finish }

    Rigidbody2D body;
    readonly RaycastHit2D[] advanceHits = new RaycastHit2D[16];
    float advanceRemaining, advanceTime;
    int advanceFacing;
    PlayerController player;
    PlayerParry parry;
    PlayerDash dash;
    PlayerHealth health;
    InputAction attackAction;  // 共用的攻擊鍵（滑鼠左鍵、手把 R1）：收刀站姿按了就結束（A 11-20 改，原本只認滑鼠左鍵）
    SpriteRenderer visual;
    SpriteRenderer ghost;
    SpriteRenderer pose;
    SpriteRenderer[] floatingWeapon;
    Sprite ready, slash, sheathe, finish;
    Phase phase;
    float elapsed;
    bool wasParrying;
    int lastParryCount;   // A 的 PlayerParry.ParryCount：連續彈刀時 IsParrying 一直是 true，靠這個知道又彈了一次（12-01 D 加）
    bool chainedParry;    // 這次是連續彈刀接的：重播揮刀，但不再往前踏
    bool visualWasHidden, ghostWasHidden;
    bool[] weaponWasHidden;

    void Start()
    {
        player = GetComponentInParent<PlayerController>();
        if (player == null || !player.TryGetComponent(out parry) ||
            !player.TryGetComponent(out PlayerAnimator animator) || animator.visual == null)
        {
            enabled = false;
            return;
        }

        player.TryGetComponent(out body);
        player.TryGetComponent(out dash);
        player.TryGetComponent(out health);
        attackAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Attack") : null;
        ready = Resources.Load<Sprite>("UchigatanaParry/Ready");
        slash = Resources.Load<Sprite>("UchigatanaParry/Slash");
        sheathe = Resources.Load<Sprite>("UchigatanaParry/Sheathe");
        finish = Resources.Load<Sprite>("UchigatanaParry/Finish");
        if (ready == null || slash == null || sheathe == null || finish == null)
        {
            Debug.LogWarning("打刀彈反影格未匯入，沿用原本的彈反外觀。", this);
            enabled = false;
            return;
        }

        floatingWeapon = GetComponentsInChildren<SpriteRenderer>(true);
        weaponWasHidden = new bool[floatingWeapon.Length];
        visual = animator.visual;
        var ghostTransform = visual.transform.Find("Crossfade Ghost");
        if (ghostTransform != null) ghost = ghostTransform.GetComponent<SpriteRenderer>();

        var overlay = new GameObject("Uchigatana Parry Pose");
        overlay.transform.SetParent(visual.transform, false);
        overlay.transform.localScale = new Vector3(PoseWidthScale, PoseHeightScale, 1f);
        pose = overlay.AddComponent<SpriteRenderer>();
        pose.sharedMaterial = visual.sharedMaterial;
        pose.sortingLayerID = visual.sortingLayerID;
        pose.sortingOrder = visual.sortingOrder;
        pose.enabled = false;
    }

    void LateUpdate()
    {
        if (pose == null || parry == null || player == null)
        {
            StopSequence();
            return;
        }

        bool chained = parry.IsParrying && wasParrying && parry.ParryCount != lastParryCount;
        bool startedParry = (parry.IsParrying && !wasParrying) || chained;
        wasParrying = parry.IsParrying;
        lastParryCount = parry.ParryCount;
        if (!parry.AllowParry || (health != null && health.IsDead) ||
            (dash != null && dash.IsDashing))
        {
            StopSequence();
            return;
        }

        if (startedParry)
        {
            chainedParry = chained;
            if (phase == Phase.Idle) HideOriginalRenderers();
            SetPhase(Phase.Ready, ready);
            return;
        }

        elapsed += Time.deltaTime;
        switch (phase)
        {
            case Phase.Ready when elapsed >= ReadyDuration:
                SetPhase(Phase.Slash, slash);
                break;
            case Phase.Slash when elapsed >= SlashDuration:
                SetPhase(Phase.Sheathe, sheathe);
                break;
            case Phase.Sheathe when elapsed >= SheatheDuration:
                if (CanHoldFinish()) SetPhase(Phase.Finish, finish);
                else StopSequence();
                break;
            case Phase.Finish when elapsed >= FinishDuration || !CanHoldFinish():
                StopSequence();
                break;
        }
    }

    void FixedUpdate()
    {
        if (advanceRemaining <= 0f || body == null || player == null ||
            !player.enabled || parry == null || !parry.enabled || Time.timeScale <= 0f) return;
        if (!player.IsGrounded || (health != null && health.IsDead) ||
            (dash != null && dash.IsDashing))
        {
            advanceRemaining = 0f;
            return;
        }

        float step = advanceRemaining * Mathf.Min(1f,
            Time.fixedDeltaTime / Mathf.Max(.001f, advanceTime));
        var filter = ContactFilter2D.noFilter;
        filter.useTriggers = false;
        int count = body.Cast(Vector2.right * advanceFacing, filter, advanceHits, step + .02f);
        for (int i = 0; i < count; i++)
            step = Mathf.Min(step, Mathf.Max(0f, advanceHits[i].distance - .02f));

        body.position += Vector2.right * (step * advanceFacing);
        advanceRemaining -= step;
        advanceTime -= Time.fixedDeltaTime;
        if (step <= 0f || advanceTime <= 0f) advanceRemaining = 0f;
    }
    bool CanHoldFinish()
    {
        return player.IsGrounded && Mathf.Abs(player.MoveInput) <= 0.01f &&
            !(attackAction?.WasPressedThisFrame() ?? false);
    }

    void SetPhase(Phase next, Sprite sprite)
    {
        phase = next;
        elapsed = 0f;
        pose.sprite = sprite;
        pose.flipX = visual.flipX;
        pose.flipY = visual.flipY;
        pose.enabled = true;
        if (next == Phase.Slash)
        {
            advanceFacing = player.FacingDirection;
            advanceRemaining = chainedParry ? 0f : ParryAdvanceDistance;
            advanceTime = ParryAdvanceDuration;
        }
    }

    void HideOriginalRenderers()
    {
        visualWasHidden = visual.forceRenderingOff;
        visual.forceRenderingOff = true;
        if (ghost != null)
        {
            ghostWasHidden = ghost.forceRenderingOff;
            ghost.forceRenderingOff = true;
        }
        for (int i = 0; i < floatingWeapon.Length; i++)
        {
            weaponWasHidden[i] = floatingWeapon[i].forceRenderingOff;
            floatingWeapon[i].forceRenderingOff = true;
        }
    }

    void StopSequence()
    {
        advanceRemaining = 0f;
        if (phase == Phase.Idle) return;
        phase = Phase.Idle;
        if (pose != null) pose.enabled = false;
        if (visual != null) visual.forceRenderingOff = visualWasHidden;
        if (ghost != null) ghost.forceRenderingOff = ghostWasHidden;
        for (int i = 0; i < floatingWeapon.Length; i++)
            if (floatingWeapon[i] != null) floatingWeapon[i].forceRenderingOff = weaponWasHidden[i];
    }

    public void InterruptForAttack() => StopSequence();

    void OnDisable() => StopSequence();

    void OnDestroy()
    {
        if (pose != null) Destroy(pose.gameObject);
    }
}
