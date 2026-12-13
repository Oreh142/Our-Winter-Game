using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class SkyMotor
    {
        Mesh glowMesh;
        Material glowMaterial;

        static int Blend(int a,int b,float mix)
        {
            int Channel(int shift)=>RoundToInt(Lerp((a>>shift)&255,(b>>shift)&255,mix));
            return (Channel(16)<<16)|(Channel(8)<<8)|Channel(0);
        }

        void CustomBody()
        {
            if(trim==1) Cartons();
            if(trim==2) Sport();
            if(trim==3) SnowCage();
            if(spoiler>0) Wing();
            if(neon>0) Tubes();
            if(decal>0) Graphics();
        }

        void SoftTop()
        {
            // Folded canvas and its three bows occupy the rear shelf.
            for(int i=0;i<3;i++)
            {
                V p=At(0,.946f+.043f*i,-1.112f+.047f*i);
                m.Box(p,At(1.426f-.027f*i,.064f,.266f),i==1?Steel:Rubber,Rough);
                m.Beam(p+At(-.703f,.014f,-.126f),p+At(.703f,.014f,-.126f),.021f,Chrome);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*.421f;
                m.Box(At(x,1.076f,-1.068f),At(.054f,.028f,.273f),Old);
                m.Box(At(x,1.094f,-1.064f),At(.078f,.017f,.067f),Bone);
                m.Beam(At(.668f*s,.954f,-1.081f),At(.694f*s,.894f,-.354f),.071f,Steel);
            }
        }

        void Wing()
        {
            if(spoiler==1)
            {
                m.Block(At(0,.978f,-1.892f),V.right*.818f,At(0,.054f,.024f),At(0,-.043f,.128f),Body);
                m.Box(At(0,1.047f,-2.009f),At(1.636f,.047f,.047f),Rubber);
                m.Box(At(0,.982f,-2.039f),At(.738f,.046f,.022f),Red,Grain,.87f);
                return;
            }
            bool tall=spoiler==3;
            float y=tall?1.618f:1.356f;
            for(int s=-1;s<=1;s+=2)
            {
                V p=At(.536f*s,.948f,-1.689f);
                m.Box(p,At(.178f,.087f,.294f),Black);
                m.Beam(p+V.forward*.096f,At(p.x,y,-1.996f),.066f,Steel);
                m.Beam(p-V.forward*.106f,At(p.x,y,-1.926f),.043f,Chrome);
                m.Box(At(.962f*s,y-.046f,-1.937f),At(.052f,tall?.411f:.194f,.381f),Body);
                m.Box(At(.994f*s,y,-1.895f),At(.018f,.067f,.246f),Bone);
            }
            int levels=tall?2:1;
            for(int j=0;j<levels;j++)
            {
                V p=At(0,y-j*.219f,-1.956f);
                m.Block(p,V.right*.958f,At(0,.042f,.014f),At(0,-.041f,.149f),Black);
                m.Box(p+At(0,.045f,-.147f),At(1.909f,.043f,.021f),j==0?BodyLight:Bone);
                m.Box(p+At(0,.052f,-.162f),At(.74f,.028f,.018f),neon!=0?Cool:Red,Grain,1);
            }
        }

        void Headlamps(int s)
        {
            int color=CarParts.Menu[CarParts.Lights][lights].Color;
            V f=V.forward;
            if(lights==3)
            {
                V box=At(.568f*s,.652f,2.085f);
                m.Box(box,At(.382f,.214f,.056f),Chrome);
                m.Box(box+f*.036f,At(.351f,.187f,.031f),Rubber);
                for(int i=0;i<4;i++)
                    m.Box(box+At((i-1.5f)*.078f,0,.057f),At(.058f,.139f,.028f),color,Grain,1);
                m.Box(box+At(0,.093f,.06f),At(.356f,.022f,.024f),Glow,Grain,1);
                return;
            }
            for(int j=0;j<2;j++)
            {
                V p=At((.478f+j*.186f)*s,.659f,2.075f);
                kit.Round(p,p+f*.062f,.107f,.094f,lights==1?Chrome:Steel,12);
                kit.Round(p+f*.063f,p+f*.083f,.085f,.084f,color,12,1);
                if(lights==4)
                {
                    kit.Round(p+f*.083f,p+f*.09f,.062f,.061f,Black,12);
                    kit.Round(p+f*.09f,p+f*.099f,.027f,.03f,Bone,8,.9f);
                }
                else m.Box(p+f*.086f,At(.032f,.103f,.013f),Bone,Grain,1);
            }
            if(lights!=2)return;
            // Two caged fog lamps sit proud of the grille.
            var pod=At(.237f*s,.62f,2.205f);
            m.Beam(pod,pod-At(0,.238f,.121f),.047f,Black);
            kit.Round(pod-f*.086f,pod,.119f,.145f,Black,12);
            kit.Round(pod,pod+f*.026f,.139f,.134f,Chrome,12);
            kit.Round(pod+f*.027f,pod+f*.047f,.119f,.109f,color,12,1);
            for(int k=-1;k<=1;k++)
                m.Box(pod+At(k*.06f,0,.054f),At(.011f,.229f,.013f),Black);
        }

        void DressWheel(V axis)
        {
            int color=CarParts.Menu[CarParts.Rims][rims].Color;
            if(rims==1)
            {
                kit.Round(axis*.112f,axis*.119f,.272f,.269f,Bone,16,.18f);
                kit.Round(axis*.12f,axis*.124f,.219f,.215f,Black,16);
                kit.Round(axis*.125f,axis*.147f,.185f,.177f,Chrome,16);
                kit.Round(axis*.148f,axis*.196f,.138f,.094f,Body,12);
                kit.Round(axis*.196f,axis*.202f,.069f,.054f,Chrome,10);
                return;
            }
            kit.Round(axis*.113f,axis*.138f,.247f,.232f,color,16,.24f);
            kit.Round(axis*.138f,axis*.142f,.213f,.21f,Black,16);
            int n=rims==2?5:rims==3?11:8;
            for(int i=0;i<n;i++)
            {
                float angle=2*PI*i/n;
                V r=At(0,Sin(angle),Cos(angle));
                V tangent=V.Cross(axis,r);
                V tip=axis*.157f+r*.205f;
                V root=axis*.189f+r*.052f;
                if(rims==3) root+=tangent*.058f;
                m.Beam(root,tip,rims==2?.054f:.029f,color);
                if(rims==4)m.Beam(root,tip+tangent*.057f,.018f,color);
                if(rims!=3)kit.Round(tip,tip+axis*.017f,.017f,.014f,Bone,6);
            }
            kit.Round(axis*.144f,axis*.21f,.091f,.06f,color,10);
            kit.Round(axis*.211f,axis*.221f,.045f,.04f,BodyShade,9);
        }

        void Tubes()
        {
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(At(.839f*s,.278f,-.01f),At(.053f,.05f,1.603f),Cool,Grain,1);
                m.Box(At(.851f*s,.762f,0),At(.018f,.019f,3.959f),Cool,Grain,1);
                m.Box(At(0,.291f,s*2.071f),At(1.577f,.059f,.048f),Cool,Grain,1);
                for(int q=-1;q<=1;q+=2)
                {
                    var hub=Hub((s>0?1:0)+(q>0?2:0));
                    for(int j=0;j<16;j++)
                        m.Beam(hub+Circle(j*PI/8)*.384f+V.up*.048f,
                            hub+Circle((j+1)*PI/8)*.384f+V.up*.048f,.029f,Cool);
                }
            }
        }

        // Two feathered ellipses of light under the rocker panels. Vertex alpha
        // gives a wide, smooth falloff even without bloom on the PS1 camera.
        void NeonPool()
        {
            const int n=20;
            var points=new V[2*(n+1)];
            var tint=new Color32[points.Length];
            var indices=new int[6*n];
            for(int row=0;row<2;row++)
            {
                int first=row*(n+1);
                var center=At(row==0?-.606f:.606f,.058f,0);
                points[first]=center;
                tint[first]=new Color32((byte)(Cool>>16),(byte)(Cool>>8),(byte)Cool,203);
                for(int i=0;i<n;i++)
                {
                    points[first+1+i]=center+V.Scale(Circle(i*2*PI/n),At(1.31f,1,2.88f));
                    tint[first+1+i]=new Color32((byte)(Cool>>16),(byte)(Cool>>8),(byte)Cool,0);
                    int k=(i+n*row)*3;
                    indices[k]=first;
                    indices[k+1]=first+1+i;
                    indices[k+2]=first+1+(i+1)%n;
                }
            }
            glowMesh=new Mesh{name="Свет под порогами",vertices=points,colors32=tint,triangles=indices};
            glowMesh.UploadMeshData(true);
            glowMaterial=new Material(Resources.Load<Shader>("Filament")){name="Подсветка кузова"};
            groundGlow=kit.Part("Подсветка",Root,V.zero,glowMesh,glowMaterial);
        }
        Transform groundGlow;

        void Cartons()
        {
            const int kraft=0xce955a, edge=0x855131, tape=0xeba863, fold=0xa46839, label=0xf0deb3;
            for(int s=-1;s<=1;s+=2)
            {
                // Overlapping corrugated door skins, folded tabs and strips of tape.
                m.Box(At(.842f*s,.508f,0),At(.043f,.444f,1.46f),kraft,Rough);
                m.Box(At(.863f*s,.508f,.056f),At(.012f,.437f,.026f),edge);
                m.Box(At(.854f*s,.272f,0),At(.049f,.089f,1.519f),fold,Timber);
                for(int j=0;j<14;j++)
                    m.Box(At(.884f*s,.252f,j*.104f-.672f),At(.009f,.026f,.014f),edge);
                for(int j=-1;j<=1;j+=2)
                {
                    m.Box(At(.871f*s,.505f,.596f*j),At(.012f,.432f,.081f),tape);
                    m.Box(At(.853f*s,.585f,1.835f*j),At(.067f,.47f,.313f),kraft,Rough);
                    m.Box(At(.879f*s,.609f,1.843f*j),At(.025f,.085f,.33f),fold);
                }
                V p=At(.872f*s,.448f,-.304f);
                m.Box(p,At(.018f,.192f,.288f),label);
                for(int j=0;j<7;j++)
                    m.Box(p+At(s*.013f,0,j*.028f-.084f),At(.013f,.107f,j%3==1?.023f:.011f),Black);
                for(int j=0;j<2;j++)
                {
                    var a=At(.881f*s,.52f,.227f+j*.146f);
                    m.Box(a,At(.013f,.164f,.023f),edge);
                    m.Triangle(a+V.up*.115f,a+At(0,.04f,.05f),a+At(0,.04f,-.05f),edge);
                }
                m.Box(At(s*.337f,.928f,1.531f),At(.652f,.037f,.833f),kraft,Rough);
                m.Box(At(s*.334f,.927f,-1.675f),At(.664f,.029f,.572f),kraft,Rough);
                m.Box(At(.754f*s,.378f,2.163f),At(.278f,.217f,.133f),fold);
                m.Box(At(.745f*s,.378f,2.236f),At(.054f,.216f,.018f),tape);
            }
            m.Box(At(0,.95f,1.546f),At(.103f,.013f,.91f),tape);
            m.Box(At(0,.948f,-1.671f),At(.101f,.013f,.61f),tape);
            m.Box(At(0,.431f,2.131f),At(1.524f,.144f,.074f),kraft,Rough);
            m.Box(At(0,.332f,-2.129f),At(1.466f,.077f,.111f),kraft,Rough);
            if(roof!=0)return;
            V center=At(-.19f,1.945f,-.237f);
            m.Box(center,At(.793f,.511f,.681f),kraft,Rough);
            m.Box(center+V.up*.267f,At(.83f,.051f,.696f),tape);
            for(int s=-1;s<=1;s+=2)
                m.Box(center+V.right*(s*.206f),At(.079f,.612f,.713f),fold);
            m.Box(center+At(0,.04f,-.344f),At(.296f,.145f,.018f),label);
        }

        void Sport()
        {
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(At(.861f*s,.284f,0),At(.156f,.147f,1.52f),BodyShade);
                m.Box(At(.92f*s,.206f,0),At(.119f,.041f,1.566f),Black);
                m.Box(At(.895f*s,.35f,0),At(.108f,.046f,1.503f),BodyLight);
                m.Box(At(0,.247f,2.111f*s),At(1.849f,.072f,.231f),Black);
                m.Box(At(0,.282f,2.207f*s),At(1.817f,.037f,.044f),Body);
                m.Box(At(s*.628f,.31f,2.124f),At(.295f,.13f,.118f),Body);
                for(int k=0;k<4;k++)
                    m.Box(At((.084f+.172f*k)*s,.234f,-2.138f),At(.031f,.123f,.259f),Steel);
            }
        }

        void SnowCage()
        {
            for(int s=-1;s<=1;s+=2)
            {
                V a=At(.395f*s,.302f,2.223f);
                m.Beam(a,a+At(0,.61f,-.092f),.067f,Steel);
                m.Beam(a+At(0,.314f,-.052f),a+At(.477f*s,.425f,-.094f),.058f,Chrome);
                m.Beam(At(.859f*s,.213f,-.78f),At(.859f*s,.213f,.769f),.078f,Orange);
                m.Box(At(.893f*s,.4f,-.541f),At(.089f,.286f,.397f),Old,Rough);
                m.Box(At(.936f*s,.483f,-.543f),At(.033f,.036f,.421f),Steel);
                m.Box(At(.93f*s,.331f,-.543f),At(.033f,.036f,.421f),Steel);
                m.Beam(At(.733f*s,.919f,-1.394f),At(.791f*s,1.849f,-1.39f),.046f,Steel);
                m.Box(At(.791f*s,1.819f,-1.39f),At(.079f,.167f,.081f),Orange,Grain,1);
            }
            for(int j=0;j<3;j++)
                m.Beam(At(-.431f,.421f+j*.221f,2.219f-j*.032f),At(.431f,.421f+j*.221f,2.219f-j*.032f),.055f,Steel);
        }

        void Graphics()
        {
            int ink=CarParts.Menu[CarParts.Decal][decal].Color;
            float x=trim==1?.893f:.848f;
            for(int s=-1;s<=1;s+=2)
            {
                if(decal==1)
                {
                    V point=At(x*s,.65f,-1.817f),knee=At(x*s,.438f,.21f);
                    m.Triangle(point,knee,At(x*s,.626f,.398f),ink);
                    m.Triangle(At(x*s,.502f,-.204f),At(x*s,.664f,1.871f),At(x*s,.402f,-.149f),ink);
                }
                else if(decal==2)
                {
                    m.Box(At(x*s,.616f,0),At(.011f,.187f,3.86f),ink);
                    for(int j=0;j<40;j++)
                        m.Box(At((x+.009f)*s,.57f+j%2*.091f,(j-19.5f)*.096f),At(.009f,.091f,.096f),Black);
                }
                else if(decal==3)
                {
                    float h=trim==1?.962f:.931f;
                    m.Box(At(.142f*s,h,1.523f),At(.19f,.009f,.927f),ink);
                    m.Box(At(.142f*s,h,-1.669f),At(.19f,.009f,.617f),ink);
                    if(roof==1)m.Box(At(.142f*s,1.507f,-.145f),At(.19f,.014f,1.372f),ink);
                    m.Box(At(x*s,.482f,0),At(.011f,.078f,3.789f),ink);
                }
                else
                {
                    for(int j=0;j<4;j++)
                    {
                        var start=At(x*s,.421f+j*.072f,-1.967f);
                        int c=Blend(ink,0xffdf45,j*.303f);
                        m.Beam(start,start+V.forward*(2.69f-j*.174f),.058f,c);
                        m.Beam(start+V.forward*(2.69f-j*.174f),At(x*s,.728f,1.304f-j*.174f),.057f,c);
                    }
                }
            }
        }
    }
}
