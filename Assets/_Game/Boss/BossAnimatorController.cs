using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BossAnimatorController : MonoBehaviour
{
    // C 的動畫每秒 12 格（BossPrefabBuilder 建的）
    private const float FramesPerSecond = 12f;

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
            case BossState.BurstAttack: HoldFrame("Shoot", 1); return;
            // 狙擊先瞄準（站著），開槍前 BossController 才換成 Shoot
            case BossState.SnipeAttack: clip = "Idle"; break;
            // 刀砍類：BossController 進招式後馬上用 HoldFrame 換成某一格（突進斬、近身快斬用 Slash，跳砍用 JumpSlam）
            case BossState.Phase2SlashAttack:
            case BossState.QuickSlash:
            case BossState.JumpSlam: clip = "Idle"; break;
            case BossState.Backstep: clip = "Idle"; break;
            case BossState.Stagger: clip = "Stagger"; break;
            case BossState.Death: clip = "Death"; break;
            case BossState.Phase2Transition: clip = "Stagger"; break;
        }
        PlayClip(clip);
    }

    /// <summary>直接從頭播放某段動畫（Idle / Shoot / Slash / Stagger / Death / JumpSlam）。</summary>
    public void PlayClip(string clip)
    {
        if (!Ready()) return;
        animator.speed = 1f;  // HoldFrame 會把速度設成 0，換招時一定要設回來
        animator.Play(clip, 0, 0f);
    }

    /// <summary>停在某段動畫的第幾格（從 1 開始數），例如 HoldFrame("Slash", 4) = 刀舉過頭。</summary>
    public void HoldFrame(string clip, int frame)
    {
        if (!Ready()) return;
        animator.speed = 0f;
        animator.Play(clip, 0, FrameTime(clip, frame));
        animator.Update(0f);  // 馬上換圖，不用等下一格
    }

    /// <summary>從某段動畫的第幾格（從 1 開始數）開始正常播放。</summary>
    public void PlayFrom(string clip, int frame)
    {
        if (!Ready()) return;
        animator.speed = 1f;
        animator.Play(clip, 0, FrameTime(clip, frame));
    }

    private bool Ready()
    {
        if (animator == null) animator = GetComponent<Animator>();
        return animator != null && animator.runtimeAnimatorController != null;
    }

    /// <summary>第 frame 格的正規化時間（0～1）。取那一格的正中間，避免剛好落在兩格交界。</summary>
    private float FrameTime(string clip, int frame)
    {
        float length = ClipLength(clip);
        if (length <= 0f) return 0f;
        return Mathf.Clamp01((frame - 0.5f) / FramesPerSecond / length);
    }

    private float ClipLength(string clip)
    {
        foreach (AnimationClip c in animator.runtimeAnimatorController.animationClips)
            if (c != null && c.name == "Boss_" + clip) return c.length;
        return 0f;
    }
}
