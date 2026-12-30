# Project: Overcharge

Gün batımındaki bir Ege liman şehrinde, Sektör 01'de geçen üçüncü şahıs aksiyon-RPG. Murdoc'u oynuyorsun: çatılara tırmanır, süzülür, yüksek gerilim hatlarında kayar, trafolardan enerji çeker ve aşırı yüklenirsin. Görevleri, şehirdeki insanlarla kendi cümlelerinle konuşarak alırsın.

## Açmak ve oynamak

1. Unity Hub'da **Unity 6.3 LTS (6000.3.31f1)** sürümünü kur. Aynı 6.3 serisinin daha yeni bir yaması da olur.
2. Hub'da **Add > Add project from disk** ile bu klasörü seç ve aç. İlk açılışta Unity bütün varlıkları içe aktarır, bu uzun sürebilir. Sonraki açılışlar hızlıdır.
3. Oyun sahnesi kendiliğinden açılır. Üstteki **Overcharge > Oyna** menüsüne ya da **F5** tuşuna bas.
4. Bir şey ters görünürse **Overcharge > Kurulumu denetle** neyin eksik olduğunu söyler.
5. Tek başına çalışan oyun için **Overcharge > Bu bilgisayar için derle** menüsünü kullan. Sonuç `Build` klasörüne çıkar.

Şehir her açılışta koddan üretilir, bu yüzden sahne dosyası boş görünür. Oyna'ya basınca kurulur.

## Unity olmadan: tek dosyalık exe

`BagimsizExe` klasörü aynı oyunu Unity kurmadan çalışan tek bir Windows exe'sine çevirir. Derleme adımları [BagimsizExe/BENIOKU.md](BagimsizExe/BENIOKU.md) dosyasında.

## LM Studio bağlantısı

1. LM Studio'yu aç ve bir sohbet modeli yükle. Türkçesi iyi, 7B ve üzeri bir "instruct" model seç. Ekran kartın yetiyorsa 12B ve üzeri daha tutarlı konuşur.
2. **Developer** sekmesinden sunucuyu başlat. Varsayılan adres `http://localhost:1234` olur.
3. Oyunda **LM Studio bağlantısı** ekranını aç ve **Bağlantıyı sına** düğmesine bas. Model alanını boş bırakırsan yüklü ilk sohbet modeli kullanılır.

LM Studio kapalıysa, yanıt vermezse ya da bozuk yanıt verirse oyun durmaz: yerleşik görev yazarı devreye girer. Diyalog ekranının sağında yanıtın hangi kaynaktan geldiği yazar.

### Yapay zekâ ne yapıyor?

- **Konuşma:** Yazdığın cümle, karakterin kişiliği, seni nasıl hatırladığı ve şehrin o anki durumuyla birlikte modele gider.
- **Hafıza:** Tehdit, pazarlık, söz ve biten işler her karakterde ayrı tutulur ve kayda yazılır. Güven ve korku, sana verilen işi ve ödülü değiştirir.
- **Görev:** Her görev iki aşamalıdır. İlk aşamanın ortasında telsizden bir sürpriz gelir. `1` ya da `2` ile seçersin veya `T` ile kendi cümleni yazarsın. İkinci aşama buna göre değişir.
- **Sonuç:** Seçimin Karma'yı ve ilgili bölgenin elektrik ile Kablo Çetesi oranını o anda değiştirir. Işıklar, sokaktaki insanlar ve çetenin sayısı da buna uyar.

## Kontroller

| Klavye ve fare | Ne yapar | Oyun kolu |
|---|---|---|
| WASD | Yürü, tırman | Sol çubuk |
| Shift | Depar | Sol çubuğu it |
| Boşluk | Zıpla, duvara tutun; havada basılı tut: süzül | A |
| Ctrl / C | Yuvarlan; havada: gök gürültüsü inişi | B |
| Sol tık / Sağ tık | Şimşek / nişan | RT / LT |
| F / Q / G | Yakın dövüş / şok dalgası / şok bombası | X / Y / RB |
| X | Fırtına (yetenek) | R3 |
| E | Enerji çek, konuş | LB |
| R | Şebekeye enerji ver, yaralıyı iyileştir | D-Aşağı |
| V | Aşırı yükü boşalt | D-Yukarı |
| T | Telsiz: Kıvılcım'ı ara ya da cevap yaz | D-Sol |
| M / Tab | Harita ve görev günlüğü | View |
| K | Yetenekler | D-Sağ |
| Esc | Duraklat | Menu |

Hatta kaymak için üstüne düşmen yeter. Aşırı yük, enerjin doluyken trafodan çekmeye devam edince birikir.

## Hikâye

Açılış sahnesi ve kısa öğreticiden sonra şehir açılır. Dört görev bitirince Kablo Çetesi'nin lideri Makara'nın izi çıkar. Karma'na göre iki farklı son vardır. Finalden sonra şehir ve görevler sonsuza kadar sürer.

## Nerede ne var?

| Klasör (`Assets/Overcharge/`) | İçerik |
|---|---|
| `Scripts/Ai` | LM Studio istemcisi, diyalog, karakter hafızası, görev yöneticisi, yerleşik yazar |
| `Scripts/Sim` | Karma, 8 bölgenin dengesi, seviye ve yetenekler |
| `Scripts/Char` | Murdoc, güçler, düşmanlar, Makara, halk, animasyon |
| `Scripts/World` | Şehir üretimi, gökyüzü, ışık ve hava |
| `Scripts/Cine` | Hikâye akışı ve ara sahneler |
| `Scripts/UI`, `Scripts/Fx`, `Scripts/Render` | Arayüz, efektler, görüntü işleme |
| `Resources` | Karakterler, animasyonlar, dokular, sesler, müzik, shader'lar |
| `Lisanslar` | Kullanılan ücretsiz kaynaklar ve lisans metinleri |

Kayıt dosyası `overcharge_kayit.json` adını taşır. Yerini **Overcharge > Kayıt klasörünü aç** gösterir.

Exe sürümünde kayıtlar `%APPDATA%\ProjectOvercharge` klasöründedir.

## Veri biçimleri

Karakter ve animasyonlar küçük, düz ikili dosyalardır (little-endian). Metinler `uint16` uzunluk ve UTF-8 baytlardan oluşur.

**`Resources/Chars/*.bytes`**: `int32` imza, `int32` kemik sayısı; her kemik için ad, `int32` üst kemik, konum (3 float), dönüş (4 float). Sonra `int32` köşe sayısı, konumlar (3 float), normaller (3 float), UV (2 float), kemik numaraları (4 bayt), ağırlıklar (4 bayt). Son olarak `int32` parça sayısı; her parça için ad, `int32` indis sayısı ve `int32` indisler (saat yönünün tersine).

**`Resources/Anims/*.bytes`**: `int32` imza, `int32` kare sayısı, `float` kare hızı, `byte` döngü, `float` hız, `float`, `float` leğen kemiği referans yüksekliği, `float`. Sonra her kare için leğen kemiği konumu (3 float), `int32` kemik sayısı; her kemik için ad, `byte` sabit mi, dönüşler (4 adet `int16`, 32767'ye bölünür).
