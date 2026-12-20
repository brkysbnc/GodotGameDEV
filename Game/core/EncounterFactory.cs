// FACTORY: Bir karşılaşmadaki düşmanları tek yerde üretir. Battle hangi düşmanın hangi
// can, hız ve saldırı planıyla geldiğini bilmez. Yeni bir karşılaşma eklemek sadece bu sınıfı değiştirir.
public static class EncounterFactory
{
    static readonly IAttackPlan Melee = new MeleePlan(), Caster = new CasterPlan(), Warden = new WardenPlan();

    /// <summary>Karşılaşmaya göre düşmanları can, hız, duruş ve saldırı planıyla (Strategy) birlikte üretir.</summary>
    public static Opponent[] Create(Encounter location) => location switch
    {
        Encounter.Vault => [new("KOR MUHAFIZI", 440, 10, 150, Warden)],
        Encounter.Tower => [new("MÜHÜRDAR", 380, 10, 118, Caster)],
        Encounter.Patrol => [new("KALKAN", 172, 9, 70, Melee), new("AKINCI", 136, 13, 60, Melee)],
        Encounter.Raid => [new("KALKAN", 188, 9, 80, Melee), new("AKINCI", 146, 13, 60, Melee),
            new("KÂHİN", 155, 11, 65, Caster)],
        _ => [new("KEMİK BEKÇİSİ", Battle.MaxEnemy, 10, 135, Melee)]
    };
}
