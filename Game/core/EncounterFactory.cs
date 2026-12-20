// FACTORY: Bir karşılaşmadaki düşmanları tek yerde üretir. Battle hangi düşmanın hangi
// can, hız ve saldırı planıyla geldiğini bilmez. Yeni bir karşılaşma eklemek sadece bu sınıfı değiştirir.
public static class EncounterFactory
{
    static readonly IAttackPlan Melee = new MeleePlan(), Caster = new CasterPlan(), Warden = new WardenPlan(),
        Healer = new HealerPlan();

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
        _ => [new("KEMİK BEKÇİSİ", Battle.MaxEnemy, 10, 135, Melee)]
    };
}
