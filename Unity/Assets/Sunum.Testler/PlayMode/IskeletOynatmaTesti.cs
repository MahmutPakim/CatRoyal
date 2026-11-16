using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler
{
    /// <summary>PlayMode test koşusunun çalıştığını gösterir (S1-03).</summary>
    public class IskeletOynatmaTesti
    {
        [UnityTest]
        public IEnumerator PlayMode_testleri_kosuyor()
        {
            int ilkKare = Time.frameCount;
            yield return null;
            Assert.That(Time.frameCount, Is.GreaterThan(ilkKare));
        }
    }
}
