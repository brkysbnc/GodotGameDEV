using System;
using System.Collections.Generic;
using System.Linq;

// STATE: Savaşın her aşaması (seçim, şarj, seri, vuruş, düşman saldırısı...) ayrı bir durum sınıfıdır.
// Battle girdiyi ve zamanı o anki duruma iletir; hangi aşamada ne olacağına durum karar verir.
// Durumlar veri tutmaz (bütün veri Battle'da), bu yüzden her biri tek bir örnekle paylaşılır.
public sealed partial class Battle
{
    static readonly Dictionary<Phase, BattleState> States = new BattleState[]
    {
        new ChooseState(), new ChargeState(), new ComboState(), new StrikeState(),
        new EnemyState(), new RecoverState(), new StaggerState(), new EndState()
    }.ToDictionary(s => s.Id);

    BattleState state = States[Phase.Choose];
    public Phase Phase => state.Id;

    abstract class BattleState
    {
        public abstract Phase Id { get; }
        /// <summary>Oyuncunun tutturmaya çalıştığı zaman.</summary>
        public virtual float Target(Battle b) => b.Impact;
        public virtual void Select(Battle b, Move move) {}
        public virtual void Input(Battle b, bool parry, bool release, float error) {}
        public virtual void Tick(Battle b, float last) {}
    }

    /// <summary>Oyuncu hamle seçiyor.</summary>
    sealed class ChooseState : BattleState
    {
        public override Phase Id => Phase.Choose;

        public override void Select(Battle b, Move move)
        {
            if (move == Move.Fury && b.Rage < MaxRage) return;
            b.Move = move;
            b.Hits = b.Damage = b.Healing = 0;
            b.HealMage = b.perfectStrike = false;
            b.attacks += move == Move.Chain ? b.Beats : move == Move.Heavy ? 1 : 0;
            b.Result = "";
            if (move == Move.Fury)
            {
                b.Rage = 0;
                b.Strike(b.Casting ? 86 : 55, b.Casting ? "GECE YARIĞI" : "KÜL FIRTINASI");
            }
            else b.Begin(move == Move.Chain ? Phase.Combo : Phase.Charge);
        }
    }

    /// <summary>Ağır vuruş: tuş basılı tutulur, doğru anda bırakılır.</summary>
    sealed class ChargeState : BattleState
    {
        const float Timeout = 1.48f, MageTiming = 1.18f;
        public override Phase Id => Phase.Charge;
        public override float Target(Battle b) => b.Casting ? MageTiming : HeavyTarget;

        public override void Input(Battle b, bool parry, bool release, float error)
        {
            if (!release) return;
            bool perfect = b.perfectStrike = error <= HeavyPerfect;
            bool good = error <= HeavyGood;
            if (perfect) b.PerfectHits++;
            int burn = perfect && !b.Casting ? b.Hero.FireBonus : 0;
            int amount = perfect ? (b.Casting ? 54 : HeavyBase) : good ? (b.Casting ? 33 : 24) : 10;
            b.Strike(amount, burn > 0 ? $"KOR +{burn}" : perfect ? "KUSURSUZ" : good ? "İYİ" : "ZAYIF");
            b.Damage += burn;
        }

        public override void Tick(Battle b, float last)
        {
            if (b.Time >= Timeout) b.Strike(8, "GEÇ");
        }
    }

    /// <summary>Seri: her vuruş ritimde basılır.</summary>
    sealed class ComboState : BattleState
    {
        const int MageHealCap = 18;
        public override Phase Id => Phase.Combo;
        public override float Target(Battle b) => b.Pace * (b.Hits + 1);

        public override void Input(Battle b, bool parry, bool release, float error)
        {
            if (parry || release || error > ComboGood) return;
            bool perfect = error <= ComboPerfect;
            b.Hits++;
            if (perfect) b.PerfectHits++;
            b.Damage += b.Casting ? (perfect ? 15 : 10) : (perfect ? 45 : 30) / b.Beats;
            if (b.Hits < b.Beats) return;
            if (b.Casting)
            {
                b.HealMage = b.Hp == 0 || (long)b.MageHp * b.Hero.MaxHp < (long)b.Hp * b.MageMaxHp;
                b.Healing = Math.Min(MageHealCap, b.HealMage ? b.MageMaxHp - b.MageHp : b.Hero.MaxHp - b.Hp);
            }
            else b.Rage = Math.Min(MaxRage, b.Rage + b.Hero.Weapon.Effect.ChainRage);
            b.Strike(b.Damage, b.Casting ? "AY ŞİFASI" : b.Hero.Weapon.Chain);
        }

        public override void Tick(Battle b, float last)
        {
            if (b.Time >= Target(b) + ComboGood) b.Strike(b.Damage + 6, "SERİ KESİLDİ");
        }
    }

    /// <summary>Oyuncunun vuruşu düşmana iner.</summary>
    sealed class StrikeState : BattleState
    {
        const float Contact = .52f, Duration = 1.32f;
        const int RageGain = 16;
        public override Phase Id => Phase.Strike;

        public override void Tick(Battle b, float last)
        {
            if (last < Contact && b.Time >= Contact)
            {
                if (b.HealMage) b.MageHp += b.Healing;
                else b.Hp += b.Healing;
                b.ResolveAttack();
                b.Rage = Math.Min(MaxRage, b.Rage + (b.Move == Move.Fury ? 0 : RageGain));
                b.RaiseHit(true);
            }
            if (b.Time >= Duration) b.Advance();
        }
    }

    /// <summary>Düşman saldırıyor. Oyuncu parry (F) veya kaçınma (SPACE) dener.</summary>
    sealed class EnemyState : BattleState
    {
        const float LateGrace = .085f, ParryLockout = .46f, DodgeLockout = .57f;
        const int SingleCounter = 18, ComboCounter = 7, MinGroupDamage = 4, BossBonus = 6, CounterPressure = 24;
        const int ParryRage = 35, HitRage = 10;
        public override Phase Id => Phase.Enemy;

        public override void Input(Battle b, bool parry, bool release, float error)
        {
            if (release || b.Move != Move.Miss || b.Time < b.nextGuard) return;
            b.AttemptAge = 0;
            b.Attempt = parry ? Move.Parry : Move.Dodge;
            if (error <= (parry ? Guard : Evade)) b.Move = b.Attempt;
            else b.nextGuard = b.Time + (parry ? ParryLockout : DodgeLockout);
        }

        public override void Tick(Battle b, float last)
        {
            if (b.Time < b.Impact || b.Move == Move.Miss && b.Time < b.Impact + LateGrace) return;
            b.incomingHits++;
            if (b.Move == Move.Parry)
            {
                b.Parries++;
                int heal = b.Hero.Weapon.Effect.ParryHeal;
                if (!b.MageTarget && heal > 0) b.Hp = Math.Min(b.Hero.MaxHp, b.Hp + heal);
            }
            if (b.Move == Move.Dodge) b.Dodges++;
            b.Critical = false;
            int incoming = b.Group ? Math.Max(MinGroupDamage, b.Swing.Damage * 2 / 3) : b.Swing.Damage + (b.Boss ? BossBonus : 0);
            b.Damage = b.Move switch
            {
                Move.Parry => b.Outgoing(b.sequence.Length == 1 ? SingleCounter : ComboCounter, true),
                Move.Miss => b.MageTarget ? b.MageIncoming(incoming) : b.Hero.Incoming(incoming),
                _ => 0
            };
            b.Result = b.Move == Move.Parry ? "PARRY" : b.Move == Move.Dodge ? "KAÇINDIN" : "İSABET";
            if (b.Move == Move.Miss)
            {
                if (b.MageTarget) b.MageHp = Math.Max(0, b.MageHp - b.Damage);
                else b.Hp = Math.Max(0, b.Hp - b.Damage);
            }
            if (b.Move == Move.Parry)
            {
                b.Hurt(b.Foe, b.Damage, CounterPressure);
                b.Damage = b.Foe.LastDamage;
            }
            b.Rage = Math.Min(MaxRage, b.Rage + (b.Move == Move.Parry ? ParryRage : HitRage));
            b.Begin(Phase.Recover);
            b.RaiseHit(b.Move == Move.Parry);
        }
    }

    /// <summary>Düşman vuruştan sonra toparlanır, seri sürüyorsa bir sonraki vuruşa geçer.</summary>
    sealed class RecoverState : BattleState
    {
        const float Duration = 1.05f;
        public override Phase Id => Phase.Recover;

        public override void Tick(Battle b, float last)
        {
            if (b.Continues && b.Time >= Recoil)
            {
                b.index++;
                b.PrepareSwing();
            }
            else if (b.Time >= Duration) b.Advance();
        }
    }

    /// <summary>Düşman sersemledi, duruşu kırıldı veya yıkıldı; sırası geçer.</summary>
    sealed class StaggerState : BattleState
    {
        const float Duration = .78f;
        public override Phase Id => Phase.Stagger;

        public override void Tick(Battle b, float last)
        {
            if (b.Time >= Duration) b.Advance();
        }
    }

    /// <summary>Savaş bitti, girdi kabul edilmez.</summary>
    sealed class EndState : BattleState
    {
        public override Phase Id => Phase.End;
    }
}
