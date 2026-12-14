using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        // Curved strip with a separate spine and a bright bevel. Local XY faces the camera.
        static void Crescent(Weave m, Vector3 center, float width, float height,
            float start,float end,float thickness,int spine,int edge,byte shine)
        {
            Vector3 Point(float t,float depth)
            {
                float a=Mathf.Lerp(start,end,t)*Mathf.Deg2Rad;
                float inset=depth*thickness*(1-t*t);
                return center+V((width-inset)*Mathf.Cos(a),(height-inset)*Mathf.Sin(a),0);
            }
            for(int j=0;j<12;j++)
            {
                float a=j/12f, b=(j+1)/12f;
                m.Quad(Point(a,0),Point(a,.73f),Point(b,.73f),Point(b,0),j%5==1?Iron:spine,23,true);
                m.Quad(Point(a,.73f),Point(a,1),Point(b,1),Point(b,.73f),edge,shine,true);
            }
        }

        // Riders keep the actual farm crew's oilskin, respirator, headlamp and pack.
        internal static void FlightCoat(Weave mesh)=>Coat(mesh);
        internal static void FlightHood(Weave mesh)=>Hood(mesh);

        static void Coat(Weave m) => Coat(m,true);

        static void Coat(Weave m,bool pack)
        {
            m.Rim(-.131f,.104f,.299f,.232f,Ochre,9);
            m.Rim(-.129f,-.089f,.302f,.298f,Brass,9);
            m.Rim(.074f,.522f,.209f,.279f,Ochre,9);
            m.Rim(.082f,.149f,.244f,.231f,Cord,10);
            m.Box(V(0,.123f,.228f),V(.102f,.069f,.036f),Tin);
            m.Box(V(0,.339f,.236f),V(.029f,.376f,.055f),Brass);
            m.Box(V(-.123f,.342f,.207f),V(.143f,.125f,.06f),Sea);
            m.Box(V(-.123f,.382f,.241f),V(.14f,.03f,.018f),Sand);
            m.Rim(.499f,.57f,.28f,.182f,Brass);
            m.Rim(.54f,.616f,.196f,.173f,Sea);
            if(!pack) return;
            m.Box(V(0,.294f,-.257f),V(.383f,.429f,.157f),Enamel);
            m.Box(V(0,.499f,-.268f),V(.405f,.104f,.166f),Sea);
            for(int side=-1;side<=1;side+=2)
                m.Box(V(side*.106f,.311f,-.351f),V(.044f,.41f,.022f),Cord);
            m.Box(V(0,.339f,-.352f),V(.164f,.053f,.028f),Vermilion,82);
        }

        static void Hood(Weave m)
        {
            m.Oval(V(0,.147f,-.038f),V(.206f,.246f,.216f),Ochre,9,6);
            m.Oval(V(0,.139f,.065f),V(.172f,.199f,.152f),Sea,10,6);
            for(int s=-1;s<=1;s+=2)
            {
                var a=V(s*.076f,.182f,.176f);
                m.Rod(a,a+V(0,0,.054f),.078f,.073f,Iron,9);
                m.Rod(a+V(0,0,.053f),a+V(0,0,.068f),.057f,.06f,Ink,9);
                m.Rod(a+V(-.019f,.021f,.068f),a+V(-.019f,.021f,.072f),.014f,.014f,Pool,5,166);
            }
            m.Rod(V(0,.063f,.194f),V(0,.027f,.289f),.073f,.065f,Slate,8);
            m.Rod(V(0,.027f,.289f),V(0,.022f,.302f),.042f,.045f,Ink,8);
            m.Rod(V(0,.31f,.06f),V(0,.31f,.241f),.068f,.068f,Cord,8);
            m.Rod(V(0,.31f,.241f),V(0,.31f,.25f),.056f,.053f,Lamp,8,240);
        }
    }
}
