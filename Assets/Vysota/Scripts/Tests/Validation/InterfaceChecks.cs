using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Vysota
{
    public static class InterfaceChecks
    {
        public static void Run()
        {
            string title = Loc.Get("Menu.New");
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vysota/UI/UIRoot.prefab").GetComponent<UIRootView>();
            Require(root.WorldSurface && root.DisplayCamera && root.GetComponent<Canvas>().worldCamera == root.DisplayCamera,"UIRoot → display");
            var input = root.GetComponentInChildren<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(true);
            Require(input && input.actionsAsset && input.point && input.leftClick && input.submit && input.cancel,"UIRoot → Input Actions");
            ProjectChecks.Run(root.gameObject, input.actionsAsset);
            var maps = input.actionsAsset.actionMaps;
            var contexts = Enum.GetNames(typeof(ControlContext));
            Require(maps.Count == contexts.Length, "Input Actions → three maps");
            foreach (string context in contexts)
                Require(input.actionsAsset.FindActionMap(context) != null, "Input Actions → " + context);
            Require(input.point.action.actionMap.name == nameof(ControlContext.UI) &&
                input.leftClick.action.actionMap == input.point.action.actionMap &&
                input.submit.action.actionMap == input.point.action.actionMap &&
                input.cancel.action.actionMap == input.point.action.actionMap, "UIRoot → UI map");
            var config=GameConfig.Active;
            Require(config && config.Theme && config.Audio && config.Camera,"GameConfig → client");
            var theme=config.Theme;
            Require(theme.Icons.Length >= 28 && System.Array.TrueForAll(theme.Icons,sprite=>sprite) &&
                    theme.Timber && theme.Enamel && theme.Copper && theme.Parchment && theme.Pocket,"UITheme");
            foreach(var item in Items.All)Require((uint)item.Icon<theme.Icons.Length,"Item icon "+item.Id);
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
                    if(screen is HUDView hud)
                        Require(hud.Slots.Length==Inventory.Hotbar && hud.Items.Length==Inventory.Hotbar &&
                            hud.Icons.Length==Inventory.Hotbar,"HUD → hotbar");
                    if(screen is RecipesView recipes)
                        Require(recipes.Cells.Length==Inventory.Size+1,"Recipes → storage, hotbar and drag");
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
                        Require(label.font && title.All(c => char.IsWhiteSpace(c) || label.font.HasCharacter(c)), path + " → " + label.name);
                }
                finally { PrefabUtility.UnloadPrefabContents(page); }
            }
            Require(expected.Count == 0, "UIRoot → " + string.Join(", ", expected));
            Debug.Log("Vysota UI references and Cyrillic font checks passed");
        }

        static void Require(bool valid, string path)
        {
            if (!valid) throw new BuildFailedException("Invalid UI reference - " + path);
        }
    }
}
