#!/usr/bin/env python3
"""
Arayüz takımını çizer: altın kenarlı parlak düğmeler, panel, iç kutu, krem plaket, üst gösterge şeridi, madalyon,
dolum çubuğu. Hepsi aynı ışıkla (üstten) ve aynı altınla hesaplanır; dokuz dilimlidir, kenar payları
GorselKatalogu.cs'dekiyle aynıdır. Kullanım: python3 Araclar/GorselUret/arayuz_takimi.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

UI = Path(__file__).resolve().parents[2] / "Unity/Assets/Resources/Gorseller/ui"
SS = 3


def rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float) / 255


def karistir(a, b, t):
    t = np.asarray(t)[..., None]
    return a * (1 - t) + b * t


def gecit(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Tuval:
    """Önden çarpılmış saydamlıkla katman katman boyanan, SS kat büyük tuval."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        y, x = np.mgrid[0:h * SS, 0:w * SS]
        self.x, self.y = (x + 0.5) / SS, (y + 0.5) / SS
        self.c = np.zeros((h * SS, w * SS, 3))
        self.a = np.zeros((h * SS, w * SS))

    def kutu(self, x0, y0, x1, y1, r):
        """Yuvarlak köşeli dikdörtgene işaretli uzaklık (içerisi eksi)."""
        r = min(r, (x1 - x0) / 2, (y1 - y0) / 2)
        dx = np.abs(self.x - (x0 + x1) / 2) - (x1 - x0) / 2 + r
        dy = np.abs(self.y - (y0 + y1) / 2) - (y1 - y0) / 2 + r
        return np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0) - r

    def daire(self, cx, cy, r):
        return np.hypot(self.x - cx, self.y - cy) - r

    @staticmethod
    def ort(d, yumusak=0.5):
        return np.clip(0.5 - d / (2 * yumusak), 0, 1)

    def boya(self, renk, alfa):
        renk = np.broadcast_to(renk, self.c.shape)
        alfa = np.broadcast_to(alfa, self.a.shape)
        self.c = self.c * (1 - alfa[..., None]) + renk * alfa[..., None]
        self.a = self.a * (1 - alfa) + alfa

    def dikey(self, y0, y1, *duraklar):
        t = np.clip((self.y - y0) / (y1 - y0), 0, 1) * (len(duraklar) - 1)
        i = np.minimum(t.astype(int), len(duraklar) - 2)
        d = np.stack(duraklar)
        f = (t - i)[..., None]
        return d[i] * (1 - f) + d[i + 1] * f

    def altin(self, dis, ic, y0, y1):
        """Dış ve iç kenarı verilen altın bilezik: yuvarlak kesitli, üstten ışıklı."""
        kalin = np.maximum(dis * 0 + 1e-6, ic - dis)
        t = np.clip(-dis / kalin, 0, 1)                      # 0 dış kenar, 1 iç kenar
        gy, gx = np.gradient(dis)
        yon = -gy / np.maximum(np.hypot(gx, gy), 1e-6)       # +1: kenar yukarı bakıyor
        egim = np.cos(t * np.pi)                             # kesitin eğimi: dışta +, içte -
        isik = 0.52 + 0.46 * yon * egim + 0.10 * np.sin(t * np.pi)
        r = np.clip(isik, 0, 1) * 4
        dur = np.stack([rgb("7A3E0C"), rgb("C07A18"), rgb("F2B632"), rgb("FFE07A"), rgb("FFFBE0")])
        i = np.minimum(r.astype(int), 3)
        f = (r - i)[..., None]
        renk = dur[i] * (1 - f) + dur[i + 1] * f
        self.boya(renk, self.ort(dis) * (1 - self.ort(ic)))

    def kaydet(self, ad):
        h, w = self.h, self.w
        a = self.a.reshape(h, SS, w, SS).mean((1, 3))
        c = self.c.reshape(h, SS, w, SS, 3).mean((1, 3)) / np.maximum(a, 1e-4)[..., None]
        # Saydam piksellerin rengi kenardan taşınır (süzmede saçak olmasın).
        for _ in range(4):
            bos = a < 0.004
            top = sum(np.roll(c * (~bos)[..., None], s, (0, 1)) for s in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            say = sum(np.roll(~bos, s, (0, 1)) for s in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            c = np.where((bos & (say > 0))[..., None], top / np.maximum(say, 1)[..., None], c)
        Image.fromarray(np.round(np.clip(np.dstack([c, a]), 0, 1) * 255).astype("uint8"), "RGBA").save(UI / f"{ad}.png")
        print(ad, (w, h))


KOYU = rgb("2C0F3D")


def dugme(ad, acik, orta, koyu, dudak, cam_rengi="FFFFFF"):
    """256x256, kenar payı 92: koyu kontur, altın çerçeve, kabarık parlak yüz, kalın alt dudak."""
    acik, orta, koyu, dudak = map(rgb, (acik, orta, koyu, dudak))
    t = Tuval(256, 256)
    t.boya(rgb("1A0626"), 0.42 * t.ort(t.kutu(10, 16, 246, 254, 66), 7))
    dis = t.kutu(5, 3, 251, 247, 68)
    t.boya(KOYU, t.ort(dis))
    a0, a1 = t.kutu(9, 7, 247, 243, 64), t.kutu(20, 18, 236, 232, 54)
    t.altin(a0, a1, 7, 243)
    t.boya(KOYU, t.ort(a1) * 0.85)
    ic = t.kutu(23, 21, 233, 229, 51)
    t.boya(t.dikey(190, 229, dudak, dudak * 0.82), t.ort(ic))
    # Yüz: dudağın üstünde, alttan 20 piksel kısa.
    yuz = t.kutu(23, 21, 233, 208, 51)
    t.boya(t.dikey(21, 208, acik, orta, koyu), t.ort(yuz))
    # Yüzün kenar ışığı: üstte parlak, altta sıcak ince çizgi.
    kenar = t.ort(yuz) * (1 - t.ort(t.kutu(28, 26.5, 228, 202, 46), 1.6))
    t.boya(np.ones(3), kenar * (0.75 * gecit(120, 24, t.y) + 0.22 * gecit(150, 205, t.y)))
    # Cam parlaması: üst yarıda, alt kenarı hafif yay.
    cam = t.kutu(33, 30, 223, 118, 42)
    t.boya(rgb(cam_rengi), t.ort(cam, 1.2) * (0.40 - 0.30 * np.clip((t.y - 30) / 88, 0, 1)))
    # Köşede iki küçük ışık lekesi.
    def leke(cx, cy, rx, ry, aci, al):
        c, s = np.cos(aci), np.sin(aci)
        u, v = (t.x - cx) * c + (t.y - cy) * s, -(t.x - cx) * s + (t.y - cy) * c
        t.boya(np.ones(3), al * np.clip((1 - np.hypot(u / rx, v / ry)) * 5, 0, 1))
    leke(56, 49, 15, 6.5, -0.72, 0.92)
    leke(40, 68, 5.5, 5, 0, 0.85)
    t.kaydet(ad)


def panel():
    """256x256, kenar payı 96: pencerelerin mor gövdesi, kalın altın çerçeve, köşelerde yakutlu düğmeler."""
    t = Tuval(256, 256)
    t.boya(rgb("12041C"), 0.45 * t.ort(t.kutu(8, 12, 248, 255, 56), 7))
    t.boya(KOYU, t.ort(t.kutu(4, 3, 252, 249, 56)))
    a0, a1 = t.kutu(8, 7, 248, 245, 52), t.kutu(23, 22, 233, 230, 38)
    t.altin(a0, a1, 7, 245)
    t.boya(rgb("210B33"), t.ort(a1))
    ic = t.kutu(27, 26, 229, 226, 34)
    t.boya(t.dikey(26, 226, rgb("7A45B8"), rgb("5A2C92"), rgb("46207A")), t.ort(ic))
    # İçeride ince açık çizgi.
    t.boya(rgb("B98BEA"), 0.55 * t.ort(np.abs(t.kutu(34, 33, 222, 219, 28)) - 0.7, 0.8))
    for cx in (37, 219):
        for cy in (36, 216):
            d = t.daire(cx, cy, 17)
            t.boya(KOYU, t.ort(t.daire(cx, cy + 1, 19)))
            t.altin(d, t.daire(cx, cy, 10), cy - 17, cy + 17)
            t.boya(karistir(rgb("FF5A6E"), rgb("8E0A2A"), np.clip((t.y - cy + 9) / 18, 0, 1)), t.ort(t.daire(cx, cy, 9.5)))
            t.boya(np.ones(3), 0.85 * t.ort(t.daire(cx - 3, cy - 4, 2.4), 1))
    t.kaydet("panel")


def ic_kutu():
    """128x128, kenar payı 44: panel içindeki çukur kutu (yarı saydam koyu)."""
    t = Tuval(128, 128)
    d = t.kutu(3, 3, 125, 123, 34)
    t.boya(rgb("1B0630"), 0.62 * t.ort(d))
    # Üstte iç gölge, altta ışık alan kenar.
    ic = np.clip(1 + d / 12, 0, 1)
    t.boya(rgb("0C0118"), 0.55 * t.ort(d) * ic * gecit(70, 4, t.y))
    t.boya(rgb("C79BF2"), 0.55 * t.ort(np.abs(t.kutu(2, 2, 126, 125, 35)) - 0.9, 0.9) * gecit(50, 124, t.y))
    t.kaydet("ic_kutu")


def plaket():
    """256x256, kenar payı 96: hedeflerin krem zeminli altın çerçevesi."""
    t = Tuval(256, 256)
    t.boya(rgb("12041C"), 0.50 * t.ort(t.kutu(9, 14, 247, 255, 60), 7))
    t.boya(KOYU, t.ort(t.kutu(4, 3, 252, 248, 62)))
    a0, a1 = t.kutu(8, 7, 248, 244, 58), t.kutu(23, 22, 233, 229, 44)
    t.altin(a0, a1, 7, 244)
    t.boya(rgb("7A4410"), t.ort(a1))
    ic = t.kutu(26, 25, 230, 226, 41)
    t.boya(t.dikey(25, 226, rgb("FFF8E4"), rgb("FBEBC6"), rgb("F1D9A4")), t.ort(ic))
    t.boya(rgb("B07A34"), 0.42 * t.ort(ic) * np.clip(1 + ic / 14, 0, 1) * gecit(110, 26, t.y))
    t.boya(np.ones(3), 0.55 * t.ort(np.abs(t.kutu(29, 28, 227, 222, 38)) - 1.1, 1) * gecit(140, 222, t.y))
    t.kaydet("plaket")


def serit():
    """Üst gösterge şeridi; rengi oyunda verilir (gri tonlu). 256x256, pay: yan 96, alt 96, üst 0."""
    t = Tuval(256, 256)
    d = t.kutu(6, -200, 250, 240, 64)
    ton = 0.70 + 0.30 * gecit(10, 236, t.y)
    t.boya(np.ones(3) * ton[..., None], t.ort(d))
    t.boya(np.ones(3), 0.16 * t.ort(d) * np.clip(1 + d / 46, 0, 1))
    t.kaydet("gosterge_zemin")
    t = Tuval(256, 256)
    d0, d1 = t.kutu(3, -200, 253, 247, 68), t.kutu(17, -200, 239, 232, 54)
    golge = t.kutu(3, -200, 253, 252, 70)
    t.boya(rgb("12041C"), 0.5 * t.ort(golge, 4) * (1 - t.ort(d0)))
    t.boya(KOYU, t.ort(d0) * (1 - t.ort(d1)))
    t.altin(t.kutu(5.5, -200, 250.5, 244, 66), t.kutu(15, -200, 241, 234.5, 56), 100, 244)
    t.boya(rgb("150524"), 0.35 * t.ort(d1) * np.clip(1 + d1 / 12, 0, 1))
    t.kaydet("gosterge_kenar")


def madalyon():
    """320x320: hamle sayacının ve kralın yuvarlak altın çerçevesi; ayrıca kralın taşma maskesi ve ön kenarı."""
    def halka(t, on=False):
        t.altin(t.daire(160, 157, 148), t.daire(160, 157, 122), 9, 305)
        # Bilezikte inci dizisi.
        for i in range(28):
            f = i / 28 * 2 * np.pi
            cx, cy = 160 + 135 * np.sin(f), 157 - 135 * np.cos(f)
            t.boya(rgb("8A4C0E"), 0.8 * t.ort(t.daire(cx, cy + 0.8, 5.4)))
            t.boya(rgb("FFE79A"), t.ort(t.daire(cx, cy, 4.4)))
            t.boya(np.ones(3), 0.9 * t.ort(t.daire(cx - 1.2, cy - 1.4, 1.5), 0.8))
    t = Tuval(320, 320)
    t.boya(rgb("12041C"), 0.5 * t.ort(t.daire(160, 165, 149), 6))
    t.boya(KOYU, t.ort(t.daire(160, 157, 152)))
    halka(t)
    ic = t.daire(160, 157, 122)
    t.boya(rgb("210B33"), t.ort(ic))
    d = t.daire(160, 157, 118)
    uz = np.hypot(t.x - 160, t.y - 190) / 150
    t.boya(karistir(rgb("9A5BE0"), rgb("3D1670"), np.clip(uz, 0, 1)), t.ort(d))
    # Işın demeti ve üst cam.
    aci = np.arctan2(t.x - 160, t.y - 170)
    t.boya(np.ones(3), 0.055 * t.ort(d) * (np.sin(aci * 12) > 0) * np.clip(uz * 1.4, 0, 1))
    t.boya(np.ones(3), 0.20 * t.ort(d) * t.ort(np.hypot((t.x - 160) / 104, (t.y - 92) / 62) * 60 - 60, 3) * gecit(150, 40, t.y))
    t.kaydet("madalyon")
    t = Tuval(320, 320)
    halka(t)
    t.boya(KOYU, t.ort(np.abs(t.daire(160, 157, 149.5)) - 1.6))
    t.boya(KOYU, t.ort(np.abs(t.daire(160, 157, 120.5)) - 1.6))
    alt = gecit(146, 172, t.y)
    t.a, t.c = t.a * alt, t.c * alt[..., None]
    t.kaydet("madalyon_on")
    # Maske madalyondan yarım boy yüksek ve geniştir: üst yarıda taç, kulak ve pati çerçeveden taşar, alt yarı halkada kalır.
    t = Tuval(480, 480)
    huni = np.abs(t.x - 240) - 146 - np.maximum(0, 306 - t.y) * 1.3
    govde = np.minimum(t.daire(240, 317, 133), np.maximum(np.maximum(huni, np.abs(t.x - 240) - 236), t.y - 317))
    t.boya(np.ones(3), t.ort(govde))
    t.kaydet("madalyon_maske")


def cubuk():
    """128x64: dolum çubuğunun yuvası (pay 31) ve dolgusu (pay 24, 96x48)."""
    t = Tuval(128, 64)
    t.boya(KOYU, t.ort(t.kutu(1, 1, 127, 63, 31)))
    t.altin(t.kutu(3, 3, 125, 61, 29), t.kutu(9, 9, 119, 55, 23), 3, 61)
    ic = t.kutu(9.5, 9.5, 118.5, 54.5, 22.5)
    t.boya(t.dikey(9, 55, rgb("14031F"), rgb("341350")), t.ort(ic))
    t.kaydet("cubuk_yuva")
    t = Tuval(96, 48)
    d = t.kutu(1, 1, 95, 47, 23)
    t.boya(rgb("A84E00"), t.ort(d))
    t.boya(t.dikey(2, 42, rgb("FFE566"), rgb("FFB21E"), rgb("FF8A00")), t.ort(t.kutu(2, 2, 94, 43, 20.5)))
    t.boya(np.ones(3), 0.55 * t.ort(t.kutu(12, 6, 84, 17, 5.5), 1))
    t.kaydet("cubuk_dolgu")


def rozet():
    """96x48, pay 23: rengi oyunda verilen küçük etiket (gri tonlu)."""
    t = Tuval(96, 48)
    t.boya(np.ones(3) * 0.42, t.ort(t.kutu(1, 1, 95, 47, 23)))
    t.boya(t.dikey(3, 43, np.ones(3), np.ones(3) * 0.80), t.ort(t.kutu(3, 3, 93, 42.5, 20)))
    t.boya(np.ones(3), 0.5 * t.ort(t.kutu(12, 6, 84, 16, 5), 1))
    t.kaydet("rozet")


def main():
    rozet()
    dugme("dugme", "B6F24A", "58CC22", "2FA514", "17690F")
    dugme("dugme_kirmizi", "FF7A58", "F23A34", "CC1630", "7A0A20", "FFB08A")  # beyaz cam kırmızıyı pembeleştirir
    dugme("dugme_mavi", "8CE4FF", "35A8FA", "1B78E0", "0D3F92")
    dugme("dugme_turuncu", "FFE772", "FFB31F", "FB8206", "9C4302")
    dugme("dugme_gri", "DCD7E6", "A9A1B8", "857C97", "4C4460")
    panel()
    ic_kutu()
    plaket()
    serit()
    madalyon()
    cubuk()


if __name__ == "__main__":
    main()
