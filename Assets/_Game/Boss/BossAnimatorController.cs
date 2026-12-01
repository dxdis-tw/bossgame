using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BossAnimatorController : MonoBehaviour
{
    private Animator animator;
    private void Awake() { animator = GetComponent<Animator>(); }

    public void PlayState(BossState state)
    {
        string clip = "Idle";
        switch (state)
        {
            case BossState.Phase1Attack:
            case BossState.Phase2Attack:
            case BossState.UltimateAttack:
            case BossState.BurstAttack: clip = "Shoot"; break;
            // 狙擊先瞄準（站著），開槍前 BossController 才換成 Shoot
            case BossState.SnipeAttack: clip = "Idle"; break;
            // 突進斬先預告（站著），衝出去時 BossController 才換成 Slash
            case BossState.Phase2SlashAttack: clip = "Idle"; break;
            case BossState.Backstep: clip = "Idle"; break;
            case BossState.Stagger: clip = "Stagger"; break;
            case BossState.Death: clip = "Death"; break;
            case BossState.Phase2Transition: clip = "Stagger"; break;
        }
        PlayClip(clip);
    }

    /// <summary>直接從頭播放某段動畫（Idle / Shoot / Slash / Stagger / Death）。</summary>
    public void PlayClip(string clip)
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (animator.runtimeAnimatorController == null) return;
        animator.Play(clip, 0, 0f);
    }
}
