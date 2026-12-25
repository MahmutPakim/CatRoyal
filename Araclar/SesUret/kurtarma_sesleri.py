"""CatRoyal kurtarma bölümlerinin ses efektleri: hepsi koddan sentezlenir (dış kaynak yok).

Kullanım:  python3 kurtarma_sesleri.py                    -> bütün kurtarma sesleri
           python3 kurtarma_sesleri.py kral_imdat ordek   -> yalnız adı verilenler
           python3 kurtarma_sesleri.py --liste            -> adları ve türlerini yazar

Çıktı ses_uret.py ile aynı yere ve aynı biçimde gider: Unity/Assets/Resources/Sesler/<ad>.wav
(44.1 kHz, 16 bit, mono). Temel yardımcılar ses_uret.py'den alınır; buradakiler onlara üç şey ekler:

* harmonik():      harmonikleri tek tek toplayarak ses kurar; ağız biçimi (formant) zamanla kayabilir.
                   Kedi sesi, ördek, korna, vızıltı bununla yapılır.
* kayan_gurultu(): bandı zamanla kayan gürültü (su, buhar, rüzgâr, emiş).
* tinla()/evris(): metal ve ahşabın kendi tınlamaları; tek vuruş ya da darbe dizisiyle uyarılır.

İki tür ses vardır:
* Tek atımlık: ilk 5 ms içinde başlar, sönerek biter, tepesi 0.9'dur.
* DÖNGÜ (DONGULER kümesi): baştan sona çembersel kurulur; gürültü periyodiktir, sondan taşan olay başa sarar,
  frekanslar döngüye tam sığar. Sonuna sönüm UYGULANMAZ, yoksa dikiş duyulur. Tepesi 0.6'dır.

Her ses kendi adından türeyen tohumla üretilir: tek başına da toplu koşuda da bit bit aynı çıkar.
"""
import sys
import wave
import zlib

import numpy as np

sys.dont_write_bytecode = True  # ses_uret içe alınırken depoya __pycache__ bırakılmasın
import ses_uret
from ses_uret import SR, can, faz, kar, normalle, nota, t_, yaz, yuksek, yumusak_son

rng = np.random.default_rng(7)


# ------------------------------------------------------------------ yardımcılar

def tohumla(ad):
    """Sesin adından tohum: üretim sırası sonucu değiştirmez."""
    global rng
    rng = np.random.default_rng(zlib.crc32(ad.encode()))
    ses_uret.rng = rng


def egri(t, noktalar, yumusat=0.012):
    """(zaman, değer) noktalarından geçen, köşeleri yumuşatılmış eğri."""
    z, d = zip(*noktalar)
    y = np.interp(t, z, d)
    k = int(yumusat * SR) | 1
    if k < 3:
        return y
    pencere = np.hanning(k + 2)[1:-1]
    return np.convolve(np.pad(y, k // 2, mode="edge"), pencere / pencere.sum(), "valid")


def zarf(t, noktalar, atak=0.003):
    """Ses gücü eğrisi: hızlı ama tıksız başlar."""
    return egri(t, noktalar, 0.008) * np.clip(t / atak, 0, 1)


def ekle(x, ses, sn, guc=1.0, dongu=False):
    """Sesi x'in içine verilen saniyede ekler; döngüde taşan kısım başa sarar.

    Parçanın son 8 ms'si kapatılır: sönümü bitmeden kesilen katman ortada tık bırakmasın.
    """
    k = int(round(sn * SR))
    ses = yumusak_son(ses, min(0.008, len(ses) / SR / 4))
    if dongu:
        np.add.at(x, (k + np.arange(len(ses))) % len(x), ses * guc)
        return
    son = min(len(x), k + len(ses))
    if son > k:
        x[k:son] += ses[: son - k] * guc


def evris(x, tepki):
    """x'i bir tınlama tepkisinden geçirir (FFT ile evrişim), boyu x kadar kalır."""
    n = len(x) + len(tepki)
    return np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(tepki, n), n)[: len(x)]


def bant(n, alt, ust, dik=2.0):
    """alt-ust Hz arasında gürültü, birim güçte. Yapısı gereği periyodiktir: döngüde dikişsizdir."""
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1.0)
    h = 1 / np.sqrt((1 + (alt / f) ** (2 * dik)) * (1 + (f / ust) ** (2 * dik)))
    y = np.fft.irfft(h * (rng.normal(size=len(f)) + 1j * rng.normal(size=len(f))) * (f > 20), n)
    return y / np.std(y)


def salinim(n, hiz):
    """Yavaş, rastgele, periyodik salınım (ortalama 0, sapma 1); hiz = en hızlı kıpırtı, Hz."""
    f = np.fft.rfftfreq(n, 1 / SR)
    h = np.exp(-((f / hiz) ** 2)) * (f > 0)
    y = np.fft.irfft(h * (rng.normal(size=len(f)) + 1j * rng.normal(size=len(f))), n)
    return y / (np.std(y) or 1.0)


def kayan_gurultu(n, merkez, genislik=0.6, adim=245, taban=0.0):
    """Bandı zamanla kayan gürültü; merkez Hz, genişlik oktav (sabit ya da n uzunlukta dizi), birim güçte.

    Çembersel kısa süreli Fourier ile süzülür: n, adim'in katıysa (bütün döngü süreleri öyle) dikişsiz döner.
    taban, bandın dışında kalan gürültü payıdır.
    """
    boy = adim * 4
    m = int(np.ceil(n / adim))
    uzun = m * adim
    sira = (np.arange(m)[:, None] * adim + np.arange(boy)[None, :]) % uzun
    pencere = np.sqrt(np.hanning(boy + 1)[:-1])
    orta = np.minimum((np.arange(m) * adim + boy // 2) % uzun, n - 1)
    mer = np.broadcast_to(np.asarray(merkez, float), (n,))[orta][:, None]
    gen = np.broadcast_to(np.asarray(genislik, float), (n,))[orta][:, None]
    f = np.maximum(np.fft.rfftfreq(boy, 1 / SR), 10.0)[None, :]
    h = np.exp(-0.5 * (np.log2(f / mer) / gen) ** 2) + taban
    h /= np.sqrt(np.mean(h ** 2, axis=1, keepdims=True))
    kareler = np.fft.irfft(np.fft.rfft(rng.normal(size=uzun)[sira] * pencere, axis=1) * h, boy, axis=1) * pencere
    y = np.zeros(uzun)
    np.add.at(y, sira, kareler)
    return y[:n] / 2


def harmonik(f0, guc, adet=60, sacik=True):
    """Harmonikleri toplayarak ses kurar. f0: Hz dizisi; guc(f, k): k'ncı harmoniğin o frekanstaki gücü.

    sacik=True harmoniklerin fazını dağıtır (yumuşak, tok); False hepsini hizalar (vızıltılı, darbeli).
    """
    ana = faz(f0)
    y = np.zeros(len(f0))
    for k in range(1, adet + 1):
        f = f0 * k
        if f.min() > 15000:
            break
        a = guc(f, k) * np.clip((16000 - f) / 2000, 0, 1)
        y += a * np.cos(k * ana + (np.pi * k * k / 9 if sacik else 0.0) - np.pi / 2)
    return y


def formantlar(f, tepeler, keskin=1.0):
    """Ağız biçimi: (frekans, genişlik, güç) tepelerinin toplam kazancı; her biri zamanla değişen dizi olabilir.

    keskin büyüdükçe tepelerin arası boşalır, ünlüler birbirinden daha belirgin ayrılır.
    """
    return sum(g * (1 + ((f - m) / (0.5 * b)) ** 2) ** (-0.5 * keskin) for m, b, g in tepeler)


def tinla(sure, tonlar, atak=0.0006):
    """Vurulan cismin tınlaması: (frekans, güç, sönüm sn) kısmi tonlarının toplamı."""
    t = t_(sure)
    y = sum(g * np.sin(2 * np.pi * f * t) * np.exp(-t / s) for f, g, s in tonlar)
    return y * np.clip(t / atak, 0, 1) * np.clip((sure - t) / min(0.01, sure * 0.25), 0, 1)


def cinla(ad, sure, dusus, parlak=1.0):
    """ses_uret'teki çan, kuyruğu tıksız kapanacak biçimde söndürülmüş."""
    x = can(nota(ad), sure, dusus, parlak)
    return x * np.clip((sure - t_(sure)) / (sure * 0.6), 0, 1) ** 1.5


def metal(sure, f, sonum=0.12, parlak=1.0):
    """Metal parça: uyumsuz, parlak kısmi tonlar."""
    oranlar = [(1.0, 1.0, 1.0), (1.47, 0.7, 0.8), (2.09, 0.6, 0.7), (2.83, 0.45, 0.5), (3.71, 0.35, 0.4), (4.9, 0.2, 0.3)]
    return tinla(sure, [(f * o * rng.uniform(0.985, 1.015), g * parlak ** i, sonum * s)
                        for i, (o, g, s) in enumerate(oranlar) if f * o < 15000])


def tahta(sure, f, sonum=0.03):
    """Ahşap parça: tok, çabuk sönen tonlar."""
    return tinla(sure, [(f, 1.0, sonum), (f * 1.62, 0.6, sonum * 0.7), (f * 2.71, 0.4, sonum * 0.45), (f * 4.1, 0.2, sonum * 0.3)])


def citirti(sure, sonum, alt=2000, ust=12000):
    """Çok kısa temas gürültüsü (tık, çıt, şap)."""
    n = int(SR * sure)
    return bant(max(n, 2048), alt, ust)[:n] * np.exp(-t_(sure)[:n] / sonum) * 0.4


def kabarcik(f, sure=None, yuksel=0.6, sonum=None):
    """Su kabarcığı: perdesi yükselerek sönen tek ton ('blup')."""
    sonum = sonum or 9.0 / f
    sure = sure or min(0.25, sonum * 6)
    t = t_(sure)
    return np.sin(faz(f * (1 + yuksel * (1 - np.exp(-t / (sonum * 1.5)))))) * np.exp(-t / sonum) * np.clip(t / 0.0012, 0, 1)


def darbeler(n, hiz, titreme=0.1, guc_oynama=0.3):
    """Hızı zamanla değişen darbe dizisi (sürtünme takırtısı, dişli, zemberek); hiz Hz dizisi."""
    ilerleme = np.cumsum(np.broadcast_to(np.asarray(hiz, float), (n,))) / SR
    yerler = np.concatenate([[0], np.flatnonzero(np.diff(np.floor(ilerleme)) > 0)])
    araliklar = SR / np.broadcast_to(np.asarray(hiz, float), (n,))[yerler]
    yerler = np.clip(yerler + rng.normal(size=len(yerler)) * titreme * araliklar, 0, n - 1).astype(int)
    yerler[0] = 0
    y = np.zeros(n)
    np.add.at(y, yerler, 1 - guc_oynama * rng.uniform(size=len(yerler)))
    return y


def oda(x, guc=0.12, sure=0.18, kesim=4000):
    """Küçük taş oda yankısı: kısa, dağınık kuyruk."""
    n = int(SR * sure)
    kuyruk = bant(max(n, 4096), 250, kesim)[:n] * np.exp(-t_(sure)[:n] / (sure * 0.3))
    kuyruk[: int(0.004 * SR)] = 0
    kuyruk /= np.sqrt(np.sum(kuyruk ** 2))
    return x + evris(x, kuyruk) * guc * 3


def doldur(x, hedef, en_cok=5.0):
    """Duyulan gücü (en gür 50 ms'nin RMS'i, tepe 0.9 iken) hedefe çıkarır: tepeleri yumuşakça doyurur.

    Ses zaten yeterince doluysa dokunmaz; böylece keskin vuruşlar oyunun eski efektleri kadar gür duyulur.
    """
    x = normalle(x, 1.0)
    k = min(len(x), int(0.05 * SR))

    def gur(d):
        y = normalle(np.tanh(x * d), 0.9)
        return np.sqrt(np.convolve(y * y, np.ones(k) / k, "valid").max())

    if gur(0.05) >= hedef:
        return x
    az, cok = 0.05, en_cok
    for _ in range(18):
        orta = np.sqrt(az * cok)
        az, cok = (orta, cok) if gur(orta) < hedef else (az, orta)
    return np.tanh(x * cok)


def esitle(x, pencere, oran=1.0):
    """Döngünün gücünü baştan sona eşitler: çembersel RMS ölçer, tersini kazanç olarak uygular."""
    n = len(x)
    h = np.zeros(n)
    k = int(pencere * SR)
    ekle(h, np.hanning(k), -k / 2 / SR, dongu=True)
    guc = np.fft.irfft(np.fft.rfft(x * x) * np.fft.rfft(h / h.sum()), n)
    return x * (np.mean(guc) / np.maximum(guc, 1e-9)) ** (0.5 * oran)


def esitle_bantli(x, pencere, oran=0.8, sinirlar=(700, 1800, 4000)):
    """esitle'yi her frekans bandına ayrı uygular: döngüde bir kez kararan ya da parlayan an kalmaz."""
    n = len(x)
    lf = np.log2(np.maximum(np.fft.rfftfreq(n, 1 / SR), 1.0))
    gecisler = [np.clip((lf - np.log2(s)) / 0.5 + 0.5, 0, 1) for s in sinirlar]
    ustler = [np.ones(n // 2 + 1)] + gecisler
    altlar = gecisler + [np.zeros(n // 2 + 1)]
    izge = np.fft.rfft(x)
    return sum(esitle(np.fft.irfft(izge * (u - a), n), pencere, oran) for u, a in zip(ustler, altlar))


def tam(f, sure):
    """Frekansı döngüye tam sığacak en yakın değere çeker."""
    return round(f * sure) / sure


# ------------------------------------------------------------------ kral kedi

# Kedinin ağzı insanınkinden kısadır: formantlar insan sesinin yaklaşık 1.6 katı yüksektedir.
# Her ünlü: üç tepe (frekans, genişlik, güç).
AGIZ = {
    "m": [(480, 260, 1.0), (1900, 700, 0.05), (4200, 900, 0.015)],
    "r": [(700, 420, 1.0), (1750, 700, 0.42), (3900, 900, 0.08)],
    "i": [(720, 380, 0.80), (3050, 850, 1.25), (4700, 1000, 0.55)],
    "a": [(1450, 620, 1.0), (2450, 700, 0.80), (4900, 1100, 0.30)],
    "o": [(980, 480, 1.0), (1850, 600, 0.50), (4300, 1000, 0.12)],
    "u": [(760, 400, 1.0), (1420, 500, 0.40), (4000, 900, 0.05)],
}


def kedi(sure, perde, agiz, siddet, titresim=(6.5, 0.02, 0.25), hirilti=0.0, puruz=0.05, nefes=0.05, egim=0.55):
    """Kedi sesi: gırtlak harmonikleri + kayan ağız biçimi + nefes.

    perde: (sn, Hz) noktaları; agiz: (sn, AGIZ harfi) noktaları; siddet: (sn, güç) noktaları.
    titresim: (Hz, derinlik, başlama sn). hirilti: yuvarlanan 'mrrr'ın derinliği (sabit ya da dizi).
    """
    t = t_(sure)
    n = len(t)
    tit_hz, tit_der, tit_bas = titresim
    f0 = egri(t, perde, 0.03)
    f0 = f0 * (1 + tit_der * np.clip((t - tit_bas) / 0.12, 0, 1) * np.sin(2 * np.pi * tit_hz * (t - tit_bas)))
    f0 = f0 * (1 + 0.004 * salinim(n, 35))
    dalga = np.sin(2 * np.pi * 27 * t - 0.6)
    f0 = f0 * (1 + 0.05 * np.asarray(hirilti) * dalga)

    tepeler = [tuple(egri(t, [(z, AGIZ[h][i][j]) for z, h in agiz], 0.035) for j in range(3)) for i in range(3)]
    ses = harmonik(f0, lambda f, k: k ** -egim * formantlar(f, tepeler, 1.7), 40)
    # Pürüz: gırtlağın bir atlayıp bir vurması (f0/2) sesi canlı yapar, düz siren gibi durmaz.
    ses *= 1 + puruz * np.cos(faz(f0 / 2)) + puruz * 0.8 * salinim(n, 45)
    ses /= np.std(ses)
    soluk = kayan_gurultu(n, tepeler[1][0], 0.45, taban=0.05)
    guc = zarf(t, siddet) * (1 - np.asarray(hirilti) * 0.8 * (0.5 - 0.5 * dalga))
    return (ses + soluk * nefes) * guc


def kral_imdat():
    """Kral yardım istiyor: yalvaran 'miyaaav?'."""
    return doldur(kedi(0.72,
                       perde=[(0, 470), (0.07, 580), (0.21, 840), (0.33, 810), (0.52, 620), (0.72, 410)],
                       agiz=[(0, "m"), (0.055, "m"), (0.13, "i"), (0.26, "a"), (0.44, "a"), (0.62, "u"), (0.72, "u")],
                       siddet=[(0, 0.45), (0.06, 0.5), (0.13, 0.8), (0.28, 1.0), (0.45, 0.9), (0.60, 0.5), (0.70, 0.0)],
                       titresim=(7.0, 0.028, 0.26)), 0.33)


def kral_korku():
    """Kral irkildi: perdesi birden sıçrayan kısa 'myak!'."""
    return doldur(kedi(0.4,
                       perde=[(0, 560), (0.035, 640), (0.085, 1080), (0.17, 1020), (0.30, 860), (0.4, 640)],
                       agiz=[(0, "m"), (0.02, "i"), (0.08, "a"), (0.22, "a"), (0.36, "i"), (0.4, "i")],
                       siddet=[(0, 0.6), (0.05, 0.9), (0.10, 1.0), (0.22, 0.75), (0.32, 0.4), (0.39, 0.0)],
                       titresim=(17.0, 0.035, 0.09), puruz=0.12, nefes=0.07, egim=0.75), 0.34)


def kral_mutlu():
    """Kral mutlu: yuvarlanan 'mrrr' ve yükselen 'miu!'."""
    t = t_(0.66)
    return doldur(kedi(0.66,
                       perde=[(0, 400), (0.12, 450), (0.27, 520), (0.34, 620), (0.46, 860), (0.57, 1010), (0.66, 960)],
                       agiz=[(0, "m"), (0.05, "r"), (0.25, "r"), (0.30, "m"), (0.40, "i"), (0.50, "i"), (0.62, "u"), (0.66, "u")],
                       siddet=[(0, 1.2), (0.05, 1.6), (0.23, 1.6), (0.30, 0.75), (0.40, 1.0), (0.52, 0.95), (0.65, 0.0)],
                       titresim=(7.0, 0.008, 0.45), hirilti=egri(t, [(0, 0.95), (0.23, 0.9), (0.31, 0.0)], 0.03)), 0.32)


def kral_uzgun():
    """Kral üzgün: aşağı süzülen 'miyuu'."""
    return doldur(kedi(0.82,
                       perde=[(0, 560), (0.10, 690), (0.20, 680), (0.45, 520), (0.65, 425), (0.82, 365)],
                       agiz=[(0, "m"), (0.05, "m"), (0.14, "i"), (0.24, "i"), (0.34, "o"), (0.50, "u"), (0.82, "u")],
                       siddet=[(0, 0.4), (0.06, 0.5), (0.16, 0.95), (0.30, 1.0), (0.50, 0.75), (0.68, 0.4), (0.81, 0.0)],
                       titresim=(5.5, 0.024, 0.30), nefes=0.07, egim=0.75), 0.30)


# ------------------------------------------------------------------ ortak

def _pirinc(notalar, sure, sis=0.05):
    """Pirinç üflemeli vuruş: gürleştikçe parlayan, hafif aşağıdan giren akor."""
    t = t_(sure)
    guc = zarf(t, [(0, 0.5), (0.02, 1.0), (0.07, 0.72), (sure - 0.07, 0.6), (sure, 0.0)], 0.004)
    parlak = 1.25 - 0.55 * guc
    y = np.zeros(len(t))
    for i, ad in enumerate(notalar):
        f0 = nota(ad) * (1 + 0.003 * (i - 1)) * (1 - sis * np.exp(-t / 0.018))
        f0 = f0 * (1 + 0.006 * np.clip((t - 0.12) / 0.1, 0, 1) * np.sin(2 * np.pi * 6 * t))
        y += harmonik(f0, lambda f, k: k ** -parlak * (0.5 + formantlar(f, [(1250, 1100, 1.0), (2600, 1500, 0.5)])), 24)
    return y * guc


def kurtarma_basla():
    """Kurtarma başladı: iki yükselen pirinç vuruşu ('ta-daa!') ve zil pırıltısı."""
    x = np.zeros(int(SR * 0.95))
    ekle(x, _pirinc(["A4", "D5"], 0.15), 0, 0.85)
    ekle(x, _pirinc(["D5", "F#5", "A5"], 0.33), 0.165, 0.75)
    vurgu = np.sin(faz(190 * np.exp(-t_(0.14) / 0.05) + 110)) * np.exp(-t_(0.14) / 0.045)
    for z in (0, 0.165):
        ekle(x, vurgu, z, 1.2)
        ekle(x, citirti(0.05, 0.010, 2500, 9000), z, 1.2)
    tz = t_(0.76)
    simbal = metal(0.76, 3300, 0.30) * 0.26 + bant(len(tz), 5000, 13000) * np.exp(-tz / 0.22) * 0.34
    ekle(x, simbal * np.clip((0.76 - tz) / 0.4, 0, 1), 0.175)
    for ad, z, g in (("D7", 0.30, 0.95), ("F#7", 0.36, 0.75), ("A7", 0.42, 0.75)):
        ekle(x, cinla(ad, 0.95 - z, 0.45, 0.7), z, g)
    return doldur(x, 0.30)


def kalp():
    """Yumuşak kalp atışı: 'lup-dup'."""
    def vurus(f, sonum):
        t = t_(0.2)
        govde = np.sin(faz(f * (1 + 0.35 * np.exp(-t / 0.02)))) * np.exp(-t / sonum) * 0.62
        # Telefon hoparlörü 60 Hz'i veremez: duyulan tok vuruşu 230 ve 450 Hz katmanları taşır.
        # Hiçbiri 1 kHz'e çıkmaz ve hepsi 5 ms'de açılır: ses gürleşir ama yumuşak kalır.
        tok = np.sin(faz(f * 3.1 + 45 * np.exp(-t / 0.02))) * np.exp(-t / 0.034)
        deri = np.sin(faz(f * 6.2 + 110 * np.exp(-t / 0.015))) * np.exp(-t / 0.028) * 1.05
        kapak = np.sin(faz(f * 9.3 + 160 * np.exp(-t / 0.012))) * np.exp(-t / 0.016) * 0.45
        return (govde + tok + deri + kapak) * np.clip(t / 0.005, 0, 1)
    x = np.zeros(int(SR * 0.4))
    ekle(x, vurus(62, 0.055), 0)
    ekle(x, vurus(74, 0.045), 0.155, 0.78)
    return doldur(x, 0.34)


# ------------------------------------------------------------------ zindan

def su_akisi():
    """DÖNGÜ: havuza dökülen su; sürekli şırıltı ve küçük kabarcıklar."""
    sure = 2.5
    n = int(SR * sure)
    x = kayan_gurultu(n, 1500 * 2 ** (0.22 * salinim(n, 5)), 1.05) * (1 + 0.16 * salinim(n, 9))
    x += bant(n, 220, 520) * 0.55 * (1 + 0.2 * salinim(n, 6))
    x += bant(n, 3500, 9000) * 0.28 * (1 + 0.12 * salinim(n, 12))
    # Kabarcıklar döngüye eşit serpilir: her dilime bir tane düşer, hiçbir an ötekinden kalabalık olmaz.
    adet = 300
    for i in range(adet):
        f = np.exp(rng.uniform(np.log(420), np.log(2300)))
        ekle(x, kabarcik(f, yuksel=rng.uniform(0.2, 0.9)), (i + rng.uniform()) * sure / adet,
             rng.uniform(0.75, 1.25) * (600 / f) ** 0.1, dongu=True)
    return esitle(esitle_bantli(x, 0.20, 0.9), 0.16, 0.9)


def kilit_acildi():
    """Asma kilit açıldı: dişli tıkırtısı, parlak şangırtı, minik pırıltı."""
    x = np.zeros(int(SR * 0.52))
    for z, f, g in ((0, 2100, 0.75), (0.042, 2350, 0.8), (0.080, 2600, 0.85)):
        ekle(x, kar(metal(0.05, f, 0.010), citirti(0.03, 0.003) * 1.2), z, g)
    ekle(x, kar(metal(0.32, 1180, 0.085), tahta(0.12, 420, 0.03) * 1.1, citirti(0.06, 0.006) * 1.6), 0.130, 1.0)
    ekle(x, metal(0.25, 1720, 0.055), 0.175, 0.45)
    ekle(x, cinla("E7", 0.29, 0.26, 0.6), 0.220, 0.46)
    ekle(x, cinla("B7", 0.25, 0.28, 0.5), 0.265, 0.40)
    return doldur(x, 0.27)


def zincir():
    """Zincir şakırdayarak iniyor: baklalar art arda çarpar, sonda yığılır."""
    x = np.zeros(int(SR * 0.72))
    # Zincirin beş baklası vardır, hep aynı beş tını döner; çarpma araları ve güçleri düzensizdir.
    baklalar = (1480, 1810, 2090, 2480, 2930)
    z = 0.0
    onceki = -1
    while z < 0.47:
        i = (onceki + rng.integers(1, 5)) % 5
        onceki = i
        f = baklalar[i] * (1 - 0.35 * z)
        bakla = kar(metal(0.14, f, rng.uniform(0.016, 0.040)), citirti(0.02, 0.003) * 0.8, tahta(0.05, f * 0.34, 0.012) * 0.6)
        ekle(x, bakla, z, 0.30 + 0.85 * rng.uniform() ** 1.6 + (0.4 if z == 0 else 0))
        z += np.clip(0.023 * rng.gamma(2.5, 0.4), 0.008, 0.045)
    for z, f, g in ((0.495, 1180, 1.35), (0.518, 1660, 0.75), (0.549, 1390, 0.85), (0.572, 1980, 0.40), (0.618, 1520, 0.40), (0.655, 1810, 0.16)):
        ekle(x, kar(metal(0.16, f, 0.045), tahta(0.08, f * 0.3, 0.02), citirti(0.03, 0.005)), z, g)
    x += kayan_gurultu(len(x), 3600, 0.6) * egri(t_(0.72), [(0, 0.05), (0.45, 0.09), (0.6, 0.0)])
    return doldur(x, 0.25)


def kapi_acildi():
    """Ağır ahşap kapı gıcırdayarak açılır ve küt diye dayanır."""
    sure = 1.15
    t = t_(sure)
    n = len(t)
    x = np.zeros(n)
    # Gıcırtı: menteşe takılıp bırakır; takılma hızı perde gibi duyulur, ahşap gövde onu renklendirir.
    hiz = egri(t, [(0, 38), (0.12, 70), (0.24, 150), (0.36, 265), (0.48, 170), (0.62, 330), (0.76, 190)], 0.05) * (1 + 0.035 * salinim(n, 12))
    govde = tinla(0.09, [(430, 0.8, 0.0045), (760, 1.0, 0.0038), (1240, 0.9, 0.0030), (1950, 0.75, 0.0022), (3000, 0.5, 0.0015)], 0.0002)
    gicirti = evris(darbeler(n, hiz, 0.022, 0.35), govde)
    x += gicirti * egri(t, [(0, 0.35), (0.10, 0.6), (0.34, 1.0), (0.48, 0.45), (0.62, 0.9), (0.76, 0.0)], 0.03) * 1.05
    ekle(x, kar(tahta(0.12, 520, 0.022), metal(0.10, 1500, 0.02) * 0.5, citirti(0.03, 0.004)), 0, 0.7)
    # Dayanma: kalın tahtanın küt sesi ve ardından küçük bir sekme.
    tk = t_(0.32)
    kut = np.sin(faz(85 + 90 * np.exp(-tk / 0.03))) * np.exp(-tk / 0.08) * 1.3
    kut += tahta(0.32, 330, 0.050) * 1.25 + tahta(0.32, 540, 0.035) * 0.95 + bant(len(tk), 250, 1600) * np.exp(-tk / 0.030) * 0.50
    kut = np.tanh(kut * 1.2)
    ekle(x, kut, 0.80, 1.45)
    ekle(x, kut, 0.935, 0.36)
    return doldur(oda(x, 0.10, 0.22), 0.37)


def su_bosalma():
    """Su boşalıyor: akıntı daralır, gider 'glu-glu' yutar, sonda hüpürtü."""
    sure = 1.65
    t = t_(sure)
    n = len(t)
    akinti = kayan_gurultu(n, egri(t, [(0, 1700), (0.7, 1000), (1.15, 750), (1.5, 1900)], 0.08), 0.75)
    glu = 0.5 + 0.5 * np.sin(faz(egri(t, [(0, 7), (0.9, 9), (1.4, 15)])) - 0.5)
    x = akinti * egri(t, [(0, 0.55), (0.12, 0.6), (0.8, 0.38), (1.2, 0.35), (1.45, 0.42), (1.62, 0.0)], 0.04) * (0.45 + 0.75 * glu)
    # Girdap: suyun dibinde dönen boğuk tını.
    girdap = kayan_gurultu(n, egri(t, [(0, 420), (0.6, 380), (1.1, 520), (1.45, 1150)], 0.08), 0.10)
    x += girdap * egri(t, [(0, 0.35), (0.5, 0.5), (1.2, 0.8), (1.48, 0.7), (1.62, 0.0)], 0.04) * (0.3 + glu)
    # Kabarcıklar: her 'glu'da üç beş tane birden, sona doğru kalın ve seyrek.
    z = 0.01
    while z < 1.42:
        for _ in range(rng.integers(2, 5)):
            f = np.exp(rng.uniform(np.log(320), np.log(900))) * (1 - 0.15 * z)
            ekle(x, kabarcik(f, yuksel=rng.uniform(0.5, 1.2), sonum=rng.uniform(0.018, 0.034)), z + rng.uniform(0, 0.05), rng.uniform(0.6, 1.3))
        z += 0.105 * rng.uniform(0.75, 1.2)
    ekle(x, kabarcik(430, 0.14, 1.6, 0.035), 1.49, 1.3)
    return doldur(x, 0.29)


def su_dalgasi():
    """Büyük dalga: kabaran uğultu, 'faşş' diye çarpma, dökülen köpük ve damlalar."""
    sure = 1.05
    vurma = 0.215
    t = t_(sure)
    n = len(t)
    x = kayan_gurultu(n, egri(t, [(0, 480), (0.10, 750), (vurma, 1900), (0.45, 1400), (1.05, 750)], 0.04), 0.80)
    x *= zarf(t, [(0, 0.40), (0.08, 0.38), (vurma, 0.95), (0.32, 0.55), (0.62, 0.22), (1.02, 0.0)])
    kabarma = egri(t, [(0, 120), (vurma, 260), (0.6, 110)])
    x += (np.sin(faz(kabarma)) + 0.6 * np.sin(faz(2 * kabarma))) * egri(t, [(0, 0.25), (0.2, 0.75), (0.5, 0.0)])
    # Çarpma: su duvarı birden dağılır; ardından köpük inceden hışırdar.
    tc = t_(sure - vurma)
    m = len(tc)
    carpma = bant(m, 650, 3800) * np.exp(-tc / 0.085) * 1.5 + bant(m, 2500, 8500) * np.exp(-tc / 0.20) * 0.42
    ekle(x, carpma * np.clip(tc / 0.007, 0, 1), vurma)
    for z in np.sort(0.34 + 0.62 * rng.beta(1.2, 1.7, 30)):
        f = np.exp(rng.uniform(np.log(560), np.log(2100)))
        ekle(x, kabarcik(f, yuksel=rng.uniform(0.4, 1.1)), z, rng.uniform(0.6, 1.5) * (1.35 - z))
    return doldur(x, 0.34)


def su_damla():
    """Tek damla: minik şap ve yükselen 'blip'."""
    x = np.zeros(int(SR * 0.27))
    t = t_(0.2)
    f = 620 + 900 * (1 - np.exp(-np.maximum(t - 0.012, 0) / 0.035))
    ekle(x, np.sin(faz(f)) * np.exp(-t / 0.045) * np.clip(t / 0.002, 0, 1), 0.004)
    ekle(x, np.sin(faz(f * 2)) * np.exp(-t / 0.022) * np.clip(t / 0.002, 0, 1), 0.004, 0.18)
    ekle(x, citirti(0.03, 0.004, 1500, 7000), 0, 0.5)
    ekle(x, kabarcik(1500, 0.09, 0.6, 0.016), 0.105, 0.14)
    return x


def ordek():
    """Lastik ördek: sıkınca 'viik', bırakınca genizden 'vak!'."""
    x = np.zeros(int(SR * 0.37))

    def otme(sure, perde, guc, agiz, egim):
        t = t_(sure)
        f0 = egri(t, perde, 0.012) * (1 + 0.012 * np.sin(2 * np.pi * 31 * t))
        dil = harmonik(f0, lambda f, k: k ** -egim * formantlar(f, agiz, 1.3), 24, sacik=False)
        hava = kayan_gurultu(len(t), 2600, 0.5, 105) * 0.10
        return (dil / np.std(dil) + hava) * zarf(t, guc)

    ekle(x, otme(0.175, [(0, 560), (0.035, 800), (0.080, 1040), (0.125, 960), (0.175, 640)],
                 [(0, 0.6), (0.03, 0.85), (0.08, 0.9), (0.13, 0.75), (0.17, 0.0)],
                 [(1150, 450, 1.0), (2400, 600, 0.45), (4400, 1200, 0.12)], 0.5), 0)
    ekle(x, otme(0.180, [(0, 430), (0.03, 520), (0.08, 470), (0.18, 340)],
                 [(0, 0.6), (0.02, 1.0), (0.09, 0.85), (0.175, 0.0)],
                 [(1080, 380, 1.0), (2150, 480, 0.60), (3700, 900, 0.18)], 0.2), 0.185)
    return doldur(x, 0.31)


# ------------------------------------------------------------------ yumak

def supurge_motor():
    """DÖNGÜ: kurmalı oyuncak süpürge; yumuşak vınlama, saat gibi tıkırtı."""
    sure = 2.0
    n = int(SR * sure)
    t = t_(sure)
    # Vınlama tatlı bir beşli aralıktır (la-mi). Dalgalanma hızları çifttir: döngü içinde en az iki kez
    # yinelenir, böylece kulak 2 saniyede bir gelen bir 'baş' bulamaz.
    x = np.zeros(n)
    for ad, g, dalga, evre in (("A3", 1.0, 4, 0.0), ("E4", 0.50, 6, 0.9), ("A4", 0.42, 4, 2.2), ("E5", 0.16, 6, 4.0)):
        f0 = tam(nota(ad), sure) * (1 + 0.006 * np.sin(2 * np.pi * dalga / sure * t + evre))
        x += g * harmonik(f0, lambda fr, k: k ** -1.05 * (1 + formantlar(fr, [(950, 800, 2.4)])) * (1.0 if k % 2 else 0.6), 16)
    x /= np.std(x)
    x *= 1 + 0.12 * np.sin(2 * np.pi * 12 * t)
    x += kayan_gurultu(n, 1600, 0.55) * 0.28
    x = esitle_bantli(x, 0.25, 0.9)
    # Zemberek: saniyede 8 tık, 'tik-tak' diye iki perdede; hepsi eşit güçte, hiçbiri döngüyü ele vermez.
    tiktak = [kar(tahta(0.05, f, 0.007), citirti(0.02, 0.002, 2500, 7000) * 0.35) for f in (1900, 1500)]
    for i in range(16):
        ekle(x, tiktak[i % 2], i / 8, 1.5, dongu=True)
    return np.tanh(x * 0.18)


def supurge_carpma():
    """Süpürge çarptı: 'boynk', yaylı tatlı tokuşma."""
    t = t_(0.37)
    yay = 1 + 0.23 * np.exp(-t / 0.13) * np.sin(2 * np.pi * 21 * t)
    f0 = (250 + 210 * (1 - np.exp(-t / 0.035))) * yay
    agiz = 1500 + 900 * np.exp(-t / 0.15) * np.sin(2 * np.pi * 21 * t + 0.6)
    x = harmonik(f0, lambda f, k: k ** -1.1 * (0.6 + formantlar(f, [(agiz, 600, 1.1)])), 16) * np.exp(-t / 0.115)
    x *= np.clip(t / 0.003, 0, 1)
    ekle(x, kar(tahta(0.1, 330, 0.022), citirti(0.03, 0.004, 1200, 6000) * 0.8), 0, 1.2)
    return doldur(x, 0.36)


def ip_cozulme():
    """İp hızla çözülüyor: hızlanan pırpır ve yukarı kaçan 'zzip'."""
    sure = 0.52
    t = t_(sure)
    n = len(t)
    hiz = 45 + 190 * (t / sure) ** 1.6
    pirpir = evris(darbeler(n, hiz, 0.05, 0.3), tinla(0.03, [(1500, 1.0, 0.004), (2600, 0.8, 0.003), (4300, 0.5, 0.002)], 0.0001))
    x = pirpir / np.std(pirpir) * zarf(t, [(0, 0.8), (0.25, 0.75), (0.43, 0.5), (0.5, 0.0)])
    kayis = kayan_gurultu(n, 1300 * 2 ** (2.1 * (t / sure) ** 1.3), 0.32, 105)
    x += kayis * zarf(t, [(0, 0.35), (0.2, 0.6), (0.42, 1.0), (0.47, 0.6), (0.51, 0.0)])
    x += np.sin(faz(420 * 2 ** (2.2 * (t / sure) ** 1.4))) * zarf(t, [(0, 0.2), (0.3, 0.5), (0.44, 0.7), (0.5, 0.0)])
    return doldur(x, 0.30)


def supurge_yakala():
    """Süpürge yumağı yuttu: yükselen emiş, sonra 'şlup!'."""
    sure = 0.92
    t = t_(sure)
    n = len(t)
    yol = np.clip(t / 0.56, 0, 1)
    perde = 300 * 2 ** (1.9 * yol ** 1.8)
    emis = kayan_gurultu(n, perde * 2.6, 0.28) * 0.75 + bant(n, 1200, 7000) * 0.16
    emis += harmonik(perde * (1 + 0.012 * np.sin(2 * np.pi * 24 * t)), lambda f, k: k ** -1.3, 8) * 0.55
    x = emis * zarf(t, [(0, 0.35), (0.15, 0.45), (0.45, 0.95), (0.55, 1.0), (0.585, 0.0)])
    # Yutma: ıslak bir çekiş, boğazdan geçen 'lup' ve tok bir kapanış.
    ts = t_(0.09)
    sl = kayan_gurultu(len(ts), 4200 * 2 ** (-2.2 * ts / 0.09), 0.4, 105) * np.sin(np.pi * np.clip(ts / 0.09, 0, 1)) ** 0.7
    ekle(x, sl, 0.585, 0.95)
    tl = t_(0.2)
    lup = np.sin(faz(230 + 620 * (1 - np.exp(-tl / 0.045)))) * np.exp(-tl / 0.055) * np.clip(tl / 0.003, 0, 1)
    lup += np.sin(faz(2 * (230 + 620 * (1 - np.exp(-tl / 0.045))))) * np.exp(-tl / 0.03) * np.clip(tl / 0.003, 0, 1) * 0.3
    ekle(x, lup, 0.645, 1.7)
    ekle(x, tahta(0.1, 360, 0.025), 0.80, 0.55)
    return doldur(x, 0.32)


def zip_sesi():
    """Çizgi film sıçrayışı: 'huup!'."""
    t = t_(0.32)
    yol = t / 0.32
    f0 = 280 * 2 ** (2.4 * yol ** 1.2)
    x = harmonik(f0, lambda f, k: k ** -1.5 * (0.7 + formantlar(f, [(900, 700, 0.8)])), 10)
    x = x / np.std(x) * zarf(t, [(0, 0.7), (0.05, 0.95), (0.18, 1.0), (0.26, 0.5), (0.31, 0.0)])
    x += kayan_gurultu(len(t), f0 * 2.2, 0.4, 105) * 0.13 * np.sin(np.pi * t / 0.32)
    return doldur(x, 0.33)


def korna():
    """Oyuncak korna: iki sesli neşeli 'bi-biip'."""
    x = np.zeros(int(SR * 0.52))

    def ot(kok, sure):
        t = t_(sure)
        y = np.zeros(len(t))
        for ad, g in zip(kok, (1.0, 0.75)):
            f0 = nota(ad) * (1 - 0.06 * np.exp(-t / 0.012)) * (1 - 0.05 * np.clip((t - sure + 0.05) / 0.05, 0, 1))
            y += g * harmonik(f0, lambda f, k: k ** -0.6 * (1.0 if k % 2 else 0.45) * formantlar(f, [(1150, 600, 1.0), (2500, 900, 0.55)]), 20)
        return y / np.std(y) * zarf(t, [(0, 0.8), (0.015, 1.0), (sure - 0.045, 0.85), (sure - 0.004, 0.0)])

    ekle(x, ot(("A4", "C#5"), 0.145), 0)
    ekle(x, ot(("D5", "F#5"), 0.33), 0.175)
    return doldur(x, 0.33)


# ------------------------------------------------------------------ darphane

def makine_dongu():
    """DÖNGÜ: darphane makinesi; dakikada 120 vuruş, yumuşak dişli tıngırtısı ve buhar."""
    sure = 2.0
    n = int(SR * sure)
    t = t_(sure)
    x = np.zeros(n)
    # Yarım saniyelik kalıp dört kez aynen döner: tok vuruş, dişli tıkırı, buhar pufu.
    tok = kar(metal(0.30, 520, 0.075, 0.75) * 0.8, tahta(0.15, 210, 0.05) * 1.3, citirti(0.03, 0.004, 1500, 6000) * 0.5)
    ince = kar(metal(0.20, 840, 0.045, 0.75) * 0.6, citirti(0.02, 0.003, 2000, 7000) * 0.4)
    dis = metal(0.08, 1500, 0.014, 0.8) * 0.5
    tb = t_(0.26)
    puf = kayan_gurultu(len(tb), 3400 * np.exp(-tb / 0.35), 0.6, 105) * np.clip(tb / 0.012, 0, 1) * np.exp(-tb / 0.07)
    for i in range(4):
        z = i * 0.5
        ekle(x, tok, z, 1.35, dongu=True)
        ekle(x, ince, z + 0.25, 0.9, dongu=True)
        for k in (0.125, 0.1875, 0.375, 0.4375):
            ekle(x, dis, z + k, 0.95, dongu=True)
        ekle(x, puf, z + 0.25, 0.30, dongu=True)
    donus = harmonik(tam(110, sure) * (1 + 0.01 * np.sin(2 * np.pi * 2 * t)), lambda f, k: k ** -0.9 * formantlar(f, [(450, 500, 1.0)]), 12)
    x += donus / np.std(donus) * 0.12 + bant(n, 300, 1500) * 0.06
    return np.tanh(esitle(x, 0.5, 1.0) * 0.35)


def pres_tepme():
    """Pres geri tepti: buhar pufu, metal şangırtı, yukarı sıçrama."""
    sure = 0.52
    t = t_(sure)
    x = kayan_gurultu(len(t), 5200 * np.exp(-t / 0.28) + 900, 0.7, 105) * np.exp(-t / 0.14) * np.clip(t / 0.003, 0, 1) * 0.70
    ekle(x, kar(metal(0.4, 760, 0.095), tahta(0.15, 290, 0.04) * 1.2, citirti(0.04, 0.005) * 1.4), 0, 1.0)
    ts = t_(0.3)
    ziplama = harmonik(170 * 2 ** (1.5 * (1 - np.exp(-ts / 0.08))), lambda f, k: k ** -1.4, 6) * np.exp(-ts / 0.09) * np.clip(ts / 0.004, 0, 1)
    ekle(x, ziplama, 0.02, 0.9)
    ekle(x, metal(0.2, 1050, 0.05), 0.225, 0.35)
    return doldur(x, 0.31)


def tahta_sikisma():
    """Tahta dişlilere sıkıştı: çatırt ve tok 'tonk'."""
    x = np.zeros(int(SR * 0.37))
    for z, g in ((0, 1.0), (0.011, 0.6), (0.019, 0.8), (0.034, 0.5)):
        ekle(x, kar(tahta(0.06, rng.uniform(1250, 1900), 0.008), citirti(0.04, 0.005, 1500, 9000) * 2.0), z, g * 1.9)
    ekle(x, kar(tahta(0.25, 265, 0.055) * 1.3, tahta(0.2, 430, 0.035), metal(0.2, 900, 0.03) * 0.35), 0.055, 1.35)
    t = t_(0.2)
    gicir = evris(darbeler(len(t), 120 - 300 * t, 0.06), tinla(0.04, [(720, 1.0, 0.008), (1300, 0.7, 0.006), (2200, 0.4, 0.004)], 0.0002))
    ekle(x, gicir * np.exp(-t / 0.07), 0.12, 0.40)
    return doldur(x, 0.34)


def cark_durdu():
    """Çark gıcırdayarak duruyor: dişler seyrekleşir, perde düşer, son bir 'klank'."""
    sure = 0.75
    t = t_(sure)
    n = len(t)
    hiz = egri(t, [(0, 46), (0.2, 34), (0.45, 15), (0.62, 5), (0.75, 1)], 0.03)
    x = np.zeros(n)
    yerler = np.flatnonzero(darbeler(n, hiz, 0.02, 0.0))
    for y in yerler:
        z = y / SR
        if z > 0.6:
            break
        f = 980 * 2 ** (-0.9 * z / 0.6)
        ekle(x, kar(metal(0.12, f, 0.022), tahta(0.06, f * 0.45, 0.014) * 0.8, citirti(0.015, 0.003) * 0.6), z, 0.75 + 0.25 * z)
    # Sürtünme: dişlerin arasındaki pürüzlü ses, hızla birlikte alçalır.
    f0 = 330 * 2 ** (-1.7 * np.clip(t / 0.6, 0, 1) ** 1.2) * (1 + 0.02 * salinim(n, 30))
    surtme = harmonik(f0, lambda f, k: k ** -0.4 * formantlar(f, [(900, 700, 1.0), (2100, 900, 0.6)], 1.3), 110, sacik=False)
    surtme = surtme / np.std(surtme) * (1 + 0.35 * salinim(n, 60))
    x += surtme * egri(t, [(0, 0.34), (0.3, 0.36), (0.55, 0.2), (0.62, 0.0)])
    ekle(x, kar(metal(0.15, 560, 0.05), tahta(0.12, 240, 0.04) * 1.1, citirti(0.03, 0.004)), 0.61, 1.0)
    return doldur(x, 0.28)


def pres_vurus():
    """Pres para basıyor: derin 'gümm', metal çınlama."""
    sure = 0.85
    t = t_(sure)
    x = np.sin(faz(58 + 110 * np.exp(-t / 0.035))) * np.exp(-t / 0.13) * 0.95
    # Telefonda da vursun diye göğüs sesi: 250-900 Hz arası kısa ve sert.
    x += np.sin(faz(250 + 300 * np.exp(-t / 0.025))) * np.exp(-t / 0.080) * 1.05
    x += np.sin(faz(430 + 420 * np.exp(-t / 0.020))) * np.exp(-t / 0.050) * 0.75
    x += bant(len(t), 300, 1900) * np.exp(-t / 0.045) * 0.60
    x *= np.clip(t / 0.0015, 0, 1)
    ekle(x, citirti(0.08, 0.008, 1500, 8000), 0, 2.0)
    x = np.tanh(x * 1.5)
    cin = tinla(0.84, [(523, 0.8, 0.20), (1178, 1.0, 0.24), (1967, 0.65, 0.19), (2893, 0.38, 0.14), (4150, 0.22, 0.10), (5600, 0.12, 0.07)])
    ekle(x, cin, 0.004, 0.46)
    return doldur(oda(x, 0.06, 0.25), 0.42)


def _sikke(f, sonum=0.07):
    """Tek sikke: ince, parlak 'ting'."""
    return tinla(min(0.45, sonum * 5), [(f, 1.0, sonum), (f * 1.005, 0.5, sonum), (f * 1.58, 0.55, sonum * 0.6), (f * 2.24, 0.35, sonum * 0.4),
                                        (min(f * 2.92, 14500), 0.18, sonum * 0.25)], 0.0004)


def sikke_sacilma():
    """Sikke fıskiyesi: önce bir avuç birden, sonra seken tek tük pırıltılar."""
    sure = 1.35
    x = np.zeros(int(SR * sure))
    # Perdeler oyunun 'para' sesiyle aynı bölgeden, beş sesli diziden seçilir: rastgele ama hep tatlı duyulur.
    dizi = [nota(a) for a in ("F#6", "A6", "B6", "D7", "E7", "F#7", "A7", "B7")]
    agirlik = np.array([1.0, 1.6, 1.8, 1.8, 1.5, 1.0, 0.7, 0.4])
    zamanlar = np.concatenate([[0.0, 0.014], np.sort(1.16 * rng.beta(1.0, 1.5, 48))])
    for i, z in enumerate(zamanlar):
        f = rng.choice(dizi, p=agirlik / agirlik.sum()) * rng.uniform(0.99, 1.01)
        # Çoğu sikke arkada şıkırdar, birkaçı öne çıkar: ses hışırtıya değil, tek tek sikkelere benzer.
        g = 0.85 if i == 0 else (0.22 + 0.9 * rng.uniform() ** 2.2) * (1.0 - 0.45 * z)
        s = rng.uniform(0.040, 0.095)
        ekle(x, _sikke(f, s), z, g)
        ekle(x, citirti(0.012, 0.0015, 3500, 10000), z, g * 0.45)
        if g > 0.5:
            ekle(x, _sikke(f * 1.01, s * 0.7), z + rng.uniform(0.05, 0.10), g * 0.4)
    t = t_(sure)
    x += kayan_gurultu(len(t), 3800, 0.5) * zarf(t, [(0, 0.16), (0.12, 0.12), (0.6, 0.04), (1.0, 0.0)])
    ekle(x, kar(tahta(0.12, 620, 0.02), citirti(0.05, 0.008)), 0, 0.8)
    return doldur(x, 0.24)


def sikke_donme():
    """Sikke masada dönüp yatıyor: yalpası gittikçe hızlanır, vızıltıya döner, birden susar."""
    sure = 1.25
    t = t_(sure)
    n = len(t)
    son = 1.08
    yol = np.clip(t / son, 0, 1)
    # Yalpalama: masaya değen kenar gittikçe sık vurur (Euler diski); 7 vuruş/sn'den 90'ın üstüne çıkar.
    hiz = 7.0 / np.maximum(1 - yol, 0.03) ** 0.75
    vuruslar = darbeler(n, hiz, 0.0, 0.10) * (t < son)
    guc = vuruslar * egri(t, [(0, 1.0), (0.5, 0.80), (0.8, 0.62), (0.95, 0.48), (1.08, 0.34)], 0.01)
    # Sikke yattıkça tınısı incelir: kalın tınıdan ince tınıya geçiş.
    incelme = yol ** 2.5
    kalin = kar(_sikke(1980, 0.042), _sikke(2360, 0.028) * 0.45)
    ince = kar(_sikke(2350, 0.030), _sikke(2800, 0.020) * 0.45)
    x = evris(guc * (1 - incelme), kalin) * 0.8 + evris(guc * incelme, ince) * 0.8 + evris(guc, tahta(0.05, 740, 0.011)) * 0.95
    ovalama = kayan_gurultu(n, 1700 * 2 ** (0.8 * yol ** 2), 0.35) * (0.5 + 0.5 * np.cos(faz(hiz)))
    x += ovalama * egri(t, [(0, 0.05), (0.6, 0.12), (1.03, 0.22), (1.08, 0.0)], 0.01)
    x *= np.where(t < son, 1.0, np.exp(-(t - son) / 0.012))
    ekle(x, kar(_sikke(1760, 0.022), tahta(0.08, 600, 0.018) * 1.3, citirti(0.02, 0.003)), son, 0.95)
    return doldur(x, 0.25)


# ------------------------------------------------------------------ bal

def _ari(f0, parlak=1.0, boy=1.0):
    """Tek arının vızıltısı: burundan gelen yumuşak testere. boy büyüdükçe arı ufalır, tınısı incelir."""
    ses = harmonik(f0, lambda f, k: k ** (-1.05 / parlak) * formantlar(f / boy, [(640, 500, 1.0), (1300, 700, 0.9), (2700, 1100, 0.30)], 1.3), 40)
    return ses / np.std(ses)


def ari_vizilti():
    """DÖNGÜ: sevimli küçük arı sürüsü; birkaç ayrı ses, yavaşça yaklaşıp uzaklaşır."""
    sure = 2.0
    n = int(SR * sure)
    t = t_(sure)
    x = np.zeros(n)
    sesler = [(196.0, 1, 0.0), (208.5, 2, 1.1), (233.0, 1, 2.6), (247.5, 3, 4.0), (294.0, 2, 5.2), (392.5, 3, 0.7)]
    for i, (f, tur, evre) in enumerate(sesler):
        f = tam(f, sure)
        gezinme = 0.018 * np.sin(2 * np.pi * tur * t / sure + evre) + 0.008 * np.sin(2 * np.pi * (5 + i) * t / sure + evre * 2)
        yakin = 1 + 0.45 * np.sin(2 * np.pi * (1 + i % 3) * t / sure + evre * 1.7)
        kanat = 1 + 0.12 * np.sin(2 * np.pi * (22 + 3 * i) * t + evre)
        x += _ari(f * (1 + gezinme), 0.95) * yakin * kanat * (0.8 if f < 260 else 0.45)
    x += bant(n, 900, 3200) * 0.06
    return np.tanh(esitle(x, 0.25, 0.85) * 0.15)


def ari_kacis():
    """Arılar kovalandı: vızıltı incelip uzaklaşır."""
    sure = 0.62
    t = t_(sure)
    x = np.zeros(len(t))
    for f, kayma, evre in ((205, 1.25, 0.0), (232, 1.05, 1.3), (268, 1.45, 2.9), (305, 1.15, 4.4)):
        f0 = f * 2 ** (kayma * (t / sure) ** 0.8) * (1 + 0.035 * np.sin(2 * np.pi * 11 * t + evre))
        x += _ari(f0, 1.1, 2 ** (0.9 * t / sure)) * (1 + 0.3 * np.sin(2 * np.pi * 9 * t + evre))
    x += kayan_gurultu(len(t), 1500 * 2 ** (1.2 * t / sure), 0.5) * 0.35 * np.exp(-t / 0.15)
    return doldur(x * zarf(t, [(0, 0.7), (0.06, 1.0), (0.2, 0.8), (0.42, 0.3), (0.61, 0.0)], 0.004), 0.32)


def bal_damla():
    """Bal damladı: ağdalı, tok 'blop'."""
    x = np.zeros(int(SR * 0.32))
    t = t_(0.28)
    f = 270 + 330 * (1 - np.exp(-t / 0.055))
    govde = harmonik(f, lambda fr, k: k ** -1.4 * (0.7 + formantlar(fr, [(850, 600, 1.0)])), 6) * np.exp(-t / 0.062) * np.clip(t / 0.005, 0, 1)
    ekle(x, govde, 0)
    ekle(x, kayan_gurultu(int(SR * 0.05), 1500, 0.5, 105) * np.exp(-t_(0.05) / 0.010), 0, 0.30)
    ekle(x, kabarcik(520, 0.12, 0.9, 0.028), 0.125, 0.42)
    return doldur(x, 0.34)


def bal_kopma():
    """Bal uzayıp kopuyor: gerilen çıtırtı, sonra ıslak 'şlop'."""
    sure = 0.52
    t = t_(sure)
    n = len(t)
    yol = np.clip(t / 0.29, 0, 1)
    # Gerilme: yapışkan bağlar tek tek bırakır, gerildikçe sıklaşıp incelir.
    f0 = 230 * 2 ** (1.35 * yol ** 1.5)
    gergin = harmonik(f0 * (1 + 0.03 * salinim(n, 40)), lambda f, k: k ** -0.9 * formantlar(f, [(f0 * 2.6, 500, 1.0)]), 14, sacik=False)
    citir = evris(darbeler(n, 45 + 110 * yol, 0.30, 0.7), tinla(0.03, [(900, 1.0, 0.006), (1700, 0.8, 0.004), (3100, 0.5, 0.002)], 0.0002))
    x = (gergin / np.std(gergin) * 0.45 + citir / np.std(citir) * 0.55) * zarf(t, [(0, 0.45), (0.12, 0.55), (0.27, 0.95), (0.30, 0.0)])
    ts = t_(0.11)
    sap = kayan_gurultu(len(ts), 3600 * 2 ** (-2.4 * ts / 0.11), 0.45, 105) * np.exp(-ts / 0.035) * np.clip(ts / 0.002, 0, 1)
    ekle(x, sap, 0.300, 1.1)
    tl = t_(0.2)
    lop = np.sin(faz(620 * np.exp(-tl / 0.028) + 270 + 900 * np.maximum(tl - 0.05, 0))) * np.exp(-tl / 0.05) * np.clip(tl / 0.002, 0, 1)
    ekle(x, lop, 0.306, 2.0)
    return doldur(x, 0.31)


def ari_sevinc():
    """Arılar sevindi: vızıltıyla dört notalık minik ezgi."""
    sure = 0.92
    t = t_(sure)
    ezgi = [("D5", 0.0, 0.15), ("F#5", 0.165, 0.15), ("A5", 0.33, 0.15), ("D6", 0.495, 0.42)]
    x = np.zeros(len(t))
    for ad, z, u in ezgi:
        tn = t_(u)
        g = zarf(tn, [(0, 0.7), (0.02, 1.0), (u - 0.05, 0.75), (u - 0.004, 0.0)], 0.004)
        for ayar, evre in ((0.993, 0.0), (1.0, 2.0), (1.008, 4.1)):
            f0 = nota(ad) / 2 * ayar * (1 - 0.05 * np.exp(-tn / 0.02))
            f0 = f0 * (1 + 0.014 * np.clip((tn - 0.08) / 0.08, 0, 1) * np.sin(2 * np.pi * 8 * tn + evre * 0.3))
            # Arılar bir oktav alttan vızıldar; ezgiyi ikinci harmonik taşır.
            ses = harmonik(f0, lambda f, k: k ** -0.7 * (1.0 if k % 2 == 0 else 0.4) * formantlar(f, [(1150, 1000, 1.0), (2600, 1200, 0.6)]), 24)
            ekle(x, ses / np.std(ses) * g * (1 + 0.15 * np.sin(2 * np.pi * 27 * tn + evre)), z)
    return doldur(x, 0.31)


# ------------------------------------------------------------------ pelikan

def dalga_dongu():
    """DÖNGÜ: iskeleye vuran sakin dalgalar; kabarma ile çekilme birbirini doldurur."""
    sure = 3.0
    n = int(SR * sure)
    t = t_(sure)
    # İki dalga döngüye sığar. Biri çekilirken köpüğü sürer: parlaklık gezinir ama güç aynı kalır.
    d1 = 0.5 + 0.5 * np.sin(2 * np.pi * 2 * t / sure)
    d2 = 0.5 + 0.5 * np.sin(2 * np.pi * 2 * t / sure - 2.2)
    x = kayan_gurultu(n, 650 * 2 ** (1.1 * d1 + 0.10 * salinim(n, 4)), 0.85) * (0.45 + 0.55 * d1)
    x += kayan_gurultu(n, 3300 * 2 ** (0.4 * d2), 0.7) * (0.10 + 0.30 * d2 ** 1.5) * (1 + 0.12 * salinim(n, 14))
    x += bant(n, 180, 480) * (0.55 - 0.25 * d1)
    # Direklere çarpan küçük şıpırtılar, döngüye eşit serpilmiş.
    for i in range(42):
        f = np.exp(rng.uniform(np.log(380), np.log(1300)))
        ekle(x, kabarcik(f, yuksel=rng.uniform(0.3, 1.0)), (i + rng.uniform()) * sure / 42, rng.uniform(0.45, 0.75), dongu=True)
    return esitle(x, 0.35, 0.85)


def gaga_sakirti():
    """Gaga şakırtısı: içi boş tahta gibi 'tak-tak'."""
    x = np.zeros(int(SR * 0.32))

    def tak(f):
        y = tinla(0.13, [(f, 1.0, 0.020), (f * 1.52, 0.75, 0.014), (f * 2.35, 0.55, 0.009), (f * 3.9, 0.3, 0.005)])
        # Gaganın boşluğu: kısa, boğuk bir kovuk tınısı.
        y += tinla(0.13, [(f * 0.52, 0.7, 0.026)])
        ekle(y, citirti(0.02, 0.0025, 2500, 10000), 0, 1.0)
        return y

    ekle(x, tak(980), 0)
    ekle(x, tak(860), 0.028, 0.22)
    ekle(x, tak(1090), 0.135)
    ekle(x, tak(930), 0.163, 0.20)
    return doldur(x, 0.27)


def yutkunma():
    """Çizgi film yutkunması: 'gu-lup'."""
    x = np.zeros(int(SR * 0.42))
    t1 = t_(0.13)
    gu = harmonik(560 * np.exp(-t1 / 0.05) + 170, lambda f, k: k ** -1.2 * (0.5 + formantlar(f, [(700, 500, 1.0)])), 10)
    ekle(x, gu / np.std(gu) * zarf(t1, [(0, 0.9), (0.03, 1.0), (0.09, 0.4), (0.125, 0.0)]), 0, 0.85)
    ekle(x, citirti(0.03, 0.004, 900, 4000), 0, 0.8)
    t2 = t_(0.2)
    f2 = 210 + 520 * (1 - np.exp(-t2 / 0.05))
    lup = harmonik(f2, lambda f, k: k ** -1.5, 6) * np.exp(-t2 / 0.055) * np.clip(t2 / 0.004, 0, 1)
    ekle(x, lup, 0.185, 1.7)
    ekle(x, kayan_gurultu(int(SR * 0.05), 1700, 0.5, 105) * np.exp(-t_(0.05) / 0.012), 0.180, 0.35)
    return doldur(x, 0.32)


def gaklama():
    """Komik pelikan çığlığı: çatlak 'gvaaak!'."""
    sure = 0.52
    t = t_(sure)
    n = len(t)
    f0 = egri(t, [(0, 250), (0.05, 330), (0.14, 470), (0.26, 440), (0.38, 330), (0.52, 230)], 0.02) * (1 + 0.02 * salinim(n, 45))
    f1 = egri(t, [(0, 550), (0.08, 850), (0.18, 1250), (0.36, 1150), (0.48, 750)], 0.03)
    f2 = egri(t, [(0, 1100), (0.08, 1700), (0.18, 2250), (0.36, 2100), (0.48, 1700)], 0.03)
    ses = harmonik(f0, lambda f, k: k ** -0.25 * formantlar(f, [(f1, 380, 1.0), (f2, 480, 0.8), (3600, 900, 0.35)], 1.4), 50, sacik=False)
    # Çatlaklık: gırtlak düzensiz titrer, ses yarı yarıya kırılır.
    cat = 1 + 0.55 * np.tanh(2.5 * np.sin(faz(f0 / 2))) * egri(t, [(0, 0.2), (0.15, 0.6), (0.3, 1.0), (0.5, 0.7)]) + 0.22 * salinim(n, 70)
    ses = ses / np.std(ses) * cat
    hava = kayan_gurultu(n, f2, 0.45) * 0.28
    x = (ses + hava) * zarf(t, [(0, 0.6), (0.05, 0.8), (0.14, 1.0), (0.34, 0.9), (0.44, 0.5), (0.51, 0.0)])
    ekle(x, kar(tahta(0.06, 700, 0.010), citirti(0.02, 0.003)), 0.455, 0.9)
    return doldur(x, 0.32)


def gegirme():
    """Çizgi film geğirtisi: yuvarlak 'böörp', sonda şaşkın bir 'ıp?'."""
    sure = 0.72
    t = t_(sure)
    n = len(t)
    f0 = egri(t, [(0, 92), (0.08, 118), (0.28, 132), (0.46, 104), (0.56, 122), (0.66, 175), (0.72, 190)], 0.03)
    f0 = f0 * (1 + 0.045 * salinim(n, 28))
    f1 = egri(t, [(0, 420), (0.12, 640), (0.30, 760), (0.48, 520), (0.66, 430)], 0.04)
    f2 = egri(t, [(0, 900), (0.12, 1150), (0.30, 1350), (0.48, 1000), (0.66, 1250)], 0.04)
    ses = harmonik(f0, lambda f, k: k ** -0.4 * formantlar(f, [(f1, 200, 1.0), (f2, 260, 0.55), (2600, 600, 0.10)], 1.5), 110)
    # Fokurtu: hava kesik kesik gelir; ıslak değil, balon gibi.
    ses = ses / np.std(ses) * np.clip(1 + 0.25 * salinim(n, 24), 0.5, 1.5)
    x = (ses + kayan_gurultu(n, f2, 0.5) * 0.10) * zarf(t, [(0, 0.55), (0.06, 0.9), (0.28, 1.0), (0.48, 0.65), (0.55, 0.45), (0.62, 0.6), (0.71, 0.0)], 0.004)
    return doldur(x, 0.32)


def simit_patlama():
    """Şişme simit patladı: 'pat!' ve viyaklayarak sönen hava."""
    sure = 0.62
    t = t_(sure)
    n = len(t)
    x = np.zeros(n)
    tp = t_(0.16)
    pat = bant(len(tp), 500, 6000) * np.exp(-tp / 0.022) * 1.5
    pat += np.sin(faz(150 + 420 * np.exp(-tp / 0.012))) * np.exp(-tp / 0.045) * 1.2
    pat += np.sin(faz(520 + 700 * np.exp(-tp / 0.010))) * np.exp(-tp / 0.030) * 1.2
    ekle(x, pat * np.clip(tp / 0.0006, 0, 1), 0, 2.2)
    # Sönme: lastik dudak titrer, perdesi pırpır ederek düşer.
    yol = np.clip((t - 0.05) / 0.52, 0, 1)
    f0 = 1500 * 2 ** (-1.25 * yol ** 0.9) * (1 + 0.05 * np.sin(faz(26 - 10 * yol)) + 0.012 * salinim(n, 50))
    viyak = harmonik(f0, lambda f, k: k ** -0.8 * formantlar(f, [(1500, 900, 1.0), (3200, 1100, 0.6)]), 14)
    viyak = viyak / np.std(viyak) * (1 + 0.35 * np.sin(faz(26 - 10 * yol) + 1.0))
    hava = kayan_gurultu(n, 3800 * 2 ** (-0.9 * yol), 0.5) * 0.40
    x += (viyak * 0.8 + hava) * egri(t, [(0.05, 0.0), (0.10, 1.0), (0.25, 0.92), (0.45, 0.58), (0.60, 0.0)], 0.02)
    return doldur(x, 0.33)


def tukurme():
    """Tükürme: 'ptuuy!'."""
    sure = 0.52
    t = t_(sure)
    n = len(t)
    x = np.zeros(n)
    # p: dudak patlaması; t: dişten kaçan hava; uuy: üflenen, incelen ses.
    ekle(x, kar(kabarcik(330, 0.05, 1.2, 0.012) * 1.3, citirti(0.03, 0.006, 500, 5000) * 1.6), 0, 1.2)
    tt = t_(0.07)
    ekle(x, bant(len(tt) + 2048, 3500, 9000)[: len(tt)] * np.exp(-tt / 0.020) * np.clip(tt / 0.002, 0, 1), 0.045, 0.75)
    f0 = egri(t, [(0.08, 300), (0.16, 400), (0.26, 380), (0.36, 470), (0.46, 420)], 0.025)
    f1 = egri(t, [(0.08, 420), (0.24, 430), (0.36, 480), (0.5, 450)], 0.03)
    f2 = egri(t, [(0.08, 900), (0.22, 1000), (0.35, 2300), (0.5, 2500)], 0.03)
    ses = harmonik(f0, lambda f, k: k ** -0.6 * formantlar(f, [(f1, 260, 1.0), (f2, 320, 0.65), (3300, 700, 0.2)], 1.6), 40)
    guc = egri(t, [(0.075, 0.0), (0.11, 0.9), (0.24, 1.0), (0.36, 0.75), (0.50, 0.0)], 0.015)
    x += (ses / np.std(ses) + kayan_gurultu(n, f2 * 1.15, 0.45) * 0.45) * guc * 0.8
    return doldur(x, 0.31)


# ------------------------------------------------------------------ kayıt

SESLER = {f.__name__: f for f in (
    # ortak
    kurtarma_basla, kalp, kral_imdat, kral_korku, kral_mutlu, kral_uzgun,
    # zindan
    su_akisi, kilit_acildi, zincir, kapi_acildi, su_bosalma, su_dalgasi, su_damla, ordek,
    # yumak
    supurge_motor, supurge_carpma, ip_cozulme, supurge_yakala, zip_sesi, korna,
    # darphane
    makine_dongu, pres_tepme, tahta_sikisma, cark_durdu, pres_vurus, sikke_sacilma, sikke_donme,
    # bal
    ari_vizilti, ari_kacis, bal_damla, bal_kopma, ari_sevinc,
    # pelikan
    dalga_dongu, gaga_sakirti, yutkunma, gaklama, gegirme, simit_patlama, tukurme,
)}
SESLER["zip"] = SESLER.pop("zip_sesi")  # işlevin adı zip olsaydı Python'un kendi zip'ini örterdi

DONGULER = {"su_akisi", "supurge_motor", "makine_dongu", "ari_vizilti", "dalga_dongu"}

TEPE = {}  # 0.9 (döngüde 0.6) dışında tepe isteyen sesler


def yaz_dongu(ad, x, tepe=0.6):
    """Döngüyü yazar: sönüm yok, yalnız doğru akım alınır ve tepe ayarlanır; dikiş bozulmaz."""
    x = normalle(x - x.mean(), tepe)
    ses_uret.CIKIS.mkdir(parents=True, exist_ok=True)
    with wave.open(str(ses_uret.CIKIS / f"{ad}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    print(f"{ad}.wav  {len(x) / SR:.2f} sn (döngü)")


def uret(ad):
    """Tek sesi üretip yazar."""
    tohumla(ad)
    x = SESLER[ad]()
    if ad in DONGULER:
        yaz_dongu(ad, x, TEPE.get(ad, 0.6))
    else:
        yaz(ad, yuksek(x, 22), TEPE.get(ad, 0.9))


if __name__ == "__main__":
    istenen = sys.argv[1:]
    if "--liste" in istenen:
        for ad in SESLER:
            print(ad + ("  (döngü)" if ad in DONGULER else ""))
        sys.exit(0)
    bilinmeyen = [ad for ad in istenen if ad not in SESLER]
    if bilinmeyen:
        sys.exit("Bilinmeyen ses: " + ", ".join(bilinmeyen) + "  (--liste adları yazar)")
    for ad in istenen or SESLER:
        uret(ad)
