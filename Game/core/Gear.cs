public enum Sword { Oath, Steel, Moon, Bone, Ember }

public sealed record Gear(string Name, Rarity Rarity, int Price, int Power, string Heavy, string Chain,
    int Beats, float Pace, string Passive)
{
    static readonly Gear[] All={
        new("Yemin", Rarity.Common, 0, 0, "Ağır Kesik","Üçlü Seri",3,.56f,"Başlangıç kılıcı"),
        new("Nöbetçi", Rarity.Rare, 55, 8, "Siper Yaran","İkili Kesik",2,.64f,"Karşı vuruşta +6 hasar"),
        new("Ay Çeliği", Rarity.Epic, 145, 16, "Hilal","Ay Dansı",4,.46f,"Seriyi tamamlayınca +20 öfke"),
        new("Kemik Dişi", Rarity.Rare, 0, 10, "İlik Sökümü","Kemik Serisi",3,.49f,"Parry ile 4 can yenile"),
        new("Kor Yarası", Rarity.Legendary, 0, 32, "Kor Darbesi","Köz Yağmuru",4,.51f,"Kusursuz ağır vuruşta +18 ateş")
    };
    public static Gear Get(Sword id) => All[(int)id];
}
