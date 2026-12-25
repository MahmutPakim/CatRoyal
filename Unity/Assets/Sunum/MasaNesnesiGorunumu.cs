using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Fırlat-birleştir masasındaki bir nesnenin görünümü. Kural içermez: değdiği nesneyi sahneye bildirir, birleşme
    /// kararını çekirdek verir.
    /// </summary>
    public sealed class MasaNesnesiGorunumu : MonoBehaviour
    {
        private float _buyumeHizi;

        public int Kimlik { get; set; }

        /// <summary>Nesnenin seviyesine ait yarıçap (bölüm verisinden).</summary>
        public float Yaricap { get; set; }

        public FirlatBirlestirSahnesi Sahne { get; set; }
        public SpriteRenderer Govde { get; set; }
        public TextMesh Yazi { get; set; }
        public Rigidbody2D Cisim { get; set; }

        /// <summary>Görselin kendi rengi; taşma uyarısı bunun üstüne biner.</summary>
        public Color AsilRenk { get; set; } = Color.white;

        /// <summary>Kaybetme çizgisinin üstünde kesintisiz geçen süre, saniye (yalnız uyarı için; kuralı çekirdek işler).</summary>
        public float TasmaSuresi { get; set; }

        /// <summary>Şu anki yarıçap: birleşmeyle doğan nesne büyürken <see cref="Yaricap"/>'tan küçüktür.</summary>
        public float AnlikYaricap => transform.localScale.x * FirlatBirlestirSahnesi.DokuYaricapi;

        /// <summary>Büyümesi sürüyor mu?</summary>
        public bool Buyuyor => _buyumeHizi > 0f;

        /// <summary>
        /// Nesneyi <paramref name="ilkYaricap"/> boyuna küçültür; <paramref name="sure"/> saniyede kendi yarıçapına
        /// büyür. Süre sıfırsa ya da ilk yarıçap tam boydaysa nesne tam boyunda kalır.
        /// </summary>
        public void Buyut(float ilkYaricap, float sure)
        {
            if (sure <= 0f || ilkYaricap >= Yaricap)
            {
                return;
            }

            _buyumeHizi = (Yaricap - ilkYaricap) / sure;
            Olcekle(ilkYaricap);
        }

        // Büyüme fizik adımında ilerler: çarpıştırıcı her adımda biraz büyür, komşular adım adım ve yumuşakça itilir.
        private void FixedUpdate()
        {
            if (_buyumeHizi <= 0f)
            {
                return;
            }

            float yaricap = Mathf.MoveTowards(AnlikYaricap, Yaricap, _buyumeHizi * Time.fixedDeltaTime);
            Olcekle(yaricap);
            if (yaricap >= Yaricap)
            {
                _buyumeHizi = 0f;
            }
        }

        private void Olcekle(float yaricap) => transform.localScale = Vector3.one * (yaricap / FirlatBirlestirSahnesi.DokuYaricapi);

        private void OnCollisionEnter2D(Collision2D carpisma)
        {
            if (Sahne != null)
            {
                Sahne.Carpti(carpisma.relativeVelocity.magnitude);
            }
        }

        // Duran nesneler de bildirilir: gizli nesne ortaya çıkınca zaten değdiği nesneyle birleşebilmelidir.
        private void OnCollisionStay2D(Collision2D carpisma)
        {
            var oteki = carpisma.collider.GetComponent<MasaNesnesiGorunumu>();
            if (oteki != null && Sahne != null && Kimlik < oteki.Kimlik)
            {
                Sahne.Degdi(this, oteki);
            }
        }
    }
}
