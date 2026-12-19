using System;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Sunum.Cati;
using UnityEngine;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>Akış pencerelerinin türü.</summary>
    public enum AkisPenceresi
    {
        Yok,
        CikisOnayi,
        EkHamleTeklifi,
        OlasiHamleKalmadi,
    }

    /// <summary>
    /// Bölüm akışının ekranlarını kurar ve yürütür (S1-20, 21, 22): bölüm öncesi ve sonuç ekranları ile çıkış onayı,
    /// ek hamle teklifi (ikinci uyarıyla) ve olası hamle kalmadı pencereleri. Giriş noktası <see cref="Baglan"/>.
    ///
    /// Denetleyicinin <see cref="BolumDenetleyici.AsamaDegisti"/> olayını dinler: bölüm öncesi ve sonuç aşamasında kendi
    /// ekranına geçer; oyun aşamasının ekranı oyun göstergesinindir (E-Oyun) ve burada değiştirilmez (yalnız kendi
    /// ekranı açıksa kapatılır). Pencereleri denetleyicinin durumu açar ve kapatır
    /// (<see cref="BolumDenetleyici.CikisOnayiAcik"/>, <see cref="BolumDenetleyici.IkinciUyariAcik"/>, oturumun
    /// teklif durumu); denetleyici olay yayınlamadığı için durum her karede yoklanır. Kural içermez.
    /// </summary>
    public sealed class AkisArayuzu : MonoBehaviour
    {
        private OyunKoku _koku;
        private BolumDenetleyici _denetleyici;
        private bool _ilkGosterim;
        private UiPencere _pencere;
        private AkisPenceresi _pencereTuru;

        /// <summary>Bölüm öncesi ekranı.</summary>
        public BolumOncesiEkrani BolumOncesi { get; private set; }

        /// <summary>Sonuç ekranı.</summary>
        public SonucEkrani Sonuc { get; private set; }

        /// <summary>Kökün kısa bildirimlerini gösteren şerit.</summary>
        public BildirimGostergesi Bildirim { get; private set; }

        /// <summary>Şu an açık akış penceresi; yoksa <see cref="AkisPenceresi.Yok"/>.</summary>
        public AkisPenceresi AcikPencere => _pencere != null && _pencere.Acik ? _pencereTuru : AkisPenceresi.Yok;

        /// <summary>Açık akış penceresinin kendisi; yoksa null.</summary>
        public UiPencere Pencere => AcikPencere != AkisPenceresi.Yok ? _pencere : null;

        /// <summary>
        /// Ekranları kurar ve köke bağlar. <see cref="OyunKoku.Awake"/> sonrasında (yönetici ve denetleyici varken)
        /// çağrılır; ikinci çağrı aynı örneği verir.
        /// </summary>
        public static AkisArayuzu Baglan(OyunKoku koku)
        {
            if (koku == null)
            {
                throw new ArgumentNullException(nameof(koku));
            }

            if (koku.Ekranlar == null || koku.Denetleyici == null)
            {
                throw new InvalidOperationException("Akış arayüzü, kökün Awake'inden önce bağlanamaz.");
            }

            var mevcut = koku.GetComponent<AkisArayuzu>();
            if (mevcut != null)
            {
                return mevcut;
            }

            var arayuz = koku.gameObject.AddComponent<AkisArayuzu>();
            arayuz.Kur(koku);
            return arayuz;
        }

        private void Kur(OyunKoku koku)
        {
            _koku = koku;
            _denetleyici = koku.Denetleyici;
            var yonetici = koku.Ekranlar;

            BolumOncesi = UiPrefablari.EkranOrnekle<BolumOncesiEkrani>(yonetici);
            BolumOncesi.Hazirla(koku);
            Sonuc = UiPrefablari.EkranOrnekle<SonucEkrani>(yonetici);
            Sonuc.Hazirla(koku);
            Bildirim = BildirimGostergesi.Kur(koku);

            _denetleyici.AsamaDegisti += AsamaDegisti;
        }

        private void OnDestroy()
        {
            if (_denetleyici != null)
            {
                _denetleyici.AsamaDegisti -= AsamaDegisti;
            }
        }

        // ------------------------------------------------------------------ Ekranlar

        private void AsamaDegisti(BolumAsamasi asama)
        {
            _ilkGosterim = true;
            AsamayaUygula(asama);
        }

        private void AsamayaUygula(BolumAsamasi asama)
        {
            var yonetici = _koku.Ekranlar;
            PencereyiKapat();
            switch (asama)
            {
                case BolumAsamasi.BolumOncesi:
                    yonetici.EkranaGec(BolumOncesi);
                    break;
                case BolumAsamasi.Sonuc:
                    yonetici.EkranaGec(Sonuc);
                    break;
                default:
                    // Oyun ekranı E-Oyun'undur; yalnız kendi ekranımız açıksa kaldırılır (sıra fark etmez).
                    if (yonetici.GecerliEkran == BolumOncesi || yonetici.GecerliEkran == Sonuc)
                    {
                        yonetici.EkranaGec(null);
                    }

                    break;
            }
        }

        // ------------------------------------------------------------------ Pencereler

        private void Update()
        {
            if (_koku == null || _denetleyici == null)
            {
                return;
            }

            // Mini oyun açıkken arayüz görünmez (mini oyunun kendi çizimi vardır).
            var tuval = _koku.Ekranlar.Tuval;
            if (tuval != null && tuval.Tuval.enabled == _denetleyici.MiniOyunAcik)
            {
                tuval.Tuval.enabled = !_denetleyici.MiniOyunAcik;
            }

            // Kök bu bileşenden sonra bağlandıysa aşama olayını kaçırmış olabiliriz: ilk veri gelince bir kez uygula.
            if (!_ilkGosterim && (_denetleyici.Tanim != null || _koku.Hata != null || _denetleyici.Hata != null))
            {
                _ilkGosterim = true;
                AsamayaUygula(_denetleyici.Asama);
            }

            PencereleriYokla();
        }

        private AkisPenceresi IstenenPencere()
        {
            var oturum = _denetleyici.Oturum;
            switch (_denetleyici.Asama)
            {
                case BolumAsamasi.Oyun:
                    if (oturum == null)
                    {
                        return AkisPenceresi.Yok;
                    }

                    if (_denetleyici.CikisOnayiAcik)
                    {
                        return AkisPenceresi.CikisOnayi;
                    }

                    return oturum.Durum == BolumDurumu.EkHamleTeklifi && _denetleyici.Akis != null
                        ? AkisPenceresi.EkHamleTeklifi
                        : AkisPenceresi.Yok;

                case BolumAsamasi.Sonuc:
                    return oturum != null && oturum.Durum == BolumDurumu.BastanBaslatilmali
                        ? AkisPenceresi.OlasiHamleKalmadi
                        : AkisPenceresi.Yok;

                default:
                    return AkisPenceresi.Yok;
            }
        }

        private void PencereleriYokla()
        {
            var istenen = IstenenPencere();
            var acik = AcikPencere;

            if (acik != AkisPenceresi.Yok && acik != istenen)
            {
                PencereyiKapat();
                acik = AkisPenceresi.Yok;
            }

            // Tahta olayları oynatılırken yeni pencere açılmaz; açık olanın kapanması ise beklemez.
            if (acik == AkisPenceresi.Yok && istenen != AkisPenceresi.Yok && !(_denetleyici.Asama == BolumAsamasi.Oyun && _denetleyici.Mesgul))
            {
                PencereAc(istenen);
            }
        }

        private void PencereAc(AkisPenceresi tur)
        {
            var yonetici = _koku.Ekranlar;
            switch (tur)
            {
                case AkisPenceresi.CikisOnayi:
                    _pencere = UiPrefablari.PencereAc<CikisOnayiPenceresi>(yonetici, p => p.Hazirla(_koku));
                    break;
                case AkisPenceresi.EkHamleTeklifi:
                    _pencere = UiPrefablari.PencereAc<EkHamleTeklifiPenceresi>(yonetici, p => p.Hazirla(_koku));
                    break;
                case AkisPenceresi.OlasiHamleKalmadi:
                    _pencere = UiPrefablari.PencereAc<OlasiHamleKalmadiPenceresi>(yonetici, p => p.Hazirla(_koku));
                    break;
                default:
                    return;
            }

            _pencereTuru = tur;
        }

        private void PencereyiKapat()
        {
            if (_pencere != null)
            {
                _pencere.Kapat("durum");
            }

            _pencere = null;
            _pencereTuru = AkisPenceresi.Yok;
        }
    }
}
