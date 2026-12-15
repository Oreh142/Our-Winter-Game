using System;
using UnityEngine;

namespace Vysota
{
    public static class Progression
    {
        public static int MaxRank => GameRules.Current.Progression.MaxRank;
        public static int MaxSkill => GameRules.Current.Progression.MaxSkill;
        static readonly string[] BadgeKeys={"Rank.Settlers","Rank.Couplers","Rank.Growers","Rank.Cooperative","Rank.Foremen","Rank.Masters",
            "Rank.SkyMechanics","Rank.GroveKeepers","Rank.Aeronauts","Rank.CloudExperts","Rank.FirstShift","Rank.Railway",
            "Rank.SkyGarden","Rank.DistantStation","Rank.NightMail","Rank.LightCatchers","Rank.Horizon","Rank.Directors",
            "Rank.Archipelago","Rank.FieldStar","Rank.Legend"};
        public static string RankTitle(int level)=>Loc.Get(BadgeKeys[Mathf.Clamp(level/50,0,20)]);
        // Cumulative cost, 123 XP for the first promotion and 3.6M at the summit.
        public static int RankCost(int level)=>(int)((long)GameRules.Current.Progression.RankBase*level+(long)GameRules.Current.Progression.RankCurve*level*level/100L);
        public static int Points(Career c){
            int n=c.Level;
            foreach(int grade in c.Skills)n-=grade;
            return n;
        }
        public static float Mastery(WorldState w,Discipline d)=>w.Career.Skills[(int)d]/(float)MaxSkill;
        public static int Tier(int g)=>g>=GameRules.Current.Progression.SkillFour?4:g>=GameRules.Current.Progression.SkillThree?3:g>=GameRules.Current.Progression.SkillTwo?2:g>=GameRules.Current.Progression.SkillOne?1:0;
        public static int Tier(WorldState w,Discipline d)=>Tier(w.Career.Skills[(int)d]);
        public static float Irrigation(WorldState w)=>Farm.SprayRadius+GameRules.Current.Progression.MasteryReach*(Tier(w,Discipline.Field)+w.Workshop.Rank);
        public static float BeaconRange(WorldState w)=>Farm.BeaconRadius+GameRules.Current.Progression.MasteryReach*(Tier(w,Discipline.Freight)+w.Workshop.Rank);
        public static float TrickTime(WorldState w)=>TractorActions.ComboWindow+GameRules.Current.Progression.ComboMastery*Tier(w,Discipline.Stunts);
        public static float BiteDelay(WorldState w,int fish)=>GameRules.Current.Progression.BiteDelay+fish%4*GameRules.Current.Progression.BiteVariation-GameRules.Current.Progression.BiteMastery*Tier(w,Discipline.Fishing);
        public static int Yield(WorldState w,bool wood){
            int tier=Tier(w,Discipline.Works);
            int batch=1+w.Career.Ledgers[(int)Discipline.Works]/3;
            return (wood?GameRules.Current.Progression.WoodYield:GameRules.Current.Progression.ScrapYield)+(tier>0&&batch%(6-tier)==0?1:0);
        }
        // Each grade is worth 1/400 of the base payment. Carry fractions over to
        // the next dispatch, so even a first upgrade is never rounded away.
        public static int FreightPay(WorldState w,int price,bool act){
            int credit=w.Career.FreightCredit+price*w.Career.Skills[(int)Discipline.Freight];
            if(act)w.Career.FreightCredit=credit%GameRules.Current.Progression.FreightDenominator;
            return price+credit/GameRules.Current.Progression.FreightDenominator;
        }
        public static float TractorBoost(WorldState w)=>1+GameRules.Current.Progression.TrickBonus*Mastery(w,Discipline.Stunts);
        public static int Objective(WorldState w,int branch){
            var c=w.Career;
            uint hash=unchecked((uint)(w.Seed*101+branch*433+c.Completed[branch]*17337));
            hash=(hash^(hash>>15))*0xed5ad4bbu;
            return GameRules.Current.Progression.BaseQuota+(int)(hash%5)*GameRules.Current.Progression.QuotaIncrement+Math.Min(GameRules.Current.Progression.QuotaTierLimit,c.Completed[branch]/4)*GameRules.Current.Progression.QuotaIncrement;
        }
        // One rolling commission per trade. No clock or login XP. The next quota
        // depends only on completed work, so it cannot move while being filled.
        public static void Earn(WorldState w,Discipline d,int amount,Worker earner=null){
            if(amount<=0)return;
            var c=w.Career;
            int i=(int)d;
            amount=Math.Min(amount,GameRules.Current.Progression.MaxAward);
            c.Ledgers[i]+=amount;
            c.Orders[i]+=amount;
            for(int cost=Objective(w,i);c.Orders[i]>=cost;cost=Objective(w,i)){
                c.Orders[i]-=cost;c.Completed[i]++;c.Contracts++;
                amount+=cost/4;
                if(c.Completed[i]%GameRules.Current.Progression.RewardCadence==0)
                {
                    w.Money+=GameRules.Current.Progression.CrateCash+c.Level/50;
                    earner?.Pack.TryAdd(ItemId.Fertilizer,GameRules.Current.Progression.CrateFertilizer);
                }
            }
            c.XP=Math.Min(RankCost(MaxRank),c.XP+amount);
            while(c.Level<MaxRank&&c.XP>=RankCost(c.Level+1))c.Level++;
        }
        internal static string Study(WorldState w,int branch,int count,bool act,out bool ok){
            ok=false;
            if(branch<0||branch>=5)return Loc.Get("Skills.Select");
            var c=w.Career;
            if(c.Skills[branch]>=MaxSkill)return Loc.Get("Skills.Completed");
            if(Points(c)<1)return Loc.Get("Skills.LevelRequired");
            ok=true;
            if(!act)return Loc.Get("Skills.Invest");
            int old=Tier(c.Skills[branch]);
            c.Skills[branch]+=Math.Min(count==10?10:1,Math.Min(Points(c),MaxSkill-c.Skills[branch]));
            if(Tier(c.Skills[branch])>old)return Loc.Get("Skills.Mastery")+c.Skills[branch]+Loc.Get("Simple.Of")+MaxSkill;
            return Loc.Get("Skills.Upgraded")+c.Skills[branch]+Loc.Get("Simple.Of")+MaxSkill;
        }

        [ServerRpc(Access = Access.Free)]
        internal static RpcResult Study(RpcContext ctx, int branch, byte count)
        {
            string message = Study(ctx.World, branch, count, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
