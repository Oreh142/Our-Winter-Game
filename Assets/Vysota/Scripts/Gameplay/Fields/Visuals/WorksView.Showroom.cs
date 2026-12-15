using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class WorksView
    {
        // This constructor builds the same transport parts in the isolated tuning
        // bay. There is no level, collider, particle system, driver or network state.
        WorksView(Transform display)
        {
            kit=new SkyMotorParts(display,"Display implements");
            root=kit.Root;
            SetUpTransport();
        }

        internal sealed class Showroom : IDisposable
        {
            readonly Transform carriage;
            readonly TractorRig tractor;
            readonly WorksView rack;
            readonly Model nursery;
            readonly MeshRenderer[] samples;
            bool showingCage;
            int mounted,requested=-1,installed=-1,width=1;
            bool trailer,bin;
            float travel=1,reel;
            internal float Distance {get;private set;}=7.96f;
            internal bool Moving=>!showingCage&&(mounted!=requested||travel<1||mounted==(int)Implement.Header);

            internal Showroom(Transform turntable)
            {
                carriage=Node(turntable,"Tractor display");
                tractor=new TractorRig(carriage);
                rack=new WorksView(carriage);
                nursery=new Model{root=Node(turntable,"Display cage")};
                rack.MakeCage(nursery);
                var crane=nursery.root;
                crane.localScale=V.one*.665f;
                crane.localPosition=V.back*.81f;
                nursery.water.localScale=At(1,1,3.41f);
                nursery.net.localScale=V.one*.79f;
                nursery.net.localPosition=At(0,.914f,3.41f);
                nursery.rope.localPosition=At(0,1.916f,3.41f);
                nursery.rope.localScale=At(1,.97f,1);
                Show(nursery.lit,false);
                Show(crane,false);
                samples=turntable.GetComponentsInChildren<MeshRenderer>(true);
                Show(rack.fill,false);
                Show(rack.straw,false);
                Show(rack.stock,false);
                Show(rack.levelSeed,false);
            }

            internal void Style(uint style)=>tractor.Style(style);

            internal void Fit(int product,int actual,FarmWorks a,Kit upgrade,bool preview)
            {
                bool Equipped(Kit type)=>a.Installed(type)||preview&&upgrade==type;
                showingCage=upgrade is Kit.AutoFeed or Kit.Deep;
                Show(nursery.root,showingCage);
                Show(carriage,!showingCage);
                if(showingCage)
                {
                    Show(nursery.feeder,Equipped(Kit.AutoFeed));
                    Show(nursery.spool,Equipped(Kit.Deep));
                    Distance=8.09f;
                    return;
                }
                tractor.Motor(Equipped(Kit.Motor));
                width=Equipped(Kit.Wide)?2:1;
                trailer=Equipped(Kit.Trailer);
                bin=Equipped(Kit.Bin);
                // Replay the approach after the host confirms a real installation.
                if(requested<0||actual!=installed&&actual==product&&actual!=0)
                {
                    mounted=product;
                    travel=product==0?1:0;
                }
                requested=product;
                installed=actual;
            }

            internal void Tick(float dt)
            {
                if(showingCage)return;
                if(mounted!=requested)
                {
                    travel=MoveTowards(travel,0,dt*4.8f);
                    if(travel<=0||mounted==0){mounted=requested;travel=0;}
                }
                else travel=MoveTowards(travel,1,dt*1.87f);
                bool cart=mounted==Machinery.Cart;
                var tool=cart?Implement.None:(Implement)mounted;
                bool header=tool==Implement.Header;
                float slide=SmoothStep(1,0,travel);
                float lift=SmoothStep(0,1,InverseLerp(.68f,0,slide))*.38f+.056f*Sin(PI*travel);
                float approach=slide*1.08f;
                float centre=mounted==0?0:cart?(trailer?1.97f:1.56f):header?-.28f:
                    tool==Implement.Plough?.74f:.52f;
                float shrink=cart?(trailer?.73f:.81f):header?.89f:.965f;
                float k=1-Exp(-13*dt);
                carriage.localScale=V.Lerp(carriage.localScale,V.one*shrink,k);
                carriage.localPosition=V.Lerp(carriage.localPosition,V.forward*(centre*shrink),k);
                Distance=Lerp(Distance,cart?7.87f:mounted==0?7.19f:7.85f,k);

                rack.DisplayTool(tool,width);
                rack.equipment.localPosition=Fieldwork.Hitch(V.zero,0,tool)+V.up*lift+
                    (header?V.forward:V.back)*approach;
                rack.tongue.localRotation=Quaternion.Euler(-11*Sin(PI*travel),header?180:0,0);
                reel=Repeat(reel+dt*73,360);
                rack.rotary.localRotation=Quaternion.Euler(reel,0,0);

                Show(rack.tractorTank,header);
                Show(rack.auger,header);
                if(header)
                {
                    var hopper=rack.tractorTank;
                    hopper.localPosition=V.back*1.855f+V.up*(slide*.61f);
                    hopper.localScale=V.one*(bin?1.21f:1);
                    var a=hopper.TransformPoint(At(.43f,1.78f,0));
                    ConnectLocal(rack.auger,a,At(.41f,.29f,1.48f));
                }
                Show(rack.cart,cart);
                Show(rack.drawbar,cart&&travel>.73f);
                if(cart)
                {
                    float scale=trailer?1.23f:1;
                    rack.cart.localScale=V.one*scale;
                    rack.cart.localPosition=V.back*(1.79f+1.9f*scale+approach);
                    var start=rack.cart.TransformPoint(At(0,.45f,1.9f));
                    ConnectLocal(rack.drawbar,start,At(0,.58f,-1.6f)-rack.root.InverseTransformPoint(start));
                }
            }

            // Fit the complete model even when the user looks down the length
            // of a raised header or trailer. Skip the turntable and hidden tools.
            internal float Framing(V focus,Quaternion tilt,float fieldOfView,float aspect)
            {
                var inverse=Quaternion.Inverse(tilt);
                float ky=1.06f/Tan(fieldOfView*.5f*Deg2Rad),kx=ky/aspect;
                float distance=Distance;
                V up=inverse*V.up;
                float c=Abs(up.y),s=Abs(up.z);
                foreach(var part in samples)
                {
                    if(!part.gameObject.activeInHierarchy||part.transform==carriage.parent)continue;
                    Bounds box=part.bounds;
                    V centre=inverse*(box.center-focus);
                    V e=box.extents;
                    distance=Max(distance,(Abs(centre.x)+e.x)*kx-centre.z+s*e.y+c*e.z);
                    distance=Max(distance,(Abs(centre.y)+c*e.y+s*e.z)*ky-centre.z+s*e.y+c*e.z);
                }
                return distance;
            }

            void ConnectLocal(Transform part,V start,V delta)
            {
                part.localPosition=rack.root.InverseTransformPoint(start);
                part.localRotation=Quaternion.FromToRotation(V.up,delta);
                part.localScale=At(1,delta.magnitude,1);
            }

            public void Dispose()
            {
                tractor.Dispose();
                rack.Dispose();
            }
        }
    }
}
