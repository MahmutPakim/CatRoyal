using System;
using System.Collections.Generic;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Kurtarma;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Oyuncunun yıldızlarla döşediği oda (GDD 9.6): harap oda ve her görevin bir çizim katmanı
    /// (<c>Gorseller/saray/oda</c>, üreten <c>Araclar/SahneUret/saray.py</c>). Kral odanın ortasında yaşar. Katmanların
    /// adı görev kimliğidir; "daginik" tersine çalışır: yapılınca kalkar.
    /// </summary>
    public sealed class SarayOdasi : MonoBehaviour
    {
        public const string Klasor = "saray/";
        public const float En = 1440f;
        public const float Boy = 1700f;

        /// <summary>Yerdeki döküntü: ilk görev onu toplar.</summary>
        private const string Daginik = "daginik";

        private const float KralBoyu = 430f;
        private const float InsaSuresi = 0.95f;

        /// <summary>Arkadan öne çizim sırası; boş ad kralın yeridir.</summary>
        private static readonly string[] Sira =
        {
            "duvar", "zemin", "pencere", "perde", "tablo", "akvaryum", "avize", "hali", "oyuncak", "kule", "heykel", "yatak",
            "tirmalama", string.Empty, "yumaklar", "mama", Daginik,
        };

        private enum Gelis
        {
            /// <summary>Yüzey soldan sağa boyanır (duvar, döşeme).</summary>
            Boyanir,

            /// <summary>Yukarıdan aşağı açılır (pencere, perde).</summary>
            Acilir,

            /// <summary>Tavandan iner ve sallanır (avize).</summary>
            Iner,

            /// <summary>Yukarıdan düşer, yere basınca esner (eşya).</summary>
            Duser,

            /// <summary>Duvara asılır: büyüyerek belirir.</summary>
            Asilir,

            /// <summary>Küçülerek kaybolur (döküntü).</summary>
            Toplanir,
        }

        private readonly Dictionary<string, Image> _katmanlar = new Dictionary<string, Image>(StringComparer.Ordinal);
        private RectTransform _kok;
        private KralKarakteri _kral;
        private Image _insaEdilen;
        private Gelis _gelis;
        private Vector2 _yer;
        private float _gecen;
        private bool _bastiMi;
        private Action _indi;
        private Action _bitti;

        public KralKarakteri Kral => _kral;

        /// <summary>İnşa animasyonu sürüyor mu?</summary>
        public bool InsaSuruyor => _insaEdilen != null;

        public static SarayOdasi Kur(RectTransform ebeveyn, UiTema tema)
        {
            var kok = AnaParcalar.Kutu(ebeveyn, "Oda", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(En, Boy));
            var oda = kok.gameObject.AddComponent<SarayOdasi>();
            oda._kok = kok;
            var katmanlar = new KurtarmaKatmanlari("oda", tema, Klasor);
            katmanlar.Kur(kok, "arka");
            foreach (string ad in Sira)
            {
                if (ad.Length == 0)
                {
                    var alan = AnaParcalar.Kutu(kok, "Kral", new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(KralBoyu, KralBoyu));
                    oda._kral = KralKarakteri.Kur(alan, tema, dokunulur: true);
                    if (oda._kral != null)
                    {
                        oda._kral.KendiligindenSelam = true;
                    }

                    continue;
                }

                var resim = katmanlar.Kur(kok, ad, Eksen(GelisBicimi(ad)));
                resim.gameObject.SetActive(ad == Daginik);
                oda._katmanlar[ad] = resim;
            }

            return oda;
        }

        private static Gelis GelisBicimi(string ad)
        {
            switch (ad)
            {
                case Daginik: return Gelis.Toplanir;
                case "duvar":
                case "zemin": return Gelis.Boyanir;
                case "pencere":
                case "perde": return Gelis.Acilir;
                case "avize": return Gelis.Iner;
                case "tablo":
                case "akvaryum":
                case "hali": return Gelis.Asilir;
                default: return Gelis.Duser;
            }
        }

        private static Vector2 Eksen(Gelis gelis)
        {
            switch (gelis)
            {
                case Gelis.Iner: return new Vector2(0.5f, 1f);
                case Gelis.Duser:
                case Gelis.Toplanir: return new Vector2(0.5f, 0f);
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        /// <summary>Katmanları alanın durumuna getirir; süren inşa animasyonunun katmanına dokunmaz.</summary>
        public void Uygula(AlanInsasi alan)
        {
            foreach (var cift in _katmanlar)
            {
                if (cift.Value == _insaEdilen)
                {
                    continue;
                }

                bool gorunur = alan.InsaEdildi(cift.Key) != (cift.Key == Daginik);
                if (cift.Value.gameObject.activeSelf != gorunur)
                {
                    cift.Value.gameObject.SetActive(gorunur);
                }
            }
        }

        /// <summary>Görevin eşyasının ortası (dünya konumu): yıldızlar buraya uçar.</summary>
        public Vector3 Yer(string kimlik)
        {
            if (!_katmanlar.TryGetValue(kimlik, out var resim))
            {
                return _kok.TransformPoint(new Vector3(0f, Boy * 0.4f, 0f));
            }

            var rt = resim.rectTransform;
            return rt.TransformPoint(rt.rect.center);
        }

        /// <summary>
        /// Eşyayı yerine getirir. <paramref name="indi"/> eşya yere bastığı (yüzey tamamlandığı) anda,
        /// <paramref name="bitti"/> animasyon bitince çağrılır.
        /// </summary>
        public void InsaEt(string kimlik, Action indi, Action bitti)
        {
            Bitir();
            if (!_katmanlar.TryGetValue(kimlik, out var resim))
            {
                indi?.Invoke();
                bitti?.Invoke();
                return;
            }

            _insaEdilen = resim;
            _gelis = GelisBicimi(kimlik);
            _yer = resim.rectTransform.anchoredPosition;
            _gecen = 0f;
            _bastiMi = false;
            _indi = indi;
            _bitti = bitti;
            resim.gameObject.SetActive(true);
            if (_gelis == Gelis.Boyanir || _gelis == Gelis.Acilir)
            {
                resim.type = Image.Type.Filled;
                resim.fillMethod = _gelis == Gelis.Boyanir ? Image.FillMethod.Horizontal : Image.FillMethod.Vertical;
                resim.fillOrigin = _gelis == Gelis.Boyanir ? (int)Image.OriginHorizontal.Left : (int)Image.OriginVertical.Top;
            }

            Ciz(0f);
        }

        private void OnDisable() => Bitir();

        /// <summary>Animasyonu sonuna götürür.</summary>
        private void Bitir()
        {
            if (_insaEdilen == null)
            {
                return;
            }

            Ciz(1f);
            var resim = _insaEdilen;
            _insaEdilen = null;
            resim.type = Image.Type.Simple;
            resim.rectTransform.anchoredPosition = _yer;
            resim.rectTransform.localScale = Vector3.one;
            resim.rectTransform.localRotation = Quaternion.identity;
            if (_gelis == Gelis.Toplanir)
            {
                resim.gameObject.SetActive(false);
                resim.color = Color.white;
            }

            var bitti = _bitti;
            _bitti = null;
            bitti?.Invoke();
        }

        private void Update()
        {
            // Avize hafifçe salınır.
            var avize = _katmanlar["avize"];
            if (avize != _insaEdilen && avize.gameObject.activeSelf)
            {
                avize.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 1.1f) * 0.9f);
            }

            if (_insaEdilen == null)
            {
                return;
            }

            _gecen += Mathf.Min(UiZaman.Delta, 0.05f);
            if (_gecen >= InsaSuresi)
            {
                Bitir();
            }
            else
            {
                Ciz(_gecen / InsaSuresi);
            }
        }

        private void Ciz(float t)
        {
            // Hareketin geliş kısmı süresinin %45'i; kalanı yerine oturmadır.
            const float Inis = 0.45f;
            var rt = _insaEdilen.rectTransform;
            float gelis = Mathf.Clamp01(t / Inis);
            float oturma = Mathf.Clamp01((t - Inis) / (1f - Inis));
            float sonum = Mathf.Exp(-4.5f * oturma) * (1f - oturma);
            bool indi = t >= Inis;
            switch (_gelis)
            {
                case Gelis.Boyanir:
                case Gelis.Acilir:
                    float dolum = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.85f));
                    _insaEdilen.fillAmount = dolum;
                    indi = t >= 0.85f;
                    break;
                case Gelis.Iner:
                    rt.anchoredPosition = _yer + new Vector2(0f, 900f * (1f - (gelis * (2f - gelis))));
                    rt.localRotation = Quaternion.Euler(0f, 0f, 7f * sonum * Mathf.Sin(oturma * 16f));
                    break;
                case Gelis.Duser:
                    rt.anchoredPosition = _yer + new Vector2(0f, 760f * (1f - (gelis * gelis)));
                    float esneme = indi ? 0.20f * sonum * Mathf.Cos(oturma * 15f) : -0.10f * gelis;
                    rt.localScale = new Vector3(1f + esneme, 1f - esneme, 1f);
                    break;
                case Gelis.Asilir:
                    float o = 1f + (0.16f * sonum * Mathf.Cos(oturma * 14f));
                    float olcek = indi ? o : Mathf.Lerp(0f, 1.16f, gelis * gelis);
                    rt.localScale = new Vector3(olcek, olcek, 1f);
                    break;
                default:
                    float kalan = 1f - Mathf.SmoothStep(0f, 1f, t);
                    rt.localScale = new Vector3(Mathf.Lerp(0.5f, 1f, kalan), kalan, 1f);
                    _insaEdilen.color = new Color(1f, 1f, 1f, Mathf.Clamp01(kalan * 1.6f));
                    break;
            }

            if (indi && !_bastiMi)
            {
                _bastiMi = true;
                var geri = _indi;
                _indi = null;
                geri?.Invoke();
            }
        }
    }
}
