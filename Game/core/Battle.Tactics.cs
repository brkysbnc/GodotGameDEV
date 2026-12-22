using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Düşmanın türü. Sadece hangi görselin kullanılacağını söyler, kuralları etkilemez.</summary>
public enum Creature { Undead, Goblin, Mushroom, Eye, King }

/// <summary>
/// Bir düşman: can, hız, duruş ve durum etkileri (yanma, kanama, zehir, donma, sersemleme).
/// Plan alanı Strategy desenidir: düşmanın nasıl saldıracağı ona verilen IAttackPlan nesnesine bırakılır.
/// </summary>
public sealed class Opponent(string name,int hp,int speed,int guard,IAttackPlan plan,Creature look=Creature.Undead)
{
    public readonly string Name=name;
    public readonly Creature Look=look;
    public readonly int MaxHp=hp, Speed=speed, Guard=guard;
    public readonly IAttackPlan Plan=plan;
    public bool Caster => Plan is CasterPlan;
    public int Hp=hp, Posture=guard, Burn, Bleed, Poison, Marked, LastDamage;
    public bool Frozen, Stunned, Broken;
    /// <summary>Tek seferlik yetenek kullanıldı mı (ör. Kral'ın defteri okuması). Plan paylaşılan nesne olduğu için durum düşmanda tutulur.</summary>
    public bool Rallied;
    public float BreakAge;
    public string Effects => (Stunned && !Broken?"SERSEM  ":"")+
        (Frozen?"BUZ  ":"")+(Burn>0?$"KOR {Burn}  ":"")+
        (Bleed>0?$"KAN ×{Bleed}  ":"")+(Poison>0?$"ZEHİR {Poison}  ":"")+(Marked>0?$"İZ ×{Marked}":"");
}

/// <summary>Battle'ın taktik kısmı: hedef seçimi, inisiyatif sırası, tur akışı ve vuruşların düşmana uygulanması.</summary>
public sealed partial class Battle
{
    public Opponent[] Foes {get;private set;}
    public bool Group => Foes.Length>1;
    public bool Cleared => Array.TrueForAll(Foes,e=>e.Hp==0);
    public int Mark {get;private set;}
    /// <summary>Bu düşman sırasında bir düşmanın iyileştirdiği arkadaşı ve miktarı (sunum "+n" yazısı için).</summary>
    public Opponent FoeHealed {get;private set;}
    public int FoeHealing {get;private set;}
    public int TargetIndex => Turn==Fighter.Enemy?order[0]-Party.Length:Mark;
    public Opponent Foe => Foes[TargetIndex];
    public int EnemyHp { get=>Foe.Hp; set=>Foe.Hp=value; }
    public int EnemyMax => Foe.MaxHp;
    public bool Spellcaster => Foe.Caster;
    public bool Area => Move==Move.Fury || acting.Kit.ChainIsArea && Move==Move.Chain && Hits==Beats;
    // Sıra slotları: önce parti üyeleri (Party dizisindeki sırayla), sonra düşmanlar.
    readonly List<int> order=new();
    public IReadOnlyList<int> Order => order;
    bool perfectStrike;

    /// <summary>
    /// Karşılaşmanın düşmanlarını oluşturur ve ilk turu başlatır.
    /// Factory deseni: düşmanları Battle değil EncounterFactory üretir.
    /// </summary>
    void SetupTeam()
    {
        Foes=EncounterFactory.Create(Location);
        BuildOrder();
        StartTurn();
    }

    /// <summary>Slot bir parti üyesine mi ait?</summary>
    public bool IsAlly(int slot) => slot<Party.Length;
    /// <summary>Slottaki düşmanın Foes dizisindeki sırası.</summary>
    public int FoeIndex(int slot) => slot-Party.Length;
    /// <summary>Verilen sıra slotundaki birim hayatta mı?</summary>
    public bool Alive(int slot) => IsAlly(slot)?Party[slot].Hp>0:Foes[FoeIndex(slot)].Hp>0;
    /// <summary>Slottaki birimin hızını döndürür. Üyenin taban hızı kitinden gelir. Donmuş düşmanın hızı 0 sayılır.</summary>
    public int Speed(int slot)
    {
        if(IsAlly(slot)) return Party[slot].Kit.BaseSpeed+Party[slot].Stat(Stat.Speed);
        var e=Foes[FoeIndex(slot)];
        return e.Frozen?0:e.Speed;
    }
    /// <summary>Sıradaki hamlede hangi üyenin öne çıkacağını söyler. Sunum katmanı karakterleri yerleştirmek için kullanır.</summary>
    public Fighter LeadsNext()
    {
        for(int i=1;i<order.Count;i++)
        {
            int slot=order[i];
            if(Alive(slot)) return IsAlly(slot)?Party[slot].Id:TargetOf(FoeIndex(slot)).Id;
        }
        int fastest=-1;
        for(int slot=0;slot<Party.Length;slot++)
            if(Alive(slot) && (fastest<0 || Speed(slot)>Speed(fastest))) fastest=slot;
        return fastest<0?Fighter.Knight:Party[fastest].Id;
    }
    public bool MageLeadsNext() => LeadsNext()==Fighter.Mage;

    /// <summary>Yeni tur için hayattaki bütün birimleri hıza göre sıralar.</summary>
    void BuildOrder()
    {
        order.AddRange(Enumerable.Range(0,Party.Length+Foes.Length).Where(Alive).OrderByDescending(Speed));
    }

    /// <summary>Düşmanı bu turun sırasında en sona iter (donma etkisi). Henüz oynamadıysa geç oynar.</summary>
    public void Delay(Opponent enemy)
    {
        int slot=Party.Length+Array.IndexOf(Foes,enemy);
        if(order.Remove(slot)) order.Add(slot);
    }

    /// <summary>Seçim aşamasında hedef düşmanı işaretler. Ölü düşman seçilemez.</summary>
    public void Aim(int index)
    {
        if(Phase==Phase.Choose && (uint)index<Foes.Length && Foes[index].Hp>0) Mark=index;
    }
    /// <summary>Hedefi sağdaki veya soldaki ilk canlı düşmana kaydırır.</summary>
    public void Cycle(int direction)
    {
        for(int i=1;i<=Foes.Length;i++)
        {
            int next=(Mark+direction*i+Foes.Length)%Foes.Length;
            if(Foes[next].Hp>0) { Aim(next); return; }
        }
    }

    /// <summary>Sıradaki birime geçer. Herkes oynadıysa yeni tur başlatır, bir taraf tamamen düştüyse savaşı bitirir.</summary>
    void Advance()
    {
        if(Cleared || Array.TrueForAll(Party,a=>a.Hp==0)) { Finish(); return; }
        order.RemoveAt(0);
        order.RemoveAll(slot=>!Alive(slot));
        if(order.Count==0) { Round++; BuildOrder(); }
        if(Foes[Mark].Hp==0) Mark=Array.FindIndex(Foes,e=>e.Hp>0);
        StartTurn();
    }

    /// <summary>
    /// Sırası gelen birimin hamlesini başlatır. Oyuncuysa seçim aşamasına geçer.
    /// Düşmansa önce yanma, kanama ve zehir hasarını uygular, sonra saldırı serisini seçer.
    /// Strategy deseni: seriyi düşmanın kendi planı seçer (e.Plan.Next), Battle düşmanın türünü bilmez.
    /// </summary>
    void StartTurn()
    {
        if(IsAlly(order[0]))
        {
            acting=Party[order[0]];
            Turn=acting.Id;
            Begin(Phase.Choose);
            return;
        }
        Turn=Fighter.Enemy;
        defending=TargetOf(TargetIndex);
        var e=Foe;
        int tick=(e.Burn>0?9:0)+e.Bleed*4+(e.Poison>0?Math.Max(1,e.MaxHp/20):0);
        if(e.Burn>0) e.Burn--;
        if(e.Poison>0) e.Poison--;
        if(e.Bleed>0) e.Bleed--;
        if(tick>0)
        {
            Damage=tick;
            e.Hp=Math.Max(0,e.Hp-tick);
            Hit?.Invoke(true);
        }
        if(e.Stunned || e.Hp==0)
        {
            Result=e.Hp==0?"YIKILDI":e.Broken?"DURUŞ KIRILDI":"SERSEMLEDİ";
            e.Stunned=false;
            e.Frozen=false;
            Begin(Phase.Stagger);
            return;
        }
        if(e.Broken) { e.Broken=false; e.BreakAge=0; e.Posture=e.Guard; }
        index=0;
        pattern=AttackPatterns.Roll(Round,pattern);
        var context=new AttackContext(Round,pattern,TargetIndex,e,Foes);
        (FoeHealed,FoeHealing)=e.Plan.Support(context);
        sequence=e.Plan.Next(context);
        if(e.Frozen)
        {
            sequence=(Swing[])sequence.Clone();
            sequence[0]=sequence[0] with { Hold=sequence[0].Hold+.35f };
            e.Frozen=false;
        }
        PrepareSwing();
    }

    /// <summary>
    /// Düşmana hasar verir ve duruşunu azaltır. Duruşu sıfırlanan düşman kırılır ve sersemler. Kırık düşman %50 fazla hasar alır.
    /// Avcı izi taşıyan düşman %25 fazla hasar alır ve her darbede bir iz silinir.
    /// </summary>
    void Hurt(Opponent enemy,int amount,int pressure)
    {
        if(enemy.Broken) amount=amount*3/2;
        if(enemy.Marked>0) { amount=amount*5/4; enemy.Marked--; }
        enemy.LastDamage=amount;
        enemy.Hp=Math.Max(0,enemy.Hp-amount);
        if(enemy.Broken || enemy.Hp==0) return;
        enemy.Posture=Math.Max(0,enemy.Posture-pressure);
        if(enemy.Posture==0) enemy.Broken=enemy.Stunned=true;
    }

    /// <summary>
    /// Oyuncunun vuruşunu hedefe (alan saldırısında bütün düşmanlara) uygular ve ek etkileri ekler.
    /// Strategy deseni: ek etkileri oynayan üyenin kiti uygular (şövalyede kılıcın WeaponEffect'i), karakter türü kontrol edilmez.
    /// </summary>
    void ResolveAttack()
    {
        foreach(var enemy in Foes)
        {
            enemy.LastDamage=0;
            if(enemy.Hp==0 || enemy!=Foe && !Area) continue;
            int amount=enemy==Foe?Damage:Damage*(Move==Move.Fury?75:50)/100;
            Hurt(enemy,amount,Move==Move.Heavy?(perfectStrike?28:16):Move==Move.Fury?18:9);
            if(enemy.Hp==0) continue;
            acting.Kit.OnHit(this,acting,enemy,Move,perfectStrike,Hits==Beats);
        }
        Damage=Foe.LastDamage;
    }
}
