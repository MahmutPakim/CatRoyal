using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Model;

namespace CatRoyal.Cekirdek.Veri
{
    /// <summary>
    /// Bir hedefin, bölüm kurulmadan bölüm verisinden okunan özeti (GDD 7.1, 8.4): kaç öğe istendiği ve o öğenin ne
    /// olduğu. Bölüm öncesi kartı, oyun göstergesi ve sonuç ekranı hedefin simgesini buradan seçer.
    /// </summary>
    public sealed class HedefOzeti
    {
        private HedefOzeti(Hedef hedef) => Hedef = hedef;

        public Hedef Hedef { get; }

        /// <summary>
        /// İstenen adet. "Hepsi" hedefinde (adet 0, GDD 7.1.2 d) hedefin ekranındaki öğe sayısıdır; rastgele
        /// renklendirilen hücreler yüzünden bölüm başlamadan bilinemiyorsa null.
        /// </summary>
        public int? Adet { get; private set; }

        /// <summary>Renk hedefinin göreli rengi (GDD 7.1.2 c); başka hedefte null.</summary>
        public int? Renk { get; private set; }

        /// <summary>Öğe bir engelse tanımı.</summary>
        public EngelTanimi? Engel { get; private set; }

        /// <summary>Öğe bir hücre katmanıysa tanımı.</summary>
        public KatmanTanimi? Katman { get; private set; }

        /// <summary>Tahtadaki ilk öğenin katman sayısı; tahtada yoksa 1.</summary>
        public int KatmanSayisi { get; private set; } = 1;

        /// <summary>Hedefin özetini çıkarır.</summary>
        public static HedefOzeti Cikar(BolumVerisi veri, Hedef hedef)
        {
            var ozet = new HedefOzeti(hedef);
            var ogeler = Ogeler(veri, hedef).ToList();
            for (int renk = 0; renk < veri.RenkSayisi; renk++)
            {
                if (Hedef.RenkTuru(renk) == hedef.Tur)
                {
                    ozet.Renk = renk;
                }
            }

            bool bilinmiyor = ozet.Renk.HasValue && RastgeleRenkVar(veri, hedef.Ekran);
            ozet.Adet = hedef.Adet > 0 ? hedef.Adet : bilinmiyor ? (int?)null : ogeler.Count;

            // Tahtada olmayan öğe (dolguyla gelir) tanımından tanınır.
            var ilk = ogeler.Count > 0 ? ogeler[0] : default;
            ozet.Engel = ilk.Engel ?? veri.Engeller.Values.FirstOrDefault(e => e.HedefTuru == hedef.Tur);
            ozet.Katman = ozet.Engel != null
                ? null
                : ilk.Katman ?? veri.Katmanlar.Values.FirstOrDefault(k => k.HedefTuru == hedef.Tur);
            ozet.KatmanSayisi = ilk.KatmanSayisi > 0 ? ilk.KatmanSayisi : 1;
            return ozet;
        }

        /// <summary>Hedefin ekranına önceden yerleşik öğelerden biri; renk taşında iki tanım da null'dır.</summary>
        internal readonly struct Oge
        {
            public Oge(EngelTanimi? engel, KatmanTanimi? katman, int katmanSayisi)
            {
                Engel = engel;
                Katman = katman;
                KatmanSayisi = katmanSayisi;
            }

            public EngelTanimi? Engel { get; }
            public KatmanTanimi? Katman { get; }
            public int KatmanSayisi { get; }
        }

        /// <summary>
        /// Hedefin ekranındaki öğeler, soldan sağa ve yukarıdan aşağıya; sayıları <see cref="HedefTakibi"/>'nin
        /// "hepsi" sayımıyla aynıdır. Rastgele renklendirilecek hücreler sayılmaz.
        /// </summary>
        internal static IEnumerable<Oge> Ogeler(BolumVerisi veri, Hedef hedef)
        {
            var ekran = veri.Ekranlar[hedef.Ekran - 1];
            for (int s = ekran.IlkSatir - 1; s < ekran.SonSatir; s++)
            {
                for (int t = 0; t < veri.Genislik; t++)
                {
                    var icerik = BolumKurucu.IcerikCoz(veri, veri.Hucreler[s][t], "hücre");
                    if (icerik.Oynanmayan)
                    {
                        continue;
                    }

                    if (icerik.Engel?.HedefTuru == hedef.Tur)
                    {
                        yield return new Oge(icerik.Engel, null, icerik.Katman);
                    }

                    if (icerik.Renk.HasValue && Hedef.RenkTuru(icerik.Renk.Value) == hedef.Tur)
                    {
                        yield return new Oge(null, null, 1);
                    }

                    foreach (var izgara in new[] { veri.UstKatmanlar, veri.AltKatmanlar })
                    {
                        if (izgara == null || izgara[s][t] == ".")
                        {
                            continue;
                        }

                        var katman = BolumKurucu.KatmanCoz(veri, izgara[s][t], "hücre");
                        if (katman.Tanim.HedefTuru == hedef.Tur)
                        {
                            yield return new Oge(null, katman.Tanim, katman.Katman);
                        }
                    }
                }
            }
        }

        private static bool RastgeleRenkVar(BolumVerisi veri, int ekranNo)
        {
            var ekran = veri.Ekranlar[ekranNo - 1];
            for (int s = ekran.IlkSatir - 1; s < ekran.SonSatir; s++)
            {
                if (veri.Hucreler[s].Any(kod => kod == "?"))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
