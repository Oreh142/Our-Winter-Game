using UnityEngine;

namespace Vysota
{
    using static Dye;
    public sealed partial class FarmArt
    {
        static void WaterColumn(Weave m)
        {
            m.Rim(0,.94f,.342f,.342f,0x32afd1,12,135);
            m.Rim(.94f,1,.347f,.347f,Mist,12,190);
        }

        static void WaterJets(Weave m)
        {
            for(int side=-1;side<=1;side+=2)
                for(int j=1;j<=11;j++){
                    float t=j/12f;
                    var pos=V(side*(.35f+t*1.7f),(.92f+.09f*side)*(1-t)+2.52f*t*(1-t),.28f*t*t*side);
                    m.Oval(pos,V(.024f,.039f,.022f),j%3==0?Mist:Pool,4,2,152);
                }
        }

        static void AnimateTank(Puppet v,Site site)
        {
            if(v.status!=site.Tank){
                v.status=site.Tank;
                v.waterLevel.gameObject.SetActive(site.Tank>0);
                v.waterLevel.localScale=V(1,.263f*site.Tank/IrrigationTanks.TankCapacity,1);
            }
            // Cooldowns for the idle scan and priming are shorter than the spray window.
            bool active=site.Cooldown>.55f;
            if(v.spray.gameObject.activeSelf!=active)v.spray.gameObject.SetActive(active);
            if(!active)return;
            float elapsed=IrrigationTanks.SpraySeconds-site.Cooldown;
            v.head.localRotation=Quaternion.Euler(0,v.phase*8+elapsed*314,0);
            v.spray.localScale=Vector3.one*(.98f+.04f*S(elapsed*21));
        }
    }
}
