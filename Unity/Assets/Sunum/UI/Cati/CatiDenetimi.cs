#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Arayüz çatısının kabul denetimleri (S1-13, S1-14); yalnız editörde derlenir. Test derlemesine bağlı değildir:
    /// batch kipinde <c>-executeMethod</c> ile çalışır ve sonucu çıkış koduyla verir. Sunum.Testler'e eklenecek
    /// testler aynı yöntemleri çağırır (<see cref="OranlariDenetle"/>, <see cref="ArayuzuDenetle"/>).
    ///
    /// <list type="bullet">
    /// <item><see cref="BatchOranlar"/>: farklı ekran boyutları ve güvenli alanlarla tuval hesabı (saf işlev).</item>
    /// <item><see cref="BatchOyunKipi"/>: Oyun sahnesini oyun kipinde açar; oyunun kendi yöneticisinde deneme ekranı ve
    /// iki pencereyle girdi ve geri tuşu denetlenir, sonra oranlar da denetlenip editör kapanır.</item>
    /// </list>
    /// </summary>
    public static class CatiDenetimi
    {
        private const string OyunKipiAnahtari = "CatRoyal.CatiDenetimi.OyunKipi";
        private const string Onek = "CATI_DENETIMI ";

        /// <summary>Denetlenen ekranlar: ad, piksel boyutu, güvenli alan (sol alt 0,0).</summary>
        public static readonly IReadOnlyList<(string Ad, Vector2 Ekran, Rect Guvenli)> DenemeEkranlari = new[]
        {
            ("16:9 1080x1920", new Vector2(1080, 1920), new Rect(0, 0, 1080, 1920)),
            ("16:9 720x1280", new Vector2(720, 1280), new Rect(0, 0, 720, 1280)),
            ("16:9 1440x2560", new Vector2(1440, 2560), new Rect(0, 0, 1440, 2560)),
            ("16:9 1080x1920 durum çubuğu 72", new Vector2(1080, 1920), new Rect(0, 0, 1080, 1848)),
            ("19.5:9 1170x2532 çentik+ev çizgisi", new Vector2(1170, 2532), new Rect(0, 102, 1170, 2289)),
            ("19.5:9 1080x2340 kesik 80", new Vector2(1080, 2340), new Rect(0, 0, 1080, 2260)),
            ("19.5:9 1080x2340 tam", new Vector2(1080, 2340), new Rect(0, 0, 1080, 2340)),
            ("20:9 1080x2400 kesik 100", new Vector2(1080, 2400), new Rect(0, 0, 1080, 2300)),
            ("4:3 1536x2048 ev çizgisi", new Vector2(1536, 2048), new Rect(0, 40, 1536, 2008)),
            ("4:3 768x1024", new Vector2(768, 1024), new Rect(0, 0, 768, 1024)),
            ("4:3 1668x2224", new Vector2(1668, 2224), new Rect(0, 0, 1668, 2224)),
            ("yatay 16:9 1920x1080 (editör oyun penceresi)", new Vector2(1920, 1080), new Rect(0, 0, 1920, 1080)),
            ("yatay 19.5:9 2532x1170 yan çentik", new Vector2(2532, 1170), new Rect(141, 63, 2250, 1107)),
            ("güvenli alan boş", new Vector2(1080, 2340), new Rect(0, 0, 0, 0)),
            ("güvenli alan ekrandan taşkın", new Vector2(1080, 2340), new Rect(-20, -20, 1200, 2400)),
        };

        /// <summary>Denetim sonucu: geçen ve kalan maddeler.</summary>
        public sealed class Rapor
        {
            public List<string> Gecenler { get; } = new List<string>();

            public List<string> Hatalar { get; } = new List<string>();

            public void Dogrula(bool kosul, string madde)
            {
                (kosul ? Gecenler : Hatalar).Add(madde);
            }
        }

        // ------------------------------------------------------------------ S1-13: oranlar

        /// <summary>Her deneme ekranında tuval hesabında taşma olmadığını denetler (saf; sahne gerekmez).</summary>
        public static Rapor OranlariDenetle(Rapor rapor = null)
        {
            rapor ??= new Rapor();
            foreach (var (ad, ekran, guvenli) in DenemeEkranlari)
            {
                var yerlesim = TuvalHesabi.Hesapla(ekran, guvenli);
                string tasma = TuvalHesabi.TasmaDenetle(yerlesim);
                rapor.Dogrula(tasma == null, $"oran {ad}: {(tasma ?? "taşma yok")} [{yerlesim}]");
            }

            // Neden salt genişlik ölçeği değil: 4:3'te tasarım dikeyde taşardı.
            var tablet = TuvalHesabi.Hesapla(new Vector2(1536, 2048));
            float salt = 2048f / (1536f / TuvalHesabi.ReferansGenislik);
            rapor.Dogrula(
                salt < TuvalHesabi.ReferansYukseklik && tablet.GuvenliTuvalde.height >= TuvalHesabi.ReferansYukseklik - TuvalHesabi.Pay,
                $"4:3'te salt genişlik ölçeği yüksekliği {salt:0}'e indirirdi; hesap {tablet.GuvenliTuvalde.height:0} veriyor");

            // Denetimin kendisi taşmayı yakalıyor mu: 4:3'te salt genişlik ölçeği ve çentiği yok sayan ölçek reddedilmeli.
            var genislikOlcegi = new TuvalHesabi.Yerlesim(tablet.Ekran, tablet.GuvenliPiksel, 1536f / TuvalHesabi.ReferansGenislik);
            rapor.Dogrula(TuvalHesabi.TasmaDenetle(genislikOlcegi) != null,
                "denetim, 4:3'te salt genişlik ölçeğini taşma olarak yakalıyor: " + TuvalHesabi.TasmaDenetle(genislikOlcegi));
            var centik = TuvalHesabi.Hesapla(new Vector2(1170, 2532), new Rect(0, 102, 1170, 2289));
            var centiksiz = new TuvalHesabi.Yerlesim(centik.Ekran, new Rect(0, 0, 1170, 2532), 1170f / TuvalHesabi.ReferansGenislik);
            rapor.Dogrula(Mathf.Abs(centiksiz.GuvenliTuvalde.height - centik.GuvenliTuvalde.height) > 100f
                          && centik.CapaEnAz.y > 0f && centik.CapaEnCok.y < 1f,
                "çentikli ekranda içerik çapaları çentiğin ve ev çizgisinin içinde: " + centik.CapaEnAz + " – " + centik.CapaEnCok);

            // Telefonda (9:16'dan uzun) ölçek genişliğe göre (K4).
            var telefon = TuvalHesabi.Hesapla(new Vector2(1080, 2340));
            rapor.Dogrula(Mathf.Abs(telefon.Olcek - 1f) < 1e-4f, "1080x2340'ta ölçek 1 (genişliğe göre)");
            return rapor;
        }

        // ------------------------------------------------------------------ S1-14: pencere yığını ve girdi

        /// <summary>
        /// Oyun kipinde, verilen yöneticide: deneme ekranı açılır, üstüne iki pencere açılır, alttaki ekrana ve alttaki
        /// pencereye dokunmanın geçmediği, pencerelerin geri tuşu ve kapatmayla sırayla kapandığı denetlenir. Dokunma,
        /// olay dizgesinin ışın denetimi ve tıklama olayıyla (giriş modülünün yaptığı gibi) benzetilir. Sonunda deneme
        /// ekranı silinir ve yönetici başlangıç durumuna döner.
        /// </summary>
        public static IEnumerator ArayuzuDenetle(EkranYoneticisi yonetici, Rapor rapor)
        {
            rapor.Dogrula(yonetici != null, "yönetici kurulu");
            if (yonetici == null)
            {
                yield break;
            }

            rapor.Dogrula(!yonetici.PencereAcik && yonetici.GecerliEkran == null, "başlangıçta ekran ve pencere yok (eski arayüzle yan yana boş)");
            rapor.Dogrula(EventSystem.current != null, "olay dizgesi var");

            var oncekiEkran = yonetici.GecerliEkran;
            var ekran = yonetici.EkranaGec<CatiDenemeEkrani>();
            var kapananlar = new List<UiPencere>();
            Action<UiPencere> kapandi = p => kapananlar.Add(p);
            yonetici.PencereKapandi += kapandi;
            int islenmeyenGeri = 0;
            Action geriIslenmedi = () => islenmeyenGeri++;
            yonetici.GeriIslenmedi += geriIslenmedi;
            Keyboard klavye = null;

            try
            {
                yield return null;
                Canvas.ForceUpdateCanvases();

                // Tuval ölçeği ve güvenli alan gerçek ekranda.
                var tuval = yonetici.Tuval;
                rapor.Dogrula(Mathf.Abs(tuval.Tuval.scaleFactor - tuval.Yerlesim.Olcek) < 1e-4f,
                    $"tuval ölçeği hesaptan: {tuval.Tuval.scaleFactor:0.####}");
                rapor.Dogrula(TuvalHesabi.TasmaDenetle(tuval.Yerlesim) == null, "gerçek ekranda taşma yok: " + tuval.Yerlesim);
                var icerik = ekran.Icerik.rect.size;
                var guvenli = tuval.Yerlesim.GuvenliTuvalde.size;
                rapor.Dogrula((icerik - guvenli).magnitude < 0.5f, $"içerik güvenli alanı kaplıyor: {icerik} ~ {guvenli}");

                // Güvenli alan değişimi içeriğe yansıyor.
                var cihaz = TuvalHesabi.Hesapla(new Vector2(1170, 2532), new Rect(0, 102, 1170, 2289));
                tuval.ElleAyarla(cihaz.Ekran, cihaz.GuvenliPiksel);
                rapor.Dogrula((ekran.Icerik.anchorMin - cihaz.CapaEnAz).magnitude < 1e-4f
                              && (ekran.Icerik.anchorMax - cihaz.CapaEnCok).magnitude < 1e-4f,
                    "güvenli alan değişince içerik çapaları yenilendi");
                tuval.ElleAyarla(null);
                yield return null;
                Canvas.ForceUpdateCanvases();

                Vector2 a = UiTuvali.EkranDikdortgeni(ekran.Icerik).center;
                Vector2 c = new Vector2(a.x, UiTuvali.EkranDikdortgeni(ekran.Icerik).yMin + (40f * tuval.Olcek));

                // 0) Pencere yokken ekran girdi alır.
                rapor.Dogrula(Tikla(yonetici, c) == ekran.Dugme.gameObject && ekran.Dokunma == 1, "pencere yokken ekrana dokunuluyor");

                // 1) Birinci pencere.
                var p1 = yonetici.PencereAc<CatiDenemePenceresi>(p => p.DikeyKonum = 0f);
                yield return null;
                Canvas.ForceUpdateCanvases();
                rapor.Dogrula(Tikla(yonetici, c) == KarartmaNesnesi(yonetici) && ekran.Dokunma == 1, "1 pencere: ekrana dokunma karartmada kaldı");
                rapor.Dogrula(Tikla(yonetici, a) == p1.Dugme.gameObject && p1.Dokunma == 1, "1 pencere: üstteki pencere dokunma alıyor");

                // 2) İkinci pencere (üstte, yukarıda).
                var p2 = yonetici.PencereAc<CatiDenemePenceresi>(p => p.DikeyKonum = 650f);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Vector2 b = UiTuvali.EkranDikdortgeni((RectTransform)p2.Dugme.transform).center;
                rapor.Dogrula(yonetici.Pencereler.Count == 2 && yonetici.UstPencere == p2, "2 pencere üst üste açık");
                rapor.Dogrula(!ekran.GirdiAlir && !p1.GirdiAlir && p2.GirdiAlir, "yalnız en üstteki pencere etkileşimli");
                rapor.Dogrula(Tikla(yonetici, a) == KarartmaNesnesi(yonetici) && p1.Dokunma == 1, "2 pencere: alttaki pencereye dokunma karartmada kaldı");
                rapor.Dogrula(Tikla(yonetici, c) == KarartmaNesnesi(yonetici) && ekran.Dokunma == 1, "2 pencere: ekrana dokunma karartmada kaldı");
                rapor.Dogrula(Tikla(yonetici, b) == p2.Dugme.gameObject && p2.Dokunma == 1, "2 pencere: üstteki pencere dokunma alıyor");
                // Karartma olmasa da: ekranın ve alttaki pencerenin düğmesine doğrudan gönderilen tıklama işlenmez (CanvasGroup).
                var dogrudan = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(ekran.Dugme.gameObject, dogrudan, ExecuteEvents.pointerClickHandler);
                ExecuteEvents.Execute(p1.Dugme.gameObject, dogrudan, ExecuteEvents.pointerClickHandler);
                rapor.Dogrula(ekran.Dokunma == 1 && p1.Dokunma == 1, "2 pencere: alttakilere doğrudan gönderilen tıklama da işlenmedi");
                int karartmaSirasi = KarartmaNesnesi(yonetici).transform.GetSiblingIndex();
                rapor.Dogrula(karartmaSirasi > p1.transform.GetSiblingIndex() && karartmaSirasi < p2.transform.GetSiblingIndex(),
                    "karartma iki pencerenin arasında");

                // 3) Geri tuşu (Escape = Android geri): klavye aygıtı benzetilir; en üstteki pencere kapanır.
                // Batch editörde oyun penceresi odakta değildir; denetim süresince aygıt girdisi odaktan bağımsız
                // oyuna gönderilir, sonra ayar geri alınır (ayar varlığına yazılmaz, yalnız bellektedir).
                var odak = InputSystem.settings.editorInputBehaviorInPlayMode;
                var arkaPlan = InputSystem.settings.backgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                klavye = InputSystem.AddDevice<Keyboard>("CatiDenetimKlavyesi");
                yield return null;
                InputSystem.QueueStateEvent(klavye, new KeyboardState(Key.Escape));
                yield return null;
                InputSystem.QueueStateEvent(klavye, new KeyboardState());
                yield return null;
                InputSystem.settings.editorInputBehaviorInPlayMode = odak;
                InputSystem.settings.backgroundBehavior = arkaPlan;
                bool tusKapatti = yonetici.Pencereler.Count == 1;
                rapor.Dogrula(tusKapatti, "Escape tuşu (Input System) en üstteki pencereyi kapattı");
                if (!tusKapatti)
                {
                    yonetici.GeriTusu();
                }

                yield return null;
                Canvas.ForceUpdateCanvases();
                rapor.Dogrula(yonetici.UstPencere == p1 && p1.GirdiAlir && !ekran.GirdiAlir, "geri sonrası alttaki pencere en üstte, ekran hâlâ kapalı");
                rapor.Dogrula(Tikla(yonetici, a) == p1.Dugme.gameObject && p1.Dokunma == 2, "geri sonrası birinci pencere dokunma alıyor");
                rapor.Dogrula(Tikla(yonetici, c) == KarartmaNesnesi(yonetici) && ekran.Dokunma == 1, "geri sonrası ekrana dokunma hâlâ karartmada");

                // 4) Kapat düğmesiyle (yöntem) birinci pencere.
                p1.Kapat("tamam");
                yield return null;
                Canvas.ForceUpdateCanvases();
                rapor.Dogrula(!yonetici.PencereAcik && !KarartmaNesnesi(yonetici).activeSelf, "iki pencere de kapandı, karartma gizli");
                rapor.Dogrula(kapananlar.Count == 2 && kapananlar[0] == p2 && kapananlar[1] == p1, "kapanış sırası: önce üstteki, sonra alttaki");
                rapor.Dogrula(p1 == null && p2 == null, "kapanan pencerelerin nesneleri yok edildi");
                rapor.Dogrula(ekran.GirdiAlir && Tikla(yonetici, c) == ekran.Dugme.gameObject && ekran.Dokunma == 2, "pencereler kapanınca ekran yeniden dokunma alıyor");

                // 5) Pencere yokken geri tuşu ekrana gider; ekran işlemezse yayınlanır.
                rapor.Dogrula(!yonetici.GeriTusu() && islenmeyenGeri == 1, "pencere yokken işlenmeyen geri tuşu yayınlandı");

                // 6) Dışarı dokununca kapanan pencere.
                var p3 = yonetici.PencereAc<CatiDenemePenceresi>(p => p.DisariKapanir = true);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Tikla(yonetici, c);
                rapor.Dogrula(!yonetici.PencereAcik && kapananlar.Count == 3 && kapananlar[2].KapanisNedeni == "disari", "karartmaya dokununca (isteyen) pencere kapandı");
                rapor.Dogrula(p3 == null || !p3.Acik, "dışarı dokunulan pencere gizlendi");
            }
            finally
            {
                if (klavye != null)
                {
                    InputSystem.RemoveDevice(klavye);
                }

                yonetici.PencereKapandi -= kapandi;
                yonetici.GeriIslenmedi -= geriIslenmedi;
                yonetici.TumPencereleriKapat();
                yonetici.EkranaGec(oncekiEkran);
                yonetici.EkraniSil(ekran);
            }
        }

        private static GameObject KarartmaNesnesi(EkranYoneticisi yonetici) =>
            yonetici.Katman(UiKatmani.Pencere).Find("Karartma").gameObject;

        /// <summary>
        /// Ekran konumuna dokunmayı benzetir: olay dizgesinin ışınıyla en üstteki nesne bulunur ve tıklama olayı onun
        /// işleyicisine gönderilir (InputSystemUIInputModule'ün yaptığı gibi).
        /// </summary>
        /// <returns>Tıklamayı alan nesne; yoksa null.</returns>
        private static GameObject Tikla(EkranYoneticisi yonetici, Vector2 konum)
        {
            var isabet = yonetici.UstundekiNesne(konum);
            if (isabet == null)
            {
                return null;
            }

            var isleyen = ExecuteEvents.GetEventHandler<IPointerClickHandler>(isabet);
            if (isleyen != null)
            {
                var veri = new PointerEventData(EventSystem.current) { position = konum, button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(isleyen, veri, ExecuteEvents.pointerClickHandler);
            }

            return isleyen;
        }

        // ------------------------------------------------------------------ Batch girişleri

        /// <summary>
        /// <c>-executeMethod CatRoyal.Sunum.Cati.CatiDenetimi.BatchOranlar</c>: oranları denetler, sonucu günlüğe yazar,
        /// editörü 0 (geçti) ya da 1 (kaldı) koduyla kapatır.
        /// </summary>
        public static void BatchOranlar() => Bitir(OranlariDenetle());

        /// <summary>
        /// <c>-executeMethod CatRoyal.Sunum.Cati.CatiDenetimi.BatchOyunKipi</c> (<c>-quit</c> verilmez): Oyun sahnesini açar
        /// ve oyun kipine girer; oyun kökü kurulunca oranları ve <see cref="ArayuzuDenetle"/>'yi çalıştırıp editörü kapatır.
        /// </summary>
        public static void BatchOyunKipi()
        {
            SessionState.SetBool(OyunKipiAnahtari, true);
            EditorSceneManager.OpenScene("Assets/Scenes/Oyun.unity");
            Kancala();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Yuklenince()
        {
            if (SessionState.GetBool(OyunKipiAnahtari, false))
            {
                Kancala();
            }
        }

        private static void Kancala()
        {
            EditorApplication.playModeStateChanged -= OyunKipiDegisti;
            EditorApplication.playModeStateChanged += OyunKipiDegisti;
        }

        private static void OyunKipiDegisti(PlayModeStateChange degisim)
        {
            if (degisim == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(OyunKipiAnahtari, false))
            {
                SessionState.EraseBool(OyunKipiAnahtari);
                new GameObject("CatiDenetimKosucusu").AddComponent<CatiDenetimKosucusu>();
            }
        }

        internal static void Bitir(Rapor rapor)
        {
            foreach (string madde in rapor.Gecenler)
            {
                Debug.Log(Onek + "GECTI: " + madde);
            }

            foreach (string madde in rapor.Hatalar)
            {
                Debug.LogError(Onek + "KALDI: " + madde);
            }

            Debug.Log(Onek + $"SONUC: {rapor.Gecenler.Count} geçti, {rapor.Hatalar.Count} kaldı");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(rapor.Hatalar.Count == 0 ? 0 : 1);
            }
        }
    }

    /// <summary>Oyun kipindeki denetimi yürütür (yalnız editör, batch).</summary>
    internal sealed class CatiDenetimKosucusu : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var rapor = new CatiDenetimi.Rapor();
            OyunKoku koku = null;
            float bitis = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < bitis)
            {
                koku = FindAnyObjectByType<OyunKoku>();
                if (koku != null && koku.Ekranlar != null && (koku.Denetleyici.Tanim != null || koku.Hata != null))
                {
                    break;
                }

                yield return null;
            }

            rapor.Dogrula(koku != null && koku.Ekranlar != null, "oyun kökü ve yöneticisi kuruldu");
            if (koku != null && koku.Ekranlar != null)
            {
                rapor.Dogrula(koku.Hata == null && koku.Denetleyici.Hata == null, "oyun hatasız açıldı: " + (koku.Hata ?? koku.Denetleyici.Hata ?? "-"));
                rapor.Dogrula(koku.GetComponent<CatRoyal.Sunum.Akis.AkisArayuzu>() != null && koku.Denetleyici.Asama == BolumAsamasi.BolumOncesi,
                    "akış arayüzü bağlı, bölüm öncesi aşaması");
                CatiDenetimi.OranlariDenetle(rapor);
                yield return CatiDenetimi.ArayuzuDenetle(koku.Ekranlar, rapor);
            }

            CatiDenetimi.Bitir(rapor);
        }
    }

    /// <summary>Denetimin deneme ekranı: güvenli alanı kaplayan tek düğme.</summary>
    internal sealed class CatiDenemeEkrani : UiEkrani
    {
        public UnityEngine.UI.Button Dugme { get; private set; }

        public int Dokunma { get; private set; }

        protected override void Olustur()
        {
            var arka = Kok.gameObject.AddComponent<UnityEngine.UI.Image>();
            arka.color = Tema.Arkaplan;
            arka.raycastTarget = false;

            var dugme = UiAraclari.Ac("Dugme", Icerik);
            var resim = dugme.gameObject.AddComponent<UnityEngine.UI.Image>();
            Tema.Boya(resim, UiAnahtarlari.Dugme, Tema.Dugme);
            Dugme = dugme.gameObject.AddComponent<UnityEngine.UI.Button>();
            Dugme.onClick.AddListener(() => Dokunma++);
        }
    }

    /// <summary>Denetimin deneme penceresi: ortada (ya da <see cref="DikeyKonum"/> kadar yukarıda) düğme olan bir panel.</summary>
    internal sealed class CatiDenemePenceresi : UiPencere
    {
        public float DikeyKonum { get; set; }

        public bool DisariKapanir { get; set; }

        public UnityEngine.UI.Button Dugme { get; private set; }

        public int Dokunma { get; private set; }

        public override bool DisinaDokununcaKapanir => DisariKapanir;

        protected override void Olustur()
        {
            var panel = UiAraclari.Ac("Panel", Icerik);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(Tema.PencereGenisligi, 400f);
            var resim = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            Tema.Boya(resim, UiAnahtarlari.Panel, Tema.Panel);
            Dugme = panel.gameObject.AddComponent<UnityEngine.UI.Button>();
            Dugme.onClick.AddListener(() => Dokunma++);
        }

        protected override void Gosterildi()
        {
            var panel = (RectTransform)Dugme.transform;
            panel.anchoredPosition = new Vector2(0f, DikeyKonum);
        }
    }
}
#endif
