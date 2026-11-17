using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using UnityEngine;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// Sunucudan indirilen bölüm paketlerinin diskteki yeri (GDD 8.11.1): her paket tek dosyadır
    /// (<see cref="BolumPaketiVerisi.Yaz"/>), <c>persistentDataPath/paketler/paket_NNN.json</c>. Açılışta okunur ve
    /// uygulamayla gelenlerin üstüne kurulur (sürümü yeniyse yerine geçer).
    ///
    /// Yol tembel çözülür: alan başlatıcısında <c>persistentDataPath</c> okunmaz (H-01).
    /// </summary>
    public sealed class IndirilenPaketDeposu
    {
        private readonly string _verilenKlasor;

        /// <param name="klasor">Paketlerin klasörü; verilmezse persistentDataPath/paketler (test geçici klasör verir).</param>
        public IndirilenPaketDeposu(string klasor = null)
        {
            _verilenKlasor = klasor;
        }

        public string Klasor => _verilenKlasor ?? Path.Combine(Application.persistentDataPath, "paketler");

        public void Yaz(BolumPaketiVerisi paket)
        {
            Directory.CreateDirectory(Klasor);
            string yol = Path.Combine(Klasor, PaketKlasoru.Onek + paket.Paket.ToString("000") + ".json");
            string gecici = yol + ".yaziliyor";
            File.WriteAllText(gecici, paket.Yaz());
            if (File.Exists(yol))
            {
                File.Delete(yol);
            }

            File.Move(gecici, yol);
        }

        /// <summary>Kayıtlı paketler, paket numarasına göre sıralı. Okunamayan dosya atlanır ve uyarı listesine girer.</summary>
        public IReadOnlyList<BolumPaketiVerisi> Oku(List<string> uyarilar)
        {
            var paketler = new List<BolumPaketiVerisi>();
            if (!Directory.Exists(Klasor))
            {
                return paketler;
            }

            foreach (string yol in Directory.GetFiles(Klasor, PaketKlasoru.Onek + "*.json").OrderBy(y => y))
            {
                try
                {
                    paketler.Add(BolumPaketiVerisi.Oku(File.ReadAllText(yol)));
                }
                catch (BolumVerisiHatasi hata)
                {
                    uyarilar?.Add(Path.GetFileName(yol) + ": " + hata.Message);
                }
                catch (IOException hata)
                {
                    uyarilar?.Add(Path.GetFileName(yol) + ": " + hata.Message);
                }
            }

            return paketler.OrderBy(p => p.Paket).ToList();
        }
    }
}
