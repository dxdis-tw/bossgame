#if RISING_CUT_DEMO
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal sealed class RisingCutProbe : MonoBehaviour
{
    const int Width = 960, Height = 540, Fps = 48;
    string directory;
    readonly List<string> checks = new List<string>();
    bool failed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-record-rising");
        if (flag < 0 || flag + 1 >= args.Length) return;
        new GameObject("Rising cut recording").AddComponent<RisingCutProbe>().directory = args[flag + 1];
        Time.captureFramerate = Fps;
    }
    void Check(bool condition, string label)
    {
        failed |= !condition;
        checks.Add((condition ? "PASS " : "FAIL ") + label);
        File.WriteAllLines(Path.Combine(directory,"checks.txt"), checks);
    }
    static void Place(Rigidbody2D body, float x)
    {
        body.linearVelocity = Vector2.zero;
        body.position = new Vector2(x, body.position.y);
        body.transform.position = body.position;
        Physics2D.SyncTransforms();
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(directory);
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        GameFlowController flow;
        while (!(flow = FindAnyObjectByType<GameFlowController>()) || !flow.ActiveBoss) yield return null;
        var boss = flow.ActiveBoss.GetComponent<BossController>();
        var player = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        var camera = Camera.main;
        var feedback = flow.GetComponent<HitFeedback>();
        if (feedback) feedback.rumble = false;
        float deadline = Time.time + 16;
        while (!boss.HoldingPhaseTwoGuard && Time.time < deadline) yield return null;
        Check(boss.HoldingPhaseTwoGuard, "approved opener reaches armed guard");
        var mouse = InputSystem.AddDevice<Mouse>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var playerBody = player.GetComponent<Rigidbody2D>();
        var bossBody = boss.GetComponent<Rigidbody2D>();
        var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var rows = new List<string> { "take,frame,beat,hp,bossX,playerX" };
        for (int take = 0; take < 2; take++)
        {
            Place(bossBody, 4.54f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
            Place(playerBody, 5.99f);
            player.Heal(100);
            yield return new WaitForSeconds(.35f);
            float hp = player.CurrentHealth;
            int swing = -1, hold = -1, split = -1, parry = -1, lost = 0;
            bool armed = true;
            using (var output = File.Create(Path.Combine(directory,"take"+take+".rgb")))
            {
                for (int frame = 0; frame < 110; frame++)
                {
                    if (frame == 14) boss.PreviewRisingCut();
                    if (take == 1 && frame == 42) InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
                    if (take == 1 && frame == 44) InputSystem.QueueStateEvent(mouse, new MouseState());
                    yield return new WaitForEndOfFrame();
                    string beat = boss.RisingBeat ?? "guard";
                    if (beat == "swing" && swing < 0) swing = frame;
                    if (beat == "hold" && hold < 0) hold = frame;
                    if (beat == "split" && split < 0) split = frame;
                    if (beat == "parry" && parry < 0) parry = frame;
                    if (beat != "parry") armed &= boss.DuelBladeAtHand;
                    if (player.CurrentHealth != hp) { lost++; hp = player.CurrentHealth; }
                    rows.Add(FormattableString.Invariant($"{take},{frame},{beat},{hp:F0},{boss.transform.position.x:F3},{player.transform.position.x:F3}"));
                    float size = camera.orthographicSize;
                    Vector3 position = camera.transform.position;
                    float floor = player.GetComponent<Collider2D>().bounds.min.y;
                    camera.orthographicSize = 2.64f;
                    camera.transform.position = new Vector3(5.37f, floor+1.60f,position.z);
                    RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination=target });
                    camera.transform.position = position; camera.orthographicSize = size;
                    var previous = RenderTexture.active;
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                    RenderTexture.active = previous;
                    var bytes = texture.GetRawTextureData();
                    output.Write(bytes,0,bytes.Length);
                    yield return null;
                }
            }
            Check(armed && boss.RisingStoneReady, "equipped sword and arena shader, take "+take);
            if (take == 0) Check(lost == 1 && Mathf.Approximately(player.CurrentHealth,player.maxHealth-16) && swing>=0 && hold>swing && split-hold>=4 && parry<0, "single physical hit; stone splits after the held pose");
            else
            {
                deadline = Time.time + 3;
                while (!boss.HoldingPhaseTwoGuard && Time.time < deadline) yield return null;
                Check(lost==0 && parry>=0 && split<0 && boss.HoldingPhaseTwoGuard, "right-click parry staggers the boss, stops the split and costs no health");
            }
        }
        File.WriteAllLines(Path.Combine(directory,"frames.csv"),rows);
        Place(playerBody, -.5f);
        float before = player.CurrentHealth;
        boss.PreviewRisingCut();
        bool mirroredStarted = boss.RisingBeat == "wind";
        yield return new WaitForSeconds(1.8f);
        Check(mirroredStarted && boss.HoldingPhaseTwoGuard && player.CurrentHealth == before,"out-of-range mirrored cut misses");
        RenderTexture.ReleaseTemporary(target); Destroy(texture);
        InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keyboard);
        File.AppendAllText(Path.Combine(directory,"checks.txt"),failed?"FAILED":"ALL PASS");
        Application.Quit(failed?1:0);
    }
}
#endif
