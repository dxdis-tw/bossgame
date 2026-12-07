using System.IO;
using UnityEngine;

internal sealed partial class DuelSwordRig
{
    internal const int MotionFps = 30;
    internal const int RiseStartFrame = 24, ReachFrame = 107, RecoveryFrames = 137;
    internal const int DrawFrames = 66, SaluteFrames = 150, SalutePlayedFrames = 145;
    internal const int NoticeFrame = 34, SweepFrame = 98, StrikeFrame = 108;
    const float RecoveryPixelsPerUnit = 110f, TrackedPixelsPerUnit = 125f;
    const int DrawReleaseFrame = 53;
    const float PullBeat = .075f, DrawSpeed = 1.4f;
    internal const float DrawDuration = 3 * PullBeat + (DrawFrames - DrawReleaseFrame) / (DrawSpeed * MotionFps);

    // Let the lit blade breathe overhead, move it behind the shoulder, plant, then strike.
    const int HighFrame = 55, VerticalFrame = 80;
    const float HighTime = (float)HighFrame / MotionFps;
    const float VerticalTime = (float)VerticalFrame / MotionFps + .60f;
    internal const float RearTime = VerticalTime + .70f;
    internal const float SweepTime = RearTime + .25f;
    internal const float StrikeTime = SweepTime + (StrikeFrame - SweepFrame - 1) / (float)MotionFps;
    internal const float ControlsTime = StrikeTime - 1.02f;

    internal static int SaluteFrameAt(float seconds)
    {
        float cel;
        if (seconds < HighTime) cel = seconds * MotionFps;
        else if (seconds < VerticalTime) cel = Mathf.Lerp(HighFrame, VerticalFrame, Mathf.InverseLerp(HighTime, VerticalTime, seconds));
        else if (seconds < RearTime) cel = Mathf.Lerp(VerticalFrame, SweepFrame, Mathf.InverseLerp(VerticalTime, RearTime, seconds));
        else if (seconds < SweepTime) return SweepFrame;
        else cel = SweepFrame + 1 + (seconds - SweepTime) * MotionFps;
        return Mathf.Clamp(Mathf.FloorToInt(cel), 0, SalutePlayedFrames - 1);
    }

    // Draw the upward pull on the painted contact poses only. The omitted in-betweens
    // bend the torso around the fixed hilt. The blade and fist use the same cel index.
    internal static int DrawFrameAt(float elapsed)
    {
        if (elapsed < PullBeat) return 0;
        if (elapsed < 2 * PullBeat) return 14;
        if (elapsed < 3 * PullBeat) return 46;
        return Mathf.Min(DrawFrames - 1, DrawReleaseFrame +
            Mathf.FloorToInt((elapsed - 3 * PullBeat) * DrawSpeed * MotionFps));
    }
    static MotionStrip recoveryMotion, drawMotion, saluteMotion;
    public ResourceRequest RecoveryLoad => recoveryMotion.Load;
    public ResourceRequest DrawLoad => drawMotion.Load;
    public ResourceRequest SaluteLoad => saluteMotion.Load;

    static void LoadMoonMotion()
    {
        recoveryMotion = new MotionStrip("AwakeningMotion", RecoveryFrames, 224, RecoveryPixelsPerUnit);
        // These signed little-endian triples register each drawing's fist and blade:
        // local X and Y in 1/10000 world units, then rotation in hundredths of a degree.
        var data = Resources.Load<TextAsset>("DuelTrial/MoonGripMotion");
        using (var reader = new BinaryReader(new MemoryStream(data.bytes)))
        {
            drawMotion = new MotionStrip("SwordDrawMotion", DrawFrames, 256, TrackedPixelsPerUnit, reader);
            saluteMotion = new MotionStrip("MoonSaluteMotion", SaluteFrames, 288, TrackedPixelsPerUnit, reader);
        }
    }

    // 拔劍整段的劍畫在身體前面：握劍的是靠鏡頭這隻手，看得到劍柄在手上、劍身從石頭裡拔出來再往前甩。
    // 月光大斬第一格 Boss 會轉身面對玩家（整個鏡像），劍在那一刀換回身體後面，看不出來。
    public void ShowDraw(int frame, float sign) => ShowTracked(drawMotion, frame, sign, true);
    public void ShowSalute(int frame, float sign) => ShowTracked(saluteMotion, frame, sign, false);

    void ShowTracked(MotionStrip strip, int frame, float sign, bool bladeInFront)
    {
        Vector3 grip = strip.Grips[frame];
        trackedHand = new Vector3(sign * grip.x, grip.y, 0);
        facing = sign;
        pose = Pose.Guard;
        original.forceRenderingOff = true;
        actor.enabled = true;
        actor.flipX = sign < 0;
        actor.sprite = strip.Frame(frame);
        glove.enabled = false;
        blade.sortingOrder = original.sortingOrder + (bladeInFront ? 1 : -1);
        PlaceBlade(Hand, sign * grip.z, sign);
    }

    public void Moonlight(float strength)
    {
        if (bladeMaterial) bladeMaterial.SetFloat("_Moonlight", strength);
    }

    sealed class MotionStrip
    {
        const int Columns = 12, Width = 320;
        readonly int height;
        readonly float pixelsPerUnit;
        readonly Sprite[] cells;
        public ResourceRequest Load { get; }
        public Vector3[] Grips { get; }

        public MotionStrip(string resource, int count, int cellHeight, float pixelsPerUnit, BinaryReader reader = null)
        {
            Load = Resources.LoadAsync<Texture2D>("DuelTrial/" + resource);
            height = cellHeight;
            this.pixelsPerUnit = pixelsPerUnit;
            cells = new Sprite[count];
            if (reader == null) return;
            Grips = new Vector3[count];
            for (int i = 0; i < count; i++)
                Grips[i] = new Vector3(reader.ReadInt16() * .0001f, reader.ReadInt16() * .0001f, reader.ReadInt16() * .01f);
        }

        public Sprite Frame(int index, float ppuOverride = 0f)
        {
            if (cells[index]) return cells[index];
            var atlas = (Texture2D)Load.asset;
            var rect = new Rect(index % Columns * Width, atlas.height - (index / Columns + 1) * height, Width, height);
            cells[index] = Sprite.Create(atlas, rect, new Vector2(.5f, 20f / height), ppuOverride > 0f ? ppuOverride : pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return cells[index];
        }
    }
}
