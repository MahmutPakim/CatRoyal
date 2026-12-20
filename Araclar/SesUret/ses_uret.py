"""CatRoyal ses efektleri ve müziği: hepsi koddan sentezlenir (dış kaynak yok).

Kullanım:  python3 ses_uret.py            -> Unity/Assets/Resources/Sesler/*.wav (müzik hariç)
           python3 ses_uret.py patlama    -> yalnız adı verilenler
Sesler 44.1 kHz, 16 bit, mono WAV. Oyun tarafı (Sesler.cs) dosyaları adıyla yükler.
"""
import sys
import wave
from pathlib import Path

import numpy as np

SR = 44100
CIKIS = Path(__file__).resolve().parents[2] / "Unity" / "Assets" / "Resources" / "Sesler"
rng = np.random.default_rng(7)


# ------------------------------------------------------------------ yardımcılar

def t_(sure):
    return np.arange(int(SR * sure)) / SR


def kirp(x, uzun):
    if len(x) >= uzun:
        return x[:uzun]
    return np.pad(x, (0, uzun - len(x)))


def kar(*parcalar):
    uzun = max(len(p) for p in parcalar)
    return sum(kirp(p, uzun) for p in parcalar)


def gecikmeli(x, sn, uzun=None):
    k = int(sn * SR)
    y = np.pad(x, (k, 0))
    return kirp(y, uzun or len(y))


def alcak(x, kesim):
    """Tek kutuplu alçak geçiren (kesim Hz, sabit ya da dizi)."""
    kesim = np.broadcast_to(np.asarray(kesim, float), x.shape)
    a = np.exp(-2 * np.pi * kesim / SR)
    y = np.zeros_like(x)
    onceki = 0.0
    for i in range(len(x)):
        onceki = (1 - a[i]) * x[i] + a[i] * onceki
        y[i] = onceki
    return y


def yuksek(x, kesim):
    return x - alcak(x, kesim)


def faz(frekans):
    """Değişken frekans dizisinden faz."""
    return 2 * np.pi * np.cumsum(frekans) / SR


def can(f, sure, dusus=0.6, parlak=1.0):
    """Çan/zil: uyumsuz kısmi tonlar, tatlı ve parlak."""
    t = t_(sure)
    oranlar = [(1.0, 1.0, 1.0), (2.0, 0.5, 0.6), (3.01, 0.28 * parlak, 0.4), (4.17, 0.18 * parlak, 0.25), (5.43, 0.1 * parlak, 0.18)]
    x = np.zeros_like(t)
    for oran, hacim, dus in oranlar:
        x += hacim * np.sin(2 * np.pi * f * oran * t) * np.exp(-t / (dusus * dus))
    return x * np.clip(t / 0.002, 0, 1)


def telli(f, sure, parlaklik=0.5, sonum=0.996):
    """Karplus-Strong telli çalgı (lavta/marimba tınısı)."""
    n = int(SR * sure)
    p = max(2, int(SR / f))
    tampon = rng.uniform(-1, 1, p)
    tampon = alcak(tampon, 2000 + 6000 * parlaklik)
    y = np.zeros(n)
    for i in range(n):
        y[i] = tampon[i % p]
        tampon[i % p] = sonum * 0.5 * (tampon[i % p] + tampon[(i + 1) % p])
    return y


def gurultu(sure):
    return rng.uniform(-1, 1, int(SR * sure))


def normalle(x, tepe=0.9):
    m = np.max(np.abs(x)) or 1.0
    return x / m * tepe


def yumusak_son(x, sn=0.02):
    k = min(len(x), int(sn * SR))
    x = x.copy()
    x[-k:] *= np.linspace(1, 0, k)
    return x


def nota(ad):
    """'C4' gibi nota adından frekans."""
    adlar = {"C": -9, "D": -7, "E": -5, "F": -4, "G": -2, "A": 0, "B": 2}
    yari = adlar[ad[0]]
    i = 1
    if ad[1] in "#b":
        yari += 1 if ad[1] == "#" else -1
        i = 2
    oktav = int(ad[i:])
    return 440.0 * 2 ** ((yari + (oktav - 4) * 12) / 12)


def yankı(x, gecikme=0.11, geri=0.32, adet=4):
    y = x.copy()
    for k in range(1, adet + 1):
        y = kar(y, gecikmeli(x, gecikme * k) * (geri ** k))
    return y


def yaz(ad, x, tepe=0.9):
    x = yumusak_son(normalle(x, tepe))
    CIKIS.mkdir(parents=True, exist_ok=True)
    veri = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(str(CIKIS / f"{ad}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(veri.tobytes())
    print(f"{ad}.wav  {len(x) / SR:.2f} sn")


# ------------------------------------------------------------------ efektler

def patlama():
    """Taş patlaması: tatlı 'blop' + parlak tık. Oyun perdeyi kombo ile yükseltir."""
    t = t_(0.22)
    f = 520 + 520 * (1 - np.exp(-t / 0.025))
    govde = np.sin(faz(f)) * np.exp(-t / 0.06)
    tik = yuksek(gurultu(0.22), 3000) * np.exp(-t / 0.006) * 0.5
    pirilti = can(1560, 0.22, dusus=0.12, parlak=0.6) * 0.25
    return govde + tik + pirilti


def degistir():
    """Yer değiştirme: kısa yumuşak 'fşş'."""
    t = t_(0.16)
    g = gurultu(0.16)
    kesim = 800 + 3500 * np.sin(np.pi * t / 0.16)
    x = alcak(g, kesim) * np.sin(np.pi * t / 0.16) ** 2
    return x * 0.8 + np.sin(faz(300 + 500 * t / 0.16)) * np.sin(np.pi * t / 0.16) ** 3 * 0.15


def gecersiz():
    """Geçersiz hamle: iki alçalan yumuşak 'bop'."""
    def bop(f):
        t = t_(0.13)
        return np.sin(faz(f * (1 - 0.25 * t / 0.13))) * np.exp(-t / 0.05) * np.clip(t / 0.004, 0, 1)
    return kar(bop(330), gecikmeli(bop(250), 0.1))


def dusme():
    """Taş oturması: hafif ahşap tık."""
    t = t_(0.08)
    x = np.sin(faz(900 - 400 * t / 0.08)) * np.exp(-t / 0.015)
    x += alcak(gurultu(0.08), 2500) * np.exp(-t / 0.006) * 0.6
    return x


def ozel_dogdu():
    """Özel taş doğdu: iki parlak çan, yukarı."""
    return kar(can(nota("E6"), 0.6, 0.35), gecikmeli(can(nota("B6"), 0.6, 0.4), 0.07) * 0.8,
               yuksek(gurultu(0.6), 5000) * np.exp(-t_(0.6) / 0.08) * 0.08)


def cizgi():
    """Çizgi taşı: lazer süpürmesi."""
    t = t_(0.45)
    f = 2400 * np.exp(-t / 0.12) + 180
    testere = 2 * ((np.cumsum(f) / SR) % 1) - 1
    x = alcak(testere, 4000) * np.exp(-t / 0.18) * 0.6
    x += yuksek(gurultu(0.45), 2000) * np.exp(-t / 0.15) * 0.35
    return yankı(x, 0.06, 0.25, 3)


def bomba():
    """Bomba: derin gümleme + çatırtı."""
    t = t_(1.1)
    govde = np.sin(faz(95 * np.exp(-t / 0.25) + 38)) * np.exp(-t / 0.35)
    patla = alcak(gurultu(1.1), 1200 * np.exp(-t / 0.2) + 150) * np.exp(-t / 0.22) * 1.3
    catirti = yuksek(gurultu(1.1), 3000) * np.exp(-t / 0.04) * 0.5
    x = govde * 1.2 + patla + catirti
    return np.tanh(x * 1.6)


def kure():
    """Renk küresi: büyülü pırıltı arpeji."""
    notalar = ["C6", "E6", "G6", "C7", "E7", "G7"]
    x = np.zeros(int(SR * 1.1))
    for i, n in enumerate(notalar):
        x = kar(x, gecikmeli(can(nota(n), 0.7, 0.3, 0.7) * (0.9 - i * 0.08), i * 0.055))
    t = t_(len(x) / SR)
    x += yuksek(gurultu(len(x) / SR), 6000) * np.exp(-t / 0.4) * 0.06
    return yankı(x, 0.09, 0.3, 3)


def gudumlu():
    """Güdümlü (kağıt uçak): yükselen vınnn."""
    t = t_(0.5)
    zarfi = np.sin(np.pi * t / 0.5) ** 1.5
    x = alcak(gurultu(0.5), 600 + 4000 * t / 0.5) * zarfi
    x += np.sin(faz(400 + 900 * (t / 0.5) ** 2)) * zarfi * 0.25
    return x


def kombinasyon():
    """İki özel taş birleşti: güçlü vuruş + parıltı."""
    vurus = bomba()[: int(SR * 0.7)] * 0.7
    parilti = kure()[: int(SR * 0.9)] * 0.7
    return kar(vurus, gecikmeli(parilti, 0.05))


def engel():
    """Engel kırıldı/hasar: taş çatlaması."""
    t = t_(0.3)
    x = alcak(gurultu(0.3), 2500) * np.exp(-t / 0.05)
    x += np.sin(faz(180 * np.exp(-t / 0.1) + 90)) * np.exp(-t / 0.07) * 0.7
    x += yuksek(gurultu(0.3), 4000) * np.exp(-t / 0.012) * 0.6
    return x


def toplama():
    """Hedef toplandı: tatlı 'ding'."""
    return can(nota("A6"), 0.45, 0.25, 0.5)


def kombo(seviye):
    """Kombo yazısı: seviyeyle yükselen majör arpej."""
    kok = nota("C5") * 2 ** ((seviye - 2) * 2 / 12)
    oranlar = [1, 1.25, 1.5, 2]
    x = np.zeros(int(SR * 0.9))
    for i, o in enumerate(oranlar):
        x = kar(x, gecikmeli(can(kok * o, 0.7, 0.35, 0.8), i * 0.06))
    return yankı(x, 0.1, 0.25, 2)


def karistir():
    """Tahta karıştırıldı: hışırtı dalgası."""
    t = t_(0.7)
    x = alcak(gurultu(0.7), 1500 + 2500 * np.abs(np.sin(2 * np.pi * 3 * t))) * np.sin(np.pi * t / 0.7)
    return x


def tik():
    """Arayüz düğmesi."""
    t = t_(0.07)
    x = np.sin(faz(1300 - 500 * t / 0.07)) * np.exp(-t / 0.018)
    x += yuksek(gurultu(0.07), 3000) * np.exp(-t / 0.004) * 0.4
    return x


def para():
    """Para: iki nota 'ting-ting'."""
    return kar(can(nota("B6"), 0.5, 0.2, 0.9), gecikmeli(can(nota("E7"), 0.5, 0.3, 0.9), 0.08))


def kazanma():
    """Bölüm kazanıldı: sevinçli fanfar."""
    bpm = 150
    vur = 60 / bpm / 2
    dizi = [("C5", 0), ("E5", 1), ("G5", 2), ("C6", 3), ("G5", 4.5), ("C6", 5)]
    x = np.zeros(int(SR * 3.0))
    for n, z in dizi:
        f = nota(n)
        ton = kar(telli(f, 1.2, 0.8, 0.997) * 0.6, can(f * 2, 1.0, 0.5, 0.5) * 0.35)
        x = kar(x, gecikmeli(ton, z * vur))
    akor = kar(sum(telli(nota(n), 2.0, 0.7, 0.998) for n in ["C5", "E5", "G5", "C6"]) * 0.45,
               sum(can(nota(n), 2.0, 0.9, 0.5) for n in ["C6", "E6", "G6"]) * 0.25)
    x = kar(x, gecikmeli(akor, 6 * vur))
    return yankı(x, 0.13, 0.25, 3)


def kaybetme():
    """Bölüm kaybedildi: yumuşak, alçalan üzgün melodi."""
    vur = 0.28
    dizi = [("G4", 0), ("F#4", 1), ("F4", 2), ("E4", 3.2)]
    x = np.zeros(int(SR * 2.6))
    for n, z in dizi:
        ton = telli(nota(n), 1.4 if z > 3 else 0.6, 0.4, 0.996)
        x = kar(x, gecikmeli(ton, z * vur))
    return yankı(x, 0.15, 0.25, 3)


# ------------------------------------------------------------------ müzik

def muzik():
    """Saray havası: lavta melodisi, bas ve yumuşak ped; dikişsiz döngü (16 ölçü, 96 BPM)."""
    bpm = 96
    vur = 60 / bpm
    olcu = 4 * vur
    olcu_sayisi = 16
    sure = olcu * olcu_sayisi
    n = int(SR * sure)
    x = np.zeros(n + SR * 3)

    def ekle(ses, zaman, hacim):
        nonlocal x
        k = int(zaman * SR)
        son = min(len(x), k + len(ses))
        x[k:son] += ses[: son - k] * hacim

    # Akor yürüyüşü (her ölçü bir akor): I - vi - IV - V tarzı, re majör.
    akorlar = ["D", "Bm", "G", "A", "D", "Bm", "Em", "A",
               "G", "D", "Em", "Bm", "G", "A", "D", "A"]
    akor_notalari = {
        "D": ["D3", "F#3", "A3"], "Bm": ["B2", "D3", "F#3"], "G": ["G2", "B2", "D3"],
        "A": ["A2", "C#3", "E3"], "Em": ["E3", "G3", "B3"],
    }
    bas_notasi = {"D": "D2", "Bm": "B1", "G": "G1", "A": "A1", "Em": "E2"}

    # Melodi (sekizlik vuruş birimi): (nota, başlangıç, uzunluk) ölçü içi.
    melodiler = [
        [("F#5", 0, 2), ("A5", 2, 1), ("D6", 3, 1), ("C#6", 4, 2), ("A5", 6, 2)],
        [("B5", 0, 2), ("A5", 2, 1), ("F#5", 3, 1), ("D5", 4, 4)],
        [("G5", 0, 1), ("A5", 1, 1), ("B5", 2, 2), ("D6", 4, 2), ("B5", 6, 2)],
        [("A5", 0, 3), ("G5", 3, 1), ("E5", 4, 2), ("C#5", 6, 2)],
        [("D5", 0, 1), ("F#5", 1, 1), ("A5", 2, 2), ("F#5", 4, 1), ("A5", 5, 1), ("D6", 6, 2)],
        [("D6", 0, 2), ("C#6", 2, 1), ("B5", 3, 1), ("F#5", 4, 4)],
        [("E5", 0, 1), ("G5", 1, 1), ("B5", 2, 2), ("A5", 4, 2), ("G5", 6, 2)],
        [("E5", 0, 4), ("C#5", 4, 2), ("E5", 6, 2)],
        [("D6", 0, 2), ("B5", 2, 2), ("G5", 4, 2), ("B5", 6, 2)],
        [("A5", 0, 3), ("F#5", 3, 1), ("D5", 4, 4)],
        [("G5", 0, 2), ("B5", 2, 2), ("E6", 4, 2), ("D6", 6, 2)],
        [("D6", 0, 2), ("C#6", 2, 2), ("B5", 4, 4)],
        [("B5", 0, 1), ("C#6", 1, 1), ("D6", 2, 2), ("B5", 4, 2), ("G5", 6, 2)],
        [("A5", 0, 2), ("C#6", 2, 2), ("E6", 4, 2), ("C#6", 6, 2)],
        [("D6", 0, 2), ("A5", 2, 2), ("F#5", 4, 2), ("A5", 6, 2)],
        [("E5", 0, 2), ("A5", 2, 2), ("C#6", 4, 4)],
    ]
    sekizlik = vur / 2

    for i, ak in enumerate(akorlar):
        bas = i * olcu
        # Bas: 1. ve 3. vuruşta.
        for z in (0, 2):
            ekle(telli(nota(bas_notasi[ak]), vur * 1.8, 0.3, 0.995), bas + z * vur, 0.55)
        # Arpej: lavta sekizlikleri.
        ak_n = akor_notalari[ak]
        desen = [0, 1, 2, 1, 0, 1, 2, 1]
        for k, d in enumerate(desen):
            f = nota(ak_n[d]) * 2
            ekle(telli(f, sekizlik * 3, 0.55, 0.994), bas + k * sekizlik, 0.16 if k % 2 else 0.22)
        # Melodi: telli + hafif çan ikizi (kraliyet zili).
        for (no, b, u) in melodiler[i]:
            f = nota(no)
            ses = telli(f, u * sekizlik + 0.6, 0.75, 0.997) * 0.5 + can(f, u * sekizlik + 0.6, 0.35, 0.3) * 0.12
            ekle(ses, bas + b * sekizlik, 0.6)
        # Ped: yumuşak sinüs akoru.
        t = t_(olcu)
        ped = sum(np.sin(2 * np.pi * nota(p) * 2 * t) for p in ak_n)
        ped *= np.minimum(1, np.minimum(t / 0.4, (olcu - t) / 0.4)) * 0.035
        ekle(ped, bas, 1.0)

    # Döngü: taşan kuyruk başa eklenir, böylece dikişsiz döner.
    kuyruk = x[n:]
    x = x[:n]
    x[: len(kuyruk)] += kuyruk
    x = yankı(x, vur * 0.75, 0.18, 2)[:n]
    return x


SESLER = {
    "patlama": patlama, "degistir": degistir, "gecersiz": gecersiz, "dusme": dusme,
    "ozel_dogdu": ozel_dogdu, "cizgi": cizgi, "bomba": bomba, "kure": kure, "gudumlu": gudumlu,
    "kombinasyon": kombinasyon, "engel": engel, "toplama": toplama, "karistir": karistir,
    "tik": tik, "para": para, "kazanma": kazanma, "kaybetme": kaybetme,
    "kombo_2": lambda: kombo(2), "kombo_3": lambda: kombo(3), "kombo_4": lambda: kombo(4),
    "kombo_5": lambda: kombo(5), "muzik": muzik,
}

TEPE = {"dusme": 0.35, "tik": 0.5, "degistir": 0.5, "muzik": 0.7, "patlama": 0.75}

if __name__ == "__main__":
    # Oyunun müziği artık Gemini ile üretilen parçadır (gemini/1_neseli_saray.mp3, dongu_bul.py ile döngü yapılır);
    # buradaki sentez müziği yalnız adıyla istenirse üretilir, varsayılan koşu oyunun müziğinin üstüne yazmaz.
    secilen = sys.argv[1:] or [ad for ad in SESLER if ad != "muzik"]
    for ad in secilen:
        yaz(ad, SESLER[ad](), TEPE.get(ad, 0.9))
