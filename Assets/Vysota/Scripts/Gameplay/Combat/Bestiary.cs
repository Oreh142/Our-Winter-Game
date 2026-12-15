using UnityEngine;

namespace Vysota
{
    public static class Combat
    {
        internal static Beast SpawnBeast(WorldState w,BeastKind k,Vector3 pos)
        {
            int baseHp=k switch {
                BeastKind.Mite=>GameRules.Current.Combat.MiteHealth, BeastKind.Wisp=>GameRules.Current.Combat.WispHealth, BeastKind.Bell=>GameRules.Current.Combat.BellHealth,
                BeastKind.Vacuum=>GameRules.Current.Combat.VacuumHealth,
                BeastKind.Leviathan=>GameRules.Current.Combat.LeviathanHealth, _=>GameRules.Current.Combat.ReaperHealth
            };
            float party=1+GameRules.Current.Combat.ExtraPlayerHealth*Mathf.Max(0,w.Workers.Count-1);
            int hp=WorldQuery.Boss(k)?Mathf.RoundToInt(baseHp*party):baseHp;
            var b=new Beast { Id=++w.NextId, Kind=k, Hp=hp, MaxHp=hp, Pos=pos, Aim=pos };
            w.Beasts.Add(b);
            return b;
        }

        internal static int Damage(WorldState w,Beast b,int amount,Worker earner=null)
        {
            bool vacuum=b.Kind==BeastKind.Vacuum;
            int floor=vacuum?VacuumCombat.FloorHp(b):StormCombat.StormFloor(b);
            if(vacuum&&VacuumCombat.Overheated(b))amount*=GameRules.Current.Combat.VacuumBonus;
            if(b.Hp==floor)return 0;
            b.Hp=Mathf.Max(floor,b.Hp-amount);
            if(vacuum&&b.Intent==Intent.Recover&&b.Hp==floor&&floor>0)
            {
                b.Timer=0;
                b.Intent=Intent.Hunt;
            }
            b.Hurt=GameRules.Current.Combat.HurtTime;
            if(b.Hp>0) return 0;
            w.Beasts.Remove(b);
            FarmRaid.Recover(w,b);
            var reward = GameRules.Current.Combat.Enemy((int)b.Kind);
            // Unattended beacons credit the farm owner.
            earner ??= w.Workers.Count>0?w.Workers[0]:null;
            Progression.Earn(w,Discipline.Freight,reward.Experience,earner);
            w.Kills++;
            w.Money+=reward.Money;
            int extra=0;
            if(earner!=null)PackEconomy.Receive(w,earner.Pack,stackalloc ItemStack[]{
                new(ItemId.Iron,reward.Iron),new(ItemId.Fertilizer,reward.Fertilizer),new(ItemId.Moon,reward.Moon)
            },true,out extra);
            if(WorldQuery.Boss(b.Kind))
            {
                w.Bosses++;
                if(w.Incursion>0) w.Incursion=w.Beasts.Count==0&&!w.Trade.RaidTrip?0:Mathf.Min(w.Incursion,TrainIncursions.RetreatTime);
                string prize=Loc.Format("Combat.Prize", reward.Money, reward.Iron, reward.Fertilizer);
                Farm.Announce(w,FarmCommands.Name(b.Kind)+Loc.Get("Combat.Defeated")+prize+PackEconomy.Overflow(extra));
            }
            return extra;
        }

        public static int Power(IInventoryView bag) => GameRules.Current.Combat.SickleDamage+GameRules.Current.Combat.SickleUpgradeDamage*bag.Level(ItemId.Sickle);

        internal static string Strike(WorldState w,Worker p,int beastId,Vector3 point,bool act,out bool ok)
        {
            ok=false;
            if(p.Pack.Held.Id!=ItemId.Sickle)return PackInventory.Need(p.Pack,ItemId.Sickle);
            if(p.AttackCd>0) return Loc.Get("Combat.Windup");
            var target=WorldQuery.FindBeast(w,beastId);
            if(target==null)
            {
                // A short frontal arc keeps small moving enemies hittable when the cursor just misses.
                var forward=point-p.Pos;
                forward.y=0;
                if(point==Vector3.zero || forward.sqrMagnitude<.01f)
                    forward=new Vector3(Mathf.Sin(p.Yaw*Mathf.Deg2Rad),0,Mathf.Cos(p.Yaw*Mathf.Deg2Rad));
                forward=forward.normalized;
                float score=float.MaxValue;
                foreach(var b in w.Beasts)
                {
                    var delta=b.Pos-p.Pos;
                    delta.y=0;
                    float d=delta.magnitude;
                    if(d>WorldQuery.AttackReach) continue;
                    float facing=d<GameRules.Current.Combat.NearArc?1:Vector3.Dot(delta,forward)/d;
                    if(facing<GameRules.Current.Combat.AttackArc || d-facing>=score) continue;
                    score=d-facing;
                    target=b;
                }
            }
            bool inReach=target!=null && Farm.Near(target.Pos,p.Pos,WorldQuery.AttackReach);
            if(target!=null && target.Id==beastId && target.Kind==BeastKind.Leviathan)
            {
                // A blade may be six metres out from the body. Trust the player's
                // picking ray at the point of contact, even on a moving guest rig.
                bool blade=point!=Vector3.zero && Farm.Near(point,target.Pos,GameRules.Current.Combat.SicklePointReach) &&
                    (point-p.Pos-Vector3.up*1.5f).sqrMagnitude<=WorldQuery.AttackReach*WorldQuery.AttackReach;
                inReach=blade || Farm.Near(target.Pos,p.Pos,GameRules.Current.Combat.GiantBodyReach);
            }
            if(!inReach) return target==null?Loc.Get("Combat.Swing"):Loc.Get("Action.MoveCloser");
            ok=true;
            string name=FarmCommands.Name(target.Kind);
            if(!act) return name+"    "+target.Hp+Loc.Get("Simple.Of")+target.MaxHp;
            p.AttackCd=GameRules.Current.Combat.SickleCooldown;
            int before=target.Hp;
            int extra=Damage(w,target,Power(p.Pack),p);
            int n=before-target.Hp;
            if(n==0)return target.Kind==BeastKind.Vacuum?Loc.Get("Combat.FilterGuard"):Loc.Get("Combat.Shield");
            if(target.Hp>0) return name+"  −"+n;
            return name+Loc.Get("Combat.Stopped")+(WorldQuery.Boss(target.Kind)?"":target.Kind==BeastKind.Mite?Loc.Get("Combat.Iron"):Loc.Get("Combat.Moon"))+PackEconomy.Overflow(extra);
        }

        internal static bool Exposed(Worker p)=>p.Hp>0&&!p.OnBus&&!p.Flying&&!p.Tractor&&
            p.RailSeat==0&&!RescueLines.Guided(p);

        internal static void Behave(WorldState w,Beast b,float dt)
        {
            b.Hurt=Mathf.Max(0,b.Hurt-dt);
            if(TrainIncursions.InTransit(w,b,dt))
            {
                b.Storm=null;
                return;
            }
            b.Timer=Mathf.Max(0,b.Timer-dt);
            if(b.Intent==Intent.Windup)
            {
                if(b.Kind==BeastKind.Vacuum) VacuumCombat.Tick(w,b,dt);
                else if(b.Timer<=0) Impact(w,b);
                return;
            }
            if(b.Kind==BeastKind.Leviathan && StormCombat.ContinueStorm(w,b,dt)) return;
            Worker prey=null;
            float d=float.MaxValue;
            foreach(var p in w.Workers)
            {
                if(!Exposed(p)) continue;
                float sq=Farm.DistanceSq(b.Pos,p.Pos);
                if(sq>=d||w.Incursion>0&&!FarmRaid.Visible(w,b.Pos,p.Pos,sq)) continue;
                d=sq;
                prey=p;
            }
            if(prey==null)
            {
                if(w.Incursion>0)FarmRaid.Seek(w,b,dt);
                return;
            }
            if(b.Intent is Intent.Ravage or Intent.Plunder)
            {
                b.Intent=Intent.Hunt;
                if(b.RaidTarget!=FarmRaid.WarehouseTarget)b.RaidTarget=0;
                b.Timer=b.Radius=0;
            }
            var ground=prey.Pos;
            ground.y=0;
            var approach=OutsideHouse(ground);
            var delta=ground-b.Pos;
            b.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            bool late=b.Hp*2<=b.MaxHp;
            var kind = GameRules.Current.Combat.Enemy((int)b.Kind);
            var phase = b.Kind==BeastKind.Vacuum ? VacuumCombat.Pattern(b) : late ? kind.Late : kind.Early;
            if(b.Kind==BeastKind.Leviathan && b.Storm.Pending && b.Timer<=GameRules.Current.Combat.StormReady &&
                d<=GameRules.Current.Combat.StormReach*GameRules.Current.Combat.StormReach && Route(b.Pos,approach)==approach)
            {
                StormCombat.StartStorm(b);
                return;
            }
            if(b.Timer>0)
            {
                if (b.Timer < phase.ManeuverWindow && (b.Kind != BeastKind.Mite || d < kind.ManeuverDistanceSq))
                    Manoeuvre(w,b,approach,phase.ManeuverSpeed,kind.ManeuverSide,dt,d < kind.ManeuverDistanceSq ? kind.Retreat : kind.Advance);
                return;
            }
            b.Intent=Intent.Hunt;
            float range = phase.Range, speed = phase.Speed;
            if(d>range*range || Route(b.Pos,approach)!=approach)
            {
                float rhythm=Mathf.Sin(w.Time*GameRules.Current.Combat.RhythmFrequency+b.Id*2.2f);
                speed *= 1 + kind.Rhythm * rhythm;
                float side = b.Kind == BeastKind.Mite ? kind.Side * rhythm : kind.Side;
                Manoeuvre(w,b,approach,speed,side,dt,1);
                return;
            }
            b.Intent=Intent.Windup;
            b.Aim=ground;
            b.Radius = phase.Radius;
            b.Timer = phase.Windup;
            switch(b.Kind)
            {
                case BeastKind.Vacuum:
                    b.Aim=b.Pos;
                    b.Timer+=VacuumCombat.Duration(b);
                    break;
                case BeastKind.Bell:
                    b.Aim=b.Pos;
                    break;
                case BeastKind.Reaper:

                    var dir=delta.sqrMagnitude<.04f?Vector3.forward:delta.normalized;
                    var end=Vector3.ClampMagnitude(ground+dir*GameRules.Current.Combat.ReaperOverrun,IslandPlots.Radius-.5f);
                    b.Aim=Route(approach,end)==end?OutsideHouse(end):approach;
                    break;
                case BeastKind.Leviathan:
                    // Wide landing shock at close range, then a long sweeping rush.
                    // Radius is preserved during recovery and identifies the last move.
                    if(d<=GameRules.Current.Combat.StompDistance*GameRules.Current.Combat.StompDistance && b.Radius<3)
                    {
                        b.Aim=b.Pos;
                        b.Radius=late?GameRules.Current.Combat.LateStompRadius:GameRules.Current.Combat.StompRadius;
                        b.Timer=late?GameRules.Current.Combat.LateStompTime:GameRules.Current.Combat.StompTime;
                    }
                    else
                    {
                        var heading=delta.sqrMagnitude<.04f?Vector3.back:delta.normalized;
                        var landing=Vector3.ClampMagnitude(ground+heading*GameRules.Current.Combat.GiantOverrun,IslandPlots.Radius-.5f);
                        b.Aim=Route(approach,landing)==landing?OutsideHouse(landing):approach;

                    }
                    break;
            }
        }

        // Steering uses only replicated data. Avoid packs stacking on a single player,
        // alternate left/right flanks by id, and keep the last charge telegraph fixed.
        static void Manoeuvre(WorldState w,Beast b,Vector3 goal,float speed,float side,float dt,float approach)
        {
            var corner=Route(b.Pos,goal);
            if(corner!=goal)
            {
                b.Pos=Vector3.MoveTowards(b.Pos,corner,speed*dt);
                return;
            }
            var forward=(goal-b.Pos).normalized;
            if(forward==Vector3.zero) forward=Vector3.forward;
            var right=new Vector3(forward.z,0,-forward.x);
            var move=forward*approach+right*((b.Id&1)==0?side:-side);
            foreach(var other in w.Beasts)
            {
                if(other==b) continue;
                var away=b.Pos-other.Pos;
                float dist=away.magnitude;
                if(dist<GameRules.Current.Combat.CrowdRadius) move+=away.normalized*(GameRules.Current.Combat.CrowdRadius-dist)*GameRules.Current.Combat.CrowdForce;
            }
            var next=Vector3.ClampMagnitude(b.Pos+move.normalized*(speed*dt),IslandPlots.Radius-.5f);
            if(OutsideHouse(next)!=next)
                next=Vector3.MoveTowards(b.Pos,goal,speed*dt);
            b.Pos=OutsideHouse(next);
        }

        internal const float Left=5f, Right=12f, Bottom=-1f, Top=7.5f;

        // The path boundary includes extra clearance around walls and the porch.
        // A player at the door can be just inside that margin. Route to the closest
        // accessible point while still testing impact against their real position.
        static Vector3 OutsideHouse(Vector3 p)
        {
            if(p.x<=Left || p.x>=Right || p.z<=Bottom || p.z>=Top) return p;
            float dx=Mathf.Min(p.x-Left,Right-p.x);
            float dz=Mathf.Min(p.z-Bottom,Top-p.z);
            if(dx<dz) p.x=p.x-Left<Right-p.x ? Left:Right;
            else p.z=p.z-Bottom<Top-p.z ? Bottom:Top;
            return p;
        }

        // The farmhouse is the main solid obstacle. Pick a visible corner when
        // the segment crosses the building instead of walking through the walls.
        internal static Vector3 Route(Vector3 a,Vector3 goal)
        {
            const float left=Left, right=Right, low=Bottom, high=Top;
            if((a.x<=left&&goal.x<=left)||(a.x>=right&&goal.x>=right)||
               (a.z<=low&&goal.z<=low)||(a.z>=high&&goal.z>=high)) return goal;
            // Move around the short side when approaching from north or south.
            float x=goal.x<=left?left:goal.x>=right?right:a.x<8.5f?left:right;
            float z=goal.z<=low?low:goal.z>=high?high:a.z<3.25f?low:high;
            if(a.z>=high && a.x>left && a.x<right) return new Vector3(x,0,high);
            if(a.z<=low && a.x>left && a.x<right) return new Vector3(x,0,low);
            if(a.x<=left && a.z>low && a.z<high) return new Vector3(left,0,z);
            if(a.x>=right && a.z>low && a.z<high) return new Vector3(right,0,z);
            if(a.x<=left && goal.x>=right) return new Vector3(right,0,a.z>=high?high:low);
            if(a.x>=right && goal.x<=left) return new Vector3(left,0,a.z>=high?high:low);
            if(a.z>=high && goal.z<=low) return new Vector3(a.x<=left?left:right,0,low);
            if(a.z<=low && goal.z>=high) return new Vector3(a.x<=left?left:right,0,high);
            return goal;
        }

        static void Impact(WorldState w,Beast b)
        {
            bool giant=b.Kind==BeastKind.Leviathan;
            bool rush=b.Kind==BeastKind.Reaper || (giant && (b.Aim-b.Pos).sqrMagnitude>.1f);
            var kind = GameRules.Current.Combat.Enemy((int)b.Kind);
            int damage = rush ? kind.RushDamage : kind.Damage;
            foreach(var p in w.Workers)
            {
                if(!Exposed(p) || p.HurtCd>0) continue;
                var at=b.Aim;
                if(rush)
                {
                    Vector3 line=b.Aim-b.Pos;
                    float f=Vector3.Dot(p.Pos-b.Pos,line)/Mathf.Max(.001f,line.sqrMagnitude);
                    at=b.Pos+Mathf.Clamp01(f)*line;
                }
                if(!Farm.Near(p.Pos,at,b.Radius)) continue;
                HitWorker(w,p,damage);
            }
            if(rush || b.Kind==BeastKind.Mite) b.Pos=OutsideHouse(b.Aim);
            b.Intent=Intent.Recover;
            if(giant) (b.Storm??=new LeviathanStorm()).Pending=true;
            b.Timer=(b.Hp*2<=b.MaxHp ? kind.Late : kind.Early).Recovery;
        }

        internal static void HitWorker(WorldState w,Worker p,int damage)
        {
            p.Hp=Mathf.Max(0,p.Hp-damage);
            p.HurtCd=GameRules.Current.Combat.Invulnerability;
            if(p.Hp!=0) return;
            FarmObject.Release(w,p);
            p.Respawn=GameRules.Current.Combat.RespawnTime;
        }

        [ServerRpc]
        internal static RpcResult Attack(RpcContext ctx, int beastId, UnityEngine.Vector3 point)
        {
            string message = Strike(ctx.World, ctx.Player, beastId, point, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
