using System.Collections.Generic;
using CatRoyal.Cekirdek.Olaylar;

namespace CatRoyal.Sunum.Zamanlama
{
    /// <summary>Bir olayın oynatma zamanı. Zamanlar oynatmanın başından saniyedir.</summary>
    public sealed class OlayZamani
    {
        public OlayZamani(int sira, Olay olay, double baslangic, double sure, double mesafe = 0)
        {
            Sira = sira;
            Olay = olay;
            Baslangic = baslangic;
            Sure = sure;
            Mesafe = mesafe;
        }

        /// <summary>Olayın listedeki indisi.</summary>
        public int Sira { get; }

        public Olay Olay { get; }

        /// <summary>Olayın görünümde başladığı an.</summary>
        public double Baslangic { get; }

        /// <summary>
        /// Olayın animasyon süresi. Adımlı olayda bir sonraki adıma kadar geçen süredir; şu olaylarda ayrıdır:
        /// <see cref="RenkKuresiTetiklendi"/> küre beklemesi, ikinci <see cref="RenkSecildi"/> renk geçişi,
        /// hedefli <see cref="GudumluKalkti"/> inişe kadar uçuş. Düşmede ivmeli iniş süresidir.
        /// </summary>
        public double Sure { get; }

        public double Bitis => Baslangic + Sure;

        /// <summary>
        /// Düşme olaylarında taşın durgun başlayıp hedefine kadar aldığı yol (hücre); diğerlerinde 0.
        /// <see cref="TasDustu"/>: Nereye − Nereden. <see cref="TasGirdi"/>: giriş kuyruğunda üst üste dizilmiş
        /// başlangıç yerinden hedefe (sıra + hedef satırı − giriş satırı). <see cref="TasCaprazKaydi"/>: 1.
        /// Taşın t anındaki yolu <see cref="SunumSureleri.DusmeMesafesi"/>(t − Baslangic), en çok Mesafe.
        /// </summary>
        public double Mesafe { get; }
    }

    /// <summary>Bir olay listesinin zamanlaması: her olayın başlangıcı ve süresi, liste sırasıyla.</summary>
    public sealed class ZamanCizelgesi
    {
        public ZamanCizelgesi(IReadOnlyList<OlayZamani> olaylar, double toplamSure)
        {
            Olaylar = olaylar;
            ToplamSure = toplamSure;
        }

        /// <summary>Olay listesiyle aynı sırada; <c>Olaylar[i].Olay</c> listenin i. olayıdır.</summary>
        public IReadOnlyList<OlayZamani> Olaylar { get; }

        /// <summary>
        /// Son animasyon bitip görünüm tahtayla eşitlenene kadar geçen süre: son olayın bitişi + <see cref="SabitSureler.Bitis"/>,
        /// düşmede en geç oturmanın iniş esnemesi (<see cref="SabitSureler.InisEsnemesi"/>) bundan uzunsa onun sonu.
        /// </summary>
        public double ToplamSure { get; }

        public OlayZamani this[int sira] => Olaylar[sira];

        public int Adet => Olaylar.Count;
    }
}
