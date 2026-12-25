#!/usr/bin/env python3
"""Ana ekran simgelerini ve kart resimlerini oyuna hazırlar.

Kullanım:
  python3 simgeler_ana_bitir.py --doku                 fırlat kartının jeton resimlerini hazırlar (çizimden önce, bir kez)
  python3 simgeler_ana_bitir.py [ad ...]               boya + ton + dış çizgi, Unity ui/ klasörüne yazar
  python3 simgeler_ana_bitir.py --sayfa <cikti.png>    bütün simgeleri koyu mor ve krem zeminde 256 ve 96 boyda gösterir
"""
import json
import math
import os
import sys

import cv2
import numpy as np

import boya

KOK = os.path.dirname(os.path.abspath(__file__))
HAM = os.path.join(KOK, "ham", "simgeler_ana")
GORSEL = os.path.join(KOK, "..", "..", "Unity", "Assets", "Resources", "Gorseller")
UI = os.path.join(GORSEL, "ui")
ADLAR = ["sekme_magaza", "sekme_saray", "sekme_ana", "sekme_oyunlar", "sekme_oduller", "ana_gunluk", "ana_sezon", "ana_haftalik",
         "ana_sandik", "ana_sandik_acik", "ana_cekic", "ana_sonsuz_can"]
BOY, BOSLUK, CIZGI = 256, 7, 2.6
KONTUR = (64, 14, 42)          # B, G, R: koyu mor


def ton(c, doy=1.28, kon=1.22, orta=0.50, acik=1.0):
    """Parlak oyuncak tonları: doygunluk ve yumuşak S eğrisi (uçları yakmaz)."""
    g = c.mean(2, keepdims=True)
    x = np.clip(g + (c - g) * doy, 0, 1.15)
    x = np.clip((x - orta) * kon + orta, 0, None) * acik
    # Mor, saray kumaşının moruna çekilir: kırmızısı ve parlaklığı azalır, neona kaçmaz.
    b, y, k = x[..., 0:1], x[..., 1:2], x[..., 2:3]
    mor = np.clip((np.minimum(b, k) - y) * 2.2, 0, 1) * np.clip((b - k) * 6, 0, 1)
    x = x * (1 - mor) + np.concatenate([b * 0.88 + 0.02, y * 0.95 + 0.085, k * 0.90 + 0.02], 2) * mor
    return np.where(x > 0.85, 0.85 + 0.15 * np.tanh((x - 0.85) / 0.15), x)


def isik_ekle(alt, isik):
    """Saydam zemine ışık: rengin en parlak kanalı örtücülük olur (premult)."""
    a = isik.max(2, keepdims=True)
    return np.dstack([np.clip(alt[..., :3] + isik * (1 - 0.35 * alt[..., 3:]), 0, 1), np.clip(alt[..., 3:] + a * (1 - alt[..., 3:]), 0, 1)])


def parilti(en, boy, x, y, r, guc=1.0):
    """Dört kollu küçük ışıltı."""
    yy, xx = np.mgrid[0:boy, 0:en].astype(np.float32)
    dx, dy = np.abs(xx - x) / r, np.abs(yy - y) / r
    return guc * np.clip(np.exp(-(dx * 1.2 + 1e-3) ** 0.8 * 3 - dy * 26 * np.clip(dx + 0.12, 0, 1)) + np.exp(-(dy * 1.2 + 1e-3) ** 0.8 * 3 - dx * 26 * np.clip(dy + 0.12, 0, 1))
                          + 1.1 * np.exp(-(dx ** 2 + dy ** 2) * 60), 0, 1)


def simge(ad):
    im = cv2.imread(os.path.join(HAM, ad + ".png"), cv2.IMREAD_UNCHANGED)
    n = im.shape[0]
    o = boya.boya(im, round(n / 512)) if n >= 1024 else im.astype(np.float32) / 255
    c = ton(o[..., :3])
    a = np.clip((o[..., 3] - 0.04) / 0.92, 0, 1)
    satir, sutun = np.where((a > 0.3).any(1))[0], np.where((a > 0.3).any(0))[0]
    y0, y1, x0, x1 = satir[0], satir[-1] + 1, sutun[0], sutun[-1] + 1
    # 4 kat büyük tuvalde ortala, dış çizgiyi çek, sonra küçült.
    k = 4
    N = BOY * k
    ic = N - 2 * k * (BOSLUK + CIZGI)
    s = min(ic / (x1 - x0), ic / (y1 - y0))
    m = np.float32([[s, 0, N / 2 - s * (x0 + x1) / 2], [0, s, N / 2 - s * (y0 + y1) / 2]])
    p = cv2.warpAffine(np.dstack([c * a[..., None], a]).astype(np.float32), m, (N, N), flags=cv2.INTER_CUBIC if s > 0.9 else cv2.INTER_AREA)
    p = np.clip(p, 0, 1)
    a = p[..., 3]
    r = CIZGI * k
    uzak = cv2.distanceTransform((a < 0.5).astype(np.uint8), cv2.DIST_L2, 5)
    cizgi = np.clip(r - uzak + 0.5, 0, 1)
    # Kenarın içinde kontura yaklaşan yumuşak koyulma.
    icu = cv2.distanceTransform((a >= 0.5).astype(np.uint8), cv2.DIST_L2, 5)
    koyu = 1 - 0.42 * np.exp(-(icu / (1.5 * k)) ** 2)
    renk = p[..., :3] * koyu[..., None]
    kt = np.float32(KONTUR) / 255
    toplam = np.dstack([renk + kt * (cizgi * (1 - a))[..., None], a + cizgi * (1 - a)])
    if ad == "ana_sandik_acik":
        toplam = sandik_isigi(toplam, N)
    q = cv2.resize(toplam, (BOY, BOY), interpolation=cv2.INTER_AREA)
    al = q[..., 3:]
    renk = q[..., :3] / np.maximum(al, 1e-4)
    net = renk + 0.55 * (renk - cv2.GaussianBlur(renk, (0, 0), 1.0))      # küçük boyda net dursun
    renk = np.where(al > 0.98, np.clip(net, 0, 1), np.clip(renk, 0, 1))
    return (np.dstack([renk, np.clip(al, 0, 1)]) * 255 + 0.5).astype(np.uint8)


def sandik_isigi(p, N):
    """Açık sandığın içinden taşan altın ışık ve ışıltılar."""
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N
    mx, my = 0.50, 0.50
    d = np.hypot((xx - mx) * 1.0, (yy - my) * 1.35)
    altin = np.float32([0.25, 0.74, 1.0])
    parla = np.exp(-(d / 0.17) ** 2) * 0.22
    # Sikkelerin üstünden kapağa doğru açılan ışık demetleri
    aci, uz = np.arctan2(0.56 - yy, xx - 0.47), np.hypot(xx - 0.47, yy - 0.56)
    dem = np.clip(np.sin(aci * 13 + 0.6) * 1.5 + 0.35, 0, 1) * np.exp(-((uz - 0.12) / 0.16) ** 2) * np.clip((0.47 - yy) / 0.08, 0, 1) * 0.60
    parla = parla + dem + 0.55 * np.exp(-((xx - 0.47) / 0.19) ** 2 - ((yy - 0.42) / 0.065) ** 2)
    ici = p.copy()
    ici[..., :3] = np.clip(ici[..., :3] + altin * parla[..., None] * p[..., 3:], 0, 1)
    for x, y, r, g in ((0.60, 0.36, 0.11, 1.0), (0.31, 0.47, 0.09, 1.0), (0.80, 0.86, 0.07, 0.9), (0.14, 0.80, 0.06, 0.8)):
        s = parilti(N, N, x * N, y * N, r * N, g)[..., None] * np.float32([0.80, 0.97, 1.0])
        ici = isik_ekle(ici, s)
    return ici


# ---------------------------------------------------------------- kartlar
def oku(yol):
    im = cv2.imread(yol, cv2.IMREAD_UNCHANGED)
    if im.shape[2] == 3:
        im = np.dstack([im, np.full(im.shape[:2], 255, np.uint8)])
    return im


def ust_uste(alt, ust, guc=1.0):
    a = ust[..., 3:] * guc
    return alt * (1 - a) + ust[..., :3] * a


def ekran(alt, isik): return 1 - (1 - np.clip(alt, 0, 1)) * (1 - np.clip(isik, 0, 1))


def dokular():
    """Mini oyun nesnelerinin büyük boy asılları; rakamların üstüne çizimde altın pati gelir."""
    k = os.path.join(KOK, "..", "GorselUret", "gelen")
    os.makedirs(os.path.join(HAM, "doku"), exist_ok=True)
    for dosya, ilk in (("minioyun_a__1797720874547.jpg", 1), ("minioyun_b__1797720970836.jpg", 5)):
        im = cv2.imread(os.path.join(k, dosya))
        f = im.astype(int)
        dolu = ~((f[..., 1] > 170) & (f[..., 0] < 110) & (f[..., 2] < 110))
        n, _, ist, _ = cv2.connectedComponentsWithStats(cv2.morphologyEx(dolu.astype(np.uint8), cv2.MORPH_OPEN, np.ones((9, 9))))
        kutu = sorted((tuple(ist[i][:4]) for i in range(1, n) if ist[i][4] > 60000), key=lambda b: (b[1] // 500, b[0]))
        for i, (x, y, w, h) in enumerate(kutu):
            p = 5       # yeşil sızıntısı kalmasın
            cv2.imwrite(os.path.join(HAM, "doku", f"nesne_{ilk + i}.png"), cv2.resize(im[y + p:y + h - p, x + p:x + w - p], (768, 768), interpolation=cv2.INTER_AREA))


def kart_firlat():
    kat = {ad: boya.boya(oku(os.path.join(HAM, f"kart_firlat_{ad}.png")), 2) for ad in ("perde", "masa", "on")}
    Y, G = kat["on"].shape[:2]
    b = G / 1536
    yy, xx = np.mgrid[0:Y, 0:G].astype(np.float32)
    mx, my = G * 0.5, Y * 0.44
    r, a = np.hypot(xx - mx, yy - my) / G, np.arctan2(yy - my, xx - mx)
    z = np.zeros((Y, G, 3), np.float32)
    z = ust_uste(z, kat["perde"])
    z = cv2.GaussianBlur(z, (0, 0), 6 * b) * np.float32([0.78, 0.66, 0.70])
    z = ust_uste(z, kat["masa"])
    z = ton(z, 1.22, 1.15, 0.45, 1.0)
    # Birleşme patlaması: ışınlar, halka, sıcak hale
    isin = np.clip(np.sin(a * 11 + 0.4) * 1.6 + 0.2, 0, 1) * 0.55 + np.clip(np.sin(a * 23 + 1.7) * 2 - 0.6, 0, 1) * 0.35
    isin *= np.exp(-(r / 0.36) ** 2)
    z = ekran(z, isin[..., None] * np.float32([0.22, 0.62, 1.0]) * 0.85)
    z = ekran(z, (np.exp(-(r / 0.215) ** 4) * 0.95)[..., None] * np.float32([0.42, 0.84, 1.0]))
    # Hareket izleri: her jetonun geldiği yönde uzayan şeritler
    iz = np.zeros((Y, G, 3), np.float32)
    for x0, y0, x1, y1, w, renk in IZLER:
        p0, p1 = np.array([x0 * G, y0 * Y]), np.array([x1 * G, y1 * Y])
        uz = np.linalg.norm(p1 - p0)
        yon = (p1 - p0) / uz
        dik = np.array([-yon[1], yon[0]])
        t_ = ((xx - p0[0]) * yon[0] + (yy - p0[1]) * yon[1]) / uz
        d = ((xx - p0[0]) * dik[0] + (yy - p0[1]) * dik[1]) / (w * G)
        solma = np.clip(1.15 - t_, 0, 1) ** 1.1 * (t_ > 0)
        govde = np.clip((1 - np.abs(d) - 0.10 * t_) * 5, 0, 1) * 0.42
        tel = sum(np.exp(-((d - u) / k) ** 2) * g for u, k, g in ((-0.86, 0.07, 1.0), (-0.45, 0.05, 0.6), (0.05, 0.09, 0.75), (0.5, 0.05, 0.6), (0.86, 0.07, 1.0)))
        iz = np.maximum(iz, (solma * np.clip(govde + tel, 0, 1))[..., None] * np.float32(renk))
    z = ekran(z, cv2.GaussianBlur(iz, (0, 0), 1.2 * b))
    # Nesneler: koyu mor ince dış çizgi ve kendi tonu
    o = kat["on"]
    al = o[..., 3]
    kont = np.clip(4.2 * b - cv2.distanceTransform((al < 0.5).astype(np.uint8), cv2.DIST_L2, 5) + 0.5, 0, 1)
    z = z * (1 - 0.85 * kont[..., None]) + np.float32(KONTUR) / 255 * 0.85 * kont[..., None]
    z = ust_uste(z, np.dstack([ton(o[..., :3], 1.22, 1.16, 0.50, 1.02), al]))
    # Kıvılcımlar
    rs = np.random.RandomState(5)
    for _ in range(46):
        t_, u = rs.uniform(0, 2 * math.pi), rs.uniform(0.175, 0.46)
        x, y, rr = mx + math.cos(t_) * u * G, my + math.sin(t_) * u * G * 0.62, rs.uniform(2.0, 5.5) * b
        d = np.hypot(xx - x, yy - y)
        z = ekran(z, (np.exp(-(d / rr) ** 2) + 0.35 * np.exp(-(d / (rr * 3)) ** 2))[..., None] * np.float32([0.45, 0.86, 1.0]))
    for x, y, r_ in ((0.375, 0.20, 0.045), (0.636, 0.27, 0.05), (0.615, 0.64, 0.035), (0.20, 0.36, 0.03), (0.82, 0.38, 0.03)):
        z = ekran(z, parilti(G, Y, x * G, y * Y, r_ * G)[..., None] * np.float32([0.85, 0.98, 1.0]))
    kose = np.hypot((xx / G - 0.5) * 1.0, (yy / Y - 0.48) * 0.8)
    z = z * (1 - 0.55 * np.clip((kose - 0.36) / 0.36, 0, 1) ** 1.5)[..., None] + np.float32([0.10, 0.02, 0.05]) * (0.5 * np.clip((kose - 0.36) / 0.36, 0, 1) ** 1.5)[..., None]
    return kart_yaz(z)


# x0, y0 (jeton) -> x1, y1 (geldiği yön), yarı en, renk (B, G, R)
IZLER = [(0.235, 0.43, -0.06, 0.66, 0.095, (1.0, 0.50, 0.85)), (0.765, 0.42, 1.06, 0.66, 0.095, (0.92, 0.95, 0.35)),
         (0.09, 0.13, -0.10, -0.12, 0.065, (0.35, 0.80, 1.0)), (0.91, 0.12, 1.10, -0.12, 0.065, (1.0, 0.75, 0.45)),
         (0.33, 0.80, 0.18, 1.10, 0.065, (0.50, 0.70, 1.0)), (0.67, 0.80, 0.82, 1.10, 0.065, (0.50, 1.0, 0.60))]


def kart_yaz(z, boy=(768, 432)):
    q = cv2.resize(np.clip(z, 0, 1).astype(np.float32), boy, interpolation=cv2.INTER_AREA)
    q = np.clip(q + 0.45 * (q - cv2.GaussianBlur(q, (0, 0), 1.0)), 0, 1)
    return (q * 255 + 0.5).astype(np.uint8)


def kart_kurtarma():
    """Zindan sahnesinin katmanlarından kapak: solda fışkıran boru, sağda kilitli kapı, altta su; orta kral için açık."""
    d = os.path.join(GORSEL, "kurtarma", "zindan")
    yer = {p["ad"]: p for p in json.load(open(os.path.join(d, "yerlesim.json")))["parcalar"]}
    z = np.zeros((1200, 1440, 3), np.float32)

    def koy(z, ad, dx=0, dy=0, ol=1.0, aci=0.0):
        p, im = yer[ad], oku(os.path.join(d, ad + ".png")).astype(np.float32) / 255
        im = np.dstack([im[..., :3] * im[..., 3:], im[..., 3]])
        h, w = im.shape[:2]
        s = p["en"] * ol / w
        m = cv2.getRotationMatrix2D((w / 2, h / 2), aci, s)
        m[:, 2] += (720 + p["x"] + dx - w / 2, 1200 - p["y"] - dy - h / 2)
        q = cv2.warpAffine(im, m, (1440, 1200), flags=cv2.INTER_AREA if s < 1 else cv2.INTER_LINEAR)
        return z * (1 - q[..., 3:]) + q[..., :3], q[..., 3]
    z, _ = koy(z, "arka")
    z, _ = koy(z, "kapi")
    for i, dy in enumerate((0, -120, -240)):
        z, _ = koy(z, f"zincir_{i + 1}")
        z, _ = koy(z, "kilit", dy=dy, ol=1.12)
    yy, xx = np.mgrid[0:1200, 0:1440].astype(np.float32)
    X, Yk = xx - 720, 1200 - yy
    # Kralın duracağı yer: pencereden inen geniş ay ışığı, sıcak bir merkez
    hz = np.clip(1 - np.abs(X + 95) / (150 + (700 - Yk) * 0.26), 0, 1) ** 0.8 * np.clip((790 - Yk) / 260, 0, 1) * np.clip((Yk + 40) / 200, 0, 1)
    z = ekran(z, (hz * 0.50)[..., None] * np.float32([1.0, 0.80, 0.56]))
    mrk = np.exp(-(((X + 90) / 250) ** 2 + ((Yk - 330) / 250) ** 2))
    z = ekran(z, (mrk * 0.27)[..., None] * np.float32([0.92, 0.86, 0.80]))
    z, _ = koy(z, "boru")
    z = fiskirma(z, X, Yk)
    z = su(z, X, Yk)
    z, _ = koy(z, "on")
    z = su(z, X, Yk, on=True)
    z = ton(z, 1.16, 1.14, 0.42, 1.10)
    # Kare: x -700..520, 16:9
    x0, x1 = -706, 506
    w = x1 - x0
    h = w * 9 / 16
    alt = 38
    k = z[round(1200 - alt - h):round(1200 - alt), 720 + x0:720 + x1]
    Y, G = k.shape[:2]
    yy, xx = np.mgrid[0:Y, 0:G].astype(np.float32)
    kose = np.hypot((xx / G - 0.52), (yy / Y - 0.5) * 0.85)
    v = (np.clip((kose - 0.33) / 0.36, 0, 1) ** 1.4)[..., None]
    return kart_yaz(k * (1 - 0.5 * v) + np.float32([0.16, 0.03, 0.07]) * 0.35 * v)


def dalga(X, evre, b): return 9 * np.sin(X / 62 + evre) + 5 * np.sin(X / 27 + evre * 2.3) + 4 * np.sin(X / 111 - evre) + b


def su(z, X, Yk, on=False):
    """Zindana dolan su. Arka yüzey önce, yarı saydam ön dalga ön plandan sonra çizilir."""
    if not on:
        ust = dalga(X, 0.4, 232)
        m = np.clip(ust - Yk, 0, 1)
        der = np.clip((ust - Yk) / 200, 0, 1)
        renk = np.float32([0.90, 0.72, 0.30]) * (1 - der[..., None]) + np.float32([0.58, 0.27, 0.10]) * der[..., None]
        # Kırılma: altı hafif kaymış görüntü
        kay = cv2.remap(z.astype(np.float32), (X + 720 + 7 * np.sin(Yk / 13)).astype(np.float32), (1200 - Yk).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
        s = kay * 0.40 + renk * 0.62
        kaus = np.clip(np.sin(X / 34 + 2.2 * np.sin(Yk / 26 + X / 90)) * np.sin(Yk / 12 + 1.8 * np.sin(X / 48)) - 0.55, 0, 1) * 1.6
        s = ekran(s, (kaus * 0.45 * np.exp(-der * 1.4))[..., None] * np.float32([1.0, 1.0, 0.8]))
        s = ekran(s, (np.exp(-((X + 90) / 260) ** 2) * (1 - der) * 0.30)[..., None] * np.float32([1.0, 0.95, 0.85]))
        kenar = np.exp(-((ust - Yk - 4) / 4.5) ** 2) + 0.45 * np.exp(-((ust - Yk - 20) / 3) ** 2) * (np.sin(X / 45) > -0.1)
        s = ekran(s, (kenar * 0.95)[..., None] * np.float32([1.0, 0.98, 0.88]))
        return z * (1 - m[..., None]) + s * m[..., None]
    ust = dalga(X, 2.6, 116)
    m = np.clip(ust - Yk, 0, 1) * 0.72
    der = np.clip((ust - Yk) / 120, 0, 1)
    renk = np.float32([0.90, 0.66, 0.24]) * (1 - der[..., None]) + np.float32([0.54, 0.22, 0.09]) * der[..., None]
    renk = ekran(renk, (np.exp(-((ust - Yk - 4) / 5) ** 2))[..., None] * np.float32([1.0, 0.98, 0.9]))
    z = z * (1 - m[..., None]) + renk * m[..., None]
    rs = np.random.RandomState(3)
    for _ in range(26):          # kabarcıklar
        x, y, r = rs.uniform(-690, 500), rs.uniform(48, 205), rs.uniform(4, 11)
        d = np.hypot(X - x, Yk - y)
        z = ekran(z, (0.75 * np.exp(-((d - r) / 1.7) ** 2) + 0.9 * np.exp(-(np.hypot(X - x + r * 0.35, Yk - y - r * 0.35) / (r * 0.28)) ** 2) + 0.12 * (d < r))[..., None] * np.float32([1.0, 1.0, 0.92]))
    return z


def fiskirma(z, X, Yk):
    """Borudan suya inen gürül gürül su: ağızdan ayrılıp yere doğru genişler."""
    x0, y0, y1 = -428, 578, 205
    t_ = np.clip((y0 - Yk) / (y0 - y1), 0, 1.2)
    orta = x0 + 66 * t_ ** 0.75
    yari = 37 + 30 * t_ + 3 * np.sin(Yk / 17)
    u = (X - orta) / yari
    m = np.clip((1 - np.abs(u)) * 9, 0, 1) * (Yk < y0 + 6 - 16 * u * u) * (Yk > y1 - 30)
    tel = 0.5 + 0.30 * np.sin(u * 11 + 1.2 * np.sin(t_ * 7 + u * 3)) + 0.20 * np.sin(u * 23 + t_ * 9)
    renk = np.float32([0.86, 0.62, 0.30]) * (1 - tel[..., None]) + np.float32([1.0, 0.95, 0.78]) * tel[..., None]
    renk = ekran(renk, (np.exp(-((u + 0.45) / 0.13) ** 2) * 0.9)[..., None] * np.float32([1, 1, 0.96]))
    renk = renk * (1 - 0.35 * np.clip(np.abs(u) - 0.55, 0, 1)[..., None] / 0.45)
    a = cv2.GaussianBlur((m * 0.93).astype(np.float32), (0, 0), 0.8)[..., None]
    z = z * (1 - a) + renk * a
    rs = np.random.RandomState(8)
    xs = x0 + 58
    for _ in range(80):          # çarpma köpüğü ve sıçrayan damlalar
        a_ = rs.uniform(0.05, math.pi - 0.05)
        q = abs(rs.normal(0, 58)) + 14
        x, y, r = xs + math.cos(a_) * q * 1.35, 226 + math.sin(a_) * q * 0.72, max(3.5, rs.uniform(9, 24) * math.exp(-q / 90))
        d = np.hypot(X - x, Yk - y) / r
        g = np.clip((1 - d) * r / 1.6, 0, 1)[..., None]
        ic = np.float32([1.0, 0.95, 0.82]) * (0.86 + 0.14 * np.clip((Yk - y) / r + 0.4, 0, 1))[..., None]
        z = z * (1 - g * 0.92) + ic * g * 0.92
    return z


# ---------------------------------------------------------------- denetim sayfası
def sayfa(yol):
    zemin = ((74, 26, 46), (214, 236, 250))
    en, h1, h2 = 6 * 276 + 20, 276, 116
    blok = 2 * h1 + h2 + 40
    S = np.zeros((2 * blok + 472, en, 3), np.float32)
    for z, renk in enumerate(zemin):
        y0 = z * blok
        S[y0:y0 + blok] = np.float32(renk) / 255
        for i, ad in enumerate(ADLAR):
            im = oku(os.path.join(UI, ad + ".png")).astype(np.float32) / 255
            y, x = y0 + 10 + i // 6 * h1, 20 + i % 6 * 276
            S[y:y + 256, x:x + 256] = ust_uste(S[y:y + 256, x:x + 256], im)
            p = np.dstack([im[..., :3] * im[..., 3:], im[..., 3]])
            k = cv2.resize(p, (96, 96), interpolation=cv2.INTER_AREA)
            y, x = y0 + 2 * h1 + 14, 20 + i * 138
            S[y:y + 96, x:x + 96] = S[y:y + 96, x:x + 96] * (1 - k[..., 3:]) + k[..., :3]
    S[2 * blok:] = np.float32((74, 26, 46)) / 255
    for i, ad in enumerate(("kart_firlat", "kart_kurtarma")):
        im = cv2.imread(os.path.join(UI, ad + ".png")).astype(np.float32) / 255
        S[2 * blok + 20:2 * blok + 452, 30 + i * 800:798 + i * 800] = im
    cv2.imwrite(yol, (S * 255 + 0.5).astype(np.uint8))


def main():
    arg = sys.argv[1:]
    if arg[:1] == ["--doku"]:
        return dokular()
    if arg[:1] == ["--sayfa"]:
        return sayfa(arg[1])
    for ad in ADLAR + ["kart_firlat", "kart_kurtarma"]:
        if arg and ad not in arg:
            continue
        im = globals()[ad]() if ad.startswith("kart") else simge(ad)
        cv2.imwrite(os.path.join(UI, ad + ".png"), im)
        print(ad, im.shape)


if __name__ == "__main__":
    main()
