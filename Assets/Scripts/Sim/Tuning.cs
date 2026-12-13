using System;

namespace Vysota
{
    // One bit per purchased part and one three-bit selector per fitting.
    // IDs are saved and sent over the wire. Append options within a group,
    // never reorder the existing ones. Option zero is always free to restore.
    [Serializable]
    public sealed class CarStyle
    {
        public ulong Collection;
        public uint Installed;
        public bool Owns(int id)=>CarParts.Valid(id)&&((id&7)==0||(Collection&(1UL<<id))!=0);
        public int Current(int group)=>CarParts.Choice(Installed,group);
        public uint TryOn(int id)
        {
            if(!CarParts.Valid(id))return Installed;
            int shift=3*(id>>3);
            return Installed&~(7u<<shift)|(uint)(id&7)<<shift;
        }
    }

    public static class CarParts
    {
        public const int Paint=0,Roof=1,Trim=2,Neon=3,Spoiler=4,Lights=5,Rims=6,Decal=7;
        public readonly struct Part
        {
            public readonly string Name;
            public readonly int Price, Color;
            public Part(string name,int price=0,int color=0){Name=name;Price=price;Color=color;}
        }
        public static readonly string[] Types={"Покраска","Крыша","Обвес","Неон","Спойлер","Фары","Диски","Полосы"};
        public static readonly Part[][] Menu={
            new Part[]{new("Патина",0,0x4eaaa1),new("Рябина",45,0xc93125),new("Янтарь",45,0xf29b27),
                new("Василёк",55,0x3b69c3),new("Чёрный лак",70,0x272635),new("Пломбир",60,0xf3e8bf),
                new("Фуксия",95,0xf0549d),new("Хвоя",55,0x38865c)},
            new Part[]{new("Багажник"),new("Седан",20),new("Кабриолет",220)},
            new Part[]{new("Заводской"),new("Картон",25,0xce8d4d),new("Спорт",95,0xbec7ba),new("Полярник",135,0xe59f28)},
            new Part[]{new("Без неона"),new("Лёд",75,0x32ebff),new("Малина",80,0xff3086),new("Лайм",80,0x9fff32),
                new("Лава",90,0xff4918),new("Ультрафиолет",105,0x9d56ff),new("Золото",110,0xffcc24)},
            new Part[]{new("Без крыла"),new("Плавник",55),new("Вираж",105),new("Биплан",165)},
            new Part[]{new("Штатные",0,0xffe69b),new("Галоген",35,0xb7edff),new("Ралли",85,0xffb326),
                new("Квадро",100,0xff6375),new("Кольца",115,0x63ffdd)},
            new Part[]{new("Стальные"),new("Белая полка",45,0xffffee),new("Луч",90,0xffbc46),new("Турбина",115,0xa6d1db),
                new("Медные",120,0xf18b57)},
            new Part[]{new("Без полос"),new("Молния",25,0xffe58e),new("Такси",40,0xffb623),
                new("Скорость",65,0xf5eedc),new("Закат",90,0xfe743a)}
        };
        public static bool Valid(int id)=>(uint)id<64 && (id&7)<Menu[id>>3].Length;
        public static int Choice(uint bits,int group)
        {
            int value=(int)(bits>>(group*3))&7;
            return value<Menu[group].Length?value:0;
        }
        public static FarmCommand Command(int slot,int group,int choice)=>
            new(){Action=Verb.Tune,Target=slot,Count=(byte)(group*8+choice)};
    }

    public static partial class Farm
    {
        public static string Tune(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0)return "Дождитесь возвращения";
            if(cmd.Target<1||cmd.Target>w.Cars.Count)return "Машина не найдена";
            int id=cmd.Count,group=id>>3,choice=id&7;
            if(cmd.Action!=Verb.Tune||!CarParts.Valid(id))return "Деталь не найдена";
            var car=w.Cars[cmd.Target-1];
            var style=car.Style??new CarStyle();
            if(style.Current(group)==choice)return "Уже установлено";
            var part=CarParts.Menu[group][choice];
            int cost=style.Owns(id)?0:part.Price;
            if(cost>w.Money)return "Не хватает "+(cost-w.Money)+" руб.";
            ok=true;
            if(!act)return cost==0?"Установить":"Купить за "+cost+" руб.";
            w.Money-=cost;
            if(choice!=0)style.Collection|=1UL<<id;
            style.Installed=style.TryOn(id);
            car.Style=style;
            return "Машина №"+cmd.Target+"   •   "+part.Name;
        }
    }
}
