using System;
using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Ana ekranın üstünde uçan küçük resimler: kazanılan para ve yıldız sayacına, harcanan yıldız odadaki yerine gider;
    /// inşa edilen eşyanın çevresinde pırıltı saçılır. Resimler havuzdan gelir, dokunmayı tutmaz.
    /// </summary>
    public sealed class UcanOduller : MonoBehaviour
    {
        private const int Havuz = 40;

        private struct Ucan
        {
            public RectTransform Alan;
            public Image Resim;
            public Vector2 Bas;
            public Vector2 Orta;
            public Vector2 Son;
            public float Gecen;
            public float Sure;
            public float Boy;
            public float Donme;
            public bool Pirilti;
            public Action Vardi;
        }

        private readonly Ucan[] _ucanlar = new Ucan[Havuz];
        private RectTransform _kok;

        public static UcanOduller Kur(Transform ebeveyn)
        {
            var kok = UiAraclari.Ac("UcanOduller", ebeveyn);
            var u = kok.gameObject.AddComponent<UcanOduller>();
            u._kok = kok;
            for (int i = 0; i < Havuz; i++)
            {
                var alan = AnaParcalar.Kutu(kok, "Ucan", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 90f));
                u._ucanlar[i].Alan = alan;
                u._ucanlar[i].Resim = AnaParcalar.Resim(alan, null);
                alan.gameObject.SetActive(false);
            }

            return u;
        }

        /// <summary>
        /// <paramref name="adet"/> resmi bir yaydan hedefe uçurur; <paramref name="vardi"/> her varışta sıra
        /// numarasıyla çağrılır (sonuncusu adet − 1).
        /// </summary>
        public void Ucur(Sprite sprite, Vector3 nereden, Vector3 nereye, int adet, Action<int> vardi, float gecikme = 0f)
        {
            var bas = Yerel(nereden);
            var son = Yerel(nereye);
            adet = Mathf.Clamp(adet, 1, 12);
            for (int i = 0; i < adet; i++)
            {
                int no = i;
                var sapma = UnityEngine.Random.insideUnitCircle * (adet > 1 ? 130f : 0f);
                float yan = (son.x >= bas.x ? -1f : 1f) * UnityEngine.Random.Range(40f, 240f);
                if (!Koy(new Ucan
                {
                    Bas = bas + sapma,
                    Orta = Vector2.Lerp(bas, son, 0.35f) + sapma + new Vector2(yan, -60f),
                    Son = son,
                    Gecen = -gecikme - (i * 0.055f),
                    Sure = 0.62f,
                    Boy = 92f,
                    Donme = UnityEngine.Random.Range(-160f, 160f),
                    Vardi = () => vardi?.Invoke(no),
                }, sprite, Color.white))
                {
                    // Havuz doluysa resim uçmaz ama varışı kaybolmaz (sayaç beklemede kalmasın).
                    vardi?.Invoke(no);
                }
            }
        }

        /// <summary>Noktadan dört yana saçılan yıldız ve ışık parçaları.</summary>
        public void Pirilti(Vector3 nokta, float yaricap, Sprite sprite, int adet = 18)
        {
            var bas = Yerel(nokta);
            for (int i = 0; i < adet; i++)
            {
                float aci = ((i + UnityEngine.Random.value) / adet) * Mathf.PI * 2f;
                float uzak = yaricap * UnityEngine.Random.Range(0.6f, 1.25f);
                var son = bas + (new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)) * uzak);
                bool yildiz = i % 3 != 0;
                Koy(new Ucan
                {
                    Bas = Vector2.Lerp(bas, son, 0.3f),
                    Orta = Vector2.Lerp(bas, son, 0.85f) + new Vector2(0f, 40f),
                    Son = son + new Vector2(0f, -30f),
                    Sure = UnityEngine.Random.Range(0.55f, 0.95f),
                    Boy = UnityEngine.Random.Range(34f, 74f),
                    Donme = UnityEngine.Random.Range(-260f, 260f),
                    Pirilti = true,
                }, yildiz ? sprite : SunumDokulari.YumusakNokta, yildiz ? Color.white : new Color(1f, 0.92f, 0.6f));
            }
        }

        private Vector2 Yerel(Vector3 dunya) => _kok.InverseTransformPoint(dunya);

        private bool Koy(Ucan yeni, Sprite sprite, Color renk)
        {
            for (int i = 0; i < Havuz; i++)
            {
                if (_ucanlar[i].Sure > 0f)
                {
                    continue;
                }

                yeni.Alan = _ucanlar[i].Alan;
                yeni.Resim = _ucanlar[i].Resim;
                AnaParcalar.ResimKoy(yeni.Resim, sprite);
                yeni.Resim.color = renk;
                yeni.Alan.sizeDelta = new Vector2(yeni.Boy, yeni.Boy);
                _ucanlar[i] = yeni;
                return true;
            }

            return false;
        }

        private void Update()
        {
            float dt = Mathf.Min(UiZaman.Delta, 0.05f);
            for (int i = 0; i < Havuz; i++)
            {
                if (_ucanlar[i].Sure <= 0f)
                {
                    continue;
                }

                _ucanlar[i].Gecen += dt;
                var u = _ucanlar[i];
                if (u.Gecen < 0f)
                {
                    continue;
                }

                float t = u.Gecen / u.Sure;
                if (t >= 1f)
                {
                    Birak(i);
                    u.Vardi?.Invoke();
                    continue;
                }

                if (!u.Alan.gameObject.activeSelf)
                {
                    u.Alan.gameObject.SetActive(true);
                }

                // Uçan ödül yavaş kalkar hızlı varır; pırıltı hızlı saçılıp yavaşlar.
                float o = u.Pirilti ? 1f - ((1f - t) * (1f - t)) : t * t * (1.6f - (0.6f * t));
                var a = Vector2.LerpUnclamped(u.Bas, u.Orta, o);
                var b = Vector2.LerpUnclamped(u.Orta, u.Son, o);
                u.Alan.anchoredPosition = Vector2.LerpUnclamped(a, b, o);
                u.Alan.localRotation = Quaternion.Euler(0f, 0f, u.Donme * t);
                float olcek = u.Pirilti ? Mathf.Sin(Mathf.Clamp01((1f - t) * 1.2f) * Mathf.PI * 0.5f) : Mathf.Min(1f, 0.4f + (t * 5f)) * (1f - (0.35f * t * t));
                u.Alan.localScale = new Vector3(olcek, olcek, 1f);
            }
        }

        /// <summary>Ekran kapanırsa yoldakiler varmış sayılır.</summary>
        private void OnDisable()
        {
            for (int i = 0; i < Havuz; i++)
            {
                if (_ucanlar[i].Sure > 0f)
                {
                    var vardi = _ucanlar[i].Vardi;
                    Birak(i);
                    vardi?.Invoke();
                }
            }
        }

        private void Birak(int i)
        {
            _ucanlar[i].Sure = 0f;
            _ucanlar[i].Vardi = null;
            _ucanlar[i].Alan.gameObject.SetActive(false);
        }
    }
}
