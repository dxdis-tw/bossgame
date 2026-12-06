using UnityEngine;

internal sealed partial class DuelSwordRig
{
    internal const int MotionFps = 24;
    internal const int RecoveryFrames = 144, DrawFrames = 48, SaluteFrames = 120;
    internal const int NoticeFrame = 17, StrikeFrame = 86;
    static MotionStrip recoveryMotion, drawMotion, saluteMotion;
    public ResourceRequest RecoveryLoad => recoveryMotion.Load;
    public ResourceRequest DrawLoad => drawMotion.Load;
    public ResourceRequest SaluteLoad => saluteMotion.Load;

    // The wrist coordinates and rotation keys follow the same eased timing as the baked drawings.
    static readonly int[] saluteKeys = { 0, 20, 30, 42, 65, 80, 83, 86, 90, 97, 104, 112, 119 };
    static readonly Vector2[] wrists = {
        new Vector2(.0095f,.8286f), new Vector2(.2619f,1.3667f), new Vector2(.306f,1.4784f),
        new Vector2(.1857f,1.781f), new Vector2(.1713f,1.8066f), new Vector2(-.4f,1.7429f),
        new Vector2(.4267f,1.6767f), new Vector2(.7026f,1.3405f), new Vector2(.8048f,1.181f),
        new Vector2(.9267f,.7888f), new Vector2(.9619f,.6143f), new Vector2(.569f,.8491f),
        new Vector2(.0095f,.8286f)
    };
    static readonly float[] angles = { 83f, 131f, 149f, 169f, 177f, 218f, 176f, 135f, 101f, 77f, 66f, 69f, 79f };

    static readonly int[] drawKeys = { 0, 12, 25, 38, 47 };
    static readonly Pose[] drawPoses = { Pose.Reach, Pose.PullA, Pose.PullB, Pose.PullC, Pose.Guard };

    static float Segment(int frame, int[] keys, out int key)
    {
        key = 0;
        while (key < keys.Length - 2 && frame > keys[key + 1]) key++;
        return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(keys[key], keys[key+1], frame));
    }

    public void ShowDraw(int frame, float sign)
    {
        float t = Segment(frame, drawKeys, out int key);
        Vector2 wrist = Vector2.Lerp(Grips[(int)drawPoses[key]], Grips[(int)drawPoses[key+1]], t);
        // The painted arm reaches for the fixed socket while both boots remain planted.
        wrist.x = Mathf.Lerp(Grips[(int)Pose.Reach].x, wrist.x, Mathf.SmoothStep(0, 1, (frame - 43f) / 4f));
        ShowTracked(drawMotion.Frame(frame), wrist, sign, key == drawKeys.Length-2 ? 83f*t : 0f);
    }

    public void ShowSalute(int frame, float sign)
    {
        float t = Segment(frame, saluteKeys, out int key);
        Vector2 wrist = Vector2.Lerp(wrists[key], wrists[key+1], t);
        ShowTracked(saluteMotion.Frame(frame), wrist, sign, Mathf.Lerp(angles[key], angles[key+1], t));
    }

    void ShowTracked(Sprite drawing, Vector2 wrist, float sign, float angle)
    {
        trackedHand = new Vector3(sign * wrist.x, wrist.y, 0);
        facing = sign;
        pose = Pose.Guard;
        original.forceRenderingOff = true;
        actor.enabled = true;
        actor.flipX = sign < 0;
        actor.sprite = drawing;
        glove.enabled = false;
        // The fist is painted closed; the real hilt passes behind its knuckles.
        blade.sortingOrder = original.sortingOrder - 1;
        PlaceBlade(Hand, sign * angle, sign);
    }

    public void Moonlight(float strength)
    {
        if (bladeMaterial) bladeMaterial.SetFloat("_Moonlight", strength);
    }

    sealed class MotionStrip
    {
        const int Columns = 12, Cell = 320;
        public ResourceRequest Load { get; }
        readonly Sprite[] cells;

        public MotionStrip(string resource, int count)
        {
            Load = Resources.LoadAsync<Texture2D>("DuelTrial/" + resource);
            cells = new Sprite[count];
        }

        public Sprite Frame(int index)
        {
            if (cells[index]) return cells[index];
            var atlas = (Texture2D)Load.asset;
            var rect = new Rect(index % Columns * Cell, atlas.height - (index / Columns + 1) * Cell, Cell, Cell);
            var sprite = Sprite.Create(atlas, rect, new Vector2(.5f, 20f / Cell), 125f, 0, SpriteMeshType.FullRect);
            cells[index] = sprite;
            return sprite;
        }
    }
}
