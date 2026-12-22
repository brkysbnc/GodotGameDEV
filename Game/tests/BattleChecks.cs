using System;
using System.IO;
using System.Linq;

/// <summary>Savaş kurallarının testleri. Godot'u "-- test" argümanıyla açınca çalışır.</summary>
public static class BattleChecks
{
    /// <summary>Koşul sağlanmazsa testi verilen sebeple düşürür.</summary>
    static void Check(bool pass, string reason)
    {
        if (!pass) throw new Exception(reason);
    }

    /// <summary>Testlerde bir ağır vuruş veya seriyi kusursuz zamanlamayla yapar.</summary>
    static void Attack(Battle b, bool chain=false)
    {
        b.Select(chain ? Move.Chain : Move.Heavy);
        if (chain)
            for(int i=0;i<b.Beats;i++) { b.Tick(b.Pace); b.Input(false,false); }
        else { b.Tick(b.Target); b.Input(false,true); }
        b.Tick(.55f);
        b.Tick(.8f);
    }

    /// <summary>Grup savaşı, sıra, hedef ve durum etkisi testleri.</summary>
    static void Tactics()
    {
        var team=new Progress { MageJoined=true, Mage=new Member { Level=3, Stats=[0,0,0,0,0,3] } };
        var raid=new Battle(team,Encounter.Raid);
        Check(raid.Order.SequenceEqual(new[]{1,0,3,4,2}),"Initiative includes fast enemies");
        raid.Aim(1);
        Attack(raid);
        Check(raid.Order.SequenceEqual(new[]{0,4,2,3}) && raid.Foes[1].Frozen,"Frost delays a pending enemy");
        raid.Select(Move.Heavy);
        raid.Aim(2);
        Check(raid.Mark==1,"Lock target during input");
        raid.Tick(raid.Target);
        raid.Input(false,true);
        raid.Tick(1.4f);
        Check(raid.Spellcaster && raid.TargetIndex==2 && raid.Mark==1,"Attacker separate from marked target");

        var patrol=new Battle(new Progress { MageJoined=true, Equipped=Sword.Bone },Encounter.Patrol);
        patrol.Aim(1);
        patrol.Foe.Hp=1;
        Attack(patrol,true);
        Check(!patrol.Won && patrol.Casting && patrol.Mark==0 && patrol.Order.SequenceEqual(new[]{1,2}),"Remove killed unit from order");
        patrol.Cycle(1);
        Check(patrol.Mark==0,"Cannot target downed unit");
        Attack(patrol,true);
        Check(patrol.Turn==Fighter.Enemy && patrol.TargetIndex==0,"Live enemy acts");
        var bleed=new Battle(new Progress { Equipped=Sword.Steel });
        Attack(bleed,true);
        Check(bleed.Foe.Bleed==1 && bleed.EnemyHp==Battle.MaxEnemy-bleed.Foe.LastDamage-8,"Bleed tick");

        var poison=new Battle(new Progress { MageJoined=true, VenomStaff=true });
        Attack(poison);
        Attack(poison);
        Check(poison.Foe.Poison==2 && poison.Damage==13,"Poison based on maximum HP");
        var broken=new Battle();
        broken.Foe.Posture=20;
        Attack(broken);
        Check(broken.Foe.Broken && broken.Phase==Phase.Stagger,"Break denies action");
        broken.Tick(.8f);
        Attack(broken);
        Check(broken.Foe.LastDamage==54 && broken.Foe.Posture==broken.Foe.Guard && !broken.Foe.Broken,"Break bonus and recovery");
        var burn=new Battle(new Progress { Equipped=Sword.Ember }) {EnemyHp=67};
        Attack(burn);
        Check(burn.Phase==Phase.Stagger && burn.EnemyHp==0,"Burn prevents attack");
        burn.Tick(.8f);
        Check(burn.Won && burn.Hero.Gold==burn.GoldEarned,"Burn victory rewarded");
    }

    /// <summary>Üç kişilik parti: Sylvaine'in sırası, alan serisi, iz etkisi ve kaydı.</summary>
    static void Hunter()
    {
        var team=new Progress { MageJoined=true };
        team.RecruitHunter();
        var hunt=new Battle(team,Encounter.Patrol);
        Check(hunt.Party.Length==3 && hunt.Turn==Fighter.Hunter && hunt.Order[0]==2,"Fastest hunter acts first");
        Check(hunt.Order.SequenceEqual(new[]{2,0,4,1,3}),"Three-member initiative");
        Attack(hunt);
        Check(hunt.Foes[0].Marked==HunterKit.MarkOnPerfect && hunt.Foes[0].LastDamage==46,"Perfect arrow marks the target");
        Check(hunt.Turn==Fighter.Knight && hunt.Member(Fighter.Hunter).Rage==16 && hunt.Rage==0,"Hunter rage is separate");
        Attack(hunt);
        Check(hunt.Foes[0].Marked==HunterKit.MarkOnPerfect-1 && hunt.Foes[0].LastDamage==45,"Mark adds a quarter and fades");
        var rain=new Battle(team,Encounter.Raid);
        Attack(rain,true);
        Check(Array.TrueForAll(rain.Foes,e=>e.LastDamage>0) && rain.Healing==0,"Arrow rain hits every enemy");
        var pinned=new Battle(team,Encounter.Patrol);
        pinned.Member(Fighter.Hunter).Rage=Battle.MaxRage;
        pinned.Select(Move.Fury);
        pinned.Tick(.55f);
        Check(Array.TrueForAll(pinned.Foes,e=>e.Marked==HunterKit.MarkOnFury),"Hunter's snare marks everyone");
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            team.Hunter.Spend(Stat.Speed);
            SaveGame.Store(path,new Progress { HunterJoined=true, Hunter=new Member { Level=2, Stats=[0,0,0,0,0,1] } });
            var saved=SaveGame.Load(path);
            Check(saved.HunterJoined && saved.Hunter.Stats[5]==1 && new Battle(saved).Member(Fighter.Hunter)!=null,"Hunter saved");
            File.WriteAllText(path,"""{"Level":3,"Xp":5,"Gold":1,"Stats":[0,0,0,0,0,0],"Loot":[0,0,0,0],"HunterJoined":true}""");
            Check(SaveGame.Load(path).Hunter.Level==3,"Hunter starts at the knight's level");
        }
        finally { File.Delete(path); }
    }

    /// <summary>Bir savaşı bütün düşmanları bir canda bırakıp alan saldırısıyla kazanır.</summary>
    static void Sweep(Battle b)
    {
        for(int i=0;i<40 && b.Phase!=Phase.Choose;i++) b.Tick(.5f);
        foreach(var e in b.Foes) e.Hp=1;
        b.Current.Rage=Battle.MaxRage;
        b.Select(Move.Fury);
        b.Tick(.55f);
        b.Tick(.8f);
    }

    /// <summary>Sisli Orman: bölge kilitleri, Observer ile ilerleme, Sylvaine'in katılması ve şifacı mantar.</summary>
    static void Mistwood()
    {
        var hero=new Progress();
        var campaign=new Campaign(hero);
        var trail=Array.Find(Campaign.Regions,r=>r.Encounter==Encounter.Trail);
        var grove=Array.Find(Campaign.Regions,r=>r.Encounter==Encounter.Grove);
        var snare=Array.Find(Campaign.Regions,r=>r.Encounter==Encounter.Snare);
        Check(!campaign.Unlocked(Chapter.Mistwood) && !campaign.IsOpen(trail),"Forest needs Isolde");
        hero.Recruit();
        Check(campaign.IsOpen(trail) && !campaign.IsOpen(grove),"Trail first");
        Check(Campaign.Of(Chapter.Mistwood).Length==3 && hero.Cleared.Length==0,"Three forest regions");
        var won=new Battle(hero,Encounter.Trail);
        campaign.Track(won);
        Sweep(won);
        Check(won.Won && hero.Cleared.SequenceEqual(new[]{Encounter.Trail}) && campaign.IsOpen(grove) && campaign.Joined==null,"Victory opens the grove");

        var grovefight=new Battle(hero,Encounter.Grove);
        var shroom=grovefight.Foes[1];
        Check(shroom.Plan is HealerPlan && grovefight.Order.Last()==3,"Slow healer acts last");
        grovefight.Foes[0].Hp=50;
        var plan=(HealerPlan)shroom.Plan;
        var (target,amount)=plan.Support(new AttackContext(1,0,1,shroom,grovefight.Foes));
        Check(target==grovefight.Foes[0] && amount==HealerPlan.Heal && target.Hp==80,"Healer mends the weakest ally");
        target.Hp=target.MaxHp*3/4;
        Check(plan.Support(new AttackContext(1,0,1,shroom,grovefight.Foes)).Amount==0,"Healer only mends the badly hurt");
        campaign.Track(grovefight);
        Sweep(grovefight);
        Check(campaign.IsOpen(snare) && !hero.HunterJoined,"Snare opens");
        var rescue=new Battle(hero,Encounter.Snare);
        Check(rescue.Party.Length==2 && rescue.Foes.Length==3,"Sylvaine is captive during the rescue");
        campaign.Track(rescue);
        Sweep(rescue);
        Check(hero.HunterJoined && campaign.Joined==Fighter.Hunter && new Battle(hero).Party.Length==3,"Sylvaine joins after the rescue");
        var again=new Battle(hero,Encounter.Snare);
        campaign.Track(again);
        Sweep(again);
        Check(campaign.Joined==null && hero.Cleared.Length==3,"No duplicate recruit or clear");
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            SaveGame.Store(path,hero);
            var saved=SaveGame.Load(path);
            Check(saved.Cleared.SequenceEqual(hero.Cleared) && saved.HunterJoined,"Campaign progress saved");
            saved.Cleared=[Encounter.Trail,Encounter.Trail];
            SaveGame.Store(path,saved);
            try { SaveGame.Load(path); throw new Exception("Duplicate clear accepted"); }
            catch(InvalidDataException) {}
        }
        finally { File.Delete(path); }
    }

    /// <summary>Dört kişilik parti: Kaelen'in sırası, karşı vuruş bonusu (Decorator halkası), seri öfkesi ve kaydı.</summary>
    static void Warrior()
    {
        var team=new Progress { MageJoined=true };
        team.RecruitHunter();
        team.RecruitWarrior();
        var duel=new Battle(team,Encounter.Patrol);
        Check(duel.Party.Length==4 && duel.Turn==Fighter.Warrior && duel.Order[0]==3,"Kaelen is the fastest");
        var kaelen=duel.Member(Fighter.Warrior);
        Check(kaelen.MaxHp==92 && kaelen.Hp==92,"Kaelen's health");
        Check(kaelen.Kit.Outgoing(kaelen,18,false,false)==20 && kaelen.Kit.Outgoing(kaelen,18,true,false)==30,"Counter adds half");
        Attack(duel,true);
        Check(kaelen.Rage==16+WarriorKit.ChainRage && duel.Turn!=Fighter.Warrior,"Chain feeds Kaelen's rage");
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            File.WriteAllText(path,"""{"Level":4,"Xp":5,"Gold":1,"Stats":[0,0,0,0,0,0],"Loot":[0,0,0,0],"WarriorJoined":true}""");
            var saved=SaveGame.Load(path);
            Check(saved.Warrior.Level==4 && new Battle(saved).Member(Fighter.Warrior)!=null,"Kaelen saved at the knight's level");
            File.WriteAllText(path,"""{"Level":4,"Xp":5,"Gold":1,"Stats":[0,0,0,0,0,0],"Loot":[0,0,0,0],"Warrior":{"Level":2,"Xp":0,"Stats":[0,0,0,0,0,0]}}""");
            try { SaveGame.Load(path); throw new Exception("Unjoined warrior accepted"); }
            catch(InvalidDataException) {}
        }
        finally { File.Delete(path); }
    }

    /// <summary>Kral'ın Yolu: yol ayrımı (önce yan yol, Kaelen katılınca ana yol), Kral'ın defteri ve hikâyenin sonu.</summary>
    static void Palace()
    {
        var hero=new Progress();
        hero.Recruit();
        var campaign=new Campaign(hero);
        Region Of(Encounter e) => Array.Find(Campaign.Regions,r=>r.Encounter==e);
        Check(!campaign.Unlocked(Chapter.Palace),"Palace road needs Sylvaine");
        hero.RecruitHunter();
        Check(Campaign.Of(Chapter.Palace).Length==4,"Four palace regions");
        Check(campaign.IsOpen(Of(Encounter.Cells)) && !campaign.IsOpen(Of(Encounter.Keep)) && !campaign.IsOpen(Of(Encounter.Gate)),"Only the side road is open");
        foreach(var where in new[]{Encounter.Cells,Encounter.Keep})
        {
            var fight=new Battle(hero,where);
            Check(fight.Party.Length==3,"Three members before Kaelen");
            campaign.Track(fight);
            Sweep(fight);
            Check(fight.Won,where+" won");
        }
        Check(hero.WarriorJoined && campaign.Joined==Fighter.Warrior && campaign.IsOpen(Of(Encounter.Gate)) && !campaign.IsOpen(Of(Encounter.Throne)),"Kaelen opens the main road");
        var gate=new Battle(hero,Encounter.Gate);
        Check(gate.Party.Length==4,"Four members at the gate");
        campaign.Track(gate);
        Sweep(gate);
        Check(campaign.IsOpen(Of(Encounter.Throne)) && !campaign.Finale,"Gate opens the throne room");
        var throne=new Battle(hero,Encounter.Throne);
        var king=throne.Foes[0];
        Check(throne.Royal && king.Plan is KingPlan && king.Look==Creature.King,"The king waits");
        var plan=(KingPlan)king.Plan;
        Check(plan.Support(new AttackContext(1,0,0,king,throne.Foes)).Amount==0,"No ledger at full health");
        king.Hp=king.MaxHp/2;
        var (target,amount)=plan.Support(new AttackContext(2,0,0,king,throne.Foes));
        Check(target==king && amount==KingPlan.Ledger && king.Rallied,"The king reads the ledger once");
        king.Hp=king.MaxHp/4;
        Check(plan.Support(new AttackContext(3,0,0,king,throne.Foes)).Amount==0,"Ledger is read only once");
        Check(plan.Next(new AttackContext(3,0,0,king,throne.Foes))==AttackPatterns.Verdict[2],"Verdict series below half");
        campaign.Track(throne);
        Sweep(throne);
        Check(throne.Won && campaign.Finale && throne.Reward==null,"Finale");
    }

    /// <summary>Bütün testleri çalıştırır.</summary>
    public static void Run()
    {
        RelicPreview.CheckSwing();
        Tactics();
        Hunter();
        Mistwood();
        Warrior();
        Palace();
        var b = new Battle();
        int events=0;
        b.Hit += _ => events++;
        b.Select(Move.Fury);
        Check(b.Phase==Phase.Choose,"Empty rage");
        Attack(b);
        Check(b.EnemyHp==Battle.MaxEnemy-36 && events==1 && b.Phase==Phase.Enemy,"Charge");
        b.Tick(b.Impact-.06f);
        b.Input(true,false);
        b.Tick(.1f);
        Check(b.Hp==100 && b.EnemyHp==Battle.MaxEnemy-54 && events==2,"Parry");
        b.Tick(1.1f);
        Attack(b,true);
        Check(b.EnemyHp==Battle.MaxEnemy-99 && b.Swing.Hold>.4f,"Combo and delayed attack");
        b.Tick(b.Impact-.19f);
        b.Input(false,false);
        b.Tick(.22f);
        Check(b.Move==Move.Dodge && b.Hp==100,"Dodge");
        b.Tick(1.1f);
        Attack(b);
        b.Tick(b.Impact-.2f);
        b.Input(true,false);
        b.Tick(.15f);
        b.Input(true,false);
        b.Tick(.2f);
        Check(b.Hp<100 && b.Rage==100 && b.Continues,"Early parry lockout");
        int hp=b.Hp;
        b.Tick(.32f);
        b.Tick(b.Impact-.08f);
        b.Input(true,false);
        b.Tick(.12f);
        b.Tick(.32f);
        b.Tick(b.Impact+.11f);
        Check(b.Hp<hp && events==8 && !b.Continues,"Separate defense per hit");
        b.Tick(1.1f);
        b.Select(Move.Fury);
        b.Tick(1.4f);
        Check(b.Rage==0 && b.Swing.Feint,"Fury and feint");
        b.Tick(b.Impact-.4f);
        b.Input(true,false);
        Check(b.Move==Move.Miss && events==9,"Feint cannot be parried");
        b.Tick(.55f);
        Check(b.Hp<hp && events==10,"Real strike after feint");
        var four=new Battle { Round=5 };
        int strikes=0;
        four.Hit += _=>strikes++;
        Attack(four);
        for(int i=0;i<4;i++)
        {
            four.Tick(four.Impact-.05f);
            four.Input(i%2==0,false);
            four.Tick(.1f);
            four.Tick(i==3 ? 1.1f : .32f);
        }
        Check(four.Hp==100 && strikes==5 && four.Round==6,"Four defended hits");
        var win=new Battle {Round=3, EnemyHp=37};
        Attack(win);
        win.Tick(win.Impact-.05f);
        win.Input(true,false);
        win.Tick(.1f);
        win.Tick(1.1f);
        Check(win.Phase==Phase.End && win.EnemyHp==0,"Lethal parry stops combo");
        var hero=win.Hero;
        win.Tick(5);
        Check(hero.Level==2 && hero.Xp==20 && hero.Points==3 && win.LevelUp,"First level and XP carry");
        Check(win.Rank=="S" && hero.Gold==59 && hero.Loot.Sum()==1 && hero.Loot[(int)win.Drop]==1,"Single S reward");
        Check(hero.Spend(Stat.Strength) && hero.Spend(Stat.Vitality) && hero.Spend(Stat.Mastery)
            && !hero.Spend(Stat.Luck) && hero.Points==0,"Three stat points");
        Check(hero.AttackDamage(100,false,false)==103 && hero.AttackDamage(100,true,false)==105
            && hero.AttackDamage(100,true,true)==158 && new Battle(hero).Hp==108,"Stat effects");
        var capped=new Progress {Level=25, Stats=new[]{0,0,25,0,40,0}};
        Check(capped.Incoming(100)==50 && !capped.Spend(Stat.Endurance) && !capped.Spend(Stat.Luck),"Caps");
        var loss=new Battle(hero) {Round=5, Hp=1};
        Attack(loss);
        loss.Tick(loss.Impact+.1f);
        loss.Tick(1.1f);
        Check(loss.Phase==Phase.End && loss.Hp==0,"Lethal hit stops combo");
        Check(hero.Level==2 && hero.Gold==59 && hero.Xp==20 && hero.Loot.Sum()==1
            && hero.Stats.SequenceEqual(new[]{1,1,0,1,0,0}),"No loss on defeat");
        var shopper=new Progress {Gold=54};
        Check(!shopper.Buy(Sword.Steel) && !shopper.Equip(Sword.Steel) && !shopper.Buy(Sword.Ember),"Locked equipment");
        shopper.Gold=200;
        Check(shopper.Buy(Sword.Steel) && !shopper.Buy(Sword.Steel) && shopper.Gold==145 && shopper.Equip(Sword.Steel),"One purchase");
        var steel=new Battle(shopper);
        Attack(steel,true);
        Check(steel.Hits==2 && shopper.AttackDamage(18,true,false)==24,"Steel combo / passive");
        Check(shopper.Buy(Sword.Moon) && shopper.Equip(Sword.Moon) && shopper.Gold==0,"Exact price");
        var moon=new Battle(shopper,Encounter.Vault);
        Attack(moon,true);
        Check(moon.Hits==4 && moon.Rage==36 && moon.Swing.Feint && moon.EnemyMax==440,"Moon combo / boss");
        moon.Hp=1;
        moon.Tick(moon.Impact+.11f);
        moon.Tick(1.1f);
        Check(moon.Phase==Phase.End && shopper.Gold==0 && !shopper.Equip(Sword.Ember) && shopper.Owned.Length==3,"No reward or loss on defeat");
        Check(win.Reward==Sword.Bone && hero.Equip(Sword.Bone),"First cemetery reward");
        var bone=new Battle(hero) {Hp=100};
        Attack(bone);
        bone.Tick(bone.Impact-.04f);
        bone.Input(true,false);
        bone.Tick(.05f);
        Check(bone.Hp==104,"Bone passive");
        var boss=new Battle(shopper,Encounter.Vault) {EnemyHp=1};
        Attack(boss);
        Check(boss.Reward==Sword.Ember && shopper.Equip(Sword.Ember),"Guaranteed relic");
        var fire=new Battle(shopper,Encounter.Vault) {EnemyHp=1};
        Attack(fire);
        Check(fire.Damage==66 && fire.Reward==null && shopper.Owned.Length==4,"Fire bonus and no duplicate unlock");
        foreach(var sword in Enum.GetValues<Sword>())
        {
            var equipped=new Progress {Level=2, Stats=new[]{3,0,0,0,0,0}, Equipped=sword};
            var trial=new Battle(equipped);
            Attack(trial);
            Check(trial.Foe.LastDamage==equipped.PerfectHeavy && trial.EnemyHp==trial.EnemyMax-equipped.PerfectHeavy-(sword==Sword.Ember?9:0),"Damage preview for "+sword);
        }
        var crossing=new Battle(null,Encounter.Vault) { EnemyHp=266 };
        Attack(crossing);
        Check(!crossing.Enraged && crossing.Swing.Feint,"First phase");
        crossing.Tick(crossing.Impact-.04f);
        crossing.Input(true,false);
        crossing.Tick(.05f);
        Check(crossing.Enraged && !crossing.Continues,"Threshold parry cannot extend a series");
        crossing.Tick(1.1f);
        Attack(crossing);
        Check(crossing.Round==2 && crossing.Continues && crossing.Swing.Hold>.4f,"New boss series");
        var late=new Battle(null,Encounter.Vault) {EnemyHp=200};
        Attack(late);
        late.Tick(late.Impact+.1f);
        late.Tick(.32f);
        Check(late.Phase==Phase.Enemy && late.Swing.Feint && !late.Continues,"Second hit feint");
        var rescue=new Progress();
        Check(!rescue.TowerOpen && !new Battle(rescue).HasMage,"No early recruitment");
        rescue.Unlock(Sword.Bone);
        Check(rescue.TowerOpen,"Tower opens");
        var attempt=new Battle(rescue,Encounter.Tower) { Hp=1 };
        Attack(attempt);
        attempt.Tick(attempt.Impact+.1f);
        attempt.Tick(1.1f);
        Check(attempt.Hp==0 && !rescue.MageJoined,"No rescue on loss");
        var rescueWin=new Battle(rescue,Encounter.Tower) { EnemyHp=1 };
        Attack(rescueWin);
        Check(rescueWin.Recruited && rescue.MageJoined && rescueWin.Reward==null,"First rescue");
        var repeat=new Battle(rescue,Encounter.Tower) { EnemyHp=1 };
        Attack(repeat);
        Check(!repeat.Recruited && rescue.Owned.Length==2,"No duplicate mage");
        var party=new Battle(rescue) { Hp=60 };
        Check(party.HasMage && !party.Casting && !rescueWin.HasMage,"Party joins next battle");
        Attack(party);
        Check(party.Casting && party.Phase==Phase.Choose && party.Beats==2 && party.Round==1,"Knight then Isolde");
        Check(party.KnightRage==16 && party.Rage==0,"Separate rage");
        Attack(party,true);
        Check(party.Hp==78 && party.MageRage==16 && party.Phase==Phase.Enemy && !party.MageTarget,"Heal then enemy");
        party.Tick(party.Impact+.1f);
        party.Tick(1.1f);
        Check(party.Turn==Fighter.Knight && party.Round==2 && party.Hp==57 && party.MageHp==party.MageMaxHp,"Knight targeted");
        Attack(party);
        Attack(party);
        Check(party.MageTarget && party.Phase==Phase.Enemy,"Enemy targets Isolde");
        party.Tick(party.Impact+.1f);
        party.Tick(1.1f);
        Check(party.MageHp==party.MageMaxHp-26 && party.Hp==57 && party.Round==3,"Independent health");
        var lastMage=new Battle(rescue) { Hp=1 };
        Attack(lastMage);
        Attack(lastMage);
        lastMage.Tick(lastMage.Impact+.1f);
        lastMage.Tick(1.1f);
        Check(lastMage.Hp==0 && lastMage.Casting && lastMage.Phase==Phase.Choose,"Knight down, mage continues");
        lastMage.MageHp=10;
        Attack(lastMage,true);
        Check(lastMage.MageHp==28 && lastMage.Hp==0 && lastMage.MageTarget,"Living mage self-heals");
        int gold=rescue.Gold;
        lastMage.EnemyHp=1;
        lastMage.Tick(lastMage.Impact);
        lastMage.Input(true,false);
        lastMage.Tick(.01f);
        lastMage.Tick(1.1f);
        lastMage.Tick(2);
        Check(lastMage.Won && lastMage.GoldEarned>0 && rescue.Gold==gold+lastMage.GoldEarned,"Mage parry wins once");
        var lastKnight=new Battle(rescue) { Round=2, MageHp=1 };
        Attack(lastKnight);
        Attack(lastKnight);
        lastKnight.Tick(lastKnight.Impact+.1f);
        lastKnight.Tick(1.1f);
        Check(lastKnight.MageHp==0 && lastKnight.Turn==Fighter.Knight,"Isolde down");
        lastKnight.Hp=1;
        Attack(lastKnight);
        Check(lastKnight.Phase==Phase.Enemy && !lastKnight.MageTarget,"Skip fallen Isolde");
        gold=rescue.Gold;
        lastKnight.Tick(lastKnight.Impact+.1f);
        lastKnight.Tick(1.1f);
        Check(lastKnight.Phase==Phase.End && !lastKnight.Won && rescue.Gold==gold,"Party wiped");
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            Check(SaveGame.Load(path).Level==1,"Fresh start");
            File.WriteAllText(path,"""{"Level":5,"Xp":160,"Gold":447,"Stats":[0,0,0,9,0],"Loot":[4,4,0,0]}""");
            var old=SaveGame.Load(path);
            Check(old.Weapon==Gear.Get(Sword.Oath) && old.Gold==447 && old.Stats[3]==9 && old.Loot.Sum()==8,"Legacy save");
            Check(old.Stats.Length==6 && old.Stats[5]==0,"Migrate speed");
            File.WriteAllText(path,"""{"Level":4,"Xp":5,"Gold":1,"Stats":[0,0,0,9,0],"Loot":[1,1,0,0],"MageJoined":true}""");
            var legacy=SaveGame.Load(path);
            Check(legacy.Mage.Level==4 && legacy.Mage.Points==9 && legacy.Points==0,"Migrate party");
            legacy.Mage.Spend(Stat.Speed);
            legacy.VenomStaff=true;
            SaveGame.Store(path,legacy);
            var partySave=SaveGame.Load(path);
            Check(File.ReadAllText(path).Contains("\"Nera\":"),"Mage keeps its old save key");
            File.WriteAllText(path,"""{"Level":2,"Xp":0,"Gold":0,"Stats":[0,0,0,0,0,0],"Loot":[0,0,0,0],"MageJoined":true,"Nera":{"Level":2,"Xp":7,"Stats":[0,0,0,0,0,1]}}""");
            var named=SaveGame.Load(path);
            Check(named.Mage.Xp==7 && named.Mage.Stats[5]==1,"Old saves keep Isolde's progress");
            SaveGame.Store(path,partySave);
            Check(partySave.Mage.Stats[5]==1 && partySave.Stats[5]==0 && partySave.VenomStaff,"Staff and speed saved independently");
            SaveGame.Store(path,rescue);
            Check(new Battle(SaveGame.Load(path)).HasMage,"Saved party");
            SaveGame.Store(path,shopper);
            var restored=SaveGame.Load(path);
            Check(restored.Equipped==Sword.Ember && restored.Owned.SequenceEqual(shopper.Owned),"Equipped sword persists");
            restored.Equipped= (Sword)999;
            SaveGame.Store(path,restored);
            try { SaveGame.Load(path); throw new Exception("Invalid sword accepted"); }
            catch(InvalidDataException) {}
            SaveGame.Store(path,hero);
            hero.Award(45);
            hero.Award(45);
            SaveGame.Store(path,hero);
            var loaded=SaveGame.Load(path);
            Check(loaded.Level==3 && loaded.Points==3 && loaded.Xp==110 && loaded.NextXp==225
                && loaded.Gold==149 && loaded.Stats.SequenceEqual(hero.Stats) && loaded.Loot.SequenceEqual(hero.Loot),"Saved progression");
            loaded.Stats[0]=99;
            SaveGame.Store(path,loaded);
            try { SaveGame.Load(path); throw new Exception("Overspent save accepted"); }
            catch(InvalidDataException) {}
        }
        finally { File.Delete(path); }
    }
}
