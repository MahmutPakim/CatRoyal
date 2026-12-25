using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Arayüzün yöneticisi (S1-14): ekran geçişi, üst üste açılan pencereler, karartma ve geri tuşu. Tuvali
    /// (<see cref="UiTuvali"/>) ve olay dizgesini (EventSystem) çalışma anında kendisi kurar. Kural içermez: hangi
    /// ekranın ne zaman açılacağına ekranları kuran (bölüm akışını dinleyen) kod karar verir.
    ///
    /// Girdi kuralı: pencere yoksa yalnız geçerli ekran girdi alır; pencere varsa yalnız en üstteki pencere.
    /// Alttakilerin <see cref="UiGorunumu.Grup"/>'u etkileşimsiz ve ışın geçirmez yapılır; ayrıca en üstteki
    /// pencerenin hemen altına tam ekran bir karartma konur. Tahta dünyadadır, arayüz ışınından etkilenmez: tahta
    /// girdisini okuyan kod <see cref="PencereAcik"/> ya da <see cref="IsaretciArayuzUstunde"/>'ye bakmalıdır.
    ///
    /// Çekirdekteki pencere kuyruğu (<c>Cekirdek.Meta.PencereKuyrugu</c>) <see cref="KuyrukPenceresiBaglayici"/> ile
    /// bağlanır: kuyruğun sıradaki penceresi, buradaki yığında başka pencere yokken açılır.
    /// </summary>
    public sealed class EkranYoneticisi : MonoBehaviour
    {
        private readonly List<UiEkrani> _ekranlar = new List<UiEkrani>();
        private readonly List<UiPencere> _pencereler = new List<UiPencere>();
        private readonly List<RaycastResult> _isabetler = new List<RaycastResult>();
        private UnityEngine.UI.Image _karartma;
        private InputAction _geri;

        /// <summary>Kök tuval ve katmanlar.</summary>
        public UiTuvali Tuval { get; private set; }

        /// <summary>Arayüz teması.</summary>
        public UiTema Tema { get; private set; }

        /// <summary>Açık ekran; yoksa null.</summary>
        public UiEkrani GecerliEkran { get; private set; }

        /// <summary>Kayıtlı ekranlar (açık ya da gizli).</summary>
        public IReadOnlyList<UiEkrani> Ekranlar => _ekranlar;

        /// <summary>Açık pencereler, alttan üste.</summary>
        public IReadOnlyList<UiPencere> Pencereler => _pencereler;

        /// <summary>En üstteki (girdi alan) pencere; yoksa null.</summary>
        public UiPencere UstPencere => _pencereler.Count > 0 ? _pencereler[_pencereler.Count - 1] : null;

        /// <summary>En az bir pencere açık mı? Açıkken ekran ve tahta girdi almamalıdır.</summary>
        public bool PencereAcik => _pencereler.Count > 0;

        /// <summary>Geçerli ekran değişti (önceki, yeni; ikisi de null olabilir).</summary>
        public event Action<UiEkrani, UiEkrani> EkranDegisti;

        /// <summary>Bir pencere açıldı.</summary>
        public event Action<UiPencere> PencereAcildi;

        /// <summary>Bir pencere kapandı (yığından çıktı).</summary>
        public event Action<UiPencere> PencereKapandi;

        /// <summary>Geri tuşunu ne pencere ne ekran işledi (ör. ileride "oyundan çık" onayı buna bağlanır).</summary>
        public event Action GeriIslenmedi;

        /// <summary>Katmanın kökü; ekran ve pencere dışındaki öğeler (uçan öğe, bildirim) buraya konur.</summary>
        public RectTransform Katman(UiKatmani katman) => Tuval.Katman(katman);

        // ------------------------------------------------------------------ Kurulum

        /// <summary>
        /// Yöneticiyi, tuvali, katmanları ve (sahnede yoksa) olay dizgesini kurar. Hiçbir şey çizmez: ekran ve pencere
        /// eklenene dek tuval boştur.
        /// </summary>
        public static EkranYoneticisi Kur(Transform ebeveyn, UiTema tema = null)
        {
            var nesne = new GameObject("CatRoyal Arayuz");
            nesne.transform.SetParent(ebeveyn, false);
            var yonetici = nesne.AddComponent<EkranYoneticisi>();
            yonetici.Tema = tema ?? UiTema.Varsayilan;
            yonetici.Tuval = UiTuvali.Kur(nesne.transform);
            yonetici.OlayDizgesiniKur();
            yonetici.KarartmayiKur();
            return yonetici;
        }

        private void OlayDizgesiniKur()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            var nesne = new GameObject("OlayDizgesi");
            nesne.transform.SetParent(transform, false);
            nesne.AddComponent<EventSystem>();
            var modul = nesne.AddComponent<InputSystemUIInputModule>();
            modul.AssignDefaultActions();
        }

        private void KarartmayiKur()
        {
            var kok = UiAraclari.Ac("Karartma", Katman(UiKatmani.Pencere));
            _karartma = kok.gameObject.AddComponent<UnityEngine.UI.Image>();
            _karartma.color = Tema.Karartma;
            _karartma.raycastTarget = true;
            kok.gameObject.AddComponent<KarartmaDokunmasi>().Dokunuldu = KarartmayaDokunuldu;
            kok.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            // Android'in geri tuşu Input System'de klavyenin Escape tuşu olarak gelir.
            if (_geri == null)
            {
                _geri = new InputAction("Geri", InputActionType.Button, "<Keyboard>/escape");
            }

            _geri.Enable();
        }

        private void OnDisable() => _geri?.Disable();

        private void OnDestroy()
        {
            _geri?.Dispose();
            _geri = null;
        }

        private void Update()
        {
            if (_geri != null && _geri.WasPressedThisFrame())
            {
                GeriTusu();
            }
        }

        // ------------------------------------------------------------------ Ekranlar

        /// <summary>Kodla kurulan bir ekranı yaratır, kaydeder ve gizli bırakır. Ekranın <c>Olustur</c>'u burada çalışır.</summary>
        public T EkranOlustur<T>() where T : UiEkrani
        {
            var nesne = new GameObject(typeof(T).Name, typeof(RectTransform));
            nesne.SetActive(false);
            var ekran = nesne.AddComponent<T>();
            EkranEkle(ekran);
            return ekran;
        }

        /// <summary>
        /// Var olan bir ekranı (ör. prefabdan örneklenmiş) kaydeder: ekran katmanına taşır ve gizler. Zaten kayıtlıysa
        /// bir şey yapmaz.
        /// </summary>
        public void EkranEkle(UiEkrani ekran)
        {
            if (ekran == null || _ekranlar.Contains(ekran))
            {
                return;
            }

            _ekranlar.Add(ekran);
            ekran.Bagla(this, Katman(UiKatmani.Ekran));
            if (ekran != GecerliEkran)
            {
                ekran.GizleIc();
            }
        }

        /// <summary>Kayıtlı ilk <typeparamref name="T"/> ekranı; yoksa null.</summary>
        public T Ekran<T>() where T : UiEkrani
        {
            foreach (var ekran in _ekranlar)
            {
                if (ekran is T bulunan)
                {
                    return bulunan;
                }
            }

            return null;
        }

        /// <summary>Kayıtlı <typeparamref name="T"/> ekranına geçer; kayıtlı değilse önce kodla yaratır.</summary>
        public T EkranaGec<T>(bool pencereleriKapat = false) where T : UiEkrani
        {
            var ekran = Ekran<T>() ?? EkranOlustur<T>();
            EkranaGec(ekran, pencereleriKapat);
            return ekran;
        }

        /// <summary>
        /// Geçerli ekranı gizler, verileni gösterir (kayıtlı değilse kaydeder). <c>null</c> verilirse ekran kalmaz.
        /// Pencereler, <paramref name="pencereleriKapat"/> verilmedikçe açık kalır.
        /// </summary>
        public void EkranaGec(UiEkrani ekran, bool pencereleriKapat = false)
        {
            if (pencereleriKapat)
            {
                TumPencereleriKapat();
            }

            if (ekran != null && !_ekranlar.Contains(ekran))
            {
                EkranEkle(ekran);
            }

            var onceki = GecerliEkran;
            if (onceki == ekran)
            {
                return;
            }

            GecerliEkran = ekran;
            if (onceki != null)
            {
                onceki.GizleIc();
            }

            if (ekran != null)
            {
                ekran.transform.SetAsLastSibling();
                ekran.GosterIc();
            }

            GirdiDurumunuGuncelle();
            EkranDegisti?.Invoke(onceki, ekran);
        }

        /// <summary>Ekranı kayıttan çıkarır ve nesnesini yok eder; açıksa önce ekransız kalınır.</summary>
        public void EkraniSil(UiEkrani ekran)
        {
            if (ekran == null || !_ekranlar.Contains(ekran))
            {
                return;
            }

            if (ekran == GecerliEkran)
            {
                EkranaGec(null);
            }

            _ekranlar.Remove(ekran);
            Destroy(ekran.gameObject);
        }

        // ------------------------------------------------------------------ Pencereler

        /// <summary>Kodla kurulan yeni bir <typeparamref name="T"/> penceresi yaratıp en üste açar.</summary>
        /// <param name="hazirla">Gösterilmeden hemen önce çağrılır (içeriği doldurmak için).</param>
        public T PencereAc<T>(Action<T> hazirla = null) where T : UiPencere
        {
            var nesne = new GameObject(typeof(T).Name, typeof(RectTransform));
            nesne.SetActive(false);
            var pencere = nesne.AddComponent<T>();
            pencere.Bagla(this, Katman(UiKatmani.Pencere));
            hazirla?.Invoke(pencere);
            PencereAc(pencere);
            return pencere;
        }

        /// <summary>
        /// Var olan bir pencereyi (ör. prefabdan örneklenmiş ya da önceden kapatılıp saklanmış) en üste açar. Zaten
        /// açıksa bir şey yapmaz.
        /// </summary>
        public void PencereAc(UiPencere pencere)
        {
            if (pencere == null)
            {
                throw new ArgumentNullException(nameof(pencere));
            }

            if (_pencereler.Contains(pencere))
            {
                return;
            }

            pencere.Bagla(this, Katman(UiKatmani.Pencere));
            pencere.KapanisNedeni = null;
            _pencereler.Add(pencere);
            pencere.transform.SetAsLastSibling();
            pencere.GosterIc();
            BelirmeEfekti.Ekle(pencere.Icerik, 0f, 0.72f);
            GirdiDurumunuGuncelle();
            PencereAcildi?.Invoke(pencere);
        }

        /// <summary>
        /// Pencereyi yığından çıkarır (en üstte olmasa da), gizler, kapanışı yayınlar ve (pencere isterse) yok eder.
        /// </summary>
        /// <returns>Pencere açıktıysa true.</returns>
        public bool PencereKapat(UiPencere pencere)
        {
            int sira = _pencereler.IndexOf(pencere);
            if (sira < 0)
            {
                return false;
            }

            _pencereler.RemoveAt(sira);
            pencere.GizleIc();
            GirdiDurumunuGuncelle();

            pencere.KapanisiBildir();
            PencereKapandi?.Invoke(pencere);

            if (pencere != null && pencere.KapanincaYokEt && !_pencereler.Contains(pencere))
            {
                Destroy(pencere.gameObject);
            }

            return true;
        }

        /// <summary>En üstteki pencereyi kapatır.</summary>
        public bool UstPencereyiKapat() => UstPencere != null && PencereKapat(UstPencere);

        /// <summary>Bütün pencereleri üstten alta kapatır.</summary>
        public void TumPencereleriKapat()
        {
            while (_pencereler.Count > 0)
            {
                PencereKapat(_pencereler[_pencereler.Count - 1]);
            }
        }

        // ------------------------------------------------------------------ Girdi

        /// <summary>
        /// Geri tuşu (Android geri ya da Escape; Input System). Önce en üstteki pencereye, pencere yoksa geçerli ekrana
        /// gider. Pencere açıkken geri tuşu hiçbir zaman ekrana geçmez.
        /// </summary>
        /// <returns>Bir pencere ya da ekran işlediyse true.</returns>
        public bool GeriTusu()
        {
            var ust = UstPencere;
            if (ust != null)
            {
                ust.GeriIstendi();
                return true;
            }

            if (GecerliEkran != null && GecerliEkran.GeriIstendi())
            {
                return true;
            }

            GeriIslenmedi?.Invoke();
            return false;
        }

        /// <summary>
        /// Ekran konumundaki (piksel, sol alt 0,0) en üstteki arayüz nesnesi; arayüz yoksa null. Arayüz ışını
        /// olay dizgesinin bütün ışın denetleyicilerine sorulur.
        /// </summary>
        public GameObject UstundekiNesne(Vector2 ekranKonumu)
        {
            var dizge = EventSystem.current;
            if (dizge == null)
            {
                return null;
            }

            _isabetler.Clear();
            dizge.RaycastAll(new PointerEventData(dizge) { position = ekranKonumu }, _isabetler);
            return _isabetler.Count > 0 ? _isabetler[0].gameObject : null;
        }

        /// <summary>
        /// Ekran konumunda bir arayüz öğesi (ya da karartma) var mı? Tahta girdisi bunu sorarak arayüzün altındaki
        /// dokunmaları yok sayar.
        /// </summary>
        public bool IsaretciArayuzUstunde(Vector2 ekranKonumu) => UstundekiNesne(ekranKonumu) != null;

        private void KarartmayaDokunuldu()
        {
            var ust = UstPencere;
            if (ust != null)
            {
                ust.DisinaDokunuldu();
            }
        }

        /// <summary>Yalnız en üstteki pencereyi ya da (pencere yoksa) geçerli ekranı girdiye açar; karartmayı yerleştirir.</summary>
        private void GirdiDurumunuGuncelle()
        {
            int ust = _pencereler.Count - 1;
            for (int i = 0; i <= ust; i++)
            {
                _pencereler[i].GirdiyeAc(i == ust);
            }

            foreach (var ekran in _ekranlar)
            {
                ekran.GirdiyeAc(ekran == GecerliEkran && ust < 0);
            }

            if (ust < 0)
            {
                _karartma.gameObject.SetActive(false);
                return;
            }

            bool gorunur = false;
            foreach (var pencere in _pencereler)
            {
                gorunur |= pencere.Karartma;
            }

            _karartma.color = gorunur ? Tema.Karartma : Color.clear;
            _karartma.gameObject.SetActive(true);

            // Sıra: ... alttaki pencereler, karartma, en üstteki pencere.
            _karartma.transform.SetAsLastSibling();
            _pencereler[ust].transform.SetAsLastSibling();
        }
    }
}
