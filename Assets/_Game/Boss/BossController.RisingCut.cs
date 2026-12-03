using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Pose = DuelSwordRig.Pose;

public partial class BossController
{
    RisingCutEffects risingFx;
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
        float sign = facing, x = transform.position.x, floor = groundY - feetOffset;
        if (!risingFx) risingFx = RisingCutEffects.Create(spriteRenderer);
        RisingBeat = "wind";
        float start = Time.time;
        while (Time.time - start < .33f)
        {
            float u = Mathf.Clamp01((Time.time - start) / .33f);
            duel.RisingPose(u < .38f ? Pose.Guard : Pose.PullB, sign, Mathf.SmoothStep(71, -84, u), floor, u > .52f);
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
        SoundManager.PlayEffect(SoundManager.SwordSwing, .78f);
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
                target.TakeDamage(new DamageInfo(16f, SlashSource().gameObject, slashCanBeParried));
                return true;
            }
        }
        return false;
    }
}
