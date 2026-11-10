using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>以 -dHudCapture 輸出遊戲自己渲染的 HUD 驗收圖，不操作桌面。</summary>
public static class DHudPreviewCapture
{
    public static IEnumerator Run(GameFlowController flow)
    {
        Application.runInBackground = true;
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-dHudCapture");
        string directory = index >= 0 && index + 1 < args.Length ? args[index + 1] : Path.GetTempPath();
        Directory.CreateDirectory(directory);
        Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
        yield return null;
        flow.StartRun();
        yield return null;
        flow.BeginBattle();
        yield return new WaitForSecondsRealtime(3.5f);
        GameEvents.RaisePlayerHealthChanged(86, 100);
        GameEvents.RaiseUltimateChargeChanged(35, 100);
        yield return new WaitForSecondsRealtime(.6f);
        yield return new WaitForEndOfFrame();
        Save(directory, "hud-normal.png");
        GameEvents.RaiseUltimateChargeChanged(100, 100);
        yield return new WaitForSecondsRealtime(.3f);
        yield return new WaitForEndOfFrame();
        Save(directory, "hud-ready.png");
        GameEvents.RaisePlayerHealthChanged(20, 100);
        GameEvents.RaiseUltimateChargeChanged(75, 100);
        yield return new WaitForSecondsRealtime(.6f);
        yield return new WaitForEndOfFrame();
        Save(directory, "hud-critical.png");
        Screen.SetResolution(854, 480, FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.5f);
        yield return new WaitForEndOfFrame();
        Save(directory, "hud-small.png");
        Debug.Log("PASS: four HUD previews exported.");
        Application.Quit();
    }

    static void Save(string directory, string filename)
    {
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(directory, filename), texture.EncodeToPNG());
        UnityEngine.Object.Destroy(texture);
    }
}
