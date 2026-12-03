using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

internal static class PhaseTwoTrialBuild
{
    public static void Run()
    {
        var main = EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).First();
        if (main!="Assets/_Game/Scenes/Main.unity") throw new InvalidOperationException(main);
        string target = Path.GetFullPath("Builds/DuelPreview/BossPhaseTwo.exe");
        var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{main},target=BuildTarget.StandaloneWindows64,
            locationPathName=target,extraScriptingDefines=new[]{"PHASE_TWO_TRIAL"}
        });
        if(build.summary.result!=BuildResult.Succeeded) throw new Exception(build.summary.result.ToString());
    }
}
