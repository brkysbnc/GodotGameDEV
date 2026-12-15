# Kara Yemin

## Observer

`Battle` sınıfı darbe sonucu hesaplandığında `Hit` olayını bir kez yayınlar. `Duel` buna abone olarak ses, hasar yazısı ve sarsıntıyı başlatır. Böylece savaş kuralları Godot'a ya da ses dosyalarına bağımlı olmaz. Yeni bir görsel tepki eklerken hasar hesabını değiştirmek gerekmez.

Tur akışı küçük bir enum ile yönetiliyor. Her aşama için ayrı bir sınıf gerekmiyor.
