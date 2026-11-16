using System;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Oyun kavramlarının görünen adları (S1-15): takviye, zorluk etiketi, hedef ve mini oyun sonucu. Metin
    /// <see cref="Metinler"/> tablosundan gelir; burası yalnız kavramdan anahtara eşlemedir. Her ekran aynı adı
    /// göstersin diye ekranlar adı buradan alır, kendi başına yazmaz.
    /// </summary>
    public static class MetinAdlari
    {
        /// <summary>Takviyenin ya da aracın adı ("Çizgi taşı", "Tek hücre", …).</summary>
        public static string Takviye(TakviyeTuru tur) => Metinler.Al(TakviyeAnahtari(tur));

        /// <summary>Zorluk etiketinin adı ("Normal", "Zor", "Çok zor", "Aşırı zor").</summary>
        public static string Zorluk(ZorlukEtiketi etiket)
        {
            switch (etiket)
            {
                case ZorlukEtiketi.Zor: return Metinler.Al("zorluk.zor");
                case ZorlukEtiketi.CokZor: return Metinler.Al("zorluk.cok_zor");
                case ZorlukEtiketi.AsiriZor: return Metinler.Al("zorluk.asiri_zor");
                default: return Metinler.Al("zorluk.normal");
            }
        }

        /// <summary>
        /// Hedef türünün adı ("renk:0" → "kırmızı", "katmanli_blok" → "blok"). Tabloda karşılığı olmayan tür olduğu gibi döner.
        /// </summary>
        public static string HedefTuru(string tur)
        {
            if (tur == null)
            {
                return string.Empty;
            }

            string anahtar = tur.StartsWith("renk:", StringComparison.Ordinal)
                ? "hedef.renk." + tur.Substring(5)
                : "hedef." + tur;
            return Metinler.Dene(anahtar, out string ad) ? ad : tur;
        }

        /// <summary>Hedefin özeti: "12 kırmızı" ya da adet yoksa "bütün zemin".</summary>
        public static string HedefOzeti(Hedef hedef) =>
            hedef.Adet > 0
                ? Metinler.Al("hedef.adetli", hedef.Adet, HedefTuru(hedef.Tur))
                : Metinler.Al("hedef.butun", HedefTuru(hedef.Tur));

        /// <summary>Mini oyunun bitiş durumu ("kazanıldı", "kaybedildi", "çıkıldı"); Oynaniyor "çıkıldı" sayılır.</summary>
        public static string MiniOyunSonucu(MiniOyunDurumu durum)
        {
            switch (durum)
            {
                case MiniOyunDurumu.Kazanildi: return Metinler.Al("bildirim.mini_oyun.kazanildi");
                case MiniOyunDurumu.Kaybedildi: return Metinler.Al("bildirim.mini_oyun.kaybedildi");
                default: return Metinler.Al("bildirim.mini_oyun.cikildi");
            }
        }

        private static string TakviyeAnahtari(TakviyeTuru tur)
        {
            switch (tur)
            {
                case TakviyeTuru.Cizgi: return "takviye.ad.cizgi";
                case TakviyeTuru.Bomba: return "takviye.ad.bomba";
                case TakviyeTuru.RenkKuresi: return "takviye.ad.renk_kuresi";
                case TakviyeTuru.Gudumlu: return "takviye.ad.gudumlu";
                case TakviyeTuru.TekHucre: return "takviye.ad.tek_hucre";
                case TakviyeTuru.Satir: return "takviye.ad.satir";
                case TakviyeTuru.Sutun: return "takviye.ad.sutun";
                default: return "takviye.ad.karistir";
            }
        }
    }
}
