using UnityEngine;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        sealed class HandRig
        {
            // Start markers on the Blender timeline. Each motion spans 16 frames.
            enum Motion { Reap=55, Fasten=75, Water=95, Scatter=115, Chop=135, Plant=155, Sweep=175 }
            const float Span=16;
            readonly GameObject model, can, wrench, sickle, sapling, forester;
            readonly GameObject[] packets, trim;
            readonly Renderer sicklePaint;
            readonly AnimationClip poses;
            readonly MaterialPropertyBlock finish=new MaterialPropertyBlock();
            readonly Transform wrist;
            public readonly Transform Spout, SeedLip, Edge;
            GameObject current, requested;
            Motion motion;
            int quality, applied=-1;
            float progress, lowered, lastFrame=-1;

            public HandRig(Transform wrist)
            {
                this.wrist=wrist;
                model=Object.Instantiate(Resources.Load<GameObject>("Field/Hands"),wrist,false);
                poses=model.GetComponent<Animation>().clip;
                var tools=model.transform.Find("HandRig/Root/Sleeve/Wrist/Palm/ToolSocket/Tools");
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
                Edge=sickle.transform.Find("Edge");
            }

            public void Equip(Tool tool,bool attack,bool pour,bool sow,int rank,float swing)
            {
                if(attack){requested=sickle;motion=Motion.Sweep;}
                else if(pour){requested=can;motion=Motion.Water;}
                else if(sow){requested=packets[(int)tool];motion=Motion.Scatter;}
                else if(tool==Tool.Sprinkler || tool==Tool.Beacon){requested=wrench;motion=Motion.Fasten;}
                else {requested=sickle;motion=Motion.Reap;}
                progress=swing;
                quality=rank;
            }

            public void Tree(bool planting,float time)
            {
                requested=planting?sapling:forester;
                motion=planting?Motion.Plant:Motion.Chop;
                progress=time;
            }

            void Present()
            {
                if(current)current.SetActive(false);
                current=requested;
                current.SetActive(true);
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
                if(!requested)return;
                if(!current || (requested==current && current==sickle && quality!=applied))Present();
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
                    // Release on Blender frame 165 and draw back the empty hand.
                    bool held=progress*Span<10;
                    if(sapling.activeSelf!=held)sapling.SetActive(held);
                }
                float sample=(int)motion-1+Mathf.Clamp01(progress)*Span;
                if(sample==lastFrame)return;
                poses.SampleAnimation(model,sample/poses.frameRate);
                lastFrame=sample;
            }

            public bool Watering=>current==can;
            public bool Seeding=>motion==Motion.Scatter && current==requested;
        }

        // Forestry can override the equipped item when aiming. Resolve the pose once
        // after input and only then read the animated emission points.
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
