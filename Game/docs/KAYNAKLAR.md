# Kara Yemin • Kül Geçidi

`OYNA.cmd` proje kökünden yerel Godot 4.7.2 .NET sürümünü çalıştırır. Game ve .tools aynı klasörde kalmalı. Projeyi düzenlemek için .tools içindeki .NET editöründe Game/project.godot dosyasını açın. Kaynak değişirse Game dizininde `dotnet build` çalıştırın.

## v0.6 • Taktiksel savaşlar

Isolde katıldıktan sonra **M** ile haritayı aç. Kül Mezarlığı'nda **G** tuşuyla tekli savaş, iki kişilik Devriye ve üç kişilik Pusu arasında geçiş yap. Enter savaşı başlatır. Devriye ve Pusu tekrar oynanabilir. Her zaferde karakter başına 120 XP kazanırsın. Grubun temel altın ödülü 90 veya 135'tir.

**A / D**, yön tuşları veya düşmana tıklayarak hedefi değiştir. Altın çerçeve seçtiğin düşmanı, üstteki portreler turun kalan sırasını gösterir. Hızlı olan önce oynar. Aldric'in başlangıç hızı 14, Isolde'nin 12'dir. Hıza verilen puanlar bir sonraki turun başında sıraya yansır.

**C** ile karakter ekranına gir. **Tab** ile Aldric ve Isolde arasında geçiş yap. Her birinin seviyesi, XP'si, puanları, canı ve öfkesi ayrıdır. Puanları yön tuşlarıyla dağıt. Kasabada Isolde'nin sayfasında **X** ile asasını değiştir. **Enter** değişiklikleri kaydeder, **Esc** onaylanmamış seçimleri geri alır.

### Duruş ve etkiler

Düşman canının altındaki mavi çubuk duruşu gösterir. Kusursuz ağır saldırı 28, savuşturma 24 duruş götürür. Duruşu kırılan düşman bir hamle kaybeder ve toparlanana kadar doğrudan saldırılardan %50 fazla hasar alır.

- **Yanma** Kor Yarası'nın kusursuz ağır vuruşu ve öfke saldırısı iki düşman hamlesi boyunca 9'ar ek hasar verir.
- **Kanama** Nöbetçi veya Kemik Dişi ile seri tamamlandığında iki yük eklenir. Her yük 4 hasar verir, her düşman hamlesinde bir yük eksilir. En çok dört yük birikir.
- **Donma** Kırağı Asası ile kusursuz Buz Mührü, hedefi sıranın sonuna iter ve ilk saldırısını geciktirir.
- **Zehir** Baldıran Asası ile kusursuz Zehir Mührü, üç düşman hamlesi boyunca hedefin azami canının %5'i kadar hasar verir.
- **Sersemleme** Gece Yarığı, hayatta kalan düşmanlara bir hamle kaybettirir.

## v0.8 • Kral'ın Yolu ve Kaelen

Sylvaine katıldıktan sonra haritada **TAB** ile Kral'ın Yolu sayfasına geç. Yol ayrımında iki yol var:

- **Yan yol** baştan açık: **Zindan Yolu** (zindancı, uçan göz, goblin) ve **Kara Zindan** (kalkan, kâhin, uçan göz). Kara Zindan'ı ilk kez geçince Kral'ın sürgün muhafız komutanı **Kaelen** ekibe katılır.
- **Ana yol** Kaelen katılınca açılır: **Saray Kapısı** (iki muhafız ve kâhin) ve **Taht Salonu** (Kral ve muhafızı).

Kaelen partinin en hızlısıdır (taban hız 18).

- **Şimşek Kesiği** için Space'i tut ve çabuk bırak (0,8 sn).
- **Üçlü Kesik** için 2'ye bas ve üç kez zamanında Space'e bas. Seri bitince 20 öfke kazanır.
- **Rüzgâr Kesiği** öfke 100 iken 3. Bütün düşmanlara iner.
- **Karşı vuruş**: Kaelen'in savuşturma sonrası karşı vuruşu %50 daha sert iner.

**Kral** canı yarıya inene kadar sabit bir döngüyle saldırır. Yarıya inince ölüler defterini okur, bir kez 80 can kazanır ve uzun aldatmalı **hüküm** serilerine geçer. Kral yenilince hikâye biter. Karakter ekranında **Tab** dört üye arasında geçer.

## v0.7 • Sisli Orman ve Sylvaine

Isolde katıldıktan sonra haritada **TAB** ile Sisli Orman sayfasına geç. Bölgeler sırayla açılır: **Goblin Patikası** (iki goblin), **Mantar Korusu** (goblin ve şifacı mantar) ve **Avcı Kapanı** (goblin, uçan göz ve mantar). Mantar, canı %60'ın altına inen arkadaşını sırası gelince 30 can iyileştirir. Avcı Kapanı'nı ilk kez geçince avcı **Sylvaine** ekibe katılır. Bütün bölgeler tekrar oynanabilir.

Sylvaine partinin en hızlısıdır (taban hız 16).

- **Delici Mızrak** için Space'i tut ve erken bırak (0,9 sn). Kusursuz atış hedefe iki **iz** bırakır.
- **Mızrak Yağmuru** için 2'ye bas ve üç kez zamanında Space'e bas. Bütün düşmanlara iner.
- **Avcı Kapanı** öfke 100 iken 3. Bütün düşmanlara iner ve hepsine iki iz bırakır.
- **İz** taşıyan düşman sonraki her darbeden %25 fazla hasar alır, her darbede bir iz silinir.

Karakter ekranında **Tab** Aldric, Isolde ve Sylvaine arasında geçer.

## Büyücü Kulesi ve parti savaşları

Kemik Bekçisi'ni veya Kor Muhafızı'nı yendikten sonra haritadaki Büyücü Kulesi açılır. Önceki kayıtta Kemik Dişi ya da Kor Yarası varsa doğrudan girebilirsin. Mühürdar'ın asasını ve üzerindeki büyünün yönünü izle. Savunma için F veya Space kullan. İlk zaferde Isolde kalıcı olarak ekibe katılır.

Her turda ayakta kalan her üye için bir hamle seçersin. Sırası gelen veya saldırıya uğrayan karakter öne çıkar. F ile savuştur veya Space ile kaçın.

Her karakterin canı ve öfkesi ayrıdır. Biri düşerse kalan karakter savaşmaya devam eder. İkisi de düşerse savaş biter. Yeni savaşa ikisi de tam canla başlar.

- **Buz Mührü** veya **Zehir Mührü** için Space'i tutup çemberde bırak.
- **Ay Şifası** için 2 ile başla ve iki kez zamanında Space'e bas. Seçilen düşmana tam, diğerlerine yarı hasar verir ve hayattaki üyeler arasında can yüzdesi en düşük olana en fazla 18 can kazandırır.
- **Gece Yarığı** için Isolde'nin öfkesi 100 iken 3'e bas. İki karakterin de öfke saldırısı diğer düşmanlara %75 hasar verir.

## Ses ve ekipman

Oyun ve kılıç demosu sessiz açılır. F10 ile o oturumun sesini açıp kapatabilirsin. Windows ses ayarların değişmez.

Demirci ve ekipman ekranları kusursuz ağır vuruşun kritik hariç hasarını gösterir. Parantezdeki fark kuşandığın kılıca göre hesaplanır. Kor Yarası'nın ateş hasarı hesaba dahildir. Seri süresi, iki basış arasında hedeflenen aralıktır.

Kor Muhafızı 220 can veya altına düşünce Kor Öfkesi başlar. Yeni saldırı dizileri bir sonraki seriden itibaren geçerlidir. Önceki kayıtlarda yenilmiş muhafız tekrar açılmaz.

## Kasaba

OYNA.cmd kasabayı açar. A ve D ile yürü, E ile kapının önünde etkileşime geç. B demirciyi, I ekipmanı, C karakteri, M haritayı açar. Yön tuşlarıyla seçim yap, Enter ile onayla. Alt menüleri ve binaları fareyle de seçebilirsin. Esc ile kasabaya dön, kasabada Esc ile çık.

- Demirci Nöbetçi’yi 55, Ay Çeliği’ni 145 altına satar. Satın aldığın kılıcı otomatik kuşanırsın. Ekipman ekranında elindeki kılıçları ücretsiz değiştirebilirsin.
- Kül Mezarlığı’nda ilk zafere Kemik Dişi verilir. Bölgeye tekrar girebilirsin.
- Kor Mahzeni’ndeki isteğe bağlı Kor Muhafızı ilk zaferde Kor Yarası verir. Yenilirsen tekrar deneyebilirsin. Zaferden sonra mahzen bu sürümde kapalı kalır.
- Kuşandığın kılıç hasarı, seri uzunluğunu, ritmi ve pasifi belirler. Ekipman, altın ve puanlar kaydedilir. v0.3 kayıtları Yemin ile başlar.
- KILIC-DENE.cmd ayrı animasyon sahnesidir. S hız değiştirir, Space saldırıyı yineler. Kayıt dosyanı kullanmaz.

## Savaş

- **Ağır Kesik** için Space tuşunu basılı tut. Daralan halka altın çembere oturunca bırak.
- **Seri** için 2'ye bas. Kılıca göre gelen iki, üç veya dört halkada Space'e birer kez bas.
- **Kül Fırtınası** için öfken 100 olunca 3'e bas.
- Rakibin hareketini izle. Her vuruşta F ile parry yapabilir veya Space ile kaçınabilirsin.
- Hamle seçerken C ile karakteri aç. Yön tuşları veya fareyle puanları dağıt. Enter ile kalıcı olarak onayla. Esc onaylanmamış değişiklikleri geri alır.
- Savaşta R aynı karşılaşmayı yeniden başlatır. Sonuç ekranında R kasabaya döner. Esc ile savaştan ödülsüz ayrılabilirsin.

Kül Mezarlığı’nda tekli zafer 120 XP, bir eşya ve 45 temel altın verir. Kor Muhafızı için temel altın 110’dur. Kalan can, kusursuz zamanlama ve savunma başarıları dereceyi belirler. C, B, A ve S sırasıyla %0, %10, %20 ve %30 altın bonusu sağlar. Normal, nadir, epik ve efsanevi eşya ihtimalleri sırasıyla %50, %30, %15 ve %5. Bu sürümde eşyalar koleksiyonda birikir.

Her seviyede 3 puan kazanırsın. Güç saldırı hasarını %3, Canlılık azami canı 8, Ustalık karşı vuruş hasarını %5 artırır. Dayanıklılık hasar azaltmaya 2 yüzde puan (en fazla %50), Şans kritik ihtimaline 1 yüzde puan (en fazla %40) ekler. Kritik vuruş 1,5 kat hasar verir.

Zaferden ve stat onayından sonra oyun otomatik kaydeder. Yenilgide ilerlemen korunur. Kayıt dosyanı Windows'ta `%APPDATA%\Godot\app_userdata\Kara Yemin\progress.json` konumunda bulabilirsin. Oyunu yeniden açınca kasabadan devam edersin. Her düelloya tam canla başlarsın.

## Görseller ve sesler

- LuizMelo • [Evil Wizard 3](https://luizmelo.itch.io/evil-wizard-3) ve [Evil Wizard 2](https://luizmelo.itch.io/evil-wizard-2) · Mühürdar ve Isolde animasyonları, CC0. Lisanslar art/warden ve art/ally klasörlerinde.

- LuizMelo • [Huntress](https://luizmelo.itch.io/huntress) · Sylvaine'in animasyonları, CC0, art/hunter/License.txt
- LuizMelo • [Fantasy Warrior](https://luizmelo.itch.io/fantasy-warrior) · Kaelen'in animasyonları, CC0, art/warrior/License.txt
- LuizMelo • [Medieval King Pack 2](https://luizmelo.itch.io/medieval-king-pack-2) · Kral'ın animasyonları, CC0, art/king/License.txt
- LuizMelo • [Monsters Creatures Fantasy](https://luizmelo.itch.io/monsters-creatures-fantasy) · goblin, mantar ve uçan göz, CC0, art/creatures/License.txt

- [Quaternius — Medieval Village MegaKit Standard](https://quaternius.itch.io/medieval-village-megakit) · CC0, art/village/License_Standard.txt
- [Amanz — Fantasy Map Assets Pack Lite](https://amanz.itch.io/fantasy-map-assets-pack-lite) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Seçili görseller kaynak klasöründe değişmeden yer alır. Oyunda ölçeklenip katmanlar halinde birleştirilir.
- [Mattz Art — NPC Pack](https://xzany.itch.io/npc-characters-2d-pixel-art) · ücretsiz demirci, art/smith/License.txt
- [datDev — Pixel Medieval Weapons](https://datdev.itch.io/pixel-medieval-weapon) · dört kılıç, yalnızca oyun içinde kullanım. Kor Yarası özel çizimdir.

- [Fellor / BitBlast Studio — Black Knight](https://fellor.itch.io/black-knight-asset-pack) · art/knight-license.txt
- [artistworld — AW Skeleton Warrior](https://artistworld.itch.io/aw-skeleton-warrior) · art/skel-license.txt
- [Kenney — Graveyard Kit](https://kenney.nl/assets/graveyard-kit) · CC0, art/grave-license.txt
- [MrPizza — MrPixel](https://mrpizzayum.itch.io/mrpixel) · oyunlarda ücretsiz kullanım
- [InkByte / KEN Master — Dark Fantasy RPG Basic UI Kit (FREE)](https://inkbyte7.itch.io/dark-fantasy-rpg-basic-ui-kit) · Ücretsiz sürümün can çerçevesi, dolgu ve aksiyon çubuğu oyun içinde kullanılır. Koşullar art/hud-license.txt dosyasında.
- [StarNinjas — 20 Sword Sound Effects](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes) · CC0

Godot Engine · [Motor lisansı ve telif bildirimleri](https://godotengine.org/license/)

Karakter paketlerini tek başına dağıtmayın. Yerel geliştirme klasörünü herkese açık bir depoya yüklemeden önce karakter dosyalarını hariç tutun.
