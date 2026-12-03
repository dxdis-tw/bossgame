using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

internal static class PhaseTwoTrialBuild
{
    const string EditorRotationPass = "BossGame.PhaseTwoRotation.Pass";

    // Batch entry point. Exercise a second Play session in the same editor so
    // cached native objects are checked with the project's actual domain-reload setting.
    public static void RunEditorRotationTests()
    {
        var args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-check-rotation");
        if (flag < 0 || flag + 1 >= args.Length)
            throw new ArgumentException("Pass -check-rotation followed by the result file.");
        File.WriteAllText(args[flag + 1], string.Empty);
        SessionState.SetInt(EditorRotationPass, 1);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Main.unity");
    }

    [InitializeOnLoadMethod]
    static void WatchRotationTest()
    {
        var args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-check-rotation");
        if (flag < 0 || flag + 1 >= args.Length) return;
        string result = args[flag + 1];
        // An executeMethod can run before the editor's startup assembly refresh.
        // Start from the editor update loop after imports and reloads have settled.
        double readyAt = double.PositiveInfinity;
        double deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += () =>
        {
            if (SessionState.GetInt(EditorRotationPass, 0) == 0) return;
            double now = EditorApplication.timeSinceStartup;
            if (now >= deadline) { EditorApplication.Exit(1); return; }
            if (double.IsPositiveInfinity(readyAt) || EditorApplication.isCompiling || EditorApplication.isUpdating)
                readyAt = now + 12;
            else if (!EditorApplication.isPlayingOrWillChangePlaymode && now >= readyAt)
            {
                readyAt = double.PositiveInfinity;
                EditorApplication.LockReloadAssemblies();
                UnityEngine.Debug.Log("Rotation check entering Play session " + SessionState.GetInt(EditorRotationPass, 0));
                EditorApplication.EnterPlaymode();
            }
        };
        EditorApplication.playModeStateChanged += state =>
        {
            int pass = SessionState.GetInt(EditorRotationPass, 0);
            if (pass == 0 || state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.UnlockReloadAssemblies();
            if (!File.Exists(result) || !File.ReadAllText(result).EndsWith("ALL PASS", StringComparison.Ordinal))
            {
                SessionState.EraseInt(EditorRotationPass);
                EditorApplication.Exit(1);
                return;
            }
            if (pass == 1)
            {
                File.Copy(result, result + ".first-play", true);
                File.WriteAllText(result, string.Empty);
                SessionState.SetInt(EditorRotationPass, 2);
                readyAt = EditorApplication.timeSinceStartup + 1;
                return;
            }
            SessionState.EraseInt(EditorRotationPass);
            EditorApplication.Exit(0);
        };
    }

    public static void Run() => Build("Builds/DuelPreview/BossPhaseTwo.exe", new[]{"PHASE_TWO_TRIAL"});
    public static void RunRotationTests() => Build("Builds/PhaseTwoChecks/BossGame-Checks.exe", new[]{"PHASE_TWO_ROTATION_TEST"});
    public static void RunSilverThread() => Build("Builds/SilverThreadPreview/BossSilverThread.exe", new[]{"PHASE_TWO_TRIAL","SILVER_THREAD_DEMO"});
    public static void RunRisingCut() => Build("Builds/RisingCutPreview/BossRisingCut.exe", new[]{"PHASE_TWO_TRIAL","RISING_CUT_DEMO"});
    public static void RunArchfall() => Build("Builds/ArchfallPreview/BossArchfall.exe", new[]{"PHASE_TWO_TRIAL","ARCHFALL_DEMO"});

    static void Build(string destination,string[] defines)
    {
        var main = EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).First();
        if (main!="Assets/_Game/Scenes/Main.unity") throw new InvalidOperationException(main);
        string target = Path.GetFullPath(destination);
        var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{main},target=BuildTarget.StandaloneWindows64,
            locationPathName=target,extraScriptingDefines=defines
        });
        if(build.summary.result!=BuildResult.Succeeded) throw new Exception(build.summary.result.ToString());
    }
}
