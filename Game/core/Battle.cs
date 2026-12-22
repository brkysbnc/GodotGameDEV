using System;
using System.Linq;

/// <summary>Savaşın geçtiği yer. EncounterFactory hangi düşmanların geleceğini buna göre seçer.</summary>
public enum Encounter { Cemetery, Vault, Tower, Patrol, Raid, Trail, Grove, Snare, Cells, Keep, Gate, Throne }
/// <summary>Sırası gelen taraf: şövalye, Isolde, Sylvaine (avcı), Kaelen (sürgün kılıççı) veya düşman.</summary>
public enum Fighter { Knight, Mage, Hunter, Warrior, Enemy }
/// <summary>Savaş aşamaları. Her birinin davranışı Battle.States.cs içindeki bir State sınıfındadır (State deseni). Sunum katmanı sadece bu enum değerini okur.</summary>
public enum Phase { Choose, Charge, Combo, Strike, Enemy, Recover, Stagger, End }
/// <summary>Oyuncunun hamlesi (Heavy, Chain, Fury) veya savunma sonucu (Dodge, Parry, Miss).</summary>
public enum Move { Heavy, Chain, Fury, Dodge, Parry, Miss }

/// <summary>Düşmanın tek bir vuruşu: kalkış süresi, bekleme, hasar ve aldatma (feint) bilgisi. Saf veri kaydı.</summary>
public readonly record struct Swing(float Raise, float Hold, int Damage, bool Feint=false)
{
    public const float Downstroke = .245f, FakeDuration = .39f;
    public float Duration => Raise + Hold + Downstroke + (Feint ? FakeDuration : 0);
}

/// <summary>
/// Savaşın bütün kurallarını yöneten ana mantık sınıfı (Core katmanı, Godot bilmez).
/// State deseninin bağlamı (context): girdiyi ve zamanı o anki duruma iletir.
/// Observer deseninin yayıncısı: Hit ve Finished olaylarını yayınlar.
/// partial: kurallar Battle.cs, Battle.States.cs ve Battle.Tactics.cs dosyalarına bölündü.
/// </summary>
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
    /// <summary>Savaştaki parti üyeleri. Dizideki sıra aynı zamanda inisiyatif slot numarasıdır (0 şövalye).</summary>
    public Ally[] Party {get;}
    /// <summary>Verilen karakter partideyse onu, değilse null döndürür.</summary>
    public Ally Member(Fighter id) => Array.Find(Party,a=>a.Id==id);
    public Ally Knight => Party[0];
    public Ally Mage => Member(Fighter.Mage);
    // acting: sırası gelen (veya en son oynayan) üye. defending: düşmanın o an saldırdığı üye.
    Ally acting, defending;
    public Fighter Defender => defending.Id;
    /// <summary>O an öne çıkan üye: oyuncu sırasında oynayan, düşman sırasında savunan.</summary>
    public Ally Current => Turn==Fighter.Enemy?defending:acting;
    /// <summary>Düşmanın bu tur kime saldıracağını seçer. Hayattaki üyeler arasında turlara göre sırayla değişir.</summary>
    Ally TargetOf(int enemy)
    {
        var standing=Array.FindAll(Party,a=>a.Hp>0);
        return standing[(Round+enemy+1)%standing.Length];
    }
    public bool Casting => Turn==Fighter.Mage;
    public bool MageTarget => Turn==Fighter.Enemy && Defender==Fighter.Mage;
    public bool HasMage => Mage!=null;
    public bool Won => Phase==Phase.End && Cleared;
    // Şövalye ve Isolde için kısayollar. Sunum katmanı ve testler bunları okur.
    public int Hp { get=>Knight.Hp; set=>Knight.Hp=value; }
    public int MageHp { get=>Mage?.Hp??0; set { if(Mage!=null) Mage.Hp=value; } }
    public int MageMaxHp => Mage?.MaxHp??0;
    public int KnightRage => Knight.Rage;
    public int MageRage => Mage?.Rage??0;
    public int Rage
    {
        get => Current.Rage;
        private set => Current.Rage=value;
    }
    public int Healing {get; private set;}
    /// <summary>Seri sonunda iyileştirilecek üye (yoksa null).</summary>
    public Ally HealTarget {get; private set;}
    public bool HealMage => HealTarget!=null && HealTarget.Id==Fighter.Mage;
    public int Beats => acting.Kit.Beats(acting);
    public float Pace => acting.Kit.Pace(acting);
    public const float Flight=.46f;
    public bool Enraged => Boss && WardenPlan.Enraged(Foe);
    /// <summary>Taht Salonu: Kral'ın son savaşı.</summary>
    public bool Royal => Location==Encounter.Throne;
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

    /// <summary>Yeni bir savaş kurar: kahramanın canını doldurur, Isolde katıldıysa ekler, düşmanları üretip ilk turu başlatır.</summary>
    public Battle(Progress hero=null,Encounter location=Encounter.Cemetery)
    {
        Hero=hero ?? new Progress();
        Location=location;
        if(Hero.MageJoined) Hero.Recruit();
        if(Hero.HunterJoined) Hero.RecruitHunter();
        if(Hero.WarriorJoined) Hero.RecruitWarrior();
        Party=PartyFactory.Create(Hero);
        acting=defending=Knight;
        SetupTeam();
    }

    /// <summary>
    /// Savaşı bitirir. Kazanıldıysa ödülleri verir, sonra Finished olayını yayınlar.
    /// Observer deseni: Battle kimin dinlediğini bilmez, Duel bu olaya abone olup kayıt ve sonuç ekranını açar.
    /// </summary>
    void Finish()
    {
        Begin(Phase.End);
        if(Won) GrantRewards();
        Finished?.Invoke();
    }

    /// <summary>Zafer puanını (can, kusursuz vuruş, parry ve kaçınma oranı) hesaplar, rütbe (C/B/A/S), altın, XP, ganimet ve kılıç ödülünü verir.</summary>
    void GrantRewards()
    {
        int score=40*Party.Sum(a=>a.Hp)/Party.Sum(a=>a.MaxHp) + 30*PerfectHits/Math.Max(1,attacks)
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

    /// <summary>
    /// Öne çıkan üyenin vereceği hasarı hesaplar. Kritik ihtimali üyenin Şans statından gelir.
    /// Strategy deseni: formülü üyenin kiti kurar (şövalye kılıçla, Isolde büyüyle), Battle karakteri bilmez.
    /// </summary>
    int Outgoing(int amount,bool counter)
    {
        var member=Current;
        Critical=Random.Shared.Next(100)<member.Stat(Stat.Luck);
        return member.Kit.Outgoing(member,amount,counter,Critical);
    }

    /// <summary>Hayattaki üyeler arasında can yüzdesi en düşük olanı seçer ve en fazla cap kadar iyileştirmeyi hazırlar. İyileşme vuruş inince uygulanır.</summary>
    public void HealWeakest(int cap)
    {
        Ally weakest=null;
        foreach(var a in Party)
            if(a.Hp>0 && (weakest==null || (long)a.Hp*weakest.MaxHp<(long)weakest.Hp*a.MaxHp)) weakest=a;
        HealTarget=weakest;
        Healing=weakest==null?0:Math.Min(cap,weakest.MaxHp-weakest.Hp);
    }

    public const float HeavyTarget = 1, Guard = .155f, Evade = .26f;
    public const float Approach = .55f, Recoil = .29f;
    int pattern, index;
    Swing[] sequence=AttackPatterns.Melee[0];
    public Swing Swing => sequence[index];
    public float RunUp => !Spellcaster && index==0 ? Approach : 0;
    public float Impact => RunUp + Swing.Duration + (Spellcaster?Flight:0);
    public bool Continues => !Foe.Broken && defending.Hp>0 && EnemyHp>0 && index+1 < sequence.Length;
    public float AttemptAge { get; private set; } = 1;
    public Move Attempt { get; private set; }
    public int Hits, Round = 1;
    public Move Move;
    public float Time;
    public string Result = "";
    public int Damage;
    float nextGuard;
    public float Target => state.Target(this);
    // OBSERVER: Sunum katmanı bu olaylara abone olur, Battle kimin dinlediğini bilmez.
    public event Action<bool> Hit;
    public event Action Finished;
    /// <summary>Hit olayını yayınlar. Durum sınıfları olayı bu metotla tetikler (Observer deseni).</summary>
    void RaiseHit(bool enemyHit) => Hit?.Invoke(enemyHit);

    /// <summary>
    /// Savaşı yeni bir aşamaya geçirir ve aşama zamanını sıfırlar.
    /// State deseni: o anki durum nesnesi değişir, bundan sonraki Input ve Tick çağrıları yeni duruma gider.
    /// </summary>
    void Begin(Phase next)
    {
        state = States[next];
        Time = 0;
    }

    /// <summary>Oyuncunun hamle seçimini o anki duruma iletir. Sadece ChooseState bunu kabul eder (State deseni).</summary>
    public void Select(Move move) => state.Select(this, move);

    /// <summary>Tuş girdisini, hedef zamandan ne kadar sapıldığıyla birlikte o anki duruma iletir (State deseni).</summary>
    public void Input(bool parry, bool release) => state.Input(this, parry, release, Math.Abs(Time - Target));

    /// <summary>Düşmanın sıradaki vuruşu için savunma bilgilerini sıfırlar ve Enemy aşamasına geçer.</summary>
    void PrepareSwing()
    {
        Move = Move.Miss;
        AttemptAge = 1;
        nextGuard = 0;
        Result = "";
        Begin(Phase.Enemy);
    }

    /// <summary>Oyuncunun vuruşunu başlatır: hasarı hesaplar, ekranda gösterilecek etiketi ayarlar ve Strike aşamasına geçer.</summary>
    void Strike(int amount, string label)
    {
        Damage = Outgoing(amount,false);
        Result = label;
        Begin(Phase.Strike);
    }

    /// <summary>Her karede çağrılır (oyun döngüsü). Zamanı ilerletir ve ne olacağına o anki durumun karar vermesini sağlar (State deseni).</summary>
    public void Tick(float dt)
    {
        float last = Time;
        Time += dt;
        AttemptAge += dt;
        foreach(var e in Foes) if(e.Broken) e.BreakAge+=dt;
        state.Tick(this, last);
    }
}
