using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        sealed class RailSide
        {
            public readonly int sign;
            public Transform sleeve, cuff, glove, thigh, shin, boot;
            public MeshFilter hand;
            public Mesh closed, open;
            public bool released;
            public RailSide(int sign){this.sign=sign;}
        }

        // The hand pivots around the centre of the rail, not around the wrist.
        // A small gap between the palm and the fingers lets the actual handrail show.
        static void Grasp(Weave m,int sign,bool open)
        {
            var palm=V(0,.012f,-.062f);
            m.Oval(palm,V(.078f,.068f,.041f),Cord,9,5,31);
            m.Box(palm+V(0,.003f,-.039f),V(.106f,.057f,.01f),Wood,26);
            m.Box(palm+V(0,-.012f,-.047f),V(.079f,.009f,.007f),Sand,42);
            for(int j=0;j<4;j++)
            {
                float x=sign*(j-1.5f)*.034f;
                float pad=j==3?.014f:j==0?.007f:0;
                var a=V(x,.041f,-.066f);
                var b=open?V(x*1.2f,.095f-pad,-.044f):V(x,.065f-pad,-.015f);
                var c=open?V(x*1.53f,.139f-pad*1.7f,-.021f):V(x,.051f-pad,.039f);
                var d=open?V(x*1.74f,.164f-pad*2,.005f):V(x,.007f-pad,.059f);
                m.Rod(a,b,.021f,.02f,Wood,6,38);
                m.Rod(b,c,.02f,.019f,Cord,6,42);
                m.Rod(c,d,.019f,.014f,Wood,6,33);
                m.Rod(a+V(0,.003f,-.008f),a+V(0,.017f,-.009f),.014f,.014f,Sand,5);
            }
            var thumb=V(-.062f*sign,-.019f,-.069f);
            var joint=open?V(-.098f*sign,.012f,-.038f):V(-.07f*sign,-.038f,-.03f);
            var tip=open?V(-.115f*sign,.047f,-.012f):V(-.047f*sign,-.046f,.01f);
            m.Rod(thumb,joint,.027f,.025f,Wood,7,29);
            m.Rod(joint,tip,.025f,.02f,Cord,7,25);
        }

        static void HangingShoulder(Weave m)
        {
            m.Oval(Vector3.zero,V(.11f,.11f,.113f),Ochre);
            m.Rim(0,.3f,.111f,.085f,Ochre,9);
            m.Rim(.109f,.166f,.108f,.102f,Sand,9,27);
            m.Rim(.245f,.28f,.092f,.098f,Brass,9);
        }

        static void HangingCuff(Weave m)
        {
            m.Oval(Vector3.zero,V(.094f,.086f,.096f),Brass,8,5,27);
            m.Rim(-.008f,.24f,.093f,.069f,Ochre,10,32);
            m.Rim(.038f,.077f,.091f,.103f,Brass,10,33);
            m.Rim(.077f,.107f,.103f,.09f,Ochre,10,38);
            m.Rim(.126f,.154f,.082f,.09f,Brass,10,28);
            m.Rim(.189f,.262f,.083f,.069f,Sea,10,35);
            m.Rim(.211f,.231f,.085f,.081f,Sand,10,59);
            m.Rim(.261f,.317f,.061f,.057f,Cord,9,35);
        }

        static void HangingThigh(Weave m)
        {
            m.Rim(-.38f,.014f,.099f,.124f,Sea,9,27);
            m.Rim(-.294f,-.248f,.112f,.109f,Enamel,9,37);
            m.Rim(-.318f,-.29f,.11f,.116f,Sea,9);
            m.Oval(Up(-.374f),V(.101f,.097f,.106f),Sea,9);
        }

        static void HangingShin(Weave m)
        {
            m.Rim(-.156f,.006f,.082f,.096f,Sea,9,33);
            m.Rim(-.344f,-.089f,.076f,.104f,Ink,9,42);
            m.Rim(-.121f,-.056f,.107f,.11f,Tar,9,49);
            m.Rim(-.081f,-.067f,.113f,.111f,Brass,9,43);
            m.Rim(-.254f,-.212f,.089f,.092f,Slate,9,24);
            m.Rim(-.244f,-.21f,.079f,.093f,Ink,9);
            m.Rim(-.32f,-.284f,.081f,.085f,Slate,9,24);
        }

        static void Shoe(Weave m,int s)
        {
            // Rounded toecap, rubber welt, ridged sole and double buckle.
            m.Box(V(0,-.058f,.051f),V(.184f,.049f,.297f),Tar,42);
            m.Box(V(0,-.077f,-.043f),V(.18f,.035f,.106f),Ink,41);
            for(int j=0;j<5;j++)
                m.Box(V(0,-.084f,.047f+j*.032f),V(.174f,.021f,.017f),Ink,43);
            m.Oval(V(0,-.009f,.058f),V(.091f,.068f,.15f),Ink,9,6,46);
            m.Oval(V(0,.019f,-.006f),V(.087f,.093f,.088f),Ink,9,5,33);
            m.Oval(V(0,-.008f,.136f),V(.088f,.062f,.074f),0x30383c,9,5,64);
            m.Box(V(0,-.036f,.066f),V(.182f,.012f,.257f),Slate,31);
            m.Box(V(0,.049f,.067f),V(.141f,.027f,.043f),Cord,40);
            m.Box(V(s*.042f,.068f,.068f),V(.035f,.011f,.049f),Brass,43);
            m.Box(V(s*.042f,.074f,.068f),V(.019f,.009f,.028f),Ink);
            m.Rod(V(-.055f,.044f,.105f),V(.055f,.044f,.105f),.008f,.008f,Iron,6,24);
        }
    }
}
