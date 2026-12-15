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
            string title = Loc.Get("Menu.Play");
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
            var vehicle=input.actionsAsset.FindActionMap(nameof(ControlContext.Vehicle));
            var emotes=input.actionsAsset.FindActionMap(nameof(ControlContext.Character)).FindAction(nameof(Control.Emotes),true);
            Require(emotes.bindings.Any(b=>b.path=="<Keyboard>/g")&&emotes.bindings.Any(b=>b.path=="<Gamepad>/buttonEast")
                &&vehicle.FindAction(nameof(Control.Emotes))==null,"Emotes on foot only");
            var change=vehicle.FindAction(nameof(Control.ChangeView),true);
            Require(change.bindings.Any(b=>b.path=="<Keyboard>/v")&&change.bindings.Any(b=>b.path=="<Gamepad>/rightStickPress"),
                "Driver camera bindings");
            foreach(var map in maps.Where(m=>m==vehicle||m.name==nameof(ControlContext.Character)))
                Require(map.FindAction(nameof(Control.Unload),true).bindings.Any(b=>b.path=="<Keyboard>/u")&&
                    map.bindings.All(b=>b.path!="<Keyboard>/v"||b.action==nameof(Control.ChangeView)),"Unload without changing the view");
            Require(input.point.action.actionMap.name == nameof(ControlContext.UI) &&
                input.leftClick.action.actionMap == input.point.action.actionMap &&
                input.submit.action.actionMap == input.point.action.actionMap &&
                input.cancel.action.actionMap == input.point.action.actionMap, "UIRoot → UI map");
            var config=GameConfig.Active;
            Require(config && config.Audio && config.Camera,"GameConfig → client");
            Require(config.ItemIcons.Length >= 62 && System.Array.TrueForAll(config.ItemIcons,sprite=>sprite),
                    "GameConfig → ItemIcons");
            foreach(var item in Items.All)Require((uint)item.Icon<config.ItemIcons.Length,"Item icon "+item.Id);
            var screens = new SerializedObject(root).FindProperty("screens");
            var expected = new HashSet<string>("Title Play Slots Room Credits Link Connect Reset Options Pause HUD Recipes Workshop Atlas Ledger Garage Tuning Hatchery Well Toast Office".Split(' '));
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
                            hud.Icons.Length==Inventory.Hotbar && hud.Shortcuts.Length==Inventory.Hotbar,"HUD → hotbar");
                    if(screen is OfficeView office)
                    {
                        foreach(OfficeBody body in new[]{office.Desk,office.Bay})
                            Require(body.Panel&&body.Tip&&body.Rows.Length==7&&body.Tasks.Length==4&&
                                body.Names.Length==7&&body.Metrics.Length==7&&body.Stamps.Length==7&&body.Selection.Length==7,
                                "Office lists");
                        var b=office.Bay;
                        Require(b.Photo&&b.Detail&&b.Mode&&b.Heading&&b.Upgrades&&b.Compare&&b.Rotate&&b.Left&&b.Right,"Tractor showroom");
                    }
                    if(screen is RecipesView recipes)
                        Require(recipes.Cells.Length==Inventory.Size+1&&recipes.Shortcuts.Length==Inventory.Hotbar,"Recipes → storage, hotbar and drag");
                    foreach (var field in screen.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    {
                        var value = field.GetValue(screen);
                        if (typeof(Object).IsAssignableFrom(field.FieldType)) Require((Object)value, path + " → " + field.Name);
                        if (value is Array list)
                            foreach (var item in list) Require(item is Object obj && obj, path + " → " + field.Name);
                    }
                    if (screen is not DeckView && id != "HUD" && id != "Toast" && id != "Well")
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
