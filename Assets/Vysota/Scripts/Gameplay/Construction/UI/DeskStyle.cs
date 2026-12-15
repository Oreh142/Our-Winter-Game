using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    internal static class DeskStyle
    {
        internal static readonly Color Neutral=StationUI.C(0x2e4343),Alt=StationUI.C(0x253839),
            Chosen=StationUI.C(0x2d6660),Head=StationUI.C(0x39625d),Active=StationUI.C(0xb84a27),
            Muted=StationUI.C(0x2b3738),Danger=StationUI.C(0x933c2a);

        internal static void Caption(Button b,string text,Color background,bool enabled=true)
        {
            b.gameObject.SetActive(true);
            b.image.color=enabled?background:Muted;
            b.interactable=enabled;
            var label=b.GetComponentInChildren<TMP_Text>(true);
            label.text=text;
            label.color=enabled?StationUI.Paper:StationUI.Muted;
        }
        internal static string Wallet(WorldState w,Worker p)=>
            Loc.Format("FarmUI.Wallet",p.Pack[ItemId.Wood]+w.Trade.Stored(ItemId.Wood),
                p.Pack[ItemId.Iron]+w.Trade.Stored(ItemId.Iron),w.Money);
        internal static int Icon(BuildingKind kind)=>IslandPlan.Item(kind)==ItemId.None?8:Items.Get(IslandPlan.Item(kind)).Icon;
        internal static string Money(int value)=>value+Loc.Get("Units.Rubles");
        internal static string Date(float seconds)
        {
            int t=Mathf.Max(0,Mathf.CeilToInt(seconds));
            return (t/60)+":"+(t%60).ToString("00");
        }
        internal static string Clock(WorldState w)
        {
            if(w.Incursion>0)return Loc.Get("Orders.Blocked");
            string clock=Date(w.Dispatch>0?w.Dispatch:w.Trade.Dwell);
            return Loc.Format(w.Dispatch>0?"Freight.ReturnClock":"Freight.StopClock",clock);
        }
        internal static string Distance(Worker p,Vector3 point)=>
            Mathf.RoundToInt(Vector3.Distance(p.Pos,point))+Loc.Get("Map.Metres");
    }
}
