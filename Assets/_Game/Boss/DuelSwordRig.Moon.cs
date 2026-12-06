using System.IO;
using UnityEngine;

internal sealed partial class DuelSwordRig
{
    internal const int MotionFps = 30;
    internal const int RecoveryFrames = 204, DrawFrames = 66, TurnFrames = 22, SaluteFrames = 150;
    internal const int NoticeFrame = 43, SweepFrame = 98, StrikeFrame = 108;
    static MotionStrip recoveryMotion, drawMotion, turnMotion, saluteMotion;
    public ResourceRequest RecoveryLoad => recoveryMotion.Load;
    public ResourceRequest DrawLoad => drawMotion.Load;
    public ResourceRequest TurnLoad => turnMotion.Load;
    public ResourceRequest SaluteLoad => saluteMotion.Load;

    static void LoadMoonMotion()
    {
        recoveryMotion = new MotionStrip("AwakeningMotion", RecoveryFrames, 224);
        // These signed little-endian triples register each drawing's fist and blade:
        // local X and Y in 1/10000 world units, then rotation in hundredths of a degree.
        var data = Resources.Load<TextAsset>("DuelTrial/MoonGripMotion");
        using (var reader = new BinaryReader(new MemoryStream(data.bytes)))
        {
            drawMotion = new MotionStrip("SwordDrawMotion", DrawFrames, 256, reader);
            turnMotion = new MotionStrip("MoonTurnMotion", TurnFrames, 256, reader);
            saluteMotion = new MotionStrip("MoonSaluteMotion", SaluteFrames, 288, reader);
        }
    }

    public void ShowDraw(int frame, float sign) => ShowTracked(drawMotion, frame, sign);
    public void ShowSalute(int frame, float sign) => ShowTracked(saluteMotion, frame, sign);

    public void ShowTurn(int frame, float from)
    {
        ShowTracked(turnMotion, frame, from);
        // Turn the steel through depth. In profile its projected length shortens with the wrist rotation.
        float yaw = 180f * Mathf.SmoothStep(0, 1, frame / (float)(TurnFrames - 1));
        blade.transform.rotation = Quaternion.AngleAxis(from * yaw, Vector3.up) * blade.transform.rotation;
    }

    void ShowTracked(MotionStrip strip, int frame, float sign)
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
        blade.sortingOrder = original.sortingOrder - 1;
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
        readonly Sprite[] cells;
        public ResourceRequest Load { get; }
        public Vector3[] Grips { get; }

        public MotionStrip(string resource, int count, int cellHeight, BinaryReader reader = null)
        {
            Load = Resources.LoadAsync<Texture2D>("DuelTrial/" + resource);
            height = cellHeight;
            cells = new Sprite[count];
            if (reader == null) return;
            Grips = new Vector3[count];
            for (int i = 0; i < count; i++)
                Grips[i] = new Vector3(reader.ReadInt16() * .0001f, reader.ReadInt16() * .0001f, reader.ReadInt16() * .01f);
        }

        public Sprite Frame(int index)
        {
            if (cells[index]) return cells[index];
            var atlas = (Texture2D)Load.asset;
            var rect = new Rect(index % Columns * Width, atlas.height - (index / Columns + 1) * height, Width, height);
            cells[index] = Sprite.Create(atlas, rect, new Vector2(.5f, 20f / height), 125f, 0, SpriteMeshType.FullRect);
            return cells[index];
        }
    }
}
