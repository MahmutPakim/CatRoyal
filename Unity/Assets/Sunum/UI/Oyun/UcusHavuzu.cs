using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// Hedef öğesinin tahtadan hedef simgesine uçuşu (S1-18, GDD 7.1.5). Uçan öğeler <c>Ucan</c> katmanında, nesne
    /// havuzundan gelir: inen öğe yok edilmez, gizlenip havuza döner; bir sonraki uçuş onu kullanır. Uçuşları gösterge
    /// her karede <see cref="Ilerlet"/> ile yürütür; ilerletme bellek ayırmaz.
    ///
    /// Süre <see cref="UcusSuresi"/>: gösterge kurulurken <c>sunum_hedef_ucus_suresi</c>'nden atanır.
    /// </summary>
    public sealed class UcusHavuzu
    {
        /// <summary>Tablo okunmadığında (testte) bir uçuşun süresi, saniye.</summary>
        public const float VarsayilanUcusSuresi = 0.55f;

        /// <summary>Bir uçuşun süresi, saniye (sunum_hedef_ucus_suresi).</summary>
        public float UcusSuresi { get; set; } = VarsayilanUcusSuresi;

        /// <summary>Uçan öğenin boyu, tuval birimi.</summary>
        private const float OgeBoyu = 96f;

        /// <summary>Uçan öğenin büyütmesi (kurtarma sahnesinde öğeler iridir).</summary>
        public float Buyutme { get; set; } = 1f;

        /// <summary>Yayın yüksekliği, uçuş mesafesine oranla (yolu düz değil kavisli yapar).</summary>
        private const float KavisOrani = 0.18f;

        /// <summary>İnerken ulaşılan ölçek (simgeye "girer").</summary>
        private const float VarisOlcegi = 0.6f;

        private sealed class Ucus
        {
            public RectTransform Kok;
            public Image Resim;
            public RectTransform Hedef;
            public Vector2 Baslangic;
            public float Gecen;
            public UcusIstegi Istek;
        }

        private readonly RectTransform _katman;
        private readonly List<Ucus> _ucanlar = new List<Ucus>();
        private readonly Stack<Ucus> _bosta = new Stack<Ucus>();
        private readonly Action<UcusIstegi> _indi;

        /// <param name="katman">Uçan öğelerin konacağı katman (<c>UiKatmani.Ucan</c>).</param>
        /// <param name="indi">Uçuş simgeye inince çağrılır.</param>
        /// <param name="onceden">Havuzda baştan hazırlanacak öğe sayısı.</param>
        public UcusHavuzu(RectTransform katman, Action<UcusIstegi> indi, int onceden = 16)
        {
            _katman = katman != null ? katman : throw new ArgumentNullException(nameof(katman));
            _indi = indi;
            for (int i = 0; i < onceden; i++)
            {
                _bosta.Push(Yarat());
            }
        }

        /// <summary>Şu an uçan öğe sayısı.</summary>
        public int UcanSayisi => _ucanlar.Count;

        /// <summary>Havuzun yarattığı bütün öğeler (uçan + boşta). Havuz yalnız eşzamanlı uçuş tepe sayısına dek büyür.</summary>
        public int YaratilanSayisi { get; private set; }

        /// <summary>
        /// Yeni bir uçuş başlatır.
        /// </summary>
        /// <param name="istek">Uçuşun hedef türü ve inince gösterilecek değer.</param>
        /// <param name="baslangicEkran">Kaynak hücrenin ekran konumu, piksel (sol alt 0,0).</param>
        /// <param name="hedef">Hedef simgesi; uçuş her karede onun o anki konumuna yönelir.</param>
        /// <param name="sprite">Uçan öğenin görseli (simgeninki).</param>
        /// <param name="renk">Uçan öğenin rengi.</param>
        public void Baslat(UcusIstegi istek, Vector2 baslangicEkran, RectTransform hedef, Sprite sprite, Color renk)
        {
            var ucus = _bosta.Count > 0 ? _bosta.Pop() : Yarat();
            ucus.Istek = istek;
            ucus.Hedef = hedef;
            ucus.Gecen = 0f;
            ucus.Baslangic = Cati.UiTuvali.EkrandanYerele(_katman, baslangicEkran);
            ucus.Resim.sprite = sprite;
            ucus.Resim.color = renk;
            ucus.Kok.anchoredPosition = ucus.Baslangic;
            ucus.Kok.localScale = Vector3.one * Buyutme;
            ucus.Kok.gameObject.SetActive(true);
            _ucanlar.Add(ucus);
        }

        /// <summary>Uçuşları <paramref name="sure"/> saniye ilerletir; inenleri bildirir ve havuza döndürür.</summary>
        public void Ilerlet(float sure)
        {
            for (int i = 0; i < _ucanlar.Count; i++)
            {
                var ucus = _ucanlar[i];
                ucus.Gecen += sure;
                float t = Mathf.Clamp01(ucus.Gecen / UcusSuresi);
                var varis = HedefKonumu(ucus);

                // Yavaş başlar, hızlanarak iner; yol yukarı doğru hafif bir kavis çizer.
                float e = t * t * (3f - (2f * t));
                var duz = Vector2.LerpUnclamped(ucus.Baslangic, varis, e);
                float kavis = (varis - ucus.Baslangic).magnitude * KavisOrani * 4f * t * (1f - t);
                ucus.Kok.anchoredPosition = duz + new Vector2(0f, kavis);
                float olcek = Buyutme * Mathf.Lerp(1f, VarisOlcegi, e);
                ucus.Kok.localScale = new Vector3(olcek, olcek, 1f);

                if (t >= 1f)
                {
                    Birak(i);
                    i--;
                    _indi?.Invoke(ucus.Istek);
                }
            }
        }

        /// <summary>Bütün uçuşları bildirmeden durdurur (gösterge kapandı).</summary>
        public void Temizle()
        {
            for (int i = _ucanlar.Count - 1; i >= 0; i--)
            {
                Birak(i);
            }
        }

        private Vector2 HedefKonumu(Ucus ucus)
        {
            if (ucus.Hedef == null)
            {
                return ucus.Baslangic;
            }

            // Ekran üstü tuvalde dünya konumu ekran pikselidir.
            return Cati.UiTuvali.EkrandanYerele(_katman, RectTransformUtility.WorldToScreenPoint(null, ucus.Hedef.position));
        }

        private void Birak(int sira)
        {
            // Sıra korunur: aynı karede inen uçuşlar başladıkları sırayla bildirilir.
            var ucus = _ucanlar[sira];
            _ucanlar.RemoveAt(sira);
            ucus.Hedef = null;
            ucus.Kok.gameObject.SetActive(false);
            _bosta.Push(ucus);
        }

        private Ucus Yarat()
        {
            var nesne = new GameObject("UcanHedef", typeof(RectTransform)) { layer = 5 };
            var kok = (RectTransform)nesne.transform;
            kok.SetParent(_katman, false);
            kok.anchorMin = kok.anchorMax = kok.pivot = new Vector2(0.5f, 0.5f);
            kok.sizeDelta = new Vector2(OgeBoyu, OgeBoyu);
            var resim = nesne.AddComponent<Image>();
            resim.raycastTarget = false;
            resim.preserveAspect = true;
            nesne.SetActive(false);
            YaratilanSayisi++;
            return new Ucus { Kok = kok, Resim = resim };
        }
    }
}
