using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class WorksView
    {
        readonly Transform[] fittings=new Transform[Machinery.LastProduct+1],wheels=new Transform[2], kernels=new Transform[15];
        readonly Transform[] tow=new Transform[2];
        Transform equipment,rotary,cart,fill,stock,auger,tongue,levelSeed,tractorTank,straw,tipBed,grain,drawbar;
        float lever,spin,rolling,spout;
        V previousCart;
        Transform guideRails,primaryPlough,secondPlough,extension;
        float coupling;
        bool pickupReady;
        V pickupAt;
        Quaternion pickupRotation;
        void DrawYoke()
        {
            for(int i=-1;i<=1;i+=2)Beam(At(i*.56f,.34f,0),At(0,.59f,1.09f),.089f,Iron);
            Bar(At(0,.568f,.91f),At(0,.568f,1.33f),.089f,Brass);
            for(int i=0;i<2;i++)Bar(At(0,.58f,1.19f+i*.097f),At(0,.58f,1.238f+i*.097f),.119f,Ink);
        }
        void SetUpTransport()
        {
            cart=Node(root,"Harvest wagon");
            if(level!=null)
            {
                var hit=Box(cart,At(0,.78f,0),At(1.67f,1.42f,2.36f),true);
                level.Register<FarmWorks>(hit,1);fixedHits.Add(hit);
            }
            Art("Wagon frame",cart,default,()=>
            {
                m.Box(At(0,.53f,0),At(1.33f,.19f,2.3f),Iron,Zinc);
                for(int side=-1;side<2;side+=2)
                {
                    m.Box(At(side*.49f,.39f,0),At(.17f,.21f,2.27f),Ink,Zinc);
                    Beam(At(side*.56f,.41f,.83f),At(0,.45f,1.89f),.108f,Pine);
                    m.Box(At(side*.59f,.51f,-1.19f),At(.2f,.137f,.066f),Paint,Grain,.34f);
                }
                Bar(At(-.95f,.41f,0),At(.95f,.41f,0),.085f,Ink);
                Bar(At(0,.46f,1.79f),At(0,.46f,1.98f),.061f,Brass);
            });
            tipBed=Node(cart,"Tip piston",At(0,.68f,-1.11f));
            var trailer=Art("Enamel sides",tipBed,V.forward*1.11f,()=>
            {
                m.Box(V.zero,At(1.69f,.115f,2.39f),Larch,Timber);
                for(int j=0;j<4;j++)for(int s=-1;s<=1;s+=2)
                {
                    float h=.138f+j*.153f;
                    m.Box(At(s*.81f,h,0),At(.079f,.144f,2.41f),j==3?Sun:Pine,Timber);
                    m.Box(At(0,h,s*1.16f),At(1.59f,.144f,.07f),j==3?Sun:Pine,Timber);
                    m.Box(At(s*.86f,.313f,(j-1.5f)*.751f),At(.051f,.734f,.093f),Iron,Zinc);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    m.Box(At(i*.56f,.33f,-1.22f),At(.096f,.72f,.065f),Ink);
                    m.Box(At(0,.318f,i*1.23f),At(.53f,.292f,.032f),Wheat);
                    for(int j=-1;j<=1;j++)m.Box(At(.115f*j,.32f,i*1.261f),At(.051f,.21f,.021f),Paint);
                }
            });
            fill=Art("Crop load",trailer,V.up*.043f,()=>
            {
                m.Box(V.up*.243f,At(1.52f,.471f,2.21f),0xe8ab42,Rough);
                m.Bulb(V.up*.442f,At(.751f,.343f,1.11f),Sun,9,Rough,0);
            });
            straw=Art("Tied straw",trailer,At(0,.64f,.87f),()=>
            {
                Bar(V.left*.732f,V.right*.732f,.277f,Wheat,10);
                for(int i=-1;i<=1;i+=2)Bar(At(.48f*i,0,0),At(.54f*i,0,0),.29f,Oak);
            });
            for(int i=0;i<2;i++)
            {
                wheels[i]=Art("Wagon tyres",cart,At((i==0?-1:1)*.942f,.422f,0),()=>
                {
                    Bar(V.left*.144f,V.right*.144f,.411f,Ink,16);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Bar(V.zero,V.right*(j*.157f),.242f,Cream,12);
                        Bar(V.zero,V.right*(j*.196f),.122f,Paint,10);
                    }
                    for(int j=0;j<16;j++)
                    {
                        var rot=Quaternion.Euler(j*22.5f,0,0);
                        m.Block(rot*(V.up*.401f),V.right*.157f,rot*(V.up*.028f),rot*(V.forward*.044f),0x353332);
                    }
                });
                if(level!=null)tow[i]=Art("Pack ropes",root,V.zero,()=>m.Box(V.up*.5f,At(.052f,1,.052f),Wheat,Timber));
            }
            drawbar=Art("Hitch drawbar",root,V.zero,()=>m.Box(V.up*.5f,At(.093f,1,.109f),Iron,Zinc));
            equipment=Node(root,"Farm implements");
            for(int i=1;i<fittings.Length;i++)
                if(i!=Machinery.Cart)fittings[i]=Node(equipment,"Attachment "+i);
            var plough=fittings[(int)Implement.Plough];
            primaryPlough=Art("Three furrow plough",plough,V.zero,Plough);
            secondPlough=Art("Three furrow plough",plough,V.right*(WorldQuery.Grid*.5f),Plough);
            extension=Art("Folding crossbar",plough,V.zero,()=>
            {
                m.Box(At(0,.641f,.13f),At(2.02f,.163f,.158f),Paint,Zinc);
                for(int i=-1;i<=1;i+=2)
                    Beam(At(i*.923f,.625f,.13f),At(i*.22f,.39f,.04f),.083f,Iron);
            });
            var drill=fittings[1];
            Art("Seed hopper",drill,default,Drill);
            levelSeed=Art("Seed gauge",drill,At(0,.65f,-.39f),()=>m.Box(At(0,.188f,0),At(.17f,.376f,.054f),Sun,Grain,.4f));
            var header=fittings[2];
            Art("Grain cutter",header,default,Header);
            rotary=Art("Reel",header,At(0,.646f,.33f),Reel);
            for(int i=3;i<=4;i++)Art("Applicator "+i,fittings[i],default,()=>Applicator(i==4));
            tongue=Art("Implement yoke",equipment,V.zero,DrawYoke);
            if(level!=null)guideRails=Art("Dock guides",root,V.zero,()=>
            {
                for(int i=0;i<9;i++)
                for(int side=-1;side<=1;side+=2)
                {
                    var mark=At(1.1f*side,.055f,-2.65f-i*.65f);
                    m.Box(mark,At(.157f,.047f,.393f),Pine,Zinc);
                    m.Box(mark+V.up*.034f,At(.107f,.039f,.331f),i<5?Ice:Sun,Grain,.68f);
                }
            });
            tractorTank=Art("Grain hopper",root,default,()=>
            {
                m.Box(At(0,1.26f,0),At(1.43f,.248f,.711f),Pine,Zinc);
                m.Box(At(0,1.56f,0),At(1.57f,.42f,.845f),Paint,Timber);
                m.Box(At(0,1.79f,0),At(1.65f,.084f,.958f),Wheat);
                m.Box(At(0,1.84f,0),At(1.43f,.042f,.775f),Ink);
                for(int i=-1;i<=1;i+=2)Post(At(i*.51f,.57f,0),.7f,.126f,Iron);
            });
            stock=Art("Rye in header",tractorTank,V.up*1.859f,()=>m.Bulb(V.zero,At(.699f,.316f,.385f),Sun,9,Rough,0));
            auger=Art("Grain auger",root,default,()=>
            {
                Bar(V.zero,V.up,.097f,Larch,9);
                for(int i=0;i<3;i++)Bar(V.up*(i*.44f),V.up*(i*.44f+.035f),.12f,Ink);
            });
            if(level==null)return;
            grain=Node(root,"Pour");
            for(int i=0;i<kernels.Length;i++)
                kernels[i]=Art("Falling seed",grain,V.zero,()=>m.Box(V.zero,At(.103f,.144f,.083f),Sun,Grain,.18f));
        }

        void DisplayTool(Implement tool,int width)
        {
            Show(equipment,tool!=Implement.None);
            for(int j=1;j<fittings.Length;j++)Show(fittings[j],j==(int)tool);
            // Two sets of shares on a common crossbar, never scaled-up wheels.
            bool plough=tool==Implement.Plough;
            equipment.localScale=At(plough?1:width,1,1);
            if(!plough)return;
            primaryPlough.localPosition=width==2?V.left*(WorldQuery.Grid*.5f):V.zero;
            Show(secondPlough,width==2);
            Show(extension,width==2);
        }

        void Drill()
        {
            m.Box(At(0,.72f,0),At(1.49f,.23f,.634f),Pine,Timber);
            m.Box(At(0,.932f,0),At(1.536f,.29f,.76f),Paint,Zinc);
            m.Box(At(0,1.11f,0),At(1.58f,.094f,.79f),Wheat);
            m.Box(At(0,.96f,0),At(1.61f,.07f,.77f),Brass);
            for(int j=-3;j<=3;j++)
            {
                V d=V.right*(j*.217f);
                Bar(d+At(0,.68f,0),d+At(0,.24f,-.26f),.032f,Iron);
                Bar(d+At(-.027f,.172f,-.25f),d+At(.027f,.172f,-.25f),.151f,Ink,9);
                m.Box(d+At(0,.187f,.25f),At(.072f,.32f,.164f),Iron,Zinc);
            }
            for(int i=-1;i<2;i+=2)Bar(At(i*.65f,.294f,0),At(i*.827f,.294f,0),.272f,Ink);
        }
        void Header()
        {
            m.Box(At(0,.239f,0),At(1.63f,.14f,1.03f),Paint,Zinc);
            m.Box(At(0,.474f,-.43f),At(1.65f,.485f,.114f),Pine,Zinc);
            for(int s=-1;s<=1;s+=2)
            {
                V a=V.right*(.813f*s);
                Beam(a+At(0,.25f,-.34f),a+At(0,.65f,.36f),.112f,Paint);
                m.Triangle(a+At(0,.163f,-.44f),a+At(0,.63f,-.36f),a+At(0,.168f,.93f),Paint,Zinc);
                Bar(a+At(0,.65f,.31f),a+At(.089f*s,.65f,.31f),.14f,Brass);
            }
            for(int j=-6;j<=6;j++)
            {
                var a=At(j*.125f,.239f,.45f);
                m.Triangle(a-V.right*.064f,a+V.forward*.348f,a+V.right*.064f,Cream,Zinc);
            }
        }
        void Reel()
        {
            Bar(V.left*.82f,V.right*.82f,.063f,Ink);
            for(int j=0;j<6;j++)
            {
                V d=Quaternion.Euler(60*j,0,0)*At(0,.331f,0);
                Bar(d-V.right*.765f,d+V.right*.765f,.041f,Sun,6);
                for(int i=-1;i<=1;i++)Bar(V.right*(.742f*i),d+V.right*(.742f*i),.021f,Iron,5);
                for(int i=-4;i<=4;i++)Bar(d+V.right*(.16f*i),d*1.26f+V.right*(.16f*i),.012f,Iron,4);
            }
        }
        void Applicator(bool tank)
        {
            m.Box(At(0,.353f,0),At(1.68f,.183f,.91f),Ink,Zinc);
            if(tank)
            {
                Bar(At(-.755f,.936f,0),At(.755f,.936f,0),.472f,Pond,12);
                for(int i=-1;i<2;i+=2)Bar(At(.45f*i,.936f,0),At(.55f*i,.936f,0),.495f,Cream);
            }
            else m.Ring(At(0,.424f,0),At(0,1.16f,0),.29f,.748f,10,Brass,Zinc,false);
            for(int i=-1;i<2;i+=2)Bar(At(.576f*i,.28f,0),At(.77f*i,.28f,0),.266f,Ink);
            Bar(At(-.847f,.37f,-.6f),At(.847f,.37f,-.6f),.062f,Pine);
            for(int j=0;j<7;j++)Bar(At(-.75f+.25f*j,.393f,-.6f),At(-.75f+.25f*j,.244f,-.64f),.04f,Brass);
        }
        void DrawTransport(WorldState w,Worker local)
        {
            var a=w.Works;
            Show(cart,a.HasCart);
            V goal=a.CartAt;
            bool snap=frame<=1||V.SqrMagnitude(cart.position-goal)>64;
            float alpha=snap?1:1-Exp(-delta*17);
            var owner=WorldQuery.Player(w,a.Puller);
            var rotation=Quaternion.Euler(0,a.CartYaw,0);
            bool air=owner!=null&&owner.Flying;
            if(air)goal.y+=.12f*Sin(time*2);
            cart.SetPositionAndRotation(V.Lerp(cart.position,goal,alpha),Quaternion.Slerp(cart.rotation,rotation,alpha));
            if(!snap&&!air)rolling+=V.Dot(cart.position-previousCart,cart.forward)*138;
            previousCart=cart.position;
            for(int i=0;i<2;i++)
            {
                wheels[i].localRotation=Quaternion.Euler(rolling,0,0);
                Show(tow[i],air);
                if(air)Connect(tow[i],cart.TransformPoint(At(i==0?-.81f:.81f,1.1f,0)),owner.Pos+V.up*.52f);
            }
            cart.localScale=V.one*(a.Installed(Kit.Trailer)?1.23f:1);
            Show(drawbar,owner!=null&&!air);
            if(owner!=null&&!air)
            {
                var hand=owner.Pos+V.up*(owner.Tractor?.58f:.92f);
                if(owner.Tractor)hand-=Quaternion.Euler(0,owner.Yaw,0)*V.forward*1.6f;
                Connect(drawbar,cart.TransformPoint(At(0,.45f,1.9f)),hand);
            }
            Show(straw,a.Cart[3]>0);
            bool pouring=a.Pour>0;
            bool tipping=pouring&&a.FromCart;
            float arc=Sin(PI*Clamp01(a.Pour/1.35f));
            tipBed.localRotation=Quaternion.Euler(tipping?-29*arc:0,0,0);
            Show(fill,a.CartCount>0||tipping);
            fill.localScale=At(1,Max(tipping?a.Pour/1.35f:0,(float)a.CartCount/a.CartCapacity),1);
            var driver=TractorActions.TractorDriver(w);
            V pos=driver?.Pos??w.Tractor.Pos;
            float yaw=driver?.Yaw??w.Tractor.Yaw;
            var rot=Quaternion.Euler(0,yaw,0);
            bool header=a.Tool==Implement.Header;
            bool working=a.Lowered&&driver!=null;
            lever=MoveTowards(lever,working?0:.56f,delta*1.67f);
            var pivot=Fieldwork.Hitch(pos,yaw,a.Tool);
            var yard=Machinery.Bay(w,driver,out bool aligned);
            Show(guideRails,yard!=null&&driver==local);
            if(yard!=null)guideRails.SetPositionAndRotation(yard.Pos,yard.Rotation);
            if(aligned)
            {
                pickupAt=yard.World(Machinery.Rack);
                pickupRotation=yard.Rotation*Quaternion.Euler(0,180,0);
            }
            if(pickupReady&&a.Tool==Implement.Drill&&(pivot-pickupAt).sqrMagnitude<5)coupling=1;
            pickupReady=aligned;
            if(a.Tool!=Implement.Drill)coupling=0;
            coupling=MoveTowards(coupling,0,delta*2.45f);
            if(coupling>0)
            {
                var amount=SmoothStep(0,1,coupling);
                var lifted=V.Lerp(pivot+V.up*lever,pickupAt,amount)+V.up*(.15f*Sin(PI*amount));
                equipment.SetPositionAndRotation(lifted,Quaternion.Slerp(rot,pickupRotation,amount));
            }
            else equipment.SetPositionAndRotation(pivot+V.up*lever,rot);
            DisplayTool(a.Tool,a.Width);
            if(working)spin=Repeat(spin+delta*237,360);
            rotary.localRotation=Quaternion.Euler(spin,0,0);
            tongue.localRotation=Quaternion.Euler(-16*Sin(coupling*PI),header?180:0,0);
            levelSeed.localScale=At(1,Max(.01f,(float)a.Seed[a.Grain]/GameRules.Current.Harvest.DrillCapacity),1);
            bool tank=header||a.BinCount>0||a.Bin[3]>0||pouring&&!a.FromCart;
            Show(tractorTank,tank);
            tractorTank.SetPositionAndRotation(pos-rot*V.forward*1.855f,rot);
            tractorTank.localScale=V.one*(a.Installed(Kit.Bin)?1.21f:1);
            stock.localScale=At(1,Max(.01f,(float)a.BinCount/a.BinCapacity),1);
            Show(stock,a.BinCount>0);
            Show(auger,tank);
            spout=MoveTowards(spout,pouring&&!a.FromCart?1:0,delta*5);
            var pivotArm=tractorTank.TransformPoint(At(.43f,1.78f,0));
            var end=V.Lerp(pivotArm+rot*At(.41f,.29f,1.48f),a.PourAt+V.up*2.32f,spout);
            if(tank)Connect(auger,pivotArm,end);
            DrawFlow(a,tipping,spout,end);
        }
        void DrawFlow(FarmWorks a,bool tip,float opening,V end)
        {
            bool spray=a.Lowered&&a.Tool is Implement.Tank or Implement.Spreader;
            bool pouring=a.Pour>0&&(tip||opening>.81f);
            Show(grain,pouring||spray);
            if(!pouring&&!spray)return;
            for(int k=0;k<kernels.Length;k++)
            {
                float phase=Repeat(time*2.3f+k*.117f,1);
                if(pouring)
                {
                    V from=tip?cart.TransformPoint(At(0,1.44f,-1.1f)):end;
                    V destination=a.PourAt+V.up*.93f;
                    kernels[k].position=V.Lerp(from,destination,phase*phase)+At(Sin(k*1.32f),0,Cos(k*5.43f))*(.045f+.175f*phase);
                    kernels[k].localScale=V.one;
                }
                else
                {
                    kernels[k].position=equipment.TransformPoint(At((k-7)*.115f,.37f*(1-phase*phase),-.63f-phase*.47f));
                    kernels[k].localScale=V.one*.43f;
                }
                kernels[k].rotation=Quaternion.Euler(phase*320,k*31,60);
            }
        }
    }
}
