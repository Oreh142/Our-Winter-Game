using System;
using UnityEngine;

namespace Vysota
{
    public readonly struct MillingRecipe
    {
        public readonly ItemStack First,Second,Output;
        public readonly float Duration;
        public MillingRecipe(ItemId material,int n,ItemId product,int count,ItemId extra=ItemId.None,int m=0)
        {
            First=new(material,n);Second=new(extra,m);Output=new(product,count);
            Duration=product==ItemId.Feed?GameRules.Current.Harvest.FeedSeconds:GameRules.Current.Harvest.MachineSeconds;
        }
        public string Mix
        {
            get
            {
                var s=Loc.Item(First.Id)+" ×"+First.Count;
                if(!Second.Empty)s+=" + "+Loc.Item(Second.Id)+" ×"+Second.Count;
                return s;
            }
        }
    }
    public static class Milling
    {
        public static MillingRecipe Recipe(MillJob job)=>job switch
        {
            MillJob.Flour=>new(ItemId.Rye,2,ItemId.Flour,1),
            MillJob.Syrup=>new(ItemId.Beet,2,ItemId.Syrup,1),
            MillJob.Feed=>new(ItemId.Flour,2,ItemId.Feed,2,ItemId.Syrup,1),
            MillJob.Lure=>new(ItemId.Moon,2,ItemId.Lure,1),
            MillJob.Compost=>new(ItemId.Straw,2,ItemId.Fertilizer,3),
            MillJob.Mash=>new(ItemId.Rye,4,ItemId.Feed,2,ItemId.Beet,2),
            MillJob.Seeds=>new(ItemId.Rye,1,ItemId.RyeSeed,3),
            MillJob.BeetSeeds=>new(ItemId.Beet,1,ItemId.BeetSeed,3),
            MillJob.MoonSeeds=>new(ItemId.Moon,1,ItemId.MoonSeed,3),
            _=>default
        };
        public static string Name(MillJob job)
        {
            var output=Recipe(job).Output;
            return job==MillJob.Mash?Loc.Get("Works.Mash"):job==MillJob.None?Loc.Get("Works.Idle"):
                Loc.Item(output.Id)+" ×"+output.Count;
        }
        public static MillState At(WorldState w,int id)=>id==0?w.Works.HomeMill:w.Works.Find(id)?.Mill;
        public static bool Near(WorldState w,Worker p,int id)
        {
            if(id==0)return Farm.Near(IslandPlan.HomeMill,p.Pos,6.5f);
            var b=w.Works.Find(id);
            return b?.Mill!=null&&IslandPlan.Distance(b,p.Pos)<=4.8f;
        }
        public static int Free(WorldState w,ItemId item)
        {
            int n=w.Trade.Stored(item);
            if(!w.Trade.Hold&&item is >=ItemId.Rye and <=ItemId.Moon)
                n-=FarmCommands.Required(w,(Tool)((int)item-1));
            return Math.Max(0,n);
        }
        static bool Has(WorldState w,Worker p,ItemStack item,int count)=>
            item.Empty||Free(w,item.Id)+(long)p.Pack[item.Id]>=item.Count*count;
        public static bool CanSupply(WorldState w,Worker p,MillJob job,int n)
        {
            var r=Recipe(job);
            return !r.Output.Empty&&Has(w,p,r.First,n)&&Has(w,p,r.Second,n);
        }
        public static IServerCall Request(WorldState w,int id,MillJob job,int number)=>
            Requests.ProcessGrain(id,job,number,At(w,id)?.Revision??-1,w.Trade.Revision);
        [ServerRpc(Access=Access.Ground|Access.Tractor)]
        internal static RpcResult ProcessGrain(RpcContext ctx,int id,MillJob job,int number,int revision,int ledger)
        {
            var w=ctx.World;var p=ctx.Player;var m=At(w,id);
            if(m==null||!Near(w,p,id))return RpcResult.Reject(Loc.Get("Action.MoveCloser"));
            if(m.Revision!=revision||w.Trade.Revision!=ledger)return RpcResult.Reject(Loc.Get("Build.Changed"));
            if(m.Job!=MillJob.None)return RpcResult.Reject(Loc.Get(m.Blocked?"Works.MillFull":"Works.Running"));
            if(number<1||number>GameRules.Current.Harvest.MaxOrder||Recipe(job).Output.Empty)
                return RpcResult.Reject(Loc.Get("Workshop.UnknownRecipe"));
            var r=Recipe(job);
            if(!CanSupply(w,p,job,number))
                return RpcResult.Reject(Loc.Get("Works.Keep"));
            if(!ctx.IsPreview)
            {
                Freight.Pay(w,p,r.First.Id,r.First.Count*number);
                if(!r.Second.Empty)Freight.Pay(w,p,r.Second.Id,r.Second.Count*number);
                m.Job=job;m.Remaining=number;m.Seconds=r.Duration;m.Revision++;
            }
            return RpcResult.Allow(Loc.Format("Works.Produce",number,Name(job)));
        }
        static void Run(WorldState w,MillState m,float dt)
        {
            if(m.Job==MillJob.None)return;
            m.Seconds=Math.Max(0,m.Seconds-dt);
            if(m.Seconds>0)return;
            var recipe=Recipe(m.Job);
            var output=recipe.Output;
            if(w.Trade.Free<output.Count){m.Blocked=true;return;}
            w.Trade.Stock[(int)output.Id]+=output.Count;
            w.Trade.Revision++;
            w.Works.Processed+=output.Count;
            m.Remaining--;
            m.Blocked=false;
            m.Revision++;
            Progression.Earn(w,Discipline.Works,1);
            if(m.Remaining>0)m.Seconds=recipe.Duration;
            else
            {
                m.Job=MillJob.None;
                Farm.Announce(w,Loc.Get("Works.Done")+Loc.Item(output.Id));
            }
        }
        internal static void Tick(WorldState w,float dt)
        {
            Run(w,w.Works.HomeMill,dt);
            foreach(var b in w.Works.Buildings)if(b.Mill!=null)Run(w,b.Mill,dt);
        }
    }
}
