using System.Linq;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        // One unupgraded sickle against a full-health boss with its escort.
        // Limit movement to infantry speed and use the normal jump arc.
        static void VacuumSolo()
        {
            var w=Farm.Create(842);
            var p=Farm.Join(w,1,"Solo");
            Hold(w,p,ItemId.Sickle);
            p.Pos=new V(-8,0,6.7f);
            w.Orders=3;
            w.Orders=TrainIncursions.NextInfected(w);
            w.BossOrder=w.Orders-1;
            w.Dispatch=.05f;
            Farm.Tick(w,1.41f);
            var b=w.Beasts.Single(x=>x.Kind==BeastKind.Vacuum);
            Check(w.Beasts.Count==2&&b.Hp==b.MaxHp,"solo escort");
            var rules=GameRules.Current.Workers;
            float vertical=0;
            const float dt=.04f;
            int stages=0,hits=0;
            for(int i=0;i<1800&&p.Hp>0&&b.Hp>0;i++)
            {
                var delta=p.Pos-b.Pos;
                delta.y=0;
                V radial=delta.normalized;
                if(b.Intent==Intent.Windup)
                {
                    int phase=VacuumCombat.Phase(b);
                    stages|=1<<(phase-1);
                    if(phase==1)radial=Quaternion.Euler(0,b.Yaw+54,0)*V.forward;
                    if(phase==2&&VacuumCombat.Warning(b)<.04f&&VacuumCombat.WaveRadius(b)<.01f&&p.Pos.y==0)
                        vertical=rules.JumpSpeed;
                    if(phase==3)radial=Quaternion.Euler(0,VacuumCombat.JetYaw(b)+70,0)*V.forward;
                }
                V ground=p.Pos;
                ground.y=0;
                vertical-=rules.Gravity*dt;
                float y=Mathf.Max(0,p.Pos.y+vertical*dt);
                if(y==0)vertical=0;
                p.Pos=V.MoveTowards(ground,b.Pos+radial*3,rules.RunCombat*dt)+V.up*y+VacuumCombat.Pull(w,p,dt);
                if(!VacuumCombat.Guarded(b)&&p.AttackCd<=0&&V.Distance(b.Pos,p.Pos)<WorldQuery.AttackReach)
                {
                    Act(w,p,Requests.Attack(b.Id,default));
                    hits++;
                }
                Farm.Tick(w,dt);
                if(b.Hp==0)
                    Debug.Log($"Vysota Vacuum solo | {i*dt+1.41f:F2}s, {hits} swings, {p.Hp} HP");
            }
            Check(w.Bosses==1&&b.Hp==0&&stages==7&&p.Hp>0,"solo all phases "+b.Hp+" "+stages+" "+p.Hp);
        }

        public static void Vacuum()
        {
            var w=Farm.Create(941);
            var p=Farm.Join(w,1,"Birch");
            p.Pos=new V(-8,0,7);
            w.Orders=3;
            w.Orders=TrainIncursions.NextInfected(w);
            w.BossOrder=w.Orders-1;
            w.Dispatch=.1f;
            Check(TrainIncursions.Alert(w).Contains(Loc.Get("Enemy.Vacuum")),"vacuum notice");
            Farm.Tick(w,1.65f);
            var b=w.Beasts.First(x=>x.Kind==BeastKind.Vacuum);
            w.Beasts.RemoveAll(x=>x!=b);
            Check(b.Intent==Intent.Windup&&b.MaxHp==510&&VacuumCombat.Phase(b)==1,"vacuum arrival");
            var q=Farm.Join(w,2,"Oak");
            q.Pos=b.Pos+V.right*3;
            Check(VacuumCombat.Pull(w,p,.1f).z>0&&VacuumCombat.Pull(w,q,.1f)==V.zero,"airflow boundaries");
            RoundTrip(w,"inlet");
            Farm.Tick(w,b.Timer+.09f);
            Check(p.Hp==76&&q.Hp==100&&b.Intent==Intent.Recover,"intake hit and step aside");

            Hold(w,p,ItemId.Sickle);
            var attack=Requests.Attack(b.Id,default);
            b.Hp=341;
            p.Pos=b.Pos+V.back*3;
            Act(w,p,attack);
            Check(b.Hp==340&&VacuumCombat.Phase(b)==2,"threshold without overshoot");
            Farm.Tick(w,.05f);
            p.Pos=b.Pos+V.back*5+V.up*.7f;
            q.Pos=b.Pos+V.left*5;
            Farm.Tick(w,1.53f);
            Check(q.Hp==100&&VacuumCombat.WaveRadius(b)>2,"delayed pressure front");
            RoundTrip(w,"wave");
            var clone=Wire.Decode<WorldState>(Wire.Encode(w));
            Farm.Tick(w,1.12f);
            Farm.Tick(clone,1.12f);
            Check(q.Hp==76&&p.Hp==76&&clone.Workers[1].Hp==q.Hp&&b.Intent==Intent.Recover,"jump and long wave frame");

            b.Hp=171;
            p.Pos=b.Pos+V.back*3;
            Act(w,p,attack);
            Farm.Tick(w,.67f);
            Check(b.Intent==Intent.Windup&&VacuumCombat.Phase(b)==3,"jet warning");
            b.Hp=9;
            Act(w,p,attack);
            Check(b.Hp==1&&VacuumCombat.Guarded(b),"finish the windup before defeat");
            var safe=Farm.Join(w,3,"Willow");
            var pilot=Farm.Join(w,4,"Pilot");
            pilot.Enter(1,1,1,Access.Flying);
            pilot.Pos=p.Pos;
            for(int i=0;i<120&&b.Intent==Intent.Windup;i++)
            {
                safe.Pos=b.Pos+Quaternion.Euler(0,VacuumCombat.JetYaw(b),0)*V.right*3;
                if(i==44)
                {
                    RoundTrip(w,"rotating jets");
                    var next=Wire.Decode<Beast>(Wire.Encode(b));
                    Check(VacuumCombat.JetYaw(next)==VacuumCombat.JetYaw(b),"join angle");
                }
                Farm.Tick(w,.046f);
            }
            Check(VacuumCombat.Overheated(b)&&p.Hp<76&&q.Hp<76&&safe.Hp==100&&pilot.Hp==100,"opposed jets and moving gap");
            b.Hp=50;
            var stock=p.Pack[ItemId.Iron];
            int cash=w.Money;
            Act(w,p,attack);
            Check(b.Hp==50-2*Combat.Power(p.Pack),"overheated filter");
            Farm.Tick(w,.59f);
            Act(w,p,attack);
            Check(w.Bosses==1&&w.Kills==1&&w.Money==cash+35&&p.Pack[ItemId.Iron]==stock+8,"victory and loot");
            Act(w,p,attack,false);
            Check(w.Money==cash+35,"one payment");

            b=clone.Beasts.Single();
            b.Intent=Intent.Windup;
            b.Hp=1;
            b.Timer=.15f;
            clone.Incursion=3.01f;
            Farm.Tick(clone,.05f);
            Check(b.Intent==Intent.Withdraw&&!VacuumCombat.Guarded(b),"raid ends during attack");
            Farm.Tick(clone,4.6f);
            Check(clone.Trade.Passenger(0)==6&&clone.Beasts.Count==0,"vacuum boards");
            RoundTrip(clone,"on flatcar");
            VacuumSolo();
            Debug.Log("Vysota Vacuum passed | arrival, pull, jump, rotation, cooldown, reward, boarding, save and snapshot");
        }
    }
}
