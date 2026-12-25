using System;
using CatRoyal.Cekirdek.Meta;
using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Çekirdeğin pencere kuyruğundan (<see cref="PencereKuyrugu"/>, GDD 9.4.5, 10.0.3) gelen bir pencerenin tabanı.
    /// Kuyruktaki kaydı (<see cref="Kayit"/>) gösterir; kapanınca kuyruğa "gösterildi" der, çok adımlı tanıtımda
    /// adımı kuyrukta ilerletir. Hangi kayda hangi pencerenin açılacağını <see cref="KuyrukPenceresiBaglayici"/>'ye
    /// verilen üretici seçer.
    /// </summary>
    public abstract class KuyrukPenceresi : UiPencere
    {
        private PencereKuyrugu _kuyruk;

        /// <summary>Kuyruktaki kayıt (kimlik, tür, adımlar); bağlanmadan önce null.</summary>
        public Pencere Kayit { get; private set; }

        /// <summary>Tanıtım atlanabilir (GDD 9.4.5); öteki pencereler geri tuşuyla kapanır, adımlı ve atlanamaz olan kapanmaz.</summary>
        public override bool GeriIleKapanir => Kayit == null || Kayit.Atlanabilir || Kayit.Adimlar.Count == 0;

        internal void KuyrugaBagla(PencereKuyrugu kuyruk, Pencere kayit)
        {
            _kuyruk = kuyruk;
            Kayit = kayit;
        }

        /// <summary>Çok adımlı pencerede sonraki adıma geçer; son adımdan sonra pencere kapanır.</summary>
        /// <returns>Pencere hâlâ açıksa true.</returns>
        protected bool SonrakiAdim()
        {
            if (_kuyruk == null || _kuyruk.Acik != Kayit)
            {
                Kapat("adim");
                return false;
            }

            if (_kuyruk.AdimIlerle())
            {
                AdimDegisti();
                return true;
            }

            Kapat("adim");
            return false;
        }

        /// <summary>Tanıtımı atlar (GDD 9.4.5); atlanamayan pencerede bir şey yapmaz.</summary>
        protected bool Atla()
        {
            if (Kayit == null || !Kayit.Atlanabilir)
            {
                return false;
            }

            Kapat("atla");
            return true;
        }

        /// <summary>Adım değişti; <see cref="Pencere.GecerliAdim"/> yeni adımı verir.</summary>
        protected virtual void AdimDegisti()
        {
        }

        /// <inheritdoc />
        protected override void KapandiktanSonra()
        {
            // Kuyrukta bu kayıt hâlâ açıksa gösterilmiş say. Atlama da gösterilmiş sayılır (PencereKuyrugu.Atla).
            if (_kuyruk != null && _kuyruk.Acik == Kayit)
            {
                if (KapanisNedeni == "atla" && Kayit.Atlanabilir)
                {
                    _kuyruk.Atla();
                }
                else
                {
                    _kuyruk.Kapat();
                }
            }
        }
    }

    /// <summary>
    /// Çekirdeğin pencere kuyruğunu <see cref="EkranYoneticisi"/>'ye bağlar (S1-14'ün tasarım ucu; S1-32 kullanır).
    /// <see cref="Denetle"/> çağrıldığında yığında pencere yoksa ve <c>uygun</c> izin veriyorsa kuyruğun sıradaki
    /// penceresini açar; o pencere kapanınca kuyruğa işler ve sıradakine geçer.
    ///
    /// Üretici bir kayıt için pencere veremezse (null) kayıt kuyrukta açık kalır, gösterilmiş sayılmaz: bir sonraki
    /// <see cref="Denetle"/> yeniden dener. Böylece görünümü henüz yazılmamış bir tanıtım kaybolmaz; ama kuyruk o
    /// kayıtta bekler.
    /// </summary>
    public sealed class KuyrukPenceresiBaglayici : IDisposable
    {
        private readonly EkranYoneticisi _yonetici;
        private readonly Func<PencereKuyrugu> _kuyruk;
        private readonly Func<Pencere, KuyrukPenceresi> _uret;
        private readonly Func<bool> _uygun;
        private string _uyarilan;

        /// <param name="yonetici">Pencerelerin açılacağı yönetici.</param>
        /// <param name="kuyruk">
        /// Kuyruğu her seferinde veren işlev (ör. <c>() =&gt; koku.Oyuncu?.Pencereler</c>): kayıt silinince oyuncu değişir,
        /// kuyruk saklanmaz.
        /// </param>
        /// <param name="uret">Kayda göre pencereyi yaratır ve döndürür (açmaz); bilinmeyen kayıtta null.</param>
        /// <param name="uygun">Kuyruk penceresi şu an açılabilir mi (ör. oyun sırasında değil); null ise her zaman.</param>
        public KuyrukPenceresiBaglayici(
            EkranYoneticisi yonetici, Func<PencereKuyrugu> kuyruk, Func<Pencere, KuyrukPenceresi> uret, Func<bool> uygun = null)
        {
            _yonetici = yonetici ?? throw new ArgumentNullException(nameof(yonetici));
            _kuyruk = kuyruk ?? throw new ArgumentNullException(nameof(kuyruk));
            _uret = uret ?? throw new ArgumentNullException(nameof(uret));
            _uygun = uygun;
        }

        /// <summary>Bu bağlayıcının açtığı ve hâlâ açık olan pencere; yoksa null.</summary>
        public KuyrukPenceresi Gosterilen { get; private set; }

        /// <summary>
        /// Gösterilmeden kapatılacak kayıtlar: bu sürümde ekranı olmayan özelliklerin duyuruları. Verilmezse her kayıt gösterilir.
        /// </summary>
        public Func<Pencere, bool> Gec { get; set; }

        /// <summary>Uygunsa kuyruğun sıradaki penceresini açar.</summary>
        /// <returns>Bir pencere açıldıysa true.</returns>
        public bool Denetle()
        {
            var kuyruk = _kuyruk();
            if (kuyruk == null || Gosterilen != null || _yonetici.PencereAcik || (_uygun != null && !_uygun()))
            {
                return false;
            }

            var kayit = kuyruk.Ac();
            while (kayit != null && Gec != null && Gec(kayit))
            {
                kuyruk.Kapat();
                kayit = kuyruk.Ac();
            }

            if (kayit == null)
            {
                return false;
            }

            var pencere = _uret(kayit);
            if (pencere == null)
            {
                if (_uyarilan != kayit.Kimlik)
                {
                    _uyarilan = kayit.Kimlik;
                    Debug.LogWarning("Kuyruk penceresinin görünümü yok: " + kayit.Kimlik);
                }

                return false;
            }

            pencere.KuyrugaBagla(kuyruk, kayit);
            pencere.Kapandi += Kapandi;
            Gosterilen = pencere;
            _yonetici.PencereAc(pencere);
            return true;
        }

        private void Kapandi(UiPencere pencere)
        {
            pencere.Kapandi -= Kapandi;
            if (pencere == Gosterilen)
            {
                Gosterilen = null;
                Denetle();
            }
        }

        public void Dispose()
        {
            if (Gosterilen != null)
            {
                Gosterilen.Kapandi -= Kapandi;
                Gosterilen = null;
            }
        }
    }
}
