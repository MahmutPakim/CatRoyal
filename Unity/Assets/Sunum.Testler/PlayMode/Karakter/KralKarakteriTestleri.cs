using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Testler.Karakter
{
    /// <summary>Parçalı kralın üretilen dokusu, duruşları ve dokunma tepkisi; oyun sahnesi gerekmez.</summary>
    public class KralKarakteriTestleri
    {
        private const float Kenar = 400f;

        private GameObject _tuval;
        private GameObject _olayDizgesi;
        private KralKarakteri _kral;
        private KralIskeleti _iskelet;

        [SetUp]
        public void Kur()
        {
            _tuval = new GameObject("KralTuvali", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var tuval = _tuval.GetComponent<Canvas>();
            tuval.renderMode = RenderMode.ScreenSpaceOverlay;
            // Açık sahnenin arayüzü dokunmayı kapmasın.
            tuval.sortingOrder = short.MaxValue;
            var alan = UiAraclari.Ac("Kral", (RectTransform)_tuval.transform);
            alan.anchorMin = alan.anchorMax = new Vector2(0.5f, 0.5f);
            alan.sizeDelta = new Vector2(Kenar, Kenar);
            _kral = KralKarakteri.Kur(alan, UiTema.Varsayilan, dokunulur: true);
            Assert.That(_kral, Is.Not.Null, "kral_parcalar.png ya da kral_parcalar.json yok");
            _iskelet = _kral.GetComponentInChildren<KralIskeleti>();
        }

        [TearDown]
        public void Temizle()
        {
            UnityEngine.Object.Destroy(_tuval);
            if (_olayDizgesi != null)
            {
                UnityEngine.Object.Destroy(_olayDizgesi);
            }
        }

        [Test]
        public void Dokuda_butun_parcalar_var()
        {
            var sprite = UiTema.Varsayilan.Gorsel(UiAnahtarlari.KralParcalar);
            var kayit = Resources.Load<TextAsset>("Gorseller/ui/kral_parcalar");
            Assert.That(_iskelet.Yukle(sprite.texture, kayit.text), Is.True, "iskeletin istediği bir parça kayıtta yok");
        }

        [Test]
        public void Hicbir_durusta_cizim_dagilmaz([Values(false, true)] bool bust)
        {
            _iskelet.Bust = bust;
            float zaman = 0f;
            var ag = new Mesh();
            try
            {
                foreach (KralHali hal in Enum.GetValues(typeof(KralHali)))
                {
                    for (int kare = 0; kare < 120; kare++)
                    {
                        // Arada takılan kare: yaylar büyük adımda da patlamamalı.
                        float dt = kare % 40 == 39 ? 0.05f : 1f / 60f;
                        zaman += dt;
                        _iskelet.Ilerlet(hal, zaman, kare / 60f, dt);
                        if (kare % 5 == 0)
                        {
                            SinirdaMi(ag, hal, kare);
                        }
                    }
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(ag);
            }
        }

        private void SinirdaMi(Mesh ag, KralHali hal, int kare)
        {
            using (var kose = new VertexHelper())
            {
                typeof(KralIskeleti)
                    .GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null)
                    .Invoke(_iskelet, new object[] { kose });
                Assert.That(kose.currentVertCount, Is.GreaterThan(500), hal + " çizilmedi");
                kose.FillMesh(ag);
            }

            // Zıplama ve açılan kollar çerçeveden taşabilir ama parçalar kopup uzaklaşamaz.
            foreach (var nokta in ag.vertices)
            {
                Assert.That(Mathf.Abs(nokta.x), Is.LessThan(Kenar * 0.75f), hal + " kare " + kare);
                Assert.That(nokta.y, Is.InRange(-Kenar * 0.6f, Kenar * 0.8f), hal + " kare " + kare);
            }
        }

        [UnityTest]
        public IEnumerator Kirpma_ortasinda_hal_degisirse_goz_acilir()
        {
            yield return null;
            typeof(KralKarakteri).GetField("_kirpma", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_kral, 0.09f);
            _iskelet.Kirpma = 1f;

            _kral.Tepki(KralHali.Korku, 1f);
            yield return null;
            yield return null;

            Assert.That(_iskelet.Kirpma, Is.LessThan(0.01f), "göz kapağı yarı kapalı kaldı");
        }

        [UnityTest]
        public IEnumerator Dokununca_tepki_verir()
        {
            if (EventSystem.current == null)
            {
                _olayDizgesi = new GameObject("OlayDizgesi", typeof(EventSystem));
            }

            yield return null;
            var veri = new PointerEventData(EventSystem.current) { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) };
            var isabetler = new List<RaycastResult>();
            EventSystem.current.RaycastAll(veri, isabetler);
            Assert.That(isabetler, Is.Not.Empty, "krala dokunulamıyor");
            Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(isabetler[0].gameObject), Is.EqualTo(_kral.gameObject));

            ExecuteEvents.Execute(_kral.gameObject, veri, ExecuteEvents.pointerClickHandler);
            Assert.That(_kral.Hal, Is.EqualTo(KralHali.Sevinc));
        }
    }
}
