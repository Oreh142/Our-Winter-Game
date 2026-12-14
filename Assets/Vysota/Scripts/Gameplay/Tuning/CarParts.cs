namespace Vysota
{
    public static class CarParts
    {
        public const int Paint=0,Roof=1,Trim=2,Neon=3,Spoiler=4,Lights=5,Rims=6,Decal=7;
        public static readonly string[] Types={"Покраска","Крыша","Обвес","Неон","Спойлер","Фары","Диски","Полосы"};
        public static FittingRules Menu => GameRules.Current.Fittings;
        public static bool Valid(int id)=>(uint)id<64 && (id&7)<Menu[id>>3].Count;
        public static int Choice(uint bits,int group)
        {
            int value=(int)(bits>>(group*3))&7;
            return value<Menu[group].Count?value:0;
        }
        public static FarmCommand Command(int slot,int group,int choice)=>
            new(){Action=Verb.Tune,Target=slot,Count=(byte)(group*8+choice)};
    }
}
