using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Sunum.Cati;
using UnityEngine;

namespace CatRoyal.Sunum.MiniOyun
{
    /// <summary>
    /// Mini oyun arayüzünün giriş noktası (S1-25). Bir masa açılınca (<see cref="FirlatBirlestirSahnesi.Acildi"/>)
    /// açık pencereleri kapatır ve <see cref="MiniOyunEkrani"/>'ne geçer; masa kapanırken önceki ekrana döner.
    /// Kurtarma bölümünde denetleyici ardından sonuç aşamasına geçer ve akış arayüzü sonuç ekranını açar.
    /// </summary>
    public sealed class MiniOyunArayuzu : MonoBehaviour
    {
        private OyunKoku _koku;
        private FirlatBirlestirSahnesi _sahne;
        private UiEkrani _onceki;

        /// <summary>Mini oyun göstergesi; henüz masa açılmadıysa null.</summary>
        public MiniOyunEkrani Ekran { get; private set; }

        /// <summary>Köke bağlar (<see cref="OyunKoku.Awake"/>'ten sonra). İkinci çağrı aynı örneği verir.</summary>
        public static MiniOyunArayuzu Baglan(OyunKoku koku)
        {
            var arayuz = koku.GetComponent<MiniOyunArayuzu>();
            if (arayuz == null)
            {
                arayuz = koku.gameObject.AddComponent<MiniOyunArayuzu>();
                arayuz._koku = koku;
                FirlatBirlestirSahnesi.Acildi += arayuz.MasaAcildi;
            }

            return arayuz;
        }

        private void OnDestroy()
        {
            FirlatBirlestirSahnesi.Acildi -= MasaAcildi;
            if (_sahne != null)
            {
                _sahne.Kapaniyor -= MasaKapaniyor;
            }
        }

        private void MasaAcildi(FirlatBirlestirSahnesi sahne)
        {
            var yonetici = _koku != null ? _koku.Ekranlar : null;
            if (yonetici == null || sahne == null)
            {
                return;
            }

            if (_sahne != null)
            {
                _sahne.Kapaniyor -= MasaKapaniyor;
            }

            _sahne = sahne;
            sahne.Kapaniyor += MasaKapaniyor;
            _onceki = yonetici.GecerliEkran is MiniOyunEkrani ? _onceki : yonetici.GecerliEkran;
            Ekran = yonetici.Ekran<MiniOyunEkrani>() ?? yonetici.EkranOlustur<MiniOyunEkrani>();
            Ekran.Bagla(sahne);
            yonetici.EkranaGec(Ekran, pencereleriKapat: true);
        }

        private void MasaKapaniyor(MiniOyunDurumu durum)
        {
            if (_sahne != null)
            {
                _sahne.Kapaniyor -= MasaKapaniyor;
                _sahne = null;
            }

            var yonetici = _koku != null ? _koku.Ekranlar : null;
            if (yonetici == null || Ekran == null)
            {
                return;
            }

            if (Ekran.SonucPenceresi != null)
            {
                Ekran.SonucPenceresi.Kapat("masa_kapandi");
            }

            Ekran.Bagla(null);
            if (yonetici.GecerliEkran == Ekran)
            {
                yonetici.EkranaGec(_onceki);
            }

            _onceki = null;
        }
    }
}
