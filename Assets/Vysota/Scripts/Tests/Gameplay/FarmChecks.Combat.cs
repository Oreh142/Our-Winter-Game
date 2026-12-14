using UnityEngine;

namespace Vysota
{
    public static partial class FarmChecks
    {
        static void CheckNight()
        {
            var w=Farm.Create(0);
            var p=Farm.Join(w,1,"A");
            Farm.Tick(w,WorldQuery.SunsetAt+.1f);
            Check(w.Phase==Phase.Sunset && TrainIncursions.Alert(w)=="","first sunset");
            Farm.Tick(w,WorldQuery.NightAt-WorldQuery.SunsetAt);
            Check(w.Phase==Phase.Night && w.Beasts.Count==0 && SkyFishing.InSky(w,1),"first quiet night");
            var moon=w.Sites.Find(s=>s.Kind==SiteKind.Plot && s.Crop==Tool.Moon);
            moon.Watered=true;
            Farm.Tick(w,51.5f);
            Check(moon.Growth<1,"night crop not yet ready");
            Farm.Tick(w,1);
            Check(moon.Growth==1 && Farm.GrowTime(Tool.Moon)==78 && Farm.GrowTime(Tool.Beet)==55,"moon crop night bonus");
            int initialId=w.NextId;
            for(int day=2;day<=7;day++)
            {
                Farm.Tick(w,WorldQuery.DayLength);
                Check(w.Day==day && w.Phase==Phase.Night && w.Beasts.Count==0 && w.NextId==initialId,"no scheduled night raids");
            }
            w.Orders=1;
            w.Dispatch=.1f;
            p.Pos=WorldQuery.Depot;
            p.Hp=1;
            for(int i=0;i<300&&p.Hp>0;i++) Farm.Tick(w,.05f);
            Check(p.Hp==0 && p.Respawn>0,"down");
            Farm.Tick(w,5.2f);
            Check(p.Hp==100 && p.HurtCd>0,"respawn");
        }

        static void CheckBossAttacks()
        {
            foreach(var k in new[]{ BeastKind.Bell,BeastKind.Reaper,BeastKind.Leviathan })
            {
                var w=Farm.Create(571);
                var p=Farm.Join(w,1,"A");
                var b=new Beast { Id=++w.NextId, Kind=k, Pos=new Vector3(0,0,-2), Hp=100, MaxHp=100 };
                w.Beasts.Add(b);
                Farm.Tick(w,.1f);
                Check(b.Intent==Intent.Windup&&b.Timer>0,"windup");
                var safe=Farm.Join(w,2,"B");
                safe.Pos=Vector3.right*8;
                Farm.Tick(w,b.Timer+.1f);
                Check(p.Hp<100&&safe.Hp==100&&b.Intent==Intent.Recover,"dodge window");
                Check((b.Pos==b.Aim),"attack landing");
            }
        }

        static void CheckRoutes()
        {
            foreach(var kind in new[]{BeastKind.Mite,BeastKind.Wisp,BeastKind.Bell,BeastKind.Reaper,BeastKind.Leviathan})
            foreach(var goal in new[]{new Vector3(12,0,-18),new Vector3(5.2f,0,-.8f),new Vector3(8.5f,0,7.4f)})
            {
                var w=Farm.Create(3);
                var p=Farm.Join(w,1,"A");
                p.Pos=goal;
                var b=new Beast { Id=++w.NextId, Kind=kind, Hp=100, MaxHp=100,
                    Pos=WorldQuery.Boss(kind)?new Vector3(-7,0,11):new Vector3(14,0,-2) };
                w.Beasts.Add(b);
                for(int i=0;i<300 && b.Intent!=Intent.Windup;i++) Farm.Tick(w,.1f);
                Check(b.Intent==Intent.Windup,"attack path past farmhouse");
            }
        }
    }
}
