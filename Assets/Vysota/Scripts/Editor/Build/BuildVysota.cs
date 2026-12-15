using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Vysota
{
    public static class BuildVysota
    {
        [MenuItem("Vysota/Build Windows x64")]
        public static void Windows()=>Build(false);
        public static void Review()=>Build(true);
        static void Build(bool review)
        {
            InterfaceChecks.Run();
            var dir=Path.GetFullPath(review?"Builds/Review106":"Builds/Windows-0.10.6");
            Directory.CreateDirectory(dir);
            var options=new BuildPlayerOptions {
                target=BuildTarget.StandaloneWindows64,
                scenes=EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName=Path.Combine(dir,"Our Winter Game.exe"),
                extraScriptingDefines=review?new[]{"VYSOTA_QA"}:Array.Empty<string>(),
                options=BuildOptions.StrictMode
            };
            var r=BuildPipeline.BuildPlayer(options);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception(r.summary.result.ToString());
            File.Copy("steam_appid.txt",Path.Combine(dir,"steam_appid.txt"),true);
            if(!review){
                foreach(var path in Directory.GetFiles("Docs","*.txt",SearchOption.TopDirectoryOnly))
                    File.Copy(path,Path.Combine(dir,Path.GetFileName(path)),true);
                string licenses=Path.Combine(dir,"Licenses");
                Directory.CreateDirectory(licenses);
                foreach(var path in Directory.GetFiles("Vendor")){
                    if(path.EndsWith(".LICENSE")||path.EndsWith(".OFL.txt"))
                        File.Copy(path,Path.Combine(licenses,Path.GetFileName(path)),true);
                }
            }
            Debug.Log("Vysota "+r.summary.result+" | "+r.summary.totalSize+" bytes | "+r.summary.totalErrors+" errors");
        }
    }
}
