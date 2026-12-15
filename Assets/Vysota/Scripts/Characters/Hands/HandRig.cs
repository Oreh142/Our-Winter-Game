using UnityEngine;
using static Vysota.Dye;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        internal HandCamera GripView=>wrist.gameObject.activeSelf ? hand.View : default;

        sealed class HandRig
        {
            // Normalized position of the Release marker in the Plant action.
            const float ReleaseProgress=.625f;
            readonly GameObject model, can, wrench, sickle, sapling, forester, hoe;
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

            // Match the imported axe's grip and local Z handle. Both hands use this mesh.
            static void HandHoe(Weave m)
            {
                Vector3 Shaft(float z)=>V(0,0,z);
                m.Rod(Shaft(-.147f),Shaft(.306f),.017f,.013f,Wood,9);
                m.Rod(Shaft(-.15f),Shaft(-.121f),.019f,.019f,Brass,8);
                m.Rod(Shaft(.211f),Shaft(.253f),.018f,.016f,Enamel,8);
                for(int i=0;i<3;i++)
                    m.Rod(Shaft(.248f+i*.009f),Shaft(.254f+i*.009f),.018f,.018f,Brass,8);
                m.Rod(Shaft(.274f),Shaft(.311f),.024f,.024f,Slate,8);
                m.Rod(Shaft(.292f),V(-.072f,0,.286f),.017f,.022f,Iron);
                m.Box(V(0,0,.314f),V(.018f,.018f,.008f),Brass);
                // Flared steel blade with a bright bevel, visible from either side.
                Vector3 P(float x,float side,float y,float z)=>V(-x,y*side,z);
                void Plate(float x,float dx,float y,float dy,float z,float dz,int tint)
                {
                    m.Quad(P(x,1,y,z),P(dx,1,dy,dz),P(dx,-1,dy,dz),P(x,-1,y,z),tint,0,true);
                }
                Plate(.055f,.096f,.018f,.084f,.284f,.275f,Slate);
                Plate(.096f,.165f,.084f,.093f,.275f,.245f,Iron);
                Plate(.165f,.181f,.093f,.089f,.245f,.237f,Tin);
                Plate(.181f,.184f,.089f,.087f,.237f,.235f,Wax);
                m.Rod(V(-.055f,0,.286f),V(-.121f,0,.266f),.013f,.004f,Slate);
            }

            public HandRig(FarmArt art,Transform wrist)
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
                hoe=art.Part("Hoe",tools,art.Shape(1890,"Garden hoe",HandHoe),forester.transform.localPosition,art.skin).gameObject;
                packets=new[]{Item("Rye"),Item("Beet"),Item("Moon")};
                trim=new[]{Item("Trim1"),Item("Trim2"),Item("Trim3")};
                sicklePaint=sickle.GetComponent<Renderer>();
                Spout=can.transform.Find("Spout");
                SeedLip=tools.Find("SeedLip");
                foreach(var prop in new[]{can,wrench,sickle,sapling,forester,hoe})prop.SetActive(false);
                foreach(var prop in packets)prop.SetActive(false);
                foreach(var decoration in trim)decoration.SetActive(false);
                carried=CarriedSprite(wrist);
                carried.transform.localPosition=new Vector3(-.085f,.053f,.02f);
                carried.transform.localRotation=Quaternion.Euler(4,-17,8);
                Edge=sickle.transform.Find("Edge");
            }

            GameObject Prop(Tool tool) => tool switch {
                Tool.Sickle=>sickle, Tool.WateringCan=>can, Tool.Axe=>forester, Tool.Hoe=>hoe, Tool.Sapling=>sapling,
                Tool.Rye or Tool.Beet or Tool.Moon=>packets[(int)tool],
                Tool.Sprinkler or Tool.Beacon or Tool.Structure=>wrench, _=>null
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
                    Tool.WateringCan=>water, Tool.Axe or Tool.Hoe=>chop, Tool.Sapling=>plant,
                    Tool.Rye or Tool.Beet or Tool.Moon=>scatter,
                    Tool.Sprinkler or Tool.Beacon or Tool.Structure=>fasten, _=>reap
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
            var sprite=GameConfig.Active.ItemIcons[Items.Get(id).Icon];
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
