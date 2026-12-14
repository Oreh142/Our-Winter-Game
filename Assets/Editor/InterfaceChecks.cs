using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Vysota
{
    internal static class InterfaceChecks
    {
        public static void Run()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/UIRoot.prefab").GetComponent<UIRootView>();
            Require(root.WorldSurface && root.DisplayCamera && root.GetComponent<Canvas>().worldCamera == root.DisplayCamera,"UIRoot → display");
            var input = root.GetComponentInChildren<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(true);
            Require(input && input.actionsAsset && input.point && input.leftClick && input.submit && input.cancel,"UIRoot → Input Actions");
            var config=GameConfig.Active;
            Require(config && config.Theme && config.Audio && config.Camera,"GameConfig → client");
            var theme=config.Theme;
            Require(theme.Icons.Length == 25 && System.Array.TrueForAll(theme.Icons,sprite=>sprite) &&
                    theme.Timber && theme.Enamel && theme.Copper && theme.Parchment && theme.Pocket,"UITheme");
            var screens = new SerializedObject(root).FindProperty("screens");
            var expected = new HashSet<string>("Title Link Connect Reset Options Help Pause HUD Recipes Workshop Atlas Ledger Garage Tuning Hatchery Well Toast".Split(' '));
            for (int i = 0; i < screens.arraySize; i++)
            {
                var entry = screens.GetArrayElementAtIndex(i);
                string id = entry.FindPropertyRelative("Id").stringValue;
                var prefab = entry.FindPropertyRelative("Prefab").objectReferenceValue as GameObject;
                Require(expected.Remove(id) && prefab, "UIRoot → " + id);
                string path = AssetDatabase.GetAssetPath(prefab);
                var page = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var screen = page.GetComponent<StationScreen>();
                    Require(screen && screen.GetType().Name == id + "View", path);
                    foreach (var field in screen.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    {
                        var value = field.GetValue(screen);
                        if (typeof(Object).IsAssignableFrom(field.FieldType)) Require((Object)value, path + " → " + field.Name);
                        if (value is Array list)
                            foreach (var item in list) Require(item is Object obj && obj, path + " → " + field.Name);
                    }
                    if (id != "Title" && id != "HUD" && id != "Toast" && id != "Well")
                        Require(screen.Panel && screen.Heading && screen.Close, path + " → window");
                    foreach (var label in page.GetComponentsInChildren<TMP_Text>(true))
                        Require(label.font && label.font.HasCharacter('Я'), path + " → " + label.name);
                }
                finally { PrefabUtility.UnloadPrefabContents(page); }
            }
            Require(expected.Count == 0, "UIRoot → " + string.Join(", ", expected));
            Debug.Log("Vysota UI references and Cyrillic font checks passed");
        }

        static void Require(bool valid, string path)
        {
            if (!valid) throw new BuildFailedException("Некорректная ссылка интерфейса " + path);
        }
    }
}
