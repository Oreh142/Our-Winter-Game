using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        sealed class TimberStand
        {
            public Transform root,body,shadow,bite;
            public BoxCollider hit;
            public Quaternion facing;
            public V outwards;
            public float radius,height,scale,age,rattle,fall;
            public int seen,cuts;
            public bool crashed;
        }

        readonly Dictionary<int,TimberStand> living=new();
        readonly Dictionary<Collider,int> trunks=new();
        readonly Dictionary<int,Mesh> woodShapes=new();
        readonly List<int> cutList=new();
        readonly List<TimberStand> falling=new();
        readonly List<Site> futureTrees=new();
        int groveFrame;
        Transform seedPreview;
        MeshFilter previewRing,previewTree;
        public bool Planting;
        public int TreeTarget(Collider c)=>c&&trunks.TryGetValue(c,out int id)?id:0;

        void DisposeGrove()
        {
            living.Clear();trunks.Clear();woodShapes.Clear();
            cutList.Clear();falling.Clear();futureTrees.Clear();
            Planting=false;
            seedPreview=null;previewTree=previewRing=null;
            groveFrame=0;
        }

        // Four mesh variants per species. The visual only changes scale as a tree
        // grows. All resources, including the two placement markers, belong to Keep().
        static float TimberHeight(int style)=>style switch {2=>4.28f,4=>7.61f,6=>5.21f,_=>6.61f};
        Mesh TimberMesh(int key)
        {
            if(woodShapes.TryGetValue(key,out var value))return value;
            var saved=m;var old=random;
            random=new System.Random(3091+key*43);
            m=new CountryMesh();
            if(key<100)
            {
                int style=key/4;
                float height=TimberHeight(style);
                if(style<2)Tree(V.zero,height,style==0);
                else ParcelTree(V.zero,style,height);
                // Faceted flared buttress roots, also visible at sapling scale.
                for(int i=0;i<6;i++)
                {
                    V d=Circle(i*PI/3+.18f);
                    V edge=V.Cross(d,V.up)*.081f;
                    V foot=d*F(.34f,.66f);
                    V high=V.up*F(.13f,.41f)+d*.11f;
                    m.Triangle(foot-edge,high,foot+edge,0x644731,Timber);
                    m.Triangle(V.zero,foot-edge,high,Bark,Timber);
                    m.Triangle(V.zero,high,foot+edge,Bark,Timber);
                }
            }
            else if(key==100)
            {
                // Fresh heartwood around the cut. The scar widens as more hits land.
                m.Ring(V.down*.62f,V.up*.6f,1,1,10,0x532c18,Timber);
                m.Ring(V.down*.44f,V.up*.41f,1.047f,1.046f,10,0xe6b478,Timber);
                m.Ring(V.down*.077f,V.up*.087f,1.09f,1.09f,10,0x794322,Grain);
                for(int k=0;k<9;k++)
                {
                    V d=Circle(k*PI/4.5f),side=V.Cross(d,V.up);
                    m.Triangle(d-side*.21f,d+side*.22f,d*1.42f+V.up*F(.5f,1.36f),0xf7d699,Timber);
                }
            }
            else
            {
                int tint=key==101?0x66f6a4:0xfa5b36;
                for(int i=0;i<30;i++)
                {
                    V d=Circle(i*PI/15);
                    V b=Circle((i+.81f)*PI/15);
                    m.Face(d*.81f,b*.81f,b*.92f,d*.92f,tint,Grain,.88f);
                    if(i%5==0)m.Triangle(d*.62f,d*.78f,b*.78f,tint,Grain,0,.91f);
                }
                if(key==102)
                    for(int i=-1;i<=1;i+=2)
                        m.Beam(At(-.49f,.019f,-.49f*i),At(.49f,.019f,.49f*i),.096f,tint,Grain,.038f);
            }
            value=Keep(m.Bake("Лес • "+key));
            woodShapes.Add(key,value);
            m=saved;random=old;
            return value;
        }

        MeshFilter GrovePart(Transform parent,string label,Mesh shape)
        {
            var tr=new GameObject(label).transform;
            tr.SetParent(parent,false);
            var filter=tr.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh=shape;
            var renderer=tr.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return filter;
        }
        static int TreeKey(V p)=>Forestry.TreeStyle(p)*4+(Forestry.TreeHash(p)>>5&3);
        public void HideSprout()
        {
            if(seedPreview&&seedPreview.gameObject.activeSelf)seedPreview.gameObject.SetActive(false);
        }
        public void ShowSprout(V at,bool available)
        {
            if(!seedPreview)
            {
                seedPreview=new GameObject("Место для дерева").transform;
                seedPreview.SetParent(root,false);
                previewRing=GrovePart(seedPreview,"Свободная посадка",null);
                previewTree=GrovePart(seedPreview,"Саженец",null);
            }
            seedPreview.gameObject.SetActive(true);
            seedPreview.localPosition=at+V.up*.038f;
            previewRing.sharedMesh=TimberMesh(available?101:102);
            previewTree.sharedMesh=TimberMesh(TreeKey(at));
            previewTree.transform.localScale=V.one*(.92f/TimberHeight(Forestry.TreeStyle(at)));
            previewTree.transform.localRotation=Quaternion.Euler(0,Forestry.TreeHash(at)%360,0);
        }

        TimberStand RaiseTree(Site site,FarmArt art)
        {
            V pos=site.Pos;
            int hash=Forestry.TreeHash(pos),style=Forestry.TreeStyle(pos);
            float scale=.78f+.49f*((hash>>8&255)/255f);
            float h=TimberHeight(style)*scale;
            var tree=new TimberStand
            {
                root=new GameObject(Forestry.TreeName(pos)+" #"+site.Id).transform,
                facing=Quaternion.Euler(0,hash%360,0),
                scale=scale,height=h,radius=h*(style<2?.031f:.05f),
                cuts=site.Cuts,age=groveFrame==1||site.Growth>.025f?1:0
            };
            tree.root.SetParent(root,false);
            tree.root.localPosition=pos;
            tree.body=GrovePart(tree.root,"Крона",TimberMesh(TreeKey(pos))).transform;
            tree.body.localRotation=tree.facing;
            var radial=pos-IslandPlots.IslandCenter(IslandPlots.IslandAt(pos));
            tree.outwards=radial.sqrMagnitude<.1f?V.forward:radial.normalized;
            tree.outwards=Quaternion.Euler(0,(hash%37)-18,0)*tree.outwards;
            tree.shadow=art.TreeShade(tree.root);
            tree.hit=tree.root.gameObject.AddComponent<BoxCollider>();
            if(site.Id>0)trunks.Add(tree.hit,site.Id);
            if(tree.age==0)art.ForestBurst(pos,0);
            return tree;
        }

        void GrowStand(Site s,FarmArt art,float dt)
        {
            if(!living.TryGetValue(s.Id,out var t))
            {
                t=RaiseTree(s,art);
                living.Add(s.Id,t);
            }
            t.seen=groveFrame;
            if(t.cuts!=s.Cuts)
            {
                t.rattle=1;
                t.cuts=s.Cuts;
                art.ForestBurst(s.Pos+V.up*.88f,1);
            }
            if(t.cuts>0&&!t.bite)
            {
                t.bite=GrovePart(t.root,"Зарубка",TimberMesh(100)).transform;
                t.bite.localPosition=V.up*.88f;
            }
            if(t.bite)t.bite.localScale=At(t.radius,.131f+.068f*t.cuts,t.radius);
            float growth=SmoothStep(0,1,s.Growth);
            float progress=Lerp(.79f/t.height,1,growth);
            if(t.age<1)
            {
                t.age=MoveTowards(t.age,1,dt*2.6f);
                progress*=.12f+.88f*SmoothStep(0,1,t.age)+.12f*Sin(t.age*PI);
            }
            if(t.rattle>0)
            {
                t.rattle=MoveTowards(t.rattle,0,dt*2.19f);
                float kick=Sin((1-t.rattle)*14)*t.rattle*3.14f;
                t.body.localRotation=Quaternion.AngleAxis(kick,V.Cross(V.up,t.outwards))*t.facing;
            }
            if(t.body.localScale.x==t.scale*progress&&t.hit.size.y>1&&t.age==1&&s.Growth>=1)return;
            t.body.localScale=V.one*t.scale*progress;
            float wide=Max(.33f,2.08f*t.radius*progress);
            float high=Max(.54f,t.height*progress*.62f);
            t.hit.center=V.up*(high*.5f);
            t.hit.size=At(wide,high,wide);
            float sh=Max(.24f,t.height*progress*.289f);
            t.shadow.localPosition=At(.25f*sh,.016f,-.49f*sh);
            t.shadow.localScale=At(sh,1,sh*1.42f);
        }

        void Fall(TimberStand t,float dt,FarmArt art)
        {
            float age=t.fall+=dt;
            float impact=Clamp01((age-.14f)/1.04f);
            float angle=80*Pow(impact,2.27f);
            float bounce=Max(0,age-1.18f);
            angle+=6*Sin(18*bounce)*Exp(-4*bounce);
            t.body.localRotation=Quaternion.AngleAxis(angle,V.Cross(V.up,t.outwards))*t.facing;
            if(t.bite)t.bite.gameObject.SetActive(false);
            if(!t.crashed&&impact>=1)
            {
                t.crashed=true;
                art.ForestBurst(t.root.localPosition+t.outwards*t.height*.73f+V.up*.72f,3);
            }
            float fade=1-SmoothStep(0,1,InverseLerp(1.49f,2.31f,age));
            t.root.localScale=V.one*fade;
            t.shadow.localPosition=t.outwards*t.height*.39f*impact+V.up*.017f;
            t.shadow.localRotation=Quaternion.LookRotation(t.outwards);
            t.shadow.localScale=At(t.height*.19f,1,t.height*(.26f+.26f*impact));
        }

        public void Grove(WorldState w,float dt,FarmArt art)
        {
            if(w==null||!root||art==null)return;
            groveFrame++;
            art.ResetTreeHand();
            // Scenery on islands not purchased yet has local negative IDs. Swap
            // to real, harvestable sites on purchase without replaying a fall.
            if(parcelRoot==root&&futureTrees.Count==0)
                for(int id=1;id<=IslandPlots.IslandCount;id++)
                    foreach(var pos in Forestry.GrovePositions(w.Seed,id))
                        futureTrees.Add(new Site{Kind=SiteKind.Tree,Id=-1-futureTrees.Count,Pos=pos,Growth=1});
            foreach(var tree in futureTrees)
                if(!IslandPlots.Owned(w,IslandPlots.IslandAt(tree.Pos)))GrowStand(tree,art,dt);
            foreach(var s in w.Sites)
                if(s.Kind==SiteKind.Tree)GrowStand(s,art,dt);
            cutList.Clear();
            foreach(var pair in living)
                if(pair.Value.seen!=groveFrame)cutList.Add(pair.Key);
            foreach(int id in cutList)
            {
                var t=living[id];
                living.Remove(id);
                trunks.Remove(t.hit);
                t.hit.enabled=false;
                if(id<=0){t.root.gameObject.SetActive(false);Object.Destroy(t.root.gameObject);continue;}
                art.ForestBurst(t.root.localPosition+V.up*.88f,2);
                falling.Add(t);
            }
            for(int i=falling.Count-1;i>=0;i--)
            {
                var t=falling[i];
                Fall(t,dt,art);
                if(t.fall<2.31f)continue;
                Object.Destroy(t.root.gameObject);
                falling.RemoveAt(i);
            }
        }
    }
}
