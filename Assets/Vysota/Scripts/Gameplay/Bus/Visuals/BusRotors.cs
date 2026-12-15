using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.Dye;
using static Vysota.BusTrip;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        const float PodY=3.04f;
        const int Cream=0xefdbb3, Stripe=0xad3526;
        Transform nacelles;
        readonly Transform[] ducts=new Transform[4], props=new Transform[4];

        void BuildRotors()
        {
            nacelles=Part("Wind motors",stage,Shape(1720,"Roof spars",Spars));
            var shroud=Shape(1721,"Duct",Shroud);
            var propeller=Shape(1722,"Propeller",Propeller);
            for(int i=0;i<4;i++)
            {
                int x=i%2==0?-1:1,z=i<2?-1:1;
                ducts[i]=Part("Tilt ring",nacelles,shroud,V(x*PodX,PodY,z*PodZ));
                props[i]=Part("Rotor",ducts[i],propeller);
                // Opposite corners share the same blade pitch and direction.
                props[i].localScale=V(x*z,1,1);
            }
        }

        void DriveRotors(Transform vehicle,float tilt,float turns,bool distant)
        {
            if(!nacelles)BuildRotors();
            if(!nacelles.gameObject.activeSelf)nacelles.gameObject.SetActive(true);
            // The distant FBX has its headlights on -Z.
            var basis=distant?vehicle.rotation*Quaternion.Euler(0,180,0):vehicle.rotation;
            nacelles.SetPositionAndRotation(vehicle.position,basis);
            var axis=Quaternion.Euler(tilt,0,0);
            for(int i=0;i<4;i++)
            {
                ducts[i].localRotation=axis;
                props[i].localRotation=Quaternion.Euler(0,i*37+props[i].localScale.x*360*turns,0);
            }
        }

        void SkyRotors()
        {
            var buses=level.All<BusMotion>();
            if(buses.Length!=0&&buses[0].gameObject.activeInHierarchy)
                DriveRotors(buses[0].transform,24,clock*3.17f,true);
            else if(nacelles&&nacelles.gameObject.activeSelf)nacelles.gameObject.SetActive(false);
        }

        // Integral of smoothstep. A late snapshot reconstructs blade angle as well
        // as speed, without integrating deltas or adding network state.
        static float Ramp(float t,float span)
        {
            float u=Clamp01(t/span);
            return span*u*u*u*(1-.5f*u)+Max(0,t-span);
        }

        float FlightRotors(BusTrip run,float t)
        {
            float approach=Clamp01(t/run.Landing);
            float tilt=42*(1-SmoothStep(0,1,approach*2));
            tilt-=19*Sin(PI*InverseLerp(.43f,1-VerticalPhase,approach));
            float depart=InverseLerp(run.Takeoff,run.Duration,t);
            tilt+=46*SmoothStep(0,1,InverseLerp(VerticalPhase,.61f,depart));
            float braking=t-run.Landing,starting=t-run.Close;
            float spool=run.Takeoff-run.Close;
            float throttle=1-SmoothStep(0,1,braking/.92f)+SmoothStep(0,1,starting/spool);
            float powered=t-Ramp(braking,.92f)+Ramp(starting,spool);
            DriveRotors(coach,tilt,.32f*t+2.85f*powered,false);
            return throttle;
        }

        static void Spars(Weave m)
        {
            for(int z=-1;z<=1;z+=2)
            {
                float at=PodZ*z;
                m.Box(V(0,3.37f,at),V(3.04f,.19f,.48f),Slate);
                m.Box(V(0,3.48f,at),V(2.98f,.085f,.45f),Stripe);
                for(int x=-1;x<=1;x+=2)
                {
                    Vector3 Axle(float a)=>V(x*a,PodY,at);
                    m.Box(V(1.42f*x,3.18f,at),V(.26f,.45f,.36f),Iron);
                    m.Rod(Axle(1.44f),Axle(1.89f),.16f,.14f,Ink,12);
                    m.Rod(Axle(1.57f),Axle(1.71f),.184f,.184f,Brass,12);
                    for(int k=-1;k<=1;k+=2)
                        m.Rod(V(1.06f*x,3.34f,at+k*.67f),Axle(1.57f),.09f,.065f,Cream,8);
                    var tip=Axle(PodX+1.21f);
                    m.Box(tip,V(.078f,.143f,.34f),Ink);
                    m.Box(tip+V(.046f*x,0,0),V(.062f,.091f,.276f),x>0?Pool:Vermilion,220);
                }
            }
        }

        static void Shroud(Weave m)
        {
            // Open duct with a rolled inlet lip and a recessed, dark inner wall.
            const int sides=32;
            for(int i=0;i<sides;i++)
            {
                float a=i*2*PI/sides,b=(i+1)*2*PI/sides;
                void Band(float r,float y,float s,float h,int color)=>
                    m.Quad(Turn(a,r,y),Turn(a,s,h),Turn(b,s,h),Turn(b,r,y),color);
                Band(1.16f,-.174f,PodRadius,-.11f,Slate);
                Band(PodRadius,-.11f,PodRadius,.046f,Stripe);
                Band(PodRadius,.046f,PodRadius,.139f,Cream);
                Band(PodRadius,.139f,1.17f,.2f,Cream);
                Band(1.17f,.2f,1.082f,.2f,i%8<2?Stripe:Cream);
                Band(1.082f,.2f,1.04f,.127f,Iron);
                Band(1.04f,.127f,1.04f,-.174f,Ink);
                Band(1.04f,-.174f,1.16f,-.174f,i%8<2?Ochre:Tin);
                if(i%8==0)m.Rod(Turn(a,.18f,-.205f),Turn(a,1.09f,-.13f),.055f,.04f,Slate,7);
            }
            m.Rim(-.39f,-.29f,.168f,.251f,Stripe,12);
            m.Rim(-.29f,-.115f,.251f,.251f,Slate,12);
            m.Rim(-.115f,-.082f,.253f,.225f,Tin,12);
            m.Rim(-.416f,-.39f,.099f,.121f,Lamp,12,202);
        }

        static void Propeller(Weave m)
        {
            m.Rim(-.09f,.112f,.202f,.21f,Iron,12);
            m.Rim(.112f,.215f,.21f,.143f,Stripe,12);
            m.Rim(.215f,.263f,.143f,.072f,Cream,12);
            for(int i=0;i<3;i++)
            {
                var angle=Quaternion.Euler(0,120*i,0);
                Vector3 Blade(float x,float z)=>angle*V(x,.013f+.31f*z,z);
                void Panel(float x,float start,float end,float y,float lo,float hi,int color)=>
                    m.Quad(Blade(x,start),Blade(x,end),Blade(y,hi),Blade(y,lo),color,0,true);
                Panel(.133f,-.07f,.07f,.62f,-.144f,.118f,0x3d5156);
                Panel(.62f,-.144f,.118f,.86f,-.097f,.177f,0x51686b);
                Panel(.86f,-.097f,.177f,.976f,-.027f,.202f,Ochre);
            }
        }
    }
}
