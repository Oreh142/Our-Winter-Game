using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        // The entrances face the cultivated strip. A clear gap passes between the old hedges.
        static readonly V SparkYard=At(-20,0,0), WhaleYard=At(22,0,-2);
        const float SparkHalf=4f, WhaleHalf=6f, GateHalf=1.58f;
        readonly Dictionary<Collider,MountKind> penHits=new Dictionary<Collider,MountKind>();
        readonly Transform[] parkingPaint=new Transform[8];
        Collider lookoutBench,stationBench;
        SkyFish spark,whale;
        Transform sparkLamp,whaleLamp;
        int paintedSlots=-1;
        float swimClock=-1;

        public int Bench(Collider c)=>!c?0:c==lookoutBench?1:c==stationBench?2:0;

        public MountKind Pen(Collider hit)=>
            hit && penHits.TryGetValue(hit,out var species)?species:MountKind.Car;

        static bool ReservedForTransport(V point,float padding)
        {
            if(Abs(point.x-SparkYard.x)<SparkHalf+padding && Abs(point.z-SparkYard.z)<SparkHalf+padding) return true;
            if(Abs(point.x-WhaleYard.x)<WhaleHalf+padding && Abs(point.z-WhaleYard.z)<WhaleHalf+padding) return true;
            if(Abs(point.x-Farm.AirPad.x)<1.87f+padding && Abs(point.z-Farm.AirPad.z)<2.54f+padding) return true;
            return point.z< -17.21f+padding && Abs(point.x)<14.24f+padding;
        }

        void BuildPens()
        {
            BuildYard(SparkYard,SparkHalf,MountKind.Spark,Red,0xffad39);
            BuildYard(WhaleYard,WhaleHalf,MountKind.Whale,Teal,0x76ebdb);
            BuildParking();
        }

        void DisposePens()
        {
            spark?.Dispose();
            whale?.Dispose();
            spark=whale=null;
            sparkLamp=whaleLamp=null;
            lookoutBench=stationBench=null;
            penHits.Clear();
            System.Array.Clear(parkingPaint,0,parkingPaint.Length);
            paintedSlots=-1;
            swimClock=-1;
        }

        // Pens are visual replicas. Equipped mounts belong to their riders, so the shared
        // yard animal disappears for every peer until the last rider lands.
        public void Pens(WorldState w,float dt)
        {
            if(!root || w==null) return;
            bool hasSpark=Farm.Tamed(w,MountKind.Spark);
            bool hasWhale=Farm.Tamed(w,MountKind.Whale);
            foreach(var worker in w.Workers)
            {
                if(!worker.Flying || worker.Car>0) continue;
                if(worker.Ride==MountKind.Spark) hasSpark=false;
                if(worker.Ride==MountKind.Whale) hasWhale=false;
            }
            if(swimClock<0) swimClock=w.Time;
            swimClock+=Clamp(dt,0,.12f);
            SwimInPen(ref spark,false,hasSpark,sparkLamp);
            SwimInPen(ref whale,true,hasWhale,whaleLamp);
            int count=Clamp(w.Cars?.Count??0,0,parkingPaint.Length);
            if(paintedSlots==count) return;
            paintedSlots=count;
            for(int i=0;i<parkingPaint.Length;i++) parkingPaint[i].gameObject.SetActive(i<count);
        }

        void SwimInPen(ref SkyFish fish,bool big,bool show,Transform lamps)
        {
            if(lamps.gameObject.activeSelf!=show) lamps.gameObject.SetActive(show);
            if(!show)
            {
                if(fish!=null && fish.Root.gameObject.activeSelf) fish.Root.gameObject.SetActive(false);
                return;
            }
            if(fish==null)
            {
                fish=new SkyFish(root,big,big?0:1);
                fish.Root.name=big?"Китолёт • загон":"Искра • загон";
                fish.Root.localScale=V.one*(big?.66f:1.64f);
                var body=fish.Root.gameObject.AddComponent<BoxCollider>();
                body.isTrigger=true;
                body.center=big?At(0,0,.41f):At(0,0,.082f);
                body.size=big?At(3.33f,3.02f,8.77f):At(.59f,.58f,1.758f);
                penHits[body]=big?MountKind.Whale:MountKind.Spark;
            }
            Transform tr=fish.Root;
            if(!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);
            float phase=swimClock*(big?.293f:.533f)+(big?PI:0);
            float radius=big?1.17f:1.54f;
            float y=big?2.49f+.241f*Cos(phase*2):1.64f+.18f*Sin(phase*2);
            tr.localPosition=(big?WhaleYard:SparkYard)+At(Cos(phase)*radius,y,Sin(phase)*radius);
            tr.localRotation=Quaternion.Euler(Sin(phase*2)*4,-phase*Rad2Deg,big?4:8);
            fish.Tick(swimClock,false);
        }

        void YardCollider(MountKind kind,V a,V size,bool trigger=false)
        {
            var box=Solid(trigger?"Калитка • "+kind:"Ограда • "+kind,a,size);
            box.isTrigger=trigger;
            penHits.Add(box,kind);
        }

        void YardFence(MountKind species,V a,V b,int color)
        {
            int n=CeilToInt((b-a).magnitude/2.22f);
            for(int i=0;i<n;i++)
            {
                V u=V.Lerp(a,b,(float)i/n);
                V v=V.Lerp(a,b,(float)(i+1)/n);
                for(int j=0;j<2;j++)
                {
                    float h=.385f+j*.355f;
                    m.Beam(u+V.up*h,v+V.up*h,.127f,j==0?0x90643b:color,Timber,.085f);
                }
                if(i==0) continue;
                m.Box(u+V.up*.546f,At(.144f,1.091f,.144f),Bark,Timber);
                m.Box(u+V.up*.936f,At(.161f,.124f,.161f),White);
                m.Ring(u+V.up*1.091f,u+V.up*1.205f,.118f,.024f,4,color);
                Shade(u.x,u.z,.35f,.62f,.33f);
            }
            V delta=b-a;
            YardCollider(species,(a+b)*.5f+V.up*.50f,At(Abs(delta.x)+.16f,1,Abs(delta.z)+.16f));
        }

        void BuildYard(V center,float half,MountKind species,int paint,int light)
        {
            bool big=species==MountKind.Whale;
            int side=big?1:-1;
            V inward=V.right*side;
            V right=V.back*side;
            V front=center-inward*half,back=center+inward*half;
            V corner=right*half;
            V gate=right*GateHalf;
            YardFence(species,front-corner,front-gate,paint);
            YardFence(species,front+gate,front+corner,paint);
            YardFence(species,front-corner,back-corner,paint);
            YardFence(species,front+corner,back+corner,paint);
            YardFence(species,back-corner,back+corner,paint);
            for(int s=-1;s<=1;s+=2)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    V p=center+s*corner+inward*(half*k);
                    float h=k==-1?1.65f:2.02f;
                    m.Box(p+V.up*h*.5f,At(.255f,h,.255f),Bark,Timber);
                    m.Box(p+V.up*(h-.275f),At(.26f,.306f,.259f),paint);
                    m.Ring(p+V.up*h,p+V.up*(h+.135f),.20f,.148f,6,Tin);
                    m.Ring(p+V.up*(h+.133f),p+V.up*(h+.291f),.105f,.074f,6,Lamp,Grain,true,0,.91f);
                    Shade(p.x,p.z,.587f,.95f,.41f);
                }
                V jamb=front+s*gate;
                m.Box(jamb+V.up*1.57f,At(.253f,3.14f,.253f),0x765138,Timber);
                YardCollider(species,jamb+V.up*1.57f,At(.27f,3.14f,.27f));
                m.Box(jamb+V.up*.28f,At(.327f,.562f,.327f),0x787668,Rock);
                m.Box(jamb+V.up*.663f,At(.31f,.184f,.31f),paint);
                m.Box(jamb+V.up*1.669f,At(.289f,.135f,.289f),White);
                m.Beam(jamb+V.up*2.106f,jamb+V.up*2.72f-right*s*.54f,.165f,Bark,Timber);
                m.Ring(jamb+V.up*3.135f,jamb+V.up*3.26f,.228f,.092f,6,paint);
                Shade(jamb.x,jamb.z,.632f,1.026f,.42f);
                // Pendant lights and a rope-wound bollard set into each gatepost.
                m.Beam(jamb+V.up*2.29f,jamb+V.up*2.29f-inward*.46f,.068f,Coal);
                Lantern(jamb+V.up*2.034f-inward*.413f);
                for(int i=0;i<3;i++)
                {
                    V cap=jamb+V.up*(.841f+i*.059f);
                    m.Ring(cap,cap+V.up*.046f,.206f,.206f,8,0xb8925b,Timber,false);
                }
            }

            // Offset the high pennant from the approach and leave a clear view of the animal.
            V pole=front+corner;
            m.Beam(pole+V.up*1.54f,pole+V.up*4.696f,.063f,Coal);
            m.Bulb(pole+V.up*4.703f,At(.115f,.115f,.115f),Gold,7,Grain,0);
            for(int i=0;i<6;i++)
            {
                V u=pole+V.up*(4.50f-.029f*i)+right*.261f*i+inward*(.124f*Sin(i*1.31f));
                V v=pole+V.up*(4.50f-.029f*(i+1))+right*.261f*(i+1)+inward*(.124f*Sin((i+1)*1.31f));
                m.Face(u-V.up*(.814f-.085f*i),u,v,v-V.up*(.729f-.085f*i),i==1?White:paint,Rough,.23f,205);
            }
            V board=front+V.up*2.809f;
            m.Box(board,At(.319f,.763f,3.69f),White,Timber);
            m.Box(board,At(.347f,.653f,3.58f),paint);
            m.Box(board+V.up*.399f,At(.51f,.099f,3.84f),Bark,Timber);
            for(int face=-1;face<=1;face+=2)
            {
                V p=board-inward*(face*.187f);
                V r=right*face;
                string title=big?"КИТОЛЕТ":"ИСКРА";
                float width=big?2.37f:1.867f;
                V label=p+r*.265f-V.up*.033f;
                FreightInk(label,r,title,width,Ivory,.64f);
                if(big)
                {
                    // The dots of Ё sit one row above the five-row stencil.
                    for(int dot=-1;dot<=1;dot+=2)
                        m.Box(label+r*((9+dot)*width/29)+V.up*.319f,At(.02f,.056f,.054f),Ivory,Grain,.68f);
                }
                V q=p-r*1.347f;
                m.Face(q-r*.197f,q+V.up*.163f,q+r*.271f,q-V.up*.163f,light,Grain,.77f);
                m.Triangle(q-r*.139f,q-r*.313f+V.up*.155f,q-r*.313f-V.up*.155f,light,Grain,0,.8f);
                m.Box(q+r*.12f+V.up*.041f-inward*(face*.014f),At(.021f,.056f,.055f),Coal);
            }
            // The doorway trigger is thin: players on either side can point at the arch,
            // and once they step through they can aim directly at the moving animal.
            YardCollider(species,front+V.up*1.646f,At(.39f,3.29f,3.84f),true);
            YardCollider(species,center+V.up*.033f,At(2*half-.16f,.069f,2*half-.16f),true);
            for(int i=-4;i<=4;i++)
                m.Box(front+inward*(i*.229f)+V.up*.014f,At(.213f,.039f,2.76f),i%3==0?0x906746:0xab8358,Timber);
            for(int i=0;i<2;i++)
            {
                V pad=front-inward*(.49f-i*.647f)+V.up*.042f;
                for(int s=-1;s<=1;s+=2)
                    m.Beam(pad+s*right*.41f,pad+inward*.264f,.069f,White);
            }
            Group(big?"Загон • Китолёт":"Загон • Искра");
            // Lamps mark a free saddle. The lettering remains legible while the animal is away.
            for(int s=-1;s<=1;s+=2)
            {
                V cap=front+gate*s+V.up*3.248f;
                m.Ring(cap,cap+V.up*.161f,.127f,.118f,8,light,Grain,true,0,1);
                m.Ring(cap+V.up*.161f,cap+V.up*.227f,.118f,.047f,8,light,Grain,true,0,1);
            }
            Transform ready=Group("Свободная посадка");
            ready.gameObject.SetActive(false);
            if(big) whaleLamp=ready; else sparkLamp=ready;
        }
    }
}
