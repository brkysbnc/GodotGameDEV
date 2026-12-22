using System;
using System.Collections.Generic;

/// <summary>
/// Savaştaki bir parti üyesi: kim olduğu, kalıcı statları, savaş içi canı ve öfkesi.
/// Hamlelerinin nasıl çalıştığını bilmez, bunu taşıdığı MoveKit stratejisine bırakır.
/// </summary>
public sealed class Ally(Fighter id, Progress hero, Member stats, MoveKit kit)
{
    public readonly Fighter Id = id;
    /// <summary>Oyuncunun bütün ilerlemesi (kılıç, asa gibi ortak bilgiler için).</summary>
    public readonly Progress Hero = hero;
    /// <summary>Bu üyenin kendi seviyesi ve statları. Şövalye için Hero'nun kendisidir.</summary>
    public readonly Member Stats = stats;
    public readonly MoveKit Kit = kit;
    public int Hp, Rage;
    public int MaxHp => Kit.MaxHp(this);
    public int Stat(Stat stat) => Stats.Stats[(int)stat];
}

/// <summary>
/// STRATEGY: Bir parti üyesinin hamle seti. Ağır vuruşun zamanlaması ve hasarı, serinin ritmi,
/// seri bitince ne olduğu, öfke saldırısı, vuruş etkileri ve hasar formülü burada durur.
/// Battle hangi karakterin oynadığını sormaz, sırası gelen üyenin kitini çağırır.
/// Yeni bir karakter = yeni bir MoveKit alt sınıfı. Battle ve durum sınıfları değişmez (OCP).
/// </summary>
public abstract class MoveKit
{
    /// <summary>Stat puanı verilmeden önceki hız. İnisiyatif sırası bununla belirlenir.</summary>
    public abstract int BaseSpeed { get; }
    public abstract int MaxHp(Ally self);
    public abstract int Beats(Ally self);
    public abstract float Pace(Ally self);
    /// <summary>Ağır vuruşta tuşun bırakılması gereken an (saniye).</summary>
    public abstract float HeavyTiming { get; }
    /// <summary>Ağır vuruşun taban hasarı: kusursuz, iyi veya zayıf bırakış.</summary>
    public abstract int HeavyDamage(bool perfect, bool good);
    /// <summary>Kusursuz ağır vuruşa eklenen sabit hasar (ör. Kor Yarası ateşi).</summary>
    public virtual int PerfectHeavyBonus(Ally self) => 0;
    /// <summary>Serideki tek bir isabetli basışın hasarı.</summary>
    public abstract int ChainBeat(Ally self, bool perfect);
    public abstract string ChainLabel(Ally self);
    /// <summary>Tamamlanan seri bütün düşmanlara alan hasarı verir mi?</summary>
    public virtual bool ChainIsArea => false;
    /// <summary>Seri tamamlanınca çalışır (öfke kazanmak, iyileştirmek gibi).</summary>
    public virtual void OnChainComplete(Battle b, Ally self) {}
    public abstract int FuryDamage { get; }
    public abstract string FuryLabel { get; }
    /// <summary>Başarılı parry sonrası kazanılan can.</summary>
    public virtual int ParryHeal(Ally self) => 0;
    /// <summary>Verilecek hasarı hesaplar (Decorator zinciri kitin içinde kurulur).</summary>
    public abstract int Outgoing(Ally self, int amount, bool counter, bool critical);
    /// <summary>Alınacak hasarı Dayanıklılık statıyla azaltır.</summary>
    public virtual int Incoming(Ally self, int amount) =>
        new PercentBonus(new BaseDamage(amount), -Member.EndurancePercent * self.Stat(global::Stat.Endurance))
            .Roll().Resolve(MidpointRounding.ToEven);
    /// <summary>Vuruş bir düşmana isabet edince ek etkileri uygular (kanama, donma, sersemleme...).</summary>
    public virtual void OnHit(Battle b, Ally self, Opponent enemy, Move move, bool perfect, bool fullChain) {}

    /// <summary>
    /// Kılıcı olmayan üyelerin ortak hasar formülü: seviye bonusu + stat yüzdesi + kritik.
    /// Decorator deseni: taban hasar FlatBonus, PercentBonus ve CriticalHit ile sarılır. Isolde ve Sylvaine bunu paylaşır (DRY).
    /// </summary>
    protected static int LevelledDamage(Ally self, int amount, bool counter, bool critical)
    {
        IDamage hit = new FlatBonus(new BaseDamage(amount), self.Stats.Level * Battle.MageLevelBonus);
        hit = new PercentBonus(hit, counter ? Member.MasteryPercent * self.Stat(global::Stat.Mastery)
            : Member.StrengthPercent * self.Stat(global::Stat.Strength));
        if (critical) hit = new CriticalHit(hit);
        return hit.Roll().Resolve(MidpointRounding.ToEven);
    }
}

/// <summary>Kara Şövalye. Hamleleri ve pasifi kuşandığı kılıçtan (Gear ve WeaponEffect) gelir.</summary>
public sealed class KnightKit : MoveKit
{
    const int PerfectChain = 45, GoodChain = 30;
    public override int BaseSpeed => 14;
    public override int MaxHp(Ally self) => self.Hero.MaxHp;
    public override int Beats(Ally self) => self.Hero.Weapon.Beats;
    public override float Pace(Ally self) => self.Hero.Weapon.Pace;
    public override float HeavyTiming => Battle.HeavyTarget;
    public override int HeavyDamage(bool perfect, bool good) => perfect ? Battle.HeavyBase : good ? 24 : 10;
    public override int PerfectHeavyBonus(Ally self) => self.Hero.FireBonus;
    public override int ChainBeat(Ally self, bool perfect) => (perfect ? PerfectChain : GoodChain) / Beats(self);
    public override string ChainLabel(Ally self) => self.Hero.Weapon.Chain;
    public override void OnChainComplete(Battle b, Ally self) =>
        self.Rage = Math.Min(Battle.MaxRage, self.Rage + self.Hero.Weapon.Effect.ChainRage);
    public override int FuryDamage => 55;
    public override string FuryLabel => "KÜL FIRTINASI";
    public override int ParryHeal(Ally self) => self.Hero.Weapon.Effect.ParryHeal;
    public override int Outgoing(Ally self, int amount, bool counter, bool critical) =>
        self.Hero.AttackDamage(amount, counter, critical);
    public override int Incoming(Ally self, int amount) => self.Hero.Incoming(amount);
    public override void OnHit(Battle b, Ally self, Opponent enemy, Move move, bool perfect, bool fullChain) =>
        self.Hero.Weapon.Effect.OnHit(enemy, move, perfect, fullChain);
}

/// <summary>Isolde. Mühürler asaya göre donma veya zehir verir, seri alan hasarı yapıp en zayıf üyeyi iyileştirir.</summary>
public sealed class MageKit : MoveKit
{
    const int HealCap = 18, PoisonTurns = 3;
    public override int BaseSpeed => 12;
    public override int MaxHp(Ally self) => self.Hero.MageMax;
    public override int Beats(Ally self) => 2;
    public override float Pace(Ally self) => .62f;
    public override float HeavyTiming => 1.18f;
    public override int HeavyDamage(bool perfect, bool good) => perfect ? 54 : good ? 33 : 10;
    public override int ChainBeat(Ally self, bool perfect) => perfect ? 15 : 10;
    public override string ChainLabel(Ally self) => "AY ŞİFASI";
    public override bool ChainIsArea => true;
    public override void OnChainComplete(Battle b, Ally self) => b.HealWeakest(HealCap);
    public override int FuryDamage => 86;
    public override string FuryLabel => "GECE YARIĞI";

    public override int Outgoing(Ally self, int amount, bool counter, bool critical) =>
        LevelledDamage(self, amount, counter, critical);

    public override void OnHit(Battle b, Ally self, Opponent enemy, Move move, bool perfect, bool fullChain)
    {
        if (move == Move.Fury) enemy.Stunned = true;
        if (move != Move.Heavy || !perfect) return;
        if (self.Hero.VenomStaff) enemy.Poison = PoisonTurns;
        else
        {
            enemy.Frozen = true;
            b.Delay(enemy);
        }
    }
}

/// <summary>
/// Sylvaine, avcı. En hızlı üye. Okları düşmanı izler: izli düşman sonraki darbelerden %25 fazla hasar alır.
/// Ok Yağmuru bütün düşmanlara iner, Avcı Kapanı hepsini izler.
/// </summary>
public sealed class HunterKit : MoveKit
{
    public const int MarkOnPerfect = 2, MarkOnFury = 2;
    public override int BaseSpeed => 16;
    public override int MaxHp(Ally self) => self.Hero.HunterMax;
    public override int Beats(Ally self) => 3;
    public override float Pace(Ally self) => .5f;
    public override float HeavyTiming => .9f;
    public override int HeavyDamage(bool perfect, bool good) => perfect ? 44 : good ? 28 : 10;
    public override int ChainBeat(Ally self, bool perfect) => perfect ? 12 : 8;
    public override string ChainLabel(Ally self) => "OK YAĞMURU";
    public override bool ChainIsArea => true;
    public override int FuryDamage => 64;
    public override string FuryLabel => "AVCI KAPANI";
    public override int Outgoing(Ally self, int amount, bool counter, bool critical) =>
        LevelledDamage(self, amount, counter, critical);

    public override void OnHit(Battle b, Ally self, Opponent enemy, Move move, bool perfect, bool fullChain)
    {
        if (move == Move.Fury) enemy.Marked = Math.Max(enemy.Marked, MarkOnFury);
        else if (move == Move.Heavy && perfect) enemy.Marked = Math.Max(enemy.Marked, MarkOnPerfect);
    }
}

/// <summary>
/// Kaelen, Kral'ın sürgün edilmiş muhafız komutanı. Ekibin en hızlısı ve karşı vuruş ustası:
/// parry sonrası karşı vuruşu %50 daha sert iner. Seri bitince öfke kazanır, Rüzgâr Kesiği bütün düşmanlara vurur.
/// </summary>
public sealed class WarriorKit : MoveKit
{
    public const int CounterPercent = 50, ChainRage = 20;
    public override int BaseSpeed => 18;
    public override int MaxHp(Ally self) => self.Hero.WarriorMax;
    public override int Beats(Ally self) => 3;
    public override float Pace(Ally self) => .45f;
    public override float HeavyTiming => .8f;
    public override int HeavyDamage(bool perfect, bool good) => perfect ? 42 : good ? 27 : 10;
    public override int ChainBeat(Ally self, bool perfect) => perfect ? 15 : 10;
    public override string ChainLabel(Ally self) => "ÜÇLÜ KESİK";
    public override void OnChainComplete(Battle b, Ally self) => self.Rage = Math.Min(Battle.MaxRage, self.Rage + ChainRage);
    public override int FuryDamage => 70;
    public override string FuryLabel => "RÜZGÂR KESİĞİ";

    /// <summary>Decorator: ortak zincire karşı vuruşta ek bir PercentBonus halkası eklenir.</summary>
    public override int Outgoing(Ally self, int amount, bool counter, bool critical)
    {
        IDamage hit = new FlatBonus(new BaseDamage(amount), self.Stats.Level * Battle.MageLevelBonus);
        hit = new PercentBonus(hit, counter ? Member.MasteryPercent * self.Stat(global::Stat.Mastery)
            : Member.StrengthPercent * self.Stat(global::Stat.Strength));
        if (counter) hit = new PercentBonus(hit, CounterPercent);
        if (critical) hit = new CriticalHit(hit);
        return hit.Roll().Resolve(MidpointRounding.ToEven);
    }
}

/// <summary>
/// FACTORY: Oyuncunun ilerlemesine göre savaşa girecek parti üyelerini kitleriyle birlikte üretir.
/// Battle hangi karakterin hangi kitle geldiğini bilmez. Yeni üye eklemek sadece bu sınıfı değiştirir.
/// </summary>
public static class PartyFactory
{
    static readonly MoveKit Knight = new KnightKit(), Mage = new MageKit(), Hunter = new HunterKit(), Warrior = new WarriorKit();

    /// <summary>Karakterin hamle setini döndürür (karakter ekranı hız ve can önizlemesi için).</summary>
    public static MoveKit KitOf(Fighter id) => id switch { Fighter.Mage => Mage, Fighter.Hunter => Hunter, Fighter.Warrior => Warrior, _ => Knight };

    /// <summary>Parti üyelerini sıra slotu düzeninde (0 şövalye, sonra katılanlar) ve tam canla üretir.</summary>
    public static Ally[] Create(Progress hero)
    {
        var party = new List<Ally> { new(Fighter.Knight, hero, hero, Knight) };
        if (hero.MageJoined) party.Add(new(Fighter.Mage, hero, hero.Mage, Mage));
        if (hero.HunterJoined) party.Add(new(Fighter.Hunter, hero, hero.Hunter, Hunter));
        if (hero.WarriorJoined) party.Add(new(Fighter.Warrior, hero, hero.Warrior, Warrior));
        foreach (var ally in party) ally.Hp = ally.MaxHp;
        return party.ToArray();
    }
}
