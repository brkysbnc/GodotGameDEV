using System;

/// <summary>Planın karar vermek için ihtiyaç duyduğu bilgiler: tur, sıradaki desen numarası, düşmanın grup içindeki yeri ve kendisi.</summary>
// STRATEGY: Düşmanın bu tur hangi saldırı serisini yapacağına kendi planı karar verir.
// Battle düşmanın türünü bilmeden sadece Plan.Next(...) çağırır.
public readonly record struct AttackContext(int Round, int Rolled, int Slot, Opponent Self, Opponent[] Team);

/// <summary>Strategy deseninin arayüzü. Her düşman türü bu arayüzü farklı uygular.</summary>
public interface IAttackPlan
{
    Swing[] Next(AttackContext context);
    /// <summary>Saldırıdan önce takım arkadaşına destek (ör. iyileştirme). İyileştirilen düşmanı ve miktarı döndürür. Varsayılan: destek yok.</summary>
    (Opponent Target, int Amount) Support(AttackContext context) => (null, 0);
}

/// <summary>Düşmanların vuruş tablosu (veri). Planlar bu tablolardan seçim yapar.</summary>
public static class AttackPatterns
{
    public static readonly Swing[][] Melee =
    {
        new Swing[] { new(.52f,.12f,21) },
        new Swing[] { new(.46f,.67f,26) },
        new Swing[] { new(.44f,.08f,9), new(.29f,0,9), new(.31f,.19f,13) },
        new Swing[] { new(.46f,.08f,23,true) },
        new Swing[] { new(.4f,.08f,7), new(.25f,0,7), new(.27f,.04f,7), new(.32f,.44f,14) }
    };
    public static readonly Swing[][] Ember =
    {
        new Swing[] { new(.40f,.11f,11), new(.37f,.12f,15,true) },
        new Swing[] { new(.51f,.43f,12), new(.28f,.02f,8), new(.34f,.25f,11) },
        new Swing[] { new(.44f,.06f,9,true), new(.30f,.03f,8), new(.33f,.37f,13) }
    };
    /// <summary>Kral'ın hüküm serileri: uzun aldatmalı, son vuruşu ağır.</summary>
    public static readonly Swing[][] Verdict =
    {
        new Swing[] { new(.42f,.10f,10), new(.30f,.05f,10,true), new(.36f,.30f,22) },
        new Swing[] { new(.50f,.45f,30,true) },
        new Swing[] { new(.38f,.06f,8), new(.27f,0,8), new(.27f,.03f,8), new(.29f,0,8), new(.40f,.35f,18,true) }
    };
    public static readonly Swing[][] Spells =
    {
        new Swing[] { new(.48f,.08f,25) },
        new Swing[] { new(.41f,.33f,12), new(.29f,0,15) },
        new Swing[] { new(.55f,.20f,29,true) },
        new Swing[] { new(.39f,.08f,10), new(.29f,0,9), new(.36f,.25f,14,true) }
    };

    /// <summary>İlk turlarda seriler sırayla gelir, sonra rastgele ama art arda aynısı gelmez.</summary>
    public static int Roll(int round, int previous) =>
        round <= Melee.Length ? round - 1 : (previous + Random.Shared.Next(1, Melee.Length)) % Melee.Length;
}

/// <summary>Yakın dövüşçü. Grupta her düşman sırasına göre farklı seriyle başlar.</summary>
public sealed class MeleePlan : IAttackPlan
{
    /// <summary>Sıradaki desen numarasına göre yakın dövüş serisi seçer.</summary>
    public Swing[] Next(AttackContext c) => AttackPatterns.Melee[(c.Rolled + c.Slot) % AttackPatterns.Melee.Length];
}

/// <summary>Büyücü düşman. Büyü serilerini sırayla kullanır.</summary>
public sealed class CasterPlan : IAttackPlan
{
    /// <summary>Büyü serilerini tur sırasıyla seçer.</summary>
    public Swing[] Next(AttackContext c) => AttackPatterns.Spells[(c.Round - 1) % AttackPatterns.Spells.Length];
}

/// <summary>Şifacı mantar. Sırası gelince canı en düşük arkadaşını iyileştirir, sonra tek vuruşla saldırır.</summary>
public sealed class HealerPlan : IAttackPlan
{
    public const int Heal = 30;
    const int HurtPercent = 60;
    static readonly int[] Gentle = { 0, 3 };

    /// <summary>Tek vuruşluk yavaş seriler arasında sırayla seçer.</summary>
    public Swing[] Next(AttackContext c) => AttackPatterns.Melee[Gentle[(c.Round - 1) % Gentle.Length]];

    /// <summary>Canı %60'ın altına inen, hayattaki en zayıf arkadaşı (kendisi hariç) iyileştirir.</summary>
    public (Opponent Target, int Amount) Support(AttackContext c)
    {
        Opponent weakest = null;
        foreach (var e in c.Team)
            if (e != c.Self && e.Hp > 0 && e.Hp * 100 < e.MaxHp * HurtPercent &&
                (weakest == null || (long)e.Hp * weakest.MaxHp < (long)weakest.Hp * e.MaxHp)) weakest = e;
        if (weakest == null) return (null, 0);
        int amount = Math.Min(Heal, weakest.MaxHp - weakest.Hp);
        weakest.Hp += amount;
        return (weakest, amount);
    }
}

/// <summary>Kor Muhafızı (boss). Sabit bir döngü izler, canı yarıya inince öfkeli serilere geçer.</summary>
public sealed class WardenPlan : IAttackPlan
{
    static readonly int[] Cycle = { 1, 3, 2, 4 };

    /// <summary>Boss canı yarıya veya altına indiyse öfkelidir.</summary>
    public static bool Enraged(Opponent self) => self.Hp <= self.MaxHp / 2;

    /// <summary>Öfkeliyse kor serilerinden, değilse sabit döngüden seri seçer.</summary>
    public Swing[] Next(AttackContext c) => Enraged(c.Self)
        ? AttackPatterns.Ember[(c.Round - 1) % AttackPatterns.Ember.Length]
        : AttackPatterns.Melee[Cycle[c.Round % Cycle.Length]];
}

/// <summary>
/// Kral (son boss). Canı yarıya inene kadar yakın dövüş döngüsü izler. Yarıya inince ölüler defterini okur:
/// bir kez kendini iyileştirir ve hüküm serilerine geçer.
/// </summary>
public sealed class KingPlan : IAttackPlan
{
    public const int Ledger = 80;
    static readonly int[] Cycle = { 0, 2, 1, 4 };

    /// <summary>Kral canı yarıya veya altına indiyse hüküm aşamasındadır.</summary>
    public static bool Enraged(Opponent self) => self.Hp <= self.MaxHp / 2;

    /// <summary>Hüküm aşamasında Verdict serilerinden, değilse sabit döngüden seri seçer.</summary>
    public Swing[] Next(AttackContext c) => Enraged(c.Self)
        ? AttackPatterns.Verdict[(c.Round - 1) % AttackPatterns.Verdict.Length]
        : AttackPatterns.Melee[Cycle[c.Round % Cycle.Length]];

    /// <summary>Canı ilk kez yarıya inince defteri okur ve kendini bir kez iyileştirir.</summary>
    public (Opponent Target, int Amount) Support(AttackContext c)
    {
        if (c.Self.Rallied || !Enraged(c.Self)) return (null, 0);
        c.Self.Rallied = true;
        int amount = Math.Min(Ledger, c.Self.MaxHp - c.Self.Hp);
        c.Self.Hp += amount;
        return (c.Self, amount);
    }
}
