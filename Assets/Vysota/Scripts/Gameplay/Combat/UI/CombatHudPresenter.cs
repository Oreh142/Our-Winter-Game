using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class CombatHudPresenter
    {
        readonly StationUI owner;
        internal CombatHudPresenter(StationUI owner) => this.owner = owner;

        RectTransform stormTicks,stormHint;
        Text stormTitle,stormAction;
        Image stormTimer;

        internal void CreateStormHud()
        {
            stormTicks=((HUDView)owner.view).StormTicks;

            stormHint=((HUDView)owner.view).StormHint.rectTransform;
            stormTitle=((HUDView)owner.view).StormTitle;
            stormAction=((HUDView)owner.view).StormAction;
            stormTimer=((HUDView)owner.view).StormTimer;
        }

        internal void StormHud(Beast b)
        {
            bool giant=b.Kind==BeastKind.Leviathan;
            HudPresenter.Active(stormTicks,giant);
            if(!giant){owner.HudScreen.bossHealth.color=StationUI.Rust;return;}
            var s=b.Storm;
            int phase=s?.Phase??StormCombat.StormPhase(b);
            owner.HudScreen.bossName.text=$"ЛЕВИАФАН     ФАЗА {phase}/3     {b.Hp}";
            owner.HudScreen.bossHealth.color=phase==1?StationUI.Amber:phase==2?StationUI.C(0xff6899):StationUI.C(0xff563b);
            if(StormCombat.StormGuarded(b))
            {
                owner.HudScreen.bossName.text=$"ЛЕВИАФАН    {phase}/3    ЩИТ    {b.Hp}";
                owner.HudScreen.bossHealth.color=StationUI.Sky;
            }
            bool melee=b.Intent==Intent.Windup;
            bool volley=s!=null && s.Active;
            HudPresenter.Active(stormHint,melee||volley);
            if(!melee && !volley)return;
            stormTitle.color=stormTimer.color=owner.HudScreen.bossHealth.color;
            float fraction;
            if(melee)
            {
                bool dash=(b.Aim-b.Pos).sqrMagnitude>.1f;
                bool late=b.Hp*2<=b.MaxHp;
                var combat = GameRules.Current.Combat;
                var kind = combat.Enemy((int)b.Kind);
                fraction=b.Timer/(dash?(late?kind.Late:kind.Early).Windup:(late?combat.LateStompTime:combat.StompTime));
                stormTitle.text=dash?"РЫВОК":"ТОПОТ";
                stormAction.text=(dash?"Уйдите в сторону":"Выйдите из круга")+$"    {b.Timer:0.0} с";
            }
            else
            {
                int fired=StormCombat.StormFired(s), total=StormCombat.StormWaves(phase);
                float step=StormCombat.StormInterval(phase);
                float until=StormCombat.StormWarning(phase)+step*fired-s.Clock;
                fraction=fired==total?1:(until/(fired==0?StormCombat.StormWarning(phase):step));
                string title=phase==1?"КОЛЬЦО":phase==2?"СТЕНА":"ВИХРЬ";
                stormTitle.text=total==1?title:$"{title}   {Mathf.Min(fired+1,total)}/{total}";
                stormAction.text=fired==total?"Пройдите между ракетами":
                    (phase==1?"К зелёным ромбам":phase==2?"В просвет между рядами":"Следуйте за просветом")+$"    {until:0.0} с";
            }
            stormTimer.rectTransform.sizeDelta=new Vector2(Mathf.Clamp01(fraction)*424,3);
        }
    }
}
