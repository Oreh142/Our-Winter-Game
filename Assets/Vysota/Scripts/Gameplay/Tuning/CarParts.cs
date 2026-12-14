namespace Vysota
{
    public static class CarParts
    {
        public const int Paint=0,Roof=1,Trim=2,Neon=3,Spoiler=4,Lights=5,Rims=6,Decal=7;
        static readonly string[] TypeKeys={"Parts.Paint","Parts.Roof","Parts.BodyKit","Parts.Neon","Parts.Spoiler","Parts.Headlights","Parts.Wheels","Parts.Stripes"};
        public static string TypeName(int group) => Loc.Get(TypeKeys[group]);
        public static FittingRules Menu => GameRules.Current.Fittings;
        public static bool Valid(int id)=>(uint)id<64 && (id&7)<Menu[id>>3].Count;
        public static int Choice(uint bits,int group)
        {
            int value=(int)(bits>>(group*3))&7;
            return value<Menu[group].Count?value:0;
        }
        public static TuneRequest Command(int slot,int group,int choice) => Requests.Tune(slot,group,choice);
    }
}
