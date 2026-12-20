using System;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Gelistirici
{
    /// <summary>
    /// Geliştirici paneline giriş (S1-24). Panel yalnız editörde ve geliştirme derlemesinde vardır: kapı derleme
    /// zamanında kapanır (<see cref="Etkin"/> yayın derlemesinde her zaman false). Neden <c>Debug.isDebugBuild</c> değil:
    /// o çalışma anında okunur ve geliştirme düğmesi kodda kalır; derleme zamanı kapısı yayında düğmeyi ve açma yolunu hiç
    /// üretmez (kapı değeri sabit false döner). Panel sınıfı ve prefabı (Resources altında) yayında da bulunur ama hiçbir yoldan
    /// yüklenmez; yoksa prefabın kök bileşeni eksik kalırdı.
    /// </summary>
    public static class GelistiriciArayuzu
    {
        /// <summary>Geliştirici paneli bu derlemede var mı? Derleme zamanında belirlenir (editör ya da geliştirme derlemesi).</summary>
        public static bool Etkin
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>Paneli açar; yayın derlemesinde hiçbir şey yapmaz (null).</summary>
        public static GelistiriciPaneli PaneliAc(OyunKoku koku)
        {
            if (!Etkin || koku == null || koku.Ekranlar == null)
            {
                return null;
            }

            return UiPrefablari.PencereAc<GelistiriciPaneli>(koku.Ekranlar, panel => panel.Hazirla(koku));
        }

        /// <summary>Bölüm öncesi ekranına "Geliştirici" düğmesi koyar; yayın derlemesinde null döner, düğme yoktur.</summary>
        internal static Button DugmeEkle(UnityEngine.Transform ebeveyn, UiTema tema, Func<OyunKoku> koku)
        {
            if (!Etkin)
            {
                return null;
            }

            var dugme = ArayuzYapisi.Dugme(ebeveyn, "Gelistirici", tema, 80f, tema.KucukBoyut, () => PaneliAc(koku()));
            ArayuzYapisi.DugmeYazisi(dugme).text = Metinler.Al("gelistirici.baslik");
            ArayuzYapisi.DugmeRengi(dugme, tema.DugmePasif);
            return dugme;
        }
    }
}
