// FACTORY: Bir karşılaşmadaki düşmanları tek yerde üretir. Battle hangi düşmanın hangi
// can, hız ve saldırı planıyla geldiğini bilmez. Yeni bir karşılaşma eklemek sadece bu sınıfı değiştirir.
public static class EncounterFactory
{
    static readonly IAttackPlan Melee = new MeleePlan(), Caster = new CasterPlan(), Warden = new WardenPlan(),
        Healer = new HealerPlan(), King = new KingPlan();

    /// <summary>Karşılaşmaya göre düşmanları can, hız, duruş ve saldırı planıyla (Strategy) birlikte üretir.</summary>
    public static Opponent[] Create(Encounter location) => location switch
    {
        Encounter.Vault => [new("KOR MUHAFIZI", 440, 10, 150, Warden)],
        Encounter.Tower => [new("MÜHÜRDAR", 380, 10, 118, Caster)],
        Encounter.Patrol => [new("KALKAN", 172, 9, 70, Melee), new("AKINCI", 136, 13, 60, Melee)],
        Encounter.Raid => [new("KALKAN", 188, 9, 80, Melee), new("AKINCI", 146, 13, 60, Melee),
            new("KÂHİN", 155, 11, 65, Caster)],
        // Bölüm 2: Sisli Orman. Goblinler hızlı ama kırılgan, mantar arkadaşlarını iyileştirir.
        Encounter.Trail => [new("GOBLİN", 150, 15, 55, Melee, Creature.Goblin), new("GOBLİN", 150, 15, 55, Melee, Creature.Goblin)],
        Encounter.Grove => [new("GOBLİN", 160, 15, 60, Melee, Creature.Goblin), new("MANTAR", 210, 8, 85, Healer, Creature.Mushroom)],
        Encounter.Snare => [new("GOBLİN", 165, 15, 60, Melee, Creature.Goblin), new("UÇAN GÖZ", 135, 17, 45, Melee, Creature.Eye),
            new("MANTAR", 220, 8, 90, Healer, Creature.Mushroom)],
        // Bölüm 3: Kral'ın Yolu. Yan yol zindana, ana yol saraya gider. Muhafızlar defterden kalkan ölülerdir.
        Encounter.Cells => [new("ZİNDANCI", 185, 10, 80, Melee), new("UÇAN GÖZ", 145, 17, 50, Melee, Creature.Eye),
            new("GOBLİN", 170, 15, 60, Melee, Creature.Goblin)],
        Encounter.Keep => [new("KALKAN", 205, 9, 90, Melee), new("KÂHİN", 175, 11, 70, Caster),
            new("UÇAN GÖZ", 150, 17, 50, Melee, Creature.Eye)],
        Encounter.Gate => [new("MUHAFIZ", 215, 10, 95, Melee), new("MUHAFIZ", 215, 10, 95, Melee),
            new("KÂHİN", 180, 11, 70, Caster)],
        Encounter.Throne => [new("KRAL", 760, 13, 200, King, Creature.King), new("MUHAFIZ", 225, 10, 95, Melee)],
        _ => [new("KEMİK BEKÇİSİ", Battle.MaxEnemy, 10, 135, Melee)]
    };
}
