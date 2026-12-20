using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler
{
    /// <summary>Oyunun çaldığı her ses (Sesler sabitleri ve kombo arpejleri) Resources/Sesler altında yüklenebilir.</summary>
    public class SesDosyalariTesti
    {
        [Test]
        public void Her_ses_dosyasi_yuklenir()
        {
            var adlar = typeof(Sesler).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(a => a.IsLiteral && a.FieldType == typeof(string))
                .Select(a => (string)a.GetRawConstantValue())
                .Concat(Enumerable.Range(2, 4).Select(i => "kombo_" + i))
                .ToList();
            Assert.That(adlar.Count, Is.GreaterThan(10));
            foreach (var ad in adlar)
            {
                Assert.That(Resources.Load<AudioClip>("Sesler/" + ad), Is.Not.Null, ad + " sesi yok");
            }
        }
    }
}
