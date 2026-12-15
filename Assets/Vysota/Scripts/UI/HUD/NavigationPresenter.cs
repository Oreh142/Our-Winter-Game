using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class NavigationPresenter
    {
        readonly StationUI owner;
        internal NavigationPresenter(StationUI owner) => this.owner = owner;

        static readonly string[] tradeKeys={"Skill.Farming","Skill.Fishing","Skill.Freight","Skill.Stunts","Skill.Harvest"};
        static readonly string[] gainKeys={"Skill.Growth","Skill.Reeling","Skill.Pay","Skill.Points","Skill.Refund"};
        static float SkillBonus(int branch)
        {
            var r = GameRules.Current;
            return branch switch {0=>r.Cultivation.FieldMasteryBonus,1=>r.Progression.ReelBonus,
                2=>r.Progression.MaxSkill/(float)r.Progression.FreightDenominator,3=>r.Progression.TrickBonus,_=>r.Progression.RegrowthBonus};
        }

        static string TierDescription(int branch)
        {
            var r = GameRules.Current.Progression;
            return branch switch {0=>Loc.Format("Skill.Sprinkler", r.MasteryReach),1=>Loc.Format("Skill.Bite", r.BiteMastery),
                2=>Loc.Format("Skill.Beacon", r.MasteryReach),3=>Loc.Format("Skill.Combo", r.ComboMastery),_=>Loc.Get("Skill.ExtraResource")};
        }
        readonly Text[] perks=new Text[5],pathLabels=new Text[5],pathNumbers=new Text[5],pathTasks=new Text[5];
        readonly Image[] rungs=new Image[5],taskFill=new Image[5];
        readonly Button[] upgrades=new Button[5];
        Text registry,rank,schoolPoints,xp,route,points,trick,atlasHome,seasonNote;
        static readonly string[] premiumKeys={"Skill.OrderBonus","Skill.RyeBonus","Skill.BeetBonus","Skill.MoonBonus"};
        RectTransform chartCursor;
        Image xpFill,stuntFill;
        int ledgerLevel=-1;
        float ledgerAt;

        internal void NavigationHud(){
            route=((HUDView)owner.view).Route;
            trick=((HUDView)owner.view).Trick;
            stuntFill=((HUDView)owner.view).StuntFill;
        }
        internal void UpdateNavigation(WorldState w,Worker p){
            bool stunt=p.Tractor&&w.Tractor.Combo>0;
            HudPresenter.Active(trick,stunt);HudPresenter.Active(stuntFill,stunt);
            if(stunt){
                var t=w.Tractor;
                trick.text=t.Trick+"     "+t.Combo+"   ×"+t.Multiplier;
                stuntFill.rectTransform.sizeDelta=new Vector2(248*t.ComboTime/Progression.TrickTime(w),4);
            }
            bool show=p.RailSeat==0&&p.Seat==0&&!RescueLines.Guided(p)&&owner.game.Destination>=0&&!TrainIncursions.Incoming(w)&&w.Incursion<=0;
            HudPresenter.Active(route,show);
            if(!show)return;
            var diff=w.Layout.Bays[0].Pos-p.Pos;
            float yaw=DeltaAngle(owner.game.View.transform.eulerAngles.y,Atan2(diff.x,diff.z)*Rad2Deg);
            float distance=new Vector2(diff.x,diff.z).magnitude;
            string dir=Abs(yaw)<10?Loc.Get("Map.Forward"):yaw<0?Loc.Get("Map.Left"):Loc.Get("Map.Right");
            route.text=IslandPlots.Home+"    "+RoundToInt(distance)+Loc.Get("Map.Metres")+(distance<=4?Loc.Get("Map.Arrived"):dir);
        }

        public void ToggleAtlas(bool progress){
            if(owner.page==(progress?StationUI.Page.Ledger:StationUI.Page.Atlas)){owner.game.Resume();return;}
            if(progress)Ledger();else Atlas();
        }

        internal void Atlas(){
            owner.Sheet(StationUI.Page.Atlas,Loc.Get("Map.Title"));
            var atlas=(AtlasView)owner.view;
            registry=atlas.Registry;
            owner.BindButton(atlas.Ledger,Loc.Get("Ledger.Title"),Ledger);
            owner.BindButton(atlas.Destination,IslandPlots.Home,()=>owner.game.Navigate(0));
            atlas.Marker.color=owner.game.Destination==0?StationUI.Paper:StationUI.Sky;
            chartCursor=atlas.ChartCursor.rectTransform;
            atlasHome=atlas.AtlasHome;
            seasonNote=atlas.SeasonNote;
            ledgerAt=0;LedgerTick(owner.game.Play.World,owner.game.Play.Me);
        }
        internal void Ledger(){
            owner.Sheet(StationUI.Page.Ledger,Loc.Get("Ledger.Title"));
            owner.BindButton(((LedgerView)owner.view).Atlas,Loc.Get("Map.Title"),Atlas);
            rank=((LedgerView)owner.view).Rank;
            xp=((LedgerView)owner.view).Xp;
            schoolPoints=((LedgerView)owner.view).SchoolPoints;
            xpFill=((LedgerView)owner.view).XpFill;

            for(int i=0;i<5;i++){
                int branch=i;

                StationUI.BindText(((LedgerView)owner.view).Trades[i],Loc.Get(tradeKeys[i]));
                pathNumbers[i]=((LedgerView)owner.view).PathNumbers[i];
                pathLabels[i]=((LedgerView)owner.view).PathLabels[i];
                perks[i]=((LedgerView)owner.view).Perks[i];
                rungs[i]=((LedgerView)owner.view).Rungs[i];
                pathTasks[i]=((LedgerView)owner.view).PathTasks[i];
                taskFill[i]=((LedgerView)owner.view).TaskFill[i];
                upgrades[i]=owner.BindButton(((LedgerView)owner.view).Upgrades[i],Loc.Get("Ledger.Upgrade"),()=>{
                        bool ten=owner.game.Inputs?.Held(Control.Sprint)==true;
                        owner.game.Play.Rpc.Study(branch, (byte)(ten?10:1));ledgerAt=0;
                    });
            }
            points=((LedgerView)owner.view).Points;

            ledgerAt=0;ledgerLevel=-1;LedgerTick(owner.game.Play.World,owner.game.Play.Me);
        }
        public void LedgerTick(WorldState w,Worker p){
            if(owner.page!=StationUI.Page.Ledger&&owner.page!=StationUI.Page.Atlas)return;
            if(Time.unscaledTime<ledgerAt&&w.Career.Level==ledgerLevel)return;
            ledgerAt=Time.unscaledTime+.18f;
            ledgerLevel=w.Career.Level;
            if(owner.page==StationUI.Page.Atlas){
                seasonNote.text=Loc.Format("Map.Season", WorldSeasons.SeasonName(w), WorldSeasons.SeasonDay(w), WorldSeasons.DaysPerSeason, Loc.Get(premiumKeys[WorldSeasons.SeasonIndex(w)]));
                registry.text=Loc.Get("Map.Funds")+w.Money+Loc.Get("Map.Number")+w.Seed;
                chartCursor.anchoredPosition=new Vector2(Clamp(254+p.Pos.x*2.07f,0,508),Clamp(-220+p.Pos.z*2.01f,-452,0));
                atlasHome.text=owner.game.Destination<0?Loc.Get("Map.HomeHint"):Loc.Get("Map.HeadingHome");
            }else{
                var c=w.Career;
                int level=c.Level,free=Progression.Points(c),baseXP=Progression.RankCost(level);
                int need=Progression.RankCost(level+1)-baseXP;
                rank.text=Loc.Get("Ledger.Level")+level+"    "+Progression.RankTitle(level);
                schoolPoints.text=Loc.Get("Ledger.Points")+free;
                xp.text=level==Progression.MaxRank?Loc.Get("Ledger.Max"):Loc.Format("Ledger.Xp", c.XP-baseXP, need, c.XP);
                xpFill.rectTransform.sizeDelta=new Vector2(level==Progression.MaxRank?990:990f*(c.XP-baseXP)/need,10);
                for(int i=0;i<5;i++){
                    int grade=c.Skills[i],quota=Progression.Objective(w,i);
                    pathNumbers[i].text=$"{grade}{Loc.Get("Simple.Of")}{Progression.MaxSkill}";
                    pathLabels[i].text=Loc.Get(gainKeys[i])+"   +"+(100f*SkillBonus(i)*grade/(float)Progression.MaxSkill).ToString("0.##")+"%";
                    int tier=Progression.Tier(grade);
                    var rules = GameRules.Current.Progression;
                    int next=tier switch{0=>rules.SkillOne,1=>rules.SkillTwo,2=>rules.SkillThree,_=>rules.SkillFour};
                    string bonus=tier==4?Loc.Get("Ledger.Mastery"):Loc.Format("Ledger.Next", next, TierDescription(i));
                    if(i==4&&tier<4)bonus+="    "+Loc.Format("Simple.Skips",5-tier);
                    perks[i].text=bonus;
                    rungs[i].rectTransform.sizeDelta=new Vector2(276f*grade/Progression.MaxSkill,4);
                    pathTasks[i].text=$"№{c.Completed[i]+1}    {c.Orders[i]}{Loc.Get("Simple.Of")}{quota}";
                    taskFill[i].rectTransform.sizeDelta=new Vector2(210f*c.Orders[i]/quota,5);
                    HudPresenter.EnableRecipe(upgrades[i],free>0&&grade<Progression.MaxSkill);
                }
                points.text=Loc.Get("Ledger.Assignments")+c.Contracts+ "     " +
                    (level<Progression.MaxRank?Loc.Get("Ledger.NextRank")+(level/50+1)*50+"     "+Progression.RankTitle((level/50+1)*50):Loc.Get("Ledger.AllRanks"));
            }
        }
    }
}
