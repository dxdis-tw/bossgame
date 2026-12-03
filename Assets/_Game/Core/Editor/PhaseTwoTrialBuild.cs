using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

internal static class PhaseTwoTrialBuild
{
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
