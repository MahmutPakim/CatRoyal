using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Tuvalin ölçeği ve güvenli alanı (S1-13, K4). Unity'ye yalnız <see cref="Vector2"/> ve <see cref="Rect"/> için
    /// dayanır; sahne, tuval ya da ekran okumaz, bu yüzden EditMode'da her ekran boyutu için sınanabilir.
    ///
    /// Kural: tasarım 1080×1920 başvuru çözünürlüğüne göre yapılır. Ölçek, güvenli alanın içine 1080×1920'lik bir
    /// başvuru kutusu tam sığacak biçimde seçilir: <c>ölçek = min(güvenliGenişlik / 1080, güvenliYükseklik / 1920)</c>.
    /// Telefonlar 9:16'dan uzun olduğu için bu, telefonda "genişliğe göre ölçek"tir (K4); 4:3 gibi daha geniş
    /// ekranlarda yüksekliğe göre ölçeğe döner, böylece tasarım hiçbir oranda dikeyde taşmaz. Güvenli alan
    /// tuval biriminde her zaman en az 1080×1920'dir; artan yer yerleşimin çapalarına göre dağılır.
    /// </summary>
    public static class TuvalHesabi
    {
        /// <summary>Başvuru genişliği, tuval birimi (K4).</summary>
        public const float ReferansGenislik = 1080f;

        /// <summary>Başvuru yüksekliği, tuval birimi (K4).</summary>
        public const float ReferansYukseklik = 1920f;

        /// <summary>Kayan nokta karşılaştırmalarındaki pay, tuval birimi.</summary>
        public const float Pay = 0.01f;

        /// <summary>Bir ekran boyutu ve güvenli alan için hesaplanan yerleşim. Değişmez.</summary>
        public readonly struct Yerlesim
        {
            public Yerlesim(Vector2 ekran, Rect guvenliPiksel, float olcek)
            {
                Ekran = ekran;
                GuvenliPiksel = guvenliPiksel;
                Olcek = olcek;
            }

            /// <summary>Ekran boyutu, piksel.</summary>
            public Vector2 Ekran { get; }

            /// <summary>Ekrana kırpılmış güvenli alan, piksel (sol alt köşe 0,0).</summary>
            public Rect GuvenliPiksel { get; }

            /// <summary>Tuvalin ölçek çarpanı: bir tuval birimi kaç pikseldir.</summary>
            public float Olcek { get; }

            /// <summary>Tuvalin boyutu, tuval birimi.</summary>
            public Vector2 TuvalBoyutu => Ekran / Olcek;

            /// <summary>Güvenli alan, tuval birimi (tuvalin sol alt köşesine göre).</summary>
            public Rect GuvenliTuvalde => new Rect(
                GuvenliPiksel.x / Olcek, GuvenliPiksel.y / Olcek, GuvenliPiksel.width / Olcek, GuvenliPiksel.height / Olcek);

            /// <summary>Güvenli alanı izleyen RectTransform'un <c>anchorMin</c> değeri.</summary>
            public Vector2 CapaEnAz => new Vector2(GuvenliPiksel.xMin / Ekran.x, GuvenliPiksel.yMin / Ekran.y);

            /// <summary>Güvenli alanı izleyen RectTransform'un <c>anchorMax</c> değeri.</summary>
            public Vector2 CapaEnCok => new Vector2(GuvenliPiksel.xMax / Ekran.x, GuvenliPiksel.yMax / Ekran.y);

            /// <summary>Güvenli alanın ortasındaki 1080×1920'lik başvuru kutusu, tuval birimi.</summary>
            public Rect ReferansKutusu
            {
                get
                {
                    var guvenli = GuvenliTuvalde;
                    return new Rect(
                        guvenli.center.x - (ReferansGenislik * 0.5f),
                        guvenli.center.y - (ReferansYukseklik * 0.5f),
                        ReferansGenislik,
                        ReferansYukseklik);
                }
            }

            public override string ToString() =>
                $"ekran {Ekran.x}x{Ekran.y}, güvenli {GuvenliPiksel}, ölçek {Olcek:0.####}, tuval {TuvalBoyutu.x:0.#}x{TuvalBoyutu.y:0.#}, güvenli tuvalde {GuvenliTuvalde.width:0.#}x{GuvenliTuvalde.height:0.#}";
        }

        /// <summary>
        /// Ekran boyutundan ve güvenli alandan yerleşimi hesaplar. Güvenli alan ekrana kırpılır; boşsa ya da ekranın
        /// dışındaysa bütün ekran güvenli sayılır. Ekran boyutu sıfırsa (pencere küçültülmüş) 1×1 alınır.
        /// </summary>
        public static Yerlesim Hesapla(Vector2 ekran, Rect guvenli)
        {
            ekran = new Vector2(Mathf.Max(1f, ekran.x), Mathf.Max(1f, ekran.y));

            float xMin = Mathf.Clamp(guvenli.xMin, 0f, ekran.x);
            float yMin = Mathf.Clamp(guvenli.yMin, 0f, ekran.y);
            float xMax = Mathf.Clamp(guvenli.xMax, 0f, ekran.x);
            float yMax = Mathf.Clamp(guvenli.yMax, 0f, ekran.y);
            var kirpilmis = xMax - xMin < 1f || yMax - yMin < 1f
                ? new Rect(0f, 0f, ekran.x, ekran.y)
                : Rect.MinMaxRect(xMin, yMin, xMax, yMax);

            float olcek = Mathf.Min(kirpilmis.width / ReferansGenislik, kirpilmis.height / ReferansYukseklik);
            return new Yerlesim(ekran, kirpilmis, olcek);
        }

        /// <summary>Güvenli alan bütün ekranken yerleşim.</summary>
        public static Yerlesim Hesapla(Vector2 ekran) => Hesapla(ekran, new Rect(0f, 0f, ekran.x, ekran.y));

        /// <summary>
        /// Yerleşimde taşma var mı? Denetlenenler: ölçek pozitif ve sonlu; güvenli alan tuvalin içinde; 1080×1920'lik
        /// başvuru kutusu güvenli alanın içinde; çapalar 0–1 aralığında ve sıralı; güvenli alan 9:16'dan uzunsa ölçek
        /// genişliğe göre (K4: güvenli alanın genişliği tam 1080 tuval birimi).
        /// </summary>
        /// <returns>Taşma yoksa null; varsa nedeni.</returns>
        public static string TasmaDenetle(Yerlesim y)
        {
            if (!(y.Olcek > 0f) || float.IsInfinity(y.Olcek))
            {
                return "ölçek geçersiz: " + y.Olcek;
            }

            var tuval = new Rect(Vector2.zero, y.TuvalBoyutu);
            var guvenli = y.GuvenliTuvalde;
            if (!Icinde(tuval, guvenli))
            {
                return "güvenli alan tuvalden taşıyor";
            }

            if (guvenli.width < ReferansGenislik - Pay || guvenli.height < ReferansYukseklik - Pay)
            {
                return $"güvenli alan başvurudan küçük: {guvenli.width:0.##}x{guvenli.height:0.##}";
            }

            if (!Icinde(guvenli, y.ReferansKutusu))
            {
                return "başvuru kutusu güvenli alandan taşıyor";
            }

            Vector2 enAz = y.CapaEnAz, enCok = y.CapaEnCok;
            if (enAz.x < 0f || enAz.y < 0f || enCok.x > 1f || enCok.y > 1f || enAz.x >= enCok.x || enAz.y >= enCok.y)
            {
                return $"çapalar geçersiz: {enAz} – {enCok}";
            }

            bool uzun = y.GuvenliPiksel.height * ReferansGenislik >= y.GuvenliPiksel.width * ReferansYukseklik;
            if (uzun && Mathf.Abs(guvenli.width - ReferansGenislik) > Pay)
            {
                return $"uzun ekranda ölçek genişliğe göre değil: güvenli genişlik {guvenli.width:0.##}";
            }

            return null;
        }

        private static bool Icinde(Rect dis, Rect ic) =>
            ic.xMin >= dis.xMin - Pay && ic.yMin >= dis.yMin - Pay && ic.xMax <= dis.xMax + Pay && ic.yMax <= dis.yMax + Pay;
    }
}
