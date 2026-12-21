/// <summary>Oyundaki kılıçlar. Sıra, Gear tablosundaki sırayla aynıdır.</summary>
public enum Sword { Oath, Steel, Moon, Bone, Ember }

// Effect: kılıcın pasif davranışı (Strategy). Passive: oyuncuya gösterilen açıklama.
public sealed record Gear(string Name, Rarity Rarity, int Price, int Power, string Heavy, string Chain,
    int Beats, float Pace, string Passive, WeaponEffect Effect)
{
    static readonly Gear[] All={
        new("Yemin", Rarity.Common, 0, 0, "Ağır Kesik","Üçlü Seri",3,.56f,"Başlangıç kılıcı", WeaponEffect.None),
        new("Nöbetçi", Rarity.Rare, 55, 8, "Siper Yaran","İkili Kesik",2,.64f,"Karşı +6   /   Seriyle kanama", new SentinelEffect()),
        new("Ay Çeliği", Rarity.Epic, 145, 16, "Hilal","Ay Dansı",4,.46f,"Seriyi tamamlayınca +20 öfke", new MoonEffect()),
        new("Kemik Dişi", Rarity.Rare, 0, 10, "İlik Sökümü","Kemik Serisi",3,.49f,"Parry +4 can   /   Seriyle kanama", new BoneEffect()),
        new("Kor Yarası", Rarity.Legendary, 0, 32, "Kor Darbesi","Köz Yağmuru",4,.51f,"Kusursuz +18   /   2 tur yanma", new EmberEffect())
    };
    /// <summary>Kılıcın verilerini tablodan döndürür.</summary>
    public static Gear Get(Sword id) => All[(int)id];
}

/// <summary>Isolde'nin asaları. Asa, Isolde'nin ağır mührünün adını ve kusursuz mühürdeki etkisini belirler.</summary>
public sealed record StaffGear(string Name, string Heavy, string Passive, bool Venom)
{
    public static readonly StaffGear[] All =
    {
        new("Kırağı Asası", "Buz Mührü", "Kusursuz mühür   /   Donma", false),
        new("Baldıran Asası", "Zehir Mührü", "Kusursuz mühür   /   3 tur zehir", true)
    };

    /// <summary>Kayıttaki VenomStaff değerine karşılık gelen asayı döndürür.</summary>
    public static StaffGear Of(bool venom) => All[venom ? 1 : 0];
}
