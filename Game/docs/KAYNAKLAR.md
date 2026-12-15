# Kara Yemin • Kül Geçidi

`OYNA.cmd` proje kökünden yerel Godot 4.7.2 .NET sürümünü çalıştırır. Game ve .tools aynı klasörde kalmalı. Projeyi düzenlemek için .tools içindeki .NET editöründe Game/project.godot dosyasını açın. Kaynak değişirse Game dizininde `dotnet build` çalıştırın.

## v0.5.1 • Büyücü Kulesi ve parti savaşları

Kemik Bekçisi'ni veya Kor Muhafızı'nı yendikten sonra haritadaki Büyücü Kulesi açılır. Önceki kayıtta Kemik Dişi ya da Kor Yarası varsa doğrudan girebilirsin. Mühürdar'ın asasını ve üzerindeki büyünün yönünü izle. Savunma için F veya Space kullan. İlk zaferde Nera kalıcı olarak ekibe katılır.

Sonraki savaşlarda önce şövalye, ardından Nera için birer hamle seçersin. Sırası gelen öne çıkar. İkisi de oynadıktan sonra düşman saldırır. İlk turda şövalyeyi, ikinci turda Nera'yı hedef alır ve sonraki turlarda da bu sıra sürer. Öndeki karakter için F ile savuştur veya Space ile kaçın.

Her karakterin canı ve öfkesi ayrıdır. Biri düşerse kalan karakter savaşmaya devam eder. İkisi de düşerse savaş biter. Yeni savaşa ikisi de tam canla başlar.

- **Ay Mührü** için Space'i tutup çemberde bırak.
- **Ay Şifası** için 2 ile başla ve iki kez zamanında Space'e bas. Hasar verir ve hayattaki üyeler arasında can yüzdesi en düşük olana en fazla 18 can kazandırır.
- **Gece Yarığı** için Nera'nın öfkesi 100 iken 3'e bas.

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

Her zafer 120 XP, bir eşya ve 45 temel altın verir. Kor Muhafızı için temel altın 110’dur. Kalan can, kusursuz zamanlama ve savunma başarıları dereceyi belirler. C, B, A ve S sırasıyla %0, %10, %20 ve %30 altın bonusu sağlar. Normal, nadir, epik ve efsanevi eşya ihtimalleri sırasıyla %50, %30, %15 ve %5. Bu sürümde eşyalar koleksiyonda birikir.

Her seviyede 3 puan kazanırsın. Güç saldırı hasarını %3, Canlılık azami canı 8, Ustalık karşı vuruş hasarını %5 artırır. Dayanıklılık hasar azaltmaya 2 yüzde puan (en fazla %50), Şans kritik ihtimaline 1 yüzde puan (en fazla %40) ekler. Kritik vuruş 1,5 kat hasar verir.

Zaferden ve stat onayından sonra oyun otomatik kaydeder. Yenilgide ilerlemen korunur. Kayıt dosyanı Windows'ta `%APPDATA%\Godot\app_userdata\Kara Yemin\progress.json` konumunda bulabilirsin. Oyunu yeniden açınca kasabadan devam edersin. Her düelloya tam canla başlarsın.

## Görseller ve sesler

- LuizMelo • [Evil Wizard 3](https://luizmelo.itch.io/evil-wizard-3) ve [Evil Wizard 2](https://luizmelo.itch.io/evil-wizard-2) · Mühürdar ve Nera animasyonları, CC0. Lisanslar art/warden ve art/ally klasörlerinde.

- [Quaternius — Medieval Village MegaKit Standard](https://quaternius.itch.io/medieval-village-megakit) · CC0, art/village/License_Standard.txt
- [Amanz — Fantasy Map Assets Pack Lite](https://amanz.itch.io/fantasy-map-assets-pack-lite) · harita, yerel demo. Kaynak dosyaları dağıtmayın.
- [Mattz Art — NPC Pack](https://xzany.itch.io/npc-characters-2d-pixel-art) · ücretsiz demirci, art/smith/License.txt
- [datDev — Pixel Medieval Weapons](https://datdev.itch.io/pixel-medieval-weapon) · dört kılıç, yalnızca oyun içinde kullanım. Kor Yarası özel çizimdir.

- [Fellor / BitBlast Studio — Black Knight](https://fellor.itch.io/black-knight-asset-pack) · art/knight-license.txt
- [artistworld — AW Skeleton Warrior](https://artistworld.itch.io/aw-skeleton-warrior) · art/skel-license.txt
- [Kenney — Graveyard Kit](https://kenney.nl/assets/graveyard-kit) · CC0, art/grave-license.txt
- [MrPizza — MrPixel](https://mrpizzayum.itch.io/mrpixel) · oyunlarda ücretsiz kullanım
- [InkByte / KEN Master — Dark Fantasy RPG Basic UI Kit (FREE)](https://inkbyte7.itch.io/dark-fantasy-rpg-basic-ui-kit) · Yerel demo için ücretsiz can çerçevesi, dolgu ve aksiyon çubuğu. Dağıtım öncesi art/hud-license.txt içindeki satın alma koşulunun ücretsiz sürüme uygulanıp uygulanmadığını doğrulayın.
- [StarNinjas — 20 Sword Sound Effects](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes) · CC0

Karakter paketlerini tek başına dağıtmayın. Yerel geliştirme klasörünü herkese açık bir depoya yüklemeden önce karakter dosyalarını hariç tutun.
