using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // The host and the view sample the same clock. A snapshot needs only the
    // regular beast health, facing, radius, intent and remaining time.
    public static class VacuumCombat
    {
        static CombatRules Rules=>GameRules.Current.Combat;
        static EnemyDefinition Machine=>Rules.Enemy((int)BeastKind.Vacuum);
        public static int Phase(Beast b)=>b.Hp*3>b.MaxHp*2?1:b.Hp*3>b.MaxHp?2:3;
        public static EnemyPhase Pattern(Beast b)=>Phase(b) switch
        {
            1=>Machine.Early, 2=>Rules.VacuumBlast, _=>Machine.Late
        };
        public static float Duration(Beast b)=>Phase(b) switch
        {
            1=>0, 2=>Rules.VacuumWave, _=>Rules.VacuumSpin
        };

        // Never change a live warning under a player's feet. A coordinated
        // group can push through one threshold as soon as the motor stops.
        internal static int FloorHp(Beast b)
        {
            if(b.Intent is Intent.Withdraw or Intent.Board)return 0;
            int edge=b.MaxHp*(3-Phase(b))/3;
            return b.Intent is Intent.Hunt or Intent.Windup ? edge+1 : edge;
        }

        public static bool Overheated(Beast b)=>b.Intent==Intent.Recover&&Phase(b)==3;
        public static bool Guarded(Beast b)=>b.Hp>0&&b.Hp==FloorHp(b);
        public static float Warning(Beast b)=>Max(0,b.Timer-Duration(b));
        public static float Charge(Beast b)=>Clamp01(1-Warning(b)/Pattern(b).Windup);
        public static float WaveRadius(Beast b)=>b.Radius*Clamp01(1-b.Timer/Rules.VacuumWave);
        public static float JetYaw(Beast b)=>b.Yaw+180*Clamp01(1-b.Timer/Rules.VacuumSpin);
        public static float Spread(Beast b)=>Phase(b)==1?Rules.VacuumCone:Rules.VacuumJet;
        public static string Hint(Beast b)=>Overheated(b)?
            Loc.Format("Combat.StrikeFilter",Rules.VacuumBonus):Loc.Get(Phase(b) switch
        {
            1=>"Combat.AvoidSuction", 2=>"Combat.JumpWave", _=>"Combat.BetweenJets"
        });

        static bool InSector(Beast b,Vector3 delta)
        {
            float distance=delta.magnitude;
            if(distance>b.Radius)return false;
            float yaw=(Phase(b)==1?b.Yaw:JetYaw(b))*Deg2Rad;
            float projection=delta.x*Sin(yaw)+delta.z*Cos(yaw);
            if(Phase(b)==3)projection=Abs(projection);
            return projection>=distance*Cos(Spread(b)*Deg2Rad);
        }

        // Movement belongs to the owner's CharacterController, including on
        // guests. Keep collision and island-edge handling in the usual Move.
        public static Vector3 Pull(WorldState w,Worker p,float dt)
        {
            foreach(var b in w.Beasts)
            {
                if(b.Kind!=BeastKind.Vacuum||b.Intent!=Intent.Windup||Phase(b)!=1)continue;
                Vector3 delta=p.Pos-b.Pos;
                delta.y=0;
                float free=delta.magnitude-Rules.VacuumStop;
                if(free<=0||!InSector(b,delta)||!FarmRaid.Visible(w,b.Pos,p.Pos,delta.sqrMagnitude))continue;
                return -delta.normalized*Min(free,dt*Rules.VacuumPull*Charge(b));
            }
            return Vector3.zero;
        }

        internal static void Tick(WorldState w,Beast b,float dt)
        {
            if(Warning(b)>0)return;
            int phase=Phase(b);
            foreach(var p in w.Workers)
            {
                if(!Combat.Exposed(p)||p.HurtCd>0)continue;
                Vector3 delta=p.Pos-b.Pos;
                delta.y=0;
                if(phase==2)
                {
                    float r=WaveRadius(b);
                    // Include the front swept since the previous simulation step.
                    float previous=r-dt*b.Radius/Rules.VacuumWave;
                    float distance=delta.magnitude;
                    if(p.Pos.y-b.Pos.y>Rules.VacuumHeight || distance>r+Rules.VacuumBand ||
                       distance<previous-Rules.VacuumBand)continue;
                }
                else if(!InSector(b,delta))continue;
                if(FarmRaid.Visible(w,b.Pos,p.Pos,delta.sqrMagnitude))
                    Combat.HitWorker(w,p,phase==3?Machine.RushDamage:Machine.Damage);
            }
            if(b.Timer>0)return;
            b.Intent=Intent.Recover;
            b.Timer=Pattern(b).Recovery;
        }
    }
}
