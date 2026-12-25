# Kurtarma bölümleri

Her dosya bir kurtarma bölümüdür: üstte kralın sıkıştığı sahne, altta tahta. Tasarımın bütünü `docs/kurtarma_bolumleri.md`
belgesinde, kurallar GDD 10.2'de, dosya biçimi `veri/bolumler/BICIM.md` içindedir (`tehlike` alanı).

| Dosya | İlerleme bölümü | Sahne | Hedef | Süre |
|---|---|---|---|---|
| `kurtarma_001.json` | 6, 36, … | `zindan` | 14 kilit | 36 sn |
| `kurtarma_002.json` | 12, 42, … | `yumak` | 45 kırmızı yumak | 30 sn |
| `kurtarma_003.json` | 18, 48, … | `darphane` | 18 kasa | 27 sn |
| `kurtarma_004.json` | 24, 54, … | `bal` | 40 bal | 26 sn |
| `kurtarma_005.json` | 30, 60, … | `pelikan` | 16 mama kavanozu | 24 sn |

"Süre", oyuncu hiç eşleşme yapmazsa tehlikenin krala ulaşma süresidir. Animasyonlar sırasında saat durur.

## Zorluğu ölçmek

Deneme oyuncusu bölümleri yüzlerce kez oynar. Dört oyuncu tipi (acemi, yavaş, ortalama, usta) ve yeniden denemeler için
kazanma yüzdesi yazar:

```bash
dotnet build Araclar/BolumBotu/BolumBotu.csproj -c Release
```

```bash
dotnet .yapi/bin/BolumBotu/Release/net9.0/BolumBotu.dll 600 veri/kurtarma/*.json
```

Hedef: acemi oyuncu ilk denemede %80 ve üstü, üçüncü denemede %95 ve üstü kazansın. Süreyi (`sure`) değiştirmek en
temiz ayardır; `geriEslesme` 0,18'de bırakılmalı, çünkü tehlikenin görünür gerilimini o belirliyor.

Bir dosyayı değiştirdikten sonra Unity'yi açmak yeterlidir: `veri/` klasörü `StreamingAssets` içine kendiliğinden kopyalanır.
