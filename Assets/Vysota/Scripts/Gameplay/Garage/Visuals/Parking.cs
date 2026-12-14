using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        // Contrasting paint is grouped per purchased bay. Unclaimed pads retain just
        // four dull tie-downs and the compressed gravel underneath.
        void BuildParking()
        {
            for(int slot=1;slot<=parkingPaint.Length;slot++)
            {
                V pad=CrewActions.Parking(slot);
                Shade(pad.x,pad.z,2.32f,3.25f,.27f);
                for(int x=-1;x<=1;x+=2)
                for(int z=-1;z<=1;z+=2)
                {
                    V anchor=pad+At(x*1.797f,.008f,z*2.439f);
                    m.Box(anchor,At(.204f,.026f,.204f),0x695849,Rough);
                    m.Box(anchor+V.up*.019f,At(.082f,.026f,.079f),0x817b69);
                }
            }
            Group("Швартовочные проушины");

            for(int slot=1;slot<=parkingPaint.Length;slot++)
            {
                V pad=CrewActions.Parking(slot);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(pad+At(s*1.797f,.009f,0),At(.079f,.015f,4.675f),Ivory,Rough,.28f);
                    m.Box(pad+At(0,.009f,s*2.439f),At(3.386f,.015f,.081f),Ivory,Rough,.28f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        V corner=pad+At(s*1.669f,.014f,k*2.319f);
                        m.Box(corner-V.right*s*.243f,At(.531f,.016f,.123f),FreightYellow,Rough,.37f);
                        m.Box(corner-V.forward*k*.213f,At(.118f,.016f,.531f),FreightYellow,Rough,.37f);
                        m.Box(pad+At(s*.762f,.008f,k*1.231f),At(.318f,.011f,.734f),0x514a3d,Rough);
                    }
                }

                // Read the first number from the farmhouse, the others from the north approach.
                V right=slot==1?V.forward:V.left;
                V forward=slot==1?V.left:V.back;
                V p=pad-forward*(slot==1?1.30f:1.99f)+V.up*.015f;
                if(slot>1) p+=right*1.061f;
                m.Box(p,At(.809f,.017f,.804f),0x39473f,Rough);
                string bits=FreightType((char)('0'+slot));
                for(int j=0;j<15;j++)
                {
                    if(bits[j]=='0') continue;
                    V q=p+right*((j%3-1)*.129f)+forward*((2-j/3)*.129f);
                    m.Box(q+V.up*.017f,At(.132f,.021f,.132f),Ivory,Grain,.63f);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    V start=p+right*s*.627f;
                    m.Triangle(start+forward*.20f,start-right*s*.165f,start-forward*.20f,
                        FreightYellow,Grain,0,.53f);
                }
                var mark=Group("Стоянка • "+slot);
                mark.gameObject.SetActive(slot==1);
                parkingPaint[slot-1]=mark;
            }
        }
    }
}
