using System;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public static class StormChecks
    {
        static void Check(bool ok,string test)
        {
            if(!ok)throw new InvalidOperationException("Leviathan / "+test);
        }

        public static void Run()
        {
            var w=Farm.Create(39);
            var p=Farm.Join(w,1,"Мария");
            w.Orders=3;
            w.BossOrder=2;
            w.Dispatch=.05f;
            p.Pos=new Vector3(-8,0,4);
            Farm.Tick(w,1.67f);
            var b=w.Beasts.Find(x=>x.Kind==BeastKind.Leviathan);
            Check(b!=null && b.Intent==Intent.Windup && b.Radius==2.2f,"initial dash");
            w.Beasts.RemoveAll(x=>x!=b);
            p.Pos=b.Aim+4*Vector3.left;
            Farm.Tick(w,b.Timer+.15f);
            Check(p.Hp==100 && b.Intent==Intent.Recover && b.Storm.Pending,"dodge into charge");
            Farm.Tick(w,1.2f);
            Check(b.Storm.Active && b.Storm.Phase==1 && b.Storm.Serial==1,"first storm");
            b.Hp=313;
            Farm.Tick(w,.02f);
            Check(b.Storm.Phase==2 && b.Storm.Clock==0 && b.Storm.Serial==2,"second seal");
            b.Hp=156;
            Farm.Tick(w,.02f);
            Check(b.Storm.Phase==3 && b.Storm.Clock==0 && b.Storm.Serial==3,"last seal");
            w.Incursion=3.01f;
            Farm.Tick(w,.1f);
            Check(b.Storm==null && b.Intent==Intent.Hunt,"no attacks on departure");

            for(int phase=1;phase<=3;phase++) CheckPhase(phase);
            CheckCover();
        }

        static WorldState Arena(int phase)
        {
            var w=Farm.Create(17);
            var p=Farm.Join(w,3,"Маяк");
            var b=new Beast{
                Kind=BeastKind.Leviathan,Id=++w.NextId,Hp=phase==1?470:phase==2?280:120,
                MaxHp=470,Pos=new Vector3(-10,0,-4),Intent=Intent.Recover,
                Storm=new LeviathanStorm {Active=true,Phase=phase,Serial=1}
            };
            w.Beasts.Add(b);
            w.Incursion=60;
            p.Pos=b.Pos+Vector3.forward*6;
            return w;
        }

        static void CheckPhase(int phase)
        {
            var w=Arena(phase);
            var b=w.Beasts[0];
            int width=StormCombat.StormLines(phase), waves=StormCombat.StormWaves(phase);
            Check(width*waves<=StormCombat.MaxStormLanes && StormCombat.MaxStormLanes<=64,"hit mask capacity");
            for(int wave=0;wave<waves;wave++)
            {
                int gaps=0;
                for(int j=0;j<width;j++)
                {
                    var a=StormCombat.StormPath(b,wave*width+j);
                    Check(a.Launch>=1.2f && a.End<=StormCombat.StormEnd(phase)+.001f,"visible warning");
                    if(!a.Gap)continue;
                    gaps++;
                    for(int k=0;k<width;k++)
                    {
                        var other=StormCombat.StormPath(b,wave*width+k);
                        if(other.Gap)continue;
                        float t=a.Launch+.34f;
                        Check((a.At(t)-other.At(t)).magnitude>StormCombat.StormHitRadius+.34f,"open lane");
                    }
                }
                Check(gaps>=3,"multiple gaps / "+phase);
            }

            int line=phase==2?8:0;
            var lane=StormCombat.StormPath(b,line);
            var p=w.Workers[0];
            var spare=Farm.Join(w,4,"Берёза");
            spare.Pos=b.Pos+Vector3.forward*6.17f;
            var safe=Farm.Join(w,5,"Окно");
            var gap=StormCombat.StormPath(b,line+1);
            safe.Pos=gap.At(lane.Launch+.69f);
            var protectedWorld=Arena(phase);
            var pilot=Farm.Join(protectedWorld,6,"Пилот");
            pilot.Flying=true;
            pilot.Pos=p.Pos;
            var shield=Farm.Join(protectedWorld,7,"Крыша");
            shield.Pos=p.Pos;shield.HurtCd=6;
            Farm.Tick(w,lane.Launch-.04f);
            Check(p.Hp==100 && b.Storm.Spent==0 && StormCombat.StormFired(b.Storm)==0,"no premature damage");

            // A new peer can reconstruct every head and every gap from one
            // snapshot, then advance the same pattern independently.
            var restored=Wire.Decode<WorldState>(Wire.Encode(w));
            var copy=restored.Beasts[0];
            float step=.07f+(6-lane.Start.z+b.Pos.z)/lane.Speed;
            Farm.Tick(protectedWorld,lane.Launch-.04f);
            Farm.Tick(protectedWorld,step);
            Farm.Tick(w,step);
            Farm.Tick(restored,step);
            int expected=phase==1?90:phase==2?88:87;
            Check(p.Hp==expected && restored.Workers[0].Hp==expected,"hit and snapshot / "+phase);
            Check(safe.Hp==100 && spare.Hp==100 && pilot.Hp==100 && shield.Hp==100,"one contact / protected / "+phase);
            Check(b.Storm.Spent==(1UL<<line) && b.Storm.Spent==copy.Storm.Spent,"consumed once");
            var late=Wire.Decode<Beast>(Wire.Encode(b));
            Check(late.Storm.Spent==b.Storm.Spent && late.Storm.Clock==b.Storm.Clock,"join after hit");
            for(int i=0;i<width*waves;i++)
            {
                var a=StormCombat.StormPath(b,i);var other=StormCombat.StormPath(late,i);
                Check(a.Gap==other.Gap && a.At(b.Storm.Clock)==other.At(late.Storm.Clock),"same picture");
            }
            Farm.Tick(restored,StormCombat.StormEnd(phase)-copy.Storm.Clock+.13f);
            Check(!copy.Storm.Active && copy.Intent==Intent.Recover && copy.Timer>0,"melee opening");
            w=Arena(phase);b=w.Beasts[0];p=w.Workers[0];
            b.Hp=b.MaxHp*(3-phase)/3+2;
            p.Pos=b.Pos+Vector3.right*4;
            FarmCommands.Apply(w,p.Id,new FarmCommand {Action=Verb.Attack,Target=b.Id});
            Check(StormCombat.StormGuarded(b) && b.Hp==b.MaxHp*(3-phase)/3+1,"shield catches burst");
            Farm.Tick(w,StormCombat.StormOpens(phase)-b.Storm.Clock+.07f);
            Check(!StormCombat.StormGuarded(b) && b.Storm.Open,"release shield");
            if(phase!=3)return;
            p.AttackCd=0;
            b.Hp=1;
            FarmCommands.Apply(w,p.Id,new FarmCommand {Action=Verb.Attack,Target=b.Id});
            Check(w.Beasts.Count==0 && w.Bosses==1 && w.Money==30,"kill cancels all lanes");
        }

        static void CheckCover()
        {
            var w=Arena(1);
            var b=w.Beasts[0];
            b.Pos=new Vector3(1,0,2);
            b.Yaw=90;
            var lane=StormCombat.StormPath(b,0);
            Check(lane.Length>2 && lane.At(lane.End).x<5,"house clips incoming lane");
            var p=w.Workers[0];
            p.Pos=new Vector3(8,0,2);
            Farm.Tick(w,StormCombat.StormEnd(1));
            Check(p.Hp==100,"no damage through farmhouse");
        }
    }
}
