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

        static void Packet(Weave m,Tool crop)
        {
            var c=V(-.035f,.108f,.017f);
            int hue=CropHue(crop);
            m.Box(c,V(.119f,.161f,.029f),Sand);
            m.Box(c+Up(.068f),V(.122f,.014f,.032f),hue,43);
            m.Box(c+Up(.08f),V(.113f,.012f,.023f),Ink);
            m.Box(c+V(0,.007f,-.015f),V(.096f,.086f,.003f),Sea);
            var sprout=c+V(0,.025f,-.019f);
            m.Box(sprout-Up(.019f),V(.004f,.054f,.004f),Lamp,58);
            if(crop==Tool.Rye)
            {
                for(int j=0;j<3;j++)
                for(int k=-1;k<=1;k+=2)
                    m.Box(sprout+V(.009f*k,-.023f+j*.015f,-.002f),V(.009f,.019f,.004f),Ochre,108,0,-k*43);
            }
            else if(crop==Tool.Beet)
            {
                m.Oval(sprout-Up(.023f),V(.022f,.021f,.005f),Root,8,4,102);
                m.Box(sprout+V(.006f,0,-.002f),V(.012f,.023f,.005f),Lime,102,0,-42);
            }
            else
            {
                for(int i=0;i<6;i++) m.Box(sprout+V(.014f*S(i*1.0472f),.014f*Mathf.Cos(i*1.0472f)-.009f,-.002f),
                    V(.011f,.017f,.004f),Mist,142,0,-60*i);
                m.Oval(sprout-Up(.009f),V(.01f,.01f,.005f),Pool,7,3,191);
            }
            for(int j=0;j<3;j++)
                m.Box(c+V(.015f*j,-.043f-j*.009f,-.015f),V(.097f-j*.027f,.005f,.003f),Wood);
        }

        static void FarmerHand(Weave m,Tool tool,bool watering,bool packet,int quality)
        {
            bool build=tool==Tool.Sprinkler || tool==Tool.Beacon;
            int trim=watering?Enamel:build?(tool==Tool.Sprinkler?Enamel:Vermilion):CropHue(tool);
            // Oilskin sleeve, folded cuff, seams and a patch on the knuckles.
            var sleeve=V(.11f,-.117f,-.261f);
            var wrist=V(.021f,-.022f,-.052f);
            m.Rod(sleeve,wrist,.094f,.061f,Ochre,9);
            for(int i=0;i<4;i++)
            {
                float f=.46f+.093f*i;
                m.Rod(Vector3.Lerp(sleeve,wrist,f),Vector3.Lerp(sleeve,wrist,f+.069f),
                      .076f-i*.002f,.071f-i*.002f,i==0?Sand:Brass,9);
            }
            m.Rod(Vector3.Lerp(sleeve,wrist,.79f),wrist,.071f,.066f,Sea,9);
            m.Rod(Vector3.Lerp(sleeve,wrist,.825f),Vector3.Lerp(sleeve,wrist,.883f),.071f,.07f,trim,9,45);
            m.Rod(wrist,V(.014f,-.009f,-.026f),.062f,.052f,Ink,9);
            m.Oval(V(.018f,-.009f,-.012f),V(.049f,.061f,.058f),Cord,8,6);
            for(int i=0;i<4;i++)
            {
                var p=V(.019f,.031f-i*.02f,.022f);
                m.Rod(p,p+V(-.046f,-.006f,.008f),.014f,.012f,Cord);
                m.Rod(p+V(-.046f,-.006f,.008f),p+V(-.056f,-.008f,-.028f),.014f,.012f,Wood);
            }
            m.Rod(V(-.008f,-.01f,-.036f),V(-.043f,.031f,-.018f),.023f,.018f,Wood,7);
            m.Rod(V(-.043f,.031f,-.018f),V(-.033f,.037f,.014f),.018f,.013f,Sand,7);

            if(packet){Packet(m,tool);return;}
            if(watering)
            {
                // Small enamel can with a brass rose and a raised handle.
                var c=V(-.083f,.008f,.059f);
                m.Rod(c-Up(.093f),c+Up(.064f),.085f,.071f,Enamel,11);
                m.Rod(c-Up(.092f),c-Up(.082f),.087f,.087f,Sea,11);
                m.Rod(c+Up(.056f),c+Up(.068f),.074f,.074f,Tin,11);
                m.Rod(c+Up(.068f),c+Up(.069f),.062f,.062f,Ink,11);
                m.Rod(c+Up(.069f),c+Up(.07f),.055f,.055f,Pool,11);
                m.Rod(c-Up(.011f),c, .083f,.081f,Brass,11);
                m.Rod(V(0,-.054f,0),V(0,.055f,0),.014f,.014f,Sea);
                foreach(var sign in new[]{1,-1})m.Rod(V(0,sign*.054f,0),c+Up(sign*.048f),.011f,.011f,Iron);
                var a=c+V(-.062f,-.054f,0);var b=c+V(-.165f,.045f,.061f);
                m.Rod(a,b,.025f,.013f,Enamel);
                m.Rod(b,b+V(-.024f,.011f,.008f),.018f,.034f,Brass);
                return;
            }
            var top=V(.043f,.161f,.049f);
            m.Rod(-top*.93f,top,.018f,.016f,build?Slate:Wood,9);
            m.Rod(top*.32f,top*.461f,.02f,.02f,trim,8,70);
            m.Rod(top*.85f,top*1.05f,.021f,.021f,Iron,8);
            m.Rod(top*.87f,top*.94f,.022f,.022f,Brass,8);
            if(build)
            {
                var h=top+V(.013f,.032f,.011f);
                m.Oval(h,V(.046f,.041f,.015f),Iron,9,5);
                m.Rod(h-Up(.01f),h+V(.05f,.029f,0),.024f,.015f,Tin,5);
                m.Rod(h-V(.023f,0,0),h+V(-.013f,.071f,0),.024f,.012f,Tin,5);
                m.Rod(h+V(0,0,-.016f),h+V(0,0,-.02f),.015f,.015f,trim,6,63);
            }
            else
            {
                var center=top+V(-.111f,.024f,0);
                int metal=quality==0?Slate:quality==1?Iron:quality==2?Brass:Enamel;
                int bevel=quality==3?Pool:quality==2?Lamp:Tin;
                Crescent(m,center,.139f,.11f,-14,174,.039f,metal,bevel,quality==3?(byte)226:(byte)123);
                for(int j=0;j<quality;j++)
                {
                    float f=.551f+j*.084f;
                    m.Rod(top*f,top*(f+.048f),.018f,.018f,quality==3?Pool:Lamp,8,113);
                }
                for(int j=0;j<3;j++)
                {
                    float a=.31f+j*.074f;
                    m.Face(center+V(.139f*Mathf.Cos(a),.106f*S(a),-.001f),
                        center+V(.139f*Mathf.Cos(a+.031f),.106f*S(a+.031f),-.001f),
                        center+V(.108f*Mathf.Cos(a-.051f),.082f*S(a-.051f),-.001f),Tin,83,true);
                }
                m.Rod(top+V(.004f,.022f,-.004f),top+V(.004f,.022f,-.011f),.009f,.009f,Brass,7,52);
            }
        }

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

        static void Limb(Weave m, bool arm,bool carrying=false)
        {
            if(!arm)
            {
                m.Rod(Vector3.zero,V(0,-.409f,.02f),.123f,.09f,Sea,7);
                m.Rod(V(0,-.313f,.015f),V(0,-.687f,-.013f),.108f,.078f,Ink,7);
                m.Rim(-.38f,-.309f,.111f,.122f,Tar,7);
                m.Box(V(0,-.68f,.054f),V(.177f,.144f,.276f),Ink);
                m.Box(V(0,-.745f,.053f),V(.186f,.044f,.286f),Tar);
                return;
            }
            m.Oval(Vector3.zero,V(.114f,.119f,.111f),Ochre,7,5);
            m.Rod(Vector3.zero,V(0,-.31f,-.045f),.112f,.078f,Ochre,7);
            m.Rod(V(0,-.087f,-.01f),V(0,-.16f,-.019f),.111f,.107f,Sand,7);
            m.Rod(V(0,-.27f,-.047f),V(0,-.509f,.149f),.091f,.07f,Brass,7);
            m.Rod(V(0,-.45f,.091f),V(0,-.512f,.156f),.085f,.078f,Sea,7);
            m.Oval(V(0,-.535f,.186f),V(.074f,.08f,.092f),Cord,6,5);
            if(!carrying) return;
            m.Rod(V(0,-.664f,.111f),V(0,-.251f,.41f),.029f,.023f,Wood);
            Crescent(m,V(.148f,-.211f,.41f),.189f,.148f,196,12,.052f,Iron,Wax,85);
        }
    }
}
