using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Arayüz metin tablosu (S1-15): bütün arayüz metinleri anahtar → metin olarak tek yerde durur. Şimdilik yalnız Türkçe
    /// vardır (<see cref="TurkceMetinler"/>); ileride dil eklemek için <see cref="DilKaydet"/> ve <see cref="Dil"/> yeter,
    /// çağıran kod değişmez.
    ///
    /// Kullanım:
    /// <code>
    /// string a = Metinler.Al("bolum.baslik", 12);              // "Bölüm 12"
    /// string b = Metinler.Al("oyun.kalan_hamle", oturum.KalanHamle);
    /// </code>
    /// Biçimli metinler <see cref="string.Format(IFormatProvider, string, object[])"/> kuralındadır ({0}, {1}, {0:00});
    /// biçim her zaman değişmez kültürle (nokta ondalık) uygulanır, böylece sayılar cihazın dilinden etkilenmez.
    /// Anahtar bulunamazsa uyarı yazılır ve <c>[anahtar]</c> döner (ekranda göze batar, oyun kırılmaz).
    ///
    /// Anahtar şeması: <c>alan.ad</c>, küçük harf ve alt çizgi, ASCII: <c>bolum.*</c>, <c>oyun.*</c>, <c>arac.*</c>,
    /// <c>takviye.*</c>, <c>pencere.*</c>, <c>sonuc.*</c>, <c>bildirim.*</c>, <c>hedef.*</c>, <c>zorluk.*</c>,
    /// <c>hat.*</c>, <c>gelistirici.*</c>, <c>hata.*</c>, <c>yertutucu.*</c>. Yeni metin: anahtar
    /// <see cref="TurkceMetinler"/>'e eklenir, kodda <see cref="Al(string, object[])"/> ile okunur; kodda metin yazılmaz.
    /// Enum ve oyun türlerinin görünen adları için <see cref="MetinAdlari"/>.
    /// </summary>
    public static class Metinler
    {
        /// <summary>Varsayılan (ve eksik anahtarın düşeceği) dil.</summary>
        public const string VarsayilanDil = "tr";

        private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Diller =
            new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);

        private static readonly HashSet<string> UyarilanAnahtarlar = new HashSet<string>(StringComparer.Ordinal);

        private static string _dil = VarsayilanDil;

        static Metinler()
        {
            Diller[VarsayilanDil] = TurkceMetinler.Tablo;
        }

        /// <summary>Geçerli dil kodu ("tr"). Kayıtlı olmayan bir dil atanırsa <see cref="ArgumentException"/>.</summary>
        public static string Dil
        {
            get => _dil;
            set
            {
                if (value == null || !Diller.ContainsKey(value))
                {
                    throw new ArgumentException("Kayıtlı olmayan dil: " + value, nameof(value));
                }

                if (_dil == value)
                {
                    return;
                }

                _dil = value;
                UyarilanAnahtarlar.Clear();
                DilDegisti?.Invoke();
            }
        }

        /// <summary>Kayıtlı dil kodları.</summary>
        public static IEnumerable<string> KayitliDiller => Diller.Keys;

        /// <summary>Dil değişti; anahtara bağlı yazılar (<see cref="MetinBaglayici"/>) kendini yeniler.</summary>
        public static event Action DilDegisti;

        /// <summary>
        /// Yeni bir dil ekler ya da var olanı değiştirir. Tabloda olmayan anahtarlar varsayılan dilden okunur, bu yüzden
        /// kısmi tablo verilebilir.
        /// </summary>
        public static void DilKaydet(string dil, IReadOnlyDictionary<string, string> tablo)
        {
            if (string.IsNullOrEmpty(dil))
            {
                throw new ArgumentException("Dil kodu boş.", nameof(dil));
            }

            Diller[dil] = tablo ?? throw new ArgumentNullException(nameof(tablo));
            if (_dil == dil)
            {
                DilDegisti?.Invoke();
            }
        }

        /// <summary>Anahtar geçerli dilde ya da varsayılan dilde var mı?</summary>
        public static bool Var(string anahtar) => Dene(anahtar, out _);

        /// <summary>Anahtarın metni (biçimsiz). Anahtar yoksa <c>false</c>.</summary>
        public static bool Dene(string anahtar, out string metin)
        {
            metin = null;
            if (anahtar == null)
            {
                return false;
            }

            return (Diller.TryGetValue(_dil, out var tablo) && tablo.TryGetValue(anahtar, out metin))
                || (Diller.TryGetValue(VarsayilanDil, out var varsayilan) && varsayilan.TryGetValue(anahtar, out metin));
        }

        /// <summary>Anahtarın metni; biçim işareti varsa olduğu gibi bırakılır.</summary>
        public static string Al(string anahtar)
        {
            if (Dene(anahtar, out string metin))
            {
                return metin;
            }

            return Eksik(anahtar);
        }

        /// <summary>Anahtarın metni; <paramref name="degerler"/> {0}, {1}, … yerlerine konur.</summary>
        public static string Al(string anahtar, params object[] degerler)
        {
            if (!Dene(anahtar, out string metin))
            {
                return Eksik(anahtar);
            }

            if (degerler == null || degerler.Length == 0)
            {
                return metin;
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, metin, degerler);
            }
            catch (FormatException)
            {
                Debug.LogWarning("CatRoyal metin tablosu: biçim hatalı, anahtar: " + anahtar);
                return metin;
            }
        }

        private static string Eksik(string anahtar)
        {
            if (UyarilanAnahtarlar.Add(anahtar ?? string.Empty))
            {
                Debug.LogWarning("CatRoyal metin tablosu: anahtar yok: " + anahtar);
            }

            return "[" + anahtar + "]";
        }
    }
}
