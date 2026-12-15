using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Vysota.Net;

namespace Vysota
{
    internal static class MenuChecks
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Menus: " + message);
        }

        public static void Run()
        {
            const string menus = "Assets/Vysota/UI/Menus/";
            Check(FarmSave.SlotPath(1) == FarmSave.PathName && Path.GetFileName(FarmSave.PathName) == "sovhoz.vys", "legacy slot");
            var paths = Enumerable.Range(1, FarmSave.SlotCount).Select(i => FarmSave.SlotPath(i)).ToArray();
            Check(paths.Distinct().Count() == 3 && !paths.Any(path => paths.Contains(path + ".bak")), "separate farms");
            foreach (var (name, count) in new[] { ("Title", 4), ("Play", 3), ("Slots", FarmSave.SlotCount), ("Credits", 2) })
            {
                var root = PrefabUtility.LoadPrefabContents(menus + name + ".prefab");
                try
                {
                    var deck = root.GetComponent<DeckView>();
                    deck.Arrange();
                    var cards = deck.Cards;
                    Check(cards.Length == count && root.GetComponentsInChildren<PolaroidButton>().Length == count, name);
                    Check(cards.Select(c => c.Photo.texture).Distinct().Count() == count, name + " photos");
                    Check(deck.GetComponent<CanvasGroup>() && deck.InitialSelection, name + " focus");
                    if (deck is TitleView title) Check(title.InitialSelection == title.Play.Click, "primary");
                    else Check(deck.Close && deck.Heading && deck.Close.navigation.selectOnUp, name + " back");
                    if (deck is SlotsView slots)
                        Check(slots.Delete.Length == count && slots.Delete.Select((b,i) => b && b.GetComponent<Image>().raycastTarget &&
                            b.transform.parent == cards[i].transform && !b.gameObject.activeSelf).All(ok => ok), "slot pins");
                    for (int i = 0; i < cards.Length; i++)
                    {
                        var card = cards[i];
                        Check(card.Photo && card.Photo.texture && card.Caption && card.Shade.sprite, "print");
                        Check(card.Click.targetGraphic.raycastTarget &&
                            !card.Face.GetComponentsInChildren<Graphic>().Any(g => g.raycastTarget), "stationary pointer target");
                        Check(card.Click.navigation.selectOnRight == cards[(i+1)%count].Click &&
                            card.Click.navigation.selectOnLeft == cards[(i+count-1)%count].Click, "focus order");
                        var rect = (RectTransform)card.transform;
                        Check((Mathf.Abs(card.Position.x) + rect.rect.width/2) * rect.parent.localScale.x <= 640, "outside canvas");
                        if (i > 0) Check(card.Position.x - cards[i-1].Position.x >= rect.rect.width, "overlapping targets");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            foreach (string id in new[] { "Room", "Link", "Connect", "Options", "Reset", "Pause" })
            {
                var screen = AssetDatabase.LoadAssetAtPath<GameObject>(menus + id + ".prefab").GetComponent<StationScreen>();
                Check(screen.GetComponent<CanvasGroup>() && screen.InitialSelection, id + " focus");
                if (screen is ResetView confirm) Check(confirm.InitialSelection == confirm.Cancel && confirm.Warning, "safe confirmation");
                if (screen is LinkView link) Check(link.AddressFrame.GetComponent<TMPro.TMP_InputField>(), "address");
                if (screen is PauseView pause) Check(pause.InitialSelection == pause.Resume, "resume");
            }
        }
    }
}
