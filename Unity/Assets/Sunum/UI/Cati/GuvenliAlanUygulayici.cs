using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Bulunduğu RectTransform'u güvenli alana oturtur (S1-13): çapaları <see cref="UiTuvali.Yerlesim"/>'den alır,
    /// kenar paylarını sıfırlar. Ebeveyni bütün ekranı kaplamalıdır (katman ya da ekran kökü). Güvenli alan
    /// değiştikçe kendini yeniler; prefablara da konabilir.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class GuvenliAlanUygulayici : MonoBehaviour
    {
        private UiTuvali _tuval;

        private void OnEnable() => Bul();

        private void OnDisable() => Birak();

        // Hiç etkinleşmeden yok edilen nesnede OnDisable çağrılmaz; abonelik burada da bırakılır.
        private void OnDestroy() => Birak();

        private void OnTransformParentChanged()
        {
            if (isActiveAndEnabled)
            {
                Bul();
            }
        }

        /// <summary>Üstteki <see cref="UiTuvali"/>'yi yeniden bulur ve güvenli alanı hemen uygular.</summary>
        public void Bul()
        {
            Birak();
            _tuval = GetComponentInParent<UiTuvali>(true);
            if (_tuval != null)
            {
                _tuval.Degisti += Uygula;
                Uygula(_tuval.Yerlesim);
            }
        }

        private void Birak()
        {
            if (_tuval != null)
            {
                _tuval.Degisti -= Uygula;
                _tuval = null;
            }
        }

        private void Uygula(TuvalHesabi.Yerlesim yerlesim)
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = yerlesim.CapaEnAz;
            rt.anchorMax = yerlesim.CapaEnCok;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
