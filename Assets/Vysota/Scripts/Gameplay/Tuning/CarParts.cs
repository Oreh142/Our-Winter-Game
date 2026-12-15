namespace Vysota
{
    public static class CarParts
    {
        public const int Paint=0,Roof=1,Trim=2,Neon=3,Spoiler=4,Lights=5,Rims=6,Decal=7;
        static readonly string[] TypeKeys={"Parts.Paint","Parts.Roof","Parts.BodyKit","Parts.Neon","Parts.Spoiler","Parts.Headlights","Parts.Wheels","Parts.Stripes"};
        public static string TypeName(int group) => Loc.Get(TypeKeys[group]);
        public const int Tractor=-1;
        public static string Label(int id,bool tractor)
        {
            string key=tractor?id switch
            {
                0=>"Tuning.Factory",8=>"Tuning.Canopy",9=>"Tuning.Rack",10=>"Tuning.Open",
                17=>"Tuning.Beam",18=>"Tuning.Arc",19=>"Tuning.Grille",32=>"Tuning.Stock",
                33=>"Tuning.Double",34=>"Tuning.Chimney",35=>"Tuning.Stacks",_=>null
            }:null;
            return key!=null?Loc.Get(key):Menu[id>>3][id&7].Name;
        }
        public static int Swatch(int id,bool tractor)=>tractor&&id==0?0xd34329:Menu[id>>3][id&7].Color;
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
