using System;

public enum Encounter { Cemetery, Vault, Tower }
public enum Fighter { Knight, Nera, Enemy }
public enum Phase { Choose, Charge, Combo, Strike, Enemy, Recover, End }
public enum Move { Heavy, Chain, Fury, Dodge, Parry, Miss }

public readonly record struct Swing(float Raise, float Hold, int Damage, bool Feint=false)
{
    public const float Downstroke = .245f, FakeDuration = .39f;
    public float Duration => Raise + Hold + Downstroke + (Feint ? FakeDuration : 0);
}

public sealed class Battle
{
    public const int MaxEnemy = 260;
    public const int HeavyBase = 36;
    public const float HeavyPerfect=.10f, HeavyGood=.24f, ComboPerfect=.075f, ComboGood=.16f;
    public readonly Progress Hero;
    public readonly Encounter Location;
    public bool Boss => Location==Encounter.Vault;
    public bool Tower => Location==Encounter.Tower;
    public int EnemyMax => Tower?380:Boss?440:MaxEnemy;
    public bool Recruited {get; private set;}
    public Fighter Turn {get; private set;} = Fighter.Knight;
    public Fighter Defender {get; private set;} = Fighter.Knight;
    public Fighter NextDefender => MageHp>0 && (Hp==0 || Round%2==0) ? Fighter.Nera : Fighter.Knight;
    public bool Casting => Turn==Fighter.Nera;
    public bool MageTarget => Turn==Fighter.Enemy && Defender==Fighter.Nera;
    public bool HasMage => MageMaxHp>0;
    public bool Won => Phase==Phase.End && EnemyHp==0;
    public int MageMaxHp {get;}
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
    public bool Enraged => Boss && EnemyHp<=EnemyMax/2;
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
        EnemyHp=EnemyMax;
        Hp=Hero.MaxHp;
        MageHp=MageMaxHp=Hero.MageJoined?72+4*(Hero.Level-1):0;
    }

    void Finish()
    {
        Begin(Phase.End);
        if(!Won) return;
        int score=40*(Hp+MageHp)/(Hero.MaxHp+MageMaxHp) + 30*PerfectHits/Math.Max(1,attacks)
            + (30*Parries+24*Dodges)/Math.Max(1,incomingHits);
        int tier=score>=90 ? 3 : score>=70 ? 2 : score>=45 ? 1 : 0;
        Rank="CBAS"[tier].ToString();
        GoldEarned=((Boss?110:Tower?75:45)*(100+tier*10)+50)/100;
        int level=Hero.Level;
        Drop=Hero.Award(GoldEarned);
        if(Tower)
        {
            Recruited=!Hero.MageJoined;
            Hero.MageJoined=true;
        }
        else
        {
            var sword=Boss?Sword.Ember:Sword.Bone;
            if(Hero.Unlock(sword)) Reward=sword;
        }
        LevelUp=Hero.Level>level;
    }

    int Outgoing(int amount,bool counter)
    {
        Critical=Random.Shared.Next(100)<Hero.Stats[(int)Stat.Luck];
        if(Casting || MageTarget) return (int)Math.Round((amount+Hero.Level*2)*(Critical?1.5:1));
        return Hero.AttackDamage(amount,counter,Critical);
    }
    public const float HeavyTarget = 1, Guard = .155f, Evade = .26f;
    public const float Approach = .55f, Recoil = .29f;
    static readonly Swing[][] Patterns =
    {
        new Swing[] { new(.52f,.12f,21) },
        new Swing[] { new(.46f,.67f,26) },
        new Swing[] { new(.44f,.08f,9), new(.29f,0,9), new(.31f,.19f,13) },
        new Swing[] { new(.46f,.08f,23,true) },
        new Swing[] { new(.4f,.08f,7), new(.25f,0,7), new(.27f,.04f,7), new(.32f,.44f,14) }
    };
    static readonly Swing[][] EmberPatterns =
    {
        new Swing[] { new(.40f,.11f,11), new(.37f,.12f,15,true) },
        new Swing[] { new(.51f,.43f,12), new(.28f,.02f,8), new(.34f,.25f,11) },
        new Swing[] { new(.44f,.06f,9,true), new(.30f,.03f,8), new(.33f,.37f,13) }
    };
    static readonly Swing[][] Spells =
    {
        new Swing[] { new(.48f,.08f,25) },
        new Swing[] { new(.41f,.33f,12), new(.29f,0,15) },
        new Swing[] { new(.55f,.20f,29,true) },
        new Swing[] { new(.39f,.08f,10), new(.29f,0,9), new(.36f,.25f,14,true) }
    };
    int pattern, index;
    Swing[] sequence=Patterns[0];
    public Swing Swing => sequence[index];
    public float RunUp => !Tower && index==0 ? Approach : 0;
    public float Impact => RunUp + Swing.Duration + (Tower?Flight:0);
    public bool Continues => (MageTarget?MageHp:Hp)>0 && EnemyHp>0 && index+1 < sequence.Length;
    public float AttemptAge { get; private set; } = 1;
    public Move Attempt { get; private set; }
    public int Hp, EnemyHp, Hits, Round = 1;
    public Phase Phase;
    public Move Move;
    public float Time;
    public string Result = "";
    public int Damage;
    float nextGuard;
    public float Target => Phase == Phase.Charge ? (Casting?1.18f:HeavyTarget) : Phase == Phase.Combo ? Pace*(Hits+1) : Impact;
    public event Action<bool> Hit;

    void Begin(Phase next)
    {
        Phase = next;
        Time = 0;
    }

    public void Select(Move move)
    {
        if (Phase != Phase.Choose || move == Move.Fury && Rage < 100) return;
        Move = move;
        Hits = Damage = Healing = 0;
        HealMage=false;
        attacks+=move==Move.Chain ? Beats : move==Move.Heavy ? 1 : 0;
        Result = "";
        if (move == Move.Fury) { Rage = 0; Strike(Casting?86:55,Casting?"GECE YARIĞI":"KÜL FIRTINASI"); }
        else Begin(move == Move.Chain ? Phase.Combo : Phase.Charge);
    }

    public void Input(bool parry, bool release)
    {
        float error = Math.Abs(Time - Target);
        if (Phase == Phase.Charge && release)
        {
            bool perfect=error<=HeavyPerfect;
            if(perfect) PerfectHits++;
            int burn=perfect && !Casting?Hero.FireBonus:0;
            Strike(perfect?(Casting?54:HeavyBase):error<=HeavyGood?(Casting?33:24):10, burn>0?$"KOR +{burn}":perfect?"KUSURSUZ":error<=HeavyGood?"İYİ":"ZAYIF");
            Damage+=burn;
        }
        else if (Phase == Phase.Combo && !parry && !release)
        {
            if (error > ComboGood) return;
            Hits++;
            if(error<=ComboPerfect) PerfectHits++;
            Damage += Casting?(error<=ComboPerfect?15:10):(error<=ComboPerfect ? 45 : 30)/Beats;
            if(Hits==Beats)
            {
                if(Casting)
                {
                    HealMage=Hp==0 || MageHp*Hero.MaxHp < Hp*MageMaxHp;
                    Healing=Math.Min(18,HealMage?MageMaxHp-MageHp:Hero.MaxHp-Hp);
                }
                else if(Hero.Equipped==Sword.Moon) Rage=Math.Min(100,Rage+20);
                Strike(Damage,Casting?"AY ŞİFASI":Hero.Weapon.Chain);
            }
        }
        else if (Phase == Phase.Enemy && !release && Move == Move.Miss && Time >= nextGuard)
        {
            AttemptAge=0;
            Attempt=parry ? Move.Parry : Move.Dodge;
            if (error <= (parry ? Guard : Evade)) Move=Attempt;
            else nextGuard=Time+(parry ? .46f : .57f);
        }
    }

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
        switch (Phase)
        {
            case Phase.Charge when Time >= 1.48f: Strike(8,"GEÇ"); break;
            case Phase.Combo when Time >= Target + ComboGood: Strike(Damage + 6,"SERİ KESİLDİ"); break;
            case Phase.Strike:
                if (last < .52f && Time >= .52f)
                {
                    if(HealMage) MageHp+=Healing;
                    else Hp+=Healing;
                    EnemyHp = Math.Max(0, EnemyHp - Damage);
                    Rage = Math.Min(100,Rage + (Move == Move.Fury ? 0 : 16));
                    Hit?.Invoke(true);
                }
                if (Time >= 1.32f)
                {
                    if (EnemyHp==0) { Finish(); break; }
                    if(Turn==Fighter.Knight && MageHp>0)
                    {
                        Turn=Fighter.Nera;
                        Begin(Phase.Choose);
                        break;
                    }
                    Turn=Fighter.Enemy;
                    Defender=NextDefender;
                    index=0;
                    pattern=Boss ? ((Round%4) switch { 1=>3, 2=>2, 3=>4, _=>1 }) :
                        Round<=Patterns.Length ? Round-1 : (pattern+Random.Shared.Next(1,Patterns.Length))%Patterns.Length;
                    // A counter can cross half health in the middle of a series.
                    sequence=Tower?Spells[(Round-1)%Spells.Length]:Enraged?EmberPatterns[(Round-1)%EmberPatterns.Length]:Patterns[pattern];
                    PrepareSwing();
                }
                break;
            case Phase.Enemy when Time >= Impact:
                if (Move == Move.Miss && Time < Impact+.085f) break;
                int counter=sequence.Length==1 ? 18 : 7;
                incomingHits++;
                if(Move==Move.Parry)
                {
                    Parries++;
                    if(!MageTarget && Hero.Equipped==Sword.Bone) Hp=Math.Min(Hero.MaxHp,Hp+4);
                }
                if(Move==Move.Dodge) Dodges++;
                Critical=false;
                int incoming=Swing.Damage+(Boss?6:0);
                Damage = Move switch {
                    Move.Parry => Outgoing(counter,true),
                    Move.Miss => MageTarget ? incoming : Hero.Incoming(incoming),
                    _ => 0
                };
                Result = Move == Move.Parry ? "PARRY" : Move == Move.Dodge ? "KAÇINDIN" : "İSABET";
                if (Move == Move.Miss)
                {
                    if(MageTarget) MageHp=Math.Max(0,MageHp-Damage);
                    else Hp=Math.Max(0,Hp-Damage);
                }
                if (Move == Move.Parry) EnemyHp = Math.Max(0,EnemyHp-Damage);
                Rage = Math.Min(100,Rage + (Move == Move.Parry ? 35 : 10));
                Begin(Phase.Recover);
                Hit?.Invoke(Move == Move.Parry);
                break;
            case Phase.Recover when Continues && Time >= Recoil:
                index++;
                PrepareSwing();
                break;
            case Phase.Recover when Time >= 1.05f:
                if((Hp==0 && MageHp==0) || EnemyHp==0) Finish();
                else
                {
                    Round++;
                    Turn=Hp>0?Fighter.Knight:Fighter.Nera;
                    Begin(Phase.Choose);
                }
                break;
        }
    }
}
