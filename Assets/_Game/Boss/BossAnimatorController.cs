using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BossAnimatorController : MonoBehaviour
{
    private Animator animator;
    private void Awake() { animator = GetComponent<Animator>(); }

    public void PlayState(BossState state)
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (animator.runtimeAnimatorController == null) return;
        string clip = "Idle";
        switch (state)
        {
            case BossState.Phase1Attack:
            case BossState.Phase2Attack:
            case BossState.UltimateAttack: clip = "Shoot"; break;
            case BossState.Phase2SlashAttack: clip = "Slash"; break;
            case BossState.Stagger: clip = "Stagger"; break;
            case BossState.Death: clip = "Death"; break;
            case BossState.Phase2Transition: clip = "Stagger"; break;
        }
        animator.Play(clip, 0, 0f);
    }
}
