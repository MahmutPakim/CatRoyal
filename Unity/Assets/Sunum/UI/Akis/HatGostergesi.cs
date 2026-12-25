using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// Ödül hattının küçük göstergesi (GDD 9.8, 9.9): üstte hattın adı ve basamağı, altta sıradaki basamağa kalan
    /// ilerleme. Bölüm öncesi kartında durumu, kazanma panelinde kazanılan puanla birlikte çubuğun dolmasını gösterir.
    /// </summary>
    internal sealed class HatGostergesi
    {
        private readonly RectTransform _kok;
        private readonly RectTransform _dolgu;
        private readonly TMP_Text _basamak;
        private readonly TMP_Text _puan;
        private bool _basamakGecildi;

        /// <summary>Başlığın sağında yazan: basamak, kazanılan puan ya da geçilen basamak.</summary>
        public string BasamakMetni => _basamak.text;

        /// <summary>Çubuğun üstünde yazan ilerleme.</summary>
        public string PuanMetni => _puan.text;

        public HatGostergesi(RectTransform satir, string ad, UiTema tema, string adAnahtari)
        {
            _kok = ArayuzYapisi.Dikey(satir, ad, 4f, new RectOffset(0, 0, 0, 0), true);
            var yer = _kok.gameObject.AddComponent<LayoutElement>();
            yer.flexibleWidth = 1f;
            yer.preferredWidth = 1f;

            var ust = Satir("Baslik", 46f);
            var baslik = GostergeParcalari.Yazi(tema, "Ad", UiAraclari.Ac("Ad", ust), tema.KucukBoyut * 0.92f, tema.Metin);
            baslik.alignment = TextAlignmentOptions.Left;
            baslik.text = Metinler.Al(adAnahtari);
            UiSusu.Kenarla(baslik, 0.2f);
            _basamak = GostergeParcalari.Yazi(tema, "Basamak", UiAraclari.Ac("Basamak", ust), tema.KucukBoyut * 0.92f, tema.Vurgu);
            _basamak.alignment = TextAlignmentOptions.Right;
            _basamak.rectTransform.pivot = new Vector2(1f, 0.5f);
            UiSusu.Kenarla(_basamak, 0.2f);

            GostergeParcalari.CubukKur(Satir("Cubuk", 46f), tema, 0f, out _dolgu, out _puan);
        }

        /// <summary>Hattın durumunu yazar; hat kapalıysa (null) gösterge görünmez.</summary>
        public void Ciz(OdulHatti hat)
        {
            ArayuzYapisi.Goster(_kok, hat != null);
            if (hat != null)
            {
                ArayuzYapisi.Metin(_basamak, Metinler.Al("hat.oran", hat.Basamak, hat.BasamakSayisi));
                CubukCiz(hat.BasamakPuani, hat.SiradakiHedef);
            }
        }

        /// <summary>
        /// Bölümden kazanılan puanı yazar ve çubuğu eski yerinden doldurur (<paramref name="ilerleme"/> 0-1). Puan
        /// basamağı geçirdiyse çubuk dolu kalır ve puanın yerini geçilen basamak alır.
        /// </summary>
        public void KazanciCiz(HatKazanimi kazanim, float ilerleme)
        {
            bool gorunur = kazanim != null && kazanim.Puan > 0;
            ArayuzYapisi.Goster(_kok, gorunur);
            if (!gorunur)
            {
                return;
            }

            bool gecildi = kazanim.GecilenBasamak > 0 && ilerleme >= 1f;
            ArayuzYapisi.Metin(
                _basamak,
                gecildi ? Metinler.Al("hat.basamak_gecildi", kazanim.Basamak) : Metinler.Al("hat.kazanilan", kazanim.Puan));
            CubukCiz(kazanim.OncekiPuan + (kazanim.Puan * ilerleme), kazanim.Hedef);
            if (gecildi && !_basamakGecildi)
            {
                BelirmeEfekti.Ekle(_basamak, 0f, 0.3f);
            }

            _basamakGecildi = gecildi;
        }

        /// <summary>Çubuğu basamağın hedefine göre doldurur; hedef yoksa (bütün basamaklar geçildi) puan hazneye akar.</summary>
        private void CubukCiz(float puan, int? hedef)
        {
            if (hedef.HasValue)
            {
                puan = Mathf.Min(puan, hedef.Value);
            }

            ArayuzYapisi.Metin(
                _puan,
                hedef.HasValue ? Metinler.Al("hat.oran", Mathf.FloorToInt(puan), hedef.Value) : Metinler.Al("hat.hazne"));
            GostergeParcalari.CubukDoldur(_dolgu, hedef > 0 ? puan / hedef.Value : 1f);
        }

        private RectTransform Satir(string ad, float yukseklik)
        {
            var satir = UiAraclari.Ac(ad, _kok);
            var yer = satir.gameObject.AddComponent<LayoutElement>();
            yer.minHeight = yukseklik;
            yer.preferredHeight = yukseklik;
            return satir;
        }
    }
}
