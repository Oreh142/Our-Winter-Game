using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class SchoolFlight
    {
        static HarvestRules Rules=>GameRules.Current.Harvest;
        public static Vector3 Ring(WorldState w)=>RailTrajectory.Station(w,w.DispatchDepot).World(new Vector3(-7.8f,11,0));
        public static Vector3 Hook(Worksite cage,float depth)
        {
            Vector3 outwards=cage.Pos.normalized;
            return outwards*(IslandPlots.Radius+4.1f)+Vector3.up*(1.8f-depth);
        }
        public static Vector3 Lamp(Worker p)=>p.Pos+Vector3.up*1.5f-Quaternion.Euler(0,p.Yaw,0)*Vector3.forward*3.15f;
        public static bool Helper(WorldState w,Brood lot)
        {
            foreach(var q in w.Workers)
                if(q.Id!=lot.Pilot&&q.Flying&&q.Hp>0&&(q.Pos-lot.Center).sqrMagnitude<8*8)return true;
            return false;
        }
        // Normal flight keeps pace with the stock. Boost remains available
        // for passing obstacles, but the pilot must wait for stragglers.
        public static float Pace(Brood lot)=>Rules.SchoolSpeed*(lot.Line==FishLine.Glow?1.4f:1);
        internal static RpcResult Launch(RpcContext ctx,Brood lot,int money)
        {
            var w=ctx.World;var p=ctx.Player;
            if(!p.Flying||p.Passenger)return RpcResult.Reject(Loc.Get("FishFarm.Fly"));
            if(w.Fishery.For(p.Id)!=null)return RpcResult.Reject(Loc.Get("FishFarm.One"));
            if(lot.Winch>.1f)return RpcResult.Reject(Loc.Get("FishFarm.Rise"));
            if(w.Incursion>0)return RpcResult.Reject(Loc.Get("Orders.Blocked"));
            var item=Freight.CanPay(w,p,ItemId.Lure,1)?ItemId.Lure:ItemId.Moon;
            if(!lot.Lamp&&p.Pack[item]==0&&Milling.Free(w,item)==0)
                return RpcResult.Reject(Loc.Get("FishFarm.NeedLamp"));
            if(!ctx.IsPreview)
            {
                if(!lot.Lamp)Freight.Pay(w,p,item,1);
                lot.Lamp=true;lot.Stage=LifeStage.Guided;lot.Pilot=p.Id;
                lot.Premium=w.Fishery.PremiumDay!=w.Day;
                if(lot.Premium){w.Fishery.PremiumDay=w.Day;lot.BookingDay=w.Day;}
                lot.Followers=lot.Count;lot.Contract=money;
                lot.DistanceTime=lot.JoinTime=0;lot.Revision++;
            }
            return RpcResult.Allow(Loc.Get("FishFarm.Follow"));
        }
        internal static void Return(WorldState w,Brood lot)
        {
            if(lot.Premium&&w.Fishery.PremiumDay==lot.BookingDay)w.Fishery.PremiumDay=0;
            lot.Stage=LifeStage.Returning;lot.Pilot=0;lot.Premium=false;lot.Contract=0;
            lot.DistanceTime=lot.JoinTime=0;lot.Revision++;
        }
        internal static void Release(WorldState w,ulong id)
        {
            var lot=w.Fishery.For(id);
            if(lot!=null)Return(w,lot);
        }
        internal static void Restore(WorldState w)
        {
            foreach(var lot in w.Fishery.Batches)
                if(lot.Stage==LifeStage.Guided)Return(w,lot);
        }
        internal static void Tick(WorldState w,Brood lot,Worksite b,float dt)
        {
            var pilot=WorldQuery.Player(w,lot.Pilot);
            if(lot.Stage==LifeStage.Guided&&(pilot==null||!pilot.Flying||pilot.Hp<1||pilot.Passenger))
                Return(w,lot);
            if(lot.Stage==LifeStage.Returning)
            {
                var home=Hook(b,0);
                lot.Center=Vector3.MoveTowards(lot.Center,home,Rules.SchoolSpeed*1.75f*dt);
                if((lot.Center-home).sqrMagnitude<.01f)
                {lot.Stage=LifeStage.Mature;lot.Revision++;lot.Center=home;lot.Followers=lot.Count;}
                return;
            }
            var target=Lamp(pilot);
            target.y=Max(2,target.y);
            bool help=Helper(w,lot);
            float speed=Pace(lot)*(help?1.25f:1);
            var goal=Ring(w);
            bool deliver=(goal-pilot.Pos).sqrMagnitude<=Rules.DeliveryRange*Rules.DeliveryRange;
            if(deliver)target=goal;
            lot.Center=Vector3.MoveTowards(lot.Center,target,speed*dt);
            float d=Vector3.Distance(lot.Center,target);
            if(d>(lot.Line==FishLine.Ironback?22:15))
            {
                lot.DistanceTime+=dt;lot.JoinTime=0;
                float fraction=lot.DistanceTime/Rules.TrainingTime;
                lot.Followers=Clamp(lot.Count-CeilToInt(fraction*lot.Count),1,lot.Count);
                if(fraction>1.65f)
                {
                    Return(w,lot);
                    Farm.Announce(w,Loc.Get("FishFarm.Lost"));
                }
                return;
            }
            if(d<7)
            {
                lot.DistanceTime=0;
                lot.JoinTime+=dt*(help?3:1);
                if(lot.JoinTime>=.44f){lot.JoinTime=0;lot.Followers=Min(lot.Followers+1,lot.Count);}
            }
            if(deliver&&d<1.5f&&lot.Followers==lot.Count&&w.Incursion<=0&&w.Money<=int.MaxValue-lot.Contract-100)
                NurseryCycle.Pay(w,lot,lot.Contract,true);
        }
    }
}
