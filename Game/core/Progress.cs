using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

public enum Stat { Strength, Vitality, Endurance, Mastery, Luck, Speed }
public enum Rarity { Common, Rare, Epic, Legendary }

public record Member
{
    public const int VictoryXp=120, PointsPerLevel=3;
    static readonly int[] Costs={100,150,225,325,450,600};

    [JsonRequired] public int Level {get;set;} = 1;
    [JsonRequired] public int Xp {get;set;}
    [JsonRequired] public int[] Stats {get;set;} = new int[6];
    [JsonIgnore] public int NextXp => Level<=Costs.Length ? Costs[Level-1] : Costs[^1]+(Level-Costs.Length)*150;
    [JsonIgnore] public int Points => (Level-1)*PointsPerLevel-Stats.Sum();
    public static int Cap(Stat stat) => stat switch { Stat.Endurance=>25, Stat.Luck=>40, Stat.Speed=>20, _=>int.MaxValue };

    public bool Spend(Stat stat)
    {
        if(Points<=0 || Stats[(int)stat]>=Cap(stat)) return false;
        Stats[(int)stat]++;
        return true;
    }


    public void GainXp()
    {
        Xp+=VictoryXp;
        while(Xp>=NextXp) { Xp-=NextXp; Level++; }
    }
}

public sealed record Progress : Member
{
    [JsonRequired] public int Gold {get;set;}
    public Member Nera {get;set;}
    public bool VenomStaff {get;set;}
    public void Recruit()
    {
        MageJoined=true;
        Nera ??=new Member {Level=Level};
    }
    [JsonIgnore] public int NeraMax => Nera==null?0:72+4*(Nera.Level-1)+8*Nera.Stats[1];
    [JsonIgnore] public string Staff => VenomStaff?"Baldıran Asası":"Kırağı Asası";
    [JsonRequired] public int[] Loot {get;set;} = new int[4];

    public bool MageJoined {get;set;}
    [JsonIgnore] public bool TowerOpen => MageJoined || Owned.Contains(Sword.Bone) || Owned.Contains(Sword.Ember);
    public Sword Equipped {get;set;}
    public Sword[] Owned {get;set;} = { Sword.Oath };

    [JsonIgnore] public Gear Weapon => Gear.Get(Equipped);
    [JsonIgnore] public int FireBonus => Equipped==Sword.Ember?18:0;
    [JsonIgnore] public int PerfectHeavy => AttackDamage(Battle.HeavyBase,false,false)+FireBonus;
    public bool Unlock(Sword id)
    {
        if(Owned.Contains(id)) return false;
        Owned=Owned.Append(id).ToArray();
        return true;
    }

    public bool Buy(Sword id)
    {
        int price=Gear.Get(id).Price;
        if(price<=0 || Gold<price || !Unlock(id)) return false;
        Gold-=price;
        return true;
    }

    public bool Equip(Sword id)
    {
        if(!Owned.Contains(id)) return false;
        Equipped=id;
        return true;
    }

    [JsonIgnore] public int MaxHp => 100+8*Stats[(int)Stat.Vitality];

    public int AttackDamage(int damage,bool counter,bool critical)
    {
        int bonus = counter ? 5*Stats[(int)Stat.Mastery] : 3*Stats[(int)Stat.Strength];
        if(!counter) bonus+=Weapon.Power;
        if(counter && Equipped==Sword.Steel) damage+=6;
        return (int)Math.Round(damage*(100+bonus)*(critical?1.5:1)/100,MidpointRounding.AwayFromZero);
    }

    public int Incoming(int damage) =>
        (int)Math.Round(damage*(100-2*Stats[(int)Stat.Endurance])/100.0,MidpointRounding.AwayFromZero);

    public Rarity Award(int gold)
    {
        GainXp();
        Nera?.GainXp();
        Gold+=gold;
        int roll=Random.Shared.Next(100);
        var item=roll<5 ? Rarity.Legendary : roll<20 ? Rarity.Epic : roll<50 ? Rarity.Rare : Rarity.Common;
        Loot[(int)item]++;
        return item;
    }
}

public static class SaveGame
{
    public static Progress Load(string path)
    {
        Progress p;
        try { p=JsonSerializer.Deserialize<Progress>(File.ReadAllText(path)); }
        catch(FileNotFoundException) { return new Progress(); }
        if(p?.Stats?.Length==5) p.Stats=p.Stats.Append(0).ToArray();
        if(p?.MageJoined==true) p.Recruit();
        static bool Invalid(Member m) => m.Level is <1 or >100000 || m.Xp<0 || m.Xp>=m.NextXp ||
            m.Stats?.Length!=6 || m.Stats.Where((n,i)=>n<0 || n>Math.Min(Member.Cap((Stat)i),300000)).Any() || m.Points<0;
        if(p==null || Invalid(p) || p.Gold<0 || p.Nera!=null && (!p.MageJoined || Invalid(p.Nera)) ||
           p.Owned==null || !p.Owned.Contains(Sword.Oath) || !p.Owned.Contains(p.Equipped) ||
           p.Owned.Any(id=>!Enum.IsDefined(id)) || p.Owned.Distinct().Count()!=p.Owned.Length ||
           p.Loot?.Length!=4 || p.Loot.Any(n=>n<0))
            throw new InvalidDataException("Invalid progress");
        return p;
    }

    public static void Store(string path,Progress p)
    {
        string temp=path+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(p));
        File.Move(temp,path,true);
    }
}
