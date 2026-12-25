using System;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>Ana ekranın sekmeleri; sıra alt çubuktaki soldan sağa sıradır.</summary>
    public enum AnaSekme
    {
        Magaza,
        Saray,
        Ana,
        Oyunlar,
        Oduller,
    }

    /// <summary>
    /// Alt gezinme çubuğu: beş sekme. Seçili sekmenin simgesi büyüyüp çubuğun üstüne yükselir, altındaki ışıklı zemin
    /// yeni sekmeye kayar. Rozet, o sekmede yapılacak iş olduğunu gösterir.
    /// </summary>
    public sealed class AltSekmeler : MonoBehaviour
    {
        /// <summary>Çubuğun güvenli alandaki yüksekliği; sayfaların içeriği bunun üstünde kalır.</summary>
        public const float Yukseklik = 190f;

        private static readonly string[] Simgeler =
        {
            UiAnahtarlari.SekmeMagaza, UiAnahtarlari.SekmeSaray, UiAnahtarlari.SekmeAna, UiAnahtarlari.SekmeOyunlar, UiAnahtarlari.SekmeOduller,
        };

        private static readonly string[] Adlar = { "sekme.magaza", "sekme.saray", "sekme.ana", "sekme.oyunlar", "sekme.oduller" };

        private readonly RectTransform[] _simgeler = new RectTransform[Simgeler.Length];
        private readonly TMP_Text[] _yazilar = new TMP_Text[Simgeler.Length];
        private readonly SayiRozeti[] _rozetler = new SayiRozeti[Simgeler.Length];
        private readonly float[] _acilma = new float[Simgeler.Length];
        private readonly float[] _hiz = new float[Simgeler.Length];
        private RectTransform _vurgu;
        private RectTransform _isik;
        private float _vurguYeri = (float)AnaSekme.Ana;
        private float _vurguHizi;
        private int _secili = (int)AnaSekme.Ana;
        private UiTema _tema;

        public static AltSekmeler Kur(RectTransform guvenli, UiTema tema, Action<AnaSekme> sec)
        {
            var kok = UiAraclari.Ac("AltSekmeler", guvenli);
            kok.anchorMax = new Vector2(1f, 0f);
            kok.pivot = new Vector2(0.5f, 0f);
            kok.sizeDelta = new Vector2(0f, Yukseklik);
            kok.gameObject.AddComponent<Image>().color = Color.clear; // çubuğun boşluğu arkadaki sayfaya dokundurmaz
            GostergeParcalari.SeritParcasi(kok, tema, "Zemin", UiAnahtarlari.GostergeZemin, Yukseklik, ustte: false).color =
                new Color(0.36f, 0.19f, 0.56f);
            var s = kok.gameObject.AddComponent<AltSekmeler>();
            s._tema = tema;

            int n = Simgeler.Length;
            s._vurgu = AnaParcalar.Alan(kok, "Vurgu", 0f, 0f, 1f / n, 1f);
            s._vurgu.offsetMin = new Vector2(-6f, -260f);
            s._vurgu.offsetMax = new Vector2(6f, 0f);
            var vurguResmi = s._vurgu.gameObject.AddComponent<Image>();
            vurguResmi.color = new Color(0.62f, 0.36f, 0.92f, 0.62f);
            vurguResmi.raycastTarget = false;
            s._isik = AnaParcalar.Kutu(s._vurgu, "Isik", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(330f, 330f), new Vector2(0.5f, 0.5f));
            AnaParcalar.Resim(s._isik, SunumDokulari.Isinlar).color = new Color(1f, 0.86f, 0.45f, 0.75f);
            GostergeParcalari.SeritParcasi(kok, tema, "Kenar", UiAnahtarlari.GostergeKenar, Yukseklik, ustte: false);

            for (int i = 0; i < n; i++)
            {
                var sekme = (AnaSekme)i;
                var hucre = AnaParcalar.Alan(kok, "Sekme" + sekme, (float)i / n, 0f, (i + 1f) / n, 1f);
                var simge = AnaParcalar.Kutu(hucre, "Simge", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(128f, 128f));
                AnaParcalar.Resim(simge, tema.Gorsel(Simgeler[i]));
                s._simgeler[i] = simge;
                var yazi = AnaParcalar.Kutu(hucre, "Yazi", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(206f, 46f));
                s._yazilar[i] = AnaParcalar.Yazi(yazi, tema, Metinler.Al(Adlar[i]), 34f, tema.Metin);
                s._rozetler[i] = new SayiRozeti(simge, tema, new Vector2(0.86f, 0.90f), Vector2.zero, 52f);
                var dokunma = hucre.gameObject.AddComponent<Image>();
                dokunma.color = Color.clear;
                var dugme = hucre.gameObject.AddComponent<Button>();
                dugme.transition = Selectable.Transition.None;
                dugme.onClick.AddListener(() =>
                {
                    Sesler.Cal(Sesler.Tik);
                    sec(sekme);
                });
            }

            s.Sec(AnaSekme.Ana, false);
            return s;
        }

        public void Sec(AnaSekme sekme, bool canli = true)
        {
            _secili = (int)sekme;
            if (!canli)
            {
                _vurguYeri = _secili;
                _vurguHizi = 0f;
                for (int i = 0; i < _acilma.Length; i++)
                {
                    _acilma[i] = i == _secili ? 1f : 0f;
                    _hiz[i] = 0f;
                }

                Ciz();
            }
        }

        public void RozetYaz(AnaSekme sekme, int sayi) => _rozetler[(int)sekme].Yaz(sayi);

        private void Update()
        {
            float dt = Mathf.Min(UiZaman.Delta, 1f / 30f);
            Yay(ref _vurguYeri, ref _vurguHizi, _secili, 260f, 28f, dt);
            for (int i = 0; i < _acilma.Length; i++)
            {
                Yay(ref _acilma[i], ref _hiz[i], i == _secili ? 1f : 0f, 320f, 21f, dt);
            }

            Ciz();
        }

        private static void Yay(ref float deger, ref float hiz, float hedef, float sertlik, float sonum, float dt)
        {
            hiz += (((hedef - deger) * sertlik) - (hiz * sonum)) * dt;
            deger += hiz * dt;
        }

        private void Ciz()
        {
            float n = _simgeler.Length;
            _vurgu.anchorMin = new Vector2(_vurguYeri / n, 0f);
            _vurgu.anchorMax = new Vector2((_vurguYeri + 1f) / n, 1f);
            _isik.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 20f);
            for (int i = 0; i < _simgeler.Length; i++)
            {
                float a = _acilma[i];
                float olcek = 1f + (0.42f * a);
                _simgeler[i].localScale = new Vector3(olcek, olcek, 1f);
                _simgeler[i].anchoredPosition = new Vector2(0f, 22f + (50f * a) + (i == _secili ? Mathf.Sin(Time.unscaledTime * 2.6f) * 4f : 0f));
                _yazilar[i].color = Color.Lerp(new Color(0.86f, 0.76f, 0.97f), _tema.Vurgu, a);
            }
        }
    }
}
