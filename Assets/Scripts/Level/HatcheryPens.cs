using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class FarmLevel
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
        readonly Mesh[] nurseryMeshes=new Mesh[5];
        Transform previewPen;
        static float Half => FishBreeding.PenHalf;
        const float Gate = 1.1f;

        // The preview and the finished fence share the exact same footprint.
        // Two production meshes, two illuminated wireframes and one lamp are
        // shared by all the islands and destroyed with the other landscape assets.
        Mesh NurseryMesh(int key)
        {
            if(nurseryMeshes[key])return nurseryMeshes[key];
            var d=new CountryMesh();
            bool plan=key>=3;
            int trim=key==1?Red:key==2?Teal:key==3?0x72fcd0:0xf75830;
            int wood=plan?trim:0x966338;
            float glow=plan?.94f:0;
            if(key==0)
            {
                d.Ring(V.zero,V.up*.23f,.092f,.074f,6,0xffca59,Grain,true,0,1);
                d.Ring(V.up*.23f,V.up*.33f,.113f,.022f,6,Tin);
                return nurseryMeshes[0]=Keep(d.Bake("Маячок питомника"));
            }
            void Post(float x,float z,float h)
            {
                var a=At(x,0,z);
                d.Box(a+V.up*h*.5f,At(.16f,h,.16f),wood,Timber,glow);
                d.Box(a+V.up*(h-.21f),At(.18f,.25f,.18f),trim,Grain,glow);
                if(plan)return;
                d.Box(a+V.up*.106f,At(.22f,.21f,.22f),Tin,Zinc);
                d.Box(a+V.up*(h-.42f),At(.19f,.06f,.19f),White);
                d.Ring(a+V.up*h,a+V.up*(h+.1f),.147f,.083f,4,Bark);
            }
            void Rail(V a,V b)
            {
                V mid=(a+b)*.5f;
                V span=b-a;
                var size=At(Abs(span.x)+.066f,.119f,Abs(span.z)+.066f);
                d.Box(mid+V.up*.38f,size,wood,Timber,glow);
                d.Box(mid+V.up*.78f,size,trim,Timber,glow);
                if(plan)d.Box(mid+V.up*.05f,size,trim,Grain,glow);
            }
            Rail(At(-Half,0,Half),At(Half,0,Half));
            Post(0,Half,1.06f);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*Half;
                Post(x,Half,1.42f);
                Post(x,0,1.03f);
                Post(x,-Half,1.26f);
                Post(side*Gate,-Half,2.86f);
                Rail(At(x,0,-Half),At(x,0,Half));
                Rail(At(x,0,-Half),At(side*Gate,0,-Half));
                d.Beam(At(side*Gate,2.14f,-Half),At(side*.57f,2.64f,-Half),.102f,wood,Timber);
            }
            var lintel=At(0,2.66f,-Half);
            d.Box(lintel,At(2.54f,.48f,.18f),trim,Grain,glow);
            if(plan)
            {
                for(int s=-1;s<=1;s+=2)
                    d.Beam(At(.53f*s,.08f,-Half-.55f),At(0,.08f,-Half+.22f),.104f,trim);
                for(int j=-2;j<=2;j++)
                    d.Box(At(j*.87f,.055f,0),At(.57f,.06f,.068f),trim,Grain,1);
            }
            else
            {
                // Painted fish on the crossbeam, with backlit eyes and a forked tail.
                d.Box(lintel+V.up*.28f,At(2.77f,.085f,.61f),Bark,Timber);
                d.Box(lintel+V.up*.341f,At(2.7f,.051f,.52f),Tin,Zinc);
                for(int face=-1;face<=1;face+=2)
                {
                    V front=lintel+V.forward*face*.098f;
                    V right=V.right*face;
                    d.Face(front-right*.37f,front+V.up*.155f,front+right*.39f,front-V.up*.155f,White);
                    d.Triangle(front-right*.29f,front-right*.565f-V.up*.16f,front-right*.565f+V.up*.16f,White);
                    d.Box(front+right*.18f+V.up*.031f+V.forward*face*.014f,At(.056f,.053f,.022f),Coal);
                    for(int s=-1;s<=1;s+=2)
                        d.Box(front+right*s*.89f,At(.32f,.044f,.03f),Gold,Grain,.65f);
                }
                for(int j=-3;j<=3;j++)d.Box(At(j*.295f,.017f,-Half),At(.272f,.045f,.72f),
                    j%2==0?0xb48a51:0x856040,Timber);
                for(int side=-1;side<=1;side+=2)
                {
                    V p=At(side*Gate,1.14f,-Half);
                    for(int j=0;j<4;j++)
                        d.Ring(p+V.up*(j*.054f),p+V.up*(j*.054f+.045f),.131f,.135f,8,0xc79a61,Timber,false);
                }
                var top=At(-Half,3.14f,Half);
                d.Box(top-V.up*.98f,At(.062f,2,.062f),Tin);
                d.Bulb(top,V.one*.106f,Gold,6,Grain,0);
                for(int i=0;i<6;i++)
                {
                    V Flag(int k)=>top+At(.22f*k,-.098f-.042f*k,.118f*Sin(k*1.31f));
                    V a=Flag(i),b=Flag(i+1);
                    d.Face(a,b,b-V.up*(.55f-.055f*(i+1)),a-V.up*(.55f-.055f*i),i==1?White:trim,Rough,.2f,200);
                }
            }
            return nurseryMeshes[key]=Keep(d.Bake(plan?"Разметка загона":"Рыбный двор"));
        }

        Transform PenPart(Transform parent,string name,int index,V offset)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=offset;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=NurseryMesh(index);
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            return t;
        }
        public void PreviewPen(V center,bool valid)
        {
            if(!root)return;
            int key=valid?3:4;
            if(!previewPen)previewPen=PenPart(root,"Проект изгороди",key,center);
            var filter=previewPen.GetComponent<MeshFilter>();
            if(filter.sharedMesh!=NurseryMesh(key))filter.sharedMesh=NurseryMesh(key);
            previewPen.localPosition=center;
            if(!previewPen.gameObject.activeSelf)previewPen.gameObject.SetActive(true);
        }
        public void HidePenPlan()
        {
            if(previewPen&&previewPen.gameObject.activeSelf)previewPen.gameObject.SetActive(false);
        }

        PenView MakePen(FishPen pen)
        {
            var view=new PenView{Id=pen.Id,Root=PenPart(root,"Загон № "+pen.Id,(int)pen.Kind,pen.Pos)};
            void Wall(V center,V size,bool trigger=false)
            {
                var c=view.Root.gameObject.AddComponent<BoxCollider>();
                c.center=center;c.size=size;c.isTrigger=trigger;
                penHits.Add(c,pen.Kind);view.Hits.Add(c);
            }
            Wall(At(0,.51f,Half),At(2*Half+.13f,1.02f,.16f));
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                Wall(At(side*Half,.51f,0),At(.16f,1.02f,2*Half+.13f));
                Wall(At(side*(Half+Gate)*.5f,.52f,-Half),At(Half-Gate,1.04f,.16f));
                Wall(At(side*Gate,1.45f,-Half),At(.21f,2.9f,.21f));
                view.Lamps[i]=PenPart(view.Root,"Седло",0,At(side*.92f,3.02f,-Half));
            }
            Wall(At(0,1.44f,-Half),At(2.4f,2.85f,.26f),true);
            Wall(At(0,.01f,0),At(Half*2,.05f,Half*2),true);
            return view;
        }
        void RemovePenView(int index)
        {
            var view=builtPens[index];
            foreach(var hit in view.Hits)penHits.Remove(hit);
            foreach(var fish in view.Fish)fish?.Dispose();
            if(view.Root){view.Root.gameObject.SetActive(false);Object.Destroy(view.Root.gameObject);}
            builtPens.RemoveAt(index);
        }
        void DisposeBuiltPens()
        {
            while(builtPens.Count>0)RemovePenView(builtPens.Count-1);
            previewPen=null;
            System.Array.Clear(nurseryMeshes,0,nurseryMeshes.Length);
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
                        penHits[body]=pen.Kind;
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
