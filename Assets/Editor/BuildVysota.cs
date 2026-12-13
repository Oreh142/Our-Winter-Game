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
            var dir=Path.GetFullPath(review?"Builds/Review":"Builds/Windows");
            Directory.CreateDirectory(dir);
            var options=new BuildPlayerOptions {
                target=BuildTarget.StandaloneWindows64,
                scenes=new[]{"Assets/Scenes/Vysota.unity"},
                locationPathName=Path.Combine(dir,"Vysota.exe"),
                extraScriptingDefines=review?new[]{"VYSOTA_QA"}:Array.Empty<string>(),
                options=BuildOptions.StrictMode
            };
            var r=BuildPipeline.BuildPlayer(options);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception(r.summary.result.ToString());
            File.Copy("steam_appid.txt",Path.Combine(dir,"steam_appid.txt"),true);
            Debug.Log("Vysota "+r.summary.result+" | "+r.summary.totalSize+" bytes | "+r.summary.totalErrors+" errors");
        }
    }
}