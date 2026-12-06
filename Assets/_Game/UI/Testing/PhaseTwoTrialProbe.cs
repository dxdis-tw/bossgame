#if PHASE_TWO_TRIAL
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal sealed class PhaseTwoTrialProbe : MonoBehaviour
{
    string dir;
    GameFlowController flow;
    BossController boss;
    PlayerHealth hp;
    Camera cam;
    List<string> checks=new List<string>();
    bool failed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-record-duel");
        if(i<0 || i+1>=args.Length) return;
        var probe=new GameObject("Duel regression").AddComponent<PhaseTwoTrialProbe>();
        probe.dir=args[i+1];
        Time.captureFramerate = Array.IndexOf(args, "-record-at-60fps") >= 0 ? 60 : 48;
    }
    void Check(bool ok,string label)
    {
        checks.Add((ok?"PASS ":"FAIL ")+label);
        failed|=!ok;
        File.WriteAllLines(Path.Combine(dir,"checks.txt"),checks);
    }
    void SnapshotPose(string filename)
    {
        var target=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
        RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
        var prev=RenderTexture.active;
        RenderTexture.active=target;
        var capture=new Texture2D(960,540,TextureFormat.RGB24,false);
        capture.ReadPixels(new Rect(0,0,960,540),0,0);
        RenderTexture.active=prev;
        File.WriteAllBytes(Path.Combine(dir,filename+".png"),capture.EncodeToPNG());
        Destroy(capture);RenderTexture.ReleaseTemporary(target);
    }

    static int CelIndex(Sprite sprite)
    {
        var rect = sprite.rect;
        return 12 * Mathf.RoundToInt((sprite.texture.height - rect.yMax) / rect.height) + Mathf.RoundToInt(rect.x / rect.width);
    }

    static int ExpectedDrawFrames(int fps)
    {
        var seen=new HashSet<int>();
        for(int k=0;;k++)
        {
            int f=Mathf.Min((int)(DuelSwordRig.DrawSourceSeconds(k/(float)fps)*DuelSwordRig.MotionFps),DuelSwordRig.DrawFrames-1);
            seen.Add(f);
            if(f==DuelSwordRig.DrawFrames-1) return seen.Count;
        }
    }
    void Place(float x)
    {
        var rb=hp.GetComponent<Rigidbody2D>();
        rb.position=new Vector2(x,rb.position.y);rb.linearVelocity=Vector2.zero;
        hp.transform.position=rb.position;Physics2D.SyncTransforms();
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Directory.CreateDirectory(dir);
        while(!(flow=FindAnyObjectByType<GameFlowController>())||!flow.ActiveBoss)yield return null;
        boss=flow.ActiveBoss.GetComponent<BossController>();
        hp=flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        cam=Camera.main;
        // Keep test capture at game speed and isolate damage timing from hit-stop.
        var feedback=flow.GetComponent<HitFeedback>();if(feedback){feedback.hitStop=false;feedback.rumble=false;}
        yield return null;yield return null;
        var blade=GameObject.Find("Oath blade").GetComponent<SpriteRenderer>();
        var duelist=boss.transform.Find("Duel poses/Duelist").GetComponent<SpriteRenderer>();
        int reachSample = -1, firstSettle = -1, rearSamples = 0;
        int firstRiseMovement = -1;
        Sprite beforeBlink = null;
        bool matchedBlink = false, afterBlink = false, singlePull = true;
        Vector3 combatCenter = cam.transform.position, lastCenter = combatCenter;
        float lastSize = cam.orthographicSize;
        var recovery=new HashSet<Sprite>();
        var draw=new HashSet<Sprite>();
        int lastDrawSample=-1, firstSaluteSample=-1;
        var salute=new HashSet<Sprite>();
        bool highBeforeCut=false, moonPassed=false, waveTravelled=false;
        int waves=0;
        float lastWaveX=0;
        SpriteRenderer crown=null, crescent=null, sweep=null, mote=null;
        var auraCels=new HashSet<Sprite>();
        var sweepCels=new HashSet<Sprite>();
        var waveCels=new List<int>();
        bool aligned=true, ordered=true, shedsMotes=false, plantedDraw=true, combatFramed=true;
        Vector3? drawPosition=null;
        Vector3 planted=blade.transform.position;float startX=boss.transform.position.x;
        Check(!boss.DuelSwordDrawn && blade.enabled && GameEvents.BossPhase==1,"blade visible and planted in phase one");
        var ft=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
        bool audio=AudioRenderer.Start();
        int channels=(int)AudioSettings.speakerMode==1?1:2;
        int count=0,phaseEvents=0;bool walked=false,staticBlade=true,opening=false,echo=false,snap=false;
        int passes=0,lastCut=0,firstTrailFrames=0,returnTrailFrames=0;
        bool firstSparks=false,returnSparks=false,followedMotion=true;
        float previousX=boss.transform.position.x;
        bool alwaysArmed=true,seenRupture=false;
        int guardFrames=0;
        int cutRifts=0;
        var previousRift=DuelSpaceRift.Stage.None;
        bool fixedScar=true;Vector3 scarPosition=Vector3.zero;float scarWidth=0;
        float beforeEcho=0;float snapT=-1;
        float originalSize=cam.orthographicSize, minSize=originalSize, releaseClearance=0;
        int introBeats=0, litPalmFrames=0;
        bool glowAfterDraw=true;
        SpriteRenderer castingLight=null;
        bool restored=false, releaseSeen=false;
        var times=new List<string>{"frame,phase,equipped,bossX,bossY,playerX,plantX,line,hp,intro,size,tip,palm,thunder,sparks,rift,armed,guard,recovery,draw,salute,moonlight,moonwave"};
        Action<int> phase=n=>{if(n==2)phaseEvents++;};
        GameEvents.BossPhaseChanged+=phase;
        var endFrame=new WaitForEndOfFrame();
        bool fan=false;
        using(var frames=File.Create(Path.Combine(dir,"arena.rgb")))
        using(var sound=new BinaryWriter(File.Create(Path.Combine(dir,"game.f32"))))
        {
            while(count<26 * Time.captureFramerate)
            {
                yield return endFrame;
                if(duelist.enabled && !duelist.forceRenderingOff && duelist.sprite)
                {
                    var sprite=duelist.sprite;
                    if(sprite.texture.name=="AwakeningMotion" && !boss.DuelSwordDrawn)
                    {
                        recovery.Add(sprite);
                        int cel = CelIndex(sprite);
                        if(cel > DuelSwordRig.RiseStartFrame && firstRiseMovement < 0) firstRiseMovement = count;
                        if(cel == DuelSwordRig.ReachFrame && reachSample < 0) reachSample = count;
                        if(cel > DuelSwordRig.ReachFrame && firstSettle < 0) firstSettle = count;
                        if(cel == DuelSwordRig.RecoveryFrames - 1)
                        {
                            if(!afterBlink) beforeBlink = sprite;
                            else matchedBlink |= sprite == beforeBlink;
                        }
                    }
                    if(sprite.texture.name=="SwordDrawMotion" && boss.DuelSwordDrawn)
                    {
                        draw.Add(sprite);
                        lastDrawSample=count;
                        if(!drawPosition.HasValue)drawPosition=boss.transform.position;
                        plantedDraw &= Vector3.Distance(drawPosition.Value,boss.transform.position)<.015f;
                    }
                    if(sprite.texture.name=="MoonSaluteMotion" && boss.DuelBladeAtHand)
                    {
                        salute.Add(sprite);
                        if(CelIndex(sprite) == DuelSwordRig.SweepFrame) rearSamples++;
                        if(firstSaluteSample<0)firstSaluteSample=count;
                    }
                }
                if(beforeBlink && duelist.forceRenderingOff) afterBlink = true;
                if(firstRiseMovement >= 0 && boss.IntroBeat != DuelAwakeningFx.Beat.Dormant)
                {
                    float step = cam.orthographicSize - lastSize;
                    float frameTime = 1f / Time.captureFramerate;
                    singlePull &= step >= -.001f && step < originalSize * .35f * frameTime
                        && Vector3.Distance(lastCenter,cam.transform.position) < originalSize * .65f * frameTime;
                }
                lastSize = cam.orthographicSize;
                lastCenter = cam.transform.position;
                if(!crown) crown=GameObject.Find("Moon blade aura")?.GetComponent<SpriteRenderer>();
                if(!crescent) crescent=GameObject.Find("Moonlight great slash")?.GetComponent<SpriteRenderer>();
                if(!sweep) sweep=GameObject.Find("Moonlit blade sweep")?.GetComponent<SpriteRenderer>();
                if(!mote) mote=GameObject.Find("Moon mote 8")?.GetComponent<SpriteRenderer>();
                bool lit=crown && crown.enabled, wave=crescent && crescent.enabled;
                if(lit)
                {
                    auraCels.Add(crown.sprite);
                    var grip=blade.transform.position;
                    var tip=blade.transform.TransformPoint(new Vector3(-31f/221f,-320f/221f));
                    aligned &= Vector3.Dot(crown.transform.up,(tip-grip).normalized)>.998f
                        && Vector3.Distance(Vector3.Lerp(grip,tip,.12f),crown.transform.position)<.03f;
                }
                if(sweep && sweep.enabled) { ordered &= auraCels.Count>0; sweepCels.Add(sweep.sprite); }
                if(wave)
                {
                    ordered &= sweepCels.Count>0;
                    combatFramed &= Mathf.Abs(cam.orthographicSize-originalSize)<.03f && Vector3.Distance(cam.transform.position,combatCenter)<.03f;
                    Rect cell=crescent.sprite.rect;
                    int index=(3-Mathf.RoundToInt(cell.y/cell.height))*2+Mathf.RoundToInt(cell.x/cell.width)+1;
                    if(waveCels.Count==0 || waveCels[waveCels.Count-1]!=index)waveCels.Add(index);
                }
                if(mote && mote.enabled){ordered &= waveCels.Count>0; shedsMotes=true;}
                if(lit && !wave && waves==0 && boss.DuelTipClearance>2.65f) highBeforeCut=true;
                if(wave && !moonPassed){waves++;lastWaveX=crescent.transform.position.x;}
                if(wave && Mathf.Abs(crescent.transform.position.x-lastWaveX)>1f) waveTravelled=true;
                moonPassed=wave;
                if(GameEvents.BossPhase==1 && FindObjectsByType<BossBullet>(FindObjectsSortMode.None).Length>=3)fan=true;
                if(!boss.DuelSwordDrawn) {
                    staticBlade&=Vector3.Distance(blade.transform.position,planted)<.015f;
                    if(GameEvents.BossPhase==2 && Mathf.Abs(boss.transform.position.x-startX)>.3f)walked=true;
                }
                var scar=GameObject.Find("Duel Fixed scar");
                var tell=GameObject.Find("Duel Tell");
                alwaysArmed &= !boss.DuelSwordDrawn || boss.DuelBladeAtHand;
                var rift=boss.RiftStage;
                if(rift==DuelSpaceRift.Stage.Cutting && rift!=previousRift) cutRifts++;
                seenRupture|=rift==DuelSpaceRift.Stage.Rupture;
                previousRift=rift;
                int cut=boss.ThunderCut;
                if(cut!=0 && cut!=lastCut) {
                    passes++;
                    followedMotion &= Mathf.Abs(boss.transform.position.x-previousX)>.005f;
                }
                if(cut==1){firstTrailFrames++;firstSparks|=boss.ThunderSparks>0;}
                if(cut==2){returnTrailFrames++;returnSparks|=boss.ThunderSparks>0;}
                lastCut=cut; previousX=boss.transform.position.x;
                if(snap && boss.HoldingPhaseTwoGuard && boss.DuelBladeAtHand && !tell && !scar) guardFrames++;
                var beat=boss.IntroBeat;
                introBeats |= 1 << (int)beat;
                if(beat!=DuelAwakeningFx.Beat.Dormant && !castingLight)
                    castingLight=boss.transform.Find("Sword awakening/Casting palm light").GetComponent<SpriteRenderer>();
                bool palmLit=castingLight && castingLight.enabled;
                if(palmLit) {
                    litPalmFrames++;
                    glowAfterDraw &= boss.DuelSwordDrawn && (beat==DuelAwakeningFx.Beat.Release || beat==DuelAwakeningFx.Beat.Return);
                }
                minSize=Mathf.Min(minSize,cam.orthographicSize);
                if(beat==DuelAwakeningFx.Beat.Release && !releaseSeen) {
                    releaseSeen=true; releaseClearance=boss.DuelTipClearance;
                }
                if(boss.DuelSwordDrawn && tell && !opening) {
                    opening=true;
                    restored=beat==DuelAwakeningFx.Beat.Dormant && !GameObject.Find("Sword awakening")
                        && Mathf.Abs(originalSize-cam.orthographicSize)<.02f && cam.GetComponent<CameraShake>().enabled;
                }
                if(scar) {
                    if(!echo){echo=true;scarPosition=scar.transform.position;scarWidth=scar.transform.localScale.x;beforeEcho=hp.CurrentHealth;}
                    fixedScar&=Vector3.Distance(scar.transform.position,scarPosition)<.01f && Mathf.Abs(scar.transform.localScale.x-scarWidth)<.01f;
                    if(!snap && hp.CurrentHealth<beforeEcho-.1f){snap=true;snapT=Time.time;}
                }
                var bv=cam.WorldToViewportPoint(boss.transform.position);var pv=cam.WorldToViewportPoint(hp.transform.position);
                var sv=cam.WorldToViewportPoint(planted);
                times.Add(FormattableString.Invariant($"{count},{GameEvents.BossPhase},{(boss.DuelSwordDrawn?1:0)},{bv.x:F4},{bv.y:F4},{pv.x:F4},{sv.x:F4},{(scar?2:tell?1:0)},{hp.CurrentHealth:F1},{(int)beat},{cam.orthographicSize:F3},{boss.DuelTipClearance:F3},{(palmLit?1:0)},{cut},{boss.ThunderSparks},{(int)rift},{(boss.DuelBladeAtHand?1:0)},{(boss.HoldingPhaseTwoGuard?1:0)},{recovery.Count},{draw.Count},{salute.Count},{(lit?1:0)},{(wave?1:0)}"));
                RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=ft});
                var prev=RenderTexture.active;RenderTexture.active=ft;tex.ReadPixels(new Rect(0,0,960,540),0,0,false);RenderTexture.active=prev;
                var data=tex.GetRawTextureData();frames.Write(data,0,data.Length);
                if(audio){int samples=AudioRenderer.GetSampleCountForCaptureFrame()*channels;if(samples>0){using(var buffer=new NativeArray<float>(samples,Allocator.Temp)){if(AudioRenderer.Render(buffer)){var fs=buffer.ToArray();var bytes=new byte[fs.Length*sizeof(float)];Buffer.BlockCopy(fs,0,bytes,0,bytes.Length);sound.Write(bytes);}}}}
                count++;
                if(snap && Time.time-snapT>2.1f)break;
                yield return null;
            }
        }
        if(audio)AudioRenderer.Stop();
        RenderTexture.ReleaseTemporary(ft);Destroy(tex);
        File.WriteAllLines(Path.Combine(dir,"frames.csv"),times);
        File.WriteAllText(Path.Combine(dir,"audio.txt"),AudioSettings.outputSampleRate+" "+channels);
        GameEvents.BossPhaseChanged-=phase;
        // Fast extraction can skip samples on the recording clock.
        int expectedDraw=ExpectedDrawFrames(Time.captureFramerate);
        Check(recovery.Count==DuelSwordRig.RecoveryFrames && draw.Count>=expectedDraw-1 && draw.Count<=DuelSwordRig.DrawFrames &&
            salute.Count==DuelSwordRig.SalutePlayedFrames, $"visible drawings: recovery {recovery.Count}, draw {draw.Count}/{expectedDraw}, salute {salute.Count}");
        float riseSeconds = (firstSettle - firstRiseMovement + 1f) / Time.captureFramerate;
        float braceSeconds = rearSamples / (float)Time.captureFramerate;
        Check(firstRiseMovement >= 0 && reachSample > firstRiseMovement && riseSeconds >= 2.5f && riseSeconds <= 3f,
            $"prone-to-reach movement lasts {riseSeconds:F2}s after the portrait");
        Check(matchedBlink, "identical planted grip drawing on both sides of the blink");
        Check(singlePull && combatFramed, "one continuous pullback in size and position through the draw, salute and wave");
        Check(braceSeconds >= .2f && braceSeconds <= .3f, $"rear anticipation on screen for {braceSeconds:F3}s");
        Check(highBeforeCut && waveTravelled && waves==1, "raised tip gathers light before the single crescent crosses the arena");
        Check(lastDrawSample>=0 && firstSaluteSample==lastDrawSample+1, "draw and raised-sword sequence meet on consecutive rendered frames");
        Check(plantedDraw && combatFramed,"fixed footing through draw and battle framing before impact");
        Check(aligned && auraCels.Count==4 && sweepCels.Count==8, $"blade-registered charge {auraCels.Count}/4 and swing {sweepCels.Count}/8");
        bool fullFlight = waveCels.Count >= 12 && (waveCels.Count - 4) % 4 == 0 &&
            waveCels.Take(2).SequenceEqual(new[]{1,2}) && waveCels.Skip(waveCels.Count-2).SequenceEqual(new[]{7,8}) &&
            waveCels.Skip(2).Take(waveCels.Count-4).Select((cel,i)=>cel==3+i%4).All(correct=>correct);
        Check(fullFlight && ordered && shedsMotes,
            "charge, swing, travelling moonwave and wake in sequence: "+string.Join(",",waveCels));
        Check(introBeats==31 && minSize < originalSize*.85f,"all four intro beats play and camera closes in");
        Check(releaseSeen && releaseClearance>.015f,"stone breaks when the sword tip first clears the floor");
        Check(litPalmFrames>4 && glowAfterDraw,"the spell lights the open palm after pickup");
        Check(restored,"first parry tell has the original camera and no intro effects");
        Check(passes==2 && followedMotion && firstTrailFrames>3 && returnTrailFrames>3 && firstSparks && returnSparks,
            "both opening dashes first emit lightning and sparks on actual travel");
        var riftSurface=flow.ActiveStage.GetComponentInChildren<DuelSpaceRift>();
        Check(riftSurface && riftSurface.SamplesBackdrop,"rift shader renders on the active GPU with the real arena backdrop");
        Check(alwaysArmed && boss.DuelSwordDrawn,"blade stays visibly attached from pickup through both cuts, casting and recovery");
        Check(guardFrames>=Time.captureFramerate && boss.HoldingPhaseTwoGuard && cutRifts==2,"entire pickup and two-stroke opener plays once and ends in armed guard");
        boss.TakeDamage(new DamageInfo(1,hp.gameObject));
        yield return new WaitForSeconds(1.4f);
        Check(boss.HoldingPhaseTwoGuard && boss.DuelBladeAtHand && boss.ThunderCut==0 && !GameObject.Find("Duel Tell"),"further damage does not restart the opener");
        Check(cutRifts==2 && seenRupture,"both opening strokes cut space and the delayed snap reopens the fixed scar");
        Check(fan,"original phase-one fan fires");
        Check(walked && staticBlade && boss.DuelSwordDrawn && phaseEvents==1,"half health triggers one approach to the planted sword and pickup");
        Check(opening&&echo&&fixedScar&&snap,"opening then fixed echo; stationary player takes echo damage");
        Check(Mathf.Abs(beforeEcho-hp.CurrentHealth-18)<.1f,"echo deals exactly 18 damage");
        // Leave the old mark after it appears and let the snap finish.
        hp.Heal(100);Place(boss.transform.position.x-1.25f);boss.ForceAttack(BossState.DuelAftercut);
        // The previous scar was scheduled for Destroy on interrupt. Wait for the new attack.
        yield return null; yield return null;
        float until=Time.time+3;
        bool uncharged=true,ordinaryRift=false;
        while(!GameObject.Find("Duel Fixed scar") && Time.time<until) {
            ordinaryRift|=boss.RiftStage==DuelSpaceRift.Stage.Cutting && boss.DuelBladeAtHand;
            uncharged &= boss.ThunderCut==0 && boss.ThunderSparks==0;
            yield return null;
        }
        Check(ordinaryRift,"ordinary sword swings also open a rift");
        Check(uncharged,"subsequent ordinary cuts do not repeat the opening lightning");
        var active=GameObject.Find("Duel Fixed scar");
        bool sawNewScar = active != null;
        if(active) {
            float center=active.transform.position.x;
            float clear=active.transform.localScale.x*.5f+1.5f;
            Place(center + (center>0 ? -clear : clear));
        }
        float safe=hp.CurrentHealth;
        yield return new WaitForSeconds(1.05f);
        Check(sawNewScar && Mathf.Approximately(safe,hp.CurrentHealth),"stepping off the fixed track avoids the second cut ("+safe+" -> "+hp.CurrentHealth+")");
        // Trigger a real player parry, so the weapon notifies BossSlashAttack through IParryable.
        hp.Heal(100);
        boss.ForceAttack(BossState.DuelOpening);
        float deadlineForReturn=Time.time+4;
        while(boss.ThunderCut!=1 && Time.time<deadlineForReturn) yield return null;
        while(GameObject.Find("Duel Tell") && Time.time<deadlineForReturn) yield return null;
        while(!GameObject.Find("Duel Tell") && Time.time<deadlineForReturn) yield return null;
        Check(Time.time<deadlineForReturn,"charged return follows the first stroke inside the opener");
        float side=hp.transform.position.x>=boss.transform.position.x?1:-1;
        Place(boss.transform.position.x+side*1.05f);
        yield return new WaitForSeconds(.27f);
        var mouse=InputSystem.AddDevice<Mouse>("DuelTestMouse");
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState());yield return new WaitForSeconds(.25f);
        Check(blade.enabled && boss.GetComponent<SpriteRenderer>().sprite.name.StartsWith("Boss_Stagger") && !GameObject.Find("Duel Fixed scar"),"parrying the live sword staggers the boss and cancels the echo");
        Check(boss.ThunderCut==0 && boss.ThunderSparks==0,"parrying the charged return clears the trail and airborne sparks");
        Check(boss.DuelBladeAtHand && boss.RiftStage==DuelSpaceRift.Stage.None,"stagger keeps the blade at the animated hand and clears the wound");
        Place(boss.transform.position.x-3.5f);yield return endFrame;
        SnapshotPose("stagger");
        InputSystem.RemoveDevice(mouse);
        float recoveryDeadline=Time.time+4;
        while(!boss.HoldingPhaseTwoGuard && Time.time<recoveryDeadline) yield return null;
        yield return new WaitForSeconds(1.4f);
        Check(boss.HoldingPhaseTwoGuard && !GameObject.Find("Duel Tell"),"a parried opener recovers into guard without replay");
        boss.ForceAttack(BossState.Backstep);yield return null;
        Check(boss.DuelBladeAtHand && boss.GetComponent<SpriteRenderer>().forceRenderingOff,"backstep retains the armed stance");
        boss.TakeDamage(new DamageInfo(99999,hp.gameObject));
        var reaction=boss.GetComponent<SpriteRenderer>();
        int deathFrames=0; bool deathGrip=true; Sprite lastDeath=null;
        float timeout=Time.unscaledTime+6;
        while(boss && Time.unscaledTime<timeout && deathFrames<8)
        {
            yield return endFrame;
            if(!boss) break;
            if(reaction.sprite && reaction.sprite.name.StartsWith("Boss_Death_")) {
                deathGrip &= boss.DuelBladeAtHand && !reaction.forceRenderingOff;
                if(reaction.sprite!=lastDeath) {
                    deathFrames++;lastDeath=reaction.sprite;
                    if(deathFrames==1 || deathFrames==5 || deathFrames==8) SnapshotPose("fall-"+deathFrames);
                }
            }
            yield return null;
        }
        Check(deathFrames>=7 && deathGrip,"weapon follows the hand through the falling animation ("+deathFrames+" frames)");

        flow.ReturnToTitle();yield return null;yield return null;
        Check(!GameObject.Find("Oath blade")&&!GameObject.Find("Duel Fixed scar"),"leaving the arena cleans blade and marks");
        // Repeat the encounter and leave during the close-up, including a pause/resume.
        flow.StartRun();
        var rack=flow.ActiveStage.GetComponentInChildren<CorridorWeaponSelection>();
        flow.SelectWeapon(rack.weaponPrefabs.First(x=>x && x.name.Contains("Uchigatana")));
        flow.BeginBattle();
        boss=flow.ActiveBoss.GetComponent<BossController>();
        float deadline=Time.time+13f; // First-phase attack, collapse and recovery before the grip.
        while(boss.IntroBeat!=DuelAwakeningFx.Beat.Grip && Time.time<deadline) yield return null;
        Check(Time.time - (deadline - 13f) < 6f && boss.IntroBeat == DuelAwakeningFx.Beat.Grip,
            "retry reaches the grip via the short kneeling intro");
        bool atGrip=boss.IntroBeat==DuelAwakeningFx.Beat.Grip;
        flow.TogglePause();
        yield return null;
        var pausedPosition=cam.transform.position;
        float pausedSize=cam.orthographicSize;
        for(int i=0;i<8;i++) yield return null;
        Check(atGrip && flow.State==GameFlowState.Paused && boss.IntroBeat==DuelAwakeningFx.Beat.Grip
            && cam.transform.position==pausedPosition && Mathf.Approximately(pausedSize,cam.orthographicSize),
            "pause freezes the grip and its camera");
        flow.TogglePause(); yield return null;
        Check(flow.State==GameFlowState.Battle && boss.IntroBeat!=DuelAwakeningFx.Beat.Dormant,
            "resuming keeps the draw at its captured beat");
        deadline=Time.time+7f;
        SpriteRenderer tipLight=null;
        while ((!tipLight || !tipLight.enabled) && Time.time<deadline)
        {
            tipLight=GameObject.Find("Moon blade aura")?.GetComponent<SpriteRenderer>();
            yield return null;
        }
        flow.TogglePause();
        yield return null;
        var tipPosition=tipLight ? tipLight.transform.position : Vector3.zero;
        pausedSize=cam.orthographicSize;
        for(int i=0;i<8;i++) yield return null;
        Check(tipLight && tipLight.enabled && tipLight.transform.position==tipPosition &&
            Mathf.Approximately(cam.orthographicSize,pausedSize),"moonlight and framing hold through a paused salute");
        flow.ReturnToTitle(); yield return null; yield return null;
        Check(!GameObject.Find("Moonlight great slash") && !GameObject.Find("Sword awakening") && cam.GetComponent<CameraShake>().enabled
            && Mathf.Abs(originalSize-cam.orthographicSize)<.02f, "leaving mid-salute restores the combat camera and clears moonlight");
        File.AppendAllText(Path.Combine(dir,"checks.txt"),failed?"FAILED":"ALL PASS");
        Application.Quit(failed?1:0);
    }
}
#endif
