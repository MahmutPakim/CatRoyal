using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Fırlat-birleştir masasındaki bir nesnenin görünümü. Kural içermez: değdiği nesneyi sahneye bildirir, birleşme
    /// kararını çekirdek verir.
    /// </summary>
    public sealed class MasaNesnesiGorunumu : MonoBehaviour
    {
        public int Kimlik { get; set; }
        public float Yaricap { get; set; }
        public FirlatBirlestirSahnesi Sahne { get; set; }
        public SpriteRenderer Govde { get; set; }
        public TextMesh Yazi { get; set; }
        public Rigidbody2D Cisim { get; set; }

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
