using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Cati;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// Engel tanıtım pencereleri (S1-32; GDD 8.6, 8.6.7): sıradaki bölüm tanıtım takvimindeyse (çekirdekteki
    /// <see cref="TanitimTakvimi"/>) ve bölümde daha önceki bölümlerde görülmemiş bir engel ya da katman türü varsa o
    /// türün tanıtımı pencere kuyruğuna girer (<see cref="Pencere.EngelTanitimi"/>). Kuyruk her tanıtımı bir kez
    /// gösterir; kural ve sıra çekirdektedir, burada yalnız "hangi tür yeni" sorusu bölüm verisinden yanıtlanır.
    ///
    /// Önceki bölümlerin türleri bellekte tutulur (her bölüm bir kez okunur); paket değişince <see cref="Temizle"/>.
    /// </summary>
    public sealed class EngelTanitimlari
    {
        private static readonly string ParaTasi = "engel:" + EngelArketipi.ParaTasi;

        private readonly TanitimTakvimi _tanitim;
        private readonly Func<int, BolumVerisi> _bolum;
        private readonly Dictionary<int, HashSet<string>> _turler = new Dictionary<int, HashSet<string>>();

        /// <param name="parametreler">Parametreler (bonus, kurtarma ve tanıtım takvimi).</param>
        /// <param name="bolum">İlerleme bölümünün verisini veren işlev; bölüm yoksa ya da okunamıyorsa null.</param>
        public EngelTanitimlari(ParametreTablosu parametreler, Func<int, BolumVerisi> bolum)
        {
            _tanitim = new TanitimTakvimi(parametreler, new BonusTakvimi(parametreler), new KurtarmaTakvimi(parametreler));
            _bolum = bolum ?? throw new ArgumentNullException(nameof(bolum));
        }

        /// <summary>İlerleme bölümü tanıtım takviminde mi?</summary>
        public bool TanitimBolumuMu(int numara) => numara >= 1 && _tanitim.TanitimBolumuMu(numara);

        /// <summary>
        /// Bölümde ilk kez görülen engel ve katman türleri (<c>engel:SertBlok</c> gibi, ada göre sıralı). Bölüm tanıtım
        /// takviminde değilse, kurtarma bölümüyse ya da oynanamıyorsa boş. Para taşı bonus bölümünün mekaniğidir
        /// (GDD 8.7.1); tanıtılmaz.
        /// </summary>
        public IReadOnlyList<string> YeniTurler(BolumTanimi tanim)
        {
            if (tanim == null
                || tanim.Veri == null
                || tanim.Kurtarma == KurtarmaBolumuDurumu.KurtarmaBolumu
                || !TanitimBolumuMu(tanim.Numara))
            {
                return Array.Empty<string>();
            }

            var yeni = new SortedSet<string>(Turler(tanim.Veri), StringComparer.Ordinal);
            yeni.Remove(ParaTasi);
            for (int no = 1; no < tanim.Numara && yeni.Count > 0; no++)
            {
                yeni.ExceptWith(Turler(no));
            }

            return yeni.ToList();
        }

        /// <summary>Sıradaki bölümün yeni türlerinin tanıtımını kuyruğa ekler.</summary>
        /// <returns>Kuyruğa giren pencere sayısı (daha önce gösterilenler ve bekleyenler girmez).</returns>
        public int Ekle(PencereKuyrugu kuyruk, BolumTanimi tanim) =>
            YeniTurler(tanim).Count(tur => kuyruk.Ekle(Pencere.EngelTanitimi(tur)));

        /// <summary>Önceki bölümlerin bellekteki türlerini siler (paket değişti).</summary>
        public void Temizle() => _turler.Clear();

        /// <summary>Türün arayüzdeki adı ("engel:SertBlok" → "Sert blok"); tabloda yoksa baş harfe göre ayrılmış ad.</summary>
        public static string Ad(string tur)
        {
            string ad = tur ?? string.Empty;
            int ayirac = ad.IndexOf(':');
            if (ayirac >= 0)
            {
                ad = ad.Substring(ayirac + 1);
            }

            if (Metinler.Dene("icerik.engel_ad." + ad, out string metin))
            {
                return metin;
            }

            var sb = new System.Text.StringBuilder();
            foreach (char c in ad)
            {
                if (char.IsUpper(c) && sb.Length > 0)
                {
                    sb.Append(' ');
                }

                sb.Append(sb.Length == 0 ? c : char.ToLowerInvariant(c));
            }

            return sb.ToString().Replace('_', ' ');
        }

        private HashSet<string> Turler(int numara)
        {
            if (!_turler.TryGetValue(numara, out var kume))
            {
                BolumVerisi veri = null;
                try
                {
                    veri = _bolum(numara);
                }
                catch (BolumVerisiHatasi)
                {
                    // Okunamayan bölüm tür saymaz.
                }

                kume = veri == null ? new HashSet<string>() : Turler(veri);
                _turler[numara] = kume;
            }

            return kume;
        }

        private static HashSet<string> Turler(BolumVerisi veri)
        {
            try
            {
                return new HashSet<string>(BolumDogrulayici.Olc(veri).EngelTurleri, StringComparer.Ordinal);
            }
            catch (BolumVerisiHatasi)
            {
                return new HashSet<string>();
            }
        }
    }
}
