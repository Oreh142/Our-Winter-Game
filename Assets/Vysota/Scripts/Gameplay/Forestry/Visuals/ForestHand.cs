using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        float forestSwing=-1;
        bool settingTree;

        internal Transform TreeShade(Transform parent)
        {
            var shade=Shape(242,"Shadow",Disc);
            return Part("Canopy Shadow",parent,shade,default,contact);
        }

        internal void ForestBurst(Vector3 where,int stage)
        {
            switch(stage)
            {
                case 0:
                    effects.Flurry(where+Up(.07f),Mote.Dirt,8,1.3f,1.65f);
                    effects.Flurry(where+Up(.27f),Mote.Leaf,4,.72f,1.31f);
                    break;
                case 1:
                case 2:
                    effects.Flurry(where,Mote.Chip,stage==1?10:20,stage==1?2.21f:3,2.52f);
                    effects.Flurry(where+Up(1.62f),Mote.Leaf,stage==1?4:11,1.49f,.7f);
                    break;
                case 3:
                    effects.Flurry(where,Mote.Dirt,13,2.62f,2.34f);
                    effects.Flurry(where,Mote.Leaf,18,3.3f,2.58f);
                    effects.Flurry(where,Mote.Chip,9,2.13f,1.92f);
                    break;
            }
        }

        public void CancelGrip()
        {
            forestSwing=-1;
            attacking=Pouring=sowing=false;
            handTime=0;
        }

        internal void ResetTreeHand()
        {
            if(frame==1)forestSwing=-1;
            if(forestSwing>=0&&clock-forestSwing<.56f&&wrist.gameObject.activeSelf)
                TreeHand(settingTree,false);
        }
        internal void TreeHand(bool planting,bool swing,bool felled=false)
        {
            if(swing){
                forestSwing=clock;
                settingTree=planting;
                hand.ImpactStrength=felled ? .52f/.36f : 1f;
            }
            if(HideHands||!wrist.gameObject.activeSelf)return;
            float t=settingTree==planting && forestSwing>=0 ? (clock-forestSwing)/.56f : 0;
            hand.Tree(planting,t<1?t:0);
        }

    }
}
