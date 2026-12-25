using CatRoyal.Cekirdek.Olaylar;

namespace CatRoyal.Sunum.Zamanlama
{
    /// <summary>
    /// parametreler.csv'de karşılığı olmayan, adımsız olayların süreleri. Değerler TahtaGorunumu.Oynat'ın
    /// S1-26 öncesindeki sabitleridir; parametreye taşınması orkestratörün kararıdır (yeni parametre eklenmedi).
    /// </summary>
    public sealed class SabitSureler
    {
        /// <summary>Kaydırma: iki taş yer değiştirir.</summary>
        public double YerDegistirme { get; set; } = 0.12;

        /// <summary>Geçersiz hamle: gidip geri döner (GDD 2.3.4).</summary>
        public double GecersizHamle { get; set; } = 0.24;

        /// <summary>İmkânsız hamle sallanması (GDD 2.3.2).</summary>
        public double ImkansizHamle { get; set; } = 0.18;

        public double GrupPatlamasi { get; set; } = 0.14;

        /// <summary>Tahtaya yeni taş belirmesi: özel taş doğumu, yayılan tehlike, fırlatılan küre, takviye.</summary>
        public double Belirme { get; set; } = 0.14;

        /// <summary>Dolum göstergesinden kalkan renk küresinin hücresine iniş süresi (GDD 3.7.5: bu sürede dokunma kapalıdır).</summary>
        public double KureFirlatma { get; set; } = 0.55;

        /// <summary>Görünümün tahtadan yeniden okunması: katman bırakma, karıştırma.</summary>
        public double TahtaYenileme { get; set; } = 0.2;

        public double OgeToplama { get; set; } = 0.12;

        /// <summary>Çok ekranlı bölümde ekran değişimi (GDD 8.9.1).</summary>
        public double EkranGecisi { get; set; } = 0.4;

        /// <summary>Son olaydan sonra görünüm tahtayla eşitlenmeden önceki bekleme.</summary>
        public double Bitis { get; set; } = 0.05;

        // ------------------------------------------------------------------ Efekt süreleri (S1-27)
        // Aşağıdakiler olayların sırasını ya da başlangıcını değiştirmez; yalnız görünümdeki kısa efektlerin
        // ömrüdür (TahtaGorunumu'nda zamanlama sabiti kalmasın diye burada).

        /// <summary>Tahtadan kalkan taşın küçülerek kaybolması.</summary>
        public double Kuculme { get; set; } = 0.12;

        /// <summary>Vurulan hücrenin parlaması; bomba ve tahta temizleme halkasının dalgası da bu kadar sürer.</summary>
        public double Parlama { get; set; } = 0.16;

        /// <summary>Kombinasyonun merkezinde açılan büyük parlama.</summary>
        public double KombinasyonParlamasi { get; set; } = 0.3;

        /// <summary>Renk küresi ışınının ve uçan güdümlünün bıraktığı izin sönmesi.</summary>
        public double IsinIzi { get; set; } = 0.16;

        /// <summary>Hasar alan engelin sallanması.</summary>
        public double Sallanma { get; set; } = 0.18;

        /// <summary>İpucunda iki taşın sallanması (GDD 5.8.2).</summary>
        public double IpucuSallanmasi { get; set; } = 0.18;

        // ------------------------------------------------------------------ İniş esnemesi (S1-28)
        // Düşen taş oturunca kısa bir an yanlara yayılıp basılır. Oyunda değerler parametre tablosundan gelir
        // (sunum_dusme_esneme_suresi, sunum_dusme_esneme_genligi; OlayZamanlayici kurulurken); buradakiler varsayılandır.

        /// <summary>Oturan taşın esnemesinin süresi; hamlenin son düşmesinde oynatma esneme bitince biter.</summary>
        public double InisEsnemesi { get; set; } = 0.08;

        /// <summary>Esnemenin en büyük oranı (süre değil): 0.12, taş en çok %12 yayılır ve %12 basılır; 0 esnemeyi kapatır.</summary>
        public double InisEsnemeGenligi { get; set; } = 0.12;

        /// <summary>Adımsız ve düşme olmayan bir olayın süresi; tahtada görünmeyen olaylarda 0.</summary>
        public double Sure(Olay olay)
        {
            switch (olay)
            {
                case TaslarYerDegistirdi _: return YerDegistirme;
                case GecersizHamle _: return GecersizHamle;
                case ImkansizHamle _: return ImkansizHamle;
                case GrupPatladi _: return GrupPatlamasi;
                case OzelTasDogdu _:
                case TehlikeYayildi _:
                case TakviyeKondu _:
                    return Belirme;
                case RenkKuresiFirlatildi _: return KureFirlatma;
                case KatmanBirakildi _:
                case TahtaKaristirildi _:
                    return TahtaYenileme;
                case OgeToplandi _: return OgeToplama;
                case EkranDegisti _: return EkranGecisi;
                default: return 0;
            }
        }
    }
}
