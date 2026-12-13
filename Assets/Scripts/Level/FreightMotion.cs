using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        readonly Transform[] exhaustPuffs=new Transform[6];
        Transform freightFan, freightBeacon, freightWarning, freightSiren;
        const int AlarmRed=0xff321a;

        Transform FreightJoint(string label,V center)
        {
            Transform part=Group(label);
            part.SetParent(train,false);
            part.localPosition=center;
            return part;
        }

        void FreightAnimations()
        {
            for(int i=0;i<6;i++)
            {
                V axis=Circle(i*PI/3), across=Circle(i*PI/3+PI/2);
                V tip=axis*.607f;
                m.Face(axis*.094f,tip,tip+across*.182f+V.up*.033f,across*.07f+V.up*.026f,Tin);
            }
            m.Ring(V.down*.026f,V.up*.034f,.19f,.157f,8,Steelwork);
            freightFan=FreightJoint("Вентилятор охлаждения",FanHub);

            V face=V.forward*.126f, up=V.up*.124f;
            for(int s=-1;s<=1;s+=2)
                m.Box(face*s,At(.148f,.103f,.047f),Reflector,Grain,1);
            freightBeacon=FreightJoint("Вращающийся проблесковый маяк",Beacon+V.up*.075f);

            m.Ring(-up,up,.169f,.115f,8,AlarmRed,Grain,true,0,1);
            for(int j=0;j<4;j++)
            {
                V u=Circle(j*PI*.5f);
                m.Triangle(up*.56f,u*.574f,-up*.56f,AlarmRed,Grain,0,1);
                m.Triangle(V.up*.265f,u*.123f,-up*.17f,Reflector,Grain,0,1);
            }
            freightSiren=FreightJoint("Сигнал тревоги",Beacon+V.up*.086f);

            for(int s=-1;s<=1;s+=2)
            {
                // Glowing red windows sit just behind the silhouettes and window bars.
                m.Box(At(3.092f,3.226f,s*1.264f),At(1.477f,.714f,.003f),AlarmRed,Grain,1);
                m.Box(At(4.183f,3.208f,.575f*s),At(.004f,.758f,.948f),AlarmRed,Grain,1);
                m.Box(At(5.94f,1.399f,.899f*s),At(.088f,.116f,.215f),AlarmRed,Grain,1);
                m.Box(At(-5.968f,2.445f,.634f*s),At(.11f,.193f,.226f),AlarmRed,Grain,1);
                // The emergency circuit runs the full length of the consist.
                for(int k=0;k<4;k++)
                {
                    float x=k==0?0:k==1?FlatCenter:k==2?TankCenter:BoxCenter;
                    for(int j=-1;j<=1;j+=2)
                        m.Box(At(x+3.51f*j,1.138f,1.344f*s),At(.574f,.102f,.036f),AlarmRed,Grain,1);
                }
            }
            freightWarning=FreightJoint("Аварийная цепь",V.zero);
            freightWarning.gameObject.SetActive(false);
            freightSiren.gameObject.SetActive(false);

            // Fixed pool, no particles or allocations per tick. Stack soot is denser at the mouth.
            for(int i=0;i<exhaustPuffs.Length;i++)
            {
                int color=i%2==0?0x555859:0x68676a;
                m.Bulb(V.zero,At(1,.95f,.87f),color,6,Rock,0);
                m.Bulb(At(.46f,.38f,.05f),At(.73f,.64f,.62f),color,5,Rock,0);
                exhaustPuffs[i]=FreightJoint("Дизельный дым "+i,Exhaust);
            }
            FreightDetails(0,0,false);
        }

        // Motion along the railway is owned by FarmLevel.Tick. This updates only local joints.
        void FreightDetails(float seconds,float signedSpeed,bool alarm)
        {
            if(!train || !train.gameObject.activeSelf) return;
            float throttle=Clamp01(Abs(signedSpeed)/17f);
            freightFan.localRotation=Quaternion.Euler(0,seconds*421f,0);
            freightBeacon.localRotation=Quaternion.Euler(0,seconds*274f,0);
            bool flash=alarm && Repeat(seconds,.87f)<.47f;
            if(freightWarning.gameObject.activeSelf!=flash) freightWarning.gameObject.SetActive(flash);
            if(freightSiren.gameObject.activeSelf!=alarm) freightSiren.gameObject.SetActive(alarm);
            if(alarm)
            {
                freightSiren.localRotation=Quaternion.Euler(0,seconds*233f,0);
                freightSiren.localScale=V.one*(flash?1f:.67f);
            }
            float drift=Clamp(-signedSpeed*.53f-1.32f,-11f,3.64f);
            for(int i=0;i<exhaustPuffs.Length;i++)
            {
                float age=Repeat(seconds*.58f+i/(float)exhaustPuffs.Length,1);
                float radius=(.138f+.609f*age)*(.72f+.438f*throttle)
                    *SmoothStep(0,1,Clamp01((1-age)*3.55f));
                Transform puff=exhaustPuffs[i];
                puff.localPosition=Exhaust+At(drift*age*age,
                    age*(2.856f+throttle*.55f),.275f*age*Sin(seconds*1.34f+i*1.23f));
                puff.localScale=At(radius*(1+throttle*.63f),radius,radius);
                puff.localRotation=Quaternion.Euler(0,i*60+seconds*29f,0);
            }
        }
    }
}
