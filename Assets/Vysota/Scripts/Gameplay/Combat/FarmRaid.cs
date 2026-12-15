using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Vysota
{
    // One farm plot and one item per visitor. Decisions, contact and theft run
    // on the host. Clients only need the current intent, target and countdown.
    public static class FarmRaid
    {
        // Keep the visit to the store pending if a defender draws aggro.
        // A machine that has trampled a bed cannot destroy a second one.
        internal const int WarehouseTarget=-1;
        static CombatRules Rules=>GameRules.Current.Combat;
        internal static bool Visible(WorldState w,V from,V to,float distanceSq)
        {
            if(distanceSq>Rules.RaidSight*Rules.RaidSight)return false;
            from.y=to.y=0;
            V ray=to-from;
            bool Hidden(float x,float z,float width,float depth)
            {
                var bounds=new Bounds(new V(x,0,z),new V(width,4,depth));
                // Do not trap an observer already on the threshold.
                return !bounds.Contains(from)&&bounds.IntersectRay(new Ray(from,ray),out float hit)&&hit*hit<distanceSq;
            }
            if(Hidden(8.5f,3.25f,6.3f,7.8f))return false;
            foreach(var b in w.Works.Buildings)
            {
                if(b.Kind is not (BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Mill or BuildingKind.Incubator))continue;
                Vector2 half=IslandPlan.Half(b.Kind,b.Turn);
                if(Hidden(b.Pos.x,b.Pos.z,2*half.x,2*half.y))return false;
            }
            return true;
        }

        static Site Crop(WorldState w,Beast b)
        {
            Site best=null;
            float distance=float.MaxValue;
            foreach(var s in w.Sites)
            {
                if(s.Kind!=SiteKind.Plot)continue;
                float sq=Farm.DistanceSq(b.Pos,s.Pos);
                if(sq>=distance)continue;
                bool taken=false;
                foreach(var other in w.Beasts)
                    if(other!=b&&other.Intent==Intent.Ravage&&other.RaidTarget==s.Id){taken=true;break;}
                if(taken)continue;
                distance=sq;
                best=s;
            }
            return best;
        }

        internal static void Seek(WorldState w,Beast b,float dt)
        {
            if(b.Intent==Intent.Recover&&b.Timer>0)return;
            if(b.Intent==Intent.Ravage&&WorldQuery.FindSite(w,b.RaidTarget)?.Kind!=SiteKind.Plot)
                b.Intent=Intent.Hunt;
            if(b.Intent is not (Intent.Ravage or Intent.Plunder))
            {
                var bed=b.RaidTarget==WarehouseTarget?null:Crop(w,b);
                if(bed!=null)
                {
                    b.Intent=Intent.Ravage;
                    b.Aim=bed.Pos;
                    b.RaidTarget=bed.Id;
                    b.Timer=b.Radius=0;
                }
                else Store(w,b);
            }
            if(b.Timer>0)return;
            if(Farm.DistanceSq(b.Pos,b.Aim)>1.35f*1.35f)
            {
                Walk(b,b.Aim,Rules.RaidSpeed*dt);
                return;
            }
            var facing=b.Aim-b.Pos;
            b.Yaw=Atan2(facing.x,facing.z)*Rad2Deg;
            // Radius zero distinguishes walking from the first frame of a strike.
            if(b.Radius==0)
            {
                b.Radius=1.13f;
                b.Timer=Rules.RaidDelay;
                return;
            }
            if(b.Intent==Intent.Ravage)
            {
                var site=WorldQuery.FindSite(w,b.RaidTarget);
                if(site?.Kind==SiteKind.Plot)
                {
                    Farm.Announce(w,Loc.Format("Train.CropLoss",FarmCommands.Name(site.Crop)));
                    Fieldwork.Clear(site);
                }
                Store(w,b);
                return;
            }
            var t=w.Trade;
            // Positive values identify one stored good. A negative value is cash.
            foreach(var id in Market.Goods)
            {
                if(t.Stored(id)<=0)continue;
                t.Stock[(int)id]--;
                b.Loot=(int)id;
                break;
            }
            if(b.Loot==0)
            {
                b.Loot=-Min(w.Money,Rules.RaidCash);
                w.Money+=b.Loot;
            }
            if(b.Loot!=0)
            {
                t.Revision++;
                Farm.Announce(w,Loc.Format("Train.Spoils",Name(b.Loot)));
            }
            Withdraw(w,b);
        }

        static void Store(WorldState w,Beast b)
        {
            b.Intent=Intent.Plunder;
            b.RaidTarget=WarehouseTarget;
            b.Timer=b.Radius=0;
            var frame=RailTrajectory.Station(w,w.DispatchDepot);
            b.Aim=Freight.Warehouse(frame)+frame.Rotation*new V((b.Id%3-1)*.91f,0,-1.29f);
        }

        static string Name(int loot)=>loot<0?(-loot)+Loc.Get("Units.Rubles"):Loc.Item((ItemId)loot);
        internal static void Recover(WorldState w,Beast b)
        {
            if(b.Loot==0)return;
            int value=b.Loot;
            b.Loot=0;
            if(value>0&&w.Trade.Used<w.Trade.Capacity)w.Trade.Stock[value]++;
            else
            {
                int coins=value<0?-value:Market.Price(w.Trade,(ItemId)value);
                w.Money=(int)System.Math.Min((long)w.Money+coins,int.MaxValue);
                value=-coins;
            }
            w.Trade.Revision++;
            Farm.Announce(w,Loc.Format("Train.Returned",Name(value)));
        }

        // Train-local positions above the fixed deck cargo. The locomotive
        // length may change, but the freight platform stays at the same coupler.
        public static V Place(int seat)=>seat switch
        {
            0=>new V(-12.15f,2.94f,0),1=>new V(-8.01f,2.37f,-.39f),
            2=>new V(-9.57f,2.41f,.34f),_=>new V(-14.36f,2.54f,-.12f)
        };

        static void Withdraw(WorldState w,Beast b)
        {
            b.Intent=Intent.Withdraw;
            b.Timer=b.Radius=0;
            int seat=0;
            if(!WorldQuery.Boss(b.Kind))
            {
                for(seat=1;seat<4;seat++)
                {
                    if(w.Trade.Passenger(seat)!=0)continue;
                    bool taken=false;
                    foreach(var other in w.Beasts)
                        if(other!=b&&other.Intent is Intent.Withdraw or Intent.Board&&other.RaidTarget==seat){taken=true;break;}
                    if(!taken)break;
                }
            }
            b.RaidTarget=Min(seat,3);
            b.Storm=null;
        }

        static void Walk(Beast b,V goal,float step)
        {
            var target=Combat.Route(b.Pos,goal);
            var delta=target-b.Pos;
            b.Yaw=Atan2(delta.x,delta.z)*Rad2Deg;
            b.Pos=V.MoveTowards(b.Pos,target,step);
        }

        internal static void Return(WorldState w,Beast b,float dt,float remaining)
        {
            var frame=RailTrajectory.Station(w,w.DispatchDepot);
            if(b.Intent==Intent.Board)
            {
                b.Timer=Max(0,b.Timer-dt);
                float t=1-Clamp01(b.Timer/BoardTime);
                var seat=RailTrajectory.Place(frame,RailTrajectory.At(0)+Place(b.RaidTarget));
                b.Pos=V.Lerp(b.Aim,seat,t)+V.up*(Sin(PI*t)*.99f);
                b.Yaw=frame.Yaw+90*t;
                return;
            }
            if(b.Intent!=Intent.Withdraw)Withdraw(w,b);
            float x=RailTrajectory.Platform+Place(b.RaidTarget).x;
            V door=RailTrajectory.Place(frame,new V(x,0,RailTrajectory.Track-2.92f));
            // Cross in front of the warehouse, then turn toward the track.
            V at=RailTrajectory.Relative(frame,b.Pos);
            if(at.x>0&&at.z<17.2f)
            {
                V lane=RailTrajectory.Place(frame,new V(-.45f,0,13.96f));
                Walk(b,lane,Max(Rules.RaidSpeed*1.65f, (V.Distance(b.Pos,lane)+V.Distance(lane,door))/
                    Max(.05f,remaining-BoardTime-.1f))*dt);
                return;
            }
            float distance=V.Distance(b.Pos,door);
            float speed=Max(Rules.RaidSpeed*1.65f,distance/Max(.05f,remaining-BoardTime-.1f));
            Walk(b,door,speed*dt);
            if(V.Distance(b.Pos,door)>.08f)return;
            b.Aim=b.Pos=door;
            b.Yaw=frame.Yaw;
            b.Intent=Intent.Board;
            b.Timer=BoardTime;
        }
        const float BoardTime=.84f;
    }
}
