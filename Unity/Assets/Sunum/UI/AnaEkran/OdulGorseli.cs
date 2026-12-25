using System.Collections.Generic;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>Ödül paketinin resimli gösterimi: her kalem bir simge ve altında miktarı.</summary>
    internal static class OdulGorseli
    {
        public readonly struct Kalem
        {
            public Kalem(string simge, string miktar, bool sinirsiz = false)
            {
                Simge = simge;
                Miktar = miktar;
                Sinirsiz = sinirsiz;
            }

            public string Simge { get; }
            public string Miktar { get; }

            /// <summary>Süreli sınırsız takviye: simgenin köşesinde sonsuz işareti.</summary>
            public bool Sinirsiz { get; }
        }

        public static List<Kalem> Kalemler(OdulPaketi odul)
        {
            var liste = new List<Kalem>();
            if (odul.Para > 0) liste.Add(new Kalem(UiAnahtarlari.SimgePara, odul.Para.ToString()));
            if (odul.Yildiz > 0) liste.Add(new Kalem(UiAnahtarlari.SimgeYildiz, "x" + odul.Yildiz));
            if (odul.Can > 0) liste.Add(new Kalem(UiAnahtarlari.SimgeKalp, "x" + odul.Can));
            if (odul.SinirsizCanDakika > 0) liste.Add(new Kalem(UiAnahtarlari.AnaSonsuzCan, Metinler.Al("sure.dakika", odul.SinirsizCanDakika)));
            foreach (var cift in odul.Takviyeler)
            {
                if (cift.Value > 0) liste.Add(new Kalem(AnaParcalar.TakviyeSimgesi(cift.Key), "x" + cift.Value));
            }

            foreach (var cift in odul.TakviyeSinirsizSaniye)
            {
                if (cift.Value > 0) liste.Add(new Kalem(AnaParcalar.TakviyeSimgesi(cift.Key), Metinler.Al("sure.dakika", cift.Value / 60), true));
            }

            return liste;
        }

        /// <summary>Kalemleri alanın içinde yan yana ortalar; kutular <paramref name="boy"/> genişliktedir.</summary>
        public static List<RectTransform> Diz(RectTransform alan, UiTema tema, OdulPaketi odul, float boy)
        {
            var kalemler = Kalemler(odul);
            var kutular = new List<RectTransform>(kalemler.Count);
            float aralik = boy * 1.12f;
            for (int i = 0; i < kalemler.Count; i++)
            {
                float x = (i - ((kalemler.Count - 1) * 0.5f)) * aralik;
                var kutu = AnaParcalar.Kutu(alan, "Kalem", new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(boy, boy * 1.2f));
                Ciz(kutu, tema, kalemler[i]);
                kutular.Add(kutu);
            }

            return kutular;
        }

        /// <summary>Tek kalem: üstte simge, altta miktar.</summary>
        public static void Ciz(RectTransform kutu, UiTema tema, Kalem kalem)
        {
            float boy = kutu.sizeDelta.x;
            AnaParcalar.Resim(AnaParcalar.Alan(kutu, "Simge", 0.06f, 0.24f, 0.94f, 1f), tema.Gorsel(kalem.Simge));
            if (kalem.Sinirsiz)
            {
                AnaParcalar.Yazi(
                    AnaParcalar.Alan(kutu, "Sinirsiz", 0.55f, 0.66f, 1.05f, 1.02f), tema, "∞", boy * 0.5f, tema.Vurgu);
            }

            AnaParcalar.Yazi(AnaParcalar.Alan(kutu, "Miktar", -0.05f, 0f, 1.05f, 0.34f), tema, kalem.Miktar, boy * 0.32f, tema.Metin);
        }
    }
}
