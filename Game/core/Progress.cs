using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>Karakter statları.</summary>
public enum Stat { Strength, Vitality, Endurance, Mastery, Luck, Speed }
/// <summary>Ganimet ve eşya nadirliği.</summary>
public enum Rarity { Common, Rare, Epic, Legendary }

/// <summary>Bir parti üyesinin seviyesi, XP'si ve statları. Isolde doğrudan bu sınıfı kullanır, şövalye Progress ile genişletir.</summary>
public record Member
{
    public const int VictoryXp=120, PointsPerLevel=3;
    // Her stat puanının yüzde etkisi.
    public const int StrengthPercent=3, MasteryPercent=5, EndurancePercent=2;
    static readonly int[] Costs={100,150,225,325,450,600};

    [JsonRequired] public int Level {get;set;} = 1;
    [JsonRequired] public int Xp {get;set;}
    [JsonRequired] public int[] Stats {get;set;} = new int[6];
    [JsonIgnore] public int NextXp => Level<=Costs.Length ? Costs[Level-1] : Costs[^1]+(Level-Costs.Length)*150;
    [JsonIgnore] public int Points => (Level-1)*PointsPerLevel-Stats.Sum();
    /// <summary>Bir statın en çok kaç puan alabileceğini döndürür.</summary>
    public static int Cap(Stat stat) => stat switch { Stat.Endurance=>25, Stat.Luck=>40, Stat.Speed=>20, _=>int.MaxValue };

    /// <summary>Bir stat puanı harcar. Puan yoksa veya stat sınırdaysa false döner.</summary>
    public bool Spend(Stat stat)
    {
        if(Points<=0 || Stats[(int)stat]>=Cap(stat)) return false;
        Stats[(int)stat]++;
        return true;
    }


    /// <summary>Zafer XP'sini ekler ve yeterli XP birikince seviye atlatır.</summary>
    public void GainXp()
    {
        Xp+=VictoryXp;
        while(Xp>=NextXp) { Xp-=NextXp; Level++; }
    }
}

/// <summary>Oyuncunun kalıcı ilerlemesi: şövalyenin statları, altın, kılıçlar, ganimet ve Isolde. SaveGame ile JSON olarak kaydedilir.</summary>
public sealed record Progress : Member
{
    [JsonRequired] public int Gold {get;set;}
    [JsonPropertyName("Nera")] public Member Mage {get;set;}
    public bool VenomStaff {get;set;}
    /// <summary>Isolde'yi ekibe katar. Isolde ilk katıldığında şövalyenin seviyesinden başlar.</summary>
    public void Recruit()
    {
        MageJoined=true;
        Mage ??=new Member {Level=Level};
    }
    [JsonIgnore] public int MageMax => Mage==null?0:72+4*(Mage.Level-1)+8*Mage.Stats[1];
    public Member Hunter {get;set;}
    public bool HunterJoined {get;set;}
    /// <summary>Sylvaine'i ekibe katar. İlk katıldığında şövalyenin seviyesinden başlar.</summary>
    public void RecruitHunter()
    {
        HunterJoined=true;
        Hunter ??=new Member {Level=Level};
    }
    [JsonIgnore] public int HunterMax => Hunter==null?0:84+5*(Hunter.Level-1)+8*Hunter.Stats[1];
    public Member Warrior {get;set;}
    public bool WarriorJoined {get;set;}
    /// <summary>Kaelen'i ekibe katar. İlk katıldığında şövalyenin seviyesinden başlar.</summary>
    public void RecruitWarrior()
    {
        WarriorJoined=true;
        Warrior ??=new Member {Level=Level};
    }
    [JsonIgnore] public int WarriorMax => Warrior==null?0:92+5*(Warrior.Level-1)+8*Warrior.Stats[1];
    [JsonIgnore] public StaffGear StaffGear => StaffGear.Of(VenomStaff);
    [JsonIgnore] public string Staff => StaffGear.Name;
    [JsonRequired] public int[] Loot {get;set;} = new int[4];

    public bool MageJoined {get;set;}
    [JsonIgnore] public bool TowerOpen => MageJoined || Owned.Contains(Sword.Bone) || Owned.Contains(Sword.Ember);
    /// <summary>En az bir kez kazanılan karşılaşmalar. Campaign bölge kilitlerini buna göre açar.</summary>
    public Encounter[] Cleared {get;set;} = [];
    /// <summary>Karşılaşmayı kazanılmış olarak işaretler.</summary>
    public void MarkCleared(Encounter where)
    {
        if(!Cleared.Contains(where)) Cleared=Cleared.Append(where).ToArray();
    }
    public Sword Equipped {get;set;}
    public Sword[] Owned {get;set;} = { Sword.Oath };

    [JsonIgnore] public Gear Weapon => Gear.Get(Equipped);
    [JsonIgnore] public int FireBonus => Weapon.Effect.PerfectHeavyBonus;
    [JsonIgnore] public int PerfectHeavy => AttackDamage(Battle.HeavyBase,false,false)+FireBonus;
    /// <summary>Kılıcı envantere ekler. Zaten varsa false döner.</summary>
    public bool Unlock(Sword id)
    {
        if(Owned.Contains(id)) return false;
        Owned=Owned.Append(id).ToArray();
        return true;
    }

    /// <summary>Demirciden kılıç satın alır. Altın yetmezse veya kılıç zaten varsa false döner.</summary>
    public bool Buy(Sword id)
    {
        int price=Gear.Get(id).Price;
        if(price<=0 || Gold<price || !Unlock(id)) return false;
        Gold-=price;
        return true;
    }

    /// <summary>Sahip olunan bir kılıcı kuşanır.</summary>
    public bool Equip(Sword id)
    {
        if(!Owned.Contains(id)) return false;
        Equipped=id;
        return true;
    }

    [JsonIgnore] public int MaxHp => 100+8*Stats[(int)Stat.Vitality];

    /// <summary>
    /// Şövalyenin vuruş hasarını hesaplar.
    /// Decorator deseni: taban hasar sırayla karşı vuruş bonusu, stat ve silah yüzdesi, kritik çarpanı ile sarılır.
    /// Strategy deseni: karşı vuruş bonusu kılıcın WeaponEffect nesnesinden gelir.
    /// </summary>
    // Decorator zinciri: taban hasar -> (karşı vuruş bonusu) -> stat/silah yüzdesi -> (kritik)
    public int AttackDamage(int damage,bool counter,bool critical)
    {
        IDamage hit=new BaseDamage(damage);
        if(counter) hit=new FlatBonus(hit,Weapon.Effect.CounterBonus);
        hit=new PercentBonus(hit,counter ? MasteryPercent*Stats[(int)Stat.Mastery]
            : StrengthPercent*Stats[(int)Stat.Strength]+Weapon.Power);
        if(critical) hit=new CriticalHit(hit);
        return hit.Roll().Resolve(MidpointRounding.AwayFromZero);
    }

    /// <summary>Şövalyenin aldığı hasarı Dayanıklılık statıyla azaltır (Decorator: negatif PercentBonus).</summary>
    public int Incoming(int damage) =>
        new PercentBonus(new BaseDamage(damage),-EndurancePercent*Stats[(int)Stat.Endurance])
            .Roll().Resolve(MidpointRounding.AwayFromZero);

    /// <summary>Zafer ödülünü verir: bütün üyelere XP, altın ve rastgele nadirlikte bir ganimet.</summary>
    public Rarity Award(int gold)
    {
        GainXp();
        Mage?.GainXp();
        Hunter?.GainXp();
        Warrior?.GainXp();
        Gold+=gold;
        int roll=Random.Shared.Next(100);
        var item=roll<5 ? Rarity.Legendary : roll<20 ? Rarity.Epic : roll<50 ? Rarity.Rare : Rarity.Common;
        Loot[(int)item]++;
        return item;
    }
}

/// <summary>İlerlemeyi diske kaydeder ve yükler.</summary>
public static class SaveGame
{
    /// <summary>Kaydı yükler. Eski sürüm kayıtları yeni biçime taşır, bozuk veya hileli değerleri reddeder. Dosya yoksa yeni oyun başlatır.</summary>
    public static Progress Load(string path)
    {
        Progress p;
        try { p=JsonSerializer.Deserialize<Progress>(File.ReadAllText(path)); }
        catch(FileNotFoundException) { return new Progress(); }
        if(p?.Stats?.Length==5) p.Stats=p.Stats.Append(0).ToArray();
        if(p?.MageJoined==true) p.Recruit();
        if(p?.HunterJoined==true) p.RecruitHunter();
        if(p?.WarriorJoined==true) p.RecruitWarrior();
        static bool Invalid(Member m) => m.Level is <1 or >100000 || m.Xp<0 || m.Xp>=m.NextXp ||
            m.Stats?.Length!=6 || m.Stats.Where((n,i)=>n<0 || n>Math.Min(Member.Cap((Stat)i),300000)).Any() || m.Points<0;
        if(p==null || Invalid(p) || p.Gold<0 || p.Mage!=null && (!p.MageJoined || Invalid(p.Mage)) ||
           p.Hunter!=null && (!p.HunterJoined || Invalid(p.Hunter)) ||
           p.Warrior!=null && (!p.WarriorJoined || Invalid(p.Warrior)) ||
           p.Owned==null || !p.Owned.Contains(Sword.Oath) || !p.Owned.Contains(p.Equipped) ||
           p.Owned.Any(id=>!Enum.IsDefined(id)) || p.Owned.Distinct().Count()!=p.Owned.Length ||
           p.Loot?.Length!=4 || p.Loot.Any(n=>n<0) ||
           p.Cleared==null || p.Cleared.Any(id=>!Enum.IsDefined(id)) || p.Cleared.Distinct().Count()!=p.Cleared.Length)
            throw new InvalidDataException("Invalid progress");
        return p;
    }

    /// <summary>Kaydı önce geçici dosyaya yazar, sonra asıl dosyanın yerine taşır. Böylece yazarken oyun kapanırsa kayıt bozulmaz.</summary>
    public static void Store(string path,Progress p)
    {
        string temp=path+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(p));
        File.Move(temp,path,true);
    }
}
