using System;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Pencerenin tabanı (S1-14): çıkış onayı, ek hamle teklifi, tanıtım gibi. <see cref="UiKatmani.Pencere"/>
    /// katmanında üst üste açılır (<see cref="EkranYoneticisi.PencereAc(UiPencere)"/>); yalnız en üstteki girdi alır.
    /// En üstteki pencerenin hemen altında bir karartma durur: altındaki pencerelere ve ekrana dokunmayı keser.
    /// </summary>
    public abstract class UiPencere : UiGorunumu
    {
        /// <summary>Neden kapandığı ("geri", "disari" ya da pencerenin <see cref="Kapat"/>'a verdiği ad); açıkken null olabilir.</summary>
        public string KapanisNedeni { get; set; }

        /// <summary>Pencere kapandı (yığından çıktı). Kapanış nedeni <see cref="KapanisNedeni"/>'nde.</summary>
        public event Action<UiPencere> Kapandi;

        /// <summary>Arkasında görünür karartma ister mi? İstemese de altına dokunulamaz (saydam engel).</summary>
        public virtual bool Karartma => true;

        /// <summary>Geri tuşu pencereyi kapatır mı? Kapatmasa da geri tuşu pencerenin altına geçmez.</summary>
        public virtual bool GeriIleKapanir => true;

        /// <summary>Karartmaya (pencerenin dışına) dokununca kapanır mı?</summary>
        public virtual bool DisinaDokununcaKapanir => false;

        /// <summary>Kapanınca nesnesi yok edilir mi? False ise gizlenir ve yeniden açılabilir.</summary>
        public virtual bool KapanincaYokEt => true;

        /// <summary>Pencereyi kapatır (yığının neresinde olursa olsun).</summary>
        public void Kapat(string neden = null)
        {
            if (neden != null)
            {
                KapanisNedeni = neden;
            }

            if (Yonetici != null)
            {
                Yonetici.PencereKapat(this);
            }
        }

        /// <inheritdoc />
        public override bool GeriIstendi()
        {
            if (GeriIleKapanir)
            {
                Kapat("geri");
            }

            return true;
        }

        /// <summary>Karartmaya dokunuldu (bu pencere en üstteyken).</summary>
        protected internal virtual void DisinaDokunuldu()
        {
            if (DisinaDokununcaKapanir)
            {
                Kapat("disari");
            }
        }

        /// <summary>Yığından çıkarıldıktan hemen sonra, gizlendikten sonra çağrılır.</summary>
        protected virtual void KapandiktanSonra()
        {
        }

        internal void KapanisiBildir()
        {
            KapandiktanSonra();
            Kapandi?.Invoke(this);
        }
    }
}
