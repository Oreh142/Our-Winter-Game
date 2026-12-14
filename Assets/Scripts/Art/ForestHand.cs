using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        bool forestGrip;
        float forestSwing=-1;
        bool settingTree;

        internal Transform TreeShade(Transform parent)
        {
            var shade=Shape(242,"Тень",Disc);
            return Part("Крона • тень",parent,shade,default,contact);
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

        // AnimateHand still owns which item is equipped. The forestry grip
        // replaces only that frame's mesh and restores the equipped tool
        // immediately after the final follow-through leaves the crosshair.
        internal void ResetTreeHand()
        {
            if(frame==1){forestSwing=-1;forestGrip=false;}
            if(forestGrip&&heldId>=0&&meshes.TryGetValue(heldId,out var equipped))held.sharedMesh=equipped;
            forestGrip=false;
            if(forestSwing>=0&&clock-forestSwing<.56f&&wrist.gameObject.activeSelf)
                TreeHand(settingTree,false);
        }
        internal void TreeHand(bool planting,bool swing)
        {
            if(swing){forestSwing=clock;settingTree=planting;}
            if(HideHands||!wrist.gameObject.activeSelf)return;
            float t=settingTree==planting?Clamp01((clock-forestSwing)/.56f):1;
            float reach=SmoothStep(0,1,InverseLerp(0,.23f,t))*(1-SmoothStep(0,1,InverseLerp(.32f,1,t)));
            float recoil=Sin(PI*InverseLerp(.21f,.46f,t));
            float lift=Sin(PI*Clamp01(t/.19f));
            forestGrip=true;
            held.sharedMesh=planting?Shape(786,"Молодой побег",SproutInHand):Shape(785,"Топор лесника",Forester);
            float sway=.013f*S(stride)*walking;
            if(planting)
            {
                wrist.localPosition=V(.218f+sway-.104f*reach,-.161f-.079f*reach,.398f+.157f*reach);
                wrist.localRotation=Quaternion.Euler(reach*39,-11,6+reach*33);
            }
            else
            {
                wrist.localPosition=V(.246f+sway-.208f*reach+.031f*recoil,
                    -.167f+.004f*S(clock*2)+.061f*lift-.025f*reach,.409f+.152f*reach-.032f*recoil);
                wrist.localRotation=Quaternion.Euler(12+reach*39-35*lift-9*recoil,-7-17*reach,
                    8+22*reach-28*lift-9*recoil+S(stride)*walking*3);
            }
        }

        static void ForestGlove(Weave m)
        {
            var sleeve=V(.11f,-.117f,-.261f);
            var hand=V(.016f,-.025f,-.05f);
            m.Rod(sleeve,hand,.091f,.063f,Ochre,9);
            m.Rod(Vector3.Lerp(sleeve,hand,.59f),hand,.081f,.074f,Brass,9);
            m.Rod(Vector3.Lerp(sleeve,hand,.75f),hand,.082f,.077f,Sea,9);
            m.Rod(Vector3.Lerp(sleeve,hand,.81f),Vector3.Lerp(sleeve,hand,.88f),.086f,.084f,Sand,9);
            m.Oval(V(.016f,-.007f,-.018f),V(.059f,.061f,.053f),Cord,9,5);
            for(int i=0;i<4;i++)
            {
                var a=V(.027f,.028f-i*.019f,.018f);
                m.Rod(a,a+V(-.058f,-.004f,.014f),.014f,.012f,Cord,6);
                m.Rod(a+V(-.058f,-.004f,.014f),a+V(-.064f,0,-.012f),.014f,.01f,Wood);
            }
            m.Rod(V(.014f,-.005f,-.049f),V(-.037f,.035f,-.024f),.024f,.016f,Wood);
        }

        static void SproutInHand(Weave m)
        {
            ForestGlove(m);
            m.Oval(Up(.056f),V(.058f,.052f,.064f),Wood,8,4);
            m.Rod(Up(.07f),V(-.045f,.297f,.026f),.01f,.003f,Leaf,6);
            for(int k=0;k<6;k++)
            {
                var p=V(-.013f-.006f*k,.129f+.026f*k,.01f);
                var a=Turn(k*2.23f,.061f,.038f);
                var d=Turn(k*2.23f+1.57f,.024f);
                m.Quad(p,p+a*.47f+d,p+a,p+a*.47f-d,k%2==0?Lime:Leaf,26,true);
            }
        }

        static void Forester(Weave m)
        {
            ForestGlove(m);
            var top=V(.015f,.297f,.1f);
            m.Rod(-top*.51f,top,.023f,.016f,Wood,8);
            m.Rod(-top*.51f,-top*.34f,.027f,.023f,Vermilion,8);
            for(int i=0;i<7;i++)
            {
                float f=.32f+i*.046f;
                m.Rod(top*f,top*(f+.037f),.021f,.021f,i%3==0?Sand:Cord,8);
            }
            m.Rod(top*.8f,top,.021f,.021f,Vermilion,7);
            m.Box(top,V(.088f,.081f,.064f),Slate);
            m.Box(top+V(.043f,0,0),V(.02f,.067f,.059f),Iron);
            m.Box(top+V(0,.039f,.009f),V(.033f,.014f,.044f),Sand);
            Vector3[] blade={V(-.021f,.038f,.009f),V(-.104f,.066f,.014f),V(-.147f,.054f,.02f),
                V(-.166f,-.031f,.023f),V(-.148f,-.111f,.017f),V(-.091f,-.066f,.005f),V(-.021f,-.034f,.005f)};
            for(int i=0;i<blade.Length;i++)
            {
                Vector3 a=top+blade[i],b=top+blade[(i+1)%blade.Length];
                m.Face(top-V(0,0,.028f),a,b,i%2==1?Iron:Slate,0,true);
                m.Face(top+V(0,0,.028f),a,b,Slate,0,true);
                if(i==2||i==3)
                    m.Quad(a,b,Vector3.Lerp(b,top,.102f)-V(0,0,.006f),Vector3.Lerp(a,top,.102f)-V(0,0,.006f),Tin,113,true);
            }
            m.Rod(top-V(0,0,.034f),top-V(0,0,.038f),.009f,.009f,Brass,6,83);
        }
    }
}
