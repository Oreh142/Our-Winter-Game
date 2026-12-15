using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class HUDView : StationScreen
    {
        public TMP_Text Day;
        public TMP_Text FreightClock, OfficeKeys, FieldHelp, FarmMarker, FarmTask;
        public TMP_Text Route;
        public TMP_Text Trick;
        public Image StuntFill;
        public RectTransform Vitals;
        public Image Life;
        public Image Jar;
        public TMP_Text Health;
        public TMP_Text Water;
        public RectTransform Manifest;
        public TMP_Text[] Counters;
        public Image[] Crops;
        public RectTransform BossPanel;
        public TMP_Text BossName;
        public Image BossHealth;
        public RectTransform StormTicks;
        public Image StormHint;
        public TMP_Text StormTitle;
        public TMP_Text StormAction;
        public Image StormTimer;
        public TMP_Text Alert;
        public RectTransform Crosshair;
        public TMP_Text PhotoKeys;
        public RectTransform Strip;
        public TMP_Text InventoryKey;
        public Sprite ActiveSlot, SlotBackground;
        public Image[] Slots;
        public TMP_Text[] Shortcuts;
        public TMP_Text[] Items;
        public Image[] Icons;
        public TMP_Text Selection;
        public Image SelectionPlate;
        public TMP_Text RideKey;
        public TMP_Text Overage;
        public RectTransform Flying;
        public TMP_Text FlightKeys;
        public TMP_Text FlightMeter;
        public Image Meters;
        public Image Pull;
        public Image Tension;
        public TMP_Text Focus;
        public Image Prompt;
        public TMP_Text Command;
        public TMP_Text Location;
        public TMP_Text[] Tags;
        public RectTransform Wipe;
        public TMP_Text Death;
    }
}
