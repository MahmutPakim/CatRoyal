using System;

namespace CatRoyal.Sunum.Zamanlama
{
    /// <summary>
    /// Bir <see cref="ZamanCizelgesi"/>'nin oynatma saati (S1-27). UnityEngine kullanmaz; görünüm her karede
    /// <see cref="Ilerle"/>'yi geçen süreyle çağırır.
    ///
    /// Sözleşme: her olay tam bir kez başlatılır ya da atlanır, liste (çizelge) sırasıyla. Bir olay, saat çizelgedeki
    /// <see cref="OlayZamani.Baslangic"/>'ına ulaştığı ilk <see cref="Ilerle"/> çağrısında başlar. Oynatma yarıda
    /// kesilir (<see cref="KesimKoy"/>) ya da atlanırsa (<see cref="Atla"/>) başlamamış olaylar sırayla "atlandı"
    /// olarak bildirilir; hiçbiri kaybolmaz, hiçbiri iki kez gelmez.
    /// </summary>
    public sealed class OynatmaAkisi
    {
        private double? _kesim;

        public OynatmaAkisi(ZamanCizelgesi cizelge)
        {
            Cizelge = cizelge ?? throw new ArgumentNullException(nameof(cizelge));
        }

        public ZamanCizelgesi Cizelge { get; }

        /// <summary>Oynatmanın başından geçen süre (sn).</summary>
        public double Saat { get; private set; }

        /// <summary>Henüz başlamamış ilk olayın sırası; hepsi başladıysa <see cref="ZamanCizelgesi.Adet"/>.</summary>
        public int Siradaki { get; private set; }

        /// <summary>Bütün olaylar başladı (ya da atlandı) ve son animasyonun süresi doldu.</summary>
        public bool Bitti { get; private set; }

        /// <summary>En az bir olay animasyonsuz (atlanarak) bildirildi.</summary>
        public bool Atlandi { get; private set; }

        /// <summary>Kesim anı: bu andan sonra başlayacak olaylar oynatılmaz, saat buraya gelince atlanır.</summary>
        public double? Kesim => _kesim;

        /// <summary>
        /// Oynatmayı <paramref name="zaman"/> anında keser: başlangıcı bu ana eşit ya da sonra olan olaylar
        /// oynatılmaz; saat bu ana gelince kalan olaylar sırayla atlanır ve oynatma biter.
        /// </summary>
        public void KesimKoy(double zaman)
        {
            _kesim = _kesim.HasValue ? Math.Min(_kesim.Value, zaman) : zaman;
        }

        /// <param name="gecen">Son çağrıdan bu yana geçen süre (sn); ilk çağrı 0 ile yapılabilir.</param>
        /// <param name="basla">Animasyonu başlayan olay (çizelge kaydıyla).</param>
        /// <param name="atla">Animasyonsuz bildirilen olay (kesim ya da atlama).</param>
        public void Ilerle(double gecen, Action<OlayZamani> basla, Action<OlayZamani> atla)
        {
            if (gecen < 0) throw new ArgumentOutOfRangeException(nameof(gecen));
            if (Bitti) return;

            Saat += gecen;
            while (!Bitti && Siradaki < Cizelge.Adet)
            {
                var kayit = Cizelge[Siradaki];
                if (kayit.Baslangic > Saat || (_kesim.HasValue && kayit.Baslangic >= _kesim.Value))
                {
                    break;
                }

                // Sıra çağrıdan önce ilerler: dinleyen (basla içinde) oynatmayı atlatsa bile olay iki kez gelmez.
                Siradaki++;
                basla?.Invoke(kayit);
            }

            if (Bitti) return;

            if (_kesim.HasValue && Saat >= _kesim.Value)
            {
                Atla(atla);
                return;
            }

            if (Siradaki >= Cizelge.Adet && Saat >= Cizelge.ToplamSure)
            {
                Bitti = true;
            }
        }

        /// <summary>Başlamamış bütün olayları sırayla animasyonsuz bildirir ve oynatmayı bitirir.</summary>
        public void Atla(Action<OlayZamani> atla)
        {
            if (Bitti) return;

            // Önce bitti işaretlenir: atla içinden yeniden çağrılsa da olaylar bir kez gelir.
            Bitti = true;
            while (Siradaki < Cizelge.Adet)
            {
                var kayit = Cizelge[Siradaki++];
                Atlandi = true;
                atla?.Invoke(kayit);
            }
        }
    }
}
