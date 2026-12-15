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

        void VacuumHud(Beast b)
        {
            int phase=VacuumCombat.Phase(b);
            bool open=VacuumCombat.Overheated(b);
            var hud=owner.HudScreen;
            bool guarded=VacuumCombat.Guarded(b);
            hud.bossName.text=guarded?Loc.Format("Combat.VacuumGuard",phase,b.Hp):
                Loc.Format("Combat.VacuumPhase",phase,b.Hp);
            Color tint=open?StationUI.C(0x71f5cf):phase==1?StationUI.Sky:phase==2?StationUI.Amber:StationUI.C(0xff7650);
            hud.bossHealth.color=guarded?StationUI.Sky:tint;
            HudPresenter.Active(stormHint,open||b.Intent==Intent.Windup);
            if(!open&&b.Intent!=Intent.Windup)return;
            stormTitle.color=stormTimer.color=tint;
            stormTitle.text=open?Loc.Get("Combat.Cooling"):phase==1?Loc.Get("Combat.Suction"):
                phase==2?Loc.Get("Combat.Blast"):Loc.Get("Combat.Cyclone");
            float warning=VacuumCombat.Warning(b);
            float seconds=open||warning<=0?b.Timer:warning;
            var pattern=VacuumCombat.Pattern(b);
            float window=open?pattern.Recovery:warning>0?pattern.Windup:VacuumCombat.Duration(b);
            stormAction.text=VacuumCombat.Hint(b)+Loc.Format("Combat.Timer",seconds);
            stormTimer.rectTransform.sizeDelta=new Vector2(Mathf.Clamp01(seconds/window)*424,3);
        }

        internal void StormHud(Beast b)
        {
            bool giant=b.Kind==BeastKind.Leviathan;
            bool vacuum=b.Kind==BeastKind.Vacuum;
            HudPresenter.Active(stormTicks,giant||vacuum);
            if(vacuum){VacuumHud(b);return;}
            if(!giant){HudPresenter.Active(stormHint,false);owner.HudScreen.bossHealth.color=StationUI.Rust;return;}
            var s=b.Storm;
            int phase=s?.Phase??StormCombat.StormPhase(b);
            owner.HudScreen.bossName.text=Loc.Format("Combat.Phase", phase, b.Hp);
            owner.HudScreen.bossHealth.color=phase==1?StationUI.Amber:phase==2?StationUI.C(0xff6899):StationUI.C(0xff563b);
            if(StormCombat.StormGuarded(b))
            {
                owner.HudScreen.bossName.text=Loc.Format("Combat.PhaseShield", phase, b.Hp);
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
                stormTitle.text=dash?Loc.Get("Combat.Dash"):Loc.Get("Combat.Stomp");
                stormAction.text=(dash?Loc.Get("Combat.StepAside"):Loc.Get("Combat.LeaveCircle"))+Loc.Format("Combat.Timer", b.Timer);
            }
            else
            {
                int fired=StormCombat.StormFired(s), total=StormCombat.StormWaves(phase);
                float step=StormCombat.StormInterval(phase);
                float until=StormCombat.StormWarning(phase)+step*fired-s.Clock;
                fraction=fired==total?1:(until/(fired==0?StormCombat.StormWarning(phase):step));
                string title=phase==1?Loc.Get("Combat.Ring"):phase==2?Loc.Get("Combat.Wall"):Loc.Get("Combat.Vortex");
                stormTitle.text=total==1?title:$"{title}   {Mathf.Min(fired+1,total)}{Loc.Get("Simple.Of")}{total}";
                stormAction.text=fired==total?Loc.Get("Combat.BetweenRockets"):
                    (phase==1?Loc.Get("Combat.GreenDiamonds"):phase==2?Loc.Get("Combat.BetweenRows"):Loc.Get("Combat.FollowGap"))+Loc.Format("Combat.Timer", until);
            }
            stormTimer.rectTransform.sizeDelta=new Vector2(Mathf.Clamp01(fraction)*424,3);
        }
    }
}
