using UnityEngine;

// The phase-change film owns these visuals. Its scaled clock also freezes the flying motes on pause.
internal sealed class DuelMoonlight : MonoBehaviour
{
    const float StrikeTime = (float)DuelSwordRig.StrikeFrame / DuelSwordRig.MotionFps;
    const float SweepStart = 80f / DuelSwordRig.MotionFps;
    const float WaveLife = 1.20f;
    const float MoteInterval = .049f;
    static readonly int BlendFrame = Shader.PropertyToID("_BlendFrame");
    static readonly Vector2 SwingPivot = new Vector2(.30f, .49f);
    // Leading tips picked on the painted cels, in bottom-left-origin cell UVs.
    static readonly Vector2[] swingTips = {
        new Vector2(.75f,.73f), new Vector2(.82f,.66f), new Vector2(.82f,.42f), new Vector2(.58f,.23f),
        new Vector2(.31f,.17f), new Vector2(.30f,.17f), new Vector2(.35f,.17f), new Vector2(.36f,.17f)
    };
    static Sprite[] auraFrames, swingFrames, waveFrames, moteSprites;
    static Material material;
    readonly SpriteRenderer[] motes = new SpriteRenderer[20];
    SpriteRenderer aura, swing, wave;
    MaterialPropertyBlock blend;
    DuelSwordRig rig;
    Vector3 release;
    float sign, scale, waveDrop;
    bool rang, struck;
    public float Lift { get; private set; }
    public float Lead { get; private set; }

    public static void Preload()
    {
        if (material && auraFrames[0]) return;
        auraFrames = Slice("MoonBladeAura", 4, 1, new Vector2(.5f, .05f));
        swingFrames = Slice("MoonSwing", 4, 2, SwingPivot);
        waveFrames = Slice("MoonWave", 2, 4, new Vector2(.91f, .47f));
        moteSprites = Slice("MoonMotes", 2, 2, Vector2.one * .5f);
        material = new Material(Resources.Load<Shader>("DuelTrial/MoonlightCut"));
    }

    static Sprite[] Slice(string name, int columns, int rows, Vector2 pivot)
    {
        var texture = Resources.Load<Texture2D>("DuelTrial/" + name);
        int w = texture.width / columns, h = texture.height / rows;
        var frames = new Sprite[columns * rows];
        for (int i = 0; i < frames.Length; i++)
        {
            var rect = new Rect(i % columns * w, (rows - 1 - i / columns) * h, w, h);
            // Each cell is one world unit high before the effect's physical scale is applied.
            frames[i] = Sprite.Create(texture, rect, pivot, h, 0, SpriteMeshType.FullRect);
        }
        return frames;
    }

    public void Begin(DuelSwordRig sword, SpriteRenderer actor, float direction)
    {
        rig = sword;
        sign = direction;
        scale = Mathf.Abs(actor.transform.lossyScale.y);
        blend = new MaterialPropertyBlock();
        aura = Layer("Moon blade aura", actor);
        swing = Layer("Moonlit blade sweep", actor);
        wave = Layer("Moonlight great slash", actor);
        for (int i = 0; i < motes.Length; i++)
        {
            motes[i] = Layer("Moon mote " + i, actor);
            motes[i].sprite = moteSprites[i % moteSprites.Length];
        }
    }

    SpriteRenderer Layer(string label, SpriteRenderer actor)
    {
        var sr = new GameObject(label).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sortingLayerID = actor.sortingLayerID;
        sr.sortingOrder = actor.sortingOrder + 4;
        sr.sharedMaterial = material;
        sr.enabled = false;
        return sr;
    }

    // Blend adjacent drawings in their original atlas. The wrapping neighbor can be in a different row.
    void SetFrame(SpriteRenderer sr, Sprite[] strip, int current, int next, float mix)
    {
        var from = strip[current];
        Vector2 shift = strip[next].rect.position - from.rect.position;
        sr.sprite = from;
        blend.SetVector(BlendFrame, new Vector4(shift.x / from.texture.width, shift.y / from.texture.height, mix, 0));
        sr.SetPropertyBlock(blend);
    }

    void Place(SpriteRenderer sr, Vector3 position, float degrees, float height, float mirror, float intensity)
    {
        sr.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, degrees));
        Vector3 parentScale = transform.lossyScale;
        sr.transform.localScale = new Vector3(mirror * height / parentScale.x, height / parentScale.y, 1);
        sr.color = new Color(1, 1, 1, intensity);
        sr.enabled = true;
    }

    public void Sample(float time)
    {
        float u = time - StrikeTime;
        float gather = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, 2.22f, time));
        float charge = gather * (1f - Mathf.SmoothStep(0, 1, (u + .15f) / .34f));
        if (!rang && time >= 1.75f) { rig.Ring(.40f); rang = true; }
        Lift = gather * (1f - Mathf.SmoothStep(0, 1, (u + .27f) / .56f));
        rig.Moonlight(charge);

        Vector3 axis = rig.Tip - rig.Hand;
        float length = axis.magnitude;
        aura.enabled = charge > .001f;
        if (aura.enabled)
        {
            float phase = time * 7f;
            int f = Mathf.FloorToInt(phase);
            SetFrame(aura, auraFrames, f % 4, (f + 1) % 4, phase - f);
            float angle = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg - 90f;
            Place(aura, rig.Hand + axis * .12f, angle, length * 1.24f, 1, charge);
        }

        float sweep = (time - SweepStart) * 12f;
        swing.enabled = sweep >= 0 && sweep < swingFrames.Length;
        if (swing.enabled)
        {
            int f = (int)sweep;
            int next = Mathf.Min(f + 1, 7);
            SetFrame(swing, swingFrames, f, next, sweep - f);
            Vector2 paintedTip = Vector2.Lerp(swingTips[f], swingTips[next], sweep - f) - SwingPivot;
            paintedTip.x *= sign * swingFrames[f].bounds.size.x;
            float rotation = Vector2.SignedAngle(paintedTip, axis);
            Place(swing, rig.Hand, rotation, length / paintedTip.magnitude, sign, Mathf.Clamp01(sweep * 1.6f));
        }

        if (u < 0) return;
        if (!struck)
        {
            struck = true;
            // Leave the live sword exactly once. The follow-through cannot drag the released wave back.
            release = rig.Tip;
            waveDrop = Mathf.Max(0, release.y - rig.Hand.y);
            SoundManager.PlayEffect(SoundManager.SwordHeavy, .85f);
        }
        float progress = Mathf.Clamp01(u / WaveLife);
        Lead = sign * 1.45f * Mathf.Sin(Mathf.PI * progress) * Mathf.SmoothStep(0, 1, u / .21f);
        wave.enabled = u < WaveLife;
        if (wave.enabled)
        {
            SampleWaveFrame(u);
            float height = scale * Mathf.Lerp(2.05f, 3.15f, Mathf.SmoothStep(0, 1, u / .20f));
            // The small birth cel ends short of the fully-grown leading rim.
            float birthOffset = .20f * (1 - Mathf.Clamp01(u / .082f)) * waveFrames[0].bounds.size.x * height;
            Place(wave, WaveTip(u) + Vector3.right * (sign * birthOffset), 0, height, sign,
                Mathf.Clamp01((WaveLife - u) / .12f));
        }
        SampleMotes(u);
    }

    void SampleWaveFrame(float u)
    {
        // Two launch cels, two passes through 3–6, then the two dissipating cels.
        const float tick = .082f;
        float phase = u / tick;
        int step = Mathf.FloorToInt(phase);
        if (step < 10)
        {
            int f = step < 2 ? step : 2 + (step - 2) % 4;
            int next = step == 5 ? 2 : f + 1;
            SetFrame(wave, waveFrames, f, next, phase - step);
        }
        else
        {
            float fade = Mathf.Clamp01((u - 10 * tick) / .19f);
            SetFrame(wave, waveFrames, fade < 1 ? 6 : 7, 7, fade);
        }
    }

    Vector3 WaveTip(float age)
    {
        float t = Mathf.Clamp01(age / WaveLife);
        float x = 6.7f * t * (1.65f - .65f * t);
        float drop = waveDrop * Mathf.SmoothStep(0, 1, age / .65f);
        return release + new Vector3(sign * x * scale, -drop, 0);
    }

    void SampleMotes(float u)
    {
        for (int i = 0; i < motes.Length; i++)
        {
            var sr = motes[i];
            float birth = .035f + i * MoteInterval;
            float age = u - birth;
            float life = .24f + (i * 7 % 11) * .018f;
            sr.enabled = age >= 0 && age < life;
            if (!sr.enabled) continue;
            float t = age / life;
            float rim = Mathf.Sin(i * 2.4f);
            // Use the wave's historical position so each mote detaches in arena space.
            Vector3 point = WaveTip(birth) + new Vector3(
                -sign * (.18f + (i * 5 % 9) * .095f + t * .36f),
                .36f * rim + t * (.12f + .37f * rim), 0) * scale;
            float size = (.14f + (i % 4) * .046f) * scale * (1 - .35f * t);
            float alpha = Mathf.SmoothStep(0, 1, age / .045f) * (1 - Mathf.SmoothStep(0, 1, t));
            Place(sr, point, sign * (i * 43f + 20f * t), size, sign, alpha);
        }
    }

    public void Finish()
    {
        aura.enabled = swing.enabled = wave.enabled = false;
        foreach (var mote in motes) mote.enabled = false;
        Lift = Lead = 0f;
        rig.Moonlight(0f);
    }
}
