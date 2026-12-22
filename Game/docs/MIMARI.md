# Kara Yemin · Mimari

Bu dosya oyunu geliştirirken kullandığımız mimariyi anlatır. Tasarım desenlerinin ayrıntısı için [PATTERNS.md](PATTERNS.md) dosyasına bak.

## 1. Katmanlı mimari (Layered Architecture)

Oyun iki katmana ayrılır. Bağımlılık tek yönlüdür: Presentation, Core'u kullanır. Core, Presentation'ı ve Godot'u asla bilmez.

```
┌──────────────────────────────────────────────────────────────┐
│ PRESENTATION (Godot Node'ları)                               │
│ Duel (+ Duel.Town / Tower / Progress / Tactics / Timing)     │
│ Graveyard (3D arena), Village (3D kasaba), RelicPreview      │
│ Girdi okur, Core'u çağırır, sonucu çizer ve ses çalar        │
└───────────────▲──────────────────────────────────────────────┘
                │ çağrı (Select, Input, Tick)    ▲ olay (Hit, Finished)
┌───────────────┴──────────────────────────────────────────────┐
│ CORE (saf C#, "using Godot" yok)                             │
│ Battle (+ States, Tactics), Opponent, EncounterFactory       │
│ Ally, MoveKit stratejileri, PartyFactory, Campaign           │
│ IAttackPlan stratejileri, WeaponEffect stratejileri          │
│ IDamage dekoratörleri, Progress / Member, Gear, SaveGame     │
└──────────────────────────────────────────────────────────────┘
```

**Neden:** Savaş kuralları, statlar, ekonomi ve kayıt sistemi motordan bağımsız olduğu için Godot açmadan test edilebiliyor. `tests/BattleChecks.cs` bütün savaş kurallarını Core üzerinden doğrular (`Godot --headless -- test`). Görsel tarafı değiştirmek kuralları bozmaz, kuralları değiştirmek de çizim kodunu bozmaz.

**Core'dan Presentation'a nasıl haber gider?** Observer deseniyle. `Battle` sadece `Hit` ve `Finished` olaylarını yayınlar. Böylece Core katmanı yukarıdaki katmana bağımlı olmadan onu bilgilendirebilir.

## 2. Oyun döngüsü (Game Loop) ve Update metodu

Godot her karede `Duel._Process(delta)` metodunu çağırır. `Duel` bu süreyi `Battle.Tick(dt)` ile mantık katmanına iletir. Zamanlamaya dayalı bütün kurallar (ağır vuruş şarjı, seri ritmi, parry penceresi) bu `Tick` içinde ilerler. Çizim `_Draw()` içinde yapılır ve sadece `Battle`'ın o anki durumunu okur. Kare süresi en fazla 0,06 saniyeyle sınırlanır, böylece takılan bir kare zamanlama pencerelerini atlatmaz.

## 3. Durum makinesi (State Machine)

Savaş bir sonlu durum makinesidir: Seçim → Şarj / Seri → Vuruş → Düşman saldırısı → Toparlanma → (sıradaki karakter) … → Bitiş. Her aşama State deseniyle ayrı bir sınıftır (`core/Battle.States.cs`). Oyun sayfaları (savaş, kasaba, demirci, harita…) ise `Duel` içinde basit bir `Page` enum'u ile yönetilir. Orada her sayfanın davranışı az olduğu için ayrı sınıflar gerekmedi (YAGNI).

## 4. Sıra tabanlı savaş ve inisiyatif

Her turda hayattaki bütün karakterler (Aldric, Isolde, Sylvaine, Kaelen, düşmanlar) hız statına göre sıralanır (`Battle.BuildOrder`). Sırası gelen oynar, ölen sıradan çıkar, sıra bitince yeni tur başlar. Sıradaki birimler numaralı "slot"larla tutulur: önce `Battle.Party` dizisindeki üyeler (0 şövalye, sonra katılanlar), ardından düşmanlar. `IsAlly(slot)` ve `FoeIndex(slot)` bu dönüşümü tek yerde yapar. Düşman, hayattaki üyeler arasında turlara göre sırayla hedef seçer.

## 5. Veri güdümlü tasarım (Data-Driven)

Dengeyi kodun içine gömmek yerine tablolar kullanılır:

- `Gear` tablosu: kılıçların adı, fiyatı, gücü, seri uzunluğu, temposu ve pasif etkisi.
- `AttackPatterns` tabloları: düşmanların vuruş serileri (`Swing` kayıtları: kalkış, bekleme, hasar, aldatma).
- `EncounterFactory`: hangi karşılaşmada hangi düşmanların hangi statlarla geldiği.
- `Campaign.Regions`: haritadaki bölgeler. Hangi bölümde oldukları, haritadaki yerleri, hangi bölgeden sonra açıldıkları ve açıklamaları. Harita sayfası bu tablodan çizilir.
- `Campaign.MistwoodIntro`, `Campaign.SnareGate`, `Campaign.PalaceIntro`, `Campaign.KeepGate`, `Campaign.ThroneGate`: bölge öncesi hikâye satırları.

**Yol ayrımı (Bölüm 3):** Kral'ın Yolu haritasında iki yol vardır. Dallanma ayrı bir mekanizma değildir, tablodaki `From` ve `Requires` sütunlarıyla kurulur. Yan yol (Zindan Yolu → Kara Zindan) baştan açıktır. Ana yolun ilk bölgesi Saray Kapısı, `Requires = Keep` olduğu için Kaelen kurtarılana kadar kilitli görünür. Böylece Kral'ın karşısına her zaman dört kişi çıkılır.

Yeni bir bölge veya bölüm eklemek büyük ölçüde bu tablolara satır eklemektir.

Denge ayarı yapmak için çoğu zaman sadece bu tabloları değiştirmek yeterli.

## 6. Kayıt sistemi (Persistence)

`Progress` (Aldric), `Member` (Isolde, Sylvaine ve Kaelen) kayıtları ve yenilen bölgeler (`Cleared`) `SaveGame` ile JSON olarak `user://progress.json` dosyasına yazılır. Yazma önce geçici dosyaya yapılır, sonra asıl dosyanın yerine taşınır. Böylece oyun yazarken kapanırsa kayıt bozulmaz. Yüklerken bütün değerler doğrulanır, eski sürüm kayıtları yeni biçime taşınır (ör. 5 stattan 6 stata geçiş).

## 7. Ekip çalışması için modüler dosyalar

`Duel` büyük bir sunum sınıfı olduğu için C# `partial class` ile konularına göre dosyalara bölündü: `Duel.Town.cs` (kasaba, demirci, harita ve sayfa geçişleri), `Duel.Tower.cs` (Isolde, Mühürdar ve büyü efektleri), `Duel.Progress.cs` (karakter ekranı ve kayıt), `Duel.Tactics.cs` (düşman yerleşimi, hedef ve sıra göstergesi), `Duel.Timing.cs` (zamanlama göstergeleri), `Duel.Hunter.cs` (Sylvaine ve üç kişilik parti), `Duel.Forest.cs` (bölüm haritaları, yaratık ve Kral görselleri, hikâye ekranları), `Duel.Warrior.cs` (Kaelen ve dört kişilik parti). `Battle` da aynı şekilde `Battle.cs`, `Battle.States.cs` ve `Battle.Tactics.cs` olarak bölündü. İki kişi aynı anda farklı dosyalarda çalışabildiği için Git çakışmaları azalır.

## 8. Kullanılan prensipler

- **SRP:** Hasar hesabı `IDamage` zincirinde, düşman üretimi `EncounterFactory`'de, her aşamanın kuralı kendi durum sınıfında.
- **OCP:** Yeni kılıç, düşman davranışı, parti üyesi, hasar etkisi veya savaş aşaması yeni bir sınıf olarak eklenir.
- **LSP:** Bütün `WeaponEffect`, `MoveKit`, `IAttackPlan`, `BattleState` alt sınıfları üst türün yerine geçebilir.
- **ISP:** `IDamage` ve `IAttackPlan` tek metotlu, küçük arayüzler.
- **DIP:** `Battle` somut düşman, kılıç ya da karakter türlerine değil, `IAttackPlan`, `WeaponEffect` ve `MoveKit` soyutlamalarına bağlı. Core, Presentation'a değil olaylara bağlı.
