using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class SkyMotor
    {
        static V Hub(int i)=>At((i%2==0?-1:1)*1.263f,.633f,i<2?-1.23f:1.23f);

        void Turbines()
        {
            for(int i=0;i<4;i++)
            {
                V p=Hub(i);
                int side=i%2==0?-1:1;
                int shell=i==2&&paint==0?0xb66133:BodyShade;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    V basePoint=At(.76f*side,.478f,p.z+sign*.413f);
                    m.Beam(basePoint,p+At(-side*.178f,-.052f,sign*.278f),.083f,Steel);
                    m.Beam(basePoint+V.up*.23f,p+At(-side*.28f,.036f,sign*.20f),.045f,Old);
                    m.Box(basePoint+V.up*.11f,At(.136f,.252f,.128f),Chrome);
                }
                const int n=16;
                for(int j=0;j<n;j++)
                {
                    V a=Circle(j*2*PI/n),b=Circle((j+1)*2*PI/n);
                    V left=p+a*.376f,right=p+b*.376f;
                    V up=V.up*.106f;
                    V lower=V.down*.125f;
                    V band=V.down*.069f;
                    V edge=V.up*.081f;
                    // The centre is actually open, keeping the skyline visible between the blades.
                    m.Face(right+band,right+edge,left+edge,left+band,shell,Rough);
                    m.Face(right+edge,right+up,left+up,left+edge,Chrome);
                    m.Face(right+lower,right+band,left+band,left+lower,Black);
                    m.Face(p+a*.319f+lower,p+a*.319f+up,p+b*.319f+up,p+b*.319f+lower,Steel);
                    m.Face(left+up,right+up,p+b*.319f+up,p+a*.319f+up,j%4==1?Red:Bone);
                    m.Face(right+lower,left+lower,p+a*.319f+lower,p+b*.319f+lower,Steel);
                    m.Face(p+b*.3765f+band,p+b*.3765f+band*.62f,
                        p+a*.3765f+band*.62f,p+a*.3765f+band,Cool,Grain,.84f);
                }
                m.Beam(p+At(0,-.075f,-.338f),p+At(0,-.075f,.338f),.033f,Steel);
                m.Beam(p+At(-.341f,-.075f,0),p+At(.341f,-.075f,0),.033f,Steel);
                m.Ring(p+V.down*.122f,p+V.up*.053f,.088f,.078f,8,Black);
                m.Ring(p+V.down*.148f,p+V.down*.122f,.059f,.075f,8,Cool,Grain,true,0,.95f);
                m.Box(p+At(.373f*side,0,0),At(.073f,.082f,.122f),
                    i<2?Red:Glow,Grain,.94f);
            }
        }

        void Wheel()
        {
            V axis=V.right;
            kit.Round(-axis*.088f,axis*.088f,.337f,.337f,Rubber,14,0,true,Rough);
            for(int s=-1;s<=1;s+=2)
            {
                V a=axis*s;
                kit.Round(a*.087f,a*.113f,.335f,.289f,Black,14);
                if(rims!=0){DressWheel(a);continue;}
                kit.Round(a*.113f,a*.119f,.221f,.221f,Chrome,12);
                kit.Round(a*.119f,a*.127f,.186f,.17f,Steel,12);
                kit.Round(a*.127f,a*.153f,.119f,.087f,Chrome,9);
                kit.Round(a*.153f,a*.168f,.063f,.044f,Old,8);
                for(int j=0;j<6;j++)
                {
                    V r=At(0,Sin(j*PI/3),Cos(j*PI/3));
                    m.Box(a*.131f+r*.144f,At(.021f,.045f,.044f),Black);
                }
            }
            for(int j=0;j<14;j++)
            {
                float a=(j+.5f)*PI/7;
                V y=At(0,Cos(a),Sin(a));
                V z=V.Cross(axis,y);
                m.Block(y*.334f,axis*.079f,y*.007f,z*.023f,Black,Rough);
            }
        }

        void Rotor()
        {
            for(int j=0;j<4;j++)
            {
                V a=Circle(j*PI/2),b=Circle(j*PI/2+.27f);
                V across=Circle(j*PI/2+PI/2);
                V tip=b*.294f;
                V leading=across*.059f+V.up*.017f;
                V trailing=across*.047f+V.up*.022f;
                m.Face(a*.034f+leading,tip+leading,tip-trailing,a*.034f-trailing,Black);
                m.Face(tip+leading,tip+leading+b*.023f,tip-trailing+b*.023f,tip-trailing,j%2==0?Orange:Bone,Grain,.7f);
            }
            m.Ring(V.up*.02f,V.up*.119f,.082f,.042f,9,Orange,Grain,true,0,.38f);
            m.Ring(V.up*.119f,V.up*.132f,.041f,.029f,9,Chrome);
        }

        void RunningGear()
        {
            Wheel();
            wheels[0]=kit.Part("Steel Tire 1",Root,WheelPos(0));
            var tire=wheels[0].GetComponent<MeshFilter>().sharedMesh;
            Rotor();
            rotors[0]=kit.Part("Lift 1",body,Hub(0));
            var blades=rotors[0].GetComponent<MeshFilter>().sharedMesh;
            for(int i=1;i<4;i++)
            {
                wheels[i]=kit.Part("Steel Tire "+(i+1),Root,WheelPos(i),tire);
                rotors[i]=kit.Part("Lift "+(i+1),body,Hub(i),blades);
            }
            for(int j=0;j<9;j++)
            {
                float a=j*PI*2/9,b=(j+1)*PI*2/9;
                V u=At(Cos(a),Sin(a),0), v=At(Cos(b),Sin(b),0);
                m.Triangle(u*.082f,V.back*(j%2==0?.63f:.34f),v*.082f,
                    j%2==0?0x4cb9c8:Cool,Grain,0,.98f);
                m.Triangle(u*.119f,V.back*.21f+u*.065f,v*.112f,Glow,Grain,0,.98f);
            }
            jets[0]=kit.Part("Jet I",body,At(-.493f,.244f,-2.198f));
            jets[1]=kit.Part("Jet II",body,At(.493f,.244f,-2.198f),
                jets[0].GetComponent<MeshFilter>().sharedMesh);
        }

        static V WheelPos(int i)=>At((i%2==0?-1:1)*.76f,.342f,i<2?-1.227f:1.227f);

        void BuildRoofRack()
        {
            for(int i=0;i<6;i++)
                m.Box(At(-.525f+.21f*i,.109f,0),At(.049f,.054f,1.202f),Chrome);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(At(.564f*s,.238f,0),At(.041f,.046f,1.237f),Steel);
                m.Box(At(0,.226f,.602f*s),At(1.14f,.035f,.034f),Steel);
                m.Box(At(0,.090f,.493f*s),At(1.282f,.067f,.091f),Steel);
                for(int t=-1;t<=1;t+=2)
                {
                    m.Beam(At(.652f*s,-.051f,.493f*t),At(.611f*s,.09f,.493f*t),.046f,Steel);
                    m.Beam(At(.564f*s,.09f,.596f*t),At(.564f*s,.245f,.596f*t),.037f,Chrome);
                }
            }

            // Sun-faded canvas suitcase with leather corners, straps, latches and a brass handle.
            V p=At(-.142f,.30f,.236f);
            m.Box(p,At(.735f,.319f,.539f),0xc28442,Rough);
            m.Box(p+V.up*.056f,At(.743f,.023f,.555f),Primer);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(p+V.right*.217f*s,At(.045f,.346f,.559f),Primer);
                m.Box(p+At(.217f*s,.174f,-.085f),At(.076f,.024f,.071f),Orange);
                for(int t=-1;t<=1;t+=2)
                    m.Box(p+At(.319f*s,.130f,.217f*t),At(.118f,.088f,.121f),Old);
                m.Box(p+At(.102f*s,.032f,-.294f),At(.029f,.103f,.065f),Steel);
            }
            m.Box(p+At(0,.036f,-.322f),At(.235f,.039f,.031f),Chrome);
            // A dented bucket holding a spare bobber.
            V bucket=At(.373f,.14f,.30f);
            m.Ring(bucket,bucket+V.up*.313f,.123f,.164f,10,0x858c80,Zinc,false);
            m.Ring(bucket+V.up*.285f,bucket+V.up*.292f,.151f,.152f,10,0x2c5864);
            m.Ring(bucket+V.up*.31f,bucket+V.up*.335f,.169f,.169f,10,Chrome,Grain,false);
            V cork=bucket+At(.042f,.28f,.03f);
            m.Ring(cork,cork+V.up*.057f,.023f,.054f,7,Bone);
            m.Ring(cork+V.up*.057f,cork+V.up*.119f,.054f,.022f,7,Red);
            m.Ring(cork+V.up*.119f,cork+V.up*.184f,.012f,.012f,5,Black);

            // Deck flotation ring tied to its own crossbar.
            V centre=At(-.264f,.272f,-.315f);
            for(int j=0;j<16;j++)
            {
                V a=Circle(j*PI/8),b=Circle((j+1)*PI/8);
                int c=j%4==0?Bone:Signal;
                m.Face(centre+b*.249f,centre+b*.249f+V.up*.105f,
                    centre+a*.249f+V.up*.105f,centre+a*.249f,c,Grain,.21f);
                m.Face(centre+a*.134f,centre+a*.134f+V.up*.105f,
                    centre+b*.134f+V.up*.105f,centre+b*.134f,c);
                m.Face(centre+a*.249f+V.up*.105f,centre+b*.249f+V.up*.105f,
                    centre+b*.134f+V.up*.105f,centre+a*.134f+V.up*.105f,c,Grain,.3f);
            }
            m.Box(centre-V.up*.068f,At(.43f,.126f,.4f),0x775737,Timber);
            m.Beam(centre+At(-.24f,.117f,.145f),centre+At(.23f,.117f,-.133f),.026f,0xb9975a);
            m.Beam(centre+At(.23f,.117f,-.133f),centre+At(.26f,-.1f,-.179f),.026f,0xb9975a);
            // Collapsible landing net and cross-woven twine.
            V net=At(.32f,.367f,-.322f);
            for(int j=0;j<10;j++)
                m.Beam(net+Circle(j*PI/5)*.22f,net+Circle((j+1)*PI/5)*.22f,.026f,Chrome);
            for(int i=-2;i<=2;i++)
            {
                float v=.063f*i;
                float t=Sqrt(.21f*.21f-v*v);
                m.Beam(net+At(-t,0,v),net+At(0,-.16f,v*.5f),.011f,0x9f8a68);
                m.Beam(net+At(t,0,v),net+At(0,-.16f,v*.5f),.011f,0x9f8a68);
                m.Beam(net+At(v,0,-t),net+At(v*.5f,-.16f,0),.011f,Bone);
                m.Beam(net+At(v,0,t),net+At(v*.5f,-.16f,0),.011f,Bone);
            }
            m.Beam(net+At(.103f,.006f,.178f),At(.57f,.564f,.822f),.037f,0xae7745,Timber);
            m.Beam(At(.55f,.523f,.683f),At(.579f,.59f,.921f),.046f,Red);
        }

        void Flag()
        {
            m.Beam(V.zero,At(-.09f,.695f,-.203f),.017f,Black);
            m.Triangle(At(-.09f,.695f,-.203f),At(-.19f,.596f,-.596f),
                At(-.068f,.50f,-.149f),Signal,Grain,155,.4f);
            m.Triangle(At(-.09f,.677f,-.209f),At(-.254f,.566f,-.566f),
                At(-.068f,.49f,-.153f),Red,Grain,141,.24f);
        }

        public void Tick(float time,float speed,bool flying,float steering=0)
        {
            if(!Root) return;
            SkyMotorParts.SyncLight();
            if(groundGlow&&groundGlow.gameObject.activeSelf!=(Abs(Root.position.y)<.4f))
                groundGlow.gameObject.SetActive(Abs(Root.position.y)<.4f);
            float dt=lastTime<0?0:Clamp(time-lastTime,0,.12f);
            lastTime=time;
            float motion=Clamp01(Abs(speed)/12);
            float shake=(flying?.59f:.27f)+.48f*motion;
            AnimateCrew(time,motion,flying);
            column.Pose(steering,pilot.aboard?pilot.torso:null);
            float hum=Sin(time*40)*.64f+Sin(time*63)*.36f;
            float bob=flying?.024f*Sin(time*3.9f):0;
            body.localPosition=V.up*(bob+hum*.017f*shake);
            body.localRotation=Quaternion.Euler(.51f*shake*Sin(time*8.1f),
                .12f*shake*hum,.68f*shake*Sin(time*12));
            if(rack)rack.localRotation=Quaternion.Euler(.8f*shake*Sin(time*29),0,.96f*shake*Sin(time*19));
            bumper.localRotation=Quaternion.Euler(hum*7*shake,1.8f+Sin(time*8)*.71f,
                2.13f+.66f*shake*Sin(time*34));
            if(pennant)pennant.localRotation=Quaternion.Euler(-motion*9+Sin(time*18)*4,Sin(time*11)*8,3*Sin(time*6));
            roll=Repeat(roll+dt*speed*Rad2Deg/.337f*(flying?.17f:1),360);
            rotorAngle=Repeat(rotorAngle+dt*(flying?845+motion*508:55+motion*241),360);
            for(int i=0;i<4;i++)
            {
                float s=i%2==1?1:-1;
                float flutter=Sin(time*22+i*4.14f);
                V w=WheelPos(i);
                w.y+=flying?.021f*flutter:.006f*flutter*motion;
                wheels[i].localPosition=w;
                wheels[i].localRotation=Quaternion.Euler(0,(i>=2&&!flying?steering:0)+flutter*shake*1.8f,s*(flying?12:1))
                    *Quaternion.AngleAxis(roll,V.right);
                rotors[i].localRotation=Quaternion.Euler(0,s*rotorAngle+i*23,0);
            }
            for(int i=0;i<2;i++)
            {
                if(jets[i].gameObject.activeSelf!=flying) jets[i].gameObject.SetActive(flying);
                jets[i].localScale=At(1,1,.42f+motion*.86f+Sin(time*47+i*4)*.168f);
            }
        }
    }
}
