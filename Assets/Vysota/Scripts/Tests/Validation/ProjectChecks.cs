using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Localization;
using Unity.Localization.Components;
using Unity.Localization.Editor;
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
            CheckLayout(CheckLocalization());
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
            view.Prepare();
            view.One<PenGroupView>();
            var grove=view.One<GroveView>();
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
            CheckHorizon(view);
            var planted = grove.TreePositions.ToArray();
            var trees = Farm.Create(1978,planted,view.Layout).Sites.Where(s=>s.Kind==SiteKind.Tree).Select(s=>s.Pos);
            Require(trees.Take(planted.Length).SequenceEqual(planted), "Grove positions must be on free land");
            var outer=trees.Skip(planted.Length).ToArray();
            Require(outer.Length==IslandPlan.Rules.OuterTrees&&outer.All(p=>p.magnitude>31&&p.magnitude<IslandPlots.Radius),
                "Expanded grove must stay on the outer meadow");
        }

        // Check render bounds, including the sides of the bus, not just pivots.
        static void CheckHorizon(FarmScenery view)
        {
            float radius=IslandPlots.Radius;
            void Outside(Renderer part)
            {
                var bounds=part.bounds;
                var point=bounds.ClosestPoint(Vector3.up*bounds.center.y);
                Require(point.sqrMagnitude>(radius+4)*(radius+4),"Backdrop above playable land: "+part.name);
            }
            var islands=view.transform.Find("Background Islands").GetComponentsInChildren<MeshRenderer>();
            Require(islands.Length>0,"Distant islands");
            foreach(var part in islands)Outside(part);
            var shapes=view.GetComponentsInChildren<SceneryMotion>(true)
                .Where(m=>m is BalloonMotion or BusMotion).ToArray();
            Require(shapes.Any(m=>m is BalloonMotion)&&shapes.Any(m=>m is BusMotion),"Background traffic");
            foreach(var motion in shapes)
            {
                var part=motion.GetComponent<Renderer>();
                var t=motion.transform;
                var position=t.localPosition;
                var rotation=t.localRotation;
                bool active=motion.gameObject.activeSelf;
                try
                {
                    for(float time=0;time<=WorldQuery.DayLength;time+=.25f)
                    {
                        motion.Sample(time);
                        if(motion.gameObject.activeSelf)Outside(part);
                    }
                }
                finally
                {
                    t.SetLocalPositionAndRotation(position,rotation);
                    motion.gameObject.SetActive(active);
                }
            }
            for(int i=0;i<3;i++)
                for(float time=0;time<=WorldQuery.DayLength;time+=.25f)
                {
                    var pos=FarmArt.ObserverPosition(i,time);
                    Require(new Vector2(pos.x,pos.z).magnitude>radius+16&&pos.y>10,"Wanderer inside the island");
                }
        }

        static void CheckShader(Shader shader, string key)
        {
            string path = "Assets/Vysota/Art/Shaders/" + key + ".shader";
            Require(shader && AssetDatabase.GetAssetPath(shader) == path && shader.name == "Vysota/" + key, path);
            Require(!ShaderUtil.ShaderHasError(shader), "Shader compilation: " + key);
        }

        static readonly Regex TextKey = new Regex(@"\bLoc\.(?:Get|Format)\(\s*""([^""]+)""");
        static readonly Regex Cyrillic = new Regex(@"\p{IsCyrillic}");

        static Dictionary<string, bool> CheckLocalization()
        {
            var settings = LocalizationEditorSettings.ActiveSettings;
            Require(settings && settings.ProjectLocale != null, "Missing project locale");
            var config = GameConfig.Active;
            var keys = new Dictionary<string, bool>(StringComparer.Ordinal);
            var registered = new HashSet<SharedTableData>();
            foreach (var shared in config.TextTables)
            {
                Require(shared && registered.Add(shared), "Missing or duplicate GameConfig.TextTables entry");
                var reference = TableReference.FromGuid(shared.TableCollectionNameGuid);
                var collection = LocalizationEditorSettings.GetCollection(reference);
                Require(collection && collection.SharedData == shared && shared.Entries.Count > 0, shared.name);
                foreach (var entry in shared.Entries)
                    Require(keys.TryAdd(entry.Key, entry.IsSmart), "Duplicate localization key " + entry.Key);
                foreach (var locale in settings.AvailableLocales)
                {
                    var table = collection.GetTable(locale.Identifier);
                    Require(table, "Missing table for " + shared.name + " / " + locale.Code);
                    foreach (var entry in shared.Entries)
                        Require(!string.IsNullOrWhiteSpace(table.GetEntry<StringEntry>(entry.Id)?.Value),
                            collection.TableCollectionName + " / " + locale.Code + " / " + entry.Key);
                }
            }
            foreach (var collection in LocalizationEditorSettings.GetCollections())
                if (AssetDatabase.GetAssetPath(collection).StartsWith("Assets/Vysota/Localization/", StringComparison.Ordinal))
                    Require(registered.Contains(collection.SharedData), "Unregistered text table " + collection.TableCollectionName);

            var names = config.Fittings.Parts.Select(row => row.DisplayName)
                .Concat(config.Production.Entries.Select(row => row.DisplayName))
                .Concat(config.Transport.Tricks.Where(row => row.Id != 0).Select(row => row.DisplayName))
                .Append(config.Islands.DisplayName);
            foreach (var reference in names)
                Require(reference != null && !reference.IsEmpty && reference.GetEntry() != null,
                    "Unresolved configuration display name");
            foreach (var item in Items.All) Require(!string.IsNullOrEmpty(Loc.Item(item.Id)), item.Id.ToString());
            return keys;
        }

        static void CheckLayout(Dictionary<string, bool> text)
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
                string source = File.ReadAllText(script);
                Require(!Cyrillic.IsMatch(source), "Move player text into the catalog - " + script);
                foreach (Match match in TextKey.Matches(source))
                {
                    Require(text.TryGetValue(match.Groups[1].Value, out var smart) &&
                        smart == match.Value.StartsWith("Loc.Format", StringComparison.Ordinal),
                        script + " → " + match.Value);
                }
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
            {
                Require(!Cyrillic.IsMatch(child.name), "Object name - " + root.name + "/" + child.name);
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                    root.name + "/" + child.name);
            }
            foreach (var binding in root.GetComponentsInChildren<LocalizeStringEvent>(true))
            {
                var label = binding.GetComponent<TMPro.TMP_Text>();
                var update = binding.OnUpdateString;
                Require(label && binding.StringReference.GetEntry() != null &&
                    update.GetPersistentEventCount() == 1 && update.GetPersistentTarget(0) == label &&
                    update.GetPersistentMethodName(0) == "set_text" &&
                    update.GetPersistentListenerState(0) == UnityEngine.Events.UnityEventCallState.EditorAndRuntime,
                    root.name + "/" + binding.name + " localized text");
            }
            foreach (var view in root.GetComponentsInChildren<MechanicView>(true))
                foreach (var action in view.Actions)
                    Require(!Cyrillic.IsMatch(action.Name), "Inspector action - " + view.name + "/" + action.Name);
        }

        static void Require(bool valid, string subject)
        {
            if (!valid) throw new BuildFailedException("Vysota project check failed: " + subject);
        }
    }
}
