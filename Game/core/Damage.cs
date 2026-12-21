using System;

// DECORATOR: Hasar hesabı katman katman kurulur. Her dekoratör içteki hasarı sarar
// ve kendi katkısını ekler (sabit bonus, yüzde bonus, kritik çarpanı).
// Yuvarlama en sonda tek kez yapılır, böylece katmanların sırası sonucu değiştirmez.
public readonly record struct DamageRoll(int Amount, int Percent = 0, double Multiplier = 1)
{
    /// <summary>Bütün katmanlar eklendikten sonra hasarı tek seferde hesaplayıp yuvarlar.</summary>
    public int Resolve(MidpointRounding rounding) =>
        (int)Math.Round(Amount * (100 + Percent) * Multiplier / 100, rounding);
}

/// <summary>Decorator deseninin bileşen arayüzü: hasarın o ana kadarki halini verir.</summary>
public interface IDamage
{
    DamageRoll Roll();
}

/// <summary>Decorator deseninin somut bileşeni: zincirin başındaki taban hasar.</summary>
public sealed class BaseDamage(int amount) : IDamage
{
    public DamageRoll Roll() => new(amount);
}

/// <summary>Decorator deseninin soyut dekoratörü: içteki IDamage nesnesini sarar.</summary>
public abstract class DamageDecorator(IDamage inner) : IDamage
{
    protected IDamage Inner { get; } = inner;
    public abstract DamageRoll Roll();
}

/// <summary>Taban hasara sabit miktar ekler (ör. Nöbetçi karşı vuruşu, Isolde'nin seviye bonusu).</summary>
public sealed class FlatBonus(IDamage inner, int amount) : DamageDecorator(inner)
{
    public override DamageRoll Roll()
    {
        var roll = Inner.Roll();
        return roll with { Amount = roll.Amount + amount };
    }
}

/// <summary>Yüzde bonus veya azaltma ekler (ör. Güç, Ustalık, silah gücü, Dayanıklılık).</summary>
public sealed class PercentBonus(IDamage inner, int percent) : DamageDecorator(inner)
{
    public override DamageRoll Roll()
    {
        var roll = Inner.Roll();
        return roll with { Percent = roll.Percent + percent };
    }
}

/// <summary>Kritik vuruş çarpanını uygular.</summary>
public sealed class CriticalHit(IDamage inner) : DamageDecorator(inner)
{
    public const double Multiplier = 1.5;

    public override DamageRoll Roll()
    {
        var roll = Inner.Roll();
        return roll with { Multiplier = roll.Multiplier * Multiplier };
    }
}
