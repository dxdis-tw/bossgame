
using UnityEngine;

public class BossBullet : MonoBehaviour, IParryable
{
    [Header("Runtime")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private TrailRenderer trail;

    [Header("Yellow Bullet")]
    [SerializeField] private Color yellowCore =
        new Color(1f, 0.78f, 0.12f);

    [Header("Red Bullet")]
    [SerializeField] private Color redCore =
        new Color(1f, 0.15f, 0.08f);

    [Header("Audio")]
    [SerializeField] private AudioClip yellowFireClip;
    [SerializeField] private AudioClip redFireClip;
    [SerializeField] private AudioClip yellowHitPlayerClip;
    [SerializeField] private AudioClip redHitPlayerClip;
    [SerializeField] private AudioClip parryClip;

    [SerializeField, Range(0f, 1f)]
    private float fireVolume = 0.5f;   // 12-07 D：火球音效改得更像火、更大聲（原本 0.25）

    [SerializeField, Range(0f, 1f)]
    private float hitVolume = 0.75f;   // 12-07 D：原本 0.55

    [SerializeField, Range(0f, 1f)]
    private float parryVolume = 0.5f;

    [Header("Life")]
    [SerializeField] private float lifeTime = 5f;

    private float damage;
    private bool canBeParried;
    private bool isParried;
    private bool consumed;
    internal object Burst { private get; set; }

    private GameObject owner;
    private GameObject ignoreTarget;
    private BossController ownerBoss;
    internal bool BelongsToBoss(BossController boss) => ownerBoss == boss;

    private SpriteRenderer glowRenderer;
    private BossBulletMoonfire moonfire;  // 月光火球外觀（12-07 D）

    private static Sprite energySprite;
    private static Material sharedTrailMaterial;

    private static AudioClip yellowFire;
    private static AudioClip redFire;
    private static AudioClip yellowHit;
    private static AudioClip redHit;
    private static AudioClip parrySound;
    private static AudioClip laserFire;

    private static float lastFireTime = -100f;

    // ========================================
    // Spawn：保留不需要 Prefab 的呼叫方式
    // ========================================

    public static BossBullet Spawn(
        Vector2 position,
        Vector2 velocity,
        float damage,
        bool canBeParried,
        GameObject owner,
        BossController boss,
        Transform parent = null)
    {
        return Spawn(
            null, position, velocity, damage,
            canBeParried, owner, boss, parent);
    }

    // ========================================
    // Spawn：支援 Prefab 呼叫方式
    // ========================================

    public static BossBullet Spawn(
        BossBullet prefab,
        Vector2 position,
        Vector2 velocity,
        float damage,
        bool canBeParried,
        GameObject owner,
        BossController boss,
        Transform parent = null)
    {
        BossBullet bullet;

        if (prefab != null)
        {
            bullet = Instantiate(
                prefab,
                position,
                Quaternion.identity,
                parent);
        }
        else
        {
            GameObject go = new GameObject(
                canBeParried
                ? "Yellow Boss Bullet"
                : "Red Boss Bullet");

            go.transform.SetParent(parent, false);
            go.transform.position = position;

            bullet = go.AddComponent<BossBullet>();
        }

        bullet.damage = damage;
        bullet.canBeParried = canBeParried;
        bullet.owner = owner;
        bullet.ownerBoss = boss;
        bullet.ignoreTarget = owner;
        bullet.isParried = false;
        bullet.consumed = false;

        bullet.SetupComponents();

        bullet.rb.linearVelocity = velocity;

        bullet.ApplyVisual();
        bullet.PlayFireSfx();

        bullet.SpawnBurst(
            position,
            bullet.GetBulletColor(),
            4,
            0.12f);

        Destroy(bullet.gameObject, bullet.lifeTime);

        return bullet;
    }

    // ========================================
    // 自動建立元件
    // ========================================

    private void SetupComponents()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        if (sr == null)
            sr = GetComponent<SpriteRenderer>();

        if (sr == null)
            sr = gameObject.AddComponent<SpriteRenderer>();

        sr.sprite = GetEnergySprite();
        sr.sortingOrder = 15;

        Collider2D col = GetComponent<Collider2D>();

        if (col == null)
        {
            CircleCollider2D circle =
                gameObject.AddComponent<CircleCollider2D>();

            circle.radius = 0.12f;
            col = circle;
        }

        col.isTrigger = true;

        if (trail == null)
            trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.sharedMaterial = GetTrailMaterial();
        trail.sortingOrder = 14;
        trail.minVertexDistance = 0.015f;
        trail.numCapVertices = 6;
        trail.numCornerVertices = 4;
        trail.autodestruct = false;

        if (glowRenderer == null)
        {
            GameObject glow = new GameObject("Energy Glow");

            glow.transform.SetParent(transform, false);

            glowRenderer = glow.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = GetEnergySprite();
            glowRenderer.sortingOrder = 13;
            glow.transform.localScale = Vector3.one * 1.8f;
        }

        if (moonfire == null)
            moonfire = GetComponent<BossBulletMoonfire>();

        if (moonfire == null)
            moonfire = gameObject.AddComponent<BossBulletMoonfire>();
    }

    // ========================================
    // 黃紅子彈外觀
    // ========================================

    private Color GetBulletColor()
    {
        if (isParried)
            return new Color(0.75f, 0.9f, 1f);

        return canBeParried ? yellowCore : redCore;
    }

    private void ApplyVisual()
    {
        Color color = GetBulletColor();

        sr.color = color;

        float size = canBeParried ? 0.9f : 1.15f;

        // 只調整顯示尺寸，不縮放整個物件
        sr.size = Vector2.one * size;

        Color glow = color;
        glow.a = 0.28f;

        glowRenderer.color = glow;

        trail.Clear();

        trail.time = canBeParried ? 0.16f : 0.23f;

        trail.startWidth =
            canBeParried ? 0.13f : 0.19f;

        trail.endWidth = 0f;

        Color endColor = color;
        endColor.a = 0f;

        trail.startColor = color;
        trail.endColor = endColor;

        if (isParried)
        {
            sr.color = Color.white;
            trail.startColor =
                new Color(0.8f, 0.95f, 1f);

            trail.time = 0.2f;
        }

        // 月光火球外觀：蓋掉上面的圓點、光暈、拖尾（找不到圖時維持原本的樣子）
        moonfire.Apply(sr, glowRenderer, trail, canBeParried, isParried);
    }

    // ========================================
    // 自動生成能量 Sprite
    // ========================================

    private static Sprite GetEnergySprite()
    {
        if (energySprite != null)
            return energySprite;

        const int size = 64;

        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false);

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - 31.5f) / 31.5f;
                float ny = (y - 31.5f) / 31.5f;

                float d = Mathf.Sqrt(nx * nx + ny * ny);

                float alpha =
                    Mathf.Clamp01((1f - d) * 2.4f);

                float brightness =
                    Mathf.Lerp(1f, 0.45f, d);

                texture.SetPixel(
                    x, y,
                    new Color(
                        brightness,
                        brightness,
                        brightness,
                        alpha));
            }
        }

        texture.Apply();

        energySprite = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            200f);

        return energySprite;
    }

    private static Material GetTrailMaterial()
    {
        if (sharedTrailMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
                sharedTrailMaterial = new Material(shader);
        }

        return sharedTrailMaterial;
    }

    // ========================================
    // IParryable
    // ========================================

    public bool CanBeParried()
    {
        return canBeParried && !isParried && !consumed;
    }

    public void Parry(Transform parrySource)
    {
        if (!CanBeParried())
            return;

        isParried = true;

        ignoreTarget = parrySource != null
            ? parrySource.gameObject
            : null;

        Vector2 velocity = rb.linearVelocity;

        Vector2 direction = -velocity.normalized;

        if (ownerBoss != null)
        {
            direction =
                ((Vector2)ownerBoss.transform.position
                - (Vector2)transform.position).normalized;
        }

        rb.linearVelocity =
            direction * velocity.magnitude * 1.6f;

        // 解除原本 Boss 的碰撞排除
        owner = null;

        ApplyVisual();

        PlayParrySfx();

        SpawnBurst(
            transform.position,
            Color.white,
            12,
            0.22f);
    }


    // 團隊 IParryable 介面要求的方法
    public void OnParried(GameObject parrier)
    {
        Transform parrySource =
            parrier != null ? parrier.transform : null;

        Parry(parrySource);
    }


    // ========================================
    // 碰撞與傷害
    // ========================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed)
            return;

        BossController hitBoss =
            other.GetComponentInParent<BossController>();

        // 成功彈反後只能傷害原本的 Boss
        if (isParried)
        {
            if (ownerBoss != null && hitBoss == ownerBoss)
            {
                IDamageable bossDamageable =
                    other.GetComponentInParent<IDamageable>();

                if (bossDamageable != null)
                {
                    consumed = true;

                    bossDamageable.TakeDamage(
                        new DamageInfo(
                            damage,
                            gameObject,
                            false));

                    SpawnBurst(
                        transform.position,
                        Color.white,
                        14,
                        0.25f);

                    moonfire.Break();
                    Destroy(gameObject);
                }
            }

            return;
        }

        if (BelongsTo(other.transform, owner))
            return;

        if (BelongsTo(other.transform, ignoreTarget))
            return;

        // 未反彈的子彈不傷害 Boss
        if (hitBoss != null)
            return;

        IDamageable damageable =
            other.GetComponentInParent<IDamageable>();

        if (damageable != null)
        {
            PlayerHealth player =
                other.GetComponentInParent<PlayerHealth>();

            if (player != null && player.IgnoresProjectileHits)
                return;

            damageable.TakeDamage(
                new DamageInfo(
                    damage,
                    gameObject,
                    canBeParried) { burst = Burst, guardHit = GuardHitKind.Bullet });

            // 玩家可能在 TakeDamage 內完成彈反
            // 此時不可刪除子彈
            if (isParried)
                return;

            consumed = true;

            if (player != null)
                PlayHitPlayerSfx();

            SpawnBurst(
                transform.position,
                GetBulletColor(),
                canBeParried ? 8 : 14,
                0.25f);

            moonfire.Break();
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
        {
            consumed = true;

            SpawnBurst(
                transform.position,
                GetBulletColor(),
                5,
                0.15f);

            moonfire.Break();
            Destroy(gameObject);
        }
    }

    private static bool BelongsTo(
        Transform target, GameObject root)
    {
        return root != null &&
            (target == root.transform ||
             target.IsChildOf(root.transform));
    }

    // ========================================
    // 發射及命中粒子
    // ========================================

    private void SpawnBurst(
        Vector3 position,
        Color color,
        int count,
        float duration)
    {
        GameObject fx =
            new GameObject("Boss Bullet Impact");

        fx.transform.SetParent(transform.parent, true);
        fx.transform.position = position;

        ParticleSystem ps =
            fx.AddComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;

        main.loop = false;
        main.playOnAwake = false;
        main.duration = duration;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(
                duration * 0.5f, duration);

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(1f, 3f);

        main.startSize =
            new ParticleSystem.MinMaxCurve(0.025f, 0.08f);

        main.startColor = color;
        main.gravityModifier = 0f;
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.03f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });

        fade.color = gradient;

        ParticleSystemRenderer renderer =
            ps.GetComponent<ParticleSystemRenderer>();

        renderer.sharedMaterial = GetTrailMaterial();
        renderer.sortingOrder = 20;

        ps.Play();
        ps.Emit(count);

        Destroy(fx, duration + 0.1f);
    }

    // ========================================
    // 音效
    // ========================================

    private void PlayFireSfx()
    {
        // 避免三連發同時疊加造成爆音
        if (Time.unscaledTime - lastFireTime < 0.035f)
            return;

        lastFireTime = Time.unscaledTime;

        EnsureAudio();

        AudioClip clip = canBeParried
            ? (yellowFireClip != null
                ? yellowFireClip : yellowFire)
            : (redFireClip != null
                ? redFireClip : redFire);

        PlaySound(clip, fireVolume);
    }

    private void PlayHitPlayerSfx()
    {
        EnsureAudio();

        AudioClip clip = canBeParried
            ? (yellowHitPlayerClip != null
                ? yellowHitPlayerClip : yellowHit)
            : (redHitPlayerClip != null
                ? redHitPlayerClip : redHit);

        PlaySound(clip, hitVolume);
    }

    private void PlayParrySfx()
    {
        EnsureAudio();

        PlaySound(
            parryClip != null ? parryClip : parrySound,
            parryVolume);
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (clip == null)
            return;

        GameObject sound = new GameObject("Boss SFX");

        sound.transform.position = transform.position;

        AudioSource source =
            sound.AddComponent<AudioSource>();

        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 0f;
        source.pitch = Random.Range(0.96f, 1.04f);
        source.playOnAwake = false;

        source.Play();

        Destroy(
            sound,
            clip.length / source.pitch + 0.1f);
    }

    // ========================================
    // 自動生成五種音效
    // ========================================

    /// <summary>
    /// Boss 的雷射開火時借用紅色子彈的發射聲（12-04 A 加，C 同意 A 代改 Boss/）：雷射沒有子彈，不會自己出聲。
    /// 音調壓低一點，聽起來比較重。
    /// </summary>
    public static void PlayLaserSound(Vector3 position, float volume)
    {
        EnsureAudio();
        if (laserFire != null)
        {
            SoundManager.PlayEffect(SoundManager.LaserFire, volume / 0.9f);  // 12-07 D：雷射自己的開火聲（吃音效音量設定）
            return;
        }
        if (redFire == null)
            return;

        GameObject sound = new GameObject("Boss SFX（雷射）");
        sound.transform.position = position;
        AudioSource source = sound.AddComponent<AudioSource>();
        source.clip = redFire;
        source.volume = volume;
        source.spatialBlend = 0f;
        source.pitch = 0.75f;
        source.playOnAwake = false;
        source.Play();
        Destroy(sound, redFire.length / source.pitch + 0.1f);
    }

    private static void EnsureAudio()
    {
        // 月光火球的音效（12-07 D）：有檔案就用，沒有才用下面程式產生的聲音
        if (yellowFire == null) yellowFire = Resources.Load<AudioClip>("Sounds/sfx_moonfire_fire_gold");
        if (redFire == null) redFire = Resources.Load<AudioClip>("Sounds/sfx_moonfire_fire_red");
        if (yellowHit == null) yellowHit = Resources.Load<AudioClip>("Sounds/sfx_moonfire_break_gold");
        if (redHit == null) redHit = Resources.Load<AudioClip>("Sounds/sfx_moonfire_break_red");
        if (parrySound == null) parrySound = Resources.Load<AudioClip>("Sounds/sfx_moonfire_parry");
        if (laserFire == null) laserFire = Resources.Load<AudioClip>("Sounds/sfx_laser_fire");

        if (yellowFire == null)
            yellowFire = GenerateSound(
                "Yellow Fire", 0.13f, 1300f, 450f, 0.12f);

        if (redFire == null)
            redFire = GenerateSound(
                "Red Fire", 0.22f, 420f, 75f, 0.32f);

        if (yellowHit == null)
            yellowHit = GenerateSound(
                "Yellow Hit", 0.16f, 600f, 100f, 0.5f);

        if (redHit == null)
            redHit = GenerateSound(
                "Red Hit", 0.26f, 220f, 45f, 0.65f);

        if (parrySound == null)
            parrySound = GenerateSound(
                "Parry", 0.32f, 1900f, 1200f, 0.08f);
    }

    private static AudioClip GenerateSound(
        string soundName,
        float duration,
        float startFrequency,
        float endFrequency,
        float noiseAmount)
    {
        const int sampleRate = 44100;

        int length =
            Mathf.CeilToInt(sampleRate * duration);

        float[] samples = new float[length];

        float phase = 0f;

        System.Random random =
            new System.Random(1234);

        for (int i = 0; i < length; i++)
        {
            float time = i / (float)sampleRate;
            float progress = i / (float)length;

            float frequency = Mathf.Lerp(
                startFrequency,
                endFrequency,
                progress);

            phase +=
                2f * Mathf.PI * frequency / sampleRate;

            float tone =
                Mathf.Sin(phase) * 0.65f +
                Mathf.Sin(phase * 2.01f) * 0.2f +
                Mathf.Sin(phase * 3.7f) * 0.1f;

            float noise =
                (float)(random.NextDouble() * 2.0 - 1.0);

            float attack =
                Mathf.Clamp01(time / 0.004f);

            float decay =
                Mathf.Pow(1f - progress, 2.5f);

            float envelope = attack * decay;

            samples[i] = Mathf.Clamp(
                (tone * (1f - noiseAmount) +
                 noise * noiseAmount) * envelope * 0.8f,
                -1f,
                1f);
        }

        AudioClip clip = AudioClip.Create(
            soundName,
            length,
            1,
            sampleRate,
            false);

        clip.SetData(samples, 0);

        return clip;
    }
}
