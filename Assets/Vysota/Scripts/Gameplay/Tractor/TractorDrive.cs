using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // Steering is integrated on the owning peer. The replicated worker pose
    // carries the visible turn and somersault. Heading never includes trick spin.
    public sealed class TractorDrive
    {
        public const float FrontLock=31;
        public float Speed {get;private set;}
        public float Steer {get;private set;}
        public float Slip {get;private set;}
        public float Heading {get;private set;}
        public float Impact {get;private set;}
        public float Bounce {get;private set;}
        public bool Flying=>duration>0;
        public bool Sliding=>!Flying && Abs(Slip)>GameRules.Current.Transport.TractorSlideAngle && Abs(Speed)>GameRules.Current.Transport.TractorSlideSpeed;

        float drift, cross, cooldown, timer, duration, height, takeoff, direction;
        int turns, last;
        bool flip, clipped;
        TractorTrick pending;

        public TractorDrive(float yaw) { Heading=yaw; }

        public TractorTrick Step(Worker p,float seconds,int throttle,int turn,bool boost,
            bool brake,bool hop,Func<Vector3,float,bool> road,WorldState world=null)
        {
            var works=world?.Works;
            bool working=works!=null&&works.Lowered;
            bool docking=world!=null&&throttle<0&&Machinery.Bay(world,p,out _)!=null;
            if(working){boost=false;hop=false;}
            Impact=0;
            Bounce=MoveTowards(Bounce,0,seconds*4.3f);
            cooldown=Max(0,cooldown-seconds);
            cross=Max(0,cross-seconds);
            if(hop && !Flying && cooldown<=0)
            {
                takeoff=Abs(Speed);
                float power=Clamp01(takeoff/GameRules.Current.Transport.JumpPowerSpeed);
                timer=0;
                turns=turn*(Sliding&&takeoff>GameRules.Current.Transport.DoubleSpinSpeed?2:1);
                flip=boost && Abs(turns)<2;
                direction=Heading-Slip;
                clipped=false;
                height=GameRules.Current.Transport.TractorJumpHeight+GameRules.Current.Transport.PowerJumpHeight*power+(flip?GameRules.Current.Transport.FlipLift:0);
                duration=GameRules.Current.Transport.TractorJumpSeconds+GameRules.Current.Transport.PowerJumpTime*power+(turns*turns>1?GameRules.Current.Transport.SpinJumpTime:0);
                pending=takeoff<GameRules.Current.Transport.MinimumTrickSpeed?TractorTrick.None:
                    Abs(turns)==2?TractorTrick.DoubleSpin:
                    flip?turns!=0?TractorTrick.Corkscrew:TractorTrick.Flip:
                    turns!=0?TractorTrick.Spin:TractorTrick.Hop;
            }
            var result=TractorTrick.None;
            // At top speed each sweep advances at most 20 cm.
            int n=Max(1,CeilToInt(seconds*GameRules.Current.Transport.TractorIntegrationHz));
            float dt=seconds/n;
            for(int i=0;i<n;i++)
            {
                bool air=Flying;
                float yaw=Heading;
                if(!air)
                {
                    float target=throttle<0?-GameRules.Current.Transport.TractorReverse:throttle>0?(boost?GameRules.Current.Transport.TractorBoostSpeed:GameRules.Current.Transport.TractorSpeed):0;
                    if(brake) target=turn==0?0:Clamp(target,-GameRules.Current.Transport.TractorBrakeReverse,GameRules.Current.Transport.TractorBrakeSpeed);
                    if(working||docking)target=Clamp(target,-works.Speed,works.Speed);
                    else if(works!=null&&works.Installed(Kit.Motor)&&target>0)target*=1.19f;
                    float accel=brake&&turn==0?GameRules.Current.Transport.TractorBrakeAcceleration:Speed*target<0?GameRules.Current.Transport.TractorDirectionChange:target==0?GameRules.Current.Transport.TractorCoast:boost?GameRules.Current.Transport.TractorBoostAcceleration:GameRules.Current.Transport.TractorAcceleration;
                    Speed=MoveTowards(Speed,target,dt*accel);
                    Steer=MoveTowards(Steer,turn,dt*(brake?GameRules.Current.Transport.TractorBrakeSteering:GameRules.Current.Transport.TractorSteering));
                    float roll=Clamp01(Abs(Speed)/GameRules.Current.Transport.TractorSteerSpeed);
                    float arc=brake?GameRules.Current.Transport.TractorBrakeTurn:Lerp(GameRules.Current.Transport.TractorLowTurn,GameRules.Current.Transport.TractorHighTurn,Clamp01(Abs(Speed)/GameRules.Current.Transport.TractorTurnSpeed));
                    yaw=Repeat(Heading+dt*Steer*Sign(Speed)*roll*arc,360);
                    float skid=Steer*Sign(Speed)*roll*(brake?GameRules.Current.Transport.TractorBrakeSkid:GameRules.Current.Transport.TractorSkid*Clamp01(Abs(Speed)/GameRules.Current.Transport.TractorSkidSpeed));
                    Slip=MoveTowards(Slip,skid,dt*(brake?GameRules.Current.Transport.TractorBrakeSlipRate:GameRules.Current.Transport.TractorSlipRate));
                    if(working&&works.Assist&&turn==0&&Fieldwork.Guide(world,p.Pos,yaw,out float guide,out float error))
                    {
                        float targetYaw=guide+Sign(Speed)*Clamp(error*22,-13,13);
                        yaw=MoveTowardsAngle(yaw,targetYaw,dt*62);
                        Slip=MoveTowards(Slip,0,dt*120);
                    }
                    direction=yaw-Slip;
                }
                float a=direction*Deg2Rad;
                var next=p.Pos+new Vector3(Sin(a),0,Cos(a))*(Speed*dt);
                next.y=0;
                if(Abs(Speed)>.001f && (road==null || road(next,yaw)))
                {
                    p.Pos=next;
                    Heading=yaw;
                }
                else if(Abs(Speed)>.001f)
                {
                    if(Abs(Speed)>GameRules.Current.Transport.TractorImpactSpeed)
                    {
                        Impact=Max(Impact,Clamp01(Abs(Speed)/11));
                        result=TractorTrick.Bump;
                    }
                    clipped=true;
                    Speed=Abs(Speed)>GameRules.Current.Transport.TractorImpactSpeed?-Speed*GameRules.Current.Transport.CollisionRestitution:0;
                    Slip=0;
                }
                if(!air)
                {
                    p.Yaw=Heading;
                    p.Pitch=0;
                    if(Sliding && brake)
                    {
                        int side=Slip>0?1:-1;
                        if(cross>0 && side!=last)
                        {
                            result=TractorTrick.DriftSwitch;
                            drift=0;
                        }
                        last=side;
                        cross=GameRules.Current.Transport.SwitchInterval;
                        drift+=dt;
                        if(drift>=GameRules.Current.Transport.DriftInterval)
                        {
                            drift-=GameRules.Current.Transport.DriftInterval;
                            if(result==TractorTrick.None) result=TractorTrick.Drift;
                        }
                    }
                    else drift=Max(0,drift-GameRules.Current.Transport.DriftDecay*dt);
                    continue;
                }
                timer+=dt;
                float u=Clamp01(timer/duration);
                float progress=.31f*u+.69f*SmoothStep(0,1,u);
                p.Pos=new UnityEngine.Vector3(p.Pos.x,height*4*u*(1-u),p.Pos.z);
                p.Yaw=Repeat(Heading+turns*360*progress,360);
                p.Pitch=DeltaAngle(0,flip?-360*progress:-13*Sin(u*PI*2));
                Steer=MoveTowards(Steer,0,3*dt);
                Slip=MoveTowards(Slip,0,39*dt);
                if(u<1) continue;
                duration=0;
                p.Yaw=Heading;
                p.Pitch=0;
                cooldown=GameRules.Current.Transport.TractorJumpCooldown;
                Bounce=Clamp(.39f+takeoff*.05f,.39f,1);
                if(!clipped) result=pending;
                drift=0;
            }
            p.SteeringAngle=Steer*FrontLock-Slip*.81f;
            return result;
        }
    }
}
