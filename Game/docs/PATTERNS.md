# Kara Yemin · Tasarım desenleri

Oyunun genel mimarisi için [MIMARI.md](MIMARI.md) dosyasına bak. Bu dosya, kodda kullanılan beş tasarım desenini anlatır. Desenlerin hepsi oyun mantığı katmanında (`core/`) duruyor. Tek istisna Observer'ın abone tarafı: o, sunum katmanındaki `Duel` sınıfında.

| Desen | Sınıflar | Dosya |
| --- | --- | --- |
| State | `Battle.BattleState` ve 8 alt durum | `core/Battle.States.cs` |
| Strategy (silah pasifleri) | `WeaponEffect`, `BleedingEffect`, `SentinelEffect`, `BoneEffect`, `MoonEffect`, `EmberEffect` | `core/WeaponEffect.cs` |
| Strategy (parti üyelerinin hamleleri) | `MoveKit`, `KnightKit`, `MageKit`, `HunterKit`, `WarriorKit` | `core/Party.cs` |
| Strategy (düşman yapay zekâsı) | `IAttackPlan`, `MeleePlan`, `CasterPlan`, `WardenPlan`, `HealerPlan`, `KingPlan` | `core/AttackPlan.cs` |
| Factory | `EncounterFactory`, `PartyFactory` | `core/EncounterFactory.cs`, `core/Party.cs` |
| Decorator | `IDamage`, `BaseDamage`, `DamageDecorator`, `FlatBonus`, `PercentBonus`, `CriticalHit` | `core/Damage.cs` |
| Observer | `Battle.Hit`, `Battle.Finished` olayları, `Duel` ve `Campaign` abonelikleri | `core/Battle.cs`, `core/Campaign.cs`, `Duel.cs` |

## State

**Sınıflar:** `Battle` (bağlam), soyut `BattleState`, ve her aşama için bir durum: `ChooseState`, `ChargeState`, `ComboState`, `StrikeState`, `EnemyState`, `RecoverState`, `StaggerState`, `EndState`.

**Problem:** Savaş sekiz aşamadan geçiyor. Aynı tuş, aşamaya göre bambaşka bir anlama geliyor. Ağır vuruşta SPACE'i bırakmak vuruşu yapar, seride SPACE'e basmak bir darbe ekler, düşman saldırırken SPACE kaçınmadır. Eskiden `Battle.Input` ve `Battle.Tick` içinde her aşama için `if` dalları ve büyük bir `switch` vardı. Yeni bir aşama eklemek ya da birini değiştirmek bu metotların hepsine dokunmayı gerektiriyordu.

**Çözüm:** Her aşama `Select`, `Input`, `Tick` ve `Target` metotlarını kendi sınıfında tanımlar. `Battle` sadece o anki duruma iletir:

```csharp
public void Input(bool parry, bool release) => state.Input(this, parry, release, Math.Abs(Time - Target));
public void Tick(float dt) { ... state.Tick(this, last); }
```

Durum geçişleri `Begin(Phase.X)` ile yapılır. Örneğin `EnemyState` düşman vuruşu çözülünce `Begin(Phase.Recover)` der. Durum sınıfları veri tutmaz, bütün veri `Battle`'da kalır. Bu yüzden her durumdan tek bir örnek oluşturulup paylaşılır (Flyweight benzeri). Durumlar `Battle`'ın içinde iç sınıf (nested class) olarak tanımlandı. Böylece `Battle`'ın özel alanlarına erişebiliyorlar ve dışarıya yeni bir public API açmak gerekmedi. Sunum katmanı hâlâ sadece `Phase` enum'unu okuyor (`b.Phase == Phase.Choose`), yani `Duel` tarafında hiçbir şey değişmedi.

**Kazanç:** Her aşamanın kuralları tek bir küçük sınıfta (SRP). Ör. "seçim aşaması dışında hamle seçilemez" kuralı artık bir `if` değil, `Select`'i sadece `ChooseState`'in uygulaması. Yeni bir aşama eklemek yeni bir sınıf eklemek demek (OCP).

## Strategy · Silah pasifleri

**Sınıflar:** `WeaponEffect` (varsayılan: etkisiz), `BleedingEffect` (ortak kanama davranışı), `SentinelEffect` (Nöbetçi), `BoneEffect` (Kemik Dişi), `MoonEffect` (Ay Çeliği), `EmberEffect` (Kor Yarası). Her `Gear` kaydı kendi `Effect` nesnesini taşır.

**Problem:** Kılıçların pasif etkileri kodun beş farklı yerine dağılmıştı: `Equipped == Sword.Steel` karşı vuruşta, `Equipped == Sword.Moon` seride, `Equipped == Sword.Bone` parry'de, `Equipped == Sword.Ember` hem `FireBonus`'ta hem yanma etkisinde. Yeni bir kılıç eklemek bu yerlerin hepsini bulup değiştirmeyi gerektiriyordu.

**Çözüm:** Savaş kuralları hangi kılıcın kuşanıldığını sormaz, kılıcın stratejisini çağırır:

```csharp
b.Rage = Math.Min(MaxRage, b.Rage + b.Hero.Weapon.Effect.ChainRage);   // seri bitti
Hero.Weapon.Effect.OnHit(enemy, Move, perfectStrike, Hits == Beats);     // vuruş isabet etti
```

Nöbetçi ve Kemik Dişi aynı kanama kuralını paylaştığı için bu davranış `BleedingEffect` taban sınıfında tek yerde duruyor (DRY). Her alt sınıf taban sınıfın yerine sorunsuz geçebiliyor (LSP).

**Kazanç:** Yeni kılıç = `Gear` tablosuna bir satır + bir `WeaponEffect` alt sınıfı. `Battle` ve `Progress` değişmez (OCP).

## Strategy · Parti üyelerinin hamle setleri

**Sınıflar:** `MoveKit` (soyut strateji), `KnightKit` (Aldric, Kara Şövalye), `MageKit` (Isolde), `HunterKit` (Sylvaine), `WarriorKit` (Kaelen). Savaştaki her üye bir `Ally` nesnesidir ve kendi kitini taşır.

**Problem:** `Battle` partinin tam olarak "Aldric + Isolde" olduğunu varsayıyordu. Can ve öfke `Hp`/`MageHp`, `KnightRage`/`MageRage` diye ikişer alandı, sıra slotları 0 ve 1 sabitti. Ağır vuruşun hasarı, serinin ritmi, seri bitince ne olacağı ve öfke saldırısı durum sınıflarında `b.Casting ? (Isolde) : (şövalye)` dallarıyla seçiliyordu. Üçüncü bir karakter eklemek bu dalların hepsine üçüncü bir kol eklemek demekti.

**Çözüm:** Karaktere göre değişen her kural `MoveKit`'e taşındı: taban hız, azami can, ağır vuruş zamanlaması ve hasarı, seri vuruşu, seri bitince yapılan iş, öfke saldırısı, parry iyileşmesi, hasar formülü ve vuruş etkileri. Durum sınıfları sadece sırası gelen üyenin kitini çağırır:

```csharp
var kit = b.acting.Kit;
b.Damage += kit.ChainBeat(b.acting, perfect);
if (b.Hits < b.Beats) return;
kit.OnChainComplete(b, b.acting);   // şövalye öfke kazanır, Isolde en zayıf üyeyi iyileştirir
```

Şövalyenin kiti kılıcın `WeaponEffect` stratejisine devreder, yani iki Strategy birlikte çalışır. Isolde ile Sylvaine aynı seviyeli hasar formülünü `MoveKit.LevelledDamage` içinde paylaşır (DRY, formül hâlâ Decorator zinciri).

**Kazanç:** Sylvaine bu yapıyla `Battle`'a ve durum sınıflarına dokunmadan, yeni bir `HunterKit` sınıfı olarak eklendi (OCP). Dördüncü üye Kaelen de aynı şekilde geldi: `WarriorKit` tek yeni sınıf, `Battle` ve durum sınıfları yine değişmedi. Kaelen'in karşı vuruş bonusu, kendi `Outgoing` metodunda Decorator zincirine eklenen bir `PercentBonus` halkasıdır. Refactor sırasında eski testler hiç değişmeden geçti, yani oyunun davranışı korunarak yapıldı.

## Strategy · Düşman saldırı planı

**Sınıflar:** `IAttackPlan`, `MeleePlan` (yakın dövüşçü), `CasterPlan` (büyücü), `WardenPlan` (Kor Muhafızı boss'u). Vuruş tabloları veri olarak `AttackPatterns` içinde.

**Problem:** Düşmanın bu tur hangi seriyi yapacağı tek bir iç içe üçlü ifadeyle seçiliyordu: büyücü mü, boss öfkeli mi, grup savaşı mı, normal mi. Boss'un döngüsü ve öfke eşiği de bu ifadenin içine gömülüydü.

**Çözüm:** Her düşman bir `IAttackPlan` ile oluşturulur ve sırası gelince `Battle` sadece şunu çağırır:

```csharp
sequence = e.Plan.Next(new AttackContext(Round, pattern, TargetIndex, e));
```

Boss'un "canı yarıya inince öfkelen" kuralı artık `WardenPlan`'ın içinde. `Battle.Enraged` da aynı kuralı oradan okuyor.

**Kazanç:** Yeni bir düşman davranışı yeni bir plan sınıfı olarak eklenir. `Battle` değişmez. Bunu Sisli Orman'daki şifacı mantarla yaptık: `HealerPlan`, saldırmadan önce canı %60'ın altına inen arkadaşını iyileştirir. Bunun için arayüze varsayılan gövdeli bir `Support` metodu eklendi. Diğer planlar onu hiç yazmaz (varsayılan: destek yok), yani mevcut planlar değişmedi.

Son boss Kral da aynı yolla geldi: `KingPlan` canı yarıya inene kadar sabit bir döngü izler, yarıya inince ölüler defterini okuyup `Support` ile kendini bir kez iyileştirir ve `AttackPatterns.Verdict` (hüküm) serilerine geçer. Planlar paylaşılan nesneler olduğu için "bir kez" bilgisi plan içinde değil düşmanın kendisinde (`Opponent.Rallied`) tutulur.

## Factory

**Sınıf:** `EncounterFactory.Create(Encounter)`

**Problem:** Hangi karşılaşmada hangi düşmanların, hangi can, hız, duruş ve saldırı planıyla geleceği `Battle.SetupTeam` içinde yazılıydı. Savaş kuralları sınıfı aynı zamanda düşman üretmekten de sorumluydu.

**Çözüm:** Düşman üretimi tek bir fabrika metoduna taşındı. `Battle` sadece `Foes = EncounterFactory.Create(Location);` der. Fabrika, düşmanı doğru `IAttackPlan` stratejisiyle birlikte kurar, yani Strategy ile birlikte çalışır.

**Kazanç:** Yeni bir karşılaşma eklemek ya da düşman dengesini ayarlamak sadece bu dosyayı değiştirir (SRP). `Battle` somut düşman listesini bilmez. Sisli Orman'ın üç karşılaşması (Goblin Patikası, Mantar Korusu, Avcı Kapanı) buraya üç satır olarak eklendi. Kral'ın Yolu'nun dört karşılaşması (Zindan Yolu, Kara Zindan, Saray Kapısı, Taht Salonu) da öyle.

**PartyFactory** aynı fikri oyuncu tarafına uygular: kayıttaki ilerlemeye göre partiyi (Aldric, katıldıysa Isolde, Sylvaine ve Kaelen) doğru `MoveKit` ile kurar. `Battle` sadece `Party = PartyFactory.Create(Hero);` der.

## Decorator

**Sınıflar:** `IDamage` (bileşen), `BaseDamage` (somut bileşen), `DamageDecorator` (soyut dekoratör), `FlatBonus`, `PercentBonus`, `CriticalHit` (somut dekoratörler). Ara sonuç `DamageRoll` kaydında tutulur.

**Problem:** Hasar formülü dört yerde neredeyse aynı şekilde tekrar ediyordu: şövalyenin saldırısı, Isolde'nin büyüsü, şövalyenin aldığı hasar, Isolde'nin aldığı hasar. Her biri `hasar * (100 + bonus) * (kritik ? 1.5 : 1) / 100` hesabını kendi yazıyordu. Karşı vuruş bonusu, seviye bonusu gibi ekler de formülün içine gömülüydü.

**Çözüm:** Hasar, taban değerin etrafına katman katman sarılarak kurulur:

```csharp
IDamage hit = new BaseDamage(damage);
if (counter) hit = new FlatBonus(hit, Weapon.Effect.CounterBonus);
hit = new PercentBonus(hit, StrengthPercent * Stats[(int)Stat.Strength] + Weapon.Power);
if (critical) hit = new CriticalHit(hit);
return hit.Roll().Resolve(MidpointRounding.AwayFromZero);
```

Alınan hasar da aynı yapıyla hesaplanır: Dayanıklılık negatif bir `PercentBonus`'tur. Yuvarlama en sonda tek kez yapılır, böylece sonuçlar eski formülle birebir aynı kaldı (testler bunu doğruluyor).

**Kazanç:** Formül tek yerde (DRY). Yeni bir hasar etkisi (ör. "zırh kırıcı %20") yeni bir dekoratör sınıfı olarak eklenir, mevcut hesap değişmez (OCP).

## Observer

**Sınıflar:** Yayıncı `Battle` (`event Action<bool> Hit`, `event Action Finished`). Abone `Duel` (sunum katmanı) ve testler.

**Problem:** Oyun mantığı Godot'a, seslere veya ekrana bağımlı olmamalı. Ama bir darbe indiğinde ses çalmalı, hasar yazısı çıkmalı, kamera sarsılmalı. Savaş bittiğinde de oyun kaydedilmeli ve sonuç ekranı açılmalı.

**Çözüm:** `Battle` sadece olayı yayınlar, kimin dinlediğini bilmez. `Duel` abone olur:

```csharp
b.Finished += OnBattleFinished;   // kaydet, zafer sesi, sonuç ekranı
b.Hit += target => { ... ses, sarsıntı, hasar yazısı ... };
```

`Finished` olayı bu güncellemeyle eklendi. Önceden `Duel` her karede "savaş az önce mi bitti?" diye durumu yokluyordu (polling). Artık savaş bittiği anda haber veriyor.

**Kazanç:** Core katmanı Presentation'ı hiç referans almıyor (DIP, katman kuralı). Yeni bir tepki eklemek için savaş koduna dokunmadan yeni bir abone eklemek yeterli.

**Campaign aboneliği:** Hikâye ilerlemesi tam olarak böyle eklendi. `Campaign` (core) `Finished` olayına abone olur, kazanılan bölgeyi `Progress.Cleared` listesine yazar Avcı Kapanı kurtarıldığında Sylvaine'i, Kara Zindan kurtarıldığında Kaelen'i ekibe katar. `Battle` hikâyeyi, bölgeleri veya Sylvaine'i hiç bilmez. `Duel`, `Campaign`'i kendi aboneliğinden önce bağlar, böylece kayıt hikâyedeki değişikliği de içerir:

```csharp
campaign.Track(b);                  // önce hikâye
b.Finished += OnBattleFinished;     // sonra kayıt ve sonuç ekranı
```
