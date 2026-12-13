using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        Transform parcelRoot,windSails,mineSheave;
        readonly Transform[] parcelOpen=new Transform[Farm.IslandCount+1];
        readonly Transform[] parcelClosed=new Transform[Farm.IslandCount+1];
        int parcelMask;

        public void Islands(WorldState w)
        {
            if(!root||w==null)return;
            if(parcelRoot!=root)
            {
                var prevMesh=m;
                var prevTurf=turf;
                var prevRandom=random;
                m=new CountryMesh();
                for(int i=1;i<=Farm.IslandCount;i++)
                {
                    random=new System.Random(unchecked(w.Seed*397^i*19087));
                    BuildParcel(i);
                }
                m=prevMesh;
                turf=prevTurf;
                random=prevRandom;
                parcelRoot=root;
                parcelMask=-1;
            }
            float t=decorClock>=0?decorClock:w.Time;
            windSails.localRotation=Quaternion.Euler(0,0,21-t*24);
            mineSheave.localRotation=Quaternion.Euler(0,0,Sin(t*.34f)*125);
            if(parcelMask==w.Islands)return;
            parcelMask=w.Islands;
            for(int i=1;i<=Farm.IslandCount;i++)
            {
                bool owned=Farm.Owned(w,i);
                parcelOpen[i].gameObject.SetActive(owned);
                parcelClosed[i].gameObject.SetActive(!owned);
            }
        }

        static readonly int[] SoilDeep={0,0x938237,0x884926,0x485688,0x254836,0x4a3532,0x22605c};
        static readonly int[] SoilLight={0,0xd7b75c,0xc28b4a,0xb2a8c6,0x889445,0x9b7352,0x93b867};
        static readonly int[] ParcelPaint={0,0xe8b047,0xca4632,0x9b82e2,0x60966d,0xcf6025,0x45a89b};
        static Color32 RawDye(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        void BuildParcel(int id)
        {
            V center=Farm.IslandCenter(id);
            float radius=Farm.IslandRadius(id);
            V landmark=center+V.forward*(radius-4.2f);
            string title=Farm.IslandName(id);
            ParcelSoil(id,radius);
            ParcelRock(id,center,radius);
            ParcelVerge(id,center,radius);
            ParcelAirstrip(id);
            Shade(1.2f,radius-5.45f,4.1f,4.84f,.43f);
            Shade(-6,-3,1.78f,1.57f,.5f);
            Shade(-5,-4,2.36f,2.55f,.29f);
            switch(id)
            {
                case 1: WindFlour(landmark); break;
                case 2: OrchardStore(landmark); break;
                case 3: LunarCrag(landmark); break;
                case 4: TimberYard(landmark); break;
                case 5: Pithead(landmark); break;
                case 6: PumpTower(landmark); break;
            }
            // The shared meadow shader uses world coordinates. Wrap the topsoil
            // page at the parcel centre so ambient and dusk lighting stay shared.
            var page=new Color32[turf.Length];
            int offsetX=RoundToInt(center.x*8),offsetZ=RoundToInt(center.z*8);
            const int mask=Resolution-1;
            for(int z=0;z<Resolution;z++)
            for(int x=0;x<Resolution;x++)
                page[((x+offsetX)&mask)+Resolution*((z+offsetZ)&mask)]=turf[x+z*Resolution];
            turf=page;
            var map=Keep(Map());
            map.wrapMode=TextureWrapMode.Repeat;
            map.name="Почва • "+title;
            var block=new MaterialPropertyBlock();
            block.SetTexture("_Meadow",map);
            Group(title).GetComponent<MeshRenderer>().SetPropertyBlock(block);

            for(int state=0;state<=1;state++)
            {
                bool free=state!=0;
                ParcelLights(id,free);
                (free?parcelOpen:parcelClosed)[id]=Group(title+(free?" • посадка":" • закрыто"));
            }
            if(id==1)MillRotor(landmark+At(0,7.38f,-2.46f));
            if(id==5)Sheave(landmark+At(0,8.79f,-1.44f));
        }

        // Each biome has a fixed palette with seeded broad patches, a track to
        // the water supply and parallel tyre ruts between the mast and the yard.
        void ParcelSoil(int id,float radius)
        {
            turf=new Color32[Resolution*Resolution];
            var a=RawDye(SoilDeep[id]);
            var b=RawDye(SoilLight[id]);
            float ox=F(3,36),oz=F(10,73);
            int low=FloorToInt((31-radius)*8);
            for(int z=low;z<Resolution-low;z++)
            for(int x=low;x<Resolution-low;x++)
            {
                float u=x*.125f-32,v=z*.125f-32;
                if(u*u+v*v>(radius+1)*(radius+1))continue;
                float broad=PerlinNoise(ox+u*.19f,oz+v*.19f);
                float clump=PerlinNoise(ox+u*.83f,oz+v*.83f);
                float fleck=F(-.09f,.095f);
                float strip=Abs(u+.37f*Sin(v*.51f));
                float wheelTracks=Abs(strip-.84f)+Max(0,-v-10);
                float path=Segment(u,v,-6,-3,0,-5);
                float tread=1-SmoothStep(0,1,Min(wheelTracks*2.5f,path*.73f)+fleck+clump*.18f);
                float wear=Clamp01((broad-.15f)*.9f+.38f*clump+fleck);
                Color32 baseColor=Color32.Lerp(a,b,wear);
                var dirt=Color32.Lerp(RawDye(id==3?0x776d86:0x8b6949),RawDye(0xc2a074),clump+fleck*2);
                turf[x+z*Resolution]=Color32.Lerp(baseColor,dirt,tread*.83f);
            }
        }

        void ParcelRock(int id,V center,float radius)
        {
            const int n=56;
            var vertices=new V[n+1];
            var triangles=new int[n*3];
            var strata=new V[n];
            var inner=new V[n];
            vertices[0]=center;
            for(int j=0;j<n;j++)
            {
                V axis=Circle(j*2*PI/n);
                vertices[j+1]=center+axis*(radius+F(-.08f,.16f));
                strata[j]=center+axis*radius*F(.73f,.86f)-V.up*F(3.4f,4.6f);
                inner[j]=center+axis*radius*F(.30f,.44f)-V.up*(radius*F(.35f,.47f));
            }
            int stone=id==3?0x554f77:id==5?0x433a40:id==6?0x39504d:0x675046;
            V tip=center-V.up*(radius*.6f);
            for(int j=0;j<n;j++)
            {
                int next=(j+1)%n;
                triangles[j*3+1]=j+1;
                triangles[j*3+2]=next+1;
                V a=vertices[j+1],b=vertices[next+1];
                V c=a-V.up*.62f,d=b-V.up*.62f;
                m.Terrain(center,a,b);
                m.Face(d,b,a,c,Pick(SoilDeep[id],SoilLight[id]),Leaf);
                m.Face(strata[next],d,c,strata[j],Pick(stone,0x836247),Rock);
                m.Face(inner[next],strata[next],strata[j],inner[j],Pick(stone,0x503d39),Rock);
                m.Triangle(inner[j],inner[next],tip,Pick(stone,0x383038),Rock);
                if(j%3==0)
                {
                    V knot=V.Lerp(strata[j],inner[j],.23f);
                    V low=knot-V.up*F(1.85f,3.45f);
                    m.Ring(low,knot+V.up*.25f,.04f,F(.29f,.89f),5,stone,Rock);
                    m.Beam(low,low-V.up*F(.51f,1.19f),.075f,Bark);
                    m.Ring(low-V.up*.18f,low+V.up*.18f,.05f,.14f,5,ParcelPaint[id],Grain,true,0,1);
                }
            }
            var mesh=Keep(new Mesh{name="Ground",vertices=vertices,triangles=triangles});
            var soil=new GameObject("Ground");
            soil.transform.SetParent(root,false);
            soil.AddComponent<MeshCollider>().sharedMesh=mesh;
        }

        void ParcelAirstrip(int id)
        {
            V p=Farm.IslandPad(id);
            for(int j=0;j<36;j++)
            {
                if(j%3==0)continue;
                V a=Circle(j*PI/18),b=Circle((j+1)*PI/18);
                V q=p+V.up*.018f;
                m.Face(q+a*3.12f,q+b*3.12f,q+b*3.42f,q+a*3.42f,0xffdb84,Rough,.32f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                V mast=p+At(side*4.74f,0,-.6f);
                Solid("Подход",mast+V.up*1.63f,At(.21f,3.26f,.21f));
                m.Box(mast+V.up*.21f,At(.55f,.42f,.54f),Coal,Rock);
                for(int i=0;i<6;i++)
                    m.Box(mast+V.up*(.25f+i*.5f),At(.166f,.5f,.166f),i%2==0?Red:White);
                m.Box(mast+V.up*3.06f,At(.53f,.14f,.53f),Coal);
                m.Box(mast+V.up*3.64f,At(.41f,.10f,.41f),Coal);
                m.Beam(mast+V.up*2.66f,mast+At(side*1.68f,2.66f,0),.072f,Bark);
                V a=mast+At(.22f*side,2.64f,0);
                V b=a+At(1.3f*side,0,0);
                m.Triangle(a,b,(a+b)*.5f-V.up*1.24f,ParcelPaint[id],Rough,228);
            }
        }
        void ParcelLights(int id,bool opened)
        {
            V p=Farm.IslandPad(id);
            int color=opened?0x6deab1:0xfe492b;
            for(int s=-1;s<=1;s+=2)
            {
                V mast=p+At(s*4.74f,3.35f,-.6f);
                m.Ring(mast-V.up*.22f,mast+V.up*.23f,.2f,.18f,8,color,Grain,true,0,1);
                V a=p+At(opened?s*1.05f:s*1.41f,.026f,-1.51f);
                V b=p+At(opened?s*1.05f:-s*1.41f,.026f,1.51f);
                m.Beam(a,b,.36f,opened?White:color,Rough,.012f);
            }
            if(!opened)return;
            m.Box(p+V.up*.025f,At(2.36f,.012f,.36f),White,Rough,.52f);
            for(int i=0;i<2;i++){
                V bay=Farm.IslandParking(id,i);
                m.Box(bay+V.up*.037f,At(2.48f,.046f,4.86f),0x4d5855,Rock);
                for(int side=-1;side<=1;side+=2){
                    m.Box(bay+At(side*1.16f,.073f,0),At(.105f,.018f,4.82f),White,Rough);
                    for(int j=0;j<4;j++)
                        m.Box(bay+At(side*(.14f+j*.28f),.092f,2.28f),At(.278f,.081f,.23f),j%2==0?0xf9bb4f:0x263036,Rough);
                }
                V sign=bay+At(0,1.42f,2.46f);
                m.Box(sign-V.up*.65f,At(.089f,1.51f,.09f),Coal);
                m.Box(sign,At(.85f,.93f,.11f),White);
                m.Box(sign,At(.776f,.856f,.13f),0x276185);
                for(int s=-1;s<=1;s+=2){
                    m.Box(sign+At(.145f*s,0,.07f*s),At(.10f,.60f,.025f),White);
                    m.Box(sign+At(-.126f*s,.12f,.07f*s),At(.085f,.295f,.025f),White);
                    for(int j=0;j<2;j++)m.Box(sign+At(.02f*s,.245f-.256f*j,.07f*s),At(.31f,.092f,.025f),White);
                }
            }
        }

        void ParcelVerge(int id,V center,float radius)
        {
            // All collectible nodes use the inner belt at R-7 m. High detail stays
            // outside it, preserving a carriageway each side of the north landmark.
            const int trees=24;
            for(int j=0;j<trees;j++)
            {
                float heading=j*2*PI/trees+F(-.075f,.075f);
                if(Abs(Sin(heading))<.36f||random.Next(8)==0)continue;
                V local=Circle(heading)*(radius-F(1.88f,4.08f));
                V p=center+local;
                float scale=F(.78f,1.18f);
                Shade(local.x+.42f,local.z-.72f,2.38f*scale,2.56f*scale,.39f);
                Shade(local.x,local.z,.59f,.49f,.48f);
                if(id==1)
                {
                    if(j%4==0)ParcelTree(p,2,3.7f*scale);
                    else Haycock(p,scale);
                }
                if(id==2)ParcelTree(p,id,4.47f*scale);
                if(id==3)
                {
                    for(int s=-1;s<=1;s++)
                        Quartz(p+At(s*.54f,0,s*.19f),s*.33f,(s==0?3.48f:1.42f)*scale,s==0?.73f:.4f);
                    Solid("Кварц",p+V.up*1.53f*scale,At(1.66f,3.06f*scale,1.2f));
                }
                if(id==4)ParcelTree(p,id,F(5.7f,9.68f)*scale);
                if(id==5)
                {
                    for(int n=0;n<4;n++)
                    {
                        V q=p+Circle(n*2.38f)*F(.12f,.86f);
                        float d=(n==0?1.49f:F(.51f,.81f))*scale;
                        m.Bulb(q+V.up*d*.24f,At(d,d*1.63f,d),Pick(0x473d40,0x624435),6,Rock,0);
                        m.Beam(q,q+At(.29f,.76f,-.19f)*d,.13f,Red,Zinc);
                    }
                    Solid("Отвал",p+V.up*scale,At(2.04f,2,2.01f)*scale);
                }
                if(id==6)ParcelTree(p,id,F(4.1f,6.81f)*scale);
            }
            for(int j=0;j<510;j++)
            {
                V local=Circle(F(0,PI*2))*F(radius-6.7f,radius-.42f);
                if(Abs(local.x)<4.82f)continue;
                V q=center+local;
                int leaf=Pick(SoilDeep[id],SoilLight[id]);
                float h=id==1||id==6?F(.39f,.93f):F(.16f,.5f);
                if(id==5)
                {
                    if(j%3==0)m.Bulb(q,At(.27f,.25f,.28f),leaf,4,Rock,0);
                    continue;
                }
                for(int k=0;k<4;k++)
                {
                    V axis=Circle(k*1.68f+local.z);
                    V rootPoint=q+axis*.1f;
                    V bud=rootPoint+V.up*h*F(.6f,1.15f)+axis*.21f;
                    V right=V.Cross(axis,V.up)*.066f;
                    m.Triangle(rootPoint-right,rootPoint+right,bud,leaf,Leaf,237);
                    if(k==0&&j%2==0)
                    {
                        int tint=id==1?0xffdf8a:id==2?0xf16631:id==3?0x87e7ed:id==6?Bark:White;
                        m.Triangle(bud-right*.7f,bud+right*.7f,bud+axis*.045f+V.up*(id==1||id==6?.21f:.1f),
                            tint,Grain,215,id==3?.87f:.14f);
                    }
                }
            }
        }

        void Haycock(V p,float s)
        {
            m.Ring(p,p+V.up*1.35f*s,1.24f*s,.91f*s,9,0xbd872e,Rough);
            m.Ring(p+V.up*1.31f*s,p+V.up*2.13f*s,1.04f*s,.13f*s,9,0xe6b44d,Rough);
            m.Beam(p,p+At(.1f,2.48f,.05f)*s,.124f,Bark,Timber);
            for(int j=0;j<7;j++)
            {
                V axis=Circle(j*2*PI/7);
                m.Beam(p+axis*1.26f*s,p+(axis*.94f+V.up*1.34f)*s,.052f,0x92612d);
            }
            Solid("Стог",p+V.up*.87f*s,At(1.86f,1.74f,1.86f)*s);
        }

        void ParcelTree(V p,int id,float h)
        {
            bool pine=id==4,willow=id==6;
            V fork=p+At(F(-.31f,.31f),h*.52f,F(-.31f,.31f));
            m.Ring(p,fork,h*.05f,h*.024f,7,Bark,Timber);
            Solid("Ствол",p+V.up*h*.29f,At(.49f,.58f*h,.48f));
            if(pine)
            {
                for(int i=0;i<4;i++)
                {
                    V q=p+V.up*h*(.18f+i*.15f);
                    m.Ring(q,q+V.up*h*.4f,h*(.224f-.034f*i),.03f,8,
                        i==0?0x193934:Pick(0x345442,0x486549),Leaf,true,83);
                }
                return;
            }
            for(int i=0;i<6;i++)
            {
                V axis=Circle(i*2.39f);
                V tip=fork+(axis*(i==5?0:.255f)+V.up*(i==5?.46f:F(.13f,.3f)))*h;
                m.Beam(fork-V.up*.48f,tip,.14f,Bark,Timber);
                int shade=willow?Pick(0x487264,0x7a974f):Pick(0x993827,0xc06426);
                m.Bulb(tip,At(h*.204f,h*.303f,h*.189f),shade,6,Leaf,165);
                if(willow)
                {
                    for(int k=0;k<4;k++)
                    {
                        V a=tip+Circle(i+.51f*k)*.63f;
                        m.Triangle(a-V.right*.26f,a+V.right*.29f,a+axis*.34f-V.up*h*F(.31f,.56f),
                            shade,Leaf,227);
                    }
                }
                else
                {
                    V berries=tip+axis*h*.177f-V.up*.32f;
                    m.Bulb(berries,At(.25f,.23f,.26f),0xf5a135,5,Grain,105);
                    m.Bulb(berries+axis*.13f-V.up*.17f,At(.184f,.18f,.21f),0xdb3b1d,5,Grain,80);
                }
            }
        }

        void WindFlour(V p)
        {
            m.Ring(p,p+V.up*6.01f,2.45f,1.78f,10,0xe4c584,Timber);
            m.Ring(p+V.up*5.95f,p+V.up*8.18f,1.87f,1.89f,10,0x874429,Timber);
            m.Ring(p+V.up*8.16f,p+V.up*10.58f,2.44f,.13f,10,Red,Shingle);
            for(int i=0;i<10;i++)
            {
                V axis=Circle(i*PI/5);
                m.Beam(p+axis*2.48f,p+axis*1.82f+V.up*6.05f,.147f,Bark,Timber);
                m.Beam(p+axis*2.3f+V.up*4.48f,p+axis*2.92f+V.up*5.24f,.15f,Bark);
                m.Beam(p+axis*2.82f+V.up*5.24f,p+axis*2.82f+V.up*6.13f,.14f,Bark);
                m.Beam(p+axis*2.82f+V.up*6.13f,p+Circle((i+1)*PI/5)*2.82f+V.up*6.13f,.095f,White);
            }
            m.Ring(p+V.up*5.2f,p+V.up*5.39f,3,3,10,Bark,Timber);
            m.Box(p+At(0,1.12f,-2.32f),At(1.21f,2.24f,.39f),Bark,Timber);
            m.Box(p+At(0,1.62f,-2.54f),At(.58f,.54f,.08f),Lamp,Grain,.84f);
            for(int s=-1;s<=1;s+=2)Window(p+At(s*1.3f,3.45f,-1.72f),-s*36,true);
            Solid("Мельница",p+V.up*4.66f,At(4.36f,9.32f,4.45f));
        }
        void MillRotor(V pivot)
        {
            m.Beam(V.forward*1.86f,V.back*.46f,.64f,Coal);
            for(int i=0;i<4;i++)
            {
                var q=Quaternion.Euler(0,0,i*90);
                V up=q*V.up,right=q*V.right;
                m.Beam(V.zero,up*5.33f,.185f,Bark);
                m.Beam(right*.91f+up*1.62f,right*.91f+up*5.33f,.096f,Bark);
                m.Face(up*1.64f,up*5.31f,up*5.31f+right*.93f,up*1.64f+right*.93f,White,Rough);
                for(int j=0;j<8;j++)
                {
                    V p=up*(1.66f+j*.52f)-V.forward*.055f;
                    m.Beam(p,p+right*.97f,.087f,j==7?Red:Bark);
                }
            }
            windSails=Group("Ветряки • крылья");
            windSails.localPosition=pivot;
            Solid("Крылья мельницы",pivot,At(9.5f,9.5f,.37f));
        }

        void OrchardStore(V p)
        {
            Gable(p,5.91f,4.02f,3.18f,2.14f,0xe8c282,0x823d29);
            for(int s=-1;s<2;s+=2)
            {
                Window(p+At(s*1.75f,1.7f,-2.025f),0,true);
                Window(p+At(s*1.67f,1.7f,2.025f),180,false);
            }
            Window(p+At(0,4.07f,-2.035f),0,false);
            m.Box(p+At(0,1.16f,-2.04f),At(1.29f,2.32f,.24f),Teal,Timber);
            m.Box(p+At(0,2.54f,-2.25f),At(1.87f,.14f,.93f),Red,Zinc);
            m.Box(p+At(1.23f,4.95f,.33f),At(.51f,2.56f,.59f),Bark,Rock);
            m.Box(p+At(1.23f,6.29f,.33f),At(.67f,.19f,.75f),Coal);
            for(int i=0;i<5;i++)
            {
                V a=p+At(3.58f,i>=3?.67f:.29f,i%3*1.06f-1.27f);
                m.Box(a,At(1,.56f,.93f),0x9b723d,Timber);
                for(int k=0;k<7;k++)
                    m.Bulb(a+Circle(k*.896f)*.32f+V.up*.26f,V.one*.162f,Pick(Red,Gold),5,Grain,0);
            }
            Solid("Ящики",p+At(3.6f,.56f,-.22f),At(1.07f,1.12f,3.15f));
            Solid("Сушильня",p+V.up*2.2f,At(6.03f,4.4f,4.24f));
        }

        void Quartz(V p,float slope,float h,float r)
        {
            V crown=p+At(slope*h,h*.73f,.08f*h);
            V point=crown+At(.11f*slope*h,.27f*h,.05f);
            for(int j=0;j<5;j++)
            {
                V a=Circle(j*2*PI/5)*r,b=Circle((j+1)*2*PI/5)*r;
                m.Face(p+b,crown+b*.76f,crown+a*.76f,p+a,j%2==1?0x7163ae:0x9685c8,Rock,.14f);
                m.Triangle(crown+a*.76f,crown+b*.76f,point,j%2==1?0x73cbe9:0xd2bbff,Grain,0,.81f);
                m.Beam(crown+a*.76f,crown+b*.76f,r*.047f,0xadfffa);
            }
        }
        void LunarCrag(V p)
        {
            Quartz(p,0,11.9f,1.86f);
            for(int j=0;j<6;j++)
            {
                V axis=Circle(j*PI/3);
                Quartz(p+axis*1.86f,axis.x*.22f,F(3.4f,6.46f),1.01f);
            }
            for(int n=0;n<20;n++)
            {
                V a=p+Circle(n*PI/10)*2.43f+V.up*(7+Sin(n*PI/10));
                V b=p+Circle((n+1)*PI/10)*2.43f+V.up*(7+Sin((n+1)*PI/10));
                m.Beam(a,b,.14f,Tin);
                if(n%2==0)m.Ring(a-V.up*.11f,a+V.up*.11f,.19f,.19f,6,0xc7f5ff,Grain,true,0,1);
            }
            Solid("Лунная порода",p+V.up*2.98f,At(5.15f,5.96f,5.15f));
            Solid("Кристалл",p+V.up*8.8f,At(2.45f,5.7f,2.55f));
        }

        void TimberYard(V p)
        {
            // A high open lumber rack over a pile of roundwood. Exposed end
            // grain, roof braces and a loose plank make the yard readable in silhouette.
            for(int s=-1;s<=1;s+=2)
            {
                for(int t=-1;t<=1;t+=2)
                {
                    V post=p+At(s*2.63f,0,t*1.83f);
                    m.Beam(post,post+V.up*4.68f,.264f,Bark,Timber);
                    m.Beam(post+V.up*3.31f,post+At(-s*1.34f,4.59f,0),.162f,Bark,Timber);
                    m.Beam(post+V.up*4.6f,p+At(0,6.24f,t*1.83f),.25f,Bark,Timber);
                }
                V edge=p+At(s*3.19f,4.3f,0), ridge=p+V.up*6.31f;
                V e=V.forward*2.29f;
                m.Face(edge-e,ridge-e,ridge+e,edge+e,Teal,Zinc);
                m.Beam(edge-e,edge+e,.21f,White,Timber);
            }
            for(int row=0;row<5;row++)
            for(int j=0;j<7-row;j++)
            {
                V q=p+At((j-3+row*.5f)*.63f,row*.55f+.36f,0);
                float depth=F(1.83f,2.39f);
                // Polygonal logs run along Z. Ring() is reserved for Y-axis meshes.
                for(int k=0;k<8;k++)
                {
                    V a=At(Cos(k*PI/4),Sin(k*PI/4),0)*.304f;
                    V b=At(Cos((k+1)*PI/4),Sin((k+1)*PI/4),0)*.304f;
                    V front=q-V.forward*depth,back=q+V.forward*depth;
                    m.Face(front+a,back+a,back+b,front+b,Bark,Timber);
                    m.Triangle(front,front+b,front+a,0xe0b473,Rough);
                    m.Triangle(back,back+a,back+b,0xd39351,Rough);
                }
                m.Box(q-V.forward*depth,At(.11f,.095f,.028f),0x9a6537);
            }
            m.Box(p+At(0,4.19f,-1.89f),At(5.66f,.79f,.26f),0x64412c,Timber);
            for(int k=-2;k<=2;k++)
            {
                m.Triangle(p+At(k-.36f,3.91f,-2.04f),p+At(k,4.51f,-2.04f),
                    p+At(k+.36f,3.91f,-2.04f),White);
            }
            for(int j=0;j<7;j++)
                m.Box(p+At(-3.58f,j*.22f+.115f,F(-.24f,.25f)),At(1.17f,.197f,4.69f),0xca9754,Timber);
            m.Beam(p+At(-4.21f,0,-2.18f),p+At(-2.64f,3.64f,-1.63f),.32f,0xb7844c,Timber,.12f);
            Solid("Пилорама",p+V.up*2.64f,At(5.54f,5.28f,4.47f));
            Solid("Доски",p+At(-3.6f,.83f,0),At(1.34f,1.66f,4.73f));
        }

        void Pithead(V p)
        {
            for(int side=-1;side<=1;side+=2)
            for(int end=-1;end<=1;end+=2)
            {
                V foot=p+At(1.85f*side,0,1.7f*end);
                V head=p+At(1.24f*side,9.01f,1.16f*end);
                m.Beam(foot,head,.31f,Red,Zinc);
                for(int i=0;i<3;i++)
                {
                    V low=V.Lerp(foot,head,i/3f);
                    V high=V.Lerp(foot,head,(i+1)/3f);
                    m.Beam(low,high-V.right*side*(3.23f-i*.41f),.16f,Bark);
                    m.Beam(low,high-V.forward*end*(3.02f-i*.37f),.137f,Red);
                    m.Beam(low,low-V.right*side*(3.7f-i*.41f),.16f,Coal);
                }
            }
            m.Box(p+V.up*.93f,At(2.34f,1.86f,2.46f),Coal,Zinc);
            m.Box(p+V.up*7.44f,At(3.73f,.32f,3.74f),Tin,Zinc);
            m.Box(p+V.up*10.48f,At(3.47f,.27f,3.41f),Red,Zinc);
            for(int i=-1;i<=1;i++)
                m.Box(p+At(i*.58f,.98f,-1.27f),At(.27f,1.02f,.08f),0xff6425,Grain,.95f);
            V footStack=p+At(3.41f,0,.56f);
            for(int k=0;k<7;k++)
                m.Ring(footStack+V.up*k*1.77f,footStack+V.up*(k+1)*1.77f,
                    .86f-.056f*k,.86f-.056f*(k+1),9,k%2==0?0xa3422a:0xedbd88,Rock);
            m.Ring(footStack+V.up*12.31f,footStack+V.up*12.66f,.68f,.69f,9,Coal,Zinc);
            m.Ring(footStack+V.up*12.67f,footStack+V.up*13,.178f,.163f,6,Red,Grain,true,0,1);
            Solid("Ствол шахты",p+V.up*5.27f,At(3.57f,10.54f,3.51f));
            Solid("Труба",footStack+V.up*6.33f,At(1.21f,12.66f,1.21f));
        }

        void Sheave(V pivot)
        {
            for(int k=0;k<16;k++)
            {
                V a=At(Sin(k*PI/8),Cos(k*PI/8),0)*1.27f;
                V b=At(Sin((k+1)*PI/8),Cos((k+1)*PI/8),0)*1.27f;
                m.Beam(a,b,.204f,k%2==0?Gold:Coal);
                if(k%2==0)m.Beam(V.zero,a,.142f,0xec8b2a);
            }
            m.Beam(V.back*.31f,V.forward*.31f,.42f,Tin);
            mineSheave=Group("Горельник • шкив");
            mineSheave.localPosition=pivot;
        }

        void PumpTower(V p)
        {
            // Elevated tank with a white high-water stripe and a caged ladder.
            for(int j=0;j<8;j++)
            {
                V dir=Circle(j*PI/4);
                V foot=p+dir*2.22f;
                V top=p+dir*1.71f+V.up*6.12f;
                m.Beam(foot,top,.26f,Bark,Timber);
                m.Beam(foot,p+Circle((j+1)*PI/4)*1.71f+V.up*6.1f,.15f,Teal,Zinc);
                V post=p+dir*2.96f+V.up*5.98f;
                m.Beam(post,post+V.up*1.04f,.092f,White);
                m.Beam(post+V.up*1.04f,p+Circle((j+1)*PI/4)*2.96f+V.up*7.02f,.081f,White);
            }
            m.Ring(p,p+V.up*6.17f,.45f,.45f,8,Teal,Zinc);
            m.Ring(p+V.up*5.85f,p+V.up*6.08f,3.12f,3.12f,12,Bark,Timber);
            m.Ring(p+V.up*6.07f,p+V.up*10.12f,2.41f,2.41f,12,Teal,Zinc);
            m.Ring(p+V.up*7.84f,p+V.up*8.71f,2.44f,2.44f,12,White);
            m.Ring(p+V.up*10.11f,p+V.up*11.86f,2.89f,.19f,12,Red,Zinc);
            m.Ring(p+V.up*11.85f,p+V.up*12.48f,.14f,.14f,7,Lamp,Grain,true,0,1);
            V ladder=p+V.back*2.46f;
            for(int k=-1;k<=1;k+=2)
                m.Beam(ladder+V.right*k*.4f,ladder+At(k*.4f,6.84f,0),.12f,Bark);
            for(int i=0;i<18;i++)
                m.Box(ladder+V.up*(.34f*i+.24f),At(.85f,.08f,.116f),Tin);
            Solid("Водонапорная башня",p+V.up*2.91f,At(3.54f,5.82f,3.54f));
            Solid("Лестница",ladder+V.up*3.14f,At(.98f,6.28f,.19f));
            Solid("Водонапорный бак",p+V.up*8.35f,At(4.75f,5.2f,4.75f));
        }
    }
}
