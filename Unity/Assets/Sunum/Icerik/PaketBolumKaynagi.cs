using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Sunucu;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using UnityEngine;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// <see cref="IBolumKaynagi"/>'nın gerçek uygulaması (S1-30, S1-31): sıradaki bölüm oyuncunun ilerlemesinden
    /// (<see cref="Oyuncu.EnYuksekBolum"/>) çıkar ve bölüm kitaplığından (<see cref="BolumKitapligi"/>) okunur.
    /// Kurtarma bölümü bağlı ilerleme bölümünde kurtarma akışı (<see cref="KurtarmaAkisi.BolumeGel"/>) sorulur.
    ///
    /// Durumlar (<see cref="BolumTanimi"/>):
    /// <list type="bullet">
    /// <item>Erişim <see cref="BolumErisimi.Yayimlanmadi"/>: oyuncu yayımlanmış içeriğin sonuna geldi ("yeni bölümler
    /// yakında"); <see cref="BolumTanimi.Veri"/> null.</item>
    /// <item>Erişim <see cref="BolumErisimi.PaketBekleniyor"/>: bölüm yayımlandı ama paketi henüz inmedi; Veri null.</item>
    /// <item>Kurtarma <see cref="KurtarmaBolumuDurumu.KurtarmaBolumu"/>: Veri kurtarma bölümüdür; ya da bölüm mini
    /// oyuna bağlıysa Veri null, <see cref="BolumTanimi.MiniOyun"/> doludur (<see cref="KurtarmaMiniOyunu"/>).</item>
    /// <item>Kurtarma <see cref="KurtarmaBolumuDurumu.YedekBolum"/>: tema paketi yok; Veri ilerleme bölümünün olağan
    /// dosyasıdır ve olağan bölüm gibi oynanır (GDD 10.2.5).</item>
    /// </list>
    ///
    /// Kitaplıkta hiç paket yoksa (bugünkü depo: <c>veri/paket_NNN</c> yok) bütün istekler yerleşik kaynağa
    /// (<see cref="YerlesikBolumKaynagi"/>: örnek bölümler ve kurtarma bölümleri) gider. Paket kurulunca
    /// (<see cref="PaketKur"/>, <see cref="Esitle"/>) kaynak kendiliğinden paket kipine geçer ve <see cref="Degisti"/>
    /// yayınlanır.
    ///
    /// Kurtarma içeriği: paketin kendi kurtarma bölümü önceliklidir; pakette yoksa temanın uygulamayla gelen bölümü
    /// oynanır (<see cref="OyunVerisi.KurtarmaOku"/>). Uygulamayla gelmeyen temaların paketlerini indiren düzen henüz
    /// yok (S.8): paket beklenmez, hemen yedek bölüm kullanılır (<see cref="KurtarmaAkisi.YedegiKullan"/>).
    /// </summary>
    public sealed class PaketBolumKaynagi : IBolumKaynagi
    {
        private readonly BolumKitapligi _kitaplik;
        private readonly Func<Oyuncu> _oyuncu;
        private readonly ZorlukEtiketTablosu _etiketler;
        private readonly ParametreTablosu _p;
        private readonly YerlesikBolumKaynagi _yerlesik;
        private readonly Func<int, BolumVerisi> _yerlesikKurtarma;
        private readonly Func<int, bool> _temaPaketiVar;

        private KurtarmaTakvimi _takvim;
        private KurtarmaAkisi _kurtarma;
        private IReadOnlyList<int> _oneCekilen = Array.Empty<int>();
        private int? _secili;

        /// <param name="kitaplik">Kurulu paketler.</param>
        /// <param name="oyuncu">Oyuncu; kayıt silinince değişir, her seferinde okunur.</param>
        /// <param name="etiketler">Zorluk etiketi tablosu (GDD 8.8.1a).</param>
        /// <param name="parametreler">Parametreler (kurtarma takvimi).</param>
        /// <param name="yerlesik">Kitaplıkta paket yokken kullanılan kaynak; null ise paket yokken her bölüm "yayımlanmadı" olur.</param>
        /// <param name="temaPaketiVar">Dönüşümlü kurtarma temasının paketi indirildi mi? Verilmezse yalnız uygulamayla gelen temalar var sayılır.</param>
        /// <param name="yerlesikKurtarma">Temanın uygulamayla gelen kurtarma bölümü; yoksa null döner.</param>
        public PaketBolumKaynagi(
            BolumKitapligi kitaplik,
            Func<Oyuncu> oyuncu,
            ZorlukEtiketTablosu etiketler,
            ParametreTablosu parametreler,
            YerlesikBolumKaynagi yerlesik = null,
            Func<int, bool> temaPaketiVar = null,
            Func<int, BolumVerisi> yerlesikKurtarma = null)
        {
            _kitaplik = kitaplik;
            _oyuncu = oyuncu;
            _etiketler = etiketler;
            _p = parametreler;
            _yerlesik = yerlesik;
            _yerlesikKurtarma = yerlesikKurtarma ?? (_ => null);
            _temaPaketiVar = temaPaketiVar ?? (tema => _yerlesikKurtarma(tema) != null);
            KurtarmaAkisiniKur(Array.Empty<int>());

            if (_yerlesik != null)
            {
                _yerlesik.Degisti += () =>
                {
                    if (!PaketVar)
                    {
                        Degisti?.Invoke();
                    }
                };
            }
        }

        /// <inheritdoc/>
        public event Action Degisti;

        /// <summary>Bölüm kitaplığı (kurulu paketler).</summary>
        public BolumKitapligi Kitaplik => _kitaplik;

        /// <summary>Kitaplıkta en az bir paket kurulu mu? Değilse istekler yerleşik kaynağa gider.</summary>
        public bool PaketVar => _kitaplik.KuruluPaketler.Count > 0;

        /// <summary>
        /// Sıradaki bölümün numarası: oyuncunun ilerlemesi, ya da geliştirici bir bölüm seçtiyse o.
        /// </summary>
        public int SiradakiNumara =>
            !PaketVar && _yerlesik != null ? _yerlesik.SiradakiNumara : _secili ?? Math.Max(1, _oyuncu().EnYuksekBolum);

        /// <summary>Geliştirici seçimi; ilerlemeye uyuluyorsa null.</summary>
        public int? GelistiriciSecimi => _secili;

        // ------------------------------------------------------------------ IBolumKaynagi

        public BolumTanimi SiradakiBolum() => Tanimla(SiradakiNumara);

        /// <summary>
        /// Paket kipinde sıra oyuncunun ilerlemesinden çıkar: kazanılan bölüm ilerlemeyi zaten artırmıştır
        /// (<see cref="BolumAkisi"/>). Geliştirici bir bölüm seçtiyse seçim bir ilerler.
        /// </summary>
        public void Ilerle()
        {
            if (!PaketVar && _yerlesik != null)
            {
                _yerlesik.Ilerle();
                return;
            }

            if (_secili.HasValue)
            {
                GelistiriciSec(_secili.Value + 1);
                return;
            }

            Degisti?.Invoke();
        }

        /// <summary>
        /// Geliştirici kısayolu: oyuncunun ilerlemesine dokunmadan oynanacak bölümü kaydırır. Seçim ilerlemeye
        /// eşitlenince yeniden ilerlemeye uyulur.
        /// </summary>
        public void GelistiriciAtla(int fark)
        {
            if (!PaketVar && _yerlesik != null)
            {
                _yerlesik.GelistiriciAtla(fark);
                return;
            }

            GelistiriciSec(SiradakiNumara + fark);
        }

        /// <summary>Kurtarma bölümünde özel ödül ve can kuralı (GDD 10.2.4, 10.2.8) <see cref="BolumAkisi.Kurtarma"/> ile konur.</summary>
        public void AkisiHazirla(BolumAkisi akis)
        {
            if (!PaketVar && _yerlesik != null)
            {
                _yerlesik.AkisiHazirla(akis);
                return;
            }

            akis.Kurtarma = _kitaplik.Erisim(akis.Bolum) == BolumErisimi.Hazir
                && KurtarmaDurumu(akis.Bolum) == KurtarmaBolumuDurumu.KurtarmaBolumu;

            // Paketin kendi kurtarma bölümü yenidir; uygulamayla gelen sahne ise tekrar döner ve hızlanır (GDD 10.2.14).
            akis.KurtarmaTekrari = akis.Kurtarma && _kitaplik.KurtarmaBolumu(_kurtarma.Esleme.KurtarmaNo) == null
                ? _kurtarma.Esleme.Tekrar
                : 0;
        }

        // ------------------------------------------------------------------ Seçim ve tanım

        /// <summary>Verilen ilerleme bölümünün tanımı; paket yokken yerleşik kaynaktan.</summary>
        public BolumTanimi Tanimla(int numara)
        {
            if (!PaketVar && _yerlesik != null)
            {
                return _yerlesik.Tanimla(numara);
            }

            var etiket = _etiketler.Etiket(numara);
            var erisim = _kitaplik.Erisim(numara);
            if (erisim != BolumErisimi.Hazir)
            {
                return new BolumTanimi(numara, erisim, KurtarmaBolumuDurumu.NormalAkis, null, etiket);
            }

            var durum = KurtarmaDurumu(numara);
            if (durum == KurtarmaBolumuDurumu.KurtarmaBolumu)
            {
                int kurtarmaNo = _kurtarma.Esleme.KurtarmaNo;
                var miniOyun = _kitaplik.KurtarmaMiniOyunu(kurtarmaNo);
                if (miniOyun != null)
                {
                    // GDD 10.2.7: mini oyuna bağlı kurtarma bölümünde eşleştirme tahtası yoktur.
                    return new BolumTanimi(numara, erisim, durum, null, etiket, miniOyun);
                }

                var bolum = _kitaplik.KurtarmaBolumu(kurtarmaNo) ?? _yerlesikKurtarma(_kurtarma.Esleme.Tema);
                return new BolumTanimi(numara, erisim, durum, bolum, etiket);
            }

            return new BolumTanimi(numara, erisim, durum, _kitaplik.Bolum(numara), etiket);
        }

        /// <summary>
        /// İlerleme bölümünün kurtarma durumu (GDD 10.2): normal akış, kurtarma bölümü ya da yedek bölüm. Tema paketi
        /// yoksa beklenmez, yedek bölüm kullanılır. Kurtarma bölümünün içeriği (eşleştirme ya da mini oyun dosyası)
        /// ne pakette ne uygulamada varsa da yedek bölüm oynanır ve uyarı yazılır.
        /// </summary>
        public KurtarmaBolumuDurumu KurtarmaDurumu(int numara)
        {
            var durum = _kurtarma.BolumeGel(numara);
            if (durum == KurtarmaBolumuDurumu.PaketBekleniyor && _kurtarma.YedegiKullan())
            {
                durum = KurtarmaBolumuDurumu.YedekBolum;
            }

            if (durum == KurtarmaBolumuDurumu.KurtarmaBolumu && !KurtarmaIcerigiVar(_kurtarma.Esleme))
            {
                Debug.LogWarning($"CatRoyal: {numara}. bölüme bağlı {_kurtarma.Esleme.KurtarmaNo}. kurtarma bölümü pakette yok; yedek bölüm oynanıyor.");
                durum = KurtarmaBolumuDurumu.YedekBolum;
            }

            return durum;
        }

        private bool KurtarmaIcerigiVar(KurtarmaEslemesi esleme) =>
            _kitaplik.KurtarmaMiniOyunu(esleme.KurtarmaNo) != null
            || _kitaplik.KurtarmaBolumu(esleme.KurtarmaNo) != null
            || _yerlesikKurtarma(esleme.Tema) != null;

        /// <summary>Verilen bölümdeki ya da ondan sonraki ilk kurtarma bölümü (ana ekrandaki "kurtarmaya N bölüm").</summary>
        public KurtarmaEslemesi SiradakiKurtarma(int numara) => _takvim.Siradaki(numara);

        /// <summary>Her kurtarma temasının ilk geldiği bölüm ve içeriği (ana ekrandaki macera listesi), geliş sırasıyla.</summary>
        public IReadOnlyList<(KurtarmaEslemesi Esleme, BolumVerisi Bolum)> Kurtarmalar()
        {
            const int TaranacakBolum = 200;
            return _takvim.Eslemeler(TaranacakBolum)
                .GroupBy(e => e.Tema)
                .Select(g => (Esleme: g.First(), Bolum: _yerlesikKurtarma(g.Key)))
                .Where(k => k.Bolum != null)
                .OrderBy(k => k.Esleme.IlerlemeBolumu)
                .ToList();
        }

        /// <summary>
        /// İlerleme bölümünün oynanan verisi (engel tanıtımları önceki bölümlerin türlerine bakar); okunamıyorsa null.
        /// </summary>
        public BolumVerisi Bolum(int numara) =>
            !PaketVar && _yerlesik != null ? _yerlesik.Bolum(numara) : _kitaplik.Bolum(numara);

        /// <summary>
        /// Geliştirici kısayolu: oyuncunun ilerlemesine dokunmadan oynanacak bölümü seçer; null ya da ilerlemeye eşit
        /// numara seçimi bırakır. Oyunun parçası değildir.
        /// </summary>
        public void GelistiriciSec(int? numara)
        {
            if (!PaketVar && _yerlesik != null)
            {
                _yerlesik.GelistiriciSec(numara);
                return;
            }

            _secili = numara.HasValue ? Math.Max(1, numara.Value) : (int?)null;
            if (_secili.HasValue && _secili.Value == Math.Max(1, _oyuncu().EnYuksekBolum))
            {
                _secili = null;
            }

            Degisti?.Invoke();
        }

        // ------------------------------------------------------------------ Paketler ve sunucu

        /// <summary>
        /// Paketi kitaplığa kurar (uygulamayla gelen, diskten okunan ya da çalışma anında kurulan deneme paketi).
        /// </summary>
        /// <returns>Kurulduysa true (aynı ya da daha yeni sürüm kuruluysa false).</returns>
        /// <exception cref="Cekirdek.Veri.BolumVerisiHatasi">Paket bozuksa; kitaplık değişmez.</exception>
        public bool PaketKur(BolumPaketiVerisi paket)
        {
            bool kuruldu = _kitaplik.Kur(paket);
            if (kuruldu)
            {
                Degisti?.Invoke();
            }

            return kuruldu;
        }

        /// <summary>
        /// Sunucuyla eşitler (GDD 8.11.1, 10.2.6): yayımlanmış en yüksek bölümü alır, yeni ya da güncellenmiş paketleri
        /// indirip kurar, öne çekilen kurtarma bölümlerini uygular. Bir şey değiştiyse <see cref="Degisti"/> yayınlanır.
        /// </summary>
        /// <returns>Bu çağrıda kurulan paketler (diske yazılmak için). Sunucuya ulaşılamadıysa boş.</returns>
        public IReadOnlyList<BolumPaketiVerisi> Esitle(ISunucu sunucu)
        {
            int onceYayimlanan = _kitaplik.YayimlananEnYuksekBolum;
            var kurulan = _kitaplik.Esitle(sunucu);

            bool takvimDegisti = false;
            var yapilandirma = sunucu.Yapilandirma();
            if (yapilandirma.Basarili)
            {
                takvimDegisti = OneCekilenleriAyarla(yapilandirma.Deger.OneCekilenKurtarmaBolumleri);
            }

            if (kurulan.Count > 0 || takvimDegisti || onceYayimlanan != _kitaplik.YayimlananEnYuksekBolum)
            {
                Degisti?.Invoke();
            }

            return kurulan;
        }

        /// <summary>
        /// Deney grubunda öne çekilen kurtarma bölümleri (GDD 10.2.6). Geçersiz liste uygulanmaz, eskisi kalır.
        /// </summary>
        /// <returns>Takvim değiştiyse true.</returns>
        private bool OneCekilenleriAyarla(IReadOnlyList<int> oneCekilen)
        {
            oneCekilen = oneCekilen ?? Array.Empty<int>();
            if (oneCekilen.SequenceEqual(_oneCekilen))
            {
                return false;
            }

            try
            {
                KurtarmaAkisiniKur(oneCekilen);
                return true;
            }
            catch (ArgumentException hata)
            {
                Debug.LogWarning("CatRoyal: öne çekilen kurtarma bölümleri uygulanmadı: " + hata.Message);
                return false;
            }
        }

        private void KurtarmaAkisiniKur(IReadOnlyList<int> oneCekilen)
        {
            _takvim = new KurtarmaTakvimi(_p, oneCekilen.Count == 0 ? null : oneCekilen.ToList());
            _kurtarma = new KurtarmaAkisi(_takvim, _temaPaketiVar, no => _kitaplik.KurtarmaMiniOyunu(no) != null);
            _oneCekilen = oneCekilen.ToList();
        }
    }
}
