# GodotGameDEV

Sword and Sandals tarzı, 2D, sıra tabanlı gladyatör dövüş oyunu. Yazılım Tasarım Mimarisi dersi projesi.

- Motor: **Godot 4.7 .NET** (C#, .NET 8). GDScript kullanılmıyor.
- Proje Godot'da `project.godot` dosyası açılarak yüklenir. Komut satırından derleme: `dotnet build`.
- Kullanılan tasarım desenleri ve gerekçeleri: [docs/PATTERNS.md](docs/PATTERNS.md)

## Klasör yapısı

```
res://
├── core/            # Ortak altyapı: autoload'lar (GameManager, EventBus)
├── patterns/        # Desenlerin genel kodu: state_machine/, command/, observer/, factory/
├── features/
│   ├── combat/      # Dövüş sistemi (sahne + script + asset bir arada)
│   ├── player/      # Karakter, statlar, envanter
│   ├── shop/        # Dükkan, ekipman
│   └── arena/       # Rakipler, AI
├── ui/              # Menüler, HUD
├── assets/          # Paylaşılan sprite, ses, font
├── data/            # .tres resource'lar (silah, zırh, rakip verisi)
├── docs/            # Dokümantasyon (PATTERNS.md)
└── tests/
```

Boş klasörler git'te görünsün diye içlerinde `.gitkeep` var. Klasöre ilk gerçek dosya eklenince silinebilir.

## Ekip çalışma kuralları

1. **`main`'e doğrudan push yok.** Herkes kendi branch'inde çalışır: `feature/combat`, `feature/shop`, `fix/hp-bar` gibi.
2. **Her iş PR ile gelir.** Diğer kişi PR'a bakar, sonra merge edilir. PR açmadan önce `main`'i kendi branch'ine çekip `dotnet build` ile derlendiğini kontrol et.
3. **Aynı `.tscn` dosyasını aynı anda ikiniz düzenlemeyin.** Godot sahne dosyalarını merge etmek çok zor. Büyük sahneleri küçük alt sahnelere bölün; her alt sahnenin bir sahibi olsun.
4. **`project.godot`'a dokunmadan önce haber verin.** Autoload, input map veya proje ayarı ekleyecekseniz diğer kişiye söyleyin, aynı anda iki kişi değiştirmesin.
5. **Küçük ve anlamlı commit'ler.** Örnek: `Add damage calculation to combat`.
6. **`.godot/`, `bin/`, `obj/` asla commit'lenmez.** `.gitignore` bunu zaten engelliyor.
7. Satır sonları `.gitattributes` ile LF'e sabitlendi, Windows'ta ek ayar gerekmez.
