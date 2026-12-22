using System;
using System.Linq;

/// <summary>Seferin bölümleri. Her bölümün kendi harita sayfası vardır.</summary>
public enum Chapter { AshPass, Mistwood, Palace }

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
        // Bölüm 3: yol ayrımı. Önce yalnızca yan yol (zindan) açıktır. Kaelen kurtarılınca ana yol açılır.
        new(Chapter.Palace, Encounter.Cells, "Zindan Yolu", "cave solid", 455, 250, 118, -1, null,
            "Yan yol   /   Zindancılar   /   135 altın"),
        new(Chapter.Palace, Encounter.Keep, "Kara Zindan", "watchtower solid", 745, 222, 140, 6, Encounter.Cells,
            "Yan yol   /   Zindan muhafızları   /   135 altın"),
        new(Chapter.Palace, Encounter.Gate, "Saray Kapısı", "village solid", 610, 392, 128, -1, Encounter.Keep,
            "Ana yol   /   Kraliyet muhafızları   /   135 altın"),
        new(Chapter.Palace, Encounter.Throne, "Taht Salonu", "boss", 1035, 318, 120, 8, Encounter.Gate,
            "Ana yol   /   Kral ve muhafızı   /   90 altın"),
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

    /// <summary>Bölüm 3'e ilk girişte (Zindan Yolu öncesi) gösterilen satırlar.</summary>
    public static readonly Line[] PalaceIntro =
    {
        new(Fighter.Hunter, "Yol burada ikiye ayrılıyor. Saray sağda, zindan solda."),
        new(Fighter.Hunter, "Kral'ın eski muhafız komutanı Kaelen, Kara Zindan'da zincirli."),
        new(Fighter.Knight, "Önce onu kurtaralım. Kral'ın karşısına dört kişi çıkacağız."),
    };

    /// <summary>Kara Zindan'a girmeden önce gösterilen satırlar.</summary>
    public static readonly Line[] KeepGate =
    {
        new(Fighter.Warrior, "Deftere ilk yazılan isim benimkiydi, ama ölmedim."),
        new(Fighter.Warrior, "Kral bunu affetmedi. Beni buraya zincirletti."),
        new(Fighter.Warrior, "Zincirlerimi kırın, kılıcım sizindir."),
    };

    /// <summary>Taht Salonu'na girmeden önce gösterilen satırlar. Konuşan Kral'dır (Fighter.Enemy).</summary>
    public static readonly Line[] ThroneGate =
    {
        new(Fighter.Enemy, "Demek defterden kaçanlar sizsiniz."),
        new(Fighter.Enemy, "Her isim bir yemin, her yemin benim."),
        new(Fighter.Knight, "Yeminimizi kendimiz yazarız. Defterin son sayfası bu."),
    };

    /// <summary>Kral yenilince sonuç ekranında gösterilen kapanış satırı.</summary>
    public const string Epilogue = "Kral düştü, defter yandı. Kara Yemin bozuldu.";

    public readonly Progress Hero;
    /// <summary>Son savaşın zaferiyle ekibe katılan üye (yoksa null). Sonuç ekranı bunu gösterir.</summary>
    public Fighter? Joined { get; private set; }

    public Campaign(Progress hero) => Hero = hero;

    /// <summary>Bir bölümün bölgelerini tablo sırasıyla döndürür.</summary>
    public static Region[] Of(Chapter chapter) => Array.FindAll(Regions, r => r.Chapter == chapter);

    /// <summary>Bölüm haritası açık mı? Sisli Orman'ın yolunu Isolde, saray yolunu Sylvaine bilir.</summary>
    public bool Unlocked(Chapter chapter) => chapter switch
    {
        Chapter.Mistwood => Hero.MageJoined,
        Chapter.Palace => Hero.HunterJoined,
        _ => true
    };

    /// <summary>Kral yenildi mi (hikâyenin sonu)?</summary>
    public bool Finale => Hero.Cleared.Contains(Encounter.Throne);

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
        if (battle.Location == Encounter.Keep && !Hero.WarriorJoined)
        {
            Hero.RecruitWarrior();
            Joined = Fighter.Warrior;
        }
    }
}
