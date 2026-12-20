using NUnit.Framework;

namespace CatRoyal.Sunum.Testler
{
    /// <summary>Derleme tanımlarının ve komut satırı test koşusunun çalıştığını gösterir (S1-03).</summary>
    public class IskeletTesti
    {
        [Test]
        public void EditMode_testleri_kosuyor()
        {
            Assert.That(typeof(OyunVerisi).Assembly.GetName().Name, Is.EqualTo("CatRoyal.Sunum"));
        }
    }
}
