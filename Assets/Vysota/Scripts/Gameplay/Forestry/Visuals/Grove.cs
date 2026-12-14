using System.Collections.Generic;
using UnityEngine;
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
        readonly Dictionary<V,MeshFilter> planted=new();

        void BindGrove()
        {
            // The authored trees are templates. A cut, a fall or a guest snapshot
            // may remove a stand without touching the next session's layout.
            view.Grove.gameObject.SetActive(false);
            foreach(Transform tree in view.Grove)
                if(tree.gameObject.activeSelf)planted[tree.position]=tree.GetComponent<MeshFilter>();
        }

        readonly List<int> cutList=new();
        readonly List<TimberStand> falling=new();
        int groveFrame;
        Transform seedPreview;
        MeshFilter previewRing,previewTree;
        public int TreeTarget(Collider c)=>c&&trunks.TryGetValue(c,out int id)?id:0;

        void DisposeGrove()
        {
            living.Clear();trunks.Clear();planted.Clear();
            cutList.Clear();falling.Clear();
            seedPreview=null;previewTree=previewRing=null;
            groveFrame=0;
        }

        const float TimberHeight=6.61f;
        MeshFilter TreePrefab(V p)
        {
            var variants=Forestry.TreeStyle(p)==0?view.Birches:view.Spruces;
            return variants[Forestry.TreeHash(p)>>5&3];
        }

        static MeshFilter GrovePart(Transform parent,string label,MeshFilter prefab)
        {
            var part=Object.Instantiate(prefab,parent,false);
            part.name=label;
            return part;
        }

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
                previewRing=GrovePart(seedPreview,"Свободная посадка",view.SproutOK);
                previewTree=GrovePart(seedPreview,"Саженец",TreePrefab(at));
            }
            seedPreview.gameObject.SetActive(true);
            seedPreview.localPosition=at+V.up*.038f;
            previewRing.sharedMesh=(available?view.SproutOK:view.SproutBlocked).sharedMesh;
            previewTree.sharedMesh=TreePrefab(at).sharedMesh;
            previewTree.transform.localScale=V.one*(.92f/TimberHeight);
            previewTree.transform.localRotation=Quaternion.Euler(0,Forestry.TreeHash(at)%360,0);
        }

        TimberStand RaiseTree(Site site,FarmArt art)
        {
            V pos=site.Pos;
            int hash=Forestry.TreeHash(pos);
            bool authored=planted.TryGetValue(pos,out var source);
            float scale=authored?source.transform.localScale.x:.78f+.49f*((hash>>8&255)/255f);
            float h=TimberHeight*scale;
            var tree=new TimberStand
            {
                root=new GameObject(Forestry.TreeName(pos)+" #"+site.Id).transform,
                facing=authored?source.transform.rotation:Quaternion.Euler(0,hash%360,0),
                scale=scale,height=h,radius=h*.031f,
                cuts=site.Cuts,age=groveFrame==1||site.Growth>.025f?1:0
            };
            tree.root.SetParent(root,false);
            tree.root.localPosition=pos;
            tree.body=GrovePart(tree.root,"Крона",authored?source:TreePrefab(pos)).transform;
            tree.body.localPosition=V.zero;
            tree.body.localRotation=tree.facing;
            var radial=pos;
            tree.outwards=radial.sqrMagnitude<.1f?V.forward:radial.normalized;
            tree.outwards=Quaternion.Euler(0,(hash%37)-18,0)*tree.outwards;
            tree.shadow=art.TreeShade(tree.root);
            tree.hit=tree.root.gameObject.AddComponent<BoxCollider>();
            trunks.Add(tree.hit,site.Id);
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
                t.bite=GrovePart(t.root,"Зарубка",view.Cut).transform;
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
