using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    internal sealed partial class TractorRig
    {
        uint styled;
        int rims,lamps,roof;
        int Option(int group)=>CarParts.Choice(styled,group);
        int Swatch(int group)=>CarParts.Swatch(group*8+Option(group),true);
        static int Shade(int color,float scale,int lift)
        {
            int Channel(int shift)=>Min(255,RoundToInt(((color>>shift)&255)*scale)+lift);
            return Channel(16)<<16|Channel(8)<<8|Channel(0);
        }

        // Keep steering, suspension, hitch, driver and collider in place during a refit.
        internal void Style(uint next)
        {
            if(styled==next)return;
            int old=Paint,oldRims=rims;
            styled=next;
            Paint=Swatch(CarParts.Paint);
            Hot=Option(CarParts.Paint)==0?0xff6436:Shade(Paint,1.11f,24);
            Primer=Option(CarParts.Paint)==0?0x994323:Shade(Paint,.65f,5);
            roof=Option(CarParts.Roof);
            lamps=Option(CarParts.Lights);
            rims=Option(CarParts.Rims);
            Bonnet();
            Cab();
            kit.Rebuild(cabin);
            if(oldRims==rims&&old==Paint)return;
            for(int i=0;i<wheels.Length;i++)
            {
                Wheel(i<2,i%2==0?-1:1);
                kit.Rebuild(wheels[i]);
            }
        }

        void RimDetail(float r,float half,V outward)
        {
            if(rims==0)return;
            int color=Swatch(CarParts.Rims);
            V hub=outward*(half+.076f);
            kit.Round(hub,hub+outward*.014f,.61f*r,.59f*r,color,16);
            kit.Round(hub+outward*.015f,hub+outward*.02f,.5f*r,.5f*r,Black,16);
            int spokes=rims==3?11:rims==2?5:8;
            for(int j=0;j<spokes;j++)
            {
                float a=2*PI*j/spokes,b=a+(rims==3?.36f:0);
                V center=hub+outward*.027f;
                m.Beam(center+At(0,Cos(a),Sin(a))*(.234f*r),
                    center+At(0,Cos(b),Sin(b))*(.548f*r),r*(rims==1?.045f:.096f),color);
            }
        }

        void Accessories()
        {
            if(roof==1)
            {
                for(int i=-3;i<=3;i++)
                    m.Box(At(.16f*i,2.51f,-.59f),At(.093f,.084f,1.05f),Steel);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(At(.545f*s,2.64f,-.59f),At(.063f,.055f,1.18f),Chrome);
                    m.Box(At(0,2.64f,-.59f+s*.55f),At(1.12f,.05f,.058f),Steel);
                    foreach(float z in new[]{-.045f,-.59f,-1.14f})
                        m.Box(At(s*.545f,2.552f,z),At(.068f,.196f,.068f),Steel);
                }
                m.Box(At(0,2.61f,-.691f),At(.865f,.17f,.545f),0xad7039,Timber);
                for(int s=-1;s<=1;s+=2)m.Box(At(.252f*s,2.62f,-.691f),At(.057f,.19f,.564f),Rubber);
            }
            int trim=Option(CarParts.Trim),pipe=Option(CarParts.Spoiler);
            int stripes=Option(CarParts.Decal);
            if(trim>0)
            {
                int color=Swatch(CarParts.Trim);
                m.Box(At(0,.601f,1.855f),At(1.64f,.182f,.152f),color,trim==1?Timber:Zinc);
                if(trim>1)
                {
                    for(int s=-1;s<=1;s+=2)
                        m.Beam(At(.518f*s,.57f,1.89f),At(.44f*s,1.312f,1.811f),.079f,color);
                    m.Box(At(0,1.299f,1.802f),At(.933f,.077f,.077f),color);
                    if(trim==3)for(int i=0;i<5;i++)m.Box(At(0,.772f+i*.1f,1.864f),At(1.326f,.04f,.065f),Steel);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                if(Option(CarParts.Neon)>0)
                {
                    int glow=Swatch(CarParts.Neon);
                    m.Box(At(.446f*s,.719f,.762f),At(.05f,.071f,1.68f),glow,Grain,1);
                    m.Box(At(.786f*s,1.384f,-.902f),At(.503f,.045f,1.03f),glow,Grain,1);
                    m.Box(At(0,.437f,1.715f),At(1.246f,.048f,.049f),glow,Grain,1);
                }
                if(lamps>=2)
                {
                    V spot=At(.575f*s,lamps==3?1.49f:.987f,1.41f);
                    if(lamps==4)spot.y=1.204f;
                    else
                    {
                        m.Box(spot,At(.17f,.173f,.165f),Steel);
                        m.Beam(spot,At(.571f*s,1.204f,1.409f),.047f,Steel);
                    }
                    kit.Round(spot+V.forward*.099f,spot+V.forward*.114f,.12f,.118f,Swatch(CarParts.Lights),10,1);
                    if(lamps==4)kit.Round(spot+V.forward*.115f,spot+V.forward*.123f,.083f,.081f,Black,10);
                }
                if(pipe!=0&&(pipe!=2||s<0))
                {
                    V baseAt=At(.54f*s,1.422f,.102f);
                    V top=baseAt+V.up*(pipe==1?.606f:.994f);
                    m.Beam(baseAt,baseAt-V.right*(s*.168f),.112f,Black);
                    kit.Round(baseAt,top,.063f,.066f,Chrome,10);
                    kit.Round(baseAt+V.up*.042f,top-V.up*.229f,.104f,.098f,pipe==3?Steel:Black,10);
                    V mouth=top+At(s*.078f,.12f,.04f);
                    kit.Round(top,mouth,.072f,.077f,Chrome,10);
                    kit.Round(mouth,mouth+V.up*.006f,.057f,.058f,Black,10);
                }
                if(stripes==0)continue;
                int ink=Swatch(CarParts.Decal);
                for(int i=0;i<12;i++)
                {
                    float x=stripes==1?(i%6)*.031f:.09f;
                    int tint=stripes==2&&i%2==0?Black:stripes==4?Shade(ink,.55f+i*.05f,4):ink;
                    m.Box(At(s*(.137f+x),1.521f,.061f+i*.13f),At(stripes==2?.131f:.091f,.014f,.131f),tint);
                    m.Box(At(s*.486f,1.397f,.061f+i*.13f),At(.016f,.056f,.131f),tint);
                }
                if(stripes==3)m.Box(At(s*.324f,1.521f,.774f),At(.032f,.015f,1.55f),ink);
            }
        }
    }
}
