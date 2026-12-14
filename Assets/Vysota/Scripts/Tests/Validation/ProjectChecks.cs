using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vysota
{
    internal static class ProjectChecks
    {
        internal const string ScenePath = "Assets/Vysota/Scenes/Vysota.unity";

        internal static void Run(GameObject uiRoot, UnityEngine.Object actions)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).ToArray();
            Require(scenes.Length == 1 && scenes[0].path == ScenePath, ScenePath);
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                foreach (var root in roots) CheckScripts(root);
                var game = roots.SelectMany(root => root.GetComponentsInChildren<FarmGame>(true)).Single();
                using var data = new SerializedObject(game);
                var scenery = roots.SelectMany(root => root.GetComponentsInChildren<FarmScenery>(true)).Single();
                Require(data.FindProperty("scenery").objectReferenceValue == scenery,"FarmGame.scenery");
                CheckScenery(scenery);
                Require(data.FindProperty("controls").objectReferenceValue == actions, "FarmGame.controls");
                Require(data.FindProperty("uiPrefab").objectReferenceValue == uiRoot.GetComponent<UIRootView>(), "FarmGame.uiPrefab");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Vysota" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Require(prefab, path);
                CheckScripts(prefab);
            }

            var shaders = GameConfig.Active.Shaders;
            CheckShader(shaders.Backrooms, nameof(shaders.Backrooms));
            CheckShader(shaders.Country, nameof(shaders.Country));
            CheckShader(shaders.FarmWeave, nameof(shaders.FarmWeave));
            CheckShader(shaders.Filament, nameof(shaders.Filament));
            CheckShader(shaders.Print, nameof(shaders.Print));
            CheckShader(shaders.SeasonAir, nameof(shaders.SeasonAir));
            CheckShader(shaders.SeasonCover, nameof(shaders.SeasonCover));
            CheckShader(shaders.Strata, nameof(shaders.Strata));

            CheckAudio(GameConfig.Active.Audio.Clips);
            CheckLayout();
        }

        static void CheckAudio(AudioClip[] clips)
        {
            Require(clips != null && clips.All(clip => clip), "AudioConfig.Clips");
            Require(clips.Select(clip => clip.name).Distinct().Count() == clips.Length, "Duplicate audio clip name");
            var loops = new[] { "Signals", "FieldAir", "NightAir", "Pressure" };
            var effects = new[] { "Click", "Step0", "Step1", "Step2", "Sow", "Gather", "Pour", "Refill",
                "Build", "Craft", "Swing", "Impact", "Depart", "Warning", "Clear", "Intruder", "Hurt" };
            foreach (var key in loops.Concat(effects))
            {
                bool loop = loops.Contains(key);
                var clip = clips.FirstOrDefault(c => c.name == key);
                Require(clip, "AudioConfig.Clips: " + key);
                string path = AssetDatabase.GetAssetPath(clip);
                Require(path.StartsWith("Assets/Vysota/Audio/", StringComparison.Ordinal), path);
                Require(clip.loadType == (loop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad)
                    && clip.preloadAudioData == !loop, path + " import settings");
            }
        }

        static void CheckScenery(FarmScenery view)
        {
            foreach (var field in typeof(FarmScenery).GetFields())
            {
                var value = field.GetValue(view);
                if (value is Array list)
                    foreach (var element in list)
                        Require(element is UnityEngine.Object part && part, "FarmScenery." + field.Name);
                else Require(value is UnityEngine.Object reference && reference, "FarmScenery." + field.Name);
            }
            Require(view.Parking.Length == CrewActions.FleetLimit && view.Smoke.Length == 6 &&
                view.Birches.Length == 4 && view.Spruces.Length == 4, "Scenery variants");
            Require(view.Well.bounds.Contains(WorldQuery.Well + Vector3.up) &&
                view.Depot.bounds.Contains(WorldQuery.Depot + Vector3.up), "Landmark anchors");
            var ground = view.GetComponentsInChildren<MeshCollider>(true).Single();
            Require(ground.name == "Ground" && ground.sharedMesh, "Single walkable surface");
            foreach (var part in view.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = part.sharedMesh;
                Require(mesh && AssetDatabase.GetAssetPath(mesh).EndsWith(".fbx",StringComparison.OrdinalIgnoreCase) &&
                    mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) &&
                    mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1) &&
                    part.GetComponent<MeshRenderer>().sharedMaterial, "Island FBX " + part.name);
            }
            var planted = view.TreePositions().ToArray();
            var trees = Farm.Create(1978,planted).Sites.Where(s=>s.Kind==SiteKind.Tree).Select(s=>s.Pos);
            Require(trees.SequenceEqual(planted), "Grove positions must be on free land");
        }

        static void CheckShader(Shader shader, string key)
        {
            string path = "Assets/Vysota/Art/Shaders/" + key + ".shader";
            Require(shader && AssetDatabase.GetAssetPath(shader) == path && shader.name == "Vysota/" + key, path);
            Require(!ShaderUtil.ShaderHasError(shader), "Shader compilation: " + key);
        }

        static void CheckLayout()
        {
            const string scripts = "Assets/Vysota/Scripts/";
            foreach (var path in Directory.EnumerateFiles("Assets/Vysota", "*", SearchOption.AllDirectories))
            {
                string script = path.Replace('\\', '/');
                string extension = Path.GetExtension(script);
                if (extension == ".meta" || script.StartsWith(scripts + "Editor/Networking/Generator~/", StringComparison.Ordinal)) continue;
                if (script == scripts + "Networking/Contracts/Vysota.Generator.dll") continue;
                bool code = extension == ".cs" || extension == ".asmdef" || extension == ".asmref";
                Require(code == script.StartsWith(scripts, StringComparison.Ordinal), script);
                if (extension != ".cs") continue;
                string assembly = CompilationPipeline.GetAssemblyNameFromScriptPath(script)?.Replace(".dll", "");
                Require(assembly != null && assembly.StartsWith("Vysota.", StringComparison.Ordinal), script);
                if (script.StartsWith(scripts + "Editor/", StringComparison.Ordinal)) Require(assembly == "Vysota.Editor", script);
                if (script.StartsWith(scripts + "Tests/", StringComparison.Ordinal)) Require(assembly == "Vysota.Tests", script);
                if (script.StartsWith(scripts + "Gameplay/", StringComparison.Ordinal))
                {
                    string expected = script.Contains("/Controls/") ? "Application" :
                        script.Contains("/Visuals/") ? "World" : script.Contains("/UI/") ? "UI" :
                        script.Contains("/Inventory/Items/") ? "Inventory" : "Simulation";
                    Require(assembly == "Vysota." + expected, script + " → " + assembly);
                }
            }
        }

        static void CheckScripts(GameObject root)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                    root.name + "/" + child.name);
        }

        static void Require(bool valid, string subject)
        {
            if (!valid) throw new BuildFailedException("Vysota project check failed: " + subject);
        }
    }
}
