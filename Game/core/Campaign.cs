using System;
using System.Linq;

/// <summary>Seferin bölümleri. Her bölümün kendi harita sayfası vardır.</summary>
public enum Chapter { AshPass, Mistwood }

/// <summary>
/// Haritadaki bir bölge (veri kaydı). Konum ve görsel adı sunum katmanı için saf veridir, Godot tipi içermez.
/// From: haritada yolun hangi bölgeden geldiği (-1 ise bölümün başlangıç noktasından).
/// Requires: bu bölge açılmadan önce yenilmesi gereken karşılaşma (yoksa null).
/// </summary>
public sealed record Region(Chapter Chapter, Encounter Encounter, string Name, string Stamp, float X, float Y,
    float Size, int From, Encounter? Requires, string Detail);

/// <summary>Bölüm arası diyalogdaki tek bir satır.</summary>
public readonly record struct Line(Fighter Speaker, string Text);

/// <summary>
/// Seferin ilerleyişi: hangi bölge açık, hangi zafer kimi ekibe katar.
/// OBSERVER: Battle.Finished olayını dinler. Battle hikâyeyi hiç bilmez, savaş bitince sadece haber verir.
/// Bölgeler veri tablosudur (veri güdümlü tasarım). Yeni bölge veya bölüm eklemek tabloya satır eklemektir.
/// </summary>
public sealed class Campaign
{
    public static readonly Region[] Regions =
    {
        new(Chapter.AshPass, Encounter.Cemetery, "Kül Mezarlığı", "battle", 467, 287, 85, -1, null, "Ana yol"),
        new(Chapter.AshPass, Encounter.Vault, "Kor Mahzeni", "cave solid", 753, 339, 133, 0, null, "İsteğe bağlı"),
        new(Chapter.AshPass, Encounter.Tower, "Büyücü Kulesi", "watchtower solid", 1020, 262, 154, 0, null, "Isolde"),
        new(Chapter.Mistwood, Encounter.Trail, "Goblin Patikası", "battle", 452, 318, 85, -1, null,
            "İki goblin   /   90 altın"),
        new(Chapter.Mistwood, Encounter.Grove, "Mantar Korusu", "tree4 solid", 745, 262, 120, 3, Encounter.Trail,
            "Goblin ve şifacı mantar   /   90 altın"),
        new(Chapter.Mistwood, Encounter.Snare, "Avcı Kapanı", "pine1 solid", 1040, 330, 130, 4, Encounter.Grove,
            "Goblinler ve uçan göz   /   135 altın"),
    };

    /// <summary>Bölümün ilk kez açıldığında gösterilen giriş satırları.</summary>
    public static readonly Line[] MistwoodIntro =
    {
        new(Fighter.Mage, "Saraya giden ana yolu Kral'ın adamları tutuyor."),
        new(Fighter.Mage, "Sisli Orman'ın içinden eski bir avcı patikası geçer."),
        new(Fighter.Knight, "Goblinler de o patikayı biliyor gibi."),
    };

    /// <summary>Avcı Kapanı'na girmeden önce gösterilen satırlar.</summary>
    public static readonly Line[] SnareGate =
    {
        new(Fighter.Hunter, "Ağdan kurtulursam size borçlu kalırım."),
        new(Fighter.Hunter, "Adım Sylvaine. Kral'ın avcısıydım, defteri gördüm."),
        new(Fighter.Hunter, "Saray ormanın öbür ucunda. Yolu ben gösteririm."),
    };

    public readonly Progress Hero;
    /// <summary>Son savaşın zaferiyle ekibe katılan üye (yoksa null). Sonuç ekranı bunu gösterir.</summary>
    public Fighter? Joined { get; private set; }

    public Campaign(Progress hero) => Hero = hero;

    /// <summary>Bir bölümün bölgelerini tablo sırasıyla döndürür.</summary>
    public static Region[] Of(Chapter chapter) => Array.FindAll(Regions, r => r.Chapter == chapter);

    /// <summary>Bölüm haritası açık mı? Sisli Orman'ın yolunu Isolde bilir.</summary>
    public bool Unlocked(Chapter chapter) => chapter == Chapter.AshPass || Hero.MageJoined;

    /// <summary>Bölge girilebilir mi? Önceki bölgesi yenilmemişse kilitlidir.</summary>
    public bool IsOpen(Region region) => Unlocked(region.Chapter) &&
        (region.Requires is not Encounter need || Hero.Cleared.Contains(need));

    /// <summary>
    /// Yeni savaşı dinlemeye başlar (Observer aboneliği). Duel her yeni savaşta bunu,
    /// kendi Finished aboneliğinden önce çağırır, böylece kayıt hikâyedeki değişikliği de içerir.
    /// </summary>
    public void Track(Battle battle)
    {
        Joined = null;
        battle.Finished += () => OnFinished(battle);
    }

    /// <summary>Savaş bitince çağrılır: kazanıldıysa bölgeyi yenilmiş sayar ve hikâye ödülünü verir.</summary>
    void OnFinished(Battle battle)
    {
        if (!battle.Won) return;
        Hero.MarkCleared(battle.Location);
        if (battle.Location == Encounter.Snare && !Hero.HunterJoined)
        {
            Hero.RecruitHunter();
            Joined = Fighter.Hunter;
        }
    }
}
