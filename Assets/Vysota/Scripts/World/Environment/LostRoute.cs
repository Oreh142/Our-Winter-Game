using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        Transform ghost;
        // The empty morning bus skirts the northern villages, then sinks back into the sea.
        void LostRoute()
        {
            const int milk=0xe1cc9f,ruby=0xa63222,glass=0x323d48,steel=0x858782;
            m.Box(At(0,.42f,0),At(2.45f,.53f,8.69f),0x514745);
            m.Box(At(0,1.42f,0),At(2.81f,1.69f,8.94f),milk);
            m.Box(At(0,1.73f,0),At(2.84f,.46f,8.981f),ruby);
            m.Box(At(0,.91f,0),At(2.83f,.12f,9),ruby);
            m.Box(At(0,2.42f,0),At(2.65f,1.13f,8.63f),glass);
            m.Box(At(0,3.12f,0),At(2.77f,.22f,8.74f),milk);
            m.Box(At(0,3.29f,0),At(2.44f,.18f,8.51f),0xeedbb7);
            m.Box(At(0,3.41f,0),At(1.95f,.14f,8.25f),milk);
            m.Box(At(0,3.53f,.67f),At(1.34f,.14f,1.16f),steel);
            m.Box(At(0,3.54f,-2.04f),At(1.42f,.18f,1.32f),steel);
            for(int side=-1;side<=1;side+=2)
            {
                m.Box(At(0,.59f,side*4.50f),At(2.92f,.24f,.29f),steel);
                m.Box(At(0,.75f,side*4.51f),At(2.87f,.067f,.31f),White);
                m.Box(At(side*1.385f,2.25f,0),At(.13f,1.53f,8.61f),milk);
                for(int j=-3;j<=3;j++){
                    int tint=(j==2||j==0)?0x745a4b:glass;
                    V p=At(side*1.463f,2.5f,j*1.19f);
                    m.Box(p,At(.04f,.94f,1.056f),Coal);
                    m.Box(p+V.right*side*.03f,At(.02f,.79f,.92f),tint,Grain,.083f);
                    m.Box(p+At(side*.048f,.27f,0),At(.027f,.048f,1),Tin);
                    m.Box(p+V.down*.87f,At(.01f,.37f,1.2f),ruby);
                }
                foreach(int j in new[]{-1,1}){
                    V hub=At(side*1.38f,.55f,j*2.77f);
                    for(int i=0;i<14;i++){
                        float arc=PI*i/7;
                        V pos=hub+At(0,Sin(arc)*.38f,Cos(arc)*.38f);
                        m.Box(pos,At(.36f,.23f,.24f),0x23222a);
                    }
                    m.Box(hub+V.right*.13f*side,At(.16f,.57f,.57f),steel);
                    m.Box(hub+V.right*.24f*side,At(.15f,.27f,.27f),0x4b4843);
                }
                m.Beam(At(side*1.29f,2.96f,-4.25f),At(side*1.78f,2.96f,-4.76f),.062f,Coal);
                m.Box(At(side*1.78f,2.67f,-4.76f),At(.29f,.59f,.113f),steel);
                m.Box(At(side*.682f,2.57f,-4.39f),At(1.32f,.97f,.078f),0x21313a);
                m.Box(At(side*.72f,2.93f,-4.45f),At(1.15f,.074f,.045f),0x465467);
                m.Beam(At(side*.53f,2.09f,-4.47f),At(side*.91f,2.49f,-4.47f),.037f,Coal);
                m.Box(At(side*1.068f,1.33f,-4.51f),At(.44f,.41f,.116f),Coal);
                m.Box(At(side*1.068f,1.33f,-4.61f),At(.304f,.31f,.095f),Lamp,Grain,1);
                m.Box(At(side*.99f,1.12f,4.52f),At(.24f,.4f,.072f),Red,Grain,.71f);
                m.Beam(At(side*1.36f,2.98f,-4.32f),At(side*1.39f,1.84f,-4.46f),.103f,milk);
            }
            m.Box(At(0,2.54f,-4.44f),At(.064f,1.07f,.074f),milk);
            for(int j=0;j<5;j++)m.Box(At(0,.99f+j*.076f,-4.52f),At(1.29f,.042f,.056f),Coal);
            m.Box(At(0,3.202f,-4.392f),At(1.06f,.39f,.23f),Coal);
            Label(At(0,3.205f,-4.52f),"17",.30f,Lamp,1);
            m.Beam(At(0,1.815f,-4.527f),At(-.184f,1.49f,-4.527f),.079f,White);
            m.Beam(At(0,1.815f,-4.527f),At(.184f,1.49f,-4.527f),.079f,White);
            ghost=Group("Без остановок • 17");
        }
        void DriftRoute(float time)
        {
            float t=Repeat(time+64,WorldQuery.DayLength)-64;
            bool show=t>=-46&&t<=89;
            if(ghost.gameObject.activeSelf!=show)ghost.gameObject.SetActive(show);
            if(!show)return;
            float s=t-22;
            ghost.localPosition=At(17-.59f*s,8.4f+Sin(s*.23f)*.39f-.010f*s*s,44-.13f*s+Sin(s*.082f)*2.3f);
            ghost.localRotation=Quaternion.Euler(-4+Sin(s*.21f)*3,43+22*Sin(s*.06f),.9f+2.23f*Cos(s*.21f));
        }
    }
}
