using System;
using System.Collections.Generic;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Kurtarma;
using UnityEngine;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// Bölüm hedefinin görseli ve adedi (yalnız arama): renk hedefinde taş, engel ve katman hedefinde öğenin tahtadaki
    /// ilk hali. Bölüm öncesi kartı, oyun göstergesi ve sonuç ekranı aynı simgeyi buradan alır.
    /// </summary>
    internal static class HedefGorseli
    {
        /// <summary>
        /// Bölümün bütün hedefleri için simge kurar; <paramref name="adet"/> hedefin gösterilecek adedini verir (null:
        /// bilinmiyor, sayı yazılmaz). Aynı tür birden çok ekranda hedefse (GDD 8.9.1) tek simgede toplanır.
        /// </summary>
        public static void SimgeleriKur(RectTransform satir, UiTema tema, BolumVerisi bolum, Func<HedefOzeti, int?> adet)
        {
            var toplam = new Dictionary<string, int?>();
            var simgeler = new Dictionary<string, HedefSimgesi>();
            foreach (var hedef in bolum.Hedefler)
            {
                var ozet = HedefOzeti.Cikar(bolum, hedef);
                if (!simgeler.ContainsKey(hedef.Tur))
                {
                    simgeler.Add(hedef.Tur, Kur(satir, tema, bolum, hedef.Tur, ozet));
                    toplam.Add(hedef.Tur, 0);
                }

                toplam[hedef.Tur] += adet(ozet);
                simgeler[hedef.Tur].Yaz(toplam[hedef.Tur], tema);
            }
        }

        /// <summary>Bölümün bir ekranındaki hedefin simgesini kurar; adedini çağıran yazar.</summary>
        public static HedefSimgesi Kur(RectTransform satir, UiTema tema, BolumVerisi bolum, int ekran, string tur)
        {
            var hedef = bolum?.Hedefler.Find(h => h.Tur == tur && h.Ekran == ekran);
            return Kur(satir, tema, bolum, tur, hedef != null ? HedefOzeti.Cikar(bolum, hedef) : null);
        }

        /// <summary>Görseli bulunamayan hedef, içinde adı yazan düz kare olur.</summary>
        private static HedefSimgesi Kur(RectTransform satir, UiTema tema, BolumVerisi bolum, string tur, HedefOzeti ozet)
        {
            var sahneninki = KurtarmaBilgisi.HedefResmi(bolum, tema);
            if (sahneninki != null)
            {
                return HedefSimgesi.Kur(satir, tema, tur, sahneninki, Color.white, string.Empty);
            }

            var karsilik = ozet != null ? Karsilik(ozet) : null;
            bool var = karsilik != null && karsilik.Sprite != null;
            return HedefSimgesi.Kur(
                satir, tema, tur, var ? karsilik.Sprite : null, var ? karsilik.Renk : tema.PanelKenari, MetinAdlari.HedefTuru(tur));
        }

        private static GorselKarsiligi Karsilik(HedefOzeti ozet)
        {
            if (ozet.Renk.HasValue)
            {
                return GorselKatalogu.Tas(ozet.Renk.Value);
            }

            if (ozet.Engel != null)
            {
                return GorselKatalogu.Engel(ozet.Engel, ozet.KatmanSayisi);
            }

            return ozet.Katman != null ? GorselKatalogu.Katman(ozet.Katman, ozet.KatmanSayisi) : null;
        }
    }
}
