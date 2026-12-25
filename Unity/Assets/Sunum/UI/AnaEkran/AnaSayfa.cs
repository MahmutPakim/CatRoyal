using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Ana ekranın bir sekmesinin sayfası. Sayfa ekranın tamamını kaplar; içeriği <see cref="Govde"/>'dedir: güvenli
    /// alanda, üst sayaçlarla alt sekmelerin arasında.
    /// </summary>
    public abstract class AnaSayfa : MonoBehaviour
    {
        /// <summary>Üst çubuğun altından içeriğe kalan boşluk.</summary>
        private const float UstPay = 158f;

        protected AnaEkranArayuzu Arayuz { get; private set; }

        protected OyunKoku Koku { get; private set; }

        protected UiTema Tema { get; private set; }

        /// <summary>Sayfanın ekranı kaplayan kökü.</summary>
        public RectTransform Kok { get; private set; }

        /// <summary>İçeriğin alanı.</summary>
        protected RectTransform Govde { get; private set; }

        protected Oyuncu Oyuncu => Koku.Oyuncu;

        /// <summary>Arka planın bu sayfadaki karartması (0-1); liste sayfalarında yazılar okunsun diye koyudur.</summary>
        public virtual float Karartma => 0.62f;

        internal static T Kur<T>(AnaEkranArayuzu arayuz, OyunKoku koku, RectTransform ebeveyn) where T : AnaSayfa
        {
            var kok = UiAraclari.Ac(typeof(T).Name, ebeveyn);
            var sayfa = kok.gameObject.AddComponent<T>();
            sayfa.Arayuz = arayuz;
            sayfa.Koku = koku;
            sayfa.Tema = koku.Ekranlar.Tema;
            sayfa.Kok = kok;
            sayfa.ArkayiKur();
            var guvenli = UiAraclari.Ac("Guvenli", kok);
            guvenli.gameObject.AddComponent<GuvenliAlanUygulayici>();
            sayfa.Govde = UiAraclari.Ac("Govde", guvenli);
            sayfa.Govde.offsetMin = new Vector2(0f, AltSekmeler.Yukseklik);
            sayfa.Govde.offsetMax = new Vector2(0f, -UstPay);
            sayfa.Olustur();
            kok.gameObject.SetActive(false);
            return sayfa;
        }

        /// <summary>İçeriğin arkasında, ekranın tamamını kaplayan parçalar (saray odası).</summary>
        protected virtual void ArkayiKur()
        {
        }

        protected abstract void Olustur();

        /// <summary>Oyuncunun durumunu yazar; sayfa görünürken yarım saniyede bir ve her işlemden sonra çağrılır.</summary>
        public abstract void Yenile();

        /// <summary>Sekme seçildi.</summary>
        public virtual void Acildi()
        {
        }

        /// <summary>Sayfanın üstündeki kurdeleli başlık; <see cref="Govde"/>'nin tepesinde 130 birim kaplar.</summary>
        protected void SayfaBasligi(string metin)
        {
            var alan = AnaParcalar.Kutu(Govde, "SayfaBasligi", new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(660f, 130f));
            alan.gameObject.AddComponent<VerticalLayoutGroup>();
            UiSusu.SeritBaslik(alan, Tema, "Baslik", 130f, 30f).text = metin;
            BelirmeEfekti.Ekle(alan, 0.05f, 0.6f);
        }

        /// <summary>Başlığın altında dikey kaydırılan liste.</summary>
        protected RectTransform Liste(float ust, float alt, out ScrollRect kaydirma)
        {
            var alan = UiAraclari.Ac("Liste", Govde);
            alan.offsetMin = new Vector2(0f, alt);
            alan.offsetMax = new Vector2(0f, -ust);
            return AnaParcalar.Kaydirma(alan, false, 22f, new RectOffset(44, 44, 14, 44), out kaydirma);
        }

        /// <summary>Altın çerçeveli kart zemini.</summary>
        protected RectTransform Kart(RectTransform satir)
        {
            AnaParcalar.Zemin(satir, Tema, UiAnahtarlari.Panel, Tema.Panel);
            return satir;
        }
    }
}
