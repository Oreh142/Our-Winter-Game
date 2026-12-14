using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel : IDisposable
    {
        readonly FarmScenery view;
        readonly Transform root;
        readonly Transform train;
        public readonly RailMotion Rail=new();
        float decorClock=-1;
        public Vector3 TrainPosition=>train.position;

        public FarmLevel(FarmScenery scenery,Transform session)
        {
            view=scenery;
            root=session;
            train=view.Train;
            BindGrove();
            BindPens();
            DrawWinder(null,0);
            Tick(Daylight.Postcard,0);
        }

        public int Landmark(Collider c) => !c ? 0 : c==view.Depot ? 2 : c==view.Well ? 1 : 0;

        public void Tick(float secs,float dispatch,int order=0,float dt=0,bool host=true,bool alarm=false)
        {
            if(!root)return;
            LevelLighting.Update(secs);
            Rail.Tick(order,dispatch,dt,host);
            train.localPosition=Rail.Position;
            bool visible=Rail.Elapsed<RailTrajectory.Turn-.05f||Rail.Elapsed>WorldQuery.TrainDuration-RailTrajectory.Turn+.05f;
            if(train.gameObject.activeSelf!=visible)train.gameObject.SetActive(visible);
            // Keep moving parts and smoke on a render clock between guest snapshots.
            // Daylight and arrival gameplay still use the replicated time.
            if(host || decorClock<0 || Abs(secs-decorClock)>1f)decorClock=secs;
            else decorClock=Lerp(decorClock+dt,secs,dt*4f);
            secs=decorClock;
            FreightDetails(secs,Rail.Speed,alarm);
            DriftRoute(secs);
            view.Sails.localRotation=Quaternion.Euler(0,0,-secs*6);
            for(int i=0;i<view.Balloons.Length;i++)
            {
                float t=secs*PI/30+i*2.62f;
                view.Balloons[i].localPosition=At(Sin(t)*3.2f,Sin(2*t)*1.45f,Cos(t)*2.3f);
                view.Balloons[i].localRotation=Quaternion.Euler(0,secs*1.5f,Sin(t*2)*4.2f);
            }
        }

        public void Dispose()
        {
            DisposeGrove();
            DisposePens();
            Shader.SetGlobalVector("_VysotaAmbient",Vector4.zero);
        }
    }
}
