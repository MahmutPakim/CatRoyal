using TMPro;
using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Bir TextMesh Pro yazısını <see cref="Metinler"/> tablosundaki bir anahtara bağlar (S1-15, S1-16): prefabdaki yazı
    /// metni değil anahtarı taşır; açılışta ve dil değişince tablodan okunur. Biçim değeri gerektiren metinlerde
    /// (ör. "Bölüm {0}") yazıyı kod doldurur: <see cref="Yaz"/> ya da doğrudan <see cref="TMP_Text.text"/>.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MetinBaglayici : MonoBehaviour
    {
        [SerializeField]
        private string _anahtar;

        private TMP_Text _yazi;

        /// <summary>Tablodaki anahtar. Değişince yazı hemen yenilenir.</summary>
        public string Anahtar
        {
            get => _anahtar;
            set
            {
                _anahtar = value;
                Yenile();
            }
        }

        private TMP_Text Yazi
        {
            get
            {
                if (_yazi == null)
                {
                    _yazi = GetComponent<TMP_Text>();
                }

                return _yazi;
            }
        }

        /// <summary>Anahtarın metnini, verilen değerlerle biçimleyerek yazıya koyar.</summary>
        public void Yaz(params object[] degerler)
        {
            if (!string.IsNullOrEmpty(_anahtar))
            {
                Yazi.text = Metinler.Al(_anahtar, degerler);
            }
        }

        /// <summary>Yazıyı tablodan yeniler (biçim değeri verilmez).</summary>
        public void Yenile() => Yaz();

        private void OnEnable()
        {
            Metinler.DilDegisti += Yenile;
            Yenile();
        }

        private void OnDisable() => Metinler.DilDegisti -= Yenile;

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Envanterden anahtar değişince yazı sahnede de güncellensin.
            if (isActiveAndEnabled)
            {
                Yenile();
            }
        }
#endif
    }
}
