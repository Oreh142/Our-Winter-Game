using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class SkyMotor
    {
        sealed class Occupant
        {
            public Transform torso, head;
            public CrewHead face;
            public bool aboard;
            public float look, pitch, tension;
        }
        readonly Occupant pilot=new Occupant(), guest=new Occupant();

        // All coordinates in car space. The lettering and accessories on the luggage
        // rack remain on their original suspended rig, independent of the window frame.
        void Interior()
        {
            const int leather=0x653a2d, inset=0x955342, piping=0xbb8558;
            m.Box(At(0,.876f,-.098f),At(1.51f,.047f,2.33f),Black);
            if(!OpenTop)m.Box(At(0,1.39f,-.143f),At(1.267f,.036f,1.299f),Steel);
            m.Box(At(0,.933f,-.959f),At(1.394f,.16f,.168f),leather);
            m.Box(At(0,1.022f,-.971f),At(1.365f,.027f,.146f),piping);
            for(int j=-7;j<=7;j++)
                m.Box(At(.085f*j,.951f,-.872f),At(.077f,.137f,.033f),inset);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*.338f;
                m.Box(At(x,.952f,-.116f),At(.574f,.203f,.139f),leather);
                m.Box(At(x,1.048f,-.116f),At(.551f,.025f,.144f),piping);
                for(int j=-2;j<=2;j++)
                    m.Box(At(x+.087f*j,.966f,-.044f),At(.079f,.149f,.035f),inset);
                for(int j=-1;j<=1;j+=2)
                {
                    m.Beam(At(x+.086f*j,1.05f,-.118f),At(x+.086f*j,1.124f,-.126f),.019f,Chrome);
                    m.Box(At(x+.248f*j,.961f,-.055f),At(.062f,.185f,.078f),leather);
                    m.Box(At(x+.225f*j,.961f,-.022f),At(.018f,.159f,.023f),piping);
                }
                m.Box(At(x,1.137f,-.133f),At(.269f,.114f,.103f),leather);
                m.Box(At(x,1.159f,-.131f),At(.275f,.019f,.107f),piping);
                m.Box(At(s*.716f,.894f,-.158f),At(.068f,.074f,2.132f),Steel);
                m.Box(At(s*.719f,.926f,-.071f),At(.046f,.014f,2.037f),Black);
                m.Box(At(s*.697f,.952f,-.15f),At(.017f,.056f,.017f),Chrome);
                m.Box(At(s*.697f,.979f,-.15f),At(.028f,.019f,.026f),Rubber);
                if(!OpenTop)m.Box(At(x,1.35f,.465f),At(.464f,.032f,.155f),Bone);
            }

            // Walnut insert, radio, heater controls and instrument binnacle.
            m.Box(At(0,.912f,.792f),At(1.416f,.104f,.255f),Rubber);
            m.Box(At(0,.935f,.654f),At(1.383f,.063f,.029f),Old,Timber);
            m.Box(At(.05f,.947f,.632f),At(.274f,.065f,.036f),Chrome);
            m.Box(At(.05f,.948f,.611f),At(.174f,.043f,.022f),Black);
            m.Box(At(.05f,.951f,.596f),At(.146f,.018f,.011f),Orange,Grain,.71f);
            for(int s=-1;s<=1;s+=2)
                kit.Round(At(.05f+s*.111f,.945f,.624f),At(.05f+s*.111f,.945f,.579f),.019f,.021f,Black,8);
            m.Box(At(-.338f,.975f,.703f),At(.381f,.108f,.133f),Rubber);
            for(int i=-1;i<=1;i++)
            {
                V at=At(-.338f+i*.112f,.977f,.639f);
                kit.Round(at,at-V.forward*.013f,.051f,.052f,Chrome,10);
                kit.Round(at-V.forward*.013f,at-V.forward*.017f,.043f,.043f,Black,10);
                m.Beam(at-V.forward*.021f,at+At(.018f*i,.027f,-.021f),.009f,Orange);
            }

            // Two-spoke steering wheel, tilted toward the driver.
            V center=At(-.338f,.985f,.527f);
            V Rim(float a)=>center+At(.171f*Cos(a),.15f*Sin(a),.078f*Sin(a));
            for(int j=0;j<16;j++)
                m.Beam(Rim(PI*j/8),Rim(PI*(j+1)/8),.022f,j%8==3?Chrome:Black);
            kit.Round(center,At(-.338f,.882f,.722f),.034f,.039f,Black,8);
            m.Beam(Rim(0),Rim(PI),.042f,Steel);
            m.Box(center,At(.117f,.069f,.052f),Black);
            m.Box(center+V.back*.031f,At(.035f,.048f,.017f),Red);
            // Rear-view mirror and small amber ornament.
            m.Beam(At(0,1.403f,.505f),At(0,1.323f,.446f),.022f,Chrome);
            m.Box(At(0,1.324f,.447f),At(.231f,.079f,.036f),Black);
            m.Box(At(0,1.324f,.427f),At(.201f,.055f,.013f),Tint);
            m.Beam(At(0,1.301f,.446f),At(0,1.222f,.435f),.009f,Old);
            m.Block(At(0,1.198f,.435f),At(.026f,.026f,0),At(-.026f,.026f,0),V.forward*.01f,Orange,Grain,.47f);
            m.Box(At(0,1.198f,.448f),At(.021f,.021f,.012f),Bone);
        }

        static void Jacket(Weave mesh,bool driver)
        {
            mesh.Oval(At(0,-.012f,0),At(.253f,.157f,.177f),Dye.Ochre,10,6,45);
            mesh.Rim(.067f,.116f,.179f,.128f,Dye.Sea,10);
            mesh.Rim(.044f,.081f,.182f,.179f,Dye.Vermilion,10,69);
            mesh.Box(At(0,-.017f,.168f),At(.025f,.15f,.023f),Dye.Brass);
            for(int i=-1;i<=1;i+=2)
            {
                V shoulder=At(i*.203f,-.017f,.018f);
                V elbow=At(i*.255f,-.086f,.211f);
                V hand=driver?At(i*.162f,.032f,.389f):At(i*.114f,-.081f,.311f);
                mesh.Oval(shoulder,At(.081f,.098f,.093f),Dye.Ochre,8,4,55);
                mesh.Rod(shoulder,elbow,.09f,.071f,Dye.Ochre,7,38);
                mesh.Rod(V.Lerp(shoulder,elbow,.31f),V.Lerp(shoulder,elbow,.53f),.09f,.084f,Dye.Sand,7);
                mesh.Rod(elbow,hand,.082f,.061f,Dye.Brass,7,39);
                mesh.Rod(V.Lerp(elbow,hand,.57f),V.Lerp(elbow,hand,.8f),.072f,.069f,Dye.Sea,8);
                mesh.Oval(hand,At(.059f,.057f,.056f),Dye.Cord,7,4);
                mesh.Oval(hand+At(-i*.028f,.032f,-.024f),At(.031f,.032f,.041f),Dye.Wood,6,4);
            }
            // The passenger holds a folded route map.
            if(!driver)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    mesh.Box(At(i*.069f,-.023f,.33f),At(.15f,.174f,.011f),Dye.Sand,42,i*17);
                    mesh.Box(At(i*.069f,.037f,.323f),At(.118f,.019f,.009f),Dye.Sea,22,i*17);
                    mesh.Box(At(i*.069f,.009f,.323f),At(.088f,.01f,.009f),Dye.Rust,22,i*17);
                }
            }
        }

        public void SetCrew(Worker driver,Worker passenger)
        {
            if(!Root) return;
            Seat(pilot,driver,true);
            Seat(guest,passenger,false);
        }

        void Seat(Occupant seat,Worker worker,bool driver)
        {
            if(worker==null)
            {
                if(seat.aboard) seat.torso.gameObject.SetActive(false);
                seat.aboard=false;
                return;
            }
            if(!seat.torso)
            {
                seat.torso=kit.CrewPart(body,driver?"Водитель":"Пассажир",
                    At(driver?-.338f:.338f,.961f,.154f),mesh=>Jacket(mesh,driver));
                seat.head=kit.CrewPart(seat.torso,"Капюшон",V.up*.035f,FarmArt.FlightHood);
                seat.face=new CrewHead(seat.head,kit.CrewPart);
            }
            if(!seat.aboard) seat.torso.gameObject.SetActive(true);
            seat.aboard=true;
            seat.face.SetFan(worker.Fan,worker.Speaking);
            seat.head.localScale=V.one*(worker.Fan?.746f:.895f);
            seat.look=driver?0:Clamp(DeltaAngle(Root.eulerAngles.y,worker.Yaw),-47,47);
            seat.pitch=Clamp(worker.Pitch,-31,32);
            seat.tension=worker.Hook>0?worker.Tension:0;
        }

        void AnimateCrew(float t,float speed,bool flying)
        {
            if(pilot.aboard) Nod(pilot,t,speed,flying,-1);
            if(guest.aboard) Nod(guest,t+2.32f,speed,flying,1);
        }

        static void Nod(Occupant seat,float t,float speed,bool flying,int sign)
        {
            float cast=Clamp01(seat.tension);
            float bob=(flying?1:2.7f)*speed*Sin(t*11);
            float yaw=seat.look*.71f+Sin(t*1.7f)*(sign<0?7:19);
            seat.head.localRotation=Quaternion.Euler(
                seat.pitch*.39f+Sin(t*3)*2+bob-cast*9,yaw+cast*sign*27,sign*(bob*.49f+2*Sin(2*t)));
            seat.face.Tick(t);
        }
    }
}
