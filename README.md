# GodotGameDEV

**Kara Yemin v0.5.1** · Godot 4.7.2 .NET ile geliştirilen 2.5D sıra tabanlı RPG. Şövalyeyle kasabadan yola çık, Büyücü Kulesi’nde Nera’yı kurtar ve sonraki savaşlarda iki karakterin de hamlelerini yönet.

## Windows’ta ilk kurulum

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) kur. Depo kökünde `.tools` klasörü oluştur.
2. [Godot 4.7.2 .NET Windows x64](https://github.com/godotengine/godot/releases/tag/4.7.2-stable) arşivini aç. Çalıştırılabilir dosyalar ve `GodotSharp` klasörü `.tools/Godot_v4.7.2-stable_mono_win64/` altında olmalı.
3. Aşağıdaki paketleri üreticilerinden edin. ZIP dosyalarını açmadan tablodaki adlarla `.tools` içine koy. Yazı tipi doğrudan TTF dosyası olmalı.

| Paket | Yerel dosya |
| --- | --- |
| [Fellor · Black Knight](https://fellor.itch.io/black-knight-asset-pack) | `knight.zip` |
| [artistworld · AW Skeleton Warrior v1.0](https://artistworld.itch.io/aw-skeleton-warrior) | `skel.zip` |
| [Mattz Art · NPC Pack, ücretsiz Blacksmith](https://xzany.itch.io/npc-characters-2d-pixel-art) | `mattz.zip` |
| [datDev · Pixel Medieval Weapons](https://datdev.itch.io/pixel-medieval-weapon) | `steel.zip` |
| [Amanz · Fantasy Map Assets Pack Lite](https://amanz.itch.io/fantasy-map-assets-pack-lite) | `map.zip` |
| [InkByte · Dark Fantasy RPG Basic UI Kit, ücretsiz sürüm](https://inkbyte7.itch.io/dark-fantasy-rpg-basic-ui-kit) | `ink.zip` |
| [MrPizza · MrPixel](https://mrpizzayum.itch.io/mrpixel) | `MrPixel.ttf` |

Depo kökünde PowerShell ile `.\Kurulum.ps1` çalıştır. Betik eksik görselleri yerleştirir, C# projesini derler ve Godot kaynaklarını içe aktarır. Ardından `OYNA.cmd` ile oyunu başlat. Ses için F10’a bas. Düzenlemek için .NET editöründe `Game/project.godot` dosyasını aç.

[Kontroller ve kaynaklar](Game/docs/KAYNAKLAR.md) · [Tasarım desenleri](Game/docs/PATTERNS.md)

Üçüncü taraf içeriklerin kendi lisansları geçerlidir. Yerel paketleri, oyun kayıtlarını ve derleme çıktılarını Git’e ekleme.
