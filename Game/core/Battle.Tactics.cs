using System;
using System.Collections.Generic;
using System.Linq;

public sealed class Opponent(string name,int hp,int speed,int guard,IAttackPlan plan)
{
    public readonly string Name=name;
    public readonly int MaxHp=hp, Speed=speed, Guard=guard;
    public readonly IAttackPlan Plan=plan;
    public bool Caster => Plan is CasterPlan;
    public int Hp=hp, Posture=guard, Burn, Bleed, Poison, LastDamage;
    public bool Frozen, Stunned, Broken;
    public float BreakAge;
    public string Effects => (Stunned && !Broken?"SERSEM  ":"")+
        (Frozen?"BUZ  ":"")+(Burn>0?$"KOR {Burn}  ":"")+
        (Bleed>0?$"KAN ×{Bleed}  ":"")+(Poison>0?$"ZEHİR {Poison}":"");
}

public sealed partial class Battle
{
    public Opponent[] Foes {get;private set;}
    public bool Group => Foes.Length>1;
    public bool Cleared => Array.TrueForAll(Foes,e=>e.Hp==0);
    public int Mark {get;private set;}
    public int TargetIndex => Turn==Fighter.Enemy?order[0]-2:Mark;
    public Opponent Foe => Foes[TargetIndex];
    public int EnemyHp { get=>Foe.Hp; set=>Foe.Hp=value; }
    public int EnemyMax => Foe.MaxHp;
    public bool Spellcaster => Foe.Caster;
    public bool Area => Move==Move.Fury || Casting && Move==Move.Chain && Hits==Beats;
    // Slots 0 and 1 are the party. Higher slots index Foes, even when another target is marked.
    readonly List<int> order=new();
    public IReadOnlyList<int> Order => order;
    bool perfectStrike;

    void SetupTeam()
    {
        Foes=EncounterFactory.Create(Location);
        BuildOrder();
        StartTurn();
    }

    public bool Alive(int slot) => slot switch { 0=>Hp>0,1=>MageHp>0,_=>Foes[slot-2].Hp>0 };
    public int Speed(int slot) => slot switch {
        0=>14+Hero.Stats[(int)Stat.Speed],1=>12+Hero.Nera.Stats[(int)Stat.Speed],
        _=>Foes[slot-2].Frozen?0:Foes[slot-2].Speed };
    public bool MageLeadsNext()
    {
        for(int i=1;i<order.Count;i++)
        {
            int slot=order[i];
            if(Alive(slot)) return slot==1 || slot>=2 && TargetOf(slot-2)==Fighter.Nera;
        }
        return MageHp>0 && (Hp==0 || Speed(1)>Speed(0));
    }

    void BuildOrder()
    {
        order.AddRange(Enumerable.Range(0,2+Foes.Length).Where(Alive).OrderByDescending(Speed));
    }

    public void Aim(int index)
    {
        if(Phase==Phase.Choose && (uint)index<Foes.Length && Foes[index].Hp>0) Mark=index;
    }
    public void Cycle(int direction)
    {
        for(int i=1;i<=Foes.Length;i++)
        {
            int next=(Mark+direction*i+Foes.Length)%Foes.Length;
            if(Foes[next].Hp>0) { Aim(next); return; }
        }
    }

    void Advance()
    {
        if(Cleared || Hp==0 && MageHp==0) { Finish(); return; }
        order.RemoveAt(0);
        order.RemoveAll(slot=>!Alive(slot));
        if(order.Count==0) { Round++; BuildOrder(); }
        if(Foes[Mark].Hp==0) Mark=Array.FindIndex(Foes,e=>e.Hp>0);
        StartTurn();
    }

    void StartTurn()
    {
        Turn=order[0] switch { 0=>Fighter.Knight, 1=>Fighter.Nera, _=>Fighter.Enemy };
        if(Turn!=Fighter.Enemy) { Begin(Phase.Choose); return; }
        Defender=TargetOf(TargetIndex);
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
        sequence=e.Plan.Next(new AttackContext(Round,pattern,TargetIndex,e));
        if(e.Frozen)
        {
            sequence=(Swing[])sequence.Clone();
            sequence[0]=sequence[0] with { Hold=sequence[0].Hold+.35f };
            e.Frozen=false;
        }
        PrepareSwing();
    }

    void Hurt(Opponent enemy,int amount,int pressure)
    {
        if(enemy.Broken) amount=amount*3/2;
        enemy.LastDamage=amount;
        enemy.Hp=Math.Max(0,enemy.Hp-amount);
        if(enemy.Broken || enemy.Hp==0) return;
        enemy.Posture=Math.Max(0,enemy.Posture-pressure);
        if(enemy.Posture==0) enemy.Broken=enemy.Stunned=true;
    }

    void ResolveAttack()
    {
        foreach(var enemy in Foes)
        {
            enemy.LastDamage=0;
            if(enemy.Hp==0 || enemy!=Foe && !Area) continue;
            int amount=enemy==Foe?Damage:Damage*(Move==Move.Fury?75:50)/100;
            Hurt(enemy,amount,Move==Move.Heavy?(perfectStrike?28:16):Move==Move.Fury?18:9);
            if(enemy.Hp==0) continue;
            if(Casting)
            {
                if(Move==Move.Fury) enemy.Stunned=true;
                if(Move==Move.Heavy && perfectStrike)
                {
                    if(Hero.VenomStaff) enemy.Poison=3;
                    else
                    {
                        enemy.Frozen=true;
                        int slot=TargetIndex+2;
                        if(order.Remove(slot)) order.Add(slot);
                    }
                }
            }
            else Hero.Weapon.Effect.OnHit(enemy,Move,perfectStrike,Hits==Beats);
        }
        Damage=Foe.LastDamage;
    }
}
