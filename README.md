# GodotGameDEV

## Windows x64 ile oyna

**[Kara Yemin v0.6’yı indir (ZIP, 121 MB)](https://github.com/brkysbnc/GodotGameDEV/releases/download/v0.6/KaraYemin-v0.6-Windows-x64.zip)**

GitHub’da bu özel depoya erişimi olan hesapla oturum aç. ZIP’in tamamını çıkar ve **KaraYemin.exe** dosyasını aç. Yanındaki `data_KaraYemin_windows_x86_64` klasörünü aynı yerde tut. Godot, .NET ve ayrı görsel paketler kurman gerekmez. Ses için **F10**’a bas.

[Sürüm sayfası](https://github.com/brkysbnc/GodotGameDEV/releases/tag/v0.6) · [Oynanış ve kontroller](Game/docs/KAYNAKLAR.md)

**Kara Yemin v0.8** · Godot 4.7.2 .NET ile geliştirilen 2.5D sıra tabanlı RPG. Kara Şövalye Aldric’le kasabadan yola çık, Büyücü Kulesi’nde Isolde’yi, Sisli Orman’da avcı Sylvaine’i, Kara Zindan’da sürgün kılıççı Kaelen’i kurtar ve dört kişilik ekibinle Taht Salonu’nda Kral’ın karşısına çık. Isolde katıldıktan sonra haritada Kül Mezarlığı’nı seçip **G** ile iki veya üç düşmanlı savaşa geç, **TAB** ile bölüm haritaları arasında dolaş.

## Windows’ta kaynak kodla geliştirme

Aşağıdaki adımlar projeyi Godot editöründe açacak ekip üyeleri içindir.

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) kur. Depo kökünde `.tools` klasörü oluştur.
2. [Godot 4.7.2 .NET Windows x64](https://github.com/godotengine/godot/releases/tag/4.7.2-stable) arşivini aç. Çalıştırılabilir dosyalar ve `GodotSharp` klasörü `.tools/Godot_v4.7.2-stable_mono_win64/` altında olmalı.
3. Aşağıdaki paketleri üreticilerinden edin. ZIP dosyalarını açmadan tablodaki adlarla `.tools` içine koy. Yazı tipi doğrudan TTF dosyası olmalı.

| Paket | Yerel dosya |
| --- | --- |
| [Fellor · Black Knight](https://fellor.itch.io/black-knight-asset-pack) | `knight.zip` |
| [artistworld · AW Skeleton Warrior v1.0](https://artistworld.itch.io/aw-skeleton-warrior) | `skel.zip` |
| [datDev · Pixel Medieval Weapons](https://datdev.itch.io/pixel-medieval-weapon) | `steel.zip` |
| [InkByte · Dark Fantasy RPG Basic UI Kit, ücretsiz sürüm](https://inkbyte7.itch.io/dark-fantasy-rpg-basic-ui-kit) | `ink.zip` |
| [MrPizza · MrPixel](https://mrpizzayum.itch.io/mrpixel) | `MrPixel.ttf` |

Depo kökünde PowerShell ile `.\Kurulum.ps1` çalıştır. Betik eksik görselleri yerleştirir, C# projesini derler ve Godot kaynaklarını içe aktarır. Ardından `OYNA.cmd` ile oyunu başlat. Ses için F10’a bas. Düzenlemek için .NET editöründe `Game/project.godot` dosyasını aç.

[Kontroller ve kaynaklar](Game/docs/KAYNAKLAR.md) · [Mimari](Game/docs/MIMARI.md) · [Tasarım desenleri](Game/docs/PATTERNS.md)

[Amanz’ın Fantasy Map Assets Pack Lite](https://amanz.itch.io/fantasy-map-assets-pack-lite) görselleri [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) kapsamında, değişiklik yapılmadan projeye eklendi. Oyunda ölçeklenip birleştiriliyorlar. [Mattz Art demircisi](https://xzany.itch.io/npc-characters-2d-pixel-art) bu projenin parçasıdır. Üçüncü taraf içeriklerin kendi lisansları geçerlidir. Yerel paketleri, oyun kayıtlarını ve derleme çıktılarını Git’e ekleme.
