using System;

namespace Vysota
{
    public static partial class Farm
    {
        public const int TankCapacity=WaterCapacity*2;
        const int BedsPerSpray=3;
        public const float SpraySeconds=1.65f;
        static string FillTank(Worker p,Site machine,bool act,out bool ok)
        {
            ok=false;
            string gauge=$"Бак   {machine.Tank} / {TankCapacity}";
            if(machine.Tank>=TankCapacity)return gauge+"   ·   Заполнен";
            if(p.Water<1)return gauge+(machine.Tank==0?"   ·   За водой к колодцу":"   ·   Воды в лейке нет");
            int amount=Math.Min(TankCapacity-machine.Tank,p.Water);
            ok=true;
            if(!act)return gauge+"   ·   Долить из лейки   +"+amount;
            // A refill never cancels an active spray or consumes more than fits.
            p.Water-=amount;
            if(machine.Tank==0&&machine.Cooldown<=0)machine.Cooldown=.52f;
            machine.Tank+=amount;
            return $"В бак перелито   +{amount}";
        }

        static void Irrigate(WorldState w,Site machine,float radius)
        {
            int spent=0;
            foreach(var plant in w.Sites)
            {
                if(plant.Kind!=SiteKind.Plot||plant.Watered||plant.Growth>=1||!Near(machine.Pos,plant.Pos,radius))continue;
                plant.Watered=true;
                machine.Tank--;
                if(++spent==BedsPerSpray||machine.Tank==0)break;
            }
            // A short idle interval keeps a full field from doing a scan every frame.
            machine.Cooldown=spent>0?SpraySeconds:.25f;
        }
    }
}
