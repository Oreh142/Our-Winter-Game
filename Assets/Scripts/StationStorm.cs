using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed partial class StationUI
    {
        RectTransform stormTicks,stormHint;
        Text stormTitle,stormAction;
        Image stormTimer;

        void CreateStormHud()
        {
            stormTicks=Fill(bossPanel,"Фазы");
            Box(stormTicks,96,31,3,8,Ink);
            Box(stormTicks,191,31,3,8,Ink);
            stormHint=Box(stormTicks,0,70,424,31,C(0x151524,.91f),TC).rectTransform;
            stormTitle=Label(stormHint,"",10,0,130,28,15,Amber,true);
            stormAction=Label(stormHint,"",139,0,274,28,15,Paper,true,TextAnchor.MiddleRight);
            stormTimer=Box(stormHint,0,28,424,3,Amber);
        }

        void StormHud(Beast b)
        {
            bool giant=b.Kind==BeastKind.Leviathan;
            Active(stormTicks,giant);
            if(!giant){bossHealth.color=Rust;return;}
            var s=b.Storm;
            int phase=s?.Phase??Farm.StormPhase(b);
            bossName.text=$"ЛЕВИАФАН     ФАЗА {phase}/3     {b.Hp}";
            bossHealth.color=phase==1?Amber:phase==2?C(0xff6899):C(0xff563b);
            if(Farm.StormGuarded(b))
            {
                bossName.text=$"ЛЕВИАФАН    {phase}/3    ЩИТ    {b.Hp}";
                bossHealth.color=Sky;
            }
            bool melee=b.Intent==Intent.Windup;
            bool volley=s!=null && s.Active;
            Active(stormHint,melee||volley);
            if(!melee && !volley)return;
            stormTitle.color=stormTimer.color=bossHealth.color;
            float fraction;
            if(melee)
            {
                bool dash=(b.Aim-b.Pos).sqrMagnitude>.1f;
                bool late=b.Hp*2<=b.MaxHp;
                fraction=b.Timer/(dash?(late?1.1f:1.4f):(late?1.7f:1.95f));
                stormTitle.text=dash?"РЫВОК":"ТОПОТ";
                stormAction.text=(dash?"Уйдите в сторону":"Выйдите из круга")+$"    {b.Timer:0.0} с";
            }
            else
            {
                int fired=Farm.StormFired(s), total=Farm.StormWaves(phase);
                float step=Farm.StormInterval(phase);
                float until=Farm.StormWarning(phase)+step*fired-s.Clock;
                fraction=fired==total?1:(until/(fired==0?Farm.StormWarning(phase):step));
                string title=phase==1?"КОЛЬЦО":phase==2?"СТЕНА":"ВИХРЬ";
                stormTitle.text=total==1?title:$"{title}   {Mathf.Min(fired+1,total)}/{total}";
                stormAction.text=fired==total?"Пройдите между ракетами":
                    (phase==1?"К зелёным ромбам":phase==2?"В просвет между рядами":"Следуйте за просветом")+$"    {until:0.0} с";
            }
            stormTimer.rectTransform.sizeDelta=new Vector2(Mathf.Clamp01(fraction)*424,3);
        }
    }
}
