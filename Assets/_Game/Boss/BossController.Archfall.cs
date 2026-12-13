using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Pose = DuelSwordRig.Pose;

public partial class BossController
{
    internal ArchfallDisplay ActiveArchfall { get; private set; }
    readonly List<Collider2D> archContacts=new List<Collider2D>(8);
    ContactFilter2D archFilter;
    bool archContactSpent;

    [ContextMenu("Preview Archfall (phase two guard)")]
    public void PreviewArchfall()
    {
        if(Application.isPlaying && HoldingPhaseTwoGuard) StartAttack(BossState.Archfall);
    }

    IEnumerator ArchfallRoutine()
    {
        FacePlayer();
        archContactSpent=false;
        archFilter=new ContactFilter2D();
        archFilter.SetLayerMask(slashHitLayers);
        archFilter.useTriggers=false;
        ActiveArchfall=new ArchfallDisplay(spriteRenderer,groundY-feetOffset,PlayerX(transform.position.x),minX,maxX);
        duel.Ring(.52f);
        System.Action<float,float,float> sweep=HitFallingBlade;
        float start=Time.time;
        float elapsed=0;
        while(elapsed<ArchfallDisplay.Duration)
        {
            elapsed=Time.time-start;
            Pose pose=elapsed<.17f ? Pose.Call : elapsed<1.18f ? Pose.Cast :
                elapsed<1.36f ? Pose.Snap : elapsed<1.97f ? Pose.Close : Pose.Guard;
            duel.Held(pose,facing,pose==Pose.Guard ? 71f : 81f);
            ActiveArchfall.Step(elapsed,sweep);
            yield return null;
        }
        TransitionToState(BossState.Idle);
    }

    void HitFallingBlade(float x,float bottom,float top)
    {
        if(archContactSpent || !player) return;
        Physics2D.OverlapBox(new Vector2(x,(bottom+top)*.5f),new Vector2(.52f,top-bottom),0,archFilter,archContacts);
        foreach(var col in archContacts)
        {
            if(col.transform!=player && !col.transform.IsChildOf(player)) continue;
            var target=player.GetComponentInChildren<IDamageable>();
            if(target!=null)
            {
                archContactSpent=true;
                target.TakeDamage(DamageInfo.BossAttack(18f,gameObject));
            }
            break;
        }
    }

    void ClearArchfall()
    {
        ActiveArchfall?.Dispose();
        ActiveArchfall=null;
    }
}
