using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Pose = DuelSwordRig.Pose;

public partial class BossController
{
    RisingCutEffects risingFx;
    RisingBlinkEffect blinkFx;
    bool blinkActive, restoreBlinkCollider;
    RigidbodyInterpolation2D priorInterpolation;
    internal bool RisingBlinkHidden => duel != null && duel.HiddenForBlink;
    internal bool BlinkShaderReady => blinkFx && blinkFx.Ready;
    const float BlinkSpacing = 1.45f;

    float ChooseBlinkLanding(float bossHalfWidth)
    {
        float targetX = PlayerX(transform.position.x);
        float front = player && player.TryGetComponent<PlayerController>(out var controller)
            ? controller.FacingDirection : -facing;
        // Keep both characters inside the arena; use the open side if there is no standing room in front.
        float clearance = bossHalfWidth + .10f;
        if (player && player.TryGetComponent<Collider2D>(out var targetBody)) clearance += targetBody.bounds.extents.x;
        return FindRisingLanding(targetX, front, clearance, minX, maxX);
    }

    internal static float FindRisingLanding(float targetX, float front, float clearance, float min, float max)
    {
        float preferred = Mathf.Clamp(targetX + front * BlinkSpacing, min, max);
        float alternate = Mathf.Clamp(targetX - front * BlinkSpacing, min, max);
        return (preferred - targetX) * front >= clearance || Mathf.Abs(alternate-targetX) <= Mathf.Abs(preferred-targetX)
            ? preferred : alternate;
    }

    void EndRisingBlink()
    {
        if (!blinkActive) return;
        blinkActive = false;
        duel.HideForBlink(false);
        duel.SetBlinkMaterial(null);
        if (bodyCollider) bodyCollider.enabled = restoreBlinkCollider;
        if (body) body.interpolation = priorInterpolation;
        blinkFx.Clear();
    }

    IEnumerator BlinkInFront(float floor)
    {
        if (!blinkFx) blinkFx = RisingBlinkEffect.Create(spriteRenderer);
        blinkActive = true;
        restoreBlinkCollider = bodyCollider && bodyCollider.enabled;
        if (body)
        {
            priorInterpolation = body.interpolation;
            body.interpolation = RigidbodyInterpolation2D.None;
        }
        float origin = transform.position.x;
        float height = 1.90f * Mathf.Abs(spriteRenderer.transform.lossyScale.y);
        duel.Held(Pose.Guard, facing, 71f);
        duel.SetBlinkMaterial(blinkFx.Silhouette);
        RisingBeat = "depart";
        blinkFx.Mark(origin, floor, facing, height, false);
        float start = Time.time;
        while (Time.time - start < .105f)
        {
            blinkFx.Fold(origin, floor, facing, height, Mathf.SmoothStep(0, 1, (Time.time - start) / .105f));
            yield return null;
        }
        duel.HideForBlink(true);
        duel.EdgeUp(true);  // 12-03 A（使用者）：上挑斬時刀刃朝上；在消失的時候換，看不到翻面
        // Sample body width while the collider still has valid bounds.
        float bossHalfWidth = bodyCollider ? bodyCollider.bounds.extents.x : .48f;
        if (bodyCollider) bodyCollider.enabled = false;
        RisingBeat = "absent";
        yield return new WaitForSeconds(.10f);
        float landing = ChooseBlinkLanding(bossHalfWidth);
        float sign = PlayerX(landing) >= landing ? 1 : -1;
        blinkFx.Mark(landing, floor, sign, height, true);
        RisingBeat = "arrival-mark";
        yield return new WaitForSeconds(.065f);
        var position = new Vector2(landing, groundY);
        if (body) body.position = position;
        transform.position = new Vector3(landing, groundY, transform.position.z);
        Physics2D.SyncTransforms();
        FacePlayerFrom(landing);
        duel.RisingPose(Pose.PullB, facing, -68, floor, true);
        blinkFx.Fold(landing, floor, facing, height, 1);
        duel.HideForBlink(false);
        RisingBeat = "reform";
        start = Time.time;
        while (Time.time - start < .105f)
        {
            blinkFx.Fold(landing, floor, facing, height, 1 - Mathf.SmoothStep(0, 1, (Time.time - start) / .105f));
            yield return null;
        }
        EndRisingBlink();
    }
    Vector2 risingContact;
    float deflectionStart, deflectionAngle;
    const float DeflectionDuration = .105f;

    void DeflectRisingCut()
    {
        deflectionStart = Time.time;
        duel.Held(Pose.DriveB, facing, 90);
        Vector2 forward = risingContact - (Vector2)duel.Hand;
        deflectionAngle = 97f + Mathf.Atan2(forward.y, Mathf.Max(.025f, forward.x * facing)) * Mathf.Rad2Deg;
        risingFx.BreakAt(risingContact);
    }

    bool ShowRisingDeflection()
    {
        if (currentState != BossState.Stagger || !risingFx || !risingFx.Broken) return false;
        float t = (Time.time - deflectionStart) / DeflectionDuration;
        if (t >= 1) return false;
        duel.Held(Pose.DriveB, facing, deflectionAngle + 26f * Mathf.SmoothStep(0, 1, t));
        return true;
    }
    readonly List<RaycastHit2D> risingHits = new List<RaycastHit2D>(8);
    internal string RisingBeat { get; private set; }
    internal bool RisingStoneReady => risingFx && risingFx.HasBackdrop;

    [ContextMenu("Preview rising cut (phase two guard)")]
    public void PreviewRisingCut()
    {
        if (Application.isPlaying && HoldingPhaseTwoGuard) StartAttack(BossState.RisingCut);
    }

    IEnumerator RisingCutRoutine()
    {
        FacePlayer();
        float floor = groundY - feetOffset;
        yield return BlinkInFront(floor);
        float sign = facing, x = transform.position.x;
        if (!risingFx) risingFx = RisingCutEffects.Create(spriteRenderer);
        RisingBeat = "wind";
        float start = Time.time;
        while (Time.time - start < .12f)
        {
            float u = Mathf.Clamp01((Time.time - start) / .12f);
            duel.RisingPose(Pose.PullB, sign, Mathf.SmoothStep(-68, -84, u), floor, true);
            yield return null;
        }
        duel.RisingPose(Pose.PullB, sign, -84, floor, true);
        RisingBeat = "tell";
        Vector2 hand = duel.Hand - transform.position;
        StartCoroutine(HandFlash(new Vector2(hand.x * sign, hand.y), slashCanBeParried, .58f));
        duel.Ring(.45f);
        yield return new WaitForSeconds(.25f);

        float endX = ClampX(x + sign * .63f);
        Vector2 seamStart = new Vector2(x + sign * .25f, floor + .22f);
        Vector2 seamEnd = new Vector2(endX + sign * 2.08f, floor + 2.65f);
        risingFx.Arm(seamStart, seamEnd);
        SoundManager.PlayEffect(SoundManager.BossSlash, .85f);
        RisingBeat = "swing";
        var filter = new ContactFilter2D();
        filter.SetLayerMask(slashHitLayers);
        filter.useTriggers = false;
        Vector2 oldTip = duel.Tip, oldGrip = duel.Hand;
        bool spent = false;
        start = Time.time;
        float uSwing;
        do
        {
            uSwing = Mathf.Clamp01((Time.time - start) / .23f);
            float eased = Mathf.SmoothStep(0, 1, uSwing);
            SetPosition(new Vector2(Mathf.Lerp(x, endX, eased), groundY));
            Pose pose = uSwing < .22f ? Pose.PullA : uSwing < .41f ? Pose.DriveA : uSwing < .70f ? Pose.DriveB : Pose.Lunge;
            duel.RisingPose(pose, sign, Mathf.Lerp(-84, 153, eased), floor, uSwing < .20f);
            Vector2 tip = duel.Tip, grip = duel.Hand;
            if (uSwing > .34f)
            {
                risingFx.Trace(tip);
                if (!spent) spent = SweepRisingEdge(oldGrip, oldTip, grip, tip, filter);
                if (currentState != BossState.RisingCut) yield break;
            }
            oldGrip = grip; oldTip = tip;
            if (uSwing < 1) yield return null;
        } while (uSwing < 1);

        RisingBeat = "hold";
        yield return new WaitForSeconds(.105f);
        RisingBeat = "split";
        risingFx.Split();
        SoundManager.Play(Resources.Load<AudioClip>("DuelTrial/StoneRelease"), .26f);
        yield return new WaitForSeconds(.27f);
        RisingBeat = "recover";
        duel.EdgeUp(false);  // 12-03 A：收刀時換回刀刃朝下
        start = Time.time;
        while (Time.time - start < .34f)
        {
            float u = (Time.time - start) / .34f;
            duel.Held(u < .25f ? Pose.Lunge : u < .59f ? Pose.DriveB : Pose.Guard, sign, Mathf.SmoothStep(153, 71, u));
            yield return null;
        }
        TransitionToState(BossState.Idle);
    }

    bool SweepRisingEdge(Vector2 oldGrip, Vector2 oldTip, Vector2 grip, Vector2 tip, ContactFilter2D filter)
    {
        if (!player) return false;
        // Sample the swept steel at sub-collider spacing, including on a slow render frame.
        int slices = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(oldTip, tip) / .095f));
        for (int i = 1; i <= slices; i++)
        {
            float t = i / (float)slices;
            Vector2 from = Vector2.Lerp(oldGrip, grip, t);
            Vector2 edge = Vector2.Lerp(oldTip, tip, t) - from;
            Physics2D.CircleCast(from, .045f, edge.normalized, filter, risingHits, edge.magnitude);
            foreach (var hit in risingHits)
            {
                if (hit.transform != player && !hit.transform.IsChildOf(player)) continue;
                var target = player.GetComponentInChildren<IDamageable>();
                if (target == null) continue;
                // The player's parry pose intercepts the sword in front of the chest.
                // Its forward step can bring the body collider into the low arc first.
                var bounds = hit.collider.bounds;
                risingContact = new Vector2(bounds.center.x - facing * (bounds.extents.x + .16f),
                    bounds.min.y + bounds.size.y * .74f);
                target.TakeDamage(DamageInfo.BossAttack(16f, SlashSource().gameObject, slashCanBeParried));
                return true;
            }
        }
        return false;
    }
}
