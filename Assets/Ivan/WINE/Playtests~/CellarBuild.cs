using UnityEditor;
public class CellarBuild{
public static void Build(){
PlayerSettings.productName="Sunpress Vineyard";
PlayerSettings.companyName="Casa Sunpress";
PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.casa.sunpress");
PlayerSettings.fullScreenMode=UnityEngine.FullScreenMode.FullScreenWindow;
var r=BuildPipeline.BuildPlayer(new[]{"Assets/WINE/Sunpress.unity"},"Build/Sunpress Vineyard.app",BuildTarget.StandaloneOSX,BuildOptions.None);
if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Build failed");
}}
