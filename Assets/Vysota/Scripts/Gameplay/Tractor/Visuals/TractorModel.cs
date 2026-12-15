using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    // A little orchard tractor rebuilt from a much bigger machine. The long
    // exhaust stack, pale rear fenders and high canopy read even at 360 lines.
    internal sealed partial class TractorRig
    {
        const int Black=0x171c24, Rubber=0x282831, Tread=0x343239, Steel=0x505860, Chrome=0xb8c6bd,
            Oxide=0x783428, Cream=0xf3da9b,
            Shadow=0xac8554, Blue=0x286868, Mint=0x6da998, Lamp=0xffed9b, Orange=0xff9b23;
        int Paint=0xd34329,Hot=0xff6436,Primer=0x994323;
        CountryMesh m=>kit.Draw;
        static V WheelPoint(int i)=>At((i%2==0?-1:1)*(i<2?.788f:.757f),
            i<2?.651f:.403f,i<2?-.875f:1.077f);

        void Wheel(bool rear,int side)
        {
            float r=rear?.596f:.363f, half=rear?.208f:.14f;
            V outward=V.right*side;
            int n=rear?18:14;
            kit.Round(-outward*half,outward*half,r,r,Black,n);
            for(int s=-1;s<=1;s+=2)
            {
                var edge=outward*(s*half);
                var offset=outward*s;
                kit.Round(edge,edge+offset*.034f,r,r*.86f,Rubber,n);
                kit.Round(edge+offset*.032f,edge+offset*.042f,r*.65f,r*.643f,Black,n);
                kit.Round(edge+offset*.043f,edge+offset*.062f,r*.583f,r*.558f,Cream,n);
                kit.Round(edge+offset*.063f,edge+offset*.073f,r*.472f,r*.469f,Shadow,n);
            }
            RimDetail(r,half,outward);
            V cap=outward*(half+.076f);
            kit.Round(cap,cap+outward*.063f,r*.349f,r*.235f,rims==0?Paint:Swatch(CarParts.Rims),10);
            kit.Round(cap+outward*.064f,cap+outward*.093f,r*.17f,r*.167f,Oxide,8);
            kit.Round(cap+outward*.093f,cap+outward*.1f,r*.093f,r*.09f,Chrome,6);
            for(int i=0;i<8;i++)
            {
                float a=PI*i/4;
                V p=cap+At(0,Cos(a),Sin(a))*(.403f*r);
                kit.Round(p,p+outward*.029f,.022f,.022f,Steel,5);
            }
            for(int i=0;i<n;i++)
            {
                float a=i*2*PI/n;
                V normal=At(0,Cos(a),Sin(a));
                V tangent=At(0,-Sin(a),Cos(a));
                V origin=normal*r;
                float d=rear?.098f:.062f;
                // Splayed V tread. A flat block axis follows the tyre, not the world.
                for(int s=-1;s<=1;s+=2)
                {
                    V ridge=V.right*s*half*1.073f-tangent*d;
                    V across=V.Cross(normal,ridge.normalized);
                    m.Block(origin+ridge*.5f+tangent*d*.62f,ridge*.521f,across*d*.424f,
                        normal*(rear?.057f:.041f),i%4==1?Rubber:Tread,Rough);
                }
            }
        }

        void Intake()
        {
            // A louvred scoop and cylindrical air cleaner distinguish the stronger engine.
            m.Box(At(0,1.545f,1.08f),At(.71f,.089f,.616f),Oxide);
            m.Box(At(0,1.64f,1.06f),At(.681f,.172f,.598f),Orange);
            m.Box(At(0,1.643f,1.365f),At(.583f,.116f,.026f),Black);
            for(int i=-3;i<=3;i++)m.Box(At(.076f*i,1.644f,1.386f),At(.023f,.11f,.03f),Chrome);
            V stack=At(.306f,1.456f,.436f);
            kit.Round(stack,stack+V.up*.53f,.091f,.092f,Black,9);
            kit.Round(stack+V.up*.29f,stack+V.up*.68f,.14f,.143f,Steel,10);
            for(int i=0;i<4;i++)
                kit.Round(stack+V.up*(.303f+i*.118f),stack+V.up*(.332f+i*.118f),.154f,.154f,Chrome,10);
            kit.Round(stack+V.up*.68f,stack+V.up*.75f,.18f,.121f,Orange,10);
        }

        void Bonnet()
        {
            m.Box(At(0,.476f,0),At(.698f,.259f,2.77f),Black,Rough);
            m.Box(At(0,.681f,.691f),At(.774f,.218f,1.99f),Oxide);
            m.Box(At(0,.861f,.724f),At(.841f,.262f,1.78f),Steel,Zinc);
            m.Box(At(0,1.188f,.759f),At(.937f,.556f,1.673f),Paint);
            m.Box(At(0,1.468f,.759f),At(.836f,.091f,1.646f),Hot);
            m.Box(At(0,1.519f,.767f),At(.104f,.019f,1.464f),Paint);
            for(int s=-1;s<=1;s+=2)
            {
                V side=V.right*s;
                m.Beam(At(s*.454f,1.445f,-.08f),At(s*.454f,1.445f,1.573f),.073f,Hot);
                m.Box(At(s*.471f,1.327f,.753f),At(.017f,.061f,1.626f),Cream);
                m.Box(At(s*.469f,1.09f,1.031f),At(.024f,.271f,.867f),Primer);
                for(int i=0;i<11;i++)
                {
                    V a=At(.487f*s,1.192f,1.424f-i*.077f);
                    m.Beam(a,a-At(0,.193f,.059f),.034f,Black);
                    m.Beam(a+side*.009f,a+side*.009f-At(0,.106f,.033f),.018f,Steel);
                }
                for(int i=0;i<5;i++)
                {
                    float z=.31f+i*.19f;
                    kit.Round(At(.401f*s,.488f,z),At(.401f*s,.877f,z-.057f),.056f,.071f,Steel,7);
                }
                V plate=At(s*.476f,1.114f,.273f);
                m.Box(plate,At(.023f,.242f,.428f),Cream);
                m.Box(plate+side*.012f,At(.018f,.209f,.396f),Blue);
                const string number="111101100101111111001001111001";
                for(int j=0;j<5;j++)
                for(int k=0;k<6;k++)
                {
                    if(number[j*6+k]=='0') continue;
                    var p=plate+At(.026f*s,(2-j)*.034f,s*((2.5f-k)*.042f+(k<3?.019f:-.019f)));
                    m.Box(p,At(.016f,.035f,.043f),Cream,Grain,.33f);
                }
                V pipe=At(.447f*s,.718f,1.358f);
                m.Beam(pipe,pipe-V.forward*.849f,.055f,Primer);
                m.Beam(pipe,pipe+V.up*.181f,.068f,Steel);
                m.Beam(pipe-V.forward*.849f,pipe-At(0,.168f,.936f),.064f,Steel);
                for(int i=0;i<9;i++)
                {
                    float z=.758f+.751f*Sin(i*5.6f+s);
                    m.Box(At(s*.478f,1.39f+.019f*Sin(i),z),At(.007f,.031f,.024f+.035f*(i%3)),i%3==0?Oxide:Primer,Rough);
                }
            }

            m.Box(At(0,1.086f,1.597f),At(.908f,.736f,.073f),Cream);
            m.Box(At(0,1.068f,1.647f),At(.818f,.631f,.042f),Black);
            for(int i=-6;i<=6;i++)
                m.Box(At(i*.059f,1.068f,1.678f),At(.016f,.607f,.032f),Steel);
            for(int i=-1;i<=1;i+=2)
                m.Box(At(0,1.068f+i*.213f,1.69f),At(.826f,.021f,.022f),Chrome);
            V badge=At(0,1.277f,1.716f);
            m.Block(badge,At(.064f,.064f,0),At(-.064f,.064f,0),V.forward*.018f,Paint);
            m.Block(badge+V.forward*.02f,At(.031f,.031f,0),At(-.031f,.031f,0),V.forward*.008f,Cream);
            kit.Round(At(-.798f,.4f,1.077f),At(.798f,.4f,1.077f),.075f,.075f,Steel);
            m.Box(At(0,.556f,1.614f),At(1.317f,.18f,.187f),Primer);
            for(int i=-3;i<=3;i++)
                m.Box(At(i*.114f,.529f,1.74f),At(.104f,.249f,.174f),i%2==0?Steel:Rubber,Zinc);
            for(int s=-1;s<=1;s+=2)
            {
                V p=At(.571f*s,1.204f,1.409f);
                m.Beam(p,p-V.right*(s*.17f),.069f,Steel);
                kit.Round(p-V.forward*.112f,p+V.forward*.049f,.099f,.14f,Black,10);
                kit.Round(p+V.forward*.05f,p+V.forward*.084f,.142f,.136f,Chrome,10);
                kit.Round(p+V.forward*.084f,p+V.forward*.099f,.114f,.093f,lamps==0?Lamp:Swatch(CarParts.Lights),10,1);
                m.Box(p+V.forward*.104f,At(.024f,.131f,.014f),Cream,Grain,.55f);
            }

            V pipeTop=Stack;
            kit.Round(pipeTop-V.up*.927f,pipeTop,.047f,.043f,Steel,8);
            kit.Round(pipeTop-V.up*.804f,pipeTop-V.up*.337f,.081f,.079f,Black,9);
            for(int j=0;j<2;j++)
            {
                V p=pipeTop-V.up*(.754f-j*.369f);
                kit.Round(p,p+V.up*.034f,.083f,.083f,Primer,10);
            }
            kit.Round(pipeTop-V.up*.063f,pipeTop,.053f,.061f,Black,9);
            V intake=At(.288f,1.514f,.841f);
            kit.Round(intake,intake+V.up*.207f,.056f,.061f,Steel,8);
            kit.Round(intake+V.up*.163f,intake+V.up*.264f,.105f,.11f,Black,9);
            kit.Round(intake+V.up*.264f,intake+V.up*.291f,.124f,.071f,Shadow,9);
        }

        void Cab()
        {
            m.Box(At(0,.781f,-.712f),At(1.135f,.109f,1.528f),Paint);
            m.Box(At(0,.846f,-.692f),At(1.085f,.042f,1.378f),Steel,Zinc);
            kit.Round(At(-.819f,.649f,-.875f),At(.819f,.649f,-.875f),.165f,.165f,Black);
            m.Box(At(0,.641f,-1.243f),At(.756f,.434f,.324f),Primer,Rough);
            for(int s=-1;s<=1;s+=2)
            {
                float x=.541f*s;
                V side=V.right*s;
                // A-pillar, roll hoop, mirror on its wire bracket and ladder.
                V nose=At(x,1.256f,-.045f),top=At(x,2.383f,-.147f);
                V aft=At(x,2.383f,-1.317f);
                m.Beam(nose,top,.063f,Cream);
                m.Beam(aft,At(x,.852f,-1.367f),.083f,Cream);
                m.Beam(aft,top,.055f,Oxide);
                m.Beam(nose,At(x,.816f,-.025f),.068f,Primer);
                m.Beam(At(x,2.207f,-.13f),At(s*.771f,2.239f,.008f),.026f,Black);
                m.Box(At(s*.771f,2.188f,.017f),At(.149f,.219f,.053f),Black);
                m.Box(At(s*.771f,2.187f,-.012f),At(.126f,.185f,.018f),Mint);
                m.Beam(At(x,.784f,-.14f),At(s*.65f,.369f,-.14f),.047f,Steel);
                for(int j=0;j<2;j++)
                    m.Box(At(s*(.63f+.063f*j),.617f-j*.213f,-.09f),At(.316f,.046f,.295f),Steel,Zinc);
                m.Box(At(x,1.203f,-.924f),At(.073f,.78f,1.299f),Paint);
                m.Box(At(.788f*s,1.382f,-.897f),At(.576f,.084f,1.022f),Cream);
                m.Beam(At(s*1.048f,1.36f,-1.423f),At(s*1.048f,1.36f,-.393f),.067f,Shadow);
                m.Box(At(.788f*s,1.414f,-.897f),At(.484f,.039f,.979f),Paint);
                for(int end=-1;end<=1;end+=2)
                {
                    var mid=At(.788f*s,1.264f,-.895f+.647f*end);
                    m.Block(mid,V.right*.281f,At(0,.123f,-end*.149f),At(0,.036f,end*.034f)*end,Cream);
                }
                var tail=At(.804f*s,1.237f,-1.636f);
                m.Box(tail,At(.271f,.151f,.095f),Black);
                m.Box(tail+At(.044f*s,0,-.053f),At(.149f,.106f,.044f),Hot,Grain,.94f);
                m.Box(tail+At(-.081f*s,0,-.053f),At(.087f,.106f,.044f),Orange,Grain,.83f);
                m.Box(tail+At(0,-.316f,.024f),At(.363f,.518f,.054f),Rubber,Rough);
                m.Box(tail+At(0,-.541f,-.009f),At(.361f,.036f,.013f),Cream);
                m.Beam(At(.209f*s,.739f,-1.391f),At(.33f*s,.493f,-1.753f),.082f,Steel);
                m.Beam(At(.348f*s,1.058f,-1.363f),At(.297f*s,.546f,-1.685f),.048f,Chrome);
                m.Beam(At(.338f*s,1.058f,-1.363f),At(.323f*s,.821f,-1.514f),.079f,Black);
            }
            m.Beam(At(-.341f,.492f,-1.759f),At(.341f,.492f,-1.759f),.069f,Black);
            m.Box(At(0,.492f,-1.804f),At(.194f,.075f,.196f),Steel);
            kit.Round(At(0,.406f,-1.846f),At(0,.568f,-1.846f),.032f,.039f,Chrome,7);

            // Padded seat and open cockpit. The driver's hands meet the wheel rim.
            kit.Round(At(0,.851f,-.867f),At(0,1.042f,-.867f),.101f,.131f,Black,9);
            m.Box(At(0,1.035f,-.828f),At(.612f,.112f,.557f),Rubber);
            m.Box(At(0,1.054f,-.83f),At(.621f,.035f,.561f),Shadow);
            m.Box(At(0,1.255f,-1.168f),At(.627f,.44f,.115f),Rubber);
            m.Box(At(0,1.341f,-1.169f),At(.631f,.039f,.12f),Shadow);
            kit.Round(At(0,.896f,-.033f),SteeringRig.TractorHub,.061f,.033f,Steel,7);
            m.Beam(At(.33f,.82f,-.518f),At(.309f,1.29f,-.459f),.028f,Chrome);
            m.Box(At(.309f,1.29f,-.459f),V.one*.072f,Hot);
            Accessories();
            if(roof==2)
            {
                m.Beam(At(-.58f,2.37f,-1.313f),At(.58f,2.37f,-1.313f),.11f,Cream);
                m.Box(At(.431f,2.424f,-1.24f),At(.29f,.079f,.285f),Steel);
                return;
            }
            m.Box(At(0,2.366f,-.726f),At(1.431f,.097f,1.626f),Cream);
            m.Box(At(0,2.423f,-.726f),At(1.312f,.054f,1.491f),Paint);
            m.Box(At(0,2.338f,-.716f),At(1.452f,.032f,1.649f),Primer);
            for(int i=-3;i<=3;i++)
                m.Box(At(.157f*i,2.454f,-.715f),At(.047f,.028f,1.328f),Hot);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(At(.538f*s,2.271f,-1.453f),At(.196f,.086f,.111f),Black);
                m.Box(At(.538f*s,2.27f,-1.511f),At(.163f,.056f,.024f),Lamp,Grain,.82f);
            }
            kit.Round(LightPos-V.up*.081f,LightPos,.122f,.113f,Black);
        }

        static void Coat(Weave shape)
        {
            FarmArt.FlightCoat(shape);
            shape.Rim(.526f,.578f,.218f,.196f,0xff6436,10,54);
        }

        static void Rider(Weave shape)
        {
            for(int s=-1;s<=1;s+=2)
            {
                V hip=At(.129f*s,-.023f,0),knee=At(.207f*s,-.04f,.344f),ankle=At(.203f*s,-.25f,.473f);
                shape.Rod(hip,knee,.119f,.094f,Dye.Sea,8);
                shape.Oval(knee,V.one*.099f,Dye.Sea,7,4);
                shape.Rod(knee,ankle,.088f,.074f,Black,8);
                shape.Box(ankle+At(0,-.021f,.051f),At(.172f,.125f,.25f),Rubber);
            }
        }
    }
}
