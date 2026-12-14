using UnityEngine;

namespace Vysota
{
    using static Dye;
    public sealed partial class FarmArt
    {
        // The FBX root converts Blender's local +Z to Unity's world +Y.
        static void AnimateTank(Puppet v,Site site)
        {
            if(v.status!=site.Tank){
                v.status=site.Tank;
                v.waterLevel.gameObject.SetActive(site.Tank>0);
                v.waterLevel.localScale=V(1,1,(float)site.Tank/IrrigationTanks.TankCapacity);
            }
            // Cooldowns for the idle scan and priming are shorter than the spray window.
            bool active=site.Cooldown>.55f;
            if(v.spray.gameObject.activeSelf!=active)v.spray.gameObject.SetActive(active);
            if(!active)return;
            float elapsed=IrrigationTanks.SpraySeconds-site.Cooldown;
            v.head.localRotation=Quaternion.Euler(0,0,v.phase*8+elapsed*314);
            v.spray.localScale=Vector3.one*(.98f+.04f*S(elapsed*21));
        }
    }
}
