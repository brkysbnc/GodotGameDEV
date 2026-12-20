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

Her turda hayattaki bütün karakterler (şövalye, Nera, düşmanlar) hız statına göre sıralanır (`Battle.BuildOrder`). Sırası gelen oynar, ölen sıradan çıkar, sıra bitince yeni tur başlar. Sıradaki birimler numaralı "slot"larla tutulur: 0 şövalye, 1 Nera, 2 ve sonrası düşmanlar.

## 5. Veri güdümlü tasarım (Data-Driven)

Dengeyi kodun içine gömmek yerine tablolar kullanılır:

- `Gear` tablosu: kılıçların adı, fiyatı, gücü, seri uzunluğu, temposu ve pasif etkisi.
- `AttackPatterns` tabloları: düşmanların vuruş serileri (`Swing` kayıtları: kalkış, bekleme, hasar, aldatma).
- `EncounterFactory`: hangi karşılaşmada hangi düşmanların hangi statlarla geldiği.

Denge ayarı yapmak için çoğu zaman sadece bu tabloları değiştirmek yeterli.

## 6. Kayıt sistemi (Persistence)

`Progress` (şövalye) ve `Member` (Nera) kayıtları `SaveGame` ile JSON olarak `user://progress.json` dosyasına yazılır. Yazma önce geçici dosyaya yapılır, sonra asıl dosyanın yerine taşınır. Böylece oyun yazarken kapanırsa kayıt bozulmaz. Yüklerken bütün değerler doğrulanır, eski sürüm kayıtları yeni biçime taşınır (ör. 5 stattan 6 stata geçiş).

## 7. Ekip çalışması için modüler dosyalar

`Duel` büyük bir sunum sınıfı olduğu için C# `partial class` ile konularına göre dosyalara bölündü: `Duel.Town.cs` (kasaba, demirci, harita ve sayfa geçişleri), `Duel.Tower.cs` (Nera, Mühürdar ve büyü efektleri), `Duel.Progress.cs` (karakter ekranı ve kayıt), `Duel.Tactics.cs` (düşman yerleşimi, hedef ve sıra göstergesi), `Duel.Timing.cs` (zamanlama göstergeleri). `Battle` da aynı şekilde `Battle.cs`, `Battle.States.cs` ve `Battle.Tactics.cs` olarak bölündü. İki kişi aynı anda farklı dosyalarda çalışabildiği için Git çakışmaları azalır.

## 8. Kullanılan prensipler

- **SRP:** Hasar hesabı `IDamage` zincirinde, düşman üretimi `EncounterFactory`'de, her aşamanın kuralı kendi durum sınıfında.
- **OCP:** Yeni kılıç, düşman davranışı, hasar etkisi veya savaş aşaması yeni bir sınıf olarak eklenir.
- **LSP:** Bütün `WeaponEffect`, `IAttackPlan`, `BattleState` alt sınıfları üst türün yerine geçebilir.
- **ISP:** `IDamage` ve `IAttackPlan` tek metotlu, küçük arayüzler.
- **DIP:** `Battle` somut düşman ya da kılıç türlerine değil, `IAttackPlan` ve `WeaponEffect` soyutlamalarına bağlı. Core, Presentation'a değil olaylara bağlı.
