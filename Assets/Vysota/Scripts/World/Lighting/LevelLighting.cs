using UnityEngine;
using V = UnityEngine.Vector3;

namespace Vysota
{
    internal static class LevelLighting
    {
        public static void Update(Material material, float secs)
        {
            var light=new Daylight(secs);
            float dusk=light.Dusk,night=light.Night,morning=light.Dawn;
            V ambient=V.Lerp(V.Lerp(V.Lerp(new V(.68f,.71f,.73f), new V(.68f,.49f,.47f),dusk),
                new V(.64f,.47f,.47f),morning),new V(.18f,.235f,.37f),night);
            V sunlight=V.Lerp(V.Lerp(V.Lerp(new V(.78f,.70f,.51f),new V(1.15f,.63f,.24f),dusk),
                new V(1.29f,.78f,.34f),morning),new V(.12f,.16f,.23f),night);
            var sun=new Vector4(sunlight.x,sunlight.y,sunlight.z,night+.23f*light.Warm);
            material.SetVector("_Sun",sun);
            material.SetVector("_Ambient",ambient);
            Shader.SetGlobalVector("_VysotaSun",sun);
            Shader.SetGlobalVector("_VysotaAmbient",ambient);
        }
    }
}
