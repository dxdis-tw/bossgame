using System.Collections;
using UnityEngine;
using Pose = DuelSwordRig.Pose;

public partial class BossController
{
    DuelSwordRig duel;
    internal bool DuelSwordDrawn => duel != null && duel.InHand;
    static Sprite duelingStroke;
    const float EchoDelay = .82f;
    const float CutHalfHeight = .23f;

    void PlantDuelSword()
    {
        float spawn = transform.position.x;
        float side = maxX - spawn >= 2.8f ? 1f : -1f;
        float plantX = ClampX(spawn + side * 2.8f);
        duel = new DuelSwordRig(spriteRenderer,groundY - feetOffset,plantX);
        if (duelingStroke == null)
        {
            var tex = Resources.Load<Texture2D>("DuelTrial/CutStroke");
            duelingStroke = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.width,0,SpriteMeshType.FullRect);
        }
    }

    void LateUpdate()
    {
        if (duel != null && !duel.InHand) duel.LightHilt(Time.time, currentState==BossState.Phase2Transition);
    }

    void SyncDuelPresentation(BossState state)
    {
        if (duel == null) return;
        if (duel.InHand && (state == BossState.Idle || state == BossState.DuelOpening || state == BossState.DuelAftercut))
            duel.Held(Pose.Guard,facing,64f);
        else if (duel.InHand && state == BossState.Stagger)
            duel.Held(Pose.Reach,facing,104f);
        else if (state != BossState.Phase2Transition) duel.ShowNative();
    }

    IEnumerator Phase2TransitionRoutine()
    {
        GameEvents.RaiseBossPhaseChanged(2);
        foreach (var bullet in FindObjectsByType<BossBullet>(FindObjectsSortMode.None))
            if (bullet.BelongsToBoss(this)) Destroy(bullet.gameObject);

        float from = body != null ? body.position.x : transform.position.x;
        float dir = duel.plantedGrip.x >= from ? 1f : -1f;
        float to = ClampX(duel.plantedGrip.x - dir * .219f * transform.lossyScale.x);
        facing = dir;
        duel.Show(Pose.Pass,dir,0f);
        yield return new WaitForSeconds(.24f);
        float distance = Mathf.Abs(to-from);
        float duration = Mathf.Clamp(distance / 2.7f,.12f,2.5f);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return new WaitForFixedUpdate();
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.SmoothStep(0f,1f,elapsed/duration);
            SetPosition(new Vector2(Mathf.Lerp(from,to,t),groundY));
            int beat = Mathf.FloorToInt(distance*t/.22f)%4;
            duel.Show(beat==0 ? Pose.StepA : beat==2 ? Pose.StepB : Pose.Pass,dir,0f);
        }
        yield return new WaitForFixedUpdate();
        duel.Show(Pose.Reach,dir,0f);
        SoundManager.DuckForSwordDraw();
        yield return new WaitForSeconds(.19f);
        duel.Equip();
        duel.Ring(.85f);
        CameraShake.Punch(.075f);
        StartCoroutine(LoosenDust(duel.plantedGrip.x));
        Pose[] lift = {Pose.Reach,Pose.PullA,Pose.PullB,Pose.PullC,Pose.Guard};
        for (int i=0;i<lift.Length;i++)
        {
            float t=i/(float)(lift.Length-1);
            duel.Show(lift[i],dir,Mathf.LerpAngle(61f,dir*83f,t));
            yield return new WaitForSeconds(.076f);
        }
        FacePlayer();
        duel.Held(Pose.Guard,facing,69f);
        yield return new WaitForSeconds(.28f);
        isPhase2 = firstAttackDone = true;
        StartAttack(BossState.DuelOpening);
    }

    IEnumerator LoosenDust(float x)
    {
        var motes = new SpriteRenderer[6];
        if (softSprite == null) softSprite = CreateRoundSprite(false);
        for (int i=0;i<motes.Length;i++)
        {
            motes[i]=CreateTelegraph("Loose grit",Vector2.one*.5f,Color.white,12);
            motes[i].sprite=softSprite;
        }
        for (float time=0;time<.36f;time+=Time.deltaTime)
        {
            float t=time/.36f;
            for (int i=0;i<motes.Length;i++)
            {
                float side=i%2==0?1:-1;
                motes[i].transform.position=new Vector3(x+side*(.19f+.12f*(i/2))*t,groundY-feetOffset+.035f+(.09f+.03f*i)*Mathf.Sin(Mathf.PI*t),0);
                motes[i].transform.localScale=new Vector3(.12f+i*.012f,.075f,1);
                motes[i].color=new Color(.67f,.57f,.42f,.62f*(1-t));
            }
            yield return null;
        }
        foreach (var mote in motes) { telegraphs.Remove(mote.gameObject); Destroy(mote.gameObject); }
    }

    IEnumerator DuelCut(bool echo)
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
        path.color = new Color(1f,.90f,.62f,.89f);
        SoundManager.PlayEffect(SoundManager.SwordSwing);
        bool struck = false;
        float previous=start; time=0;
        float dashTime = Mathf.Lerp(.14f,.235f,Mathf.Abs(end-start)/8.8f);
        while (time < dashTime)
        {
            yield return new WaitForFixedUpdate();
            time += Time.fixedDeltaTime;
            float u = Mathf.Clamp01(time/dashTime);
            float x = Mathf.Lerp(start,end,u*(2-u));
            SetPosition(new Vector2(x,groundY));
            duel.Held(u<.2f?Pose.DriveA:u<.42f?Pose.DriveB:Pose.Lunge,facing,Mathf.Lerp(156f,88f,Mathf.SmoothStep(0,1,u)));
            if (!struck) struck = HitDuelBand(previous,x+facing*.80f,y,echo?20f:22f,true);
            if (currentState != active) yield break;
            previous = x;
        }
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
            path.color = new Color(.84f,.20f,.23f,.92f);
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
            path.color=new Color(1f,.28f,.22f,.98f);
            path.transform.localScale=new Vector3(Mathf.Abs(tip-start),1.7f,1);
            seal.color=new Color(1f,.89f,.74f,1f);
            CameraShake.Shake(.18f);
            SoundManager.PlayEffect(SoundManager.SwordHeavy,.65f);
            HitDuelBand(start,tip,y,18f,false);
            yield return new WaitForSeconds(.11f);
            path.enabled=seal.enabled=hand.enabled=false;
            foreach (var cut in fractures) cut.enabled=false;
            yield return new WaitForSeconds(.58f);
        }
        TransitionToState(BossState.Idle);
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
