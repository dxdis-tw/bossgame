using UnityEngine;

/// <summary>
/// 練習室的砲台（12-15 由木樁改成砲台）。
/// - 可以打：記命中數和傷害（隔 3 秒沒打就重新算）。大招條由原本的武器自己累積，這裡不另外發事件。
/// - 可以開關零傷害的練習彈：黃、紅輪流，開火前砲口先亮（黃＝可以彈、紅＝不能彈），一律朝玩家那一側水平射。
/// - 砲口轉向玩家那一側；轉向中先不開火，轉好後預警的光從頭亮。開火有後座，被打到會震一下、閃亮。
/// - 黃彈被彈回來打到砲台會碎掉，砲台震一下（不算傷害）。
/// </summary>
public sealed class PracticeTurret : MonoBehaviour, IDamageable
{
    public const string TextureName = "PracticeTurret";   // Resources/PracticeTurret.png（側面、砲口朝右）

    // 圖上的位置（像素，左上角是原點），照 PracticeTurret.png（632x568）量的；換圖要重量。
    const float TopPixel = 3f;            // 砲台最上面（尖頂）
    const float BottomPixel = 562f;       // 底座的底
    const float PivotPixelX = 255f;       // 底座中間：轉向時繞這裡轉
    static readonly Vector2 MuzzlePixel = new Vector2(624f, 198f);   // 砲口中間，子彈從這裡出來（離地約 1.1，跟 Boss 的子彈一樣高）

    public const float Height = 1.7f;     // 砲台含尖頂在遊戲裡多高（單位；主角約 1.5）
    // 打得到的範圍（單位，從底座中間算，朝右時）：後面到球體後緣、前面到砲口附近、高度到城垛（尖頂不算）。
    const float BoxBack = .7f, BoxFront = 1.05f, BoxHeight = 1.55f;
    const float ResetAfter = 3f;          // 隔幾秒沒打，命中數和傷害重新算
    const float FirstShotDelay = .6f;
    const float ShotInterval = 1.5f;
    const float ShotSpeed = 9f;
    const float ChargeTime = .35f;        // 開火前砲口亮多久
    const float FlashTime = .14f;         // 開火時砲口的閃光
    const float TurnTime = .2f;           // 轉向要幾秒
    const float TurnDeadZone = .35f;      // 玩家離砲台中間這麼近時不轉，穿過去時才不會一直來回轉
    const float RecoilDistance = .16f;
    const float RecoilTime = .26f;
    const float FlinchTime = .24f;
    static readonly Color Tint = new Color(.88f, .88f, .86f);  // 壓暗一點，配合昏暗的練習室；被打時閃回原色
    static readonly Color YellowShot = new Color(1f, .84f, .38f);
    static readonly Color RedShot = new Color(1f, .3f, .24f);

    Transform player;
    Transform shots;
    float shotTimer;
    bool nextYellow;
    public bool IsShooting => shots != null;

    Transform art;                        // 轉向、後座、受擊震動都動這個，判定框不動
    BoxCollider2D box;
    SpriteRenderer body, glow, core;
    Sprite sprite;
    Vector2 muzzle;                       // 朝右時砲口相對底座中間的位置（單位）
    float turn = 1f;                      // 1＝朝右、-1＝朝左，中間＝轉到一半
    int aim = 1;                          // 要朝哪一邊
    int boxFacing;                        // 判定框目前朝哪邊（0＝還沒設）
    float recoilAge = 99f, flashAge = 99f, flinchAge = 99f;   // 開火後座、砲口閃光、受擊震動各過了幾秒
    Color flashColor;
    float lastHitTime = -99f, flinchDirection;

    public int Hits { get; private set; }
    public float Damage { get; private set; }
    public float LastHit { get; private set; }
    public float HitAge => Time.time - lastHitTime;
    /// <summary>傷害數字從這裡往上飄（砲台頭上）。</summary>
    public Vector3 LabelAnchor => transform.position + Vector3.up * (Height + .5f);

    public void Initialize(Texture2D texture, Material material, Transform player)
    {
        this.player = player;
        // 跟 Boss 一樣用觸發框，玩家能穿過，兩種箭也都能打中。
        var rigid = gameObject.AddComponent<Rigidbody2D>();
        rigid.bodyType = RigidbodyType2D.Kinematic;
        rigid.useFullKinematicContacts = true;
        box = gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(BoxBack + BoxFront, BoxHeight);

        // 像素換成遊戲單位。pivot 在底座中間的底部：底座貼地，轉向時繞這裡轉。
        float pixelsPerUnit = (BottomPixel - TopPixel) / Height;
        var pivot = new Vector2(PivotPixelX / texture.width, 1f - BottomPixel / texture.height);
        sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        muzzle = new Vector2(MuzzlePixel.x - PivotPixelX, BottomPixel - MuzzlePixel.y) / pixelsPerUnit;

        art = new GameObject("Turret Art").transform;
        art.SetParent(transform, false);
        body = NewRenderer("Turret", sprite, material, 6);
        body.color = Tint;

        // 砲口的光借弓的大招的柔光圖和不受 2D 燈光影響的材質（都是 A 的），才像真的在發光。找不到圖就不亮，照樣開火。
        var soft = Resources.Load<Sprite>("BowUltimate/BowUlt_Glow");
        if (soft != null)
        {
            var unlit = BowUltimateFx.SpriteMaterial != null ? BowUltimateFx.SpriteMaterial : material;
            glow = NewRenderer("Muzzle Glow", soft, unlit, 7);
            core = NewRenderer("Muzzle Core", soft, unlit, 8);
            glow.transform.localPosition = core.transform.localPosition = muzzle;
            glow.enabled = core.enabled = false;
        }
        Pose();
    }

    SpriteRenderer NewRenderer(string label, Sprite image, Material material, int order)
    {
        var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(art, false);
        renderer.sprite = image;
        renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        return renderer;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (!isActiveAndEnabled || info.amount <= 0f) return;
        if (HitAge >= ResetAfter)
        {
            Hits = 0;
            Damage = 0f;
        }
        Hits++;
        LastHit = info.amount;
        Damage += info.amount;
        lastHitTime = Time.time;
        flinchAge = 0f;
        // 從左邊打 → 往右震
        flinchDirection = info.source != null && info.source.transform.position.x < transform.position.x ? 1f : -1f;
        CameraShake.Shake(Mathf.Clamp(info.amount * .012f, .12f, .32f));
    }

    public void ToggleShooting()
    {
        if (IsShooting)
        {
            StopShooting();
            return;
        }

        // 子彈和碎光獨立放在房間底下，避免武器打中子彈也算打中砲台。
        shots = new GameObject("Practice Shots").transform;
        shots.SetParent(transform.parent, false);
        nextYellow = true;
        shotTimer = FirstShotDelay;
    }

    public void StopShooting()
    {
        flashAge = 99f;   // 砲口的光一起收掉
        if (shots == null) return;
        shots.gameObject.SetActive(false);
        Destroy(shots.gameObject);
        shots = null;
    }

    void Fire()
    {
        // 只在已經正對玩家那一側時才會叫到這裡（轉向中 Update 不讓計時歸零）。
        // 跟正式戰鬥一樣，出手後水平飛行。傷害直接給 0，保留彈刀、格擋與衝刺判定。
        // 從砲口稍微裡面一點生出來，看起來才像從砲管射出去。
        Vector2 origin = (Vector2)transform.position + new Vector2(aim * Mathf.Max(0f, muzzle.x - .08f), muzzle.y);
        BossBullet.Spawn(origin, Vector2.right * (aim * ShotSpeed), 0f, nextYellow, gameObject, null, shots);
        flashColor = nextYellow ? YellowShot : RedShot;
        nextYellow = !nextYellow;
        recoilAge = flashAge = 0f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        // 計時先往前推，這一格才開火的後座和閃光就會從頭畫起（掉幀時也看得到）。
        recoilAge += dt;
        flashAge += dt;
        flinchAge += dt;

        if (player != null)
        {
            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) > TurnDeadZone) aim = dx < 0f ? -1 : 1;
        }
        // 還沒轉到玩家那一側就先不開火：預警的光收起來，轉好後在新的砲口從頭亮 0.35 秒，
        // 玩家才看得到這一發從哪邊來（不然穿過砲台時，光亮在舊的那邊，子彈卻從另一邊出來）。
        bool turning = turn != aim;
        turn = Mathf.MoveTowards(turn, aim, dt * 2f / TurnTime);

        if (IsShooting && player != null)
        {
            if (turning)
            {
                shotTimer = Mathf.Max(shotTimer - dt, ChargeTime);
            }
            else
            {
                shotTimer -= dt;
                if (shotTimer <= 0f)
                {
                    Fire();
                    shotTimer = ShotInterval;
                }
            }
        }
        CatchReturnedShots();
        Pose();
    }

    /// <summary>
    /// 被彈回來的練習彈打回砲台：碎掉，砲台震一下、閃亮（不算命中、不算傷害）。
    /// C 的 BossBullet 被彈回去以後只會打原本的 Boss，練習彈沒有 Boss，不在這裡收掉的話會直接穿過砲台和後面的牆。
    /// </summary>
    void CatchReturnedShots()
    {
        if (shots == null) return;
        var area = box.bounds;   // 打得到的範圍（世界座標）
        // 倒著數：碎掉時的新月特效會加在同一層的最後面，不會數到它。
        for (int i = shots.childCount - 1; i >= 0; i--)
        {
            var shot = shots.GetChild(i);
            if (!shot.TryGetComponent<BossBullet>(out _) || !shot.TryGetComponent<Rigidbody2D>(out var rigid)) continue;
            // 剛射出去的子彈也在框裡，但它是往外飛；只收往砲台飛回來、子彈中心進到框裡的。
            Vector2 at = rigid.position;
            float back = rigid.linearVelocity.x * (transform.position.x - at.x);
            if (back <= 0f || at.x < area.min.x || at.x > area.max.x || at.y < area.min.y || at.y > area.max.y) continue;

            // D 的月光火球外觀：碎成新月（跟彈回去打中 Boss 時一樣）
            if (shot.TryGetComponent<BossBulletMoonfire>(out var look)) look.Break();
            Destroy(shot.gameObject);
            flinchAge = 0f;
            flinchDirection = rigid.linearVelocity.x > 0f ? 1f : -1f;   // 從左邊飛來 → 往右震
            CameraShake.Shake(.12f);
        }
    }

    void Pose()
    {
        // 轉向：scale.x 從 1 經過 0 變成 -1，像轉盤轉過去。最薄時留一點，不會整個消失。
        int facing = turn >= 0f ? 1 : -1;
        float x = 0f;
        // 後座：開火時往後退，再慢慢推回來。
        if (recoilAge < RecoilTime)
        {
            float t = 1f - recoilAge / RecoilTime;
            x -= facing * RecoilDistance * t * t;
        }
        // 被打：左右震一下、閃亮。
        float hit = Mathf.Clamp01(flinchAge / FlinchTime);
        x += flinchDirection * Mathf.Sin(hit * Mathf.PI * 3f) * (1f - hit) * .06f;
        art.localPosition = new Vector3(x, 0f, 0f);
        art.localScale = new Vector3(facing * Mathf.Max(.12f, Mathf.Abs(turn)), 1f, 1f);
        // 判定框跟著砲管那一側（砲管比較長）。轉過去才改，不用每格重設。
        if (facing != boxFacing)
        {
            boxFacing = facing;
            box.offset = new Vector2(facing * (BoxFront - BoxBack) * .5f, BoxHeight * .5f);
        }
        body.color = Color.Lerp(Color.white, Tint, hit * 2f);
        PoseGlow();
    }

    void PoseGlow()
    {
        if (glow == null) return;
        float charge = IsShooting && shotTimer < ChargeTime ? 1f - shotTimer / ChargeTime : 0f;
        float flash = flashAge < FlashTime ? 1f - flashAge / FlashTime : 0f;
        glow.enabled = core.enabled = charge > 0f || flash > 0f;
        if (!glow.enabled) return;

        // 開火前：下一發的顏色慢慢亮起來；開火時：這一發的顏色炸開再淡掉。
        Color color = flash > 0f ? flashColor : nextYellow ? YellowShot : RedShot;
        float size = flash > 0f ? Mathf.Lerp(.95f, .55f, flash) : Mathf.Lerp(.15f, .6f, charge * (2f - charge));
        float alpha = flash > 0f ? flash : Mathf.SmoothStep(0f, 1f, charge);
        glow.transform.localScale = Vector3.one * size;
        glow.color = new Color(color.r, color.g, color.b, alpha * .85f);
        core.transform.localScale = Vector3.one * (size * .42f);
        core.color = new Color(1f, 1f, 1f, alpha);
    }

    public void ResetPractice()
    {
        Hits = 0;
        Damage = LastHit = 0f;
        lastHitTime = -99f;
        recoilAge = flashAge = flinchAge = 99f;
        if (player != null) aim = player.position.x < transform.position.x ? -1 : 1;
        turn = aim;
        if (art != null) Pose();
    }

    void OnDestroy()
    {
        if (sprite != null) Destroy(sprite);
    }
}
