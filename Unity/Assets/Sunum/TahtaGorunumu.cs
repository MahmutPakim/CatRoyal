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
        private readonly Dictionary<int, TasGorunusu> _tasGorunusleri = new Dictionary<int, TasGorunusu>();
        private readonly Dictionary<Konum, HucreSusu> _hucreSusleri = new Dictionary<Konum, HucreSusu>();
        private readonly List<Animasyon> _animasyonlar = new List<Animasyon>();
        private readonly Dictionary<Konum, Hale> _haleler = new Dictionary<Konum, Hale>();
        private readonly List<(Konum Merkez, long Adim)> _bombaMerkezleri = new List<(Konum, long)>();
        private readonly HashSet<(Konum, long, long)> _cizilenHalkalar = new HashSet<(Konum, long, long)>();

        // Nesne havuzu (S1-29): görünümün bütün nesneleri (taşlar, hücre süsleri, efektler ve parçaları) aynı yalın
        // nesnedir (GameObject + SpriteRenderer); kalkan nesne yok edilmez, kapalı havuz köküne döner.
        private readonly Stack<GameObject> _havuz = new Stack<GameObject>();
        private readonly HashSet<GameObject> _havuzdakiler = new HashSet<GameObject>();

        // Esitle'nin ara kapları (her çağrıda yeniden ayrılmasın).
        private readonly Dictionary<int, (Tas Tas, Konum Konum)> _istenen = new Dictionary<int, (Tas, Konum)>();
        private readonly List<int> _kalkacaklar = new List<int>();
        private readonly HashSet<GameObject> _eslenenNesneler = new HashSet<GameObject>();

        private Tahta _tahta;
        private Tahta _suslenenTahta;
        private Material _malzeme;
        private Transform _zeminKoku;
        private Transform _tasKoku;
        private Transform _ustKoku;
        private Transform _efektKoku;

        /// <summary>Fırlatılan renk küresinin kalktığı yer (dünya): dolum göstergesinin ucu. Gösterge bildirir.</summary>
        internal Vector3? KureKaynagi { get; set; }
        private Transform _havuzKoku;

        // Taşları tahta alanına kırpan maske: yeni taşlar tahtanın üstünde doğar, çerçevenin arkasından süzülerek girer.
        private SpriteMask _maske;

        // OnDisable sırasında hiyerarşi değiştirilemez; o arada kalkan nesneler sonraki Esitle'de havuza döner.
        private bool _kapaniyor;

        private OynatmaAkisi _akis;
        private TahtaEfektleri _efektler;

        // Hamle içindeki seri (kombo): oyuncunun eşleşmesi 1, ardından düşüşle gelen her yeni patlama dalgası +1.
        private int _kombo;
        private double _sonGrupAni = double.MinValue;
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

        /// <summary>Görünümün bu güne dek oluşturduğu nesne sayısı (havuz boşken; S1-29 ölçümü).</summary>
        internal int OlusturulanNesne { get; private set; }

        /// <summary>Havuzda bekleyen nesne sayısı.</summary>
        internal int HavuzdakiNesne => _havuz.Count;

        /// <summary>
        /// Geliştirme derlemesinde hamle sonunda görünüm tahtayla uyuşmadığı için verilen uyarı sayısı (S1-29).
        /// Yayın derlemesinde denetim yapılmaz, hep 0'dır.
        /// </summary>
        internal int UyusmazlikUyarisi { get; private set; }

        /// <summary>Uyuşmazlık uyarısının başı; testler günlükte bununla arar.</summary>
        internal const string UyusmazlikUyarisiBasi = "TahtaGorunumu uyuşmazlığı";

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

            // Kökler bir kez kurulur; yeni bölümde (yeniden Kur) nesneler yok edilmez, Esitle farkı alır.
            _zeminKoku = KokAl(_zeminKoku, "Zemin");
            _tasKoku = KokAl(_tasKoku, "Taslar");
            _ustKoku = KokAl(_ustKoku, "UstKatmanlar");
            _efektKoku = KokAl(_efektKoku, "Efektler");
            if (_efektler == null)
            {
                _efektler = gameObject.AddComponent<TahtaEfektleri>();
            }

            _efektler.Kur(_malzeme);
            if (_havuzKoku == null)
            {
                _havuzKoku = KokAl(null, "Havuz");
                _havuzKoku.gameObject.SetActive(false);
            }

            MaskeyiKur();
            Esitle();
        }

        /// <summary>
        /// Taş kökünün altındaki her çizici bu maskenin içinde görünür. Maske tahtanın dikdörtgenini kaplar; yanlarda ve
        /// altta, patlarken şişen ya da inişte yayılan kenar taşları kesilmesin diye pay bırakılır. Üstteki pay küçüktür:
        /// giriş kuyruğundaki taşlar orada görünmez.
        /// </summary>
        private void MaskeyiKur()
        {
            if (_maske == null)
            {
                var doku = new Texture2D(4, 4) { name = "TahtaMaskesi" };
                var beyaz = new Color32[16];
                for (int i = 0; i < beyaz.Length; i++) beyaz[i] = new Color32(255, 255, 255, 255);
                doku.SetPixels32(beyaz);
                doku.Apply();
                var nesne = new GameObject("TasMaskesi");
                nesne.transform.SetParent(transform, false);
                _maske = nesne.AddComponent<SpriteMask>();
                _maske.sprite = Sprite.Create(doku, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }

            float yan = 0.6f, alt = 0.6f, ust = 0.12f;
            float genislik = _tahta.SutunSayisi + (2 * yan);
            float yukseklik = _tahta.SatirSayisi + alt + ust;
            _maske.transform.localPosition = new Vector3(0f, (ust - alt) * 0.5f, 0f);
            _maske.transform.localScale = new Vector3(genislik, yukseklik, 1f);
        }

        private Transform KokAl(Transform mevcut, string ad)
        {
            if (mevcut != null)
            {
                return mevcut;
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

        /// <summary>
        /// Görünümü tahtanın o anki durumuna getirir; süren efektler biter. Fark alarak çalışır (S1-29): tahtada aynı
        /// kimlikle ve aynı görünüşle duran taşın nesnesi korunur, yalnız yerine ve dinlenme ölçeğine getirilir;
        /// kalkan taşlar ve efektler havuza döner, yeni taşlar havuzdan alınır. Hücre süslerinden yalnız değişen
        /// hücreninkiler yenilenir.
        /// </summary>
        public void Esitle()
        {
            _esitlemeBekliyor = false;
            if (_tahta == null || _tasKoku == null)
            {
                return;
            }

            GirisiBitir();

            AnimasyonlariBitir();

            CocuklariIadeEt(_efektKoku);
            _haleler.Clear();
            HucreSusleriniYenile();

            _istenen.Clear();
            foreach (var konum in _tahta.TumKonumlar())
            {
                var tas = _tahta[konum].Tas;
                if (_tahta[konum].Oynanabilir && tas != null)
                {
                    _istenen[tas.Kimlik] = (tas, konum);
                }
            }

            // Tahtada olmayan, nesnesi kalmamış ya da görünüşü değişmiş taşlar kalkar.
            _kalkacaklar.Clear();
            foreach (var cift in _taslar)
            {
                if (!_istenen.TryGetValue(cift.Key, out var hedef)
                    || !Canli(cift.Value)
                    || !_tasGorunusleri.TryGetValue(cift.Key, out var gorunus)
                    || !gorunus.Anahtar.Equals(GorunusAnahtari(hedef.Tas)))
                {
                    _kalkacaklar.Add(cift.Key);
                }
            }

            foreach (int kimlik in _kalkacaklar)
            {
                Iade(_taslar[kimlik]);
                _taslar.Remove(kimlik);
                _tasKonumlari.Remove(kimlik);
                _tasGorunusleri.Remove(kimlik);
            }

            // Taş kökünde eşlemesiz nesne kalmasın (küçülerek kalkan, kapanırken yarım kalan).
            _eslenenNesneler.Clear();
            foreach (var nesne in _taslar.Values)
            {
                _eslenenNesneler.Add(nesne);
            }

            for (int i = _tasKoku.childCount - 1; i >= 0; i--)
            {
                var cocuk = _tasKoku.GetChild(i).gameObject;
                if (!_eslenenNesneler.Contains(cocuk))
                {
                    Iade(cocuk);
                }
            }

            foreach (var cift in _istenen)
            {
                var (tas, konum) = cift.Value;
                if (_taslar.TryGetValue(cift.Key, out var nesne))
                {
                    var gorunus = _tasGorunusleri[cift.Key];
                    var t = nesne.transform;
                    t.position = DunyaKonumu(konum);
                    t.localScale = gorunus.Olcek;
                    t.localRotation = gorunus.Donme;
                    _tasKonumlari[cift.Key] = konum;
                }
                else
                {
                    TasOlustur(tas, DunyaKonumu(konum), konum);
                }
            }
        }

        private void CocuklariIadeEt(Transform kok)
        {
            if (kok == null) return;
            for (int i = kok.childCount - 1; i >= 0; i--)
            {
                Iade(kok.GetChild(i).gameObject);
            }
        }

        /// <summary>Bir hücrenin süsleri ve onları belirleyen tahta durumu (oynanabilirlik ve katmanlar).</summary>
        private sealed class HucreSusu
        {
            public (bool, KatmanTanimi, int, KatmanTanimi, int) Anahtar;
            public readonly List<GameObject> Nesneler = new List<GameObject>();
        }

        private static (bool, KatmanTanimi, int, KatmanTanimi, int) SusAnahtari(Hucre hucre) => (
            hucre.Oynanabilir,
            hucre.AltKatman?.Tanim, hucre.AltKatman?.Katman ?? 0,
            hucre.UstKatman?.Tanim, hucre.UstKatman?.Katman ?? 0);

        /// <summary>
        /// Hücre arka planları, zemin ve üst katmanlar tahtadan çizilir; yalnız durumu değişen hücrelerinki yenilenir.
        /// Görünüm başka bir tahtaya geçtiyse (yeni bölüm, yeni ekran) hepsi yenilenir.
        /// </summary>
        private void HucreSusleriniYenile()
        {
            if (!ReferenceEquals(_suslenenTahta, _tahta))
            {
                foreach (var sus in _hucreSusleri.Values)
                {
                    foreach (var nesne in sus.Nesneler) Iade(nesne);
                }

                _hucreSusleri.Clear();
                _suslenenTahta = _tahta;
            }

            foreach (var konum in _tahta.TumKonumlar())
            {
                var hucre = _tahta[konum];
                var anahtar = SusAnahtari(hucre);
                if (_hucreSusleri.TryGetValue(konum, out var sus))
                {
                    if (sus.Anahtar.Equals(anahtar))
                    {
                        continue;
                    }

                    foreach (var nesne in sus.Nesneler) Iade(nesne);
                    sus.Nesneler.Clear();
                }
                else
                {
                    sus = new HucreSusu();
                    _hucreSusleri[konum] = sus;
                }

                sus.Anahtar = anahtar;
                if (!hucre.Oynanabilir)
                {
                    continue;
                }

                var merkez = DunyaKonumu(konum);
                sus.Nesneler.Add(Sekil("Hucre", GorselKatalogu.HucreZemini(), merkez, -1, _zeminKoku));

                // Tahta çerçevesi: her hücrenin altındaki iki geniş kare birleşip tahtanın şeklini izleyen altın kenar olur.
                sus.Nesneler.Add(CerceveKaresi(merkez, 1.30f, new Color(0.45f, 0.20f, 0.10f), -6));
                sus.Nesneler.Add(CerceveKaresi(merkez, 1.25f, new Color(1f, 0.76f, 0.28f), -5));
                sus.Nesneler.Add(CerceveKaresi(merkez, 1.13f, new Color(0.25f, 0.12f, 0.38f), -4));

                // Zemin katmanı hücre zemininin üstüne çizilir; katman sayısı dosyada gösterilmiyorsa noktalarla.
                if (hucre.AltKatman != null)
                {
                    var altGorsel = GorselKatalogu.Katman(hucre.AltKatman.Tanim, hucre.AltKatman.Katman);
                    var alt = Sekil("AltKatman", altGorsel, merkez, 0, _zeminKoku);
                    sus.Nesneler.Add(alt);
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

                    sus.Nesneler.Add(ust);
                }
            }
        }

        // ------------------------------------------------------------------ Nesne havuzu (S1-29)

        /// <summary>Nesne kullanımda mı (yok edilmemiş ve havuzda değil)?</summary>
        private bool Canli(GameObject nesne) => nesne != null && !_havuzdakiler.Contains(nesne);

        /// <summary>Havuzdan yalın bir nesne alır (havuz boşsa oluşturur); yerel dönüşümü sıfırlanmış olarak verir.</summary>
        private GameObject NesneAl(string ad, Transform ust)
        {
            GameObject nesne = null;
            while (_havuz.Count > 0 && nesne == null)
            {
                nesne = _havuz.Pop();
                if (nesne != null)
                {
                    _havuzdakiler.Remove(nesne);
                }
            }

            if (nesne == null)
            {
                nesne = new GameObject(ad);
                var yeni = nesne.AddComponent<SpriteRenderer>();
                yeni.sharedMaterial = _malzeme;
                OlusturulanNesne++;
            }
            else
            {
                nesne.name = ad;
            }

            var t = nesne.transform;
            t.SetParent(ust, false);

            // Havuzdaki nesne başka bir kökten gelmiş olabilir: maske kullanımı her alışta yeniden belirlenir.
            nesne.GetComponent<SpriteRenderer>().flipX = false;
            nesne.GetComponent<SpriteRenderer>().maskInteraction = _tasKoku != null && (ust == _tasKoku || ust.IsChildOf(_tasKoku))
                ? SpriteMaskInteraction.VisibleInsideMask
                : SpriteMaskInteraction.None;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return nesne;
        }

        /// <summary>
        /// Nesneyi (çocuklarıyla) havuza döndürür; süren animasyonları biter. İki kez döndürmek zararsızdır.
        /// Görünüm kapanırken hiyerarşi değiştirilemediği için o anda hiçbir şey yapmaz: nesne kökünde kalır, sonraki
        /// <see cref="Esitle"/> döndürür.
        /// </summary>
        private void Iade(GameObject nesne)
        {
            if (nesne == null || _havuzdakiler.Contains(nesne) || _kapaniyor)
            {
                return;
            }

            AnimasyonlariIptalEt(nesne);
            if (_havuzKoku == null)
            {
                Destroy(nesne);
                return;
            }

            var t = nesne.transform;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Iade(t.GetChild(i).gameObject);
            }

            t.SetParent(_havuzKoku, false);
            _havuz.Push(nesne);
            _havuzdakiler.Add(nesne);
        }

        // ------------------------------------------------------------------ Taş nesneleri

        /// <summary>
        /// Taş nesnesinin neye göre çizildiği (görünüş anahtarı) ve dinlenme hâli. Anahtar yalnız görseli belirleyen
        /// alanlardır: normal taşta renk, çizgide yön, engelde tanım ve kalan katman, öteki özel taşlarda tür.
        /// </summary>
        private readonly struct TasGorunusu
        {
            public TasGorunusu((TasTuru, int, Yon?, EngelTanimi, int) anahtar, Vector3 olcek, Quaternion donme)
            {
                Anahtar = anahtar;
                Olcek = olcek;
                Donme = donme;
            }

            public (TasTuru, int, Yon?, EngelTanimi, int) Anahtar { get; }

            public Vector3 Olcek { get; }

            public Quaternion Donme { get; }
        }

        private static (TasTuru, int, Yon?, EngelTanimi, int) GorunusAnahtari(Tas tas)
        {
            switch (tas.Tur)
            {
                case TasTuru.Normal: return (tas.Tur, tas.Renk, null, null, 0);
                case TasTuru.Engel: return (tas.Tur, 0, null, tas.Engel, tas.Katman);
                case TasTuru.Cizgi: return (tas.Tur, 0, tas.CizgiYonu, null, 0);
                default: return (tas.Tur, 0, null, null, 0);
            }
        }

        private GameObject TasOlustur(Tas tas, Vector3 konum, Konum? hucre)
        {
            if (_taslar.TryGetValue(tas.Kimlik, out var eski))
            {
                Iade(eski);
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
            _tasGorunusleri[tas.Kimlik] = new TasGorunusu(GorunusAnahtari(tas), nesne.transform.localScale, nesne.transform.localRotation);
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
        private void EngelGorseliniYenile(int kimlik, GameObject nesne, EngelTanimi tanim, int katman)
        {
            var gorsel = GorselKatalogu.Engel(tanim, katman);
            var cizici = nesne.GetComponent<SpriteRenderer>();
            cizici.sprite = gorsel.Sprite;
            cizici.color = gorsel.Renk;
            nesne.transform.localScale = Vector3.one * gorsel.Olcek;
            CocuklariIadeEt(nesne.transform);

            ParcalariEkle(nesne.transform, gorsel, cizici.sortingOrder);
            if (!gorsel.KatmanliDosya)
            {
                NoktalariEkle(nesne.transform, katman, NoktaTuru.Engel, 12, 0f);
            }

            _tasGorunusleri[kimlik] = new TasGorunusu(
                (TasTuru.Engel, 0, null, tanim, katman), nesne.transform.localScale, nesne.transform.localRotation);
        }

        /// <summary>Kalan katman sayısını küçük noktalarla gösterir.</summary>
        private void NoktalariEkle(Transform ust, int adet, NoktaTuru tur, int sira, float y)
        {
            for (int i = ust.childCount - 1; i >= 0; i--)
            {
                if (ust.GetChild(i).name == "Nokta") Iade(ust.GetChild(i).gameObject);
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

        /// <summary>
        /// Katalogdan gelen görseli çizen nesne (havuzdan); yer tutucunun ek parçaları alt nesne olarak eklenir.
        /// </summary>
        private static Sprite _yuvarlakKare;
        private static Sprite _nisanCercevesi;

        /// <summary>Köşeleri yuvarlak, tek renk, bir birimlik kare.</summary>
        private static Sprite YuvarlakKare() => _yuvarlakKare != null ? _yuvarlakKare : _yuvarlakKare = KareUret(false);

        /// <summary>Güdümlünün hedefini gösteren nişan: kenarlarının ortası açık çerçeve.</summary>
        private static Sprite NisanCercevesi() => _nisanCercevesi != null ? _nisanCercevesi : _nisanCercevesi = KareUret(true);

        private static Sprite KareUret(bool nisan)
        {

            int boy = 128;
            float kose = 12f, yari = boy * 0.5f;
            var doku = new Texture2D(boy, boy, TextureFormat.RGBA32, false) { name = nisan ? "NisanCercevesi" : "YuvarlakKare", wrapMode = TextureWrapMode.Clamp };
            var renkler = new Color32[boy * boy];
            for (int y = 0; y < boy; y++)
            {
                for (int x = 0; x < boy; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - yari) - (yari - 1f - kose), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - yari) - (yari - 1f - kose), 0f);
                    float a = Mathf.Clamp01(kose - Mathf.Sqrt((dx * dx) + (dy * dy)) + 0.5f);
                    if (nisan)
                    {
                        float ex = Mathf.Abs(x + 0.5f - yari), ey = Mathf.Abs(y + 0.5f - yari);
                        a = Mathf.Max(ex, ey) > yari - 14f && Mathf.Min(ex, ey) > 22f ? a : 0f;
                    }

                    renkler[(y * boy) + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            doku.SetPixels32(renkler);
            doku.Apply(false, true);
            return Sprite.Create(doku, new Rect(0, 0, boy, boy), new Vector2(0.5f, 0.5f), boy);
        }

        private GameObject CerceveKaresi(Vector3 konum, float olcek, Color renk, int sira)
        {
            var nesne = NesneAl("Cerceve", _zeminKoku);
            nesne.transform.position = konum;
            nesne.transform.localScale = new Vector3(olcek, olcek, 1f);
            Ciz(nesne, YuvarlakKare(), renk, sira);
            return nesne;
        }

        private GameObject Sekil(string ad, GorselKarsiligi gorsel, Vector3 konum, int sira, Transform ust)
        {
            var nesne = NesneAl(ad, ust);
            nesne.transform.position = konum;
            nesne.transform.localScale = Vector3.one * gorsel.Olcek;
            Ciz(nesne, gorsel.Sprite, gorsel.Renk, sira);
            ParcalariEkle(nesne.transform, gorsel, sira);
            return nesne;
        }

        private static void Ciz(GameObject nesne, Sprite sprite, Color renk, int sira)
        {
            var cizici = nesne.GetComponent<SpriteRenderer>();
            cizici.sprite = sprite;
            cizici.color = renk;
            cizici.sortingOrder = sira;
        }

        private void ParcalariEkle(Transform ust, GorselKarsiligi gorsel, int sira)
        {
            foreach (var parca in gorsel.Parcalar)
            {
                var alt = NesneAl(parca.Ad, ust);
                alt.transform.localScale = Vector3.one * parca.Olcek;
                Ciz(alt, parca.Sprite, parca.Renk, sira + parca.SiraArtisi);
            }
        }

        private GameObject TasNesnesi(int kimlik) =>
            _taslar.TryGetValue(kimlik, out var nesne) && Canli(nesne) ? nesne : null;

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

        /// <summary>Taşı eşlemeden çıkarır; nesnesini döndürür (yoksa null).</summary>
        private GameObject EslemedenCikar(int kimlik)
        {
            var nesne = TasNesnesi(kimlik);
            _taslar.Remove(kimlik);
            _tasKonumlari.Remove(kimlik);
            _tasGorunusleri.Remove(kimlik);
            return nesne;
        }

        /// <summary>Hücrede görünen taşı hemen kaldırır (yerine yeni taş konacak).</summary>
        private void HucreyiBosalt(Konum konum)
        {
            var kimlik = HucredekiKimlik(konum);
            if (kimlik.HasValue)
            {
                Iade(EslemedenCikar(kimlik.Value));
            }
        }

        /// <summary>Taş tahtadan kalktı: eşlemeden hemen çıkar, nesnesi küçülerek kaybolur.</summary>
        private void TasiKaldir(int kimlik, double bas)
        {
            var nesne = EslemedenCikar(kimlik);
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
            GirisiBitir();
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
                OynatmayiBitir(akis);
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
            _kombo = 0;
            _sonGrupAni = double.MinValue;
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
                OynatmayiBitir(akis);
            }

            return akis;
        }

        // Bölüm başı girişi: taşlar maskenin arkasından topluca düşüp seker. Yalnız kökün yerini oynatır; hamle, araç
        // ya da eşitleme gelirse o anda biter.
        private float _giris = -1f;
        private float _isiltiya;
        private readonly List<int> _ozelKimlikler = new List<int>();

        /// <summary>Bölüm başında taşların tahtaya dökülüşünü oynatır; girdiyi bekletmez.</summary>
        public void GirisOynat()
        {
            _giris = 0f;
            GirisiIlerlet(0f);
        }

        /// <summary>Bölüm başı dökülüşü sürüyor: taşlar henüz hücrelerinde değil.</summary>
        internal bool GirisSuruyor => _giris >= 0f;

        private void GirisiBitir()
        {
            if (_giris >= 0f)
            {
                _giris = -1f;
                _tasKoku.localPosition = Vector3.zero;
            }
        }

        private void GirisiIlerlet(float gecen)
        {
            if (_giris < 0f)
            {
                return;
            }

            float bekleme = 0.12f, dusme = 0.42f, sekme = 0.26f;
            _giris += Mathf.Min(gecen, 0.05f);
            float t = _giris - bekleme;
            float y;
            if (t < dusme)
            {
                float o = Mathf.Clamp01(t / dusme);
                y = (_tahta.SatirSayisi + 1f) * (1f - (o * o));
            }
            else if (t < dusme + sekme)
            {
                float o = (t - dusme) / sekme;
                y = 0.32f * 4f * o * (1f - o);
            }
            else
            {
                GirisiBitir();
                return;
            }

            _tasKoku.localPosition = new Vector3(0f, y, 0f);
        }

        /// <summary>Tahta boştayken özel taşlardan biri arada bir ışıldar.</summary>
        private void OzelTaslariIsildat(float gecen)
        {
            if (Mesgul || _efektler == null || _giris >= 0f)
            {
                return;
            }

            _isiltiya -= gecen;
            if (_isiltiya > 0f)
            {
                return;
            }

            _isiltiya = 0.35f;
            _ozelKimlikler.Clear();
            foreach (var cift in _tasGorunusleri)
            {
                var (tur, _, _, _, _) = cift.Value.Anahtar;
                if (tur != TasTuru.Normal && tur != TasTuru.Engel)
                {
                    _ozelKimlikler.Add(cift.Key);
                }
            }

            if (_ozelKimlikler.Count > 0
                && _taslar.TryGetValue(_ozelKimlikler[UnityEngine.Random.Range(0, _ozelKimlikler.Count)], out var nesne)
                && nesne != null)
            {
                _efektler.Isilti(nesne.transform.position);
            }
        }

        private void Update()
        {
            double gecen = Time.deltaTime;
            _saat += gecen;
            GirisiIlerlet((float)gecen);
            OzelTaslariIsildat((float)gecen);

            if (_akis != null)
            {
                var akis = _akis;
                akis.Ilerle(gecen, OlayiBaslat, OlayiAtla);
                if (ReferenceEquals(_akis, akis) && akis.Bitti)
                {
                    OynatmayiBitir(akis);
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
            // Kapanırken nesne oluşturulmaz (sahne kapanıyor olabilir) ve hiyerarşi değiştirilmez: biten efektler
            // yerinde kalır, açılınca Esitle havuza döndürür.
            _kapaniyor = true;
            try
            {
                OlaylariBosalt();
            }
            finally
            {
                _kapaniyor = false;
            }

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

        private void OynatmayiBitir(OynatmaAkisi akis)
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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Oynatma bütünüyle oynandıysa ve görünüm aynı tahtada kaldıysa animasyonların sonu tahtayla aynı olmalı.
            // Atlanan olaylar ve ekran değişimi (yeni tahta) eşitlemeyle kapanır; onlarda uyuşmazlık beklenir.
            if (!akis.Atlandi && (guncel == null || ReferenceEquals(guncel, _tahta)))
            {
                UyusmazligiDenetle();
            }
#endif

            if (guncel != null)
            {
                _tahta = guncel;
            }

            Esitle();
            Mesgul = false;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// Geliştirme denetimi (S1-29): hamle sonunda, eşitlemeden önce görünümdeki taşları tahtayla karşılaştırır.
        /// Uyuşmazlık varsa tek bir özet uyarı verir (Esitle düzeltir); oyunun gidişini etkilemez.
        /// </summary>
        private void UyusmazligiDenetle()
        {
            if (_tahta == null)
            {
                return;
            }

            int eksik = 0, yanlisYer = 0, yanlisGorunus = 0, fazla = 0, tahtadaki = 0;
            var ornekler = new List<string>();
            void Ornek(string metin)
            {
                if (ornekler.Count < 3) ornekler.Add(metin);
            }

            foreach (var konum in _tahta.TumKonumlar())
            {
                var tas = _tahta[konum].Tas;
                if (!_tahta[konum].Oynanabilir || tas == null)
                {
                    continue;
                }

                tahtadaki++;
                var nesne = TasNesnesi(tas.Kimlik);
                if (nesne == null)
                {
                    eksik++;
                    Ornek($"{konum} {tas} görünümde yok");
                }
                else if (!_tasKonumlari.TryGetValue(tas.Kimlik, out var hucre) || hucre != konum
                         || (nesne.transform.position - DunyaKonumu(konum)).sqrMagnitude > 1e-4f)
                {
                    yanlisYer++;
                    Ornek($"{konum} {tas} görünümde başka yerde");
                }
                else if (!_tasGorunusleri.TryGetValue(tas.Kimlik, out var gorunus) || !gorunus.Anahtar.Equals(GorunusAnahtari(tas)))
                {
                    yanlisGorunus++;
                    Ornek($"{konum} {tas} eski görünüşte");
                }
            }

            foreach (var cift in _taslar)
            {
                if (Canli(cift.Value) && !TahtadaMi(cift.Key))
                {
                    fazla++;
                    Ornek($"kimlik {cift.Key} tahtada yok");
                }
            }

            if (eksik + yanlisYer + yanlisGorunus + fazla == 0)
            {
                return;
            }

            UyusmazlikUyarisi++;
            Debug.LogWarning(
                $"{UyusmazlikUyarisiBasi}: hamle sonunda görünüm tahtayla aynı değil ({tahtadaki} taş; eksik {eksik}, " +
                $"yanlış yer {yanlisYer}, yanlış görünüş {yanlisGorunus}, fazla {fazla}). Örnek: {string.Join("; ", ornekler)}. " +
                "Eşitleme düzeltti; oynatma bu olayları eksik çiziyor.",
                this);
        }

        private bool TahtadaMi(int kimlik)
        {
            foreach (var konum in _tahta.TumKonumlar())
            {
                var tas = _tahta[konum].Tas;
                if (tas != null && tas.Kimlik == kimlik && _tahta[konum].Oynanabilir) return true;
            }

            return false;
        }
#endif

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
                    Sesler.Cal(Sesler.Degistir, 1f, 0.55f);
                    break;

                case GecersizHamle gecersiz:
                    // GDD 2.3.4: taşlar "yanlış hamle" animasyonuyla geri döner.
                    YerDegistir(gecersiz.Cikilan, gecersiz.Gidilen, true, bas, sure);
                    Sesler.Cal(Sesler.Degistir, 1f, 0.5f);
                    Sesler.Cal(Sesler.Gecersiz, 1f, 0.45f);
                    break;

                case ImkansizHamle imkansiz:
                    // GDD 2.3.2: "imkânsız hamle" geri bildirimi.
                    Salla(HucredekiTas(imkansiz.Cikilan), bas, sure);
                    Sesler.Cal(Sesler.Gecersiz, 1f, 0.45f);
                    break;

                case GrupPatladi grup:
                    GrupPatlamasi(grup, bas);
                    foreach (int kimlik in grup.PatlayanTasKimlikleri)
                    {
                        PatlamaEfekti(kimlik, 1f);
                        TasiKaldir(kimlik, bas);
                    }

                    break;

                case OzelTasDogdu dogum:
                    Belir(dogum.Tas, dogum.Konum, bas, sure);
                    _efektler?.Pirilti(DunyaKonumu(dogum.Konum), new Color(1f, 0.85f, 0.4f));
                    Sesler.Cal(Sesler.OzelDogdu, 1f, 0.8f);
                    break;

                case KatmanBirakildi _:
                    HucreSusleriniYenile();
                    break;

                case TahtaKaristirildi _:
                    Esitle();
                    Sesler.Cal(Sesler.Karistir, 1f, 0.7f);
                    break;

                case TehlikeYayildi tehlike:
                    Belir(tehlike.Tehlike, tehlike.Nereye, bas, sure);
                    break;

                case OgeToplandi toplanan:
                    PatlamaEfekti(toplanan.Oge.Kimlik, 1.2f);
                    TasiKaldir(toplanan.Oge.Kimlik, bas);
                    Sesler.Cal(Sesler.Toplama, 1f, 0.8f);
                    break;

                case RenkKuresiFirlatildi firlatma:
                    KureyiFirlat(firlatma, bas, sure);
                    Sesler.Cal(Sesler.Gudumlu, 1.1f, 0.7f);
                    break;

                case TakviyeKondu takviye:
                    Belir(takviye.Tas, takviye.Konum, bas, sure);
                    _efektler?.Pirilti(DunyaKonumu(takviye.Konum), new Color(1f, 0.85f, 0.4f));
                    Sesler.Cal(Sesler.OzelDogdu, 1.12f, 0.7f);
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
                    PatlamaEfekti(patlama.Tas.Kimlik, 0.85f);
                    TasiKaldir(patlama.Tas.Kimlik, bas);
                    Sesler.Cal(Sesler.Patlama, UnityEngine.Random.Range(0.95f, 1.2f), 0.45f);
                    break;

                case OzelTasEtkinlesti etkinlesme:
                    OzelTasSesi(etkinlesme);
                    // Tek başına tetiklenen küre ışınları bitene dek yerinde kalır (RenkKuresiTukendi); kombinasyona
                    // harcanan küre ise hemen kalkar (GDD 4.3.7–4.3.10).
                    if (etkinlesme.Tas.Tur != TasTuru.RenkKuresi || etkinlesme.Tetik == Tetik.Kombinasyon)
                    {
                        TasiKaldir(etkinlesme.Tas.Kimlik, bas);
                    }

                    break;

                case KombinasyonCalisti kombinasyon:
                    KombinasyonParlamasi(kombinasyon, bas);
                    _efektler?.Dalga(DunyaKonumu(kombinasyon.Merkez), new Color(1f, 0.95f, 0.8f), 6f);
                    _efektler?.Sars(0.28f, 0.5f);
                    Sesler.Cal(Sesler.Kombinasyon);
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
                    Sesler.Cal(Sesler.Engel, UnityEngine.Random.Range(0.9f, 1.1f), 0.6f);
                    if (hasar.Kirildi)
                    {
                        PatlamaEfekti(hasar.Engel.Kimlik, 1.1f);
                        TasiKaldir(hasar.Engel.Kimlik, bas);
                    }
                    else if (engel != null)
                    {
                        EngelGorseliniYenile(hasar.Engel.Kimlik, engel, hasar.Engel.Engel, hasar.KalanKatman);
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
                    _efektler?.Patlat(DunyaKonumu(inis.Hedef), new Color(0.4f, 0.9f, 1f), 1.5f);
                    _efektler?.Dalga(DunyaKonumu(inis.Hedef), new Color(0.5f, 0.95f, 1f), 1.6f);
                    _efektler?.Sars(0.08f, 0.14f);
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

        // ------------------------------------------------------------------ Efekt ve ses

        /// <summary>
        /// Eşleşen grup patladı: seri sayılır (aynı anda patlayan gruplar tek dalgadır), patlama sesi seri ilerledikçe
        /// tizleşir; ikinci dalgadan başlayarak kombo yazısı ve arpeji gelir.
        /// </summary>
        private void GrupPatlamasi(GrupPatladi grup, double bas)
        {
            if (!grup.Kaskad && _kombo == 0)
            {
                _kombo = 1;
            }
            else if (bas - _sonGrupAni > 0.03)
            {
                _kombo++;
            }

            _sonGrupAni = bas;
            int basamak = Math.Min(_kombo - 1, 9);
            Sesler.Cal(Sesler.Patlama, Mathf.Pow(2f, basamak * 2f / 12f), 0.8f);

            if (_kombo >= 2 && _efektler != null && _tahta != null)
            {
                int seviye = Math.Min(_kombo, 6);
                var merkez = transform.position + (Vector3.up * (_tahta.SatirSayisi * 0.15f));
                _efektler.KomboGoster(Cati.Metinler.Al("kombo." + seviye), seviye, merkez, _tahta.SutunSayisi - 0.6f);
                Sesler.Cal("kombo_" + Math.Min(_kombo, 5), 1f, 0.7f);
                if (_kombo >= 4)
                {
                    _efektler.Sars(0.06f + (0.02f * (_kombo - 4)), 0.3f);
                }
            }
        }

        /// <summary>Taşın patlama efekti (taş eşlemeden çıkmadan, yerini ve rengini okumak için önce çağrılır).</summary>
        private void PatlamaEfekti(int kimlik, float guc)
        {
            if (_efektler == null || !_taslar.TryGetValue(kimlik, out var nesne) || nesne == null)
            {
                return;
            }

            Color renk = new Color(1f, 0.85f, 0.45f);
            if (_tasGorunusleri.TryGetValue(kimlik, out var gorunus))
            {
                var (tur, tasRengi, _, _, _) = gorunus.Anahtar;
                renk = tur == TasTuru.Normal ? TahtaEfektleri.TasRengi(tasRengi)
                    : tur == TasTuru.Engel ? new Color(0.82f, 0.68f, 0.5f)
                    : new Color(1f, 0.85f, 0.45f);
            }

            _efektler.Patlat(nesne.transform.position, renk, guc);
        }

        /// <summary>Özel taş etkinleşti: türüne göre ses, sarsıntı ve dalga.</summary>
        private void OzelTasSesi(OzelTasEtkinlesti etkinlesme)
        {
            var konum = DunyaKonumu(etkinlesme.Konum);
            switch (etkinlesme.Tas.Tur)
            {
                case TasTuru.Cizgi:
                    Sesler.Cal(Sesler.Cizgi, UnityEngine.Random.Range(0.95f, 1.08f), 0.8f);
                    _efektler?.Dalga(konum, new Color(1f, 0.95f, 0.55f), 2.5f);
                    _efektler?.Roket(konum, etkinlesme.Tas.CizgiYonu != Yon.Dikey);
                    _efektler?.Sars(0.07f, 0.2f);
                    break;
                case TasTuru.Bomba:
                    Sesler.Cal(Sesler.Bomba);
                    _efektler?.Dalga(konum, new Color(1f, 0.6f, 0.25f), 4.5f);
                    _efektler?.Duman(konum);
                    _efektler?.Sars(0.22f, 0.45f);
                    break;
                case TasTuru.RenkKuresi:
                    Sesler.Cal(Sesler.Kure);
                    _efektler?.Dalga(konum, new Color(1f, 0.6f, 0.95f), 3.5f);
                    _efektler?.Sars(0.1f, 0.3f);
                    break;
                case TasTuru.Gudumlu:
                    Sesler.Cal(Sesler.Gudumlu, 1f, 0.8f);
                    _efektler?.Dalga(konum, new Color(0.4f, 0.9f, 1f), 2f);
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
            }, () => Iade(dalga));
        }

        private void Parlat(Konum konum, Color renk, float olcek, double bas, double sure)
        {
            var gorsel = GorselKatalogu.Parlama();
            var parlama = Sekil("Parlama", gorsel, DunyaKonumu(konum), 30, _efektKoku);
            parlama.transform.localScale = Vector3.one * (gorsel.Olcek * olcek);
            var cizici = parlama.GetComponent<SpriteRenderer>();
            AnimasyonEkle(parlama, bas, sure,
                oran => cizici.color = new Color(renk.r, renk.g, renk.b, renk.a * (1f - oran)),
                () => Iade(parlama));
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
            }, () => Iade(parlama));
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
                Iade(EslemedenCikar(donusum.EskiTas.Kimlik));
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

            if (!_haleler.TryGetValue(secim.KureHucresi, out var hale) || !Canli(hale.Nesne))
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
            if (!Canli(hale.Nesne))
            {
                return;
            }

            AnimasyonlariIptalEt(hale.Nesne);
            var cizici = hale.Nesne.GetComponent<SpriteRenderer>();
            var renk = hale.Renk;
            var nesne = hale.Nesne;
            AnimasyonEkle(nesne, bas, Sabit.Kuculme,
                oran => cizici.color = new Color(renk.r, renk.g, renk.b, renk.a * (1f - oran)),
                () => Iade(nesne));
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
                () => Iade(nesne));
        }

        /// <summary>
        /// Nişan: hedef hücre uçuş boyunca nabız gibi parlar; oyuncu uçanın nereye gittiğini kalkışta görür.
        /// </summary>
        private void NisanKoy(Vector3 yer, double bas, double sure)
        {
            var nisan = NesneAl("Nisan", _efektKoku);
            nisan.transform.position = yer;
            nisan.transform.localScale = Vector3.one * 1.12f;
            Ciz(nisan, NisanCercevesi(), Color.white, 37);
            var cizici = nisan.GetComponent<SpriteRenderer>();
            var olcek = nisan.transform.localScale;
            AnimasyonEkle(nisan, bas, sure, oran =>
            {
                float nabiz = 0.5f + (0.5f * Mathf.Sin(oran * Mathf.PI * 6f));
                nisan.transform.localScale = olcek * Mathf.Lerp(0.85f, 1.05f, nabiz);
                cizici.color = new Color(1f, Mathf.Lerp(0.45f, 0.85f, nabiz), 0.15f, Mathf.Min(1f, oran * 5f));
            }, () => Iade(nisan));
        }

        /// <summary>
        /// Dolum göstergesi doldu (GDD 3.7.3): küre göstergeden kalkar, dönerek ve yay çizerek hücresine iner.
        /// Göstergenin yeri bilinmiyorsa (<see cref="KureKaynagi"/>) hücrenin üstünden gelir.
        /// </summary>
        private void KureyiFirlat(RenkKuresiFirlatildi firlatma, double bas, double sure)
        {
            var b = DunyaKonumu(firlatma.Konum);
            var a = KureKaynagi ?? b + (Vector3.up * 4f);
            a.z = b.z;
            HucreyiBosalt(firlatma.Konum);
            var nesne = TasOlustur(firlatma.Kure, b, firlatma.Konum);
            var olcek = nesne.transform.localScale;
            nesne.transform.localScale = Vector3.zero;
            NisanKoy(b, bas, sure);

            var ucan = Sekil("Ucan", GorselKatalogu.Ozel(firlatma.Kure.Tur), a, 42, _efektKoku);
            var ucanOlcegi = ucan.transform.localScale;
            float yon = b.x >= a.x ? 1f : -1f;
            AnimasyonEkle(ucan, bas, sure, oran =>
            {
                float yumusak = oran * oran * (3f - (2f * oran));
                var konum = Vector3.Lerp(a, b, yumusak) + (Vector3.right * (yon * 0.9f * Mathf.Sin(yumusak * Mathf.PI)));
                ucan.transform.position = konum;
                ucan.transform.rotation = Quaternion.Euler(0f, 0f, -yon * 360f * yumusak);
                ucan.transform.localScale = ucanOlcegi * (1f + (0.7f * Mathf.Sin(oran * Mathf.PI)));
                _efektler?.UcusIzi(konum);
            }, () =>
            {
                Iade(ucan);
                nesne.transform.localScale = olcek;
                _efektler?.Pirilti(b, new Color(1f, 0.6f, 0.95f));
                Sesler.Cal(Sesler.OzelDogdu, 1f, 0.8f);
            });
        }

        /// <summary>
        /// Güdümlü kalkar ve inişe kadar (çizelgedeki süre) hedefe uçar; taşıdığı çizgi ya da bomba altında görünür.
        /// Hedefsiz kalkışta yükselip söner.
        /// </summary>
        private void Uc(GudumluKalkti kalkis, double bas, double sure)
        {
            var a = DunyaKonumu(kalkis.Kalkis);
            var gorsel = GorselKatalogu.Ozel(TasTuru.Gudumlu);
            var ucan = Sekil("Ucan", gorsel, a, 42, _efektKoku);

            // Koyu kontur: krem uçak krem hücrelerin üstünde kaybolmasın.
            var kontur = NesneAl("Kontur", ucan.transform);
            kontur.transform.localPosition = Vector3.zero;
            kontur.transform.localScale = Vector3.one * 1.13f;
            var konturCizici = kontur.GetComponent<SpriteRenderer>();
            Ciz(kontur, gorsel.Sprite, new Color(0.23f, 0.08f, 0.36f), 41);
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
                }, () => Iade(ucan));
                return;
            }

            var b = DunyaKonumu(kalkis.Hedef.Value);
            var iz = Sekil("Iz", GorselKatalogu.Parlama(), a, 38, _efektKoku);
            Uzat(iz, a, b, 0.12f);
            var izCizici = iz.GetComponent<SpriteRenderer>();
            var izRengi = VurusRengi(VurusTuru.Gudumlu);
            AnimasyonEkle(iz, bas, Math.Max(sure, Sabit.IsinIzi),
                oran => izCizici.color = new Color(izRengi.r, izRengi.g, izRengi.b, 0.5f * (1f - oran)),
                () => Iade(iz));

            NisanKoy(b, bas, sure);

            // Uçak taş boyunda uçar: önce olduğu yerden yükselip büyür (kalkış), sonra yay çizerek hedefe süzülür.
            // Gittiği yöne bakar; sola giderken aynalanır, böylece üstündeki kedi baş aşağı dönmez.
            var ucanCizici = ucan.GetComponent<SpriteRenderer>();
            var ucanOlcegi = ucan.transform.localScale * 1.55f;
            var tepe = a + (Vector3.up * 0.45f);
            float kalkisPayi = 0.22f;
            Vector3 Yol(float oran)
            {
                if (oran < kalkisPayi)
                {
                    float k = oran / kalkisPayi;
                    return Vector3.Lerp(a, tepe, 1f - ((1f - k) * (1f - k)));
                }

                float u = (oran - kalkisPayi) / (1f - kalkisPayi);
                float yumusak = u * u * (3f - (2f * u));
                float yay = 0.6f * Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01(Vector3.Distance(tepe, b) / 2f);
                return Vector3.Lerp(tepe, b, yumusak) + (Vector3.up * yay);
            }

            AnimasyonEkle(ucan, bas, sure, oran =>
            {
                var konum = Yol(oran);
                var ileri = Yol(Mathf.Min(1f, oran + 0.03f)) - konum;
                if (oran >= kalkisPayi * 0.6f && ileri.sqrMagnitude > 1e-6f)
                {
                    bool sola = (b - a).x < -0.01f;
                    float aci = Mathf.Clamp(Mathf.Atan2(ileri.y, Mathf.Abs(ileri.x)) * Mathf.Rad2Deg, -48f, 60f) - 38f;
                    ucanCizici.flipX = sola;
                    konturCizici.flipX = sola;
                    ucan.transform.rotation = Quaternion.Euler(0f, 0f, sola ? -aci : aci);
                }

                float buyume = oran < kalkisPayi ? Mathf.Lerp(0.6f, 1f, oran / kalkisPayi) : 1f;
                ucan.transform.position = konum;
                ucan.transform.localScale = ucanOlcegi * buyume;
                _efektler?.UcusIzi(konum);
            }, () => Iade(ucan));
        }

        /// <summary>
        /// Düşme (GDD 5.1.4, S1-28): taş çizelgedeki başlangıcında durgun başlar, <see cref="SunumSureleri.DusmeMesafesi"/>
        /// kadar yol alır (ivme <c>sunum_dusme_ivmesi</c>, hız en çok <c>sunum_dusme_azami_hizi</c>), çizelgedeki süre
        /// sonunda oturur. Yol, çizelgenin <see cref="OlayZamani.Mesafe"/>'sidir: bir sütunun taşları aynı yolu aynı anda
        /// alır, böylece sütun bir bütün olarak iner. Oturunca <see cref="SabitSureler.InisEsnemesi"/> boyunca yanlara
        /// yayılıp basılarak esner (genlik <see cref="SabitSureler.InisEsnemeGenligi"/>); bu sırada başka bir ölçek
        /// hareketi (küre beklemesi vb.) sürüyorsa esnemez.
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

            // İniş esnemesi taşın dinlenme ölçeğinden yapılır (belirirken düşen taş o an küçük olabilir).
            double esneme = Math.Max(0, Sabit.InisEsnemesi);
            float genlik = (float)Sabit.InisEsnemeGenligi;
            double toplam = sure + esneme;
            var dinlenme = _tasGorunusleri.TryGetValue(tas.Kimlik, out var gorunus) ? gorunus.Olcek : nesne.transform.localScale;

            // Dikey çizgi 90° dönüktür: yerel x ekranda dikeydir.
            bool donuk = Mathf.Abs(Mathf.DeltaAngle(nesne.transform.localEulerAngles.z, 0f)) > 45f;
            bool? esnesin = null;
            bool esnedi = false;
            void DinlenmeyeDon()
            {
                if (esnedi && nesne != null) nesne.transform.localScale = dinlenme;
                esnedi = false;
            }

            AnimasyonEkle(nesne, bas, toplam, oran =>
            {
                double t = oran * toplam;
                if (t < sure)
                {
                    double kalan = mesafe - Math.Min(sureler.DusmeMesafesi(t), mesafe);
                    float u = gorunenYol <= 0 ? 0f : (float)(Math.Min(kalan, gorunenYol) / gorunenYol);
                    nesne.transform.position = Vector3.Lerp(son, baslangic, u);
                    return;
                }

                nesne.transform.position = son;
                if (esnesin == null)
                {
                    Sesler.Cal(Sesler.Dusme, UnityEngine.Random.Range(0.9f, 1.15f), 0.35f);
                }

                esnesin ??= genlik > 0 && esneme > 0 && !BaskaOlcekAnimasyonuVar(nesne);
                if (esnesin == true)
                {
                    float e = genlik * Mathf.Sin((float)Math.Min(1.0, (t - sure) / esneme) * Mathf.PI);
                    float yatay = 1f + e, dikey = 1f - e;
                    nesne.transform.localScale = donuk
                        ? new Vector3(dinlenme.x * dikey, dinlenme.y * yatay, dinlenme.z)
                        : new Vector3(dinlenme.x * yatay, dinlenme.y * dikey, dinlenme.z);
                    esnedi = true;
                }
            }, () =>
            {
                nesne.transform.position = son;
                DinlenmeyeDon();
            }, konum: true, iptal: DinlenmeyeDon);
        }

        /// <summary>Nesnenin konum dışı (ölçek) bir animasyonu sürüyor mu?</summary>
        private bool BaskaOlcekAnimasyonuVar(GameObject nesne)
        {
            foreach (var animasyon in _animasyonlar)
            {
                if (animasyon.Nesne == nesne && !animasyon.Konum) return true;
            }

            return false;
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

            // Her taşın kendi animasyonu olur: biri eşleşip havuza dönünce (Iade animasyonlarını iptal eder) ya da
            // düşmeye geçince öteki yolda kalmasın.
            TasiKaydir(birinci, konumA, konumB, geriDon, bas, sure, one: true);
            TasiKaydir(ikinci, konumB, konumA, geriDon, bas, sure, one: false);
        }

        /// <summary>
        /// Yer değiştiren taş kayar; oyuncunun sürüklediği taş (öndeki) yolun ortasında hafifçe kalkıp büyür ve ötekinin
        /// üstünde çizilir, öteki biraz geri çekilip küçülür. Bitişte (ya da kesilince) ölçek ve çizim sırası eski hâline döner.
        /// </summary>
        private void TasiKaydir(GameObject nesne, Vector3 nereden, Vector3 nereye, bool geriDon, double bas, double sure, bool one)
        {
            if (nesne == null)
            {
                return;
            }

            var dinlenme = nesne.transform.localScale;
            float kalkis = one ? 0.14f : -0.06f;
            int siraFarki = one ? 5 : 0;
            var ciziciler = nesne.GetComponentsInChildren<SpriteRenderer>();
            foreach (var c in ciziciler) c.sortingOrder += siraFarki;
            void Birak()
            {
                if (nesne == null) return;
                nesne.transform.localScale = dinlenme;
                foreach (var c in ciziciler)
                {
                    if (c != null) c.sortingOrder -= siraFarki;
                }

                siraFarki = 0;
            }

            AnimasyonEkle(nesne, bas, sure, oran =>
            {
                float o = geriDon ? 1f - Mathf.Abs((2f * oran) - 1f) : oran;
                float yol = o * o * (3f - (2f * o));
                nesne.transform.position = Vector3.Lerp(nereden, nereye, yol);

                // Geri dönen hamlede taş yol boyunca kalkık kalır, dönüşte iner.
                float yay = geriDon ? Mathf.Sin(oran * Mathf.PI) : Mathf.Sin(o * Mathf.PI);
                nesne.transform.localScale = dinlenme * (1f + (kalkis * yay));
            }, () =>
            {
                nesne.transform.position = geriDon ? nereden : nereye;
                Birak();
            }, konum: true, iptal: Birak);
        }

        /// <summary>
        /// Patlayan taş: önce şişer (ilk üçte bir), sonra hızlanarak küçülüp kaybolur; son anlarda saydamlaşır.
        /// Nesne artık eşlemede olmadığından görsel süre çizelgedeki süreden biraz uzun olabilir.
        /// </summary>
        private void Kucult(GameObject nesne, double bas, double sure)
        {
            var baslangic = nesne.transform.localScale;
            var cizici = nesne.GetComponent<SpriteRenderer>();
            var renk = cizici != null ? cizici.color : Color.white;
            AnimasyonEkle(nesne, bas, Math.Max(sure, 0.18), oran =>
            {
                float olcek = oran < 0.3f
                    ? Mathf.Lerp(1f, 1.28f, Mathf.Sin(oran / 0.3f * Mathf.PI * 0.5f))
                    : 1.28f * (1f - Mathf.Pow((oran - 0.3f) / 0.7f, 2f));
                nesne.transform.localScale = baslangic * olcek;
                if (cizici != null)
                {
                    cizici.color = new Color(renk.r, renk.g, renk.b, renk.a * (oran < 0.6f ? 1f : 1f - ((oran - 0.6f) / 0.4f)));
                }
            }, () => Iade(nesne));
        }

        /// <summary>Yeni taş büyüyerek, hedef boyunu biraz aşıp geri yaylanarak belirir.</summary>
        private void Buyut(GameObject nesne, double bas, double sure)
        {
            var hedef = nesne.transform.localScale;
            AnimasyonEkle(nesne, bas, Math.Max(sure, 0.22), oran =>
            {
                float asma = 2.2f;
                float o = oran - 1f;
                float e = 1f + ((asma + 1f) * o * o * o) + (asma * o * o);
                nesne.transform.localScale = hedef * Mathf.LerpUnclamped(0.2f, 1f, e);
            }, () => nesne.transform.localScale = hedef);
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

        /// <summary>
        /// İpucu (GDD 5.8.2): olası hamlenin iki taşı birbirine doğru iki kez dürtülür ve hafifçe büyür; oyuncu hangi iki
        /// taşı değiştireceğini hareketin yönünden okur.
        /// </summary>
        public void IpucuGoster(Konum a, Konum b)
        {
            var konumA = DunyaKonumu(a);
            var konumB = DunyaKonumu(b);
            IpucuDurt(HucredekiTas(a), konumA, (konumB - konumA).normalized);
            IpucuDurt(HucredekiTas(b), konumB, (konumA - konumB).normalized);
        }

        private void IpucuDurt(GameObject nesne, Vector3 merkez, Vector3 yon)
        {
            if (nesne == null || Mesgul)
            {
                return;
            }

            var dinlenme = nesne.transform.localScale;
            void Birak()
            {
                if (nesne == null) return;
                nesne.transform.position = merkez;
                nesne.transform.localScale = dinlenme;
            }

            AnimasyonEkle(nesne, _saat, Math.Max(Sabit.IpucuSallanmasi, 0.9), oran =>
            {
                // İki dürtme: her biri hızla gider, yaylanarak döner.
                float faz = (oran * 2f) % 1f;
                float d = faz < 0.35f ? Mathf.Sin(faz / 0.35f * Mathf.PI * 0.5f) : Mathf.Cos((faz - 0.35f) / 0.65f * Mathf.PI * 0.5f);
                nesne.transform.position = merkez + (yon * (0.14f * d));
                nesne.transform.localScale = dinlenme * (1f + (0.08f * d));
            }, Birak, konum: true, iptal: Birak);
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

            /// <summary>Animasyon bitmeden bırakılınca (iptal) nesneyi dinlenme hâline döndürür; çoğunda yok.</summary>
            public Action Iptal;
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

        private void AnimasyonEkle(
            GameObject nesne, double bas, double sure, Action<float> adim, Action son, bool konum = false, Action iptal = null)
        {
            if (!Canli(nesne))
            {
                return;
            }

            var animasyon = new Animasyon
            {
                Nesne = nesne, Baslangic = bas, Sure = sure, Adim = adim, Son = son, Konum = konum, Iptal = iptal,
            };

            // İlk kare hemen uygulanır: nesne bir kare bile animasyonsuz hâlde görünmesin.
            if (!AnimasyonuIlerlet(animasyon))
            {
                _animasyonlar.Add(animasyon);
            }
        }

        /// <returns>Animasyon bittiyse true.</returns>
        private bool AnimasyonuIlerlet(Animasyon animasyon)
        {
            if (!Canli(animasyon.Nesne))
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
                    // Önceki animasyonun sonu nesneyi havuza döndürmüş olabilir.
                    if (!Canli(animasyon.Nesne)) continue;
                    animasyon.Adim?.Invoke(1f);
                    animasyon.Son?.Invoke();
                }
            }
        }

        /// <summary>Nesnenin süren animasyonlarını bitirmeden bırakır (nesne kalkıyor ya da başka harekete geçiyor).</summary>
        private void AnimasyonlariIptalEt(GameObject nesne, bool yalnizKonum = false)
        {
            if (nesne == null) return;
            for (int i = _animasyonlar.Count - 1; i >= 0; i--)
            {
                var animasyon = _animasyonlar[i];
                if (animasyon.Nesne == nesne && (!yalnizKonum || animasyon.Konum))
                {
                    _animasyonlar.RemoveAt(i);
                    animasyon.Iptal?.Invoke();
                }
            }
        }
    }
}
