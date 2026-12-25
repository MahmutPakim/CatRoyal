#!/usr/bin/env python3
"""
Kral kediyi eklemli karakter için parçalarına ayırır.

Kaynaklar (referans/): kral_durus.jpg (kolları açık ana duruş) ve kral_halleri.jpg (gülen ve üzgün yüz, açık pati,
yumruk; "cheering with both arms raised high, eyes closed happily, big open smile" ile "sad and disappointed, ears
drooping, holding his paws together" tarifleriyle, yeşil zeminde üretildi). Her parçanın başka parçanın altında kalan yeri tamamlanır; böylece eklem oynayınca boşluk
görünmez. Çıktı: Resources/Gorseller/ui/kral_parcalar.png (tek doku) ve yanında kral_parcalar.json (parçaların dokudaki
dikdörtgeni ve iskelet uzayındaki yeri).

İskelet uzayı: ana görselin pikselleri * OLCEK, y aşağı. Kullanım: python3 Araclar/GorselUret/kral_parcala.py
"""
import json
from pathlib import Path

import cv2
import numpy as np
from scipy import ndimage as nd

KOK = Path(__file__).resolve().parents[2]
REFERANS = KOK / "Araclar/GorselUret/referans"
UI = KOK / "Unity/Assets/Resources/Gorseller/ui"
K = 2048 / 1932          # çokgenler 1932'lik önizlemede ölçüldü
OLCEK = 0.72
ATLAS, BOY = 2048, 1024


def yesil_sil(yol):
    """Yeşil zemini siler: (BGR 0-1, alfa 0-1); kenardaki yeşil yansıma alınır."""
    im = cv2.imread(str(yol)).astype(np.float32) / 255
    b, g, r = im[..., 0], im[..., 1], im[..., 2]
    fark = g - np.maximum(r, b)
    a = np.clip(1 - (fark - 0.12) / 0.55, 0, 1)
    # Gövdenin içindeki yeşil gözler saydamlaşmasın: zemine değmeyen delikler dolar.
    zemin = fark > 0.35
    et, _ = nd.label(zemin)
    kenar = np.unique(np.concatenate([et[0], et[-1], et[:, 0], et[:, -1]]))
    buyuk = nd.sum(zemin, et, np.arange(et.max() + 1))
    dis = np.isin(et, kenar[kenar > 0])
    yakin = nd.binary_dilation(dis, iterations=6)
    a = np.where(yakin, a, 1.0)
    et2, n2 = nd.label(a > 0.5)
    boy = nd.sum(a > 0.5, et2, range(1, n2 + 1))
    tut = np.isin(et2, [i + 1 for i, s in enumerate(boy) if s > 60000])
    a *= nd.binary_dilation(tut, iterations=2)
    band = nd.binary_dilation(a < 0.98, iterations=3)
    im[..., 1] = np.where(band, np.minimum(g, np.maximum(r, b) * 0.98), g)
    # Kenar pikselinin rengi içerideki komşusundan gelir (yeşil saçak kalmaz).
    ic = a > 0.97
    yx = nd.distance_transform_edt(~ic, return_distances=False, return_indices=True)
    im = np.where((a < 0.97)[..., None], im[yx[0], yx[1]], im)
    return im, a.astype(np.float32)


def cokgen(noktalar, yumusak=1.2, boyut=2048):
    m = np.zeros((boyut, boyut), np.uint8)
    cv2.fillPoly(m, [np.round(np.array(noktalar, float) * K * 16).astype(np.int32)], 255, cv2.LINE_AA, 4)
    m = m.astype(np.float32) / 255
    return cv2.GaussianBlur(m, (0, 0), yumusak) if yumusak > 0 else m


def egri(noktalar, adim=14):
    """Kapalı Catmull-Rom eğrisi: köşeli çokgen yerine yumuşak kontur."""
    p = np.array(noktalar, float)
    n = len(p)
    cikti = []
    for i in range(n):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % n], p[(i + 2) % n]
        for t in np.linspace(0, 1, adim, endpoint=False):
            cikti.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return cikti


def yay(renk, bilinen, gerekli, doku=0.010, tohum=1, yumusak=9):
    """Bilinen bölgenin rengini gerekli bölgeye yayar: çok ölçekli bulanık dolgu + hafif kumaş/kürk grenı."""
    ys, xs = np.where(gerekli)
    if len(ys) == 0:
        return renk
    p = 260
    k = np.s_[max(0, ys.min() - p):ys.max() + p, max(0, xs.min() - p):xs.max() + p]
    rk, bil, ger = renk[k], bilinen[k].astype(np.float32), gerekli[k]

    def bulanik(im, s):
        if s < 12:
            return cv2.GaussianBlur(im, (0, 0), s)
        kucuk = cv2.resize(im, None, fx=0.25, fy=0.25, interpolation=cv2.INTER_AREA)
        return cv2.resize(cv2.GaussianBlur(kucuk, (0, 0), s / 4), (im.shape[1], im.shape[0]), interpolation=cv2.INTER_LINEAR)
    toplam = np.zeros_like(rk)
    agirlik = np.zeros(bil.shape, np.float32)
    for s in (4, 10, 24, 60, 140):
        w = bulanik(bil, s)
        c = bulanik(rk * bil[..., None], s)
        pay = np.clip(1 - agirlik, 0, 1) * np.clip(w * 6, 0, 1)
        toplam += c / np.maximum(w, 1e-5)[..., None] * pay[..., None]
        agirlik += pay
    dolgu = toplam / np.maximum(agirlik, 1e-4)[..., None]
    rng = np.random.default_rng(tohum)
    g = cv2.GaussianBlur(rng.normal(size=bil.shape).astype(np.float32), (0, 0), 1.6)
    dolgu = dolgu * (1 + (g / g.std() * doku))[..., None]
    gecis = cv2.GaussianBlur(bil, (0, 0), yumusak)
    gecis = np.where(bil > 0.5, np.clip((gecis - 0.5) * 2, 0, 1), 0)[..., None]
    sonuc = renk.copy()
    sonuc[k] = np.where((ger | (bil > 0.5))[..., None], rk * gecis + dolgu * (1 - gecis), rk)
    return sonuc


def birlestir(im, r, gor, ek):
    """Görünen yerde özgün piksel, ek yere komşu 9 piksellik şeritte ve ekte tamamlanmış renk (dikiş izi kalmaz)."""
    ic = nd.binary_erosion(gor, iterations=1) & ~nd.binary_dilation(ek & ~gor, iterations=9)
    return np.where(ic[..., None], im, r)


class Kutu:
    parcalar = {}

    @classmethod
    def ekle(cls, ad, renk, alfa, olcek=OLCEK):
        ys, xs = np.where(alfa > 0.02)
        x0, x1, y0, y1 = xs.min() - 3, xs.max() + 4, ys.min() - 3, ys.max() + 4
        x0, y0 = max(0, x0), max(0, y0)
        r, a = renk[y0:y1, x0:x1], alfa[y0:y1, x0:x1]
        w, h = int(round((x1 - x0) * olcek)), int(round((y1 - y0) * olcek))
        on = cv2.resize(r * a[..., None], (w, h), interpolation=cv2.INTER_AREA)
        a2 = cv2.resize(a, (w, h), interpolation=cv2.INTER_AREA)
        r2 = on / np.maximum(a2, 1e-4)[..., None]
        cls.parcalar[ad] = (np.clip(r2, 0, 1), np.clip(a2, 0, 1), x0 * olcek, y0 * olcek)


def main():
    im, a = yesil_sil(REFERANS / "kral_durus.jpg")
    hal, hal_a = yesil_sil(REFERANS / "kral_halleri.jpg")
    H = 2048
    yy, xx = np.mgrid[0:H, 0:H].astype(np.float32)
    lab = cv2.cvtColor(im, cv2.COLOR_BGR2LAB)
    dolu = a > 0.5

    def esit(p, **k):
        """Çokgenin aynadaki eşi (karakter x = 965.5'e göre bakışık)."""
        return [(1931 - x, y) for x, y in p]

    # ------------------------------------------------------------ Taç
    tac = cokgen([(850, 255), (1082, 255), (1082, 330), (1052, 418), (1040, 431), (965, 434), (890, 431), (878, 418), (850, 330)], 1.0)
    Kutu.ekle("tac", im, a * tac)

    # ------------------------------------------------------------ Kafa (kulaksız, yüzsüz)
    cene = [(640, 770), (662, 806), (700, 846), (752, 886), (812, 912), (880, 929), (965, 935),
            (1050, 929), (1118, 912), (1180, 886), (1232, 846), (1268, 806), (1292, 770)]
    kafa_cok = [(560, 600), (560, 770)] + cene + [(1372, 770), (1372, 600), (1226, 548), (1190, 500), (1130, 452), (1062, 424),
                (965, 416), (868, 424), (802, 452), (742, 500), (706, 548)]
    kafa = cokgen(kafa_cok, 2.2)
    # Çene altındaki gri yaka kafaya girmesin: krem kürk sarıdır, yaka nötr gridir.
    gri = (lab[..., 2] < 6.5) & (np.abs(lab[..., 1]) < 9) & (yy > 760 * K) & (lab[..., 0] < 84)
    gri = nd.binary_opening(gri, iterations=2)
    gri &= ~((xx > 700 * K) & (xx < 1230 * K) & (yy < 850 * K))
    kafa_a = a * kafa
    kafa_a = np.where(yy < 445 * K, np.maximum(kafa_a, kafa * (yy > 414 * K)), kafa_a)
    kafa_a *= 1 - cv2.GaussianBlur(gri.astype(np.float32), (0, 0), 1.2)

    goz = []
    for cx in (850, 1083):
        goz.append(((xx / K - cx) / 80) ** 2 + ((yy / K - 610) / 80) ** 2 < 1)
    kas_l = cokgen(egri([(818, 520), (826, 500), (850, 487), (880, 486), (894, 497), (890, 508), (866, 511), (840, 522), (824, 526)]), 1.5)
    kas_r = cokgen(egri(esit([(818, 520), (826, 500), (850, 487), (880, 486), (894, 497), (890, 508), (866, 511), (840, 522), (824, 526)])), 1.5)
    kas = (kas_l + kas_r) > 0.02
    agiz = cokgen(egri([(872, 722), (905, 742), (965, 728), (1025, 742), (1060, 722), (1056, 756), (1015, 792), (965, 804), (916, 792), (876, 756)]), 0) > 0.5
    tac_alti = (tac > 0.02) & (yy > 405 * K)
    eksik = goz[0] | goz[1] | nd.binary_dilation(kas, iterations=9) | agiz | tac_alti
    kafa_renk = yay(im, dolu & (kafa > 0.6) & ~eksik & ~gri, eksik, 0.006, 2, 7)
    # Göz delikleri: göz akı, iris ve kapaklar kafanın arkasında durur, kenarı kafanın kendi göz çizgisi keser.
    delik = [(853, 562.5), (880, 566.5), (897, 580), (907, 598), (910.5, 620), (908, 642), (898, 660), (880, 671), (850, 674.5),
             (825, 669), (807, 656), (797, 638), (794.5, 620), (799, 598), (811, 580), (828, 568)]
    delik_a = cokgen(egri(delik), 0.8) + cokgen(egri(esit(delik)), 0.8)
    goz_yer = cv2.GaussianBlur((goz[0] | goz[1]).astype(np.float32), (0, 0), 3)[..., None]
    kafa_acik = im * goz_yer + kafa_renk * (1 - goz_yer)
    Kutu.ekle("kafa", kafa_acik, kafa_a * (1 - np.clip(delik_a, 0, 1)))

    # Göz akı: üstte kapağın gölgesi, altta ve kenarda hafif gri.
    gx, gy = (xx / K - 852) / 62, (yy / K - 618) / 61
    isik = 0.985 - 0.10 * np.clip(gx ** 2 + gy ** 2, 0, 1) ** 1.5 - 0.20 * np.clip((-gy - 0.55) / 0.45, 0, 1)
    ak = np.stack([isik, isik * 0.985, isik * 0.975], -1).astype(np.float32)
    Kutu.ekle("goz_aki", ak, np.clip((1 - np.sqrt(gx ** 2 + gy ** 2)) * 60, 0, 1))

    # Kapaklar kapalı yerlerinde çizilir (ten rengi kafayla birebir tutar); açıkken kafanın arkasına kayar.
    kirpik = (0.24, 0.10, 0.09)

    def serit(noktalar, kalinlik, renk, taban, al, bulanik=0.9):
        m = np.zeros((H, H), np.uint8)
        cv2.polylines(m, [np.round(np.array(noktalar) * K * 16).astype(np.int32)], False, 255, int(round(kalinlik * K)), cv2.LINE_AA, 4)
        m = cv2.GaussianBlur(m.astype(np.float32) / 255, (0, 0), bulanik)
        return taban * (1 - m[..., None]) + np.array(renk, np.float32)[::-1] * m[..., None], np.maximum(al, m)
    u = np.linspace(-1, 1, 41)
    alt_yay = [(852 + 70 * q, 664 - 30 * q * q) for q in u]
    ust_al = cokgen([(782, 536), (922, 536)] + alt_yay[::-1], 1.0)
    # Gözü örten ten kafanın kendi tamamlanmış teni: kapanınca çevresiyle aynı tonda kalır, yalnız kirpiğe doğru gölgelenir.
    golgeli = kafa_renk * (1 - 0.07 * np.clip((yy / K - 610) / 50, 0, 1))[..., None]
    r, al = serit(alt_yay, 9, kirpik, golgeli, ust_al)
    Kutu.ekle("kapak_ust", r, al)
    ust_yay = [(852 + 70 * q, 634 + 26 * q * q) for q in u]
    alt_al = cokgen([(782, 700), (922, 700)] + ust_yay[::-1], 1.0)
    r, al = serit(ust_yay, 3.5, (0.80, 0.55, 0.42), kafa_renk * 0.98, alt_al, 1.6)
    Kutu.ekle("kapak_alt", r, al)

    # Gülen göz: göz çizgisi silinmiş ten üstünde kaynaktaki yay.
    for ad, km, hm in (("goz_mutlu_sol", 852, 428), ("goz_mutlu_sag", 1079, 602)):
        o = 1.46
        M = np.array([[1 / o, 0, (hm - km / o) * K], [0, 1 / o, (725 - 622 / o) * K]], np.float32)
        w = cv2.warpAffine(hal, M, (H, H), flags=cv2.INTER_CUBIC | cv2.WARP_INVERSE_MAP)
        koyu = np.clip((0.52 - w[..., 1]) / 0.22, 0, 1) * (np.hypot(xx / K - km, yy / K - 622) < 76)
        s = np.sqrt(((xx / K - km) / 80) ** 2 + ((yy / K - 613) / 78) ** 2)
        m = np.clip((1 - s) / 0.13, 0, 1)
        Kutu.ekle(ad, kafa_renk * (1 - koyu[..., None]) + w * koyu[..., None], (m * m * (3 - 2 * m)).astype(np.float32))
    Kutu.ekle("kas_sol", im, a * kas_l)
    Kutu.ekle("kas_sag", im, a * kas_r)

    # ------------------------------------------------------------ Kulaklar (kafanın arkasında; dipleri içeri uzar)
    kulak = [(690, 350), (760, 345), (860, 400), (900, 430), (880, 480), (800, 560), (735, 590), (694, 575), (680, 450)]
    for ad, p in (("kulak_sol", kulak), ("kulak_sag", esit(kulak))):
        m = cokgen(p, 6)
        Kutu.ekle(ad, kafa_renk, a * m * (1 - tac))

    # ------------------------------------------------------------ Göz: iris (parlamasıyla)
    icx, icy, ir = 864 * K, 622 * K, 50.5 * K
    d = np.sqrt((xx - icx) ** 2 / (45.5 / 50.5) ** 2 + (yy - icy) ** 2)
    Kutu.ekle("iris", im, np.clip(ir - d + 0.5, 0, 1))

    # ------------------------------------------------------------ Ağızlar (yamalar; burnun altından çeneye)
    def yama(kaynak, k_a, merkez, olcek, ad, rx=112, ry=66, cy=764):
        # kaynaktaki 'merkez' (burun ucu) ana görseldeki burun ucuna (965, 702) gelir.
        M = np.array([[1 / olcek, 0, merkez[0] * K - 965 * K / olcek], [0, 1 / olcek, merkez[1] * K - 702 * K / olcek]], np.float32)
        r = cv2.warpAffine(kaynak, M, (H, H), flags=cv2.INTER_CUBIC | cv2.WARP_INVERSE_MAP)
        ox, oy = (xx / K - 965) / rx, (yy / K - cy) / ry
        d = np.sqrt(ox ** 2 + oy ** 2)
        m = np.clip((1 - d) / 0.24, 0, 1)
        m = m * m * (3 - 2 * m)
        m *= np.clip((yy / K - 704) / 10, 0, 1)
        halka = (d > 0.8) & (d < 1.0) & (yy / K > 715)
        fark = np.median(kafa_renk[halka], 0) - np.median(r[halka], 0)
        r = np.clip(r + fark, 0, 1)
        Kutu.ekle(ad, r, m.astype(np.float32))
        return r, m

    yama(im, a, (965, 702), 1.0, "agiz_gulen")
    yama(hal, hal_a, (514, 777), 1.40, "agiz_kahkaha", 118, 78, 776)
    uz_r, uz_m = yama(hal, hal_a, (1417, 828), 1.40, "agiz_uzgun", 104, 62, 762)

    # Küçük kapalı gülümseme ve korku ağzı: üzgün yüzün ağzı silinir, üstüne yenisi çizilir.
    cizgi = cokgen(egri([(900, 738), (965, 712), (1032, 738), (1030, 775), (965, 752), (902, 775)]), 0) > 0.5
    temiz = yay(kafa_renk, (kafa > 0.6) & ~cizgi & ~agiz, cizgi | agiz, 0.012, 5, 7)

    def ciz(noktalar, kalinlik, renk, taban, bulanik=1.0):
        m = np.zeros((H, H), np.uint8)
        cv2.polylines(m, [np.round(np.array(noktalar) * K * 16).astype(np.int32)], False, 255, int(kalinlik * K), cv2.LINE_AA, 4)
        m = cv2.GaussianBlur(m.astype(np.float32) / 255, (0, 0), bulanik)[..., None]
        return taban * (1 - m) + np.array(renk, np.float32)[::-1] * m

    t = np.linspace(0, np.pi, 40)
    kahve = (0.45, 0.22, 0.17)
    kapali = temiz.copy()
    golge = [(965 - 34 + 34 * np.cos(np.pi - u), 722 + 21 * np.sin(u)) for u in t], [(965 + 34 - 34 * np.cos(u), 722 + 21 * np.sin(u)) for u in t]
    for g in golge:
        kapali = ciz([(x, y + 4) for x, y in g], 9, (0.80, 0.66, 0.56), kapali, 5)
    for g in golge:
        kapali = ciz(g, 5, kahve, kapali, 1.1)
    kapali = ciz([(965, 702), (965, 723)], 4, kahve, kapali, 1.1)
    ox, oy = (xx / K - 965) / 104, (yy / K - 760) / 60
    m = np.clip((1 - np.sqrt(ox ** 2 + oy ** 2)) / 0.24, 0, 1)
    m = (m * m * (3 - 2 * m) * np.clip((yy / K - 704) / 8, 0, 1)).astype(np.float32)
    Kutu.ekle("agiz_kapali", kapali, m)

    korku = temiz.copy()
    korku = ciz([(965, 702), (965, 724)], 4, kahve, korku, 1.1)

    def oval(cx, cy, rx, ry, renk, taban, yumusak=1.4):
        s = np.sqrt(((xx / K - cx) / rx) ** 2 + ((yy / K - cy) / ry) ** 2)
        q = np.clip((1 - s) * min(rx, ry) * K / yumusak + 0.5, 0, 1)[..., None]
        return taban * (1 - q) + np.array(renk, np.float32)[::-1] * q
    korku = oval(965, 760, 41, 41, (0.78, 0.62, 0.52), korku, 9)
    korku = oval(965, 757, 34, 35, (0.74, 0.36, 0.34), korku)
    korku = oval(965, 757, 30, 31, (0.27, 0.05, 0.07), korku)
    dil = oval(965, 786, 22, 15, (0.87, 0.42, 0.44), korku, 3)
    ici = (((xx / K - 965) / 29) ** 2 + ((yy / K - 757) / 30) ** 2 < 1)[..., None]
    korku = np.where(ici, dil, korku)
    for yon in (-1, 1):
        ucgen = cokgen([(965 + yon * 21, 733), (965 + yon * 9, 728), (965 + yon * 14, 743)], 0.9)[..., None]
        korku = korku * (1 - ucgen) + np.array([0.93, 0.97, 1.0]) * ucgen
    Kutu.ekle("agiz_korku", korku.astype(np.float32), m)

    # ------------------------------------------------------------ Yaka (kafanın altında kalan yeri dolar)
    yaka_cok = [(615, 800), (650, 780), (720, 800), (965, 860), (1210, 800), (1282, 780), (1316, 800), (1318, 870), (1300, 935),
                (1225, 975), (1170, 1005), (1130, 985), (1075, 975), (1040, 1002), (1000, 1010), (972, 990), (965, 960), (958, 990),
                (930, 1010), (890, 1002), (856, 975), (800, 985), (760, 1005), (706, 975), (632, 935), (613, 870)]
    yaka_cok = cokgen(yaka_cok, 1.0)
    notr = (np.abs(lab[..., 1]) < 11) & (lab[..., 2] < 8) & (lab[..., 2] > -22) & dolu & (yy > 770 * K)
    yaka_gor = notr & (yaka_cok > 0.5) & (kafa_a < 0.4)
    yaka_gor = nd.binary_fill_holes(nd.binary_closing(nd.binary_opening(yaka_gor, iterations=2), iterations=5))
    et, n = nd.label(yaka_gor)
    boy = nd.sum(yaka_gor, et, range(1, n + 1))
    yaka_gor = np.isin(et, [i + 1 for i, s in enumerate(boy) if s > 9000])
    alt = (kafa_a > 0.2) & (cokgen([(640, 790), (965, 850), (1292, 790), (1262, 850), (1180, 905), (1080, 950), (965, 962), (852, 950), (752, 905), (670, 850)], 0) > 0.5)
    # Üst kenar düz çizgi değil, iki uç arasında sarkan tüylü bir yaydır: kafa kalkınca yakanın içi görünür.
    dalga = 5.0 * np.abs(np.sin(xx / K * 0.105)) + 3.0 * np.abs(np.sin(xx / K * 0.047 + 1.3))
    alt &= yy / K > 786 + 78 * (1 - ((xx / K - 965) / 318) ** 2) - dalga
    # İç yüz, görünen kürkün kenardan aynalanmış ve gölgede kalmış hâlidir (düz gri dolgu yama gibi duruyordu).
    ic = nd.binary_erosion(yaka_gor, iterations=4)
    uzak, (ny, nx) = nd.distance_transform_edt(~ic, return_indices=True)
    sy, sx = yy.astype(int), xx.astype(int)
    ay, ax = np.clip(ny + (ny - sy) * 9 // 10, 0, im.shape[0] - 1), np.clip(nx + (nx - sx) * 9 // 10, 0, im.shape[1] - 1)
    tutar = ic[ay, ax][..., None]
    aynali = np.where(tutar, im[ay, ax], im[ny, nx])
    aynali = cv2.GaussianBlur(aynali.astype(np.float32), (0, 0), 1.6)
    koyu = (0.74 - 0.34 * np.clip(uzak / (46 * K), 0, 1))[..., None] * np.array([0.98, 0.93, 1.0])
    yaka_renk = np.where(alt[..., None] & ~yaka_gor[..., None], aynali * koyu, im)
    yaka_a = cv2.GaussianBlur((yaka_gor | alt).astype(np.float32), (0, 0), 1.1)
    Kutu.ekle("yaka", yaka_renk.astype(np.float32), np.minimum(yaka_a, np.where(alt, 1, a)))

    # ------------------------------------------------------------ Kollar
    apolet = [(548, 900), (575, 885), (640, 872), (668, 900), (665, 935), (700, 962), (690, 976), (640, 978), (585, 955), (556, 925)]
    ust = [(560, 930), (640, 960), (694, 978), (694, 1040), (672, 1130), (655, 1160), (612, 1168), (598, 1140), (560, 1075), (528, 1040), (508, 1010), (515, 975)]
    on = [(520, 1030), (538, 1048), (568, 1090), (602, 1150), (606, 1170), (530, 1206), (517, 1220), (497, 1216), (422, 1104), (430, 1086), (450, 1084), (470, 1072)]
    el = [(340, 1230), (375, 1140), (418, 1106), (440, 1120), (500, 1212), (470, 1235), (400, 1275), (350, 1262)]

    def renkle(p, ek, tohum, kaynak=im, maske=None, eklem=()):
        """p: görünen çokgen, ek: başka parçanın altına uzanan tamamlanmış şekil."""
        gor = (cokgen(p, 0) > 0.5) & dolu
        if maske is not None:
            gor &= maske
        tum = cokgen(ek, 1.2)
        yuvar = np.zeros_like(a)
        for ex, ey, er in eklem:
            yuvar = np.maximum(yuvar, np.clip((er * K - np.hypot(xx - ex * K, yy - ey * K)) / 2 + 0.5, 0, 1))
        gerek = (tum > 0.01) | (yuvar > 0) | nd.binary_dilation(gor, iterations=6)
        r = yay(kaynak, nd.binary_erosion(gor, iterations=2), gerek, 0.012, tohum, 3)
        return birlestir(im, r, gor, gerek), np.maximum(a * tum, yuvar)

    mor = lab[..., 2] < -12
    altin_ap = lab[..., 2] > 12
    for yon, ayna in (("sol", lambda p: p), ("sag", esit)):
        r, al = renkle(ayna(ust), ayna(egri([(536, 948), (600, 915), (668, 930), (712, 990), (708, 1070), (682, 1150), (640, 1172), (600, 1162),
                                            (566, 1092), (528, 1046), (507, 1008), (516, 970)])), 11, maske=mor,
                       eklem=[ayna([(616, 1112)])[0] + (50,), ayna([(622, 985)])[0] + (56,)])
        # Kaynakta gizli kalan uçlardaki sivri köşeler yuvarlanır: kol kalkınca dirsek ucu açıkta kalıyor.
        yumusak = cv2.GaussianBlur(np.minimum(al, 1).astype(np.float32), (0, 0), 9)
        Kutu.ekle("ust_kol_" + yon, r, np.clip((yumusak - 0.5) * 9 + 0.5, 0, 1))
        r, al = renkle(ayna(on), ayna([(520, 1035), (572, 1098), (601, 1158), (566, 1184), (533, 1206), (526, 1217), (512, 1221), (499, 1214),
                                           (463, 1158), (425, 1104), (425, 1093), (432, 1085), (450, 1082), (466, 1071)]), 13,
                       eklem=[ayna([(565, 1097)])[0] + (74,)])
        Kutu.ekle("on_kol_" + yon, r, al)
        r, al = renkle(ayna(el), ayna(egri([(350, 1225), (374, 1145), (418, 1106), (462, 1106), (512, 1150), (518, 1195), (486, 1228), (440, 1240), (398, 1262), (352, 1262)])), 17,
                       maske=~mor, eklem=[ayna([(470, 1158)])[0] + (44,)])
        Kutu.ekle("el_" + yon, r, a * np.maximum(cokgen(ayna(el), 0.8), al))
        ap = cokgen(ayna(apolet), 0.8)
        apm = nd.binary_closing(altin_ap & (ap > 0.4) & dolu & (yaka_a < 0.3), iterations=9)
        apm = nd.binary_opening(nd.binary_fill_holes(apm), iterations=5)
        ek = cokgen(ayna(egri([(600, 878), (650, 860), (720, 900), (735, 950), (700, 976), (640, 950)])), 0) > 0.5
        ek &= yaka_a > 0.2
        r = birlestir(im, yay(im, nd.binary_erosion(apm, iterations=4), ek | apm, 0.006, 41, 3), apm, ek)
        Kutu.ekle("apolet_" + yon, r, a * cv2.GaussianBlur((apm | ek).astype(np.float32), (0, 0), 1.0))

    # Açık pati ve yumruk öteki görselden; ana duruşun ölçeğine büyütülür.
    pati = cokgen([(80, 725), (212, 725), (220, 800), (204, 800), (176, 816), (138, 846), (126, 858), (80, 850)], 0.9)
    disk = np.hypot(*np.mgrid[-7:8, -7:8]) <= 7
    pati = nd.binary_opening(hal_a * pati > 0.5, structure=disk)
    pyx = nd.distance_transform_edt(~nd.binary_erosion(pati, iterations=4), return_distances=False, return_indices=True)
    Kutu.ekle("pati", hal[pyx[0], pyx[1]], np.clip((cv2.GaussianBlur(pati.astype(np.float32), (0, 0), 2.4) - 0.56) * 3.2 + 0.5, 0, 1), OLCEK * 1.46)
    yumruk = cokgen(egri([(1264, 1130), (1290, 1110), (1330, 1108), (1356, 1130), (1360, 1165), (1345, 1205), (1310, 1216), (1280, 1195), (1262, 1165)]), 0.9)
    hlab = cv2.cvtColor(hal, cv2.COLOR_BGR2LAB)
    krem_el = nd.binary_opening(nd.binary_fill_holes((yumruk > 0.3) & (hlab[..., 2] > 2)), iterations=4)
    Kutu.ekle("yumruk", hal, hal_a * yumruk * cv2.GaussianBlur(nd.binary_erosion(krem_el, iterations=1).astype(np.float32), (0, 0), 1.0), OLCEK * 1.46)

    # ------------------------------------------------------------ Gövde
    govde_gor = [(700, 975), (760, 950), (1170, 950), (1230, 975), (1238, 1040), (1262, 1150), (1276, 1200), (1274, 1290), (1300, 1345), (1310, 1385),
                 (1240, 1425), (1130, 1452), (1050, 1468), (1012, 1445), (965, 1360), (918, 1445), (882, 1468), (800, 1452), (690, 1425), (622, 1385), (632, 1345), (658, 1290), (656, 1200), (670, 1150), (694, 1040)]
    govde_tum = [(690, 940), (760, 900), (965, 890), (1170, 900), (1241, 940), (1255, 1000), (1267, 1110), (1272, 1200), (1274, 1290), (1300, 1345), (1310, 1385),
                 (1240, 1425), (1130, 1452), (1050, 1468), (1012, 1445), (965, 1360), (918, 1445), (882, 1468), (800, 1452), (690, 1425), (622, 1385), (632, 1345), (658, 1290), (659, 1200), (664, 1110), (676, 1000)]
    etek = cokgen(govde_tum, 0) > 0.5
    krem = (lab[..., 2] > 10) & (lab[..., 1] > 0) & (lab[..., 1] < 22) & (lab[..., 0] > 62)
    # Etek ucundaki altın şerit ile altındaki krem karın: altın daha sarıdır.
    altin = (lab[..., 2] > 38)
    dis = dolu & (yy > 1360 * K) & ~altin & ~(lab[..., 2] < -8)
    dis &= ~nd.binary_dilation(lab[..., 2] < -14, iterations=7)     # etek ile şerit arasındaki koyu dikiş
    dis &= np.abs(xx / K - 965.5) < 258
    dis = nd.binary_opening(dis, iterations=5)
    et, n = nd.label(dis)
    dis = np.isin(et, [i + 1 for i, s in enumerate(nd.sum(dis, et, range(1, n + 1))) if s > 5000])
    gri_kalinti = nd.binary_dilation(notr & (yy < 1012 * K) & (lab[..., 2] > -14), iterations=12) & ~(altin_ap)
    gor = (cokgen(govde_gor, 0) > 0.5) & dolu & ~nd.binary_dilation(yaka_a > 0.3, iterations=3) & ~dis & ~gri_kalinti
    for p in (ust, on):
        for q in (p, esit(p)):
            gor &= ~(cokgen(q, 0) > 0.5)
    kemer = (yy > 1210 * K)
    r = yay(im, nd.binary_erosion(gor, iterations=2) & mor & (yy > 960 * K), etek & ~gor, 0.012, 19, 3)
    boyun = cokgen(egri([(925, 900), (1005, 900), (1000, 965), (965, 1000), (930, 965)]), 3)[..., None]
    govde_renk = np.where(gor[..., None], im, r)
    # Yakanın V'sinden görünen boyun kürkü.
    v = np.zeros_like(gor)
    vk = (krem & (yy > 955 * K) & (yy < 985 * K) & (np.abs(xx / K - 965) < 14))
    kremli = np.median(im[vk], 0) if vk.any() else np.array([0.72, 0.82, 0.92])
    govde_renk = np.where((v | gor)[..., None], im, govde_renk * (1 - boyun) + kremli * boyun)
    kenar_golge = np.clip((np.abs(xx / K - 965.5) - 262) / 50, 0, 1) * (yy < 1200 * K)
    govde_renk = np.where(gor[..., None], govde_renk, govde_renk * (1 - 0.35 * kenar_golge[..., None]))
    ga = cokgen(govde_tum, 1.1) * np.where(yy > 1190 * K, a, 1)
    ga *= 1 - cv2.GaussianBlur((dis & etek).astype(np.float32), (0, 0), 1.0)
    kirmizi = (lab[..., 1] > 24) & (lab[..., 2] < 8) & (lab[..., 2] > -16) & (np.abs(xx / K - 965.5) > 285)
    ga *= 1 - cv2.GaussianBlur(nd.binary_dilation(kirmizi, iterations=2).astype(np.float32), (0, 0), 0.8)
    Kutu.ekle("govde", govde_renk.astype(np.float32), ga.astype(np.float32))

    # ------------------------------------------------------------ Bacaklar ve karın (eteğin altına uzanır)
    kuy_sinir = cokgen([(1160, 1700), (1180, 1580), (1207, 1530), (1225, 1470), (1245, 1420), (1250, 1380), (1600, 1300), (1600, 1700)], 0) > 0.5
    bacak_gor = dolu & dis & ~kuy_sinir & (xx > 680 * K) & (yy > 1400 * K)
    pel = (lab[..., 1] > 22) & (lab[..., 2] < 6)
    bacak_gor &= ~(nd.binary_dilation(pel, iterations=2) & ((xx < 706 * K) | (yy < 1440 * K)))
    bacak_gor = nd.binary_opening(bacak_gor, iterations=3)
    et, n = nd.label(bacak_gor)
    boy = nd.sum(bacak_gor, et, range(1, n + 1))
    bacak_gor = et == int(np.argmax(boy)) + 1
    bacak_gor = nd.binary_fill_holes(nd.binary_closing(bacak_gor, iterations=6)) & dolu
    ust_uz = cokgen([(700, 1330), (1231, 1330), (1244, 1430), (1200, 1475), (1000, 1480), (965, 1420), (930, 1480), (740, 1475), (688, 1430)], 0) > 0.5
    r = yay(im, nd.binary_erosion(bacak_gor, iterations=3), ust_uz | bacak_gor, 0.014, 23, 3)
    r = birlestir(im, r, bacak_gor, ust_uz)
    ba = np.maximum(cv2.GaussianBlur(bacak_gor.astype(np.float32), (0, 0), 1.0), cv2.GaussianBlur((ust_uz & (yy < 1470 * K)).astype(np.float32), (0, 0), 1.0))
    Kutu.ekle("bacak", r, np.where(yy > 1500 * K, np.minimum(ba, a), ba))

    # ------------------------------------------------------------ Kuyruk (dibi bacağın arkasına uzanır)
    kuyruk_gor = dolu & kuy_sinir & ~nd.binary_dilation(pel | (lab[..., 2] < 1.5) & (lab[..., 1] > 9), iterations=4)
    kuyruk_gor &= ~((xx > 1335 * K) & (xx < 1392 * K) & (yy > 1360 * K) & (yy < 1415 * K) & (lab[..., 1] > 13) & (lab[..., 2] < 16))
    kuyruk_gor = nd.binary_opening(kuyruk_gor, iterations=9)
    et, n = nd.label(kuyruk_gor)
    boy = nd.sum(kuyruk_gor, et, range(1, n + 1))
    kuyruk_gor = et == int(np.argmax(boy)) + 1
    dip = cokgen(egri([(1100, 1500), (1160, 1462), (1260, 1450), (1280, 1520), (1260, 1600), (1190, 1590), (1120, 1560)]), 0) > 0.5
    r = yay(im, nd.binary_erosion(kuyruk_gor, iterations=3), dip & ~kuyruk_gor, 0.014, 29, 3)
    r = birlestir(im, r, kuyruk_gor, dip)
    Kutu.ekle("kuyruk", r, cv2.GaussianBlur((kuyruk_gor | dip).astype(np.float32), (0, 0), 1.0))

    # ------------------------------------------------------------ Pelerin (sol yarısı aynalanır)
    pel_gor = dolu & (lab[..., 1] > 20) & (lab[..., 2] < 6) & (xx < 712 * K) & (yy > 1150 * K) & (lab[..., 2] > -22)
    pel_gor = nd.binary_opening(pel_gor & (lab[..., 1] > 28) & (lab[..., 2] > -14), iterations=8)
    sol = [(700, 940), (660, 960), (640, 1040), (616, 1168), (580, 1330), (533, 1500), (540, 1513), (620, 1508), (706, 1496), (840, 1488), (970, 1486), (970, 940)]
    tum = cokgen(sol, 0) > 0.5
    r = yay(im, nd.binary_erosion(pel_gor, iterations=6), tum, 0.010, 31, 3)
    r = birlestir(im, r, pel_gor, tum)
    r = r * (1 - 0.30 * np.clip((xx / K - 640) / 200, 0, 1))[..., None]
    pa = cokgen(sol, 1.0)
    orta = int(round(965.5 * K))
    r[:, orta:2 * orta] = r[:, orta - 1::-1][:, :orta]
    pa[:, orta:2 * orta] = pa[:, orta - 1::-1][:, :orta]
    Kutu.ekle("pelerin", r, pa)

    # ------------------------------------------------------------ Atlas: raflara yerleştir
    sira = sorted(Kutu.parcalar.items(), key=lambda t: -t[1][1].shape[0])
    bosluk = 10
    raf, atlas, kayit = [], np.zeros((BOY, ATLAS, 4), np.float32), {}
    alt = bosluk
    for ad, (r, al, x0, y0) in sira:
        h, w = al.shape
        yer = next((q for q in raf if q[2] >= h and q[0] + w + bosluk <= ATLAS), None)
        if yer is None:
            yer = [bosluk, alt, h]
            raf.append(yer)
            alt += h + bosluk
            assert alt <= BOY, ("atlas doldu", ad)
        x, y = yer[0], yer[1]
        yer[0] += w + bosluk
        atlas[y:y + h, x:x + w, :3] = r
        atlas[y:y + h, x:x + w, 3] = al
        kayit[ad] = dict(ad=ad, u=x, v=y, w=w, h=h, x=round(x0, 2), y=round(y0, 2))
    # Saydam piksellerin rengi en yakın dolu pikselden (süzmede koyu saçak olmasın).
    ic = atlas[..., 3] > 0.02
    ix = nd.distance_transform_edt(~ic, return_distances=False, return_indices=True)
    atlas[..., :3] = atlas[ix[0], ix[1], :3]
    cv2.imwrite(str(UI / "kral_parcalar.png"), np.round(np.clip(atlas, 0, 1) * 255).astype(np.uint8))
    cikti = dict(en=ATLAS, boy=BOY, olcek=OLCEK * K, parcalar=list(kayit.values()))
    (UI / "kral_parcalar.json").write_text(json.dumps(cikti, indent=1), encoding="utf-8")
    print("dolu yükseklik", alt, {k: (v["w"], v["h"]) for k, v in kayit.items()})


if __name__ == "__main__":
    main()
