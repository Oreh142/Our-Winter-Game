using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    using static Dye;

    // The hood joint is also the pivot for the oscillating desk fan. The owning rig
    // supplies its own mesh cache, material and teardown, including for late joins.
    internal sealed class CrewHead
    {
        internal delegate Transform Joint(Transform owner,string name,Vector3 pos,Action<Weave> build);
        readonly Joint attach;
        readonly Transform hood;
        readonly Renderer cloth;
        Transform cage, rotor;
        bool fan,speaking;
        float blades;
        static readonly Vector3 Axis=V(0,.248f,.072f);

        internal CrewHead(Transform hood,Joint attach,Renderer skin=null)
        {
            this.hood=hood;
            cloth=skin?skin:hood.GetComponent<MeshRenderer>();
            this.attach=attach;
        }

        internal void SetFan(bool enabled,bool voice=false)
        {
            speaking=enabled&&voice;
            if(enabled==fan) return;
            if(!cage)
            {
                cage=attach(hood,"Ветерок • эмаль",Vector3.zero,Guard);
                rotor=attach(cage,"Лопасти",Axis,Rotor);
            }
            cloth.enabled=!enabled;
            cage.gameObject.SetActive(enabled);
            fan=enabled;
        }

        internal void Tick(float time)
        {
            if(!fan) return;
            if(!speaking)return;
            blades=Repeat(blades+Min(.07f,Time.unscaledDeltaTime)*640f,360);
            rotor.localRotation=Quaternion.Euler(0,0,blades);
        }

        static Vector3 Polar(float a,float r,float z) => V(r*Cos(a),r*Sin(a),z);

        static void Guard(Weave m)
        {
            const int mint=0x53bdaa, ivory=0xf4ddab;
            Vector3 Z(float z) => Axis+Vector3.forward*z;
            // Bakelite pedestal, pivot screw, motor cooling ribs and pull switch.
            m.Rim(-.02f,.042f,.137f,.108f,Ink);
            m.Rim(.036f,.072f,.115f,.075f,mint,10,48);
            m.Rod(Up(.048f),Z(-.136f),.072f,.051f,Sea,8);
            m.Rod(Z(-.095f),Z(-.212f),.129f,.094f,Enamel,12,35);
            m.Rod(Z(-.212f),Z(-.247f),.094f,.052f,mint,12,47);
            m.Rod(Z(-.246f),Z(-.251f),.041f,.041f,Ink,10);
            for(int i=0;i<3;i++)
                m.Rod(Z(-.166f+.021f*i),Z(-.155f+.021f*i),.119f+.005f*i,.119f+.005f*i,Sea,12);
            m.Rod(Z(-.08f),Z(-.101f),.14f,.13f,ivory,12,54);
            m.Rod(Z(-.012f),Z(-.08f),.052f,.057f,Iron,8);
            m.Rod(Z(-.183f)+Up(.092f),Z(-.183f)+Up(.137f),.023f,.026f,Vermilion,7,105);
            var cord=Z(-.222f)-Up(.059f);
            m.Rod(cord,V(.025f,.116f,-.162f),.012f,.012f,Ink,5);
            m.Rod(V(.025f,.116f,-.162f),V(.045f,.008f,-.094f),.012f,.012f,Ink,5);
            for(int s=-1;s<=1;s+=2)
                m.Rod(Z(-.126f)+Vector3.right*(.11f*s),Z(-.126f)+Vector3.right*(.144f*s),.045f,.036f,Brass,8);

            // Solid rolled rim with a pair of wire hoops in front of the moving blades.
            for(int i=0;i<24;i++)
            {
                float a=i*PI/12,b=(i+1)*PI/12;
                Vector3 P(float angle,float r,float z)=>Axis+Polar(angle,r,z);
                m.Quad(P(a,.267f,-.049f),P(b,.267f,-.049f),P(b,.267f,.042f),P(a,.267f,.042f),mint,51,true);
                m.Quad(P(a,.244f,.042f),P(a,.267f,.042f),P(b,.267f,.042f),P(b,.244f,.042f),ivory,76,true);
                m.Quad(P(a,.248f,-.049f),P(b,.248f,-.049f),P(b,.267f,-.049f),P(a,.267f,-.049f),Sea,35,true);
                m.Rod(P(a,.183f,.077f),P(b,.183f,.077f),.007f,.007f,Tin,4,62,false);
                if(i%2!=0) continue;
                m.Rod(P(a,.252f,.041f),P(a,.183f,.077f),.008f,.007f,ivory,4,68,false);
                m.Rod(P(a,.183f,.077f),P(a,.054f,.103f),.007f,.007f,ivory,4,68,false);
                m.Rod(P(a,.255f,-.048f),P(a,.125f,-.091f),.01f,.009f,Iron,4,38,false);
            }
            m.Rod(Z(.086f),Z(.116f),.072f,.061f,ivory,12,80);
            m.Rod(Z(.116f),Z(.122f),.049f,.047f,Vermilion,10,131);
            for(int i=0;i<10;i++)
                m.Face(Z(.123f),Z(.123f)+Polar(i*PI/5,i%2==0?.04f:.017f,0),
                    Z(.123f)+Polar((i+1)*PI/5,i%2==0?.017f:.04f,0),Lamp,188);
        }

        internal static void Rotor(Weave m)
        {
            // Three scooped, broad poppy-red blades. The marked tip reads at low resolution.
            for(int i=0;i<3;i++)
            {
                float a=i*PI*2/3;
                Vector3 P(float angle,float r,float z)=>Polar(a+angle,r,z);
                var u=P(-.65f,.043f,.012f);
                var v=P(.72f,.043f,-.008f);
                for(int j=1;j<=5;j++)
                {
                    float t=j*.2f;
                    float w=.46f+.28f*Sin(t*PI)-.21f*t;
                    var p=P(.48f*t-w,.043f+.192f*t,.027f*t);
                    var q=P(.48f*t+w,.043f+.192f*t,-.027f*t);
                    m.Quad(u,p,q,v,j==5&&i==0?Lamp:j==1?Rust:Vermilion,108,true);
                    u=p; v=q;
                }
            }
            m.Rod(Vector3.back*.041f,Vector3.forward*.069f,.066f,.053f,Brass,10);
        }
    }
}
