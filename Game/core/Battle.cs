using System;

public enum Encounter { Cemetery, Vault, Tower, Patrol, Raid }
public enum Fighter { Knight, Nera, Enemy }
public enum Phase { Choose, Charge, Combo, Strike, Enemy, Recover, Stagger, End }
public enum Move { Heavy, Chain, Fury, Dodge, Parry, Miss }

public readonly record struct Swing(float Raise, float Hold, int Damage, bool Feint=false)
{
    public const float Downstroke = .245f, FakeDuration = .39f;
    public float Duration => Raise + Hold + Downstroke + (Feint ? FakeDuration : 0);
}

public sealed partial class Battle
{
    public const int MaxEnemy = 260;
    public const int HeavyBase = 36, MaxRage = 100, MageLevelBonus = 2;
    public const float HeavyPerfect=.10f, HeavyGood=.24f, ComboPerfect=.075f, ComboGood=.16f;
    public readonly Progress Hero;
    public readonly Encounter Location;
    public bool Boss => Location==Encounter.Vault;
    public bool Tower => Location==Encounter.Tower;
    public bool Recruited {get; private set;}
    public Fighter Turn {get; private set;} = Fighter.Knight;
    public Fighter Defender {get; private set;} = Fighter.Knight;
    Fighter TargetOf(int enemy) => MageHp>0 && (Hp==0 || (Round+enemy)%2==0) ? Fighter.Nera : Fighter.Knight;
    public bool Casting => Turn==Fighter.Nera;
    public bool MageTarget => Turn==Fighter.Enemy && Defender==Fighter.Nera;
    public bool HasMage {get;}
    public bool Won => Phase==Phase.End && Cleared;
    public int MageMaxHp => HasMage?Hero.NeraMax:0;
    public int MageHp;
    public int KnightRage {get; private set;}
    public int MageRage {get; private set;}
    public int Rage
    {
        get => Casting || MageTarget ? MageRage : KnightRage;
        private set { if(Casting || MageTarget) MageRage=value; else KnightRage=value; }
    }
    public int Healing {get; private set;}
    public bool HealMage {get; private set;}
    public int Beats => Casting?2:Hero.Weapon.Beats;
    public float Pace => Casting?.62f:Hero.Weapon.Pace;
    public const float Flight=.46f;
    public bool Enraged => Boss && WardenPlan.Enraged(Foe);
    public Sword? Reward {get;private set;}
    public bool Critical { get; private set; }
    public int PerfectHits { get; private set; }
    public int Parries { get; private set; }
    public int Dodges { get; private set; }
    public int GoldEarned { get; private set; }
    public Rarity Drop { get; private set; }
    public bool LevelUp { get; private set; }
    public string Rank { get; private set; }
    int attacks, incomingHits;

    public Battle(Progress hero=null,Encounter location=Encounter.Cemetery)
    {
        Hero=hero ?? new Progress();
        Location=location;
        Hp=Hero.MaxHp;
        HasMage=Hero.MageJoined;
        if(HasMage) Hero.Recruit();
        MageHp=MageMaxHp;
        SetupTeam();
    }

    void Finish()
    {
        Begin(Phase.End);
        if(Won) GrantRewards();
        Finished?.Invoke();
    }

    void GrantRewards()
    {
        int score=40*(Hp+MageHp)/(Hero.MaxHp+MageMaxHp) + 30*PerfectHits/Math.Max(1,attacks)
            + (30*Parries+24*Dodges)/Math.Max(1,incomingHits);
        int tier=score>=90 ? 3 : score>=70 ? 2 : score>=45 ? 1 : 0;
        Rank="CBAS"[tier].ToString();
        GoldEarned=((Group?45*Foes.Length:Boss?110:Tower?75:45)*(100+tier*10)+50)/100;
        int level=Hero.Level;
        Drop=Hero.Award(GoldEarned);
        if(Tower)
        {
            Recruited=!Hero.MageJoined;
            Hero.Recruit();
        }
        else if(!Group)
        {
            var sword=Boss?Sword.Ember:Sword.Bone;
            if(Hero.Unlock(sword)) Reward=sword;
        }
        LevelUp=Hero.Level>level;
    }

    int Outgoing(int amount,bool counter)
    {
        Member member=Casting || MageTarget?Hero.Nera:Hero;
        Critical=Random.Shared.Next(100)<member.Stats[(int)Stat.Luck];
        if(!Casting && !MageTarget) return Hero.AttackDamage(amount,counter,Critical);
        // Nera'nın büyüsü: seviye bonusu + stat yüzdesi + kritik (Decorator zinciri)
        IDamage spell=new FlatBonus(new BaseDamage(amount),member.Level*MageLevelBonus);
        spell=new PercentBonus(spell,counter ? Member.MasteryPercent*member.Stats[(int)Stat.Mastery]
            : Member.StrengthPercent*member.Stats[(int)Stat.Strength]);
        if(Critical) spell=new CriticalHit(spell);
        return spell.Roll().Resolve(MidpointRounding.ToEven);
    }

    int MageIncoming(int amount) =>
        new PercentBonus(new BaseDamage(amount),-Member.EndurancePercent*Hero.Nera.Stats[(int)Stat.Endurance])
            .Roll().Resolve(MidpointRounding.ToEven);

    public const float HeavyTarget = 1, Guard = .155f, Evade = .26f;
    public const float Approach = .55f, Recoil = .29f;
    int pattern, index;
    Swing[] sequence=AttackPatterns.Melee[0];
    public Swing Swing => sequence[index];
    public float RunUp => !Spellcaster && index==0 ? Approach : 0;
    public float Impact => RunUp + Swing.Duration + (Spellcaster?Flight:0);
    public bool Continues => !Foe.Broken && (MageTarget?MageHp:Hp)>0 && EnemyHp>0 && index+1 < sequence.Length;
    public float AttemptAge { get; private set; } = 1;
    public Move Attempt { get; private set; }
    public int Hp, Hits, Round = 1;
    public Move Move;
    public float Time;
    public string Result = "";
    public int Damage;
    float nextGuard;
    public float Target => state.Target(this);
    // OBSERVER: Sunum katmanı bu olaylara abone olur, Battle kimin dinlediğini bilmez.
    public event Action<bool> Hit;
    public event Action Finished;
    void RaiseHit(bool enemyHit) => Hit?.Invoke(enemyHit);

    void Begin(Phase next)
    {
        state = States[next];
        Time = 0;
    }

    public void Select(Move move) => state.Select(this, move);

    public void Input(bool parry, bool release) => state.Input(this, parry, release, Math.Abs(Time - Target));

    void PrepareSwing()
    {
        Move = Move.Miss;
        AttemptAge = 1;
        nextGuard = 0;
        Result = "";
        Begin(Phase.Enemy);
    }

    void Strike(int amount, string label)
    {
        Damage = Outgoing(amount,false);
        Result = label;
        Begin(Phase.Strike);
    }

    public void Tick(float dt)
    {
        float last = Time;
        Time += dt;
        AttemptAge += dt;
        foreach(var e in Foes) if(e.Broken) e.BreakAge+=dt;
        state.Tick(this, last);
    }
}
