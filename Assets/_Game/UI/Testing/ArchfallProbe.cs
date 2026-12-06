#if ARCHFALL_DEMO
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal sealed class ArchfallProbe : MonoBehaviour
{
    string dir;
    bool failed;
    readonly List<string> results=new List<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-record-archfall");
        if(i<0 || i+1>=args.Length)return;
        var probe=new GameObject("Archfall review").AddComponent<ArchfallProbe>();
        probe.dir=args[i+1];Time.captureFramerate=48;
    }
    void Check(bool ok,string text)
    {
        results.Add((ok?"PASS ":"FAIL ")+text);failed|=!ok;
        File.WriteAllLines(Path.Combine(dir,"checks.txt"),results);
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dir);Application.runInBackground=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        GameFlowController flow;
        while(!(flow=FindAnyObjectByType<GameFlowController>()) || !flow.ActiveBoss) yield return null;
        var boss=flow.ActiveBoss.GetComponent<BossController>();
        var player=flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        var cam=Camera.main;
        var feedback=flow.GetComponent<HitFeedback>();if(feedback){feedback.hitStop=false;feedback.rumble=false;}
        float deadline=Time.time+27f;
        while(!boss.HoldingPhaseTwoGuard && Time.time<deadline)yield return null;
        Check(boss.HoldingPhaseTwoGuard,"approved opening finishes in armed guard");
        var keyboard=InputSystem.AddDevice<Keyboard>("ArchfallTestKeyboard");
        var endFrame=new WaitForEndOfFrame();
        var rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
        var rows=new List<string>{"frame,t,landed,playerX,safeX,hp"};
        float before=player.CurrentHealth,safe=0;
        bool seen=false,gpu=false,armed=true,safeLane=false;
        int finalLanded=0,after=0,held=0;float end=Time.time+5.5f;
        using(var file=File.Create(Path.Combine(dir,"arena.rgb")))
        {
            while(Time.time<end)
            {
                yield return endFrame;
                var fx=boss.ActiveArchfall;
                if(fx!=null)
                {
                    seen=true;safe=fx.SafeX;gpu=fx.Ready;armed&=boss.DuelBladeAtHand;finalLanded=fx.Landed;
                    float dx=safe-player.transform.position.x;
                    int move=fx.Elapsed>.24f && Mathf.Abs(dx)>.23f ? (dx>0?1:-1) : 0;
                    if(move!=held)
                    {
                        held=move;
                        InputSystem.QueueStateEvent(keyboard,move==0?new KeyboardState():new KeyboardState(move>0?Key.D:Key.A));
                    }
                    if(fx.Landed==9)safeLane|=Mathf.Abs(dx)<.52f;
                }
                else if(seen){after++;if(after>20)break;}
                rows.Add(FormattableString.Invariant($"{rows.Count-1},{(fx==null?-1f:fx.Elapsed):F4},{(fx==null?-1:fx.Landed)},{player.transform.position.x:F4},{safe:F4},{player.CurrentHealth:F1}"));
                RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
                var prev=RenderTexture.active;RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,960,540),0,0,false);RenderTexture.active=prev;
                var data=tex.GetRawTextureData();file.Write(data,0,data.Length);
                yield return null;
            }
        }
        File.WriteAllLines(Path.Combine(dir,"frames.csv"),rows);
        RenderTexture.ReleaseTemporary(rt);Destroy(tex);InputSystem.RemoveDevice(keyboard);
        Check(seen && gpu && armed,"arch cast renders on this GPU while the boss holds the original sword");
        Check(finalLanded==9 && boss.HoldingPhaseTwoGuard && !GameObject.Find("Archfall blades"),"all nine blades land and clear into guard");
        Check(safeLane && Mathf.Approximately(before,player.CurrentHealth),"walking to the unmarked arch avoids the entire attack");

        player.Heal(100);boss.PreviewArchfall();yield return null;
        var second=boss.ActiveArchfall;
        if(second!=null)
        {
            var body=player.GetComponent<Rigidbody2D>();
            body.position=new Vector2(second.TargetX,body.position.y);player.transform.position=body.position;Physics2D.SyncTransforms();
            float hp=player.CurrentHealth;
            yield return new WaitForSeconds(.50f);
            Check(Mathf.Approximately(player.CurrentHealth,hp),"telegraphs do not deal damage");
            flow.TogglePause();yield return null;float paused=second.Elapsed;
            for(int i=0;i<8;i++)yield return null;
            Check(Mathf.Approximately(paused,second.Elapsed) && Mathf.Approximately(player.CurrentHealth,hp),"pause freezes the armed blades and damage");
            flow.TogglePause();
            yield return new WaitForSeconds(3f);
            Check(Mathf.Approximately(player.CurrentHealth,hp-18),"standing on the marked center takes exactly one 18-damage hit");
        }
        else Check(false,"second cast started");
        boss.PreviewArchfall();yield return new WaitForSeconds(.62f);
        bool midcast=boss.ActiveArchfall!=null;
        boss.TriggerStagger(.15f);yield return null;yield return new WaitForSeconds(.25f);
        Check(midcast && boss.ActiveArchfall==null && !GameObject.Find("Archfall blades") && boss.HoldingPhaseTwoGuard,"interruption clears suspended blades without a late hit");
        boss.PreviewArchfall();yield return new WaitForSeconds(.2f);
        flow.ReturnToTitle();yield return null;yield return null;
        Check(!GameObject.Find("Archfall blades"),"leaving the arena removes cast effects");
        File.AppendAllText(Path.Combine(dir,"checks.txt"),failed?"FAILED":"ALL PASS");
        Application.Quit(failed?1:0);
    }
}
#endif
