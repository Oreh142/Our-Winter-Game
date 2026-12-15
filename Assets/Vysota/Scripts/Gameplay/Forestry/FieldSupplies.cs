using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class FieldSupplies
    {
        static CultivationRules Rules=>GameRules.Current.Cultivation;
        public static bool Resource(Site s)=>s.Kind is SiteKind.Stump or SiteKind.Scrap;

        static bool Spaced(WorldState w,Vector3 point)
        {
            if(CapyVisits.Visiting(w)&&Farm.Near(point,w.CapySpot,2))return false;
            foreach(var s in w.Sites)
                if(Resource(s)&&Farm.Near(point,s.Pos,Rules.SupplySpacing))return false;
            return true;
        }

        // An odd stride visits each of the 32 x 32 meadow patches exactly once.
        // Keep the first pair within walking distance when the inner meadow allows it.
        static bool Place(WorldState w,SiteKind kind,int serial,Vector3 previous,bool local)
        {
            uint hash=Meadow.Hash(w.Seed,unchecked(serial*37+(int)kind));
            int stride=(int)(hash>>16)|1;
            for(int pass=local?0:1;pass<2;pass++)
                for(int n=0;n<Meadow.Count;n++)
                {
                    int i=((int)(hash&65535)+n*stride)%Meadow.Count;
                    var point=WorldQuery.Snap(Meadow.Point(w.Seed,i));
                    if(pass==0&&!Farm.Near(point,Farm.Spawn,19))continue;
                    if(Farm.Near(point,Farm.Spawn,Rules.SupplySpacing)||Farm.Near(point,previous,Rules.SupplySpacing))continue;
                    if(!Meadow.ClearGround(w,point,Meadow.Spread)||Meadow.HasTallCover(w,point)||!Spaced(w,point)||!Farm.CanPlace(w,point))continue;
                    Farm.Add(w,kind,point);
                    return true;
                }
            return false;
        }

        internal static void Seed(WorldState w)
        {
            void Start(SiteKind kind,int n)
            {
                if(!Place(w,kind,n,Farm.Spawn,n==0))
                    w.SupplyReturns.Add(new Site {Id=++w.NextId,Kind=kind,Pos=Farm.Spawn,Cooldown=IslandPlan.Rules.BloomSeconds});
            }
            for(int n=0;n<Max(Rules.StumpCount,Rules.ScrapCount);n++)
            {
                if(n<Rules.StumpCount)Start(SiteKind.Stump,n);
                if(n<Rules.ScrapCount)Start(SiteKind.Scrap,n);
            }
        }

        internal static void Harvest(WorldState w,Site s)
        {
            float seconds=s.Kind==SiteKind.Stump?Rules.StumpRegrowth:Rules.ScrapRegrowth;
            s.Cooldown=seconds/(1+GameRules.Current.Progression.RegrowthBonus*Progression.Mastery(w,Discipline.Works));
            w.Sites.Remove(s);
            w.SupplyReturns.Add(s);
        }

        internal static void Tick(WorldState w,float dt)
        {
            for(int i=w.SupplyReturns.Count-1;i>=0;i--)
            {
                var s=w.SupplyReturns[i];
                s.Cooldown=Max(0,s.Cooldown-dt);
                if(s.Cooldown>0)continue;
                if(Place(w,s.Kind,s.Id,s.Pos,false))w.SupplyReturns.RemoveAt(i);
                else s.Cooldown=IslandPlan.Rules.BloomSeconds;
            }
        }

        // Only pre-19 saves have permanent sites. Preserve outstanding cooldowns
        // and replace active sites once, without moving crops or placed equipment.
        public static void Import(WorldState w)
        {
            var old=w.Sites.FindAll(Resource);
            w.Sites.RemoveAll(Resource);
            bool hasStump=false,hasScrap=false;
            foreach(var site in old)
            {
                bool stump=site.Kind==SiteKind.Stump;
                bool nearHome=stump ? !hasStump : !hasScrap;
                if(site.Cooldown>0||!Place(w,site.Kind,site.Id,site.Pos,nearHome))
                    w.SupplyReturns.Add(site);
                else if(stump)hasStump=true;
                else hasScrap=true;
            }
        }
    }
}
