using UnityEngine;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        internal HandCamera GripView=>wrist.gameObject.activeSelf ? hand.View : default;

        sealed class HandRig
        {
            // Normalized position of the Release marker in the Plant action.
            const float ReleaseProgress=.625f;
            readonly GameObject model, can, wrench, sickle, sapling, forester;
            readonly GameObject[] packets, trim;
            readonly SpriteRenderer carried;
            readonly Renderer sicklePaint;
            readonly AnimationClip reap, fasten, water, scatter, chop, plant, sweep;
            readonly MaterialPropertyBlock finish=new MaterialPropertyBlock();
            readonly Transform wrist, view, impact, lens;
            public readonly Transform Spout, SeedLip, Edge;
            GameObject current, requested;
            AnimationClip motion, lastMotion;
            HandCamera sampledView;
            public float ImpactStrength=1;
            int quality, applied=-1;
            float progress, lowered, lastTime, lastStrength;

            public HandRig(Transform wrist)
            {
                this.wrist=wrist;
                model=Object.Instantiate(Resources.Load<GameObject>("Field/Hands"),wrist,false);
                var actions=model.GetComponent<Animation>();
                AnimationClip Clip(string name)=>actions.GetClip("HandRig|"+name)
                    ?? throw new System.InvalidOperationException("Missing hand action: "+name);
                reap=Clip("Reap");
                fasten=Clip("Fasten");
                water=Clip("Water");
                scatter=Clip("Scatter");
                chop=Clip("Chop");
                plant=Clip("Plant");
                sweep=Clip("Sweep");
                motion=reap;
                view=model.transform.Find("HandRig/CameraBase/CTRL.Camera");
                impact=view.Find("CTRL.Impact");
                lens=impact.Find("CameraLens");
                var tools=impact.Find("Root/Sleeve/Wrist/Palm/ToolSocket/Tools");
                GameObject Item(string name)=>tools.Find(name).gameObject;
                wrench=Item("Wrench");
                can=Item("Can");
                sickle=Item("Sickle");
                sapling=Item("Sapling");
                forester=Item("Forester");
                packets=new[]{Item("Rye"),Item("Beet"),Item("Moon")};
                trim=new[]{Item("Trim1"),Item("Trim2"),Item("Trim3")};
                sicklePaint=sickle.GetComponent<Renderer>();
                Spout=can.transform.Find("Spout");
                SeedLip=tools.Find("SeedLip");
                foreach(var prop in new[]{can,wrench,sickle,sapling,forester})prop.SetActive(false);
                foreach(var prop in packets)prop.SetActive(false);
                foreach(var decoration in trim)decoration.SetActive(false);
                carried=CarriedSprite(wrist);
                carried.transform.localPosition=new Vector3(-.085f,.053f,.02f);
                carried.transform.localRotation=Quaternion.Euler(4,-17,8);
                Edge=sickle.transform.Find("Edge");
            }

            GameObject Prop(Tool tool) => tool switch {
                Tool.Sickle=>sickle, Tool.WateringCan=>can, Tool.Axe=>forester, Tool.Sapling=>sapling,
                Tool.Rye or Tool.Beet or Tool.Moon=>packets[(int)tool],
                Tool.Sprinkler or Tool.Beacon=>wrench, _=>null
            };

            // All handheld meshes share the same socket, rest axes and texture atlas.
            public Mesh PropMesh(ItemId id)
            {
                var prop=Prop(PackInventory.ToolFor(id));
                return prop?prop.GetComponent<MeshFilter>().sharedMesh:null;
            }

            public void Equip(ItemStack held,bool attack,float swing)
            {
                var tool=PackInventory.ToolFor(held.Id);
                requested=Prop(tool);
                if(!requested&&!held.Empty)
                {
                    requested=carried.gameObject;
                    SetSprite(carried,held.Id,.128f);
                }
                motion=tool switch {
                    Tool.Sickle when attack=>sweep,
                    Tool.WateringCan=>water, Tool.Axe=>chop, Tool.Sapling=>plant,
                    Tool.Rye or Tool.Beet or Tool.Moon=>scatter,
                    Tool.Sprinkler or Tool.Beacon=>fasten, _=>reap
                };
                progress=swing;
                quality=held.Level;
            }

            public void Tree(bool planting,float time)
            {
                requested=planting?sapling:forester;
                motion=planting?plant:chop;
                progress=time;
            }

            void Present()
            {
                if(current)current.SetActive(false);
                current=requested;
                if(current)current.SetActive(true);
                applied=current==sickle?quality:-1;
                for(int i=0;i<trim.Length;i++)trim[i].SetActive(i<applied);
                if(current!=sickle)return;
                var tint=quality switch {
                    0=>new Color(.72f,.78f,.86f),
                    1=>Color.white,
                    2=>new Color(1.22f,1.02f,.65f),
                    _=>new Color(.63f,1.23f,1.14f)
                };
                finish.SetColor("_Tint",tint);
                sicklePaint.SetPropertyBlock(finish);
            }

            // Only swap a prop below the frame. A short use action needs a faster draw.
            public void Apply()
            {
                if((!current && requested) || (requested==current && current==sickle && quality!=applied))Present();
                bool swap=requested!=current;
                float speed=swap?(progress>0?19f:12f):(progress>0?13f:8f);
                lowered=Mathf.MoveTowards(lowered,swap?1:0,speed*Time.deltaTime);
                if(swap && lowered>=1)Present();
                float dip=Mathf.SmoothStep(0,1,lowered);
                wrist.localPosition+=new Vector3(.052f,-.41f,-.032f)*dip;
                wrist.localRotation*=Quaternion.Euler(22*dip,8*dip,-10*dip);
                if(current!=requested)return;
                if(current==sapling)
                {
                    bool held=progress<ReleaseProgress;
                    if(sapling.activeSelf!=held)sapling.SetActive(held);
                }
                Sample();
            }

            public HandCamera View
            {
                get
                {
                    if(progress<=0 || requested!=current)return default;
                    Sample();
                    return sampledView;
                }
            }

            void Sample()
            {
                float time=Mathf.Clamp01(progress)*motion.length;
                if(motion==lastMotion && time==lastTime && lastStrength==ImpactStrength)return;
                motion.SampleAnimation(model,time);
                sampledView=new HandCamera(view,impact,lens,ImpactStrength);
                // Blender moves the camera and glove together. Here the wrist is already a child of the eye.
                view.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                impact.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                lastMotion=motion;
                lastTime=time;
                lastStrength=ImpactStrength;
            }

            public bool Watering=>current==can;
            public bool Seeding=>motion==scatter && current==requested;
        }

        static SpriteRenderer CarriedSprite(Transform parent)
        {
            var obj=new GameObject("Held item",typeof(SpriteRenderer));
            obj.transform.SetParent(parent,false);
            obj.SetActive(false);
            return obj.GetComponent<SpriteRenderer>();
        }

        static void SetSprite(SpriteRenderer renderer,ItemId id,float size)
        {
            var sprite=GameConfig.Active.Theme.Icons[Items.Get(id).Icon];
            if(renderer.sprite==sprite)return;
            renderer.sprite=sprite;
            renderer.transform.localScale=Vector3.one*(size/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));
        }

        // Resolve the pose before reading animated emission points.
        public void ApplyGrip()
        {
            if(!wrist.gameObject.activeSelf)return;
            hand.Apply();
            float sweep=Mathf.InverseLerp(.16f,.46f,handTime);
            bool slash=attacking && hand.Edge.gameObject.activeInHierarchy && sweep>0 && sweep<1;
            if(swipe.gameObject.activeSelf!=slash)swipe.gameObject.SetActive(slash);
            if(slash)streak.SetFloat("_Opacity",.45f*S(sweep*Mathf.PI));
            if(Pouring || drops[0])Spray(hand.Watering?handTime:0);
            Scatter(handTime,hand.Seeding);
        }
    }
}
