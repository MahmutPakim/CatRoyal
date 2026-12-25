using System.Collections.Generic;

namespace CatRoyal.Cekirdek.Tasarim
{
    /// <summary>
    /// Uygulamayla gelen kurtarma sahneleri (GDD 10.2.3, 10.2.5). Sıra, kurtarma takvimindeki tema numarasıdır: 0 ana
    /// tema, sonrakiler dönüşümlü temalar. Bölüm dosyasındaki <c>tehlike.sahne</c> bu adlardan biridir.
    /// </summary>
    public static class KurtarmaSahneleri
    {
        /// <summary>Su basan zindan: su aşağıdan yükselir; kilitler açılınca kapı açılır ve su boşalır.</summary>
        public const string Zindan = "zindan";

        /// <summary>Yumak kazası: kurmalı süpürge soldan gelir; kırmızı yumaklar kralın sarıldığı ipi çözer.</summary>
        public const string Yumak = "yumak";

        /// <summary>Darphane presi: pres yukarıdan iner; kırılan kasaların tahtaları çarkları kilitler.</summary>
        public const string Darphane = "darphane";

        /// <summary>Bal tuzağı: arılar kovandan gelir; temizlenen bal hem kralı çözer hem kovana döner.</summary>
        public const string Bal = "bal";

        /// <summary>Obur pelikan: gaga sağdan uzanır; kırılan mama kavanozları pelikanı doyurur.</summary>
        public const string Pelikan = "pelikan";

        public static readonly IReadOnlyList<string> Adlar = new[] { Zindan, Yumak, Darphane, Bal, Pelikan };
    }
}
