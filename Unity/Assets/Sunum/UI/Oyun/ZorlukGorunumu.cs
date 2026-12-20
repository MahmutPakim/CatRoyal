using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using UnityEngine;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>Bir zorluk etiketinin oyun içi görünümü (S1-23): arka plan, gösterge şeridi ve rozet renkleri.</summary>
    public readonly struct ZorlukCesidi
    {
        public ZorlukCesidi(ZorlukEtiketi etiket, Color arkaplan, Color serit, Color rozet, bool rozetGorunur)
        {
            Etiket = etiket;
            Arkaplan = arkaplan;
            Serit = serit;
            Rozet = rozet;
            RozetGorunur = rozetGorunur;
        }

        public ZorlukEtiketi Etiket { get; }

        /// <summary>Tahtanın arkasındaki renk (kamera arka planı).</summary>
        public Color Arkaplan { get; }

        /// <summary>Üst gösterge şeridinin zemini.</summary>
        public Color Serit { get; }

        /// <summary>Rozetin rengi.</summary>
        public Color Rozet { get; }

        /// <summary>Normal bölümde rozet yoktur (GDD 8.8.4: zor bölümlerin ayrı görünümü var).</summary>
        public bool RozetGorunur { get; }
    }

    /// <summary>
    /// Zor bölüm görünümü (S1-23, GDD 8.8.4): zorluk etiketine göre gösterge ve arka plan çeşidi. Renklerin TEK
    /// tablosu <see cref="Tablo"/>'dur: her etiket için bir ton ve bu tonun arka plana ve şeride ne kadar
    /// karıştığı. Normal bölümün renkleri doğrudan temadan gelir (<see cref="UiTema.Arkaplan"/>, <see cref="UiTema.Panel"/>).
    /// Yer tutucudur; sanat geldiğinde görsel çeşitler bu tablonun yerini alır.
    /// </summary>
    public static class ZorlukGorunumu
    {
        /// <summary>Tablonun bir satırı: ton ve temadan sapma oranları (0 = tema rengi, 1 = ton).</summary>
        public readonly struct Satir
        {
            public Satir(Color ton, float arkaplanKarisimi, float seritKarisimi)
            {
                Ton = ton;
                ArkaplanKarisimi = arkaplanKarisimi;
                SeritKarisimi = seritKarisimi;
            }

            public Color Ton { get; }

            public float ArkaplanKarisimi { get; }

            public float SeritKarisimi { get; }
        }

        /// <summary>Etiket sırasıyla (<see cref="ZorlukEtiketi"/> değerleri): normal, zor, çok zor, aşırı zor.</summary>
        private static readonly Satir[] Tablo =
        {
            new Satir(new Color(0f, 0f, 0f, 1f), 0f, 0f),
            new Satir(new Color(1.00f, 0.62f, 0.12f, 1f), 0.20f, 0.35f),   // zor: kehribar
            new Satir(new Color(0.95f, 0.22f, 0.22f, 1f), 0.30f, 0.50f),   // çok zor: kırmızı
            new Satir(new Color(0.68f, 0.30f, 0.95f, 1f), 0.40f, 0.60f),   // aşırı zor: mor
        };

        /// <summary>Etiketin tablo satırı.</summary>
        public static Satir TabloSatiri(ZorlukEtiketi etiket) => Tablo[SatirNo(etiket)];

        /// <summary>Etiketin görünümü; temanın renklerinden türetilir.</summary>
        public static ZorlukCesidi Cesit(ZorlukEtiketi etiket, UiTema tema)
        {
            var satir = Tablo[SatirNo(etiket)];
            bool normal = SatirNo(etiket) == 0;
            return new ZorlukCesidi(
                etiket,
                Color.Lerp(tema.Arkaplan, satir.Ton, satir.ArkaplanKarisimi),
                Color.Lerp(tema.Panel, satir.Ton, satir.SeritKarisimi),
                normal ? tema.PanelKenari : satir.Ton,
                !normal);
        }

        private static int SatirNo(ZorlukEtiketi etiket)
        {
            int no = (int)etiket;
            if (no < 0 || no >= Tablo.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(etiket), etiket, "Zorluk etiketinin görünümü tanımlı değil.");
            }

            return no;
        }
    }
}
