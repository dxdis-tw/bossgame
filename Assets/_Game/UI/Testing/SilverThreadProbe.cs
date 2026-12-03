#if SILVER_THREAD_DEMO
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal sealed class SilverThreadProbe : MonoBehaviour
{
    const int Width=960, Height=540, Fps=48;
    string dir;
    readonly List<string> results=new List<string>();
    bool failed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args=Environment.GetCommandLineArgs();
        int flag=Array.IndexOf(args,"-record-silver");
        if(flag<0 || flag+1>=args.Length) return;
        new GameObject("Silver thread review").AddComponent<SilverThreadProbe>().dir=args[flag+1];
        Time.captureFramerate=Fps;
    }
    void Check(bool ok,string reason)
    {
        results.Add((ok?"PASS ":"FAIL ")+reason); failed|=!ok;
        File.WriteAllLines(Path.Combine(dir,"checks.txt"),results);
    }
    void Place(Rigidbody2D actor,float x)
    {
        actor.linearVelocity=Vector2.zero;
        actor.position=new Vector2(x,actor.position.y);
        actor.transform.position=actor.position;
        Physics2D.SyncTransforms();
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(dir);
        Application.runInBackground=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        GameFlowController flow;
        while(!(flow=FindAnyObjectByType<GameFlowController>()) || !flow.ActiveBoss) yield return null;
        var boss=flow.ActiveBoss.GetComponent<BossController>();
        var player=flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        var bounds=player.GetComponent<Collider2D>();
        float deadline=Time.time+18;
        while(!boss.HoldingPhaseTwoGuard && Time.time<deadline) yield return null;
        Check(boss.HoldingPhaseTwoGuard,"opening ends with the sword equipped");
        var keyboard=InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        var camera=Camera.main;
        var texture=new Texture2D(Width,Height,TextureFormat.RGB24,false);
        var target=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32);
        var rows=new List<string>{"take,frame,t,line,feet,hp,parry,screenY"};
        for(int take=0;take<3;take++)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(take==1?Key.D:Key.A));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null; yield return null;
            Place(boss.GetComponent<Rigidbody2D>(),take==1?3.35f:-3.55f);
            Place(player.GetComponent<Rigidbody2D>(),take==1?-2.75f:2.80f);
            player.Heal(100);
            yield return new WaitForSeconds(.38f);
            float initial=player.CurrentHealth,floor=bounds.bounds.min.y,lockedY=0;
            bool locked=false,fixedHeight=true,earlyHit=false,sawParry=false,cleared=false,cast=false,armed=true;
            bool key=false,button=false,pressed=false;
            int losses=0;
            float previousHp=initial,age=-1;
            using(var output=File.Create(Path.Combine(dir,"take"+take+".rgb")))
            for(int frame=0;frame<151;frame++)
            {
                if(frame==14) boss.PreviewSilverThread();
                if(!pressed && take==1 && age>=BossController.ThreadSnap-.32f)
                { InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space)); key=pressed=true; }
                if(key && age>=BossController.ThreadSnap+.06f)
                { InputSystem.QueueStateEvent(keyboard,new KeyboardState()); key=false; }
                if(!pressed && take==2 && age>=BossController.ThreadSnap-.11f)
                { InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right)); button=pressed=true; }
                if(button && (age>=BossController.ThreadSnap-.04f || age<0))
                { InputSystem.QueueStateEvent(mouse,new MouseState()); button=false; }
                yield return new WaitForEndOfFrame();
                var display=boss.ThreadDisplay; age=display==null?-1:display.Elapsed;
                bool parry=display!=null && display.Reflected;
                float y=display==null?0:display.Height,feet=bounds.bounds.min.y;
                if(age>=0)
                {
                    cast |= display.Ready; armed &= boss.DuelBladeAtHand;
                    if(age>=BossController.ThreadLock)
                    { if(!locked) { locked=true; lockedY=y; } fixedHeight &= Mathf.Abs(y-lockedY)<.01f; }
                    if(age<BossController.ThreadSnap) earlyHit |= player.CurrentHealth!=initial;
                    if(age>=BossController.ThreadSnap && age<BossController.ThreadSnap+.065f) cleared |= feet>y+.10f;
                }
                sawParry |= parry;
                if(player.CurrentHealth<previousHp) losses++;
                previousHp=player.CurrentHealth;
                Vector3 pos=camera.transform.position; float size=camera.orthographicSize;
                // Keep multiple pillar edges and the entire jump in the review frame.
                float pullback = take == 0 && frame < 85 ? Mathf.SmoothStep(0,1,(age-.20f)/.64f) : 1;
                camera.orthographicSize=take==2?3.8f:Mathf.Lerp(2.26f,4.55f,pullback);
                camera.transform.position=new Vector3(Mathf.Lerp(-3.10f,0,pullback),floor+Mathf.Lerp(1.43f,2.48f,pullback),pos.z);
                float screenY=camera.WorldToViewportPoint(new Vector3(0,y,0)).y;
                rows.Add(FormattableString.Invariant($"{take},{frame},{age:F4},{y:F4},{feet:F4},{player.CurrentHealth:F0},{(parry?1:0)},{screenY:F4}"));
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                camera.transform.position=pos;camera.orthographicSize=size;
                var prev=RenderTexture.active; RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,Width,Height),0,0,false); RenderTexture.active=prev;
                var bytes=texture.GetRawTextureData();output.Write(bytes,0,bytes.Length);
                yield return null;
            }
            Check(cast && armed && locked && fixedHeight && !earlyHit,"real backdrop, equipped sword, fixed height and harmless warning, take "+take);
            if(take==0) Check(losses==1 && player.CurrentHealth==initial-28 && !sawParry,"standing on the line takes one hit");
            if(take==1) Check(cleared && losses==0 && !sawParry,"Space clears the line at release");
            if(take==2) Check(sawParry && losses==0,"right mouse reflects the line and staggers the boss");
            deadline=Time.time+3;
            while(!boss.HoldingPhaseTwoGuard && Time.time<deadline)yield return null;
            Check(boss.HoldingPhaseTwoGuard,"returns to armed guard, take "+take);
        }
        File.WriteAllLines(Path.Combine(dir,"frames.csv"),rows);
        boss.PreviewSilverThread(); yield return new WaitForSeconds(1.0f);
        flow.TogglePause(); yield return null;
        float paused=boss.ThreadDisplay.Elapsed,hp=player.CurrentHealth;
        for(int i=0;i<12;i++)yield return null;
        Check(paused>=BossController.ThreadLock && paused==boss.ThreadDisplay.Elapsed,"pause holds the lock");
        flow.TogglePause(); boss.TriggerStagger(.14f); yield return new WaitForSeconds(1.0f);
        Check(boss.ThreadDisplay.Elapsed<0 && boss.HoldingPhaseTwoGuard && player.CurrentHealth==hp,"interruption clears the line without a late hit");
        RenderTexture.ReleaseTemporary(target); Destroy(texture);
        InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
        File.AppendAllText(Path.Combine(dir,"checks.txt"),failed?"FAILED":"ALL PASS");
        Application.Quit(failed?1:0);
    }
}
#endif
