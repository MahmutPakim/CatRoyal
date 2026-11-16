namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// İçeriksiz ekran (S1-16): prefab üreticinin, kendi sınıfı henüz yazılmamış ekran iskeletlerine koyduğu kök bileşen.
    /// Ekranı yazan, sınıfını yazınca bu bileşeni prefabdan kaldırıp kendisininkini ekler (ya da prefabı silip üreticiyi
    /// yeniden çalıştırır: üretici, adı prefabla aynı olan bir <see cref="UiEkrani"/> sınıfı varsa onu koyar).
    /// </summary>
    public sealed class YerTutucuEkrani : UiEkrani
    {
    }
}
