using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Vysota
{
    internal sealed partial class FishPens
    {
        sealed class PenView
        {
            public int Id;
            public Transform Root;
            public readonly List<Collider> Hits=new();
            public readonly SkyFish[] Fish=new SkyFish[FishBreeding.PenPlaces];
            public readonly Transform[] Lamps=new Transform[FishBreeding.PenPlaces];
        }
        readonly List<PenView> builtPens=new();
        Transform previewPen;
        internal Transform PenMarker=>previewPen;
        static float Half => FishBreeding.PenHalf;
        const float Gate = 1.1f;

        Transform PenPart(Transform parent,string name,MeshFilter prefab,V offset)
        {
            var t=Object.Instantiate(prefab,parent,false).transform;
            t.name=name;
            t.localPosition=offset;
            return t;
        }
        public void PreviewPen(V center,bool valid)
        {
            if(!root)return;
            var prefab=valid?view.PenOK:view.PenBlocked;
            if(!previewPen)previewPen=PenPart(root,"Fence Preview",prefab,center);
            var filter=previewPen.GetComponent<MeshFilter>();
            if(filter.sharedMesh!=prefab.sharedMesh)filter.sharedMesh=prefab.sharedMesh;
            previewPen.localPosition=center;
            if(!previewPen.gameObject.activeSelf)previewPen.gameObject.SetActive(true);
        }
        public void HidePenPlan()
        {
            if(previewPen&&previewPen.gameObject.activeSelf)previewPen.gameObject.SetActive(false);
        }

        PenView MakePen(FishPen pen)
        {
            var view=new PenView{Id=pen.Id,Root=PenPart(root,"Pen #"+pen.Id,pen.Kind==MountKind.Whale?this.view.WhalePen:this.view.SparkPen,pen.Pos)};
            void Wall(V center,V size,bool trigger=false)
            {
                var c=view.Root.gameObject.AddComponent<BoxCollider>();
                c.center=center;c.size=size;c.isTrigger=trigger;
                level.Register<FishPen>(c,pen.Id,(int)pen.Kind);view.Hits.Add(c);
            }
            Wall(At(0,.51f,Half),At(2*Half+.13f,1.02f,.16f));
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                Wall(At(side*Half,.51f,0),At(.16f,1.02f,2*Half+.13f));
                Wall(At(side*(Half+Gate)*.5f,.52f,-Half),At(Half-Gate,1.04f,.16f));
                Wall(At(side*Gate,1.45f,-Half),At(.21f,2.9f,.21f));
                view.Lamps[i]=PenPart(view.Root,"Saddle",this.view.PenLamp,At(side*.92f,3.02f,-Half));
            }
            Wall(At(0,1.44f,-Half),At(2.4f,2.85f,.26f),true);
            Wall(At(0,.01f,0),At(Half*2,.05f,Half*2),true);
            return view;
        }
        void RemovePenView(int index)
        {
            var view=builtPens[index];
            foreach(var hit in view.Hits)level.Unregister(hit);
            foreach(var fish in view.Fish)fish?.Dispose();
            if(view.Root){view.Root.gameObject.SetActive(false);Object.Destroy(view.Root.gameObject);}
            builtPens.RemoveAt(index);
        }
        void DisposeBuiltPens()
        {
            while(builtPens.Count>0)RemovePenView(builtPens.Count-1);
            previewPen=null;
        }
        void TickBuiltPens(WorldState w,int sparks,int whales)
        {
            var pens=w.Nursery.Pens;
            for(int i=0;i<pens.Count;i++)
            {
                var pen=pens[i];
                while(i<builtPens.Count&&builtPens[i].Id!=pen.Id)RemovePenView(i);
                if(i>=builtPens.Count)builtPens.Add(MakePen(pen));
                var view=builtPens[i];
                if(view.Root.localPosition!=pen.Pos)view.Root.localPosition=pen.Pos;
                bool big=pen.Kind==MountKind.Whale;
                int present=big?whales:sparks;
                if(big)whales-=FishBreeding.PenPlaces;else sparks-=FishBreeding.PenPlaces;
                for(int j=0;j<FishBreeding.PenPlaces;j++)
                {
                    bool show=j<present;
                    if(view.Lamps[j].gameObject.activeSelf!=show)view.Lamps[j].gameObject.SetActive(show);
                    var fish=view.Fish[j];
                    if(!show)
                    {
                        if(fish!=null&&fish.Root.gameObject.activeSelf)fish.Root.gameObject.SetActive(false);
                        continue;
                    }
                    if(fish==null)
                    {
                        view.Fish[j]=fish=new SkyFish(view.Root,big,pen.Id+j);
                        fish.Root.localScale=V.one*(big?.245f:1.06f);
                        var body=fish.Root.gameObject.AddComponent<BoxCollider>();
                        body.isTrigger=true;
                        body.size=big?At(3.33f,3.02f,8.77f):At(.59f,.58f,1.758f);
                        level.Register<FishPen>(body,pen.Id,(int)pen.Kind);
                        view.Hits.Add(body);
                    }
                    var tr=fish.Root;
                    if(!tr.gameObject.activeSelf)tr.gameObject.SetActive(true);
                    float phase=swimClock*(big?.47f:.68f)+j*PI+pen.Id*.67f;
                    tr.localPosition=At(Cos(phase)*1.19f,1.31f+j*.52f+.18f*Cos(phase*2),Sin(phase)*1.19f);
                    tr.localRotation=Quaternion.Euler(7*Sin(phase*2),-phase*Rad2Deg,6);
                    fish.Tick(swimClock,false);
                }
            }
            while(builtPens.Count>pens.Count)RemovePenView(builtPens.Count-1);
        }
    }
}
