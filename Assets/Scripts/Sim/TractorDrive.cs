using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // Steering is integrated on the owning peer. The replicated worker pose
    // carries the visible turn and somersault. Heading never includes trick spin.
    public sealed class TractorDrive
    {
        public float Speed {get;private set;}
        public float Steer {get;private set;}
        public float Slip {get;private set;}
        public float Heading {get;private set;}
        public float Impact {get;private set;}
        public float Bounce {get;private set;}
        public bool Flying=>duration>0;
        public bool Sliding=>!Flying && Abs(Slip)>18 && Abs(Speed)>3.35f;

        float drift, cross, cooldown, timer, duration, height, takeoff, direction;
        int turns, last;
        bool flip, clipped;
        TractorTrick pending;

        public TractorDrive(float yaw) { Heading=yaw; }

        public TractorTrick Step(Worker p,float seconds,int throttle,int turn,bool boost,
            bool brake,bool hop,Func<Vector3,float,bool> road)
        {
            Impact=0;
            Bounce=MoveTowards(Bounce,0,seconds*4.3f);
            cooldown=Max(0,cooldown-seconds);
            cross=Max(0,cross-seconds);
            if(hop && !Flying && cooldown<=0)
            {
                takeoff=Abs(Speed);
                float power=Clamp01(takeoff/14.8f);
                timer=0;
                turns=turn*(Sliding&&takeoff>6.25f?2:1);
                flip=boost && Abs(turns)<2;
                direction=Heading-Slip;
                clipped=false;
                height=1.29f+1.14f*power+(flip?.36f:0);
                duration=.81f+.28f*power+(turns*turns>1?.22f:0);
                pending=takeoff<2.3f?TractorTrick.None:
                    Abs(turns)==2?TractorTrick.DoubleSpin:
                    flip?turns!=0?TractorTrick.Corkscrew:TractorTrick.Flip:
                    turns!=0?TractorTrick.Spin:TractorTrick.Hop;
            }
            var result=TractorTrick.None;
            // At top speed each sweep advances at most 20 cm.
            int n=Max(1,CeilToInt(seconds*90));
            float dt=seconds/n;
            for(int i=0;i<n;i++)
            {
                bool air=Flying;
                float yaw=Heading;
                if(!air)
                {
                    float target=throttle<0?-6.9f:throttle>0?(boost?16.3f:10.8f):0;
                    if(brake) target=turn==0?0:Clamp(target,-5,9.6f);
                    float accel=brake&&turn==0?26:Speed*target<0?21:target==0?6.1f:boost?13.4f:9.6f;
                    Speed=MoveTowards(Speed,target,dt*accel);
                    Steer=MoveTowards(Steer,turn,dt*(brake?8.6f:6.1f));
                    float roll=Clamp01(Abs(Speed)/3.2f);
                    float arc=brake?177f:Lerp(122,79,Clamp01(Abs(Speed)/14));
                    yaw=Repeat(Heading+dt*Steer*Sign(Speed)*roll*arc,360);
                    float skid=Steer*Sign(Speed)*roll*(brake?52f:4.1f*Clamp01(Abs(Speed)/12));
                    Slip=MoveTowards(Slip,skid,dt*(brake?183:118));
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
                    if(Abs(Speed)>2.1f)
                    {
                        Impact=Max(Impact,Clamp01(Abs(Speed)/11));
                        result=TractorTrick.Bump;
                    }
                    clipped=true;
                    Speed=Abs(Speed)>2.1f?-Speed*.19f:0;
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
                        cross=.96f;
                        drift+=dt;
                        if(drift>=.357f)
                        {
                            drift-=.357f;
                            if(result==TractorTrick.None) result=TractorTrick.Drift;
                        }
                    }
                    else drift=Max(0,drift-1.2f*dt);
                    continue;
                }
                timer+=dt;
                float u=Clamp01(timer/duration);
                float progress=.31f*u+.69f*SmoothStep(0,1,u);
                p.Pos.y=height*4*u*(1-u);
                p.Yaw=Repeat(Heading+turns*360*progress,360);
                p.Pitch=DeltaAngle(0,flip?-360*progress:-13*Sin(u*PI*2));
                Steer=MoveTowards(Steer,0,3*dt);
                Slip=MoveTowards(Slip,0,39*dt);
                if(u<1) continue;
                duration=0;
                p.Yaw=Heading;
                p.Pitch=0;
                cooldown=.45f;
                Bounce=Clamp(.39f+takeoff*.05f,.39f,1);
                if(!clipped) result=pending;
                drift=0;
            }
            return result;
        }
    }
}
