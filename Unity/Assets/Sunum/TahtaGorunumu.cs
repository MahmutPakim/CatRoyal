using System;
using System.Collections;
using System.Collections.Generic;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Zamanlama;
using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Tahtanın görünümü. Çekirdeği yalnızca olay listesi üzerinden izler: bir hamlenin olaylarını
    /// <see cref="OlayZamanlayici"/>'nın çizelgesine göre oynatır, sonunda görünümü tahtayla eşitler.
    ///
    /// Süreler burada değil, zamanlayıcıdadır (sunum_ parametreleri ve <see cref="SabitSureler"/>; GDD 0.4); oyunun
    /// sonucu bu sürelerden hiçbirine bağlı değildir. Oynatmayı görünümün kendi saati yürütür (<see cref="Update"/>):
    /// <see cref="Oynat"/>'ı çalıştıran eşyordam durdurulsa bile oynatma biter, olaylar kaybolmaz.
    /// </summary>
    public sealed class TahtaGorunumu : MonoBehaviour
    {
        private readonly Dictionary<int, GameObject> _taslar = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, Konum> _tasKonumlari = new Dictionary<int, Konum>();
        private readonly List<GameObject> _hucreSusleri = new List<GameObject>();
        private readonly List<Animasyon> _animasyonlar = new List<Animasyon>();
        private readonly Dictionary<Konum, Hale> _haleler = new Dictionary<Konum, Hale>();
        private readonly List<(Konum Merkez, long Adim)> _bombaMerkezleri = new List<(Konum, long)>();
        private readonly HashSet<(Konum, long, long)> _cizilenHalkalar = new HashSet<(Konum, long, long)>();

        private Tahta _tahta;
        private Material _malzeme;
        private Transform _zeminKoku;
        private Transform _tasKoku;
        private Transform _ustKoku;
        private Transform _efektKoku;

        private OynatmaAkisi _akis;
        private double _saat;
        private double _oynatmaBasi;
        private bool _esitlemeBekliyor;

        /// <summary>Olaylar oynatılıyor mu? Oynatma sürerken girdi alınmaz.</summary>
        public bool Mesgul { get; private set; }

        /// <summary>
        /// Oturumun o an oynanan tahtası. Çok ekranlı bölümde (GDD 8.9) ekran değişince görünüm bu tahtaya geçer.
        /// </summary>
        public Func<Tahta> GuncelTahta { get; set; }

        /// <summary>
        /// Bir olayın animasyonu başladı (çizelgedeki <see cref="OlayZamani.Baslangic"/> anında). Bir hamlenin her olayı
        /// tam bir kez ve liste sırasıyla bildirilir; oynatma atlanır, yarıda kesilir ya da görünüm kapanırsa
        /// başlamamış olaylar o anda sırayla bildirilir. Görünmeyen olaylar (sayaç, hedef vb.) da kendi anında gelir.
        /// </summary>
        public event Action<Olay> OlayBasladi;

        /// <summary>Oynatmanın zamanlayıcısı; <see cref="Kur"/> sunum_ parametrelerinden kurar.</summary>
        public OlayZamanlayici Zamanlayici { get; private set; }

        /// <summary>Süren oynatmanın başından geçen süre (sn); oynatma yoksa 0.</summary>
        public double OynatmaSaati => _akis?.Saat ?? 0;

        private SabitSureler Sabit => Zamanlayici?.SabitSureler ?? VarsayilanSabitler;

        private static readonly SabitSureler VarsayilanSabitler = new SabitSureler();

        public void Kur(Tahta tahta, ParametreTablosu parametreler)
        {
            // Yarım kalmış oynatma varsa olayları kaybolmasın.
            OlaylariBosalt();
            Mesgul = false;

            _tahta = tahta;

            // Süreler yalnızca sunuma aittir; çekirdek bu parametreleri okumaz. 13 sunum_ parametresi burada okunur.
            Zamanlayici = new OlayZamanlayici(new ParametreTablosuKaynagi(parametreler));

            if (_malzeme == null)
            {
                var golgelendirici = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                _malzeme = new Material(golgelendirici);
            }

            _zeminKoku = KokOlustur(_zeminKoku, "Zemin");
            _tasKoku = KokOlustur(_tasKoku, "Taslar");
            _ustKoku = KokOlustur(_ustKoku, "UstKatmanlar");
            _efektKoku = KokOlustur(_efektKoku, "Efektler");
            Esitle();
        }

        private Transform KokOlustur(Transform eski, string ad)
        {
            if (eski != null)
            {
                Destroy(eski.gameObject);
            }

            var kok = new GameObject(ad).transform;
            kok.SetParent(transform, false);
            return kok;
        }

        // ------------------------------------------------------------------ Koordinatlar

        /// <summary>Hücrenin dünya konumu: satır 1 en üstte, sütun 1 en solda (GDD 0.5).</summary>
        public Vector3 DunyaKonumu(Konum konum) => transform.position + new Vector3(
            (konum.Sutun - 1) - ((_tahta.SutunSayisi - 1) * 0.5f),
            ((_tahta.SatirSayisi - 1) * 0.5f) - (konum.Satir - 1),
            0f);

        public Konum? HucreBul(Vector3 dunya)
        {
            var yerel = dunya - transform.position;
            int sutun = Mathf.RoundToInt(yerel.x + ((_tahta.SutunSayisi - 1) * 0.5f)) + 1;
            int satir = Mathf.RoundToInt(((_tahta.SatirSayisi - 1) * 0.5f) - yerel.y) + 1;
            var konum = new Konum(satir, sutun);
            return _tahta.Oynanabilir(konum) ? konum : (Konum?)null;
        }

        // ------------------------------------------------------------------ Eşitleme

        /// <summary>Görünümü tahtanın o anki durumundan baştan kurar; süren efektler biter.</summary>
        public void Esitle()
        {
            _esitlemeBekliyor = false;
            if (_tahta == null || _tasKoku == null)
            {
                return;
            }

            AnimasyonlariBitir();

            // Sözlükteki taşlar ve küçülerek kalkmakta olanlar: taş kökünün bütün çocukları.
            CocuklariYokEt(_tasKoku);
            CocuklariYokEt(_efektKoku);
            _taslar.Clear();
            _tasKonumlari.Clear();
            _haleler.Clear();
            HucreSusleriniYenile();

            foreach (var konum in _tahta.TumKonumlar())
            {
                var tas = _tahta[konum].Tas;
                if (_tahta[konum].Oynanabilir && tas != null)
                {
                    TasOlustur(tas, DunyaKonumu(konum), konum);
                }
            }
        }

        private static void CocuklariYokEt(Transform kok)
        {
            if (kok == null) return;
            for (int i = kok.childCount - 1; i >= 0; i--)
            {
                Destroy(kok.GetChild(i).gameObject);
            }
        }

        /// <summary>Hücre arka planları, zemin ve üst katmanlar tahtadan yeniden çizilir.</summary>
        private void HucreSusleriniYenile()
        {
            foreach (var nesne in _hucreSusleri)
            {
                if (nesne != null) Destroy(nesne);
            }

            _hucreSusleri.Clear();

            foreach (var konum in _tahta.TumKonumlar())
            {
                var hucre = _tahta[konum];
                if (!hucre.Oynanabilir)
                {
                    continue;
                }

                var merkez = DunyaKonumu(konum);
                _hucreSusleri.Add(Sekil("Hucre", GorselKatalogu.HucreZemini(), merkez, -1, _zeminKoku));

                // Zemin katmanı hücre zemininin üstüne çizilir; katman sayısı dosyada gösterilmiyorsa noktalarla.
                if (hucre.AltKatman != null)
                {
                    var altGorsel = GorselKatalogu.Katman(hucre.AltKatman.Tanim, hucre.AltKatman.Katman);
                    var alt = Sekil("AltKatman", altGorsel, merkez, 0, _zeminKoku);
                    _hucreSusleri.Add(alt);
                    if (!hucre.AltKatman.Tanim.Yayilir && !altGorsel.KatmanliDosya)
                    {
                        NoktalariEkle(alt.transform, hucre.AltKatman.Katman, NoktaTuru.AltKatman, 1, -0.36f);
                    }
                }

                if (hucre.UstKatman != null)
                {
                    var ustGorsel = GorselKatalogu.Katman(hucre.UstKatman.Tanim, hucre.UstKatman.Katman);
                    var ust = Sekil("UstKatman", ustGorsel, merkez, 20, _ustKoku);
                    if (!ustGorsel.KatmanliDosya)
                    {
                        NoktalariEkle(ust.transform, hucre.UstKatman.Katman, NoktaTuru.UstKatman, 21, 0.36f);
                    }

                    _hucreSusleri.Add(ust);
                }
            }
        }

        // ------------------------------------------------------------------ Taş nesneleri

        private GameObject TasOlustur(Tas tas, Vector3 konum, Konum? hucre)
        {
            if (_taslar.TryGetValue(tas.Kimlik, out var eski) && eski != null)
            {
                AnimasyonlariIptalEt(eski);
                Destroy(eski);
            }

            GameObject nesne;
            if (tas.Tur == TasTuru.Normal)
            {
                nesne = Sekil("Tas", GorselKatalogu.Tas(tas.Renk), konum, 10, _tasKoku);
            }
            else if (tas.Tur == TasTuru.Engel)
            {
                nesne = EngelOlustur(tas, konum);
            }
            else
            {
                nesne = Sekil(OzelTasAdi(tas.Tur), GorselKatalogu.Ozel(tas.Tur), konum, 10, _tasKoku);

                // Çizgi taşı tek görseldir (yatay); dikey çizgi için 90° döndürülür.
                if (tas.Tur == TasTuru.Cizgi && tas.CizgiYonu == Yon.Dikey)
                {
                    nesne.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                }
            }

            _taslar[tas.Kimlik] = nesne;
            if (hucre.HasValue)
            {
                _tasKonumlari[tas.Kimlik] = hucre.Value;
            }
            else
            {
                _tasKonumlari.Remove(tas.Kimlik);
            }

            return nesne;
        }

        private static string OzelTasAdi(TasTuru tur)
        {
            switch (tur)
            {
                case TasTuru.Cizgi: return "Cizgi";
                case TasTuru.Bomba: return "Bomba";
                case TasTuru.Gudumlu: return "Gudumlu";
                default: return "RenkKuresi";
            }
        }

        private GameObject EngelOlustur(Tas tas, Vector3 konum)
        {
            var gorsel = GorselKatalogu.Engel(tas.Engel, tas.Katman);
            var nesne = Sekil("Engel", gorsel, konum, 10, _tasKoku);
            if (!gorsel.KatmanliDosya)
            {
                NoktalariEkle(nesne.transform, tas.Katman, NoktaTuru.Engel, 12, 0f);
            }

            return nesne;
        }

        /// <summary>Hasar alan engelin görünümünü kalan katmana göre yeniler (katmanlı dosya ya da noktalar).</summary>
        private void EngelGorseliniYenile(GameObject nesne, EngelTanimi tanim, int katman)
        {
            var gorsel = GorselKatalogu.Engel(tanim, katman);
            var cizici = nesne.GetComponent<SpriteRenderer>();
            cizici.sprite = gorsel.Sprite;
            cizici.color = gorsel.Renk;
            nesne.transform.localScale = Vector3.one * gorsel.Olcek;
            for (int i = nesne.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(nesne.transform.GetChild(i).gameObject);
            }

            ParcalariEkle(nesne.transform, gorsel, cizici.sortingOrder);
            if (!gorsel.KatmanliDosya)
            {
                NoktalariEkle(nesne.transform, katman, NoktaTuru.Engel, 12, 0f);
            }
        }

        /// <summary>Kalan katman sayısını küçük noktalarla gösterir.</summary>
        private void NoktalariEkle(Transform ust, int adet, NoktaTuru tur, int sira, float y)
        {
            for (int i = ust.childCount - 1; i >= 0; i--)
            {
                if (ust.GetChild(i).name == "Nokta") Destroy(ust.GetChild(i).gameObject);
            }

            if (adet <= 1)
            {
                return;
            }

            var gorsel = GorselKatalogu.Nokta(tur);
            for (int i = 0; i < adet; i++)
            {
                var nokta = Sekil("Nokta", gorsel, ust.position, sira, ust);
                nokta.transform.localPosition = new Vector3((i - ((adet - 1) * 0.5f)) * 0.2f, y, 0f);
            }
        }

        /// <summary>Katalogdan gelen görseli çizen nesne; yer tutucunun ek parçaları alt nesne olarak eklenir.</summary>
        private GameObject Sekil(string ad, GorselKarsiligi gorsel, Vector3 konum, int sira, Transform ust)
        {
            var nesne = new GameObject(ad);
            nesne.transform.SetParent(ust, false);
            nesne.transform.position = konum;
            nesne.transform.localScale = Vector3.one * gorsel.Olcek;
            var cizici = nesne.AddComponent<SpriteRenderer>();
            cizici.sprite = gorsel.Sprite;
            cizici.color = gorsel.Renk;
            cizici.sortingOrder = sira;
            cizici.sharedMaterial = _malzeme;
            ParcalariEkle(nesne.transform, gorsel, sira);
            return nesne;
        }

        private void ParcalariEkle(Transform ust, GorselKarsiligi gorsel, int sira)
        {
            foreach (var parca in gorsel.Parcalar)
            {
                var alt = new GameObject(parca.Ad);
                alt.transform.SetParent(ust, false);
                alt.transform.localScale = Vector3.one * parca.Olcek;
                var cizici = alt.AddComponent<SpriteRenderer>();
                cizici.sprite = parca.Sprite;
                cizici.color = parca.Renk;
                cizici.sortingOrder = sira + parca.SiraArtisi;
                cizici.sharedMaterial = _malzeme;
            }
        }

        private GameObject TasNesnesi(int kimlik) =>
            _taslar.TryGetValue(kimlik, out var nesne) && nesne != null ? nesne : null;

        private int? HucredekiKimlik(Konum konum)
        {
            foreach (var cift in _tasKonumlari)
            {
                if (cift.Value == konum)
                {
                    return cift.Key;
                }
            }

            return null;
        }

        private GameObject HucredekiTas(Konum konum)
        {
            var kimlik = HucredekiKimlik(konum);
            return kimlik.HasValue ? TasNesnesi(kimlik.Value) : null;
        }

        /// <summary>Hücrede görünen taşı hemen kaldırır (yerine yeni taş konacak).</summary>
        private void HucreyiBosalt(Konum konum)
        {
            var kimlik = HucredekiKimlik(konum);
            if (!kimlik.HasValue)
            {
                return;
            }

            var nesne = TasNesnesi(kimlik.Value);
            _taslar.Remove(kimlik.Value);
            _tasKonumlari.Remove(kimlik.Value);
            if (nesne != null)
            {
                AnimasyonlariIptalEt(nesne);
                Destroy(nesne);
            }
        }

        /// <summary>Taş tahtadan kalktı: eşlemeden hemen çıkar, nesnesi küçülerek kaybolur.</summary>
        private void TasiKaldir(int kimlik, double bas)
        {
            var nesne = TasNesnesi(kimlik);
            _taslar.Remove(kimlik);
            _tasKonumlari.Remove(kimlik);
            if (nesne != null)
            {
                AnimasyonlariIptalEt(nesne);
                Kucult(nesne, bas, Sabit.Kuculme);
            }
        }

        // ------------------------------------------------------------------ Olay oynatma

        /// <summary>
        /// Bir hamlenin olaylarını zamanlayıcının çizelgesine göre oynatır; bitince görünümü tahtayla eşitler.
        /// Çizelgede başlangıcı 0 olan olaylar bu çağrının ilk adımında hemen başlar (ve <see cref="OlayBasladi"/>).
        /// Oynatmayı görünüm yürütür; dönen eşyordam yalnız oynatmanın bitmesini bekler.
        /// </summary>
        public IEnumerator Oynat(IReadOnlyList<Olay> olaylar)
        {
            var akis = OynatmayaBasla(olaylar);
            while (akis != null && ReferenceEquals(_akis, akis))
            {
                yield return null;
            }
        }

        /// <summary>
        /// Süren oynatmayı hemen bitirir: başlamamış olaylar sırayla <see cref="OlayBasladi"/> ile bildirilir, efektler
        /// biter ve görünüm tahtayla eşitlenir.
        /// </summary>
        public void Atla()
        {
            if (_akis == null)
            {
                return;
            }

            var akis = _akis;
            akis.Atla(OlayiAtla);
            if (ReferenceEquals(_akis, akis))
            {
                OynatmayiBitir();
            }
        }

        private OynatmaAkisi OynatmayaBasla(IReadOnlyList<Olay> olaylar)
        {
            if (_akis != null)
            {
                // Önceki oynatma bitmeden yeni hamle gelmez (Mesgul), ama gelirse önceki olaylar kaybolmasın.
                Atla();
            }

            var cizelge = Zamanlayici.Hesapla(olaylar);
            var akis = new OynatmaAkisi(cizelge);
            _akis = akis;
            _oynatmaBasi = _saat;
            _bombaMerkezleri.Clear();
            _cizilenHalkalar.Clear();
            Mesgul = true;

            if (!isActiveAndEnabled)
            {
                // Kapalı görünüm oynatmaz; olaylar yine de bildirilir.
                Atla();
                return akis;
            }

            akis.Ilerle(0, OlayiBaslat, OlayiAtla);
            if (ReferenceEquals(_akis, akis) && akis.Bitti)
            {
                OynatmayiBitir();
            }

            return akis;
        }

        private void Update()
        {
            double gecen = Time.deltaTime;
            _saat += gecen;

            if (_akis != null)
            {
                var akis = _akis;
                akis.Ilerle(gecen, OlayiBaslat, OlayiAtla);
                if (ReferenceEquals(_akis, akis) && akis.Bitti)
                {
                    OynatmayiBitir();
                    return;
                }
            }

            AnimasyonlariIlerlet();
        }

        private void OnEnable()
        {
            if (_esitlemeBekliyor)
            {
                Esitle();
            }
        }

        private void OnDisable()
        {
            // Görünüm oynatma sürerken kapandı (bölümden çıkış): olaylar kaybolmaz, eşitleme açılınca yapılır.
            // Kapanırken nesne oluşturulmaz (sahne kapanıyor olabilir).
            OlaylariBosalt();
            Mesgul = false;
        }

        /// <summary>Süren oynatmanın başlamamış olaylarını bildirir ve oynatmayı eşitlemeden kapatır.</summary>
        private void OlaylariBosalt()
        {
            if (_akis == null)
            {
                return;
            }

            var akis = _akis;
            _akis = null;
            akis.Atla(OlayiAtla);
            AnimasyonlariBitir();
            _esitlemeBekliyor = true;
        }

        private void OynatmayiBitir()
        {
            _akis = null;
            AnimasyonlariBitir();

            // Ekran değiştiyse (GDD 8.9.1) görünüm yeni ekranın tahtasına geçer.
            Tahta guncel = null;
            try
            {
                guncel = GuncelTahta?.Invoke();
            }
            catch (Exception hata)
            {
                Debug.LogException(hata);
            }

            if (guncel != null)
            {
                _tahta = guncel;
            }

            Esitle();
            Mesgul = false;
        }

        private void OlayiBaslat(OlayZamani kayit)
        {
            try
            {
                OlayiUygula(kayit);
            }
            catch (Exception hata)
            {
                // Bir efektin hatası oynatmayı durdurmasın; son eşitleme görünümü düzeltir.
                Debug.LogException(hata);
            }

            Bildir(kayit.Olay);
        }

        private void OlayiAtla(OlayZamani kayit) => Bildir(kayit.Olay);

        private void Bildir(Olay olay)
        {
            try
            {
                OlayBasladi?.Invoke(olay);
            }
            catch (Exception hata)
            {
                Debug.LogException(hata);
            }
        }

        private void OlayiUygula(OlayZamani kayit)
        {
            // Animasyonlar çizelgedeki andan başlar; olay bir karenin ortasına düştüyse animasyon o kadar ilerlemiş olur.
            double bas = _oynatmaBasi + kayit.Baslangic;
            double sure = kayit.Sure;

            switch (kayit.Olay)
            {
                case TaslarYerDegistirdi degisim:
                    YerDegistir(degisim.Cikilan, degisim.Gidilen, false, bas, sure);
                    break;

                case GecersizHamle gecersiz:
                    // GDD 2.3.4: taşlar "yanlış hamle" animasyonuyla geri döner.
                    YerDegistir(gecersiz.Cikilan, gecersiz.Gidilen, true, bas, sure);
                    break;

                case ImkansizHamle imkansiz:
                    // GDD 2.3.2: "imkânsız hamle" geri bildirimi.
                    Salla(HucredekiTas(imkansiz.Cikilan), bas, sure);
                    break;

                case GrupPatladi grup:
                    foreach (int kimlik in grup.PatlayanTasKimlikleri)
                    {
                        TasiKaldir(kimlik, bas);
                    }

                    break;

                case OzelTasDogdu dogum:
                    Belir(dogum.Tas, dogum.Konum, bas, sure);
                    break;

                case KatmanBirakildi _:
                    HucreSusleriniYenile();
                    break;

                case TahtaKaristirildi _:
                    Esitle();
                    break;

                case TehlikeYayildi tehlike:
                    Belir(tehlike.Tehlike, tehlike.Nereye, bas, sure);
                    break;

                case OgeToplandi toplanan:
                    TasiKaldir(toplanan.Oge.Kimlik, bas);
                    break;

                case RenkKuresiFirlatildi firlatma:
                    Belir(firlatma.Kure, firlatma.Konum, bas, sure);
                    break;

                case TakviyeKondu takviye:
                    Belir(takviye.Tas, takviye.Konum, bas, sure);
                    break;

                case EkranDegisti _:
                    // GDD 8.9.1: geçiş bekleyişinden sonra görünüm yeni ekranın durulmuş tahtasına geçer. Sonraki olaylar
                    // yeni ekranın ara durumuna göredir ve bu ara durum elde yoktur (GuncelTahta son durumu verir); o
                    // olaylar oynatılmaz, geçiş anında sırayla bildirilir.
                    if (GuncelTahta != null)
                    {
                        _akis.KesimKoy(kayit.Bitis);
                    }

                    break;

                case TasDustu _:
                case TasGirdi _:
                case TasCaprazKaydi _:
                    Dus(kayit, bas);
                    break;

                case AdimliOlay adimli:
                    AdimliOlayiUygula(adimli, bas, sure);
                    break;
            }
        }

        private void AdimliOlayiUygula(AdimliOlay olay, double bas, double sure)
        {
            var merkez = OlayZamanlayici.BombaMerkezi(olay);
            if (merkez.HasValue)
            {
                _bombaMerkezleri.Add((merkez.Value, olay.Adim));
            }

            switch (olay)
            {
                case HucreVuruldu vurus:
                    Vurus(vurus, bas);
                    break;

                case TasPatladi patlama:
                    TasiKaldir(patlama.Tas.Kimlik, bas);
                    break;

                case OzelTasEtkinlesti etkinlesme:
                    // Tek başına tetiklenen küre ışınları bitene dek yerinde kalır (RenkKuresiTukendi); kombinasyona
                    // harcanan küre ise hemen kalkar (GDD 4.3.7–4.3.10).
                    if (etkinlesme.Tas.Tur != TasTuru.RenkKuresi || etkinlesme.Tetik == Tetik.Kombinasyon)
                    {
                        TasiKaldir(etkinlesme.Tas.Kimlik, bas);
                    }

                    break;

                case KombinasyonCalisti kombinasyon:
                    KombinasyonParlamasi(kombinasyon, bas);
                    break;

                case RenkKuresiTetiklendi tetik:
                    // GDD 3.5.3: zincirle vurulan küre hemen etkinleşmez; bekleme süresince nabız gibi atar.
                    Nabiz(TasNesnesi(tetik.Kure.Kimlik), bas, sure);
                    break;

                case RenkSecildi secim:
                    RenkHalesi(secim, bas, sure);
                    break;

                case RenkKuresiTukendi tukenme:
                    TasiKaldir(tukenme.Kure.Kimlik, bas);
                    HaleyiSondur(tukenme.Konum, bas);
                    break;

                case EngelHasarAldi hasar:
                    var engel = TasNesnesi(hasar.Engel.Kimlik);
                    if (hasar.Kirildi)
                    {
                        TasiKaldir(hasar.Engel.Kimlik, bas);
                    }
                    else if (engel != null)
                    {
                        EngelGorseliniYenile(engel, hasar.Engel.Engel, hasar.KalanKatman);
                        Salla(engel, bas, Sabit.Sallanma);
                    }

                    break;

                case TasDonustu donusum:
                    Donustur(donusum, bas, sure);
                    break;

                case GudumluKalkti kalkis:
                    Uc(kalkis, bas, sure);
                    break;

                case GudumluIndi inis:
                    Parlat(inis.Hedef, VurusRengi(VurusTuru.Gudumlu), 1.2f, bas, Sabit.Parlama);
                    break;

                case IsinGonderildi isin:
                    Isin(isin, bas);
                    break;

                case KatmanHasarAldi _:
                case ZeminYayildi _:
                    // Katmanlar tahtadan okunur; olay sırasında yeniden çizilir.
                    HucreSusleriniYenile();
                    break;
            }
        }

        // ------------------------------------------------------------------ Olayların görünümü

        private static Color VurusRengi(VurusTuru tur)
        {
            switch (tur)
            {
                case VurusTuru.Cizgi: return new Color(1f, 0.95f, 0.55f, 0.85f);
                case VurusTuru.Bomba: return new Color(1f, 0.55f, 0.2f, 0.85f);
                case VurusTuru.Gudumlu: return new Color(0.3f, 0.9f, 0.95f, 0.85f);
                case VurusTuru.RenkIsini: return new Color(1f, 0.6f, 0.95f, 0.85f);
                case VurusTuru.TahtaTemizleme: return new Color(0.75f, 0.55f, 1f, 0.9f);
                default: return new Color(1f, 1f, 1f, 0.8f);
            }
        }

        /// <summary>
        /// Vurulan hücre türüne göre renkli parlar. Bomba halkasında (GDD 3.3.2) merkezden o halkaya kadar büyüyen bir
        /// dalga da çizilir; tahta temizleme halkaları (4.3.10) mor ve iri parlar.
        /// </summary>
        private void Vurus(HucreVuruldu vurus, double bas)
        {
            float olcek = vurus.Tur == VurusTuru.TahtaTemizleme ? 1.15f : 1f;
            Parlat(vurus.Konum, VurusRengi(vurus.Tur), olcek, bas, Sabit.Parlama);

            if (vurus.Tur != VurusTuru.Bomba)
            {
                return;
            }

            foreach (var (merkez, adim) in _bombaMerkezleri)
            {
                long halka = vurus.Adim - adim;
                int uzaklik = Math.Max(Math.Abs(vurus.Konum.Satir - merkez.Satir), Math.Abs(vurus.Konum.Sutun - merkez.Sutun));
                if (halka >= 1 && uzaklik == halka && _cizilenHalkalar.Add((merkez, adim, halka)))
                {
                    HalkaDalgasi(merkez, (int)halka, bas);
                }
            }
        }

        /// <summary>Bomba halkası: merkezde (2k+1) hücrelik kareye büyüyüp sönen yarı saydam dalga.</summary>
        private void HalkaDalgasi(Konum merkez, int halka, double bas)
        {
            var gorsel = GorselKatalogu.Parlama();
            var dalga = Sekil("BombaHalkasi", gorsel, DunyaKonumu(merkez), 24, _efektKoku);
            var cizici = dalga.GetComponent<SpriteRenderer>();
            var renk = VurusRengi(VurusTuru.Bomba);
            float ilk = gorsel.Olcek * ((2 * halka) - 1);
            float son = gorsel.Olcek * ((2 * halka) + 1);
            AnimasyonEkle(dalga, bas, Sabit.Parlama, oran =>
            {
                dalga.transform.localScale = Vector3.one * Mathf.Lerp(ilk, son, oran);
                cizici.color = new Color(renk.r, renk.g, renk.b, 0.3f * (1f - oran));
            }, () => Destroy(dalga));
        }

        private void Parlat(Konum konum, Color renk, float olcek, double bas, double sure)
        {
            var gorsel = GorselKatalogu.Parlama();
            var parlama = Sekil("Parlama", gorsel, DunyaKonumu(konum), 30, _efektKoku);
            parlama.transform.localScale = Vector3.one * (gorsel.Olcek * olcek);
            var cizici = parlama.GetComponent<SpriteRenderer>();
            AnimasyonEkle(parlama, bas, sure,
                oran => cizici.color = new Color(renk.r, renk.g, renk.b, renk.a * (1f - oran)),
                () => Destroy(parlama));
        }

        /// <summary>Kombinasyonun merkezinde büyüyüp sönen beyaz parlama: iki taşın birleştiği an.</summary>
        private void KombinasyonParlamasi(KombinasyonCalisti kombinasyon, double bas)
        {
            var gorsel = GorselKatalogu.Parlama();
            var parlama = Sekil("Kombinasyon", gorsel, DunyaKonumu(kombinasyon.Merkez), 31, _efektKoku);
            var cizici = parlama.GetComponent<SpriteRenderer>();
            AnimasyonEkle(parlama, bas, Sabit.KombinasyonParlamasi, oran =>
            {
                parlama.transform.localScale = Vector3.one * (gorsel.Olcek * Mathf.Lerp(1f, 2.6f, oran));
                cizici.color = new Color(1f, 1f, 1f, 0.9f * (1f - oran));
            }, () => Destroy(parlama));
        }

        /// <summary>Tahtaya yeni taş konur (doğum, yayılan tehlike, fırlatılan küre, takviye) ve büyüyerek belirir.</summary>
        private void Belir(Tas tas, Konum konum, double bas, double sure)
        {
            HucreyiBosalt(konum);
            Buyut(TasOlustur(tas, DunyaKonumu(konum), konum), bas, sure);
        }

        /// <summary>
        /// Renk küresi kombinasyonunda taş özel taşa döner (GDD 4.3.7–4.3.9): önce büyüyerek belirir, sonra bir sonraki
        /// adıma kadar nabız gibi atar. Küre + bombada bu, dönüşümden patlamaya kadarki beklemedir (4.3.8).
        /// </summary>
        private void Donustur(TasDonustu donusum, double bas, double sure)
        {
            if (donusum.EskiTas != null)
            {
                var eski = TasNesnesi(donusum.EskiTas.Kimlik);
                _taslar.Remove(donusum.EskiTas.Kimlik);
                _tasKonumlari.Remove(donusum.EskiTas.Kimlik);
                if (eski != null)
                {
                    AnimasyonlariIptalEt(eski);
                    Destroy(eski);
                }
            }

            HucreyiBosalt(donusum.Konum);
            var nesne = TasOlustur(donusum.YeniTas, DunyaKonumu(donusum.Konum), donusum.Konum);
            var hedef = nesne.transform.localScale;
            double belirme = Math.Min(sure, Sabit.Belirme);
            AnimasyonEkle(nesne, bas, sure, oran =>
            {
                double gecen = oran * sure;
                float olcek;
                if (gecen < belirme)
                {
                    olcek = Mathf.Lerp(0.2f, 1.15f, (float)(gecen / belirme));
                }
                else
                {
                    // Bekleme: belirme süresi kadar periyotla atar.
                    double faz = (gecen - belirme) / Math.Max(Sabit.Belirme, 1e-3);
                    olcek = 1.15f - (0.15f * Mathf.Cos((float)(faz * Math.PI)));
                }

                nesne.transform.localScale = hedef * olcek;
            }, () => nesne.transform.localScale = hedef);
        }

        /// <summary>Zincirle vurulan kürenin beklemesi: büyüyüp küçülür ve döner.</summary>
        private void Nabiz(GameObject nesne, double bas, double sure)
        {
            if (nesne == null)
            {
                return;
            }

            var olcek = nesne.transform.localScale;
            var donme = nesne.transform.localRotation;
            AnimasyonEkle(nesne, bas, sure, oran =>
            {
                nesne.transform.localScale = olcek * (1f + (0.18f * Mathf.Sin(oran * Mathf.PI * 3f)));
                nesne.transform.localRotation = donme * Quaternion.Euler(0, 0, -360f * oran);
            }, () =>
            {
                nesne.transform.localScale = olcek;
                nesne.transform.localRotation = donme;
            });
        }

        /// <summary>
        /// Küre rengini seçti: kürenin arkasında seçilen renkte bir hale yanar. İkinci renkte (GDD 3.6.3, çift renk)
        /// hale renk geçişi süresince eski renkten yenisine döner ve atar.
        /// </summary>
        private void RenkHalesi(RenkSecildi secim, double bas, double sure)
        {
            var yeniRenk = GorselKatalogu.Tas(secim.Renk).Renk;
            yeniRenk.a = 0.75f;

            if (!_haleler.TryGetValue(secim.KureHucresi, out var hale) || hale.Nesne == null)
            {
                var gorsel = GorselKatalogu.Parlama();
                var nesne = Sekil("RenkHalesi", gorsel, DunyaKonumu(secim.KureHucresi), 9, _efektKoku);
                hale = new Hale(nesne, new Color(1f, 1f, 1f, 0f), gorsel.Olcek * 1.35f);
                _haleler[secim.KureHucresi] = hale;
            }

            var cizici = hale.Nesne.GetComponent<SpriteRenderer>();
            var eskiRenk = hale.Renk;
            var olcek = hale.Olcek;
            bool gecis = secim.RenkSirasi >= 2;
            double animasyon = gecis ? sure : Math.Min(sure, Sabit.Belirme);
            hale.Renk = yeniRenk;
            AnimasyonEkle(hale.Nesne, bas, animasyon, oran =>
            {
                cizici.color = Color.Lerp(eskiRenk, yeniRenk, oran);
                float atis = gecis ? 0.2f * Mathf.Sin(oran * Mathf.PI * 4f) : 0f;
                hale.Nesne.transform.localScale = Vector3.one * (olcek * (gecis ? 1f + atis : Mathf.Lerp(0.5f, 1f, oran)));
            }, () =>
            {
                cizici.color = yeniRenk;
                hale.Nesne.transform.localScale = Vector3.one * olcek;
            });
        }

        private void HaleyiSondur(Konum konum, double bas)
        {
            if (!_haleler.TryGetValue(konum, out var hale))
            {
                return;
            }

            _haleler.Remove(konum);
            if (hale.Nesne == null)
            {
                return;
            }

            AnimasyonlariIptalEt(hale.Nesne);
            var cizici = hale.Nesne.GetComponent<SpriteRenderer>();
            var renk = hale.Renk;
            var nesne = hale.Nesne;
            AnimasyonEkle(nesne, bas, Sabit.Kuculme,
                oran => cizici.color = new Color(renk.r, renk.g, renk.b, renk.a * (1f - oran)),
                () => Destroy(nesne));
        }

        /// <summary>Renk küresinin ışını (GDD 3.5.4): küreden hedefe uzanan ve sönen ışık; ardışık ışınlar tek tek görünür.</summary>
        private void Isin(IsinGonderildi isin, double bas)
        {
            var gorsel = GorselKatalogu.Isin();
            var a = DunyaKonumu(isin.KureHucresi);
            var b = DunyaKonumu(isin.Hedef);
            var nesne = Sekil("Isin", gorsel, a, 35, _efektKoku);
            Uzat(nesne, a, b, 0.18f);
            var cizici = nesne.GetComponent<SpriteRenderer>();
            var renk = gorsel.Renk;
            AnimasyonEkle(nesne, bas, Sabit.IsinIzi,
                oran => cizici.color = new Color(renk.r, renk.g, renk.b, renk.a * (1f - oran)),
                () => Destroy(nesne));
        }

        /// <summary>
        /// Güdümlü kalkar ve inişe kadar (çizelgedeki süre) hedefe uçar; taşıdığı çizgi ya da bomba altında görünür.
        /// Hedefsiz kalkışta yükselip söner.
        /// </summary>
        private void Uc(GudumluKalkti kalkis, double bas, double sure)
        {
            var a = DunyaKonumu(kalkis.Kalkis);
            var ucan = Sekil("Ucan", GorselKatalogu.UcanGudumlu(), a, 40, _efektKoku);
            if (kalkis.Yuk != GudumluYuku.Yok)
            {
                var yuk = Sekil("Yuk", GorselKatalogu.Ozel(kalkis.Yuk == GudumluYuku.Cizgi ? TasTuru.Cizgi : TasTuru.Bomba), a, 39, ucan.transform);
                yuk.transform.localScale = Vector3.one * 1.2f;
            }

            if (!kalkis.Hedef.HasValue)
            {
                var cizici = ucan.GetComponent<SpriteRenderer>();
                var renk = cizici.color;
                AnimasyonEkle(ucan, bas, Math.Max(sure, Sabit.Parlama), oran =>
                {
                    ucan.transform.position = a + (Vector3.up * oran);
                    cizici.color = new Color(renk.r, renk.g, renk.b, renk.a * (1f - oran));
                }, () => Destroy(ucan));
                return;
            }

            var b = DunyaKonumu(kalkis.Hedef.Value);
            var iz = Sekil("Iz", GorselKatalogu.Parlama(), a, 38, _efektKoku);
            Uzat(iz, a, b, 0.12f);
            var izCizici = iz.GetComponent<SpriteRenderer>();
            var izRengi = VurusRengi(VurusTuru.Gudumlu);
            AnimasyonEkle(iz, bas, Math.Max(sure, Sabit.IsinIzi),
                oran => izCizici.color = new Color(izRengi.r, izRengi.g, izRengi.b, 0.5f * (1f - oran)),
                () => Destroy(iz));

            AnimasyonEkle(ucan, bas, sure, oran =>
            {
                // Hafif yay: ortada yarım hücre yukarıda.
                ucan.transform.position = Vector3.Lerp(a, b, oran) + (Vector3.up * (0.5f * Mathf.Sin(oran * Mathf.PI)));
            }, () => Destroy(ucan));
        }

        /// <summary>
        /// Düşme (GDD 5.1.4): taş çizelgedeki başlangıcında durgun başlar, <see cref="SunumSureleri.DusmeMesafesi"/> kadar
        /// yol alır, çizelgedeki süre sonunda oturur. Yol, çizelgenin <see cref="OlayZamani.Mesafe"/>'sidir: bir sütunun
        /// taşları aynı yolu aynı anda alır, böylece sütun bir bütün olarak iner. S1-28 yalnız eğriyi ve oturma esnemesini
        /// değiştirir.
        /// </summary>
        private void Dus(OlayZamani kayit, double bas)
        {
            Tas tas;
            Konum hedef;
            Vector3 baslangic;
            double yol;
            switch (kayit.Olay)
            {
                case TasDustu dusme:
                    tas = dusme.Tas;
                    hedef = dusme.Nereye;
                    baslangic = DunyaKonumu(dusme.Nereden);
                    yol = Math.Abs(dusme.Nereye.Satir - dusme.Nereden.Satir);
                    break;
                case TasCaprazKaydi kayma:
                    tas = kayma.Tas;
                    hedef = kayma.Nereye;
                    baslangic = DunyaKonumu(kayma.Nereden);
                    yol = 1;
                    break;
                default:
                    var giris = (TasGirdi)kayit.Olay;
                    tas = giris.Tas;
                    hedef = giris.Nereye;

                    // Yeni taş giriş kuyruğundaki yerinden (hedefin Mesafe hücre üstünden) iner.
                    baslangic = DunyaKonumu(giris.Nereye) + (Vector3.up * (float)kayit.Mesafe);
                    yol = kayit.Mesafe;
                    break;
            }

            var son = DunyaKonumu(hedef);
            var nesne = TasNesnesi(tas.Kimlik) ?? TasOlustur(tas, baslangic, hedef);

            // Düşen taşın başka konum hareketi (sallanma, önceki düşme) biter; küre beklemesi gibi ölçek hareketleri sürer.
            AnimasyonlariIptalEt(nesne, yalnizKonum: true);
            _tasKonumlari[tas.Kimlik] = hedef;
            nesne.transform.position = baslangic;

            // Yolu Mesafe'den kısa olan taş (sütunda üsttekini bekleyen) önce yerinde durur, sonra aynı hızla iner.
            double mesafe = kayit.Mesafe;
            double gorunenYol = Math.Min(yol, mesafe);
            double sure = kayit.Sure;
            var sureler = Zamanlayici.Sureler;
            AnimasyonEkle(nesne, bas, sure, oran =>
            {
                double kalan = mesafe - Math.Min(sureler.DusmeMesafesi(oran * sure), mesafe);
                float u = gorunenYol <= 0 ? 0f : (float)(Math.Min(kalan, gorunenYol) / gorunenYol);
                nesne.transform.position = Vector3.Lerp(son, baslangic, u);
            }, () => nesne.transform.position = son, konum: true);
        }

        private void YerDegistir(Konum a, Konum b, bool geriDon, double bas, double sure)
        {
            var birinci = HucredekiTas(a);
            var ikinci = HucredekiTas(b);
            var konumA = DunyaKonumu(a);
            var konumB = DunyaKonumu(b);

            if (!geriDon)
            {
                var kimlikA = HucredekiKimlik(a);
                var kimlikB = HucredekiKimlik(b);
                if (kimlikA.HasValue) _tasKonumlari[kimlikA.Value] = b;
                if (kimlikB.HasValue) _tasKonumlari[kimlikB.Value] = a;
            }

            var tasiyici = birinci != null ? birinci : ikinci;
            AnimasyonEkle(tasiyici, bas, sure, oran =>
            {
                float o = geriDon ? 1f - Mathf.Abs((2f * oran) - 1f) : oran;
                if (birinci != null) birinci.transform.position = Vector3.Lerp(konumA, konumB, o);
                if (ikinci != null) ikinci.transform.position = Vector3.Lerp(konumB, konumA, o);
            }, () =>
            {
                if (birinci != null) birinci.transform.position = geriDon ? konumA : konumB;
                if (ikinci != null) ikinci.transform.position = geriDon ? konumB : konumA;
            }, konum: true);
        }

        private void Kucult(GameObject nesne, double bas, double sure)
        {
            var baslangic = nesne.transform.localScale;
            AnimasyonEkle(nesne, bas, sure,
                oran => nesne.transform.localScale = baslangic * (1f - oran),
                () => Destroy(nesne));
        }

        private void Buyut(GameObject nesne, double bas, double sure)
        {
            var hedef = nesne.transform.localScale;
            AnimasyonEkle(nesne, bas, sure,
                oran => nesne.transform.localScale = hedef * Mathf.Lerp(0.2f, 1f, oran),
                () => nesne.transform.localScale = hedef);
        }

        private void Salla(GameObject nesne, double bas, double sure)
        {
            if (nesne == null)
            {
                return;
            }

            var merkez = nesne.transform.position;
            AnimasyonEkle(nesne, bas, sure,
                oran => nesne.transform.position = merkez + (Vector3.right * (Mathf.Sin(oran * Mathf.PI * 6f) * 0.06f)),
                () => nesne.transform.position = merkez, konum: true);
        }

        /// <summary>Nesneyi iki nokta arasına uzanan ince bir şerit yapar.</summary>
        private static void Uzat(GameObject nesne, Vector3 a, Vector3 b, float kalinlik)
        {
            var fark = b - a;
            nesne.transform.position = (a + b) * 0.5f;
            nesne.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(fark.y, fark.x) * Mathf.Rad2Deg);
            var sprite = nesne.GetComponent<SpriteRenderer>().sprite;
            var boyut = sprite != null ? sprite.bounds.size : Vector3.one;
            nesne.transform.localScale = new Vector3(
                Mathf.Max(fark.magnitude, 0.01f) / Mathf.Max(boyut.x, 1e-4f),
                kalinlik / Mathf.Max(boyut.y, 1e-4f),
                1f);
        }

        /// <summary>İpucu: olası bir hamlenin iki taşını kısa süre vurgular (GDD 5.8.2).</summary>
        public void IpucuGoster(Konum a, Konum b)
        {
            Salla(HucredekiTas(a), _saat, Sabit.IpucuSallanmasi);
            Salla(HucredekiTas(b), _saat, Sabit.IpucuSallanmasi);
        }

        // ------------------------------------------------------------------ Animasyon çizelgesi

        /// <summary>Görünümün saatine bağlı tek bir animasyon: başlangıç anı, süre, her karedeki adım ve bitiş.</summary>
        private sealed class Animasyon
        {
            public GameObject Nesne;
            public double Baslangic;
            public double Sure;
            public Action<float> Adim;
            public Action Son;

            /// <summary>Nesnenin konumunu süren animasyon (yer değiştirme, sallanma, düşme, uçuş).</summary>
            public bool Konum;
        }

        private sealed class Hale
        {
            public Hale(GameObject nesne, Color renk, float olcek)
            {
                Nesne = nesne;
                Renk = renk;
                Olcek = olcek;
            }

            public GameObject Nesne { get; }
            public Color Renk { get; set; }
            public float Olcek { get; }
        }

        private void AnimasyonEkle(GameObject nesne, double bas, double sure, Action<float> adim, Action son, bool konum = false)
        {
            if (nesne == null)
            {
                return;
            }

            var animasyon = new Animasyon { Nesne = nesne, Baslangic = bas, Sure = sure, Adim = adim, Son = son, Konum = konum };

            // İlk kare hemen uygulanır: nesne bir kare bile animasyonsuz hâlde görünmesin.
            if (!AnimasyonuIlerlet(animasyon))
            {
                _animasyonlar.Add(animasyon);
            }
        }

        /// <returns>Animasyon bittiyse true.</returns>
        private bool AnimasyonuIlerlet(Animasyon animasyon)
        {
            if (animasyon.Nesne == null)
            {
                return true;
            }

            double gecen = _saat - animasyon.Baslangic;
            float oran = animasyon.Sure <= 0 ? 1f : Mathf.Clamp01((float)(gecen / animasyon.Sure));
            animasyon.Adim?.Invoke(oran);
            if (oran >= 1f)
            {
                animasyon.Son?.Invoke();
                return true;
            }

            return false;
        }

        private void AnimasyonlariIlerlet()
        {
            if (_animasyonlar.Count == 0)
            {
                return;
            }

            var kopya = _animasyonlar.ToArray();
            foreach (var animasyon in kopya)
            {
                if (AnimasyonuIlerlet(animasyon))
                {
                    _animasyonlar.Remove(animasyon);
                }
            }
        }

        /// <summary>Süren bütün animasyonları son hâllerine getirir.</summary>
        private void AnimasyonlariBitir()
        {
            while (_animasyonlar.Count > 0)
            {
                var kopya = _animasyonlar.ToArray();
                _animasyonlar.Clear();
                foreach (var animasyon in kopya)
                {
                    if (animasyon.Nesne == null) continue;
                    animasyon.Adim?.Invoke(1f);
                    animasyon.Son?.Invoke();
                }
            }
        }

        /// <summary>Nesnenin süren animasyonlarını bitirmeden bırakır (nesne kalkıyor ya da başka harekete geçiyor).</summary>
        private void AnimasyonlariIptalEt(GameObject nesne, bool yalnizKonum = false)
        {
            if (nesne == null) return;
            _animasyonlar.RemoveAll(a => a.Nesne == nesne && (!yalnizKonum || a.Konum));
        }
    }
}
