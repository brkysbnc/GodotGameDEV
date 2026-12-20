using System;

/// <summary>Strategy deseninin taban sınıfı. Varsayılan hali hiçbir etki yapmaz (Yemin kılıcı).</summary>
// STRATEGY: Her kılıcın pasif etkisi ayrı bir sınıftır. Battle ve Progress hangi kılıcın
// kuşanıldığını sormaz, sadece Gear.Effect üzerindeki ortak metotları çağırır.
// Yeni bir kılıç eklemek için yeni bir WeaponEffect alt sınıfı yazmak yeterlidir.
public class WeaponEffect
{
    public static readonly WeaponEffect None = new();

    /// <summary>Parry sonrası karşı vuruşa eklenen sabit hasar.</summary>
    public virtual int CounterBonus => 0;
    /// <summary>Kusursuz ağır vuruşa eklenen hasar.</summary>
    public virtual int PerfectHeavyBonus => 0;
    /// <summary>Seri tamamlanınca kazanılan öfke.</summary>
    public virtual int ChainRage => 0;
    /// <summary>Başarılı parry sonrası iyileşme.</summary>
    public virtual int ParryHeal => 0;

    /// <summary>Şövalyenin vuruşu bir düşmana isabet ettiğinde çağrılır.</summary>
    public virtual void OnHit(Opponent target, Move move, bool perfect, bool fullChain) {}
}

/// <summary>Tamamlanan seri düşmanı kanatır. Nöbetçi ve Kemik Dişi bu davranışı paylaşır.</summary>
public abstract class BleedingEffect : WeaponEffect
{
    public const int BleedStacks = 2, MaxBleed = 4;

    public override void OnHit(Opponent target, Move move, bool perfect, bool fullChain)
    {
        if (move == Move.Chain && fullChain) target.Bleed = Math.Min(MaxBleed, target.Bleed + BleedStacks);
    }
}

/// <summary>Nöbetçi: karşı vuruş +6, seriyle kanama.</summary>
public sealed class SentinelEffect : BleedingEffect
{
    public override int CounterBonus => 6;
}

/// <summary>Kemik Dişi: parry +4 can, seriyle kanama.</summary>
public sealed class BoneEffect : BleedingEffect
{
    public override int ParryHeal => 4;
}

/// <summary>Ay Çeliği: seriyi tamamlayınca +20 öfke.</summary>
public sealed class MoonEffect : WeaponEffect
{
    public override int ChainRage => 20;
}

/// <summary>Kor Yarası: kusursuz ağır vuruşa +18, kusursuz vuruş veya öfkeyle 2 tur yanma.</summary>
public sealed class EmberEffect : WeaponEffect
{
    public const int BurnTurns = 2;
    public override int PerfectHeavyBonus => 18;

    public override void OnHit(Opponent target, Move move, bool perfect, bool fullChain)
    {
        if (perfect || move == Move.Fury) target.Burn = BurnTurns;
    }
}
