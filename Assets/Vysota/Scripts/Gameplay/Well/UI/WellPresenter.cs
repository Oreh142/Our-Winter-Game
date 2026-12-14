using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class WellPresenter
    {
        readonly StationUI owner;
        internal WellPresenter(StationUI owner) => this.owner = owner;

        RectTransform cistern,knob;
        Image travel;
        Text wellDirection,wellAmount;
        public void HideWell(){StationUI.Remove(ref cistern);}
        public void TurnWell(Worker p,Vector2 grip,bool held){
            if(!cistern){
                cistern=owner.Open("Well");

                wellDirection=((WellView)owner.view).WellDirection;
                wellAmount=((WellView)owner.view).WellAmount;

                travel=((WellView)owner.view).Travel;

                knob=((WellView)owner.view).Knob;
            }
            bool up=p.FullBucket;
            float f=p.Depth/WellWinch.WellTurns;
            string key=owner.game.Inputs.UsingGamepad?(up?Loc.Get("Well.StickLeft"):Loc.Get("Well.StickRight")):(up?"A":"D");
            wellDirection.text=key+(up?Loc.Get("Well.Raise"):Loc.Get("Well.Lower"));
            wellDirection.color=travel.color=up?StationUI.Sky:StationUI.Amber;
            travel.rectTransform.sizeDelta=new Vector2(560*(up?1-f:f),10);
            wellAmount.text=(up?Loc.Get("Well.Filled"):Loc.Get("Well.Empty"))+"  "+RoundToInt((up?1-f:f)*100)+"%";
            knob.anchoredPosition=Vector2.Scale(grip/new Vector2(Screen.width,Screen.height)-Vector2.one*.5f,owner.Canvas.rect.size);
            knob.localScale=Vector3.one*(held?.73f:1+.07f*Sin(Time.unscaledTime*5));
        }
    }
}
