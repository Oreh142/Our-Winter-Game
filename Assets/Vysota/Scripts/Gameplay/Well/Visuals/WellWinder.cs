using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        sealed class Winder
        {
            public Transform Crank,Pail,Water,Cord;
            public V Origin;
            public float Travel;
        }
        readonly Dictionary<int,Winder> wells=new();
        readonly Dictionary<Collider,int> wellHits=new();
        public static V CrankPin(V at)=>at+At(1.26f,1.57f,0);
        public static V Handle(V at,float degrees)=>CrankPin(at)+Quaternion.AngleAxis(145+degrees,V.right)*V.up*.396f;

        void AddWinder(V p,int id)
        {
            var previous=m;m=new CountryMesh();
            var set=wells[id]=new Winder{Origin=p};
            void Drum(float x,float end,float radius,int color){
                for(int j=0;j<12;j++){
                    V rim=Quaternion.AngleAxis(j*30,V.right)*V.up*radius;
                    V next=Quaternion.AngleAxis((j+1)*30,V.right)*V.up*radius;
                    m.Face(new V(x,0,0)+rim,new V(x,0,0)+next,new V(end,0,0)+next,new V(end,0,0)+rim,color,Zinc);
                    m.Triangle(V.right*end,V.right*end+rim,V.right*end+next,color);
                }
            }
            Drum(-1.13f,1.155f,.072f,Coal);
            Drum(-.64f,.64f,.132f,0xad7140);
            for(int n=-4;n<=4;n++)Drum(-.15f+.039f*n,-.116f+.039f*n,.15f,n%2==0?0xe9cf8b:0xb38e53);
            Drum(.966f,1.011f,.174f,Teal);Drum(1.02f,1.095f,.123f,Gold);
            m.Box(At(1.117f,.193f,0),At(.082f,.44f,.077f),0xe4993d,Zinc);
            m.Box(At(1.117f,.15f,-.04f),At(.086f,.25f,.023f),Red,Zinc);
            m.Beam(At(1.079f,.396f,0),At(1.442f,.396f,0),.108f,0xbc3124);
            m.Beam(At(1.368f,.396f,0),At(1.449f,.396f,0),.125f,0xffd679);
            set.Crank=Group("Ворот");set.Crank.position=p+At(0,1.57f,0);
            m.Box(V.down*.5f,At(.038f,1,.038f),0xfbe2ac,Timber);
            set.Cord=Group("Пеньковый канат");set.Cord.position=p+At(-.15f,1.56f,-.13f);
            m.Ring(V.zero,V.up*.302f,.143f,.18f,10,0x5a8084,Zinc,false);
            m.Ring(V.up*.28f,V.up*.32f,.197f,.197f,10,White,Grain,false);
            m.Ring(V.up*.035f,V.up*.063f,.166f,.166f,10,0x36484c,Zinc,false);
            for(int s=-1;s<=1;s+=2){
                m.Beam(V.up*.27f+V.right*.18f*s,V.up*.398f,.027f,Tin);
            }
            set.Pail=Group("Ведро");
            m.Ring(V.up*.24f,V.up*.266f,.166f,.166f,10,0x56ddd9,Grain,true,0,.66f);
            set.Water=Group("Вода в ведре");set.Water.SetParent(set.Pail,false);
            m=previous;
            DrawWinder(set,null,0);
        }
        static void DrawWinder(Winder a,Worker p,float dt){
            a.Travel=p?.Depth??MoveTowards(a.Travel,0,dt*550);
            a.Crank.localRotation=Quaternion.AngleAxis(145+a.Travel,V.right);
            float offset=a.Travel/WellWinch.WellTurns;
            a.Pail.position=a.Origin+At(-.15f,1.033f-.87f*offset,-.13f);
            a.Cord.localScale=At(1,.126f+.87f*offset,1);
            a.Water.gameObject.SetActive(p?.FullBucket==true);
        }
        public void PumpWells(WorldState w,float dt)
        {
            foreach(var s in w.Sites){
                if(s.Kind!=SiteKind.Well)continue;
                if(!wells.TryGetValue(s.Id,out var a)){
                    var previous=m;m=new CountryMesh();
                    Well(s.Pos,s.Id);Group("Питьевая вода");m=previous;
                    a=wells[s.Id];
                }
                DrawWinder(a,WellWinch.AtWell(w,s.Id),dt);
            }
        }
    }
}
