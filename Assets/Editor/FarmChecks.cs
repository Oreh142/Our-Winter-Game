using System;
using UnityEngine;

namespace Vysota
{
    // Does not require a live scene. Invoke in the editor or with -executeMethod Vysota.FarmChecks.Run.
    public static class FarmChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check farm simulation")]
#endif
        public static void Run()
        {
            CheckSeed();
            CheckHarvest();
            CheckMachines();
            CheckContracts();
            CheckNight();
            CheckBossAttacks();
#if UNITY_EDITOR
            Debug.Log("Vysota farm simulation passed (6 groups)");
#endif
        }

        static void Check(bool ok,string reason)
        {
            if(!ok) throw new InvalidOperationException("Farm: "+reason);
        }

        static void CheckSeed()
        {
            for(int i=0;i<100;i++)
            {
                var a=Farm.Create(i);
                var b=Farm.Create(i);
                Check(a.Sites.Count==b.Sites.Count,"generation count");
                for(int j=0;j<a.Sites.Count;j++)
                {
                    var s=a.Sites[j];
                    Check(s.Pos==b.Sites[j].Pos && s.Kind==b.Sites[j].Kind,"seed reproducibility");
                    Check(s.Id==j+1,"ids");
                    for(int k=0;k<j;k++) Check((s.Pos-a.Sites[k].Pos).sqrMagnitude>=2,"sites overlap");
                }
                Check(!Farm.CanPlace(a,Farm.Well)&&!Farm.CanPlace(a,new Vector3(8,0,3)),"overlap");
                Check(!Farm.CanPlace(a,new Vector3(-13,0,2)),"field edge");
                Check(Farm.CanPlace(a,new Vector3(4.49f,0,-4)),"free site");
            }
        }

        static string Act(WorldState w,Worker p,Verb action,Tool t=Tool.Rye,int target=0,Vector3 pos=default)
        {
            var cmd=new FarmCommand {Action=action,Tool=t,Target=target,Point=pos};
            Check(Farm.Preview(w,p.Id,cmd),action+" "+t+" "+Farm.Hint(w,p.Id,cmd));
            return Farm.Apply(w,p.Id,cmd);
        }

        static void CheckHarvest()
        {
            var w=Farm.Create(7);
            var a=Farm.Join(w,1,"А");
            var b=Farm.Join(w,2,"Б");
            Check(a==Farm.Join(w,1,"А"),"duplicate connection");
            var bed=w.Sites.Find(s=>s.Kind==SiteKind.Plot);
            var cmd=new FarmCommand {Target=bed.Id};
            Check(Farm.Hint(w,a.Id,cmd).Contains("Полить"),"first hint");
            Check(Farm.Preview(w,a.Id,cmd)&&a.Water==6&&!bed.Watered,"preview mutation");
            Farm.Apply(w,a.Id,cmd);
            Farm.Apply(w,b.Id,cmd);
            Check(bed.Watered&&a.Water==5&&b.Water==6,"water race");
            Farm.Tick(w,21);
            Check(bed.Growth==1,"ripening");
            Farm.Apply(w,b.Id,cmd);
            Farm.Apply(w,a.Id,cmd);
            Check(w.Harvest[0]==2&&w.Seeds[0]==10&&Farm.FindSite(w,bed.Id)==null,"double harvest");
            a.Pos=Farm.Well;
            Act(w,a,Verb.Use,target:w.Sites.Find(s=>s.Kind==SiteKind.Well).Id);
            Check(a.Water==6,"fill");
            Farm.Leave(w,b.Id);
            Check(w.Workers.Count==1&&Farm.Player(w,b.Id)==null,"disconnect");
        }

        static void CheckMachines()
        {
            var w=Farm.Create(39);
            var p=Farm.Join(w,7,"А");
            Act(w,p,Verb.Use,Tool.Sprinkler,pos:new Vector3(0,0,-1.5f));
            var spr=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            Check(spr!=null && w.Wood==0&&w.Iron==0,"sprinkler cost");
            Farm.Tick(w,2.1f);
            Check(w.Sites.TrueForAll(s=>s.Kind!=SiteKind.Plot || s.Watered),"irrigation");
            Act(w,p,Verb.Remove,target:spr.Id);
            Check(w.Wood==3&&w.Iron==1,"refund");
            var wood=w.Sites.Find(s=>s.Kind==SiteKind.Stump);
            var iron=w.Sites.Find(s=>s.Kind==SiteKind.Scrap);
            p.Pos=wood.Pos;
            Act(w,p,Verb.Use,target:wood.Id);
            Farm.Apply(w,p.Id,new FarmCommand {Target=wood.Id});
            Check(w.Wood==6 && wood.Cooldown>0,"renewal cooldown");
            p.Pos=iron.Pos;
            Act(w,p,Verb.Use,target:iron.Id);
            p.Pos=Vector3.zero;
            Act(w,p,Verb.Use,Tool.Beacon,pos:new Vector3(0,0,-1.5f));
            w.Beasts.Add(new Beast { Id=++w.NextId, Hp=10, MaxHp=10, Pos=p.Pos });
            Farm.Tick(w,.2f);
            Check(w.Kills==1 && w.Iron==1,"beacon and loot");
            Farm.Tick(w,60f);
            Check(wood.Cooldown==0 && iron.Cooldown==0,"resource renewal");
            w.Money=2;
            w.Harvest[1]=1;
            Act(w,p,Verb.Craft,Tool.Fertilizer);
            var tile=new Vector3(0,0,1.5f);
            Act(w,p,Verb.Use,Tool.Moon,pos:tile);
            var bed=w.Sites.Find(s=>s.Pos==tile);
            Check(bed.Growth==.5f&&w.Fertilizer==3&&w.Seeds[2]==1,"fertilized sowing");
            Act(w,p,Verb.Remove,target:bed.Id);
            Check(w.Seeds[2]==2,"seed return");
        }

        static void CheckContracts()
        {
            var w=Farm.Create(983);
            var p=Farm.Join(w,22,"А");
            var depot=w.Sites.Find(s=>s.Kind==SiteKind.Depot);
            for(int day=0;day<2;day++)
            {
                if(day==1)
                {
                    p.Pos=Farm.Well;
                    Act(w,p,Verb.Use,target:w.Sites.Find(s=>s.Kind==SiteKind.Well).Id);
                    p.Pos=Vector3.zero;
                    Act(w,p,Verb.Use,Tool.Rye,pos:new Vector3(-1.5f,0,0));
                    Act(w,p,Verb.Use,Tool.Beet,pos:new Vector3(1.5f,0,0));
                    Act(w,p,Verb.Use,Tool.Beet,pos:new Vector3(3,0,0));
                    Act(w,p,Verb.Use,Tool.Moon,pos:new Vector3(0,0,0));
                }
                p.Pos=new Vector3(0,0,-1.5f);
                foreach(var s in w.Sites)
                    if(s.Kind==SiteKind.Plot&&!s.Watered) Act(w,p,Verb.Use,target:s.Id);
                Farm.Tick(w,47);
                foreach(var s in w.Sites.ToArray())
                    if(s.Kind==SiteKind.Plot) Act(w,p,Verb.Use,target:s.Id);
                Check(Farm.Ready(w),"contract ready");
                p.Pos=Farm.Depot;
                Act(w,p,Verb.Use,target:depot.Id);
                Check(w.Orders==day+1 && w.Dispatch>0 && !Farm.Ready(w),"delivery");
                Farm.Tick(w,6.2f);
                var boss=w.Beasts.Find(b=>Farm.Boss(b.Kind));
                Check(boss!=null&&boss.Kind==(day==0?BeastKind.Bell:BeastKind.Reaper),"boss sequence");
                for(int n=0;n<40&&boss.Hp>0;n++)
                {
                    p.Pos=boss.Pos+Vector3.forward*1.8f;
                    Act(w,p,Verb.Attack,target:boss.Id);
                    int hp=boss.Hp;
                    Farm.Apply(w,p.Id,new FarmCommand {Action=Verb.Attack, Target=boss.Id});
                    Check(boss.Hp==hp,"attack cooldown");
                    p.Pos=new Vector3(-18,0,2);
                    Farm.Tick(w,.56f);
                }
                Check(w.Bosses==day+1&&boss.Hp==0,"boss death");
                if(day==0)
                {
                    Act(w,p,Verb.Craft,Tool.Sickle);
                    Check(Farm.Power(w)==27,"shared upgrade");
                }
                Farm.Tick(w,w.Dispatch+1f);
            }
            Check(Farm.Order(w).Length>0 && w.Money>0&&w.Orders==w.Bosses,"continued play");
            p.Hp=15;
            w.Harvest[0]=2;
            Act(w,p,Verb.Craft,Tool.Bread);
            Check(p.Hp==60 && w.Harvest[0]==0,"bread");
        }

        static void CheckNight()
        {
            var w=Farm.Create(0);
            var p=Farm.Join(w,1,"А");
            Farm.Tick(w,Farm.SunsetAt+.1f);
            Check(w.Phase==Phase.Sunset,"sunset");
            Farm.Tick(w,Farm.NightAt-Farm.SunsetAt);
            Check(w.Phase==Phase.Night&&w.Beasts.Count==2,"night");
            p.Hp=1;
            for(int i=0;i<300&&p.Hp>0;i++) Farm.Tick(w,.05f);
            Check(p.Hp==0 && p.Respawn>0,"down");
            Farm.Tick(w,5.2f);
            Check(p.Hp==100 && p.HurtCd>0,"respawn");
            Farm.Tick(w,Farm.DayLength-w.Time+.2f);
            Check(w.Day==2 && w.Phase==Phase.Day && w.Beasts.Count==0,"dawn");
        }

        static void CheckBossAttacks()
        {
            foreach(var k in new[]{ BeastKind.Bell,BeastKind.Reaper })
            {
                var w=Farm.Create(571);
                var p=Farm.Join(w,1,"А");
                var b=new Beast { Id=++w.NextId, Kind=k, Pos=new Vector3(0,0,-2), Hp=100, MaxHp=100 };
                w.Beasts.Add(b);
                Farm.Tick(w,.1f);
                Check(b.Intent==Intent.Windup&&b.Timer>0,"windup");
                var safe=Farm.Join(w,2,"Б");
                safe.Pos=Vector3.right*8;
                Farm.Tick(w,b.Timer+.1f);
                Check(p.Hp<100&&safe.Hp==100&&b.Intent==Intent.Recover,"dodge window");
                Check((b.Pos==b.Aim),"attack landing");
            }
        }
    }
}
