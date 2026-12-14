using UnityEngine;

namespace Vysota
{
    internal static class Dye
    {
        public const int Ink=0x191e28, Tar=0x342634, Cord=0x563636, Rust=0xa64629,
            Vermilion=0xff482c, Ember=0xff8732, Lamp=0xffdd85, Wax=0xfff6cf,
            Brass=0xca8b43, Ochre=0xf2b237, Sand=0xd3b989, Wood=0x935837,
            Leaf=0x5a8039, Lime=0xb6cc50, Pine=0x32472d, Root=0xcd1946,
            Plum=0x632b4c, Slate=0x495262, Iron=0x7e8b8c, Tin=0xb8c7ba,
            Enamel=0x348780, Sea=0x214952, Pool=0x78e9d9, Mist=0xc6ffed;

        public static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        public static Vector3 Up(float y) => new Vector3(0,y,0);
        public static Vector3 Turn(float angle, float r=1, float y=0) =>
            V(r*Mathf.Cos(angle),y,r*Mathf.Sin(angle));
    }
}
