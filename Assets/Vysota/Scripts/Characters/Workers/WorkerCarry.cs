using UnityEngine;
using static Vysota.Dye;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        // Keep the mesh on the animated palm. Author each pose in worker axes
        // at rest, independent of the roll of the imported bones.
        sealed class WorkerCarry
        {
            readonly FarmArt art;
            readonly MeshFilter item;
            readonly MeshRenderer surface;
            readonly Material atlas;
            readonly Quaternion toGrip;
            ItemId shown;

            public static Quaternion Shoulder(float step,float attack)=>
                Quaternion.Euler(8*step-12-67*attack,-38*attack,6-12*attack);
            public static Quaternion Elbow(float attack)=>Quaternion.Euler(-44+15*attack,0,0);

            public WorkerCarry(FarmArt art,Transform model,Transform grip)
            {
                this.art=art;
                var prop=Object.Instantiate(Resources.Load<GameObject>("Field/HandTool"),grip,false);
                item=prop.GetComponent<MeshFilter>();
                surface=prop.GetComponent<MeshRenderer>();
                atlas=surface.sharedMaterial;
                toGrip=Quaternion.Inverse(grip.rotation)*model.rotation*
                    Quaternion.Inverse(Shoulder(0,0)*Elbow(0));
                prop.SetActive(false);
            }

            public void Equip(ItemId id)
            {
                if(shown==id)return;
                shown=id;
                if(id==ItemId.None)
                {
                    item.gameObject.SetActive(false);
                    return;
                }
                var tool=art.hand.PropMesh(id);
                item.sharedMesh=tool?tool:art.Cargo(id);
                surface.sharedMaterial=tool&&id!=ItemId.Hoe?atlas:art.fabric;
                // Field tools use Z up and extend along -X from their handle.
                // Loose cargo is authored Y up, centred on its point of contact.
                var rotation=id switch
                {
                    ItemId.WateringCan=>Quaternion.Euler(0,135,0),
                    ItemId.RyeSeed or ItemId.BeetSeed or ItemId.MoonSeed=>Quaternion.Euler(-6,157,8),
                    ItemId.Sapling=>Quaternion.Euler(0,143,0),
                    ItemId.Sickle=>Quaternion.Euler(13,0,-8)*Quaternion.Euler(0,148,0),
                    ItemId.Axe or ItemId.Hoe or ItemId.Beacon or ItemId.Sprinkler or >=ItemId.MillKit and <=ItemId.WhalePen=>Quaternion.Euler(17,0,-12)*Quaternion.Euler(0,136,0),
                    _=>Quaternion.Euler(6,-25,-13)
                };
                if(tool)rotation*=Quaternion.Euler(-90,0,0);
                float scale=id switch
                {
                    ItemId.WateringCan=>1.28f,
                    ItemId.RyeSeed or ItemId.BeetSeed or ItemId.MoonSeed=>1.12f,
                    _=>tool?1.18f:1
                };
                // The first-person can pivots on its rear handle. Carry it by
                // the top bar instead, with the weight below the glove.
                Vector3 pivot=id==ItemId.WateringCan?V(-.151f,-.005f,.167f):Vector3.zero;
                var local=toGrip*rotation;
                item.transform.SetLocalPositionAndRotation(local*(-pivot*scale),local);
                item.transform.localScale=Vector3.one*scale;
                item.gameObject.SetActive(true);
            }
        }

        // A single shared mesh per inventory type, including the side and back
        // faces that cannot be represented by a hotbar icon.
        Mesh Cargo(ItemId id)=>Shape(1800+(int)id,id.ToString(),m=>
        {
            switch(id)
            {
                case ItemId.Rye:
                case ItemId.Moon:
                case ItemId.Beet:
                    HandCrop(m,id);
                    break;
                case ItemId.Wood:
                    m.Rim(-.145f,.179f,.056f,.052f,Wood,9);
                    m.Rim(.178f,.183f,.045f,.045f,Sand,9);
                    m.Rim(.183f,.185f,.023f,.024f,Brass,8);
                    m.Rim(-.149f,-.144f,.047f,.047f,Sand,9);
                    for(int i=0;i<7;i++)
                        m.Rod(Turn(.9f*i,.052f,-.136f),Turn(.9f*i,.05f,.171f),.009f,.007f,i%2==0?Cord:Brass,4);
                    m.Rod(Up(.071f),V(.084f,.126f,0),.029f,.019f,Wood,7);
                    break;
                case ItemId.Spark:
                case ItemId.Whale:
                case ItemId.Fry:
                case ItemId.School:
                    HandFish(m,id==ItemId.Whale);
                    break;
                case ItemId.Boards:
                    for(int i=-1;i<=1;i++)m.Box(V(0,0,.031f*i),V(.089f,.385f+i*.019f,.027f),i==0?Wood:Sand);
                    for(int k=-1;k<=1;k+=2)m.Box(Up(k*.098f),V(.097f,.022f,.099f),Cord);
                    break;
                case ItemId.Frame:
                    for(int i=0;i<2;i++)
                    {
                        m.Box(V(.231f*i,0,0),V(.036f,.292f,.049f),Wood);
                        m.Box(V(.115f,.128f*(2*i-1),0),V(.262f,.038f,.051f),Brass);
                        m.Box(V(.231f*i,.127f,0),V(.043f,.048f,.059f),Iron);
                    }
                    break;
                case ItemId.Iron:
                case ItemId.Plate:
                    bool plate=id==ItemId.Plate;
                    m.Box(V(.055f,.049f,0),V(.191f,.23f,plate?.022f:.075f),plate?Tin:Slate);
                    for(int k=-1;k<=1;k+=2)
                    {
                        m.Box(V(.055f,.049f+k*.108f,0),V(.195f,.018f,plate?.024f:.081f),plate?Iron:Rust);
                        m.Rod(V(.113f,.049f+.074f*k,-.046f),V(.113f,.049f+.074f*k,.046f),.014f,.014f,Ink,7);
                    }
                    break;
                case ItemId.Drive:
                    m.Rim(-.09f,.181f,.033f,.033f,Iron,8);
                    m.Rim(.084f,.166f,.096f,.096f,Slate,12);
                    for(int i=0;i<10;i++)
                        m.Box(Turn(.62832f*i,.093f,.125f),V(.042f,.069f,.029f),Tin,0,-36*i);
                    m.Rim(.157f,.189f,.056f,.056f,Brass,10);
                    break;
                case ItemId.Straw:
                    for(int i=0;i<21;i++)
                    {
                        float u=(i%5-2)*.032f;
                        float z=(i/5-2)*.032f;
                        m.Rod(V(u,-.13f-i%4*.015f,z),V(u,.136f+i%3*.018f,z),.018f,.016f,i%2==0?Ochre:Lamp,5);
                    }
                    for(int i=-1;i<2;i+=2)m.Box(Up(.087f*i),V(.181f,.026f,.181f),Cord);
                    break;
                case ItemId.Lure:
                    m.Rim(-.133f,.137f,.024f,.023f,Iron,7);
                    m.Rim(.036f,.172f,.051f,.04f,Enamel,8);
                    for(int i=0;i<3;i++)m.Rim(.044f+i*.042f,.062f+i*.042f,.052f,.051f,Pool,8);
                    m.Oval(Up(.182f),V(.05f,.047f,.047f),Ochre,7,4);
                    m.Rod(Up(-.131f),V(.061f,-.133f,0),.014f,.009f,Tin,6);
                    m.Rod(V(.061f,-.133f,0),V(.063f,-.081f,0),.009f,.003f,Tin,6);
                    break;
                case ItemId.Syrup:
                case ItemId.Roe:
                    bool syrup=id==ItemId.Syrup;
                    m.Rim(-.189f,-.05f,.092f,.091f,syrup?0xa83847:Rust,12);
                    m.Rim(-.05f,-.011f,.091f,.042f,syrup?0xe26150:Ochre,12);
                    m.Rim(-.011f,.052f,.042f,.041f,Tin,10);
                    m.Rim(.051f,.087f,.049f,.05f,Wood,10);
                    m.Rim(-.157f,-.089f,.093f,.093f,Sand,12);
                    for(int i=-1;i<2;i+=2)m.Oval(V(0,-.121f,i*.092f),V(.032f,.029f,.006f),syrup?Rust:Ochre,7,4);
                    break;
                case ItemId.Feed:
                case ItemId.Flour:
                    bool grain=id==ItemId.Flour;
                    m.Rim(-.056f,.072f,.038f,.037f,Cord,9);
                    m.Oval(Up(-.163f),V(.125f,.151f,.119f),grain?Sand:Rust,10,6);
                    m.Rim(.035f,.085f,.028f,.071f,grain?Sand:Ochre,8);
                    m.Rim(.009f,.036f,.046f,.046f,Enamel,9);
                    for(int i=-1;i<2;i+=2)
                    {
                        m.Box(V(0,-.168f,i*.114f),V(.128f,.091f,.013f),grain?Brass:Pine);
                        m.Oval(V(0,-.166f,i*.124f),V(grain?.022f:.049f,grain?.039f:.028f,.006f),grain?Lamp:Pool,7,4);
                    }
                    break;
                case ItemId.Fertilizer:
                    m.Rim(-.061f,.074f,.028f,.03f,Cord,8);
                    m.Oval(Up(-.145f),V(.114f,.122f,.102f),Sand,8,5);
                    m.Rim(.043f,.086f,.02f,.064f,Wood,8);
                    m.Rim(-.029f,.03f,.034f,.035f,Leaf,8);
                    for(int k=-1;k<=1;k+=2)m.Box(Up(-.141f)+V(0,0,k*.098f),V(.086f,.058f,.009f),Pine);
                    break;
                default: throw new System.ArgumentOutOfRangeException(nameof(id),id,"Missing carried item");
            }
        });

        static void HandCrop(Weave m,ItemId id)
        {
            if(id==ItemId.Beet)
            {
                m.Oval(Up(-.119f),V(.083f,.091f,.08f),Root,8,5,32);
                m.Rim(-.248f,-.162f,.007f,.045f,Plum,7);
                for(int i=0;i<5;i++)
                {
                    var p=Turn(1.26f*i,.027f,.089f);
                    m.Rod(Up(-.065f),p,.013f,.008f,Root,5);
                    LeafBlade(m,p,1.26f*i,.161f,.054f,Leaf,Lime);
                }
                return;
            }
            if(id==ItemId.Moon)
            {
                var bud=Up(.235f);
                m.Rod(Up(-.125f),bud,.013f,.012f,Enamel);
                LeafBlade(m,Up(.074f),.3f,.168f,.041f,Enamel,Pool);
                m.Oval(bud,V(.045f,.058f,.045f),Mist,7,4,232);
                for(int i=0;i<8;i++)
                {
                    var petal=Turn(.7854f*i,.082f,.046f);
                    var side=Turn(.7854f*i+1.57f,.04f);
                    m.Quad(bud,bud+petal-side,bud+petal*1.32f+Up(.057f),bud+petal+side,i%2==0?Pool:Mist,170,true);
                }
                return;
            }
            for(int i=-1;i<=1;i++)
            {
                var p=V(.052f*i,i==0?.225f:.164f,.009f*i);
                m.Rod(p*-.56f,p,.009f,.007f,Brass,5);
                m.Rod(p,p*1.66f,.017f,.004f,Ochre,5);
                for(int j=0;j<6;j++)
                {
                    var grain=p*(1+.081f*j);
                    m.Rod(grain,grain+V(j%2==0?.032f:-.032f,.044f,.004f),.017f,.003f,j%2==0?Lamp:Ochre,5,30);
                }
            }
            m.Rim(.059f,.082f,.03f,.032f,Cord,7);
        }

        static void HandFish(Weave m,bool whale)
        {
            int body=whale?0x466074:0xcc6031,fin=whale?Enamel:Ochre;
            m.Oval(V(.107f,0,0),V(.158f,.083f,.065f),body,10,6);
            m.Oval(V(.116f,-.035f,0),V(.132f,.053f,.059f),whale?Tin:Lamp);
            for(int k=-1;k<=1;k+=2)
            {
                m.Face(Vector3.zero,V(-.113f,k*.093f,0),V(-.104f,0,0),fin,0,true);
                m.Face(V(.14f,0,k*.045f),V(.046f,-.04f,k*.106f),V(.084f,.021f,k*.049f),fin,0,true);
                m.Oval(V(.197f,.016f,.051f*k),V(.018f,.018f,.009f),Ink,6,3);
                m.Oval(V(.201f,.018f,.057f*k),Vector3.one*.008f,whale?Pool:Lamp,5,3,215);
            }
            m.Face(V(.16f,.057f,0),V(.044f,.114f,0),V(.046f,.057f,0),fin,0,true);
        }
    }
}
