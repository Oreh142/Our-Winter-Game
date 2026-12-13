using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        void Wire(V a,V b,float sag,float width=.037f)
        {
            V previous=a;
            int segments=CeilToInt((b-a).magnitude/2)+3;
            for(int i=1;i<=segments;i++)
            {
                float t=i/(float)segments;
                V p=V.Lerp(a,b,t)-V.up*(sag*4*t*(1-t));
                m.Beam(previous,p,width,Coal);
                previous=p;
            }
        }

        void CableMast(V p)
        {
            m.Beam(p,p+V.up*6,.21f,0x685543,Timber);
            m.Beam(p+V.up*5.14f,p+V.up*5.14f+V.back*3.4f,.105f,Coal);
            m.Beam(p+V.up*4,p+V.up*5.17f+V.back*1.84f,.08f,Coal);
            m.Beam(p+V.up*5.88f,p+V.up*5.17f+V.back*3.20f,.045f,Coal);
            for(int i=0;i<3;i++)
            {
                V q=p+At(0,5.16f,-2.1f-i*.56f);
                m.Ring(q-V.up*.14f,q+V.up*.11f,.09f,.09f,5,White);
            }
        }

        void Crate(V p,float size)
        {
            V w=V.right*size*.5f, h=V.up*size, f=V.forward*size*.5f;
            m.Box(p+h*.5f,V.one*size,0xb28250,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(p+w*s+h*.5f,At(.088f,size+.08f,size+.032f),Bark,Timber);
                m.Box(p+h*(s<0?.054f:.945f),At(size,.077f,size+.038f),0x9a6739,Timber);
            }
            m.Beam(p-w-f,p+w+h-f,.089f,0x86512d);
            m.Beam(p-w+h-f,p+w-f,.089f,0x86512d);
        }

        void Station()
        {
            // The train is the payout clock. Keep its entire path behind physical fencing.
            m.Box(At(0,.012f,17),At(30,.214f,3.04f),0x97795b,Timber);
            Solid("Платформа",At(0,.012f,17),At(30,.214f,3.04f));
            m.Box(At(0,.13f,15.67f),At(30,.034f,.20f),White);
            for(int i=-13;i<=13;i++)
                m.Box(At(i*1.12f,.136f,18.10f),At(.68f,.034f,.18f),Gold);
            Shade(0,17,20,2.2f);
            Shade(8.5f,15.1f,6,2);
            // Red parcel chute with brass hatch and illuminated acceptance lamp.
            V p=At(0,.12f,17);
            depot=Solid("Depot",At(0,.86f,17),At(1.30f,1.7f,1.30f));
            m.Box(p+V.up*.69f,At(1.2f,1.38f,1.2f),Red,Zinc);
            m.Box(p+V.up*.136f,At(1.29f,.28f,1.27f),Bark,Timber);
            m.Box(p+V.up*1.39f,At(1.34f,.14f,1.3f),0x873f2b);
            m.Box(p+At(0,1.04f,-.602f),At(1.045f,.39f,.058f),0xf0bc6a);
            m.Box(p+At(0,1.04f,-.63f),At(.93f,.275f,.038f),Coal);
            m.Box(p+At(0,.87f,-.72f),At(1.04f,.07f,.28f),Gold);
            m.Box(p+At(0,.52f,-.620f),At(1.12f,.42f,.061f),0x8b392c);
            Label(p+At(0,.52f,-.661f),"ПОЧТА",.94f,White,.65f);
            m.Box(p+At(.47f,1.53f,-.43f),At(.18f,.16f,.18f),Coal);
            m.Ring(p+At(.47f,1.6f,-.43f),p+At(.47f,1.76f,-.43f),.085f,.077f,7,Lamp,Grain,true,0,1);

            V booth=At(9.15f,.13f,17.2f);
            Solid("Касса",booth+V.up*1.38f,At(4.78f,2.76f,2.35f));
            Gable(booth,4.8f,2.36f,2.84f,.89f,0xbda570,Teal);
            Window(booth+At(1.22f,1.47f,-1.19f),0,true);
            m.Box(booth+At(-.87f,1.45f,-1.22f),At(1.57f,1.46f,.13f),Teal);
            m.Box(booth+At(-.87f,1.45f,-1.29f),At(1.32f,1.21f,.11f),Lamp,Grain,.77f);
            for(int j=-3;j<=3;j++)
                m.Box(booth+At(-.87f+.175f*j,1.45f,-1.38f),At(.03f,1.20f,.06f),Coal);
            m.Box(booth+At(-.87f,.9f,-1.46f),At(1.74f,.109f,.5f),Bark,Timber);
            m.Box(booth+At(0,3.16f,-1.65f),At(4.85f,.99f,.21f),White);
            m.Box(booth+At(0,3.16f,-1.74f),At(4.7f,.87f,.13f),Teal);
            Label(booth+At(0,3.16f,-1.82f),"ВЫСОТА 17",3.8f,White,.67f);
            for(int i=-1;i<=1;i+=2)
                Lantern(booth+At(i*2.18f,2.33f,-1.5f));

            for(int i=0;i<3;i++)
            {
                m.Box(At(-6.85f,.69f+i*.17f,17.48f+.049f*i),At(3.2f,.147f,.10f),Teal,Timber);
                m.Box(At(-6.85f,.55f,17.36f-i*.17f),At(3.2f,.10f,.15f),Teal,Timber);
            }
            for(int i=-1;i<=1;i+=2)
            {
                m.Box(At(-6.85f+i*1.27f,.31f,17.22f),At(.13f,.45f,.44f),Coal);
                m.Beam(At(-6.85f+i*1.27f,.46f,17.39f),At(-6.85f+i*1.27f,1.13f,17.61f),.092f,Coal);
            }
            Solid("Скамейка",At(-6.85f,.57f,17.29f),At(3.2f,.89f,.66f));
            for(int j=0;j<3;j++) Crate(At(2.3f+j*.90f,.13f,17.63f),.84f);
            Crate(At(3.2f,1.02f,17.63f),.76f);
            Solid("Тара",At(3.2f,.86f,17.63f),At(2.66f,1.49f,.90f));
            for(int s=-1;s<=1;s+=2)
            {
                V mast=At(s*3.72f,.12f,18.14f);
                m.Beam(mast,mast+V.up*3.87f,.11f,Coal);
                m.Beam(mast+V.up*3.87f,mast+At(0,3.87f,-1.11f),.094f,Coal);
                m.Beam(mast+V.up*3.39f,mast+At(0,3.87f,-.92f),.065f,Coal);
                Lantern(mast+At(0,3.67f,-1));
                Solid("Фонарь",mast+V.up*1.9f,At(.15f,3.85f,.15f));
            }

            // Cable railway runs all the way to the neighbouring islands.
            m.Box(At(0,-.23f,20.7f),At(300,.44f,2.44f),Coal);
            for(int i=-150;i<=150;i++)
                m.Box(At(i,.038f,20.7f),At(.24f,.14f,2.72f),Bark,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(At(0,.163f,20.7f+s*.79f),At(300,.13f,.12f),Tin);
                m.Box(At(0,-.56f,20.7f+s*1.16f),At(300,.52f,.31f),0x49392f);
                for(int i=-36;i<36;i++)
                    m.Beam(At(i*3.5f,-.69f,20.7f+s*1.15f),At((i+1)*3.5f,-.11f,20.7f+s*1.15f),.11f,Bark);
            }
            for(int i=-6;i<6;i++)
            {
                V mast=At(i*18+9,0,23.16f);
                CableMast(mast);
                if(i<5)
                {
                    V anchor=mast+At(0,5.05f,-2.66f);
                    Wire(anchor,anchor+V.right*18,.44f);
                    Wire(anchor+V.forward,anchor+V.forward+V.right*18,.44f);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float z=s==1?22.65f:18.75f;
                for(int j=-12;j<=12;j++)
                {
                    m.Box(At(j*2,.51f,z),At(.11f,1.01f,.11f),j%2==0?White:Coal);
                    m.Box(At(j*2,.88f,z),At(.14f,.21f,.13f),Red);
                }
                for(int j=0;j<2;j++) m.Box(At(0,.38f+j*.40f,z),At(48,.063f,.063f),Coal);
            }
            Solid("Путевое ограждение",At(0,.51f,20.7f),At(49.4f,1.1f,4));
        }

        void RollingStock()
        {
            for(int k=-1;k<=1;k++)
            {
                float cx=k*11.32f;
                V p=At(cx,0,0);
                m.Box(p+V.up*.7f,At(10.84f,.39f,2.17f),Coal);
                m.Box(p+V.up*1.94f,At(10.74f,2.25f,2.32f),0x336465);
                m.Box(p+V.up*2.26f,At(10.79f,1.13f,2.35f),0xc6bb98);
                m.Box(p+V.up*1.53f,At(10.78f,.095f,2.35f),Gold);
                m.Box(p+V.up*3.10f,At(10.88f,.18f,2.38f),Tin,Zinc);
                m.Box(p+V.up*3.27f,At(10.65f,.19f,1.91f),0x5d6763,Zinc);
                m.Box(p+V.up*3.37f,At(10.56f,.13f,1.26f),0x55615b,Zinc);
                m.Box(p+V.up*.83f,At(11.46f,.24f,.37f),Coal);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(p+At(s*3.78f,.44f,0),At(1.91f,.36f,2.03f),Coal);
                    for(int n=-4;n<=4;n++)
                    {
                        float x=n*.93f;
                        m.Box(p+At(x,2.22f,s*1.183f),At(.842f,.92f,.053f),Coal);
                        m.Box(p+At(x,2.22f,s*1.217f),At(.723f,.81f,.027f),
                            Pick(Lamp,0xffdf9f),Grain,.87f);
                        m.Box(p+At(x,2.39f,s*1.242f),At(.778f,.058f,.03f),Bark);
                        if(random.Next(3)==0)
                        {
                            m.Box(p+At(x,1.95f,s*1.24f),At(.37f,.30f,.04f),0x976343);
                            m.Box(p+At(x,2.18f,s*1.24f),At(.218f,.218f,.04f),0x805441);
                        }
                    }
                    m.Box(p+At(s*4.71f,1.92f,0),At(.96f,2.22f,2.40f),0x274949);
                    m.Box(p+At(s*4.71f,2.21f,0),At(.62f,.79f,2.41f),Lamp,Grain,.75f);
                    m.Box(p+At(s*4.71f,1.92f,0),At(.056f,2.25f,2.43f),Coal);
                    m.Box(p+At(s*4.71f,.734f,0),At(1.05f,.11f,2.48f),Bark);
                    if(k==s)
                    {
                        m.Box(p+At(5.39f*s,2.25f,.56f),At(.06f,.98f,.92f),0x354246);
                        m.Box(p+At(5.39f*s,2.25f,-.56f),At(.06f,.98f,.92f),0x354246);
                        m.Box(p+At(5.41f*s,1.07f,0),At(.10f,.40f,2.32f),Red);
                        for(int j=-1;j<=1;j+=2)
                            m.Box(p+At(5.46f*s,1.4f,.85f*j),At(.16f,.26f,.26f),Lamp,Grain,1);
                    }
                }
                m.Beam(p+At(1.2f,3.46f,0),p+At(2.34f,4.10f,0),.069f,Coal);
                m.Beam(p+At(2.34f,4.10f,0),p+At(1.2f,4.68f,0),.069f,Coal);
                m.Box(p+At(1.2f,4.68f,0),At(.12f,.11f,1.64f),Coal);
            }
            train=Group("Электричка • 017");
        }
    }
}
