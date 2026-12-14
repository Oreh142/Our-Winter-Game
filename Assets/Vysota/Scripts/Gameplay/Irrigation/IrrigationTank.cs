using System;

namespace Vysota
{
    public static class IrrigationTanks
    {
        public static int TankCapacity => WorldQuery.WaterCapacity*GameRules.Current.Water.CanLoads;
        static int BedsPerSpray => GameRules.Current.Water.BedsPerSpray;
        public static float SpraySeconds => GameRules.Current.Water.SpraySeconds;
        internal static string FillTank(Worker p,Site machine,bool act,out bool ok)
        {
            ok=false;
            string gauge=Loc.Format("Tank.Gauge", machine.Tank, TankCapacity);
            if(machine.Tank>=TankCapacity)return gauge+Loc.Get("Tank.Full");
            if(p.Water<1)return gauge+(machine.Tank==0?Loc.Get("Tank.GoToWell"):Loc.Get("Tank.EmptyCan"));
            int amount=Math.Min(TankCapacity-machine.Tank,p.Water);
            ok=true;
            if(!act)return gauge+Loc.Get("Tank.TopUp")+amount;
            // A refill never cancels an active spray or consumes more than fits.
            p.Water-=amount;
            if(machine.Tank==0&&machine.Cooldown<=0)machine.Cooldown=GameRules.Current.Water.InitialPulseDelay;
            machine.Tank+=amount;
            return Loc.Format("Tank.Filled", amount);
        }

        internal static void Irrigate(WorldState w,Site machine,float radius)
        {
            int spent=0;
            foreach(var plant in w.Sites)
            {
                if(plant.Kind!=SiteKind.Plot||plant.Watered||plant.Growth>=1||!Farm.Near(machine.Pos,plant.Pos,radius))continue;
                plant.Watered=true;
                machine.Tank--;
                if(++spent==BedsPerSpray||machine.Tank==0)break;
            }
            // A short idle interval keeps a full field from doing a scan every frame.
            machine.Cooldown=spent>0?SpraySeconds:GameRules.Current.Water.IdleSeconds;
        }
    }
}
