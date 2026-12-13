using System.Collections;
using UnityEngine;
using Pose = DuelSwordRig.Pose;

public partial class BossController
{
    SilverThreadDisplay silverThread;
    internal SilverThreadDisplay ThreadDisplay => silverThread;
    internal const float ThreadLock = .83f, ThreadSnap = 1.48f;
    const float ThreadDamage = 28f;

    [ContextMenu("Preview silver thread (phase two guard)")]
    public void PreviewSilverThread()
    {
        if (Application.isPlaying && HoldingPhaseTwoGuard) StartAttack(BossState.SilverThread);
    }

    IEnumerator ReflectSilverThread(Vector2 contact)
    {
        float start = Time.time;
        while (Time.time - start < .34f)
        {
            silverThread.Reflect(contact,Time.time-start);
            yield return null;
        }
        silverThread.Clear();
    }

    IEnumerator SilverThreadRoutine()
    {
        FacePlayer();
        if (silverThread == null) silverThread = new SilverThreadDisplay(spriteRenderer);
        var hurtbox = player ? player.GetComponent<Collider2D>() : null;
        float floor = groundY - feetOffset;
        float targetX = PlayerX(transform.position.x), targetY = floor + 1.15f;
        bool locked = false, goldCue = false, struck = false;
        float start = Time.time;
        silverThread.Begin();
        while (true)
        {
            float t = Time.time - start;
            if (!locked)
            {
                targetX = PlayerX(targetX);
                if (hurtbox) targetY = Mathf.Lerp(hurtbox.bounds.min.y, hurtbox.bounds.max.y, .86f);
                if (t >= ThreadLock) { locked = true; duel.Ring(.43f); }
            }
            Vector3 fingers;
            if (t < ThreadLock)
                fingers = duel.TraceSilverEdge(Mathf.SmoothStep(0, 1, t/ThreadLock), facing);
            else if (t < ThreadSnap)
                fingers = duel.TraceSilverEdge(1, facing);
            else
            {
                float age = t - ThreadSnap;
                float recover = Mathf.SmoothStep(0,1,(age-.49f)/.49f);
                duel.Held(age < .13f ? Pose.Snap : age < .67f ? Pose.Close : Pose.Guard, facing, Mathf.Lerp(112,71,recover));
                duel.SteelReflection(.17f, Mathf.Clamp01(1-age*4));
                fingers = duel.CastingHand;
            }
            silverThread.Show(t, targetX, targetY, fingers, facing, ThreadLock, ThreadSnap);
            if (!goldCue && t >= ThreadSnap - .24f)
            {
                goldCue = true;
                Vector2 offset = fingers - transform.position;
                StartCoroutine(HandFlash(new Vector2(offset.x*facing,offset.y), slashCanBeParried, .58f));
            }
            if (!struck && t >= ThreadSnap)
            {
                struck = true;
                silverThread.Snap();
                CameraShake.Shake(.13f);
                // The visible thread spans the battle lane. Only this instant can hit.
                if (hurtbox && hurtbox.enabled && hurtbox.bounds.min.y <= targetY+.045f &&
                    hurtbox.bounds.max.y >= targetY-.045f &&
                    hurtbox.bounds.max.x >= silverThread.Left && hurtbox.bounds.min.x <= silverThread.Right)
                {
                    var target = hurtbox.GetComponentInParent<IDamageable>();
                    target?.TakeDamage(DamageInfo.BossAttack(ThreadDamage, SlashSource().gameObject, slashCanBeParried));
                    if (currentState != BossState.SilverThread) yield break;
                }
            }
            if (t >= ThreadSnap + 1.03f) break;
            yield return null;
        }
        TransitionToState(BossState.Idle);
    }
}
