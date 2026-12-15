using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class WorksView
    {
        sealed class Mockup
        {
            internal Transform root;
            internal MeshRenderer[] pieces;
            internal Material paint;
        }
        readonly Dictionary<BuildingKind,Mockup> mockups=new();
        Transform planArea;
        Mockup current;
        MeshFilter boundary;
        void SetUpPlan()
        {
            planArea=Node(root,"Placement");
            boundary=Art("Footprint",planArea,V.zero,()=>m.Box(V.zero,V.one,Ice)).GetComponent<MeshFilter>();
            HidePlan();
        }
        internal void HideOverlays(System.Action<Transform> hide)
        {
            hide(planArea);
            foreach(var mark in rowGuides)hide(mark);
        }
        public void HidePlan()=>Show(planArea,false);
        void ReleasePlan(){current=null;mockups.Clear();}
        public void Plan(BuildingKind kind,V pos,int turn,bool allowed,Material tint)
        {
            if(!mockups.TryGetValue(kind,out var copy))
            {
                var model=MakeBuilding(new Worksite{Kind=kind},true);
                model.root.SetParent(planArea,false);
                copy=new Mockup{root=model.root,pieces=model.root.GetComponentsInChildren<MeshRenderer>(true)};
                mockups.Add(kind,copy);
            }
            if(current!=copy||copy.paint!=tint)
            {
                if(current!=null)Show(current.root,false);
                current=copy;
                Show(copy.root,true);
                if(copy.paint!=tint)
                {
                    foreach(var part in copy.pieces)part.sharedMaterial=tint;
                    copy.paint=tint;
                }
                boundary.sharedMesh=Shape("Outline "+kind+allowed,()=>BlueprintModel(kind,allowed));
            }
            planArea.SetPositionAndRotation(pos,Quaternion.Euler(0,turn*90,0));
            Show(planArea,true);
        }
        void BlueprintModel(BuildingKind kind,bool ok)
        {
            var half=IslandPlan.Half(kind);
            float x=half.x-.035f,z=half.y-.035f;
            int color=ok?Ice:0xff5839;
            void Line(V from,V to,float width=.042f)
            {
                Bar(from-V.up*.036f,to-V.up*.036f,width+.026f,Ink,4);
                Bar(from,to,width,color,4,.77f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                Line(At(-x,.124f,i*z),At(x,.124f,i*z));
                Line(At(i*x,.124f,-z),At(i*x,.124f,z));
                for(int j=-1;j<=1;j+=2)Line(At(i*x,.13f,j*z),At(i*x,.52f,j*z),.069f);
                if(kind!=BuildingKind.Fence)Line(At(i*.47f,.145f,-z-.6f),At(0,.145f,-z-.12f),.079f);
                if(kind==BuildingKind.Shed)
                {
                    // Two broken lines mark the apron, distinct from the building wall.
                    float side=i*Machinery.BayHalf;
                    for(int step=0;step<4;step++)
                    {
                        float start=-Machinery.BayOffset+Machinery.BayHalf-step*.94f;
                        Line(At(side,.096f,start),At(side,.096f,start-.63f),.03f);
                    }
                    float end=-Machinery.BayOffset-Machinery.BayHalf;
                    Line(At(side,.096f,end),At(side*.67f,.096f,end),.036f);
                }
                if(!ok)Line(At(i*x,.3f,-z),At(-i*x,.3f,z),.06f);
            }
        }
    }
}
