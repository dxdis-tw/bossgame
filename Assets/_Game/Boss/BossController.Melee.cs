using UnityEngine;
using Pose = DuelSwordRig.Pose;

/// <summary>
/// 2026-12-03 A：二階段的舊招（突進斬、近身快斬、跳砍、後跳接突進斬）拿著 D 的劍時要擺的姿勢。
/// 使用者：「舊招直接加回去，圖要重生、要一直握著刀」。
/// 姿勢圖是 Resources/DuelTrial/DuelMeleePoses.png（Codex 生、Boss/Tools~/build_duel_melee.ps1 切的，見 Boss/PROMPTS.md），
/// 圖上沒有畫劍，劍由 DuelSwordRig 疊在拳頭上（跟 D 的 DuelPoses 一樣）。
/// 劍的角度：0 = 刀尖朝下、90 = 朝前、180 = 朝上、超過 180 = 往後（DuelSwordRig.Held 的角度）。
/// 動畫的格數（24 fps）沿用原本的 Slash／JumpSlam 剪輯，招式的時間表沒有變。
/// </summary>
public partial class BossController
{
    void HoldMeleeFrame(string clip, int frame)
    {
        if (clip == "JumpSlam") HoldSlamFrame(frame);
        else HoldCutFrame(frame, currentState == BossState.QuickSlash);
    }

    /// <summary>突進斬／近身快斬：蓄力（快斬是舉刀過頭）→ 衝刺 → 揮刀 → 砍到 → 收刀 → D 的 Guard。</summary>
    void HoldCutFrame(int frame, bool overhead)
    {
        duel.Trail(frame >= SlashBeforeHit && frame < SlashFollowThrough);
        if (frame <= SlashWindup)
        {
            float u = (frame - 1f) / (SlashWindup - 1f);
            duel.Held(overhead ? Pose.CutOverhead : Pose.CutWindup, facing, Mathf.Lerp(71f, overhead ? 220f : 230f, u));
        }
        else if (frame < SlashBeforeHit) duel.Held(overhead ? Pose.CutOverhead : Pose.CutDash, facing, overhead ? 220f : 260f);
        else if (frame < SlashImpact) duel.Held(Pose.CutSwing, facing, 140f);
        else if (frame < SlashFollowThrough)
            duel.Held(Pose.CutStrike, facing, Mathf.Lerp(80f, 62f, (frame - SlashImpact) / (float)(SlashFollowThrough - SlashImpact)));
        else if (frame < SlashRest)
            duel.Held(Pose.CutRecover, facing, Mathf.Lerp(62f, 71f, (frame - SlashFollowThrough) / (float)(SlashRest - SlashFollowThrough)));
        else duel.Held(Pose.Guard, facing, 71f);
    }

    /// <summary>跳砍：蹲 → 起跳 → 上升 → 頂點 → 往下劈 → 插地（劍尖埋進地面）→ 拔刀 → 回到備戰。</summary>
    void HoldSlamFrame(int frame)
    {
        duel.SinkBlade(frame >= JumpImpact && frame < JumpRest);
        duel.Trail(frame >= JumpSwing && frame < JumpImpact);
        if (frame <= JumpCrouch) duel.Held(Pose.SlamCrouch, facing, 75f);
        else if (frame < JumpRise + 2) duel.Held(Pose.SlamTakeoff, facing, 170f);
        else if (frame < JumpApex) duel.Held(Pose.SlamRise, facing, 200f);
        else if (frame < JumpSwing) duel.Held(Pose.SlamApex, facing, 235f);
        else if (frame == JumpSwing) duel.Held(Pose.SlamApex, facing, 215f);
        else if (frame < JumpImpact)
            duel.Held(Pose.SlamChop, facing, Mathf.Lerp(140f, 40f, (frame - JumpSwing - 1) / (float)(JumpImpact - JumpSwing - 2)));
        else if (frame < JumpImpact + 2) duel.Held(Pose.SlamImpact, facing, 20f);
        else if (frame < JumpRest) duel.Held(Pose.SlamPull, facing, 35f);
        else duel.Held(Pose.SlamReady, facing, 71f);
    }

    /// <summary>沒有動畫剪輯的地方（後跳）直接擺姿勢。一階段（劍還插在地上）不理會。</summary>
    void HoldMeleePose(Pose pose, float angle)
    {
        if (duel != null && duel.InHand) duel.Held(pose, facing, angle);
    }

    /// <summary>一閃的位置：拿著劍時閃在新姿勢握劍的拳頭上；一階段（還沒拔劍，Test_A 按 3～6）用原本的數字。</summary>
    Vector2 CueOffset(Vector2 fallback, Pose pose)
    {
        if (duel == null || !duel.InHand) return fallback;
        Vector3 hand = duel.HandFor(pose, facing);
        return new Vector2((hand.x - transform.position.x) * facing, hand.y - transform.position.y);
    }
}
