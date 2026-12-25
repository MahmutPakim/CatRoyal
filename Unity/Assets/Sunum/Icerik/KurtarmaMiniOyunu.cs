using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Cati;
using UnityEngine;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// Fırlat-birleştir mini oyunuyla oynanan kurtarma bölümünün akışı (S1-31; GDD 10.2.7, 10.8.5). Bölüm tanımında
    /// <see cref="BolumTanimi.MiniOyun"/> doluysa denetleyici eşleştirme tahtası yerine bunu başlatır:
    /// <list type="number">
    /// <item>Meta akış kurulur ve kaynak onu kurtarma bölümü olarak işaretler (<see cref="IBolumKaynagi.AkisiHazirla"/>).</item>
    /// <item><see cref="BolumAkisi.MiniOyunuBaslat"/>: can denetimi ve çarpan işareti; başlangıç takviyesi yoktur.</item>
    /// <item>Masa açılır (<see cref="FirlatBirlestirSahnesi.Ac"/>).</item>
    /// <item>Masa kapanınca sonuç <see cref="BolumAkisi.MiniOyunSonucunuIsle"/>'ye verilir: kazanınca kurtarma parası
    /// ve ilerleme, kaybedince ya da çıkınca can düşmez (GDD 10.2.4, 10.2.8). Kayıt yazılır, sonra
    /// <c>bitti</c> çağrılır; denetleyici sonuç aşamasına geçer.</item>
    /// </list>
    /// Kural yoktur: kararların hepsi çekirdektedir. Bağlantı <see cref="BolumDenetleyici"/>'dedir (birleştirmede).
    /// </summary>
    public sealed class KurtarmaMiniOyunu
    {
        /// <summary>Masayı açan yöntem; oyun bitince ya da oyuncu çıkınca <c>kapandi</c> son durumla çağrılır.</summary>
        public delegate void MasaAcici(FirlatBirlestirVerisi veri, ParametreTablosu p, ulong tohum, Action<MiniOyunDurumu> kapandi);

        private readonly OyunKoku _koku;
        private readonly MasaAcici _acici;
        private Action<BolumAkisi, BolumSonucu> _bitti;
        private FirlatBirlestirSahnesi _sahne;
        private BolumSonucu _hazirSonuc;

        /// <param name="koku">Oyun kökü (oyuncu, etiketler, kaynak, saat, kayıt).</param>
        /// <param name="acici">Masayı açan yöntem; verilmezse <see cref="FirlatBirlestirSahnesi.Ac"/>. Testler sahte açıcı verir.</param>
        public KurtarmaMiniOyunu(OyunKoku koku, MasaAcici acici = null)
        {
            _koku = koku;
            _acici = acici ?? ((veri, p, tohum, kapandi) => _sahne = FirlatBirlestirSahnesi.Ac(veri, p, tohum, kapandi));
        }

        /// <summary>Masa açık mı?</summary>
        public bool Acik { get; private set; }

        /// <summary>Son başlatılan mini oyunlu kurtarma bölümünün meta akışı; başlatılmadıysa null.</summary>
        public BolumAkisi Akis { get; private set; }

        /// <summary>Bölüm tanımı mini oyunla oynanan bir kurtarma bölümü mü?</summary>
        public static bool Oynanir(BolumTanimi tanim) =>
            tanim != null
            && tanim.Erisim == BolumErisimi.Hazir
            && tanim.Kurtarma == KurtarmaBolumuDurumu.KurtarmaBolumu
            && tanim.MiniOyun != null;

        /// <summary>Mini oyunlu kurtarma bölümünü başlatır.</summary>
        /// <param name="tanim">Sıradaki bölüm (<see cref="Oynanir"/> olmalı).</param>
        /// <param name="bitti">Masa kapanıp sonuç işlenince çağrılır: meta akış ve sonuç.</param>
        /// <param name="odulsuz">Kazanılmış bölümün tekrarı mı (<see cref="BolumAkisi.Odulsuz"/>)?</param>
        /// <returns>Masa açıldıysa true. Can yoksa bildirim verilir ve false döner.</returns>
        public bool Baslat(BolumTanimi tanim, Action<BolumAkisi, BolumSonucu> bitti, bool odulsuz = false)
        {
            if (Acik || !Oynanir(tanim))
            {
                return false;
            }

            var akis = new BolumAkisi(_koku.Oyuncu, _koku.Etiketler, tanim.Numara) { Odulsuz = odulsuz };
            _koku.BolumKaynagi.AkisiHazirla(akis);
            if (!akis.Kurtarma)
            {
                // Kaynak bu bölümü kurtarma bölümü saymıyor (tanım eskimiş olabilir).
                return false;
            }

            if (!akis.MiniOyunuBaslat(_koku.Simdi))
            {
                _koku.Bildir(Metinler.Al("bildirim.can_yok"));
                return false;
            }

            Akis = akis;
            Acik = true;
            _bitti = bitti;
            _sahne = null;
            _hazirSonuc = null;
            try
            {
                _acici(tanim.MiniOyun, _koku.Veri.Parametreler, (ulong)DateTime.UtcNow.Ticks, Kapandi);
            }
            catch (Exception hata)
            {
                // Masa açılamadı: bölüm oynanmamış sayılır (sonuç işlenmez).
                Acik = false;
                _bitti = null;
                _koku.Bildir(hata.Message);
                Debug.LogException(hata);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Oyun kapanırken denetleyici çağırır: süren mini oyundan çıkmak kayıp sayılır (GDD 9.1.3); kurtarma
        /// bölümünde can düşmez. Kaydı kök yazar.
        /// </summary>
        public void KapanirkenCikisiIsle()
        {
            KazanimiGuvenceyeAl();
            if (Acik)
            {
                Acik = false;
                _bitti = null;
                Akis.MiniOyunSonucunuIsle(MiniOyunDurumu.Oynaniyor, _koku.Simdi);
            }
        }

        /// <summary>Masa kazanıldı ama sonuç penceresi açıksa sonucu hemen işler (uygulama arka plana geçerken).</summary>
        public void KazanimiGuvenceyeAl()
        {
            if (Acik && _hazirSonuc == null && _sahne != null && _sahne.Oyun?.Durum == MiniOyunDurumu.Kazanildi)
            {
                _hazirSonuc = Akis.MiniOyunSonucunuIsle(MiniOyunDurumu.Kazanildi, _koku.Simdi);
            }
        }

        private void Kapandi(MiniOyunDurumu durum)
        {
            if (!Acik)
            {
                return;
            }

            Acik = false;
            var bitti = _bitti;
            _bitti = null;

            // Oynanıyor durumunda kapanış oyuncunun çıkışıdır; çekirdek onu kayıp sayar (can düşmez).
            var sonuc = _hazirSonuc ?? Akis.MiniOyunSonucunuIsle(durum, _koku.Simdi);
            _koku.Kaydet();
            bitti?.Invoke(Akis, sonuc);
        }
    }
}
