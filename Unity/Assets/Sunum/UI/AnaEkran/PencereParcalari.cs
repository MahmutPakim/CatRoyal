using System;
using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>Ana ekran pencerelerinin ortak başlığı ve kapatma düğmesi.</summary>
    internal static class PencereParcalari
    {
        /// <summary>Panelin üst kenarına oturan kurdeleli başlık.</summary>
        public static void Baslik(RectTransform panel, UiTema tema, string metin)
        {
            var alan = AnaParcalar.Kutu(
                panel, "BaslikAlani", new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(720f, 160f), new Vector2(0.5f, 0.5f));
            alan.gameObject.AddComponent<VerticalLayoutGroup>();
            UiSusu.SeritBaslik(alan, tema, "Baslik", 160f, 30f).text = metin;
        }

        public static void KapatDugmesi(RectTransform panel, UiTema tema, Action kapat)
        {
            var alan = AnaParcalar.Kutu(
                panel, "KapatAlani", new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(116f, 116f), new Vector2(0.5f, 0.5f));
            UiSusu.YuvarlakDugme(alan, tema, UiAnahtarlari.SimgeKapat, "X", kapat).name = "Kapat";
        }
    }
}
