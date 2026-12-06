using System.Collections;
using UnityEngine;
using Pose = DuelSwordRig.Pose;

public partial class BossController
{
    BossState nextDuelAttack = BossState.RisingCut;
    int normalAttacksBeforeSilverThread;
#if PHASE_TWO_TRIAL
    internal bool HoldForAttackPreview { get; set; }
#endif

    BossState ChooseDuelAttack()
    {
        if (currentHealth <= maxHealth * .25f && normalAttacksBeforeSilverThread == 0)
        {
            normalAttacksBeforeSilverThread = 2;
            return BossState.SilverThread;
        }

        normalAttacksBeforeSilverThread = Mathf.Max(0, normalAttacksBeforeSilverThread - 1);
        BossState attack = nextDuelAttack;
        nextDuelAttack = attack == BossState.RisingCut ? BossState.Archfall : BossState.RisingCut;
        return attack;
    }

    DuelSwordRig duel;
    DuelAwakeningFx awakening;
    DuelThunderTrail thunder;
    DuelSpaceRift rift;
    internal DuelSpaceRift.Stage RiftStage => rift ? rift.Current : DuelSpaceRift.Stage.None;
    internal bool HoldingPhaseTwoGuard => isPhase2 && currentState == BossState.Idle;
    internal int ThunderCut => thunder == null ? 0 : thunder.VisibleCut;
    internal int ThunderSparks => thunder == null ? 0 : thunder.SparkCount;
    internal DuelAwakeningFx.Beat IntroBeat => awakening == null ? DuelAwakeningFx.Beat.Dormant : awakening.Current;
    internal float DuelTipClearance => duel.Tip.y - (groundY - feetOffset);
    internal bool DuelBladeAtHand => duel != null && duel.BladeAtHand;
    internal bool DuelSwordDrawn => duel != null && duel.InHand;
    static Sprite duelingStroke;
    // 12-06 轉場：同一次開遊戲裡第二次以後（重打）播短版：跪下 → 看到劍發光 → 直接瞬移拔劍，略過倒地起身的長版演出
    [Tooltip("重打時（同一次開遊戲第二次以後進二階段）播短版轉場：跪下就看到劍發光、直接瞬移拔劍。關掉 = 每次都播完整版")]
    [SerializeField] bool shortIntroOnRepeat = true;
    static bool introPlayedThisSession;
    const int ShortIntroKneelFrame = 8;      // 倒地起身那張的第 8 格＝雙膝跪地
    const float ShortIntroNoticeHold = .3f;  // 跪著看劍發光停多久再瞬移
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetIntroMemory() => introPlayedThisSession = false; // Domain Reload 關著，每次 Play 要自己重設
    const float BlinkOutTime = .105f, BlinkHiddenTime = .16f, BlinkMarkTime = .065f, BlinkInTime = .105f, GripSettleTime = .35f;
    const float EchoDelay = .82f;
    const float CutHalfHeight = .23f;

    void PlantDuelSword()
    {
        DuelAwakeningFx.Preload();
        float spawn = transform.position.x;
        float side = maxX - spawn >= 2.8f ? 1f : -1f;
        float plantX = ClampX(spawn + side * 2.8f);
        duel = new DuelSwordRig(spriteRenderer,groundY - feetOffset,plantX);
        rift = DuelSpaceRift.Create(spriteRenderer,duel);
        thunder = DuelThunderTrail.Create(spriteRenderer,duel);
        if (duelingStroke == null)
        {
            var tex = Resources.Load<Texture2D>("DuelTrial/CutStroke");
            duelingStroke = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.width,0,SpriteMeshType.FullRect);
        }
    }

    void LateUpdate()
    {
        if (duel == null || ShowRisingDeflection()) return;
        if (!duel.InHand) duel.LightHilt(Time.time,currentState==BossState.Phase2Transition);
        else if (currentState==BossState.Stagger || currentState==BossState.Death)
            duel.FollowReaction(currentState==BossState.Death,facing);
        else
        {
            if (HoldingPhaseTwoGuard) FacePlayer();
            duel.TurnTo(facing);
        }
    }

    void SyncDuelPresentation(BossState state)
    {
        if (state != BossState.RisingCut) RisingBeat = state == BossState.Stagger && risingFx && risingFx.Broken ? "parry" : null;
        silverThread?.Clear();
        duel?.SteelReflection(0,0);
        duel?.SinkBlade(false);  // 12-03 A：跳砍插地、揮刀拖尾、上挑斬的刀刃朝上，在換招式時收掉
        duel?.Trail(false);
        duel?.EdgeUp(false);
        EndRisingBlink();
        ClearArchfall();
        if (risingFx && !(state == BossState.Stagger && risingFx.Broken)) risingFx.Clear();
        if (thunder != null) thunder.Clear();
        if (rift != null) rift.Clear();
        if (state != BossState.Phase2Transition && awakening != null)
        {
            awakening.Finish();
            awakening = null;
        }
        if (duel == null) return;
        if (state == BossState.Phase2Transition) return;
        if (!duel.InHand) duel.ShowNative();
        else if (state == BossState.Stagger || state == BossState.Death)
        {
            if (!ShowRisingDeflection()) duel.FollowReaction(state == BossState.Death,facing);
        }
        else duel.Held(Pose.Guard,facing,71f);
    }

    IEnumerator Phase2TransitionRoutine()
    {
        GameEvents.RaiseBossPhaseChanged(2);
        foreach (var bullet in FindObjectsByType<BossBullet>(FindObjectsSortMode.None))
            if (bullet.BelongsToBoss(this)) Destroy(bullet.gameObject);

        float from = body != null ? body.position.x : transform.position.x;
        float dir = duel.plantedGrip.x >= from ? 1f : -1f;
        float to = ClampX(duel.plantedGrip.x - dir * .219f * transform.lossyScale.x);
        float floorY = groundY - feetOffset;
        Vector3 contact = Vector3.Lerp(duel.plantedGrip, duel.Tip,
            Mathf.InverseLerp(duel.plantedGrip.y, duel.Tip.y, floorY));
        contact.y = floorY;
        var fx = new GameObject("Sword awakening");
        fx.transform.SetParent(transform, false);
        awakening = fx.AddComponent<DuelAwakeningFx>();
        facing = dir;
        duel.ShowNative();
        spriteRenderer.flipX = dir < 0f;
        bool shortIntro = shortIntroOnRepeat && introPlayedThisSession;
        introPlayedThisSession = true;
        if (!duel.RecoveryLoad.isDone) yield return duel.RecoveryLoad;
        if (!duel.DrawLoad.isDone) yield return duel.DrawLoad;
        if (!duel.SaluteLoad.isDone) yield return duel.SaluteLoad;
        BeginTransitionCinematic(fx, floorY, shortIntro);
        float recoveryTime = shortIntro ? (ShortIntroKneelFrame + 1f) / DuelSwordRig.MotionFps + ShortIntroNoticeHold
                                       : DuelSwordRig.RecoveryFrames / (float)DuelSwordRig.MotionFps;
        float shotDuration = recoveryTime + BlinkOutTime + BlinkHiddenTime + BlinkMarkTime + BlinkInTime + GripSettleTime
            + DuelSwordRig.DrawDuration + DuelSwordRig.ControlsTime + (cinematic ? cinematic.ShotHoldTime : 0f);
        awakening.Begin(duel, spriteRenderer, contact, dir, shotDuration);
        // Collapse and recovery share their prone drawing and foot baseline.
        bool noticed = false;
        float recoveryStart = Time.time;
        int lastFrame = -1;
        int lastRecovery = shortIntro ? ShortIntroKneelFrame : DuelSwordRig.RecoveryFrames - 1;
        while (true)
        {
            float source = AwakeningClock(Time.time - recoveryStart);
            int frame = Mathf.Min((int)(source * DuelSwordRig.MotionFps), lastRecovery);
            if (frame != lastFrame) duel.ShowAwakening(frame, dir);
            if (!noticed && frame >= DuelSwordRig.NoticeFrame) { awakening.NoticeSword(); noticed = true; }
            lastFrame = frame;
            yield return null;
            float shown = AwakeningClock(Time.time - recoveryStart);
            if (frame == lastRecovery && shown >= (lastRecovery + 1) / (float)DuelSwordRig.MotionFps) break;
        }
        if (!noticed)
        {
            // 短版：跪著看到劍發光，停一下就瞬移過去
            awakening.NoticeSword();
            yield return new WaitForSeconds(ShortIntroNoticeHold);
        }
        // 12-03 A（使用者）：不走過去，瞬移到劍旁邊；出現時已經蹲下握住劍柄
        yield return BlinkToSword(from, to, floorY, dir);
        awakening.Grip();
        SoundManager.DuckForSwordDraw();
        yield return new WaitForSeconds(GripSettleTime);
        duel.Equip();
        duel.Ring(.78f);
        float drawStart = Time.time;
        while (true)
        {
            float source = DuelSwordRig.DrawSourceSeconds(Time.time - drawStart);
            int frame = Mathf.Min((int)(source * DuelSwordRig.MotionFps), DuelSwordRig.DrawFrames - 1);
            duel.ShowDraw(frame, dir);
            if (awakening.Current == DuelAwakeningFx.Beat.Grip && (DuelTipClearance > .015f || frame == DuelSwordRig.DrawFrames - 1))
            {
                duel.ClearStone();
                awakening.Release();
            }
            yield return null;
            float shown = DuelSwordRig.DrawSourceSeconds(Time.time - drawStart);
            if (frame == DuelSwordRig.DrawFrames - 1 && shown >= DuelSwordRig.DrawFrames / (float)DuelSwordRig.MotionFps) break;
        }
        yield return MoonSalute();
        duel.Held(Pose.Call, facing, 74f);
        yield return new WaitForSeconds(.12f);
        duel.Held(Pose.Cast, facing, 67f);
        yield return new WaitForSeconds(.21f);
        awakening.ReturnToCombat();
        duel.Held(Pose.Close, facing, 66f);
        yield return new WaitForSeconds(.14f);
        duel.Held(Pose.Guard, facing, 69f);
        yield return new WaitForSeconds(DuelAwakeningFx.Pullback - .14f);
        isPhase2 = firstAttackDone = true;
        StartAttack(BossState.DuelOpening);
    }

    IEnumerator MoonSalute()
    {
        // The last draw cel and first salute cel match. Mirror the body and hilt together on that cut.
        FacePlayer();
        float dir = facing;
        var moon = awakening.BeginMoon(duel, spriteRenderer, dir,
            player ? player.GetComponent<PlayerHealth>() : null, dir > 0 ? maxX : minX);
        bool warned = false;
        float start = Time.time;
        int previousFrame = -1;
        while (true)
        {
            float seconds = SaluteClock(Time.time - start);
            int frame = DuelSwordRig.SaluteFrameAt(seconds);
            if (frame != previousFrame) duel.ShowSalute(frame, dir);
            if (!warned && seconds >= DuelSwordRig.StrikeTime - 1f / 3f)
            {
                warned = true;
                Vector3 hand = duel.Hand - transform.position;
                StartCoroutine(HandFlash(new Vector2(dir * hand.x, hand.y), true));
            }
            moon.Sample(seconds);
            previousFrame = frame;
            yield return null;
            if (frame == DuelSwordRig.SalutePlayedFrames - 1 && moon.Settled) break;
        }
        moon.Finish();
    }

    /// <summary>
    /// 12-03 A（使用者）：二階段轉場瞬移到劍旁邊，借上挑斬的瞬移特效（RisingBlinkEffect）。
    /// 只有人在瞬移，插在地上的劍不跟著變色、不跟著藏起來。出現時沿用完整起身片段的最後一張握劍姿勢。
    /// </summary>
    IEnumerator BlinkToSword(float from, float to, float floor, float dir)
    {
        if (!blinkFx) blinkFx = RisingBlinkEffect.Create(spriteRenderer);
        float height = 1.90f * Mathf.Abs(spriteRenderer.transform.lossyScale.y);
        var interpolation = body ? body.interpolation : RigidbodyInterpolation2D.None;
        if (body) body.interpolation = RigidbodyInterpolation2D.None;
        blinkFx.Mark(from, floor, dir, height, false);
        float start = Time.time;
        while (Time.time - start < BlinkOutTime)
        {
            blinkFx.Fold(from, floor, dir, height, Mathf.SmoothStep(0, 1, (Time.time - start) / BlinkOutTime));
            yield return null;
        }
        duel.HideForBlink(true, false);
        yield return new WaitForSeconds(BlinkHiddenTime);
        blinkFx.Mark(to, floor, dir, height, true);
        yield return new WaitForSeconds(BlinkMarkTime);
        if (body) body.position = new Vector2(to, groundY);
        transform.position = new Vector3(to, groundY, transform.position.z);
        Physics2D.SyncTransforms();
        duel.ShowAwakening(DuelSwordRig.RecoveryFrames - 1, dir);
        blinkFx.Fold(to, floor, dir, height, 1);
        duel.HideForBlink(false, false);
        start = Time.time;
        while (Time.time - start < BlinkInTime)
        {
            blinkFx.Fold(to, floor, dir, height, 1 - Mathf.SmoothStep(0, 1, (Time.time - start) / BlinkInTime));
            yield return null;
        }
        blinkFx.Clear();
        if (body) body.interpolation = interpolation;
    }

    IEnumerator DuelSequence(bool opening)
    {
        BossState active = currentState;
        if (opening)
        {
            yield return DuelCut(echo:false, charged:true);
            if (currentState != active) yield break;
            CleanupTelegraphs();
            FacePlayer();
            duel.Held(Pose.Guard,facing,71f);
            yield return new WaitForSeconds(phase2IdleDelay);
        }
        yield return DuelCut(echo:true, charged:opening);
        if (currentState == active) TransitionToState(BossState.Idle);
    }

    IEnumerator DuelCut(bool echo, bool charged)
    {
        BossState active = currentState;
        FacePlayer();
        float start = body != null ? body.position.x : transform.position.x;
        float target = PlayerX(start + facing*2f);
        float travel = Mathf.Clamp(Mathf.Abs(target-start)+1.4f,1.65f,8.8f);
        float end = ClampX(start+facing*travel);
        float y = groundY-feetOffset+.77f;
        // Include the sword beyond the leading foot even when stopped against a wall.
        float tip = end + facing*.80f;
        duel.Held(Pose.Guard,facing,69f);
        if (!echo) { duel.Ring(.65f); yield return new WaitForSeconds(.30f); }

        var path = Stroke("Duel Tell",start,tip,y,new Color(.91f,.65f,.28f,.48f),.05f);
        Vector2 gripOffset = duel.Hand - transform.position;
        StartCoroutine(HandFlash(new Vector2(gripOffset.x*facing,gripOffset.y),true));
        float windup = Mathf.Max(.12f,parryCueLead);
        float time = 0;
        while (time < windup)
        {
            float u = time / windup;
            duel.Held(Pose.Guard,facing,Mathf.Lerp(69f,155f,Mathf.SmoothStep(0,1,u)));
            time += Time.deltaTime; yield return null;
        }
        path.color = new Color(1f,.90f,.62f,charged ? .30f : .89f);
        SoundManager.PlayEffect(SoundManager.SwordSwing);
        bool struck = false;
        float previous=start; time=0;
        float dashTime = Mathf.Lerp(.14f,.235f,Mathf.Abs(end-start)/8.8f);
        while (time < dashTime)
        {
            yield return new WaitForFixedUpdate();
            if (time == 0f)
            {
                if (charged) thunder.Begin(end,y,groundY-feetOffset,echo);
                rift.Cut(new Vector2(start,y),new Vector2(tip,y),echo);
            }
            time += Time.fixedDeltaTime;
            float u = Mathf.Clamp01(time/dashTime);
            float x = Mathf.Lerp(start,end,u*(2-u));
            SetPosition(new Vector2(x,groundY));
            duel.Held(u<.2f?Pose.DriveA:u<.42f?Pose.DriveB:Pose.Lunge,facing,Mathf.Lerp(156f,83f,Mathf.SmoothStep(0,1,u)));
            if (!struck) struck = HitDuelBand(previous,x+facing*.80f,y,echo?20f:22f,true);
            if (currentState != active) yield break;
            previous = x;
        }
        rift.EndCut();
        if (charged) thunder.Land();
        duel.Held(Pose.Lunge,facing,88f);
        if (!echo)
        {
            path.enabled=false;
            yield return new WaitForSeconds(.21f);
            duel.Held(Pose.DriveA,facing,72f);
            yield return new WaitForSeconds(.28f);
        }
        else
        {
            path.name = "Duel Fixed scar";
            path.color = new Color(.84f,.20f,.23f,.55f);
            var seal = Stroke("Duel Seal",start,tip,y,new Color(1,.35f,.20f,.58f),.025f);
            // Three small fractures appear on the stroke before the left hand seals it.
            var fractures = new SpriteRenderer[3];
            for (int i=0;i<fractures.Length;i++)
            {
                float center=Mathf.Lerp(start,tip,(i+1)/4f);
                var cut=Stroke("Scar fracture",center-.16f,center+.16f,y,new Color(.86f,.26f,.22f,0),.04f);
                cut.transform.rotation=Quaternion.Euler(0,0,54f*facing);
                fractures[i]=cut;
            }
            var hand = CreateTelegraph("Duel Casting hand",Vector2.one*.5f,Color.white,FlashSortingOrder);
            if (ringSprite==null) ringSprite=CreateRoundSprite(true);
            hand.sprite=ringSprite;
            time=0;
            while (time < EchoDelay)
            {
                float u=time/EchoDelay;
                Pose pose=u<.18f?Pose.Lunge:u<.33f?Pose.Call:u<.87f?Pose.Cast:Pose.Close;
                duel.Held(pose,facing,Mathf.Lerp(88f,60f,u));
                hand.enabled=u>=.33f;
                hand.transform.position=duel.CastingHand;
                hand.transform.localScale=Vector3.one*Mathf.Lerp(.41f,.12f,u);
                hand.color=new Color(1f,.30f,.23f,Mathf.Lerp(.4f,1f,u));
                for (int i=0;i<fractures.Length;i++)
                    fractures[i].color=new Color(1f,.40f,.32f,Mathf.SmoothStep(0,.96f,Mathf.Clamp01(u*2.3f-.27f*i)));
                seal.color=new Color(1f,.56f,.44f,Mathf.SmoothStep(.14f,.96f,u));
                time+=Time.deltaTime; yield return null;
            }
            duel.Held(Pose.Snap,facing,60f);
            rift.Rupture();
            path.enabled=false;
            seal.enabled=false;
            foreach (var cut in fractures) cut.enabled=false;
            CameraShake.Shake(.18f);
            SoundManager.PlayEffect(SoundManager.SwordHeavy,.65f);
            HitDuelBand(start,tip,y,18f,false);
            yield return new WaitForSeconds(.11f);
            path.enabled=seal.enabled=hand.enabled=false;
            foreach (var cut in fractures) cut.enabled=false;
            yield return new WaitForSeconds(.58f);
        }
    }

    void HeldAttackFrame(string clip,int frame)
    {
        if (duel==null || !duel.InHand) return;
        if (clip=="Shoot")
            duel.Held(frame<=ShootAim ? Pose.Cast : Pose.Close,facing,76f);
        else
            HoldMeleeFrame(clip,frame);  // 12-03 A：刀砍、跳砍改用 DuelMeleePoses 的新姿勢（BossController.Melee.cs）
    }

    SpriteRenderer Stroke(string label,float a,float b,float y,Color color,float width)
    {
        var sr=CreateTelegraph(label,Vector2.one*.5f,color,18);
        sr.sprite=duelingStroke;
        sr.transform.position=new Vector3((a+b)*.5f,y,transform.position.z);
        sr.transform.localScale=new Vector3(Mathf.Abs(b-a),width*22f,1);
        return sr;
    }

    bool HitDuelBand(float a,float b,float y,float damage,bool canParry)
    {
        if (player==null) return false;
        Vector2 low=new Vector2(Mathf.Min(a,b)-.03f,y-CutHalfHeight);
        Vector2 high=new Vector2(Mathf.Max(a,b)+.03f,y+CutHalfHeight);
        foreach (var collider in Physics2D.OverlapAreaAll(low,high,slashHitLayers))
        {
            if (collider.transform!=player && !collider.transform.IsChildOf(player)) continue;
            var target=player.GetComponentInChildren<IDamageable>();
            if (target==null) continue;
            target.TakeDamage(new DamageInfo(damage,SlashSource().gameObject,canParry));
            return true;
        }
        return false;
    }
}
