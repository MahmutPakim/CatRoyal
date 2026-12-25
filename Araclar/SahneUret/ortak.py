#!/usr/bin/env python3
"""Kurtarma ekranının ortak parçaları: kral yüzü madalyonları, su damlası ve konuşma balonu.

Yüzler oyundaki kralın kendisinden kesilir: oyun modunda `KralSergisi.YuzCek` çalıştırılır (Temp/kral/yuz_*.png),
sonra bu betik `Unity/Assets/Resources/Gorseller/kurtarma/ortak/` klasörüne yazar.
"""
import json
import math
import os
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

KOK = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CIKTI = os.path.join(KOK, "Unity/Assets/Resources/Gorseller/kurtarma/ortak")
KAT = 4


def dikey(boy, renkler):
    en, yuk = boy
    im = Image.new("RGBA", (1, yuk))
    for y in range(yuk):
        t = y / max(1, yuk - 1) * (len(renkler) - 1)
        i = min(int(t), len(renkler) - 2)
        a, b = renkler[i], renkler[i + 1]
        im.putpixel((0, y), tuple(round(a[k] + (b[k] - a[k]) * (t - i)) for k in range(4)))
    return im.resize(boy)


def maskeli(renkler, maske):
    im = dikey(maske.size, renkler)
    im.putalpha(ImageChops.multiply(im.getchannel("A"), maske))
    return im


def daire(boy, merkez, r):
    m = Image.new("L", boy, 0)
    ImageDraw.Draw(m).ellipse([merkez[0] - r, merkez[1] - r, merkez[0] + r, merkez[1] + r], fill=255)
    return m


def madalyon(kaynak, sutun, merkez, olcek, ad, zemin):
    """Altın halkalı yuvarlak zemin; baş halkanın üstünden taşar, gövde halkanın içinde kesilir."""
    en, yuk = 264, 304
    b = (en * KAT, yuk * KAT)
    c = (b[0] // 2, (yuk - 130) * KAT)
    out = Image.new("RGBA", b)
    golge = Image.new("RGBA", b)
    golge.paste((20, 8, 50, 150), (0, 0), daire(b, (c[0], c[1] + 5 * KAT), 117 * KAT))
    out.alpha_composite(golge.filter(ImageFilter.GaussianBlur(3 * KAT)))
    out.alpha_composite(maskeli([(255, 240, 160, 255), (246, 186, 58, 255), (176, 104, 20, 255)], daire(b, c, 116 * KAT)))
    out.alpha_composite(maskeli([(150, 84, 14, 255), (255, 222, 120, 255)], daire(b, c, 104 * KAT)))
    out.alpha_composite(maskeli(zemin, daire(b, c, 99 * KAT)))

    hucre = kaynak.size[1]
    k = kaynak.crop((sutun * hucre, 0, (sutun + 1) * hucre, hucre))
    k = k.resize((round(hucre * olcek * KAT), round(hucre * olcek * KAT)), Image.LANCZOS)
    yer = (round(c[0] - merkez[0] * olcek * KAT), round(c[1] - merkez[1] * olcek * KAT))
    kat = Image.new("RGBA", b)
    kat.paste(k, yer)
    ic = daire(b, c, 99 * KAT)
    ImageDraw.Draw(ic).rectangle([0, 0, b[0], c[1] - 20 * KAT], fill=255)
    kat.putalpha(ImageChops.multiply(kat.getchannel("A"), ic))
    out.alpha_composite(kat)
    out.resize((en, yuk), Image.LANCZOS).save(os.path.join(CIKTI, ad + ".png"))


def damla():
    en, yuk = 220, 256
    b = (en * KAT, yuk * KAT)

    def sekil(k):
        m = Image.new("L", b, 0)
        cx, cy, r = b[0] / 2, 164 * KAT, 78 * KAT * k
        n = []
        for i in range(361):
            a = math.radians(i)
            x, y = math.sin(a), -math.cos(a)
            # Yukarı doğru sivrilen damla.
            sivri = max(0.0, -y) ** 3.2
            n.append((cx + x * r * (1 - 0.62 * sivri), cy + y * r * (1 + 0.92 * sivri)))
        ImageDraw.Draw(m).polygon(n, fill=255)
        return m

    out = Image.new("RGBA", b)
    out.alpha_composite(maskeli([(12, 52, 140, 255), (10, 34, 108, 255)], sekil(1.10)))
    out.alpha_composite(maskeli([(150, 236, 255, 255), (40, 164, 250, 255), (20, 98, 226, 255)], sekil(1.0)))
    ic = sekil(0.80)
    out.alpha_composite(maskeli([(190, 246, 255, 200), (80, 196, 255, 120), (110, 220, 255, 190)], ic).filter(ImageFilter.GaussianBlur(5 * KAT)))
    p = Image.new("RGBA", b)
    d = ImageDraw.Draw(p)
    d.ellipse([70 * KAT, 132 * KAT, 96 * KAT, 182 * KAT], fill=(255, 255, 255, 235))
    d.ellipse([84 * KAT, 194 * KAT, 98 * KAT, 208 * KAT], fill=(255, 255, 255, 200))
    out.alpha_composite(p.rotate(-10, center=(83 * KAT, 157 * KAT), resample=Image.BICUBIC).filter(ImageFilter.GaussianBlur(1.4 * KAT)))
    out.resize((en, yuk), Image.LANCZOS).save(os.path.join(CIKTI, "su_damlasi.png"))


def balon():
    en, yuk = 428, 380
    b = (en * KAT, yuk * KAT)

    def sekil(pay):
        m = Image.new("L", b, 0)
        d = ImageDraw.Draw(m)
        d.rounded_rectangle([(26 - pay) * KAT, (18 - pay) * KAT, (402 + pay) * KAT, (300 + pay) * KAT], (118 + pay) * KAT, fill=255)
        # Kuyruk sol alta, kralın ağzına uzanır.
        n = []
        a, k, u = (78 - pay, 262), (30 - pay * 0.6, 368 + pay * 0.8), (186 + pay, 288 + pay)
        for i in range(21):
            t = i / 20
            n.append((((1 - t) ** 2 * a[0] + 2 * (1 - t) * t * 74 + t * t * k[0]) * KAT, ((1 - t) ** 2 * a[1] + 2 * (1 - t) * t * 330 + t * t * k[1]) * KAT))
        for i in range(21):
            t = i / 20
            n.append((((1 - t) ** 2 * k[0] + 2 * (1 - t) * t * 128 + t * t * u[0]) * KAT, ((1 - t) ** 2 * k[1] + 2 * (1 - t) * t * 356 + t * t * u[1]) * KAT))
        d.polygon(n, fill=255)
        return m

    out = Image.new("RGBA", b)
    g = Image.new("RGBA", b)
    g.paste((20, 8, 50, 130), (0, 5 * KAT), sekil(8))
    out.alpha_composite(g.filter(ImageFilter.GaussianBlur(3 * KAT)))
    out.alpha_composite(maskeli([(96, 52, 176, 255), (66, 30, 134, 255)], sekil(8)))
    out.alpha_composite(maskeli([(255, 255, 255, 255), (250, 246, 255, 255), (222, 210, 246, 255)], sekil(0)))
    out.resize((en, yuk), Image.LANCZOS).save(os.path.join(CIKTI, "balon.png"))


def cerceve():
    """Bölüm kartındaki sahne penceresi: yuvarlak köşeli maske ve altın çerçeve (dokuz dilim, iki kat çizilir, kenar 120)."""
    n = 192
    kat = KAT * 2
    b = (n * kat, n * kat)

    def kutu(pay, r):
        m = Image.new("L", b, 0)
        ImageDraw.Draw(m).rounded_rectangle([pay * kat, pay * kat, (n - pay) * kat - 1, (n - pay) * kat - 1], r * kat, fill=255)
        return m

    maske = Image.new("RGBA", b, (255, 255, 255, 0))
    maske.putalpha(kutu(8, 44))
    maske.resize((n * 2, n * 2), Image.LANCZOS).save(os.path.join(CIKTI, "pencere_maske.png"))

    out = Image.new("RGBA", b)
    out.alpha_composite(maskeli([(74, 32, 20, 255), (60, 24, 24, 255)], kutu(0, 52)))
    out.alpha_composite(maskeli([(255, 236, 150, 255), (244, 184, 56, 255), (190, 112, 24, 255)], kutu(4, 48)))
    out.alpha_composite(maskeli([(255, 250, 214, 255), (255, 214, 104, 255), (232, 158, 44, 255)], kutu(7, 45)))
    out.alpha_composite(maskeli([(150, 84, 16, 255), (120, 62, 14, 255)], kutu(13, 39)))
    ic = kutu(16, 36)
    golge = kutu(24, 30).filter(ImageFilter.GaussianBlur(7 * kat))
    im = Image.new("RGBA", b, (30, 8, 40, 0))
    im.putalpha(ImageChops.multiply(ImageChops.invert(golge).point(lambda v: v * 0.55), ic))
    delik = ImageChops.multiply(out.getchannel("A"), ImageChops.invert(ic))
    out.putalpha(delik)
    out.alpha_composite(im)
    out.resize((n * 2, n * 2), Image.LANCZOS).save(os.path.join(CIKTI, "pencere.png"))


def gozbebegi(boy):
    b = Image.new("RGBA", (boy * KAT, boy * KAT))
    d = ImageDraw.Draw(b)
    n = boy * KAT
    d.ellipse([0, 0, n - 1, n - 1], fill=(30, 18, 40, 255))
    d.ellipse([n * 0.52, n * 0.14, n * 0.82, n * 0.44], fill=(255, 255, 255, 255))
    return b.resize((boy, boy), Image.LANCZOS)


def simge(ad, sahne, parcalar, kirp=None, bebekler=(), aci=0):
    """Tehlike şeridinin ucundaki simge: sahnenin kendi katmanlarından toplanır, koyu kenar ve açık hale alır.

    `parcalar`: katman adları (arkadan öne). `kirp`: sahne koordinatında (x0, y0, x1, y1). `bebekler`: (x, y, çap).
    """
    klasor = os.path.join(os.path.dirname(CIKTI), sahne)
    yer = {p["ad"]: p for p in json.load(open(os.path.join(klasor, "yerlesim.json")))["parcalar"]}
    if any(a not in yer for a in parcalar):
        print("atlandi (katman yok):", ad)
        return
    k = 2
    en, yuk = 1440 * k, 1200 * k
    im = Image.new("RGBA", (en, yuk))

    def koy(r, x, y, w, h):
        r = r.resize((round(w * k), round(h * k)), Image.LANCZOS)
        im.alpha_composite(r, (round(en / 2 + (x - w / 2) * k), round(yuk - (y + h / 2) * k)))

    for a in parcalar:
        p = yer[a]
        koy(Image.open(os.path.join(klasor, a + ".png")).convert("RGBA"), p["x"], p["y"], p["en"], p["boy"])
    for x, y, cap in bebekler:
        koy(gozbebegi(cap * k), x, y, cap, cap)
    if kirp:
        x0, y0, x1, y1 = kirp
        im = im.crop((round(en / 2 + x0 * k), round(yuk - y1 * k), round(en / 2 + x1 * k), round(yuk - y0 * k)))
    if aci:
        im = im.rotate(aci, expand=True, resample=Image.BICUBIC)
    im = im.crop(im.getbbox())
    boy, pay = 224, 14
    o = (boy - 2 * pay) / max(im.size)
    im = im.resize((round(im.width * o), round(im.height * o)), Image.LANCZOS)
    out = Image.new("RGBA", (boy, boy))
    kat = Image.new("RGBA", (boy, boy))
    kat.paste(im, ((boy - im.width) // 2, (boy - im.height) // 2))
    a = kat.getchannel("A")
    kenar = a.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(1.2))
    dis = a.filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(2.2))
    out.paste((255, 244, 214, 255), (0, 0), dis)
    out.alpha_composite(maskeli([(70, 28, 96, 255), (44, 14, 66, 255)], kenar))
    out.alpha_composite(kat)
    out.save(os.path.join(CIKTI, ad + ".png"))


def simgeler():
    simge("simge_supurge", "yumak", ["supurge", "supurge_biyik"], bebekler=((-262, 332, 34), (-188, 342, 34)))
    simge("simge_pres", "darphane", ["pres"])
    simge("simge_ari", "bal", ["ari", "ari_kanat"])
    simge("simge_pelikan", "pelikan", ["kese", "alt_gaga", "kafa"], bebekler=((339, 662, 38), (268, 664, 32)))


if __name__ == "__main__":
    os.makedirs(CIKTI, exist_ok=True)
    klasor = sys.argv[1] if len(sys.argv) > 1 else os.path.join(KOK, "Unity/Temp/kral")
    kare = Image.open(os.path.join(klasor, "yuz_0.png")).convert("RGBA")
    if kare.size[0] == kare.size[1] * 3:
        madalyon(kare, 0, (606, 420), 0.42, "kral_yuz", [(120, 200, 255, 255), (64, 110, 226, 255)])
        madalyon(kare, 1, (616, 448), 0.42, "kral_yuz_korku", [(255, 150, 120, 255), (206, 44, 66, 255)])
    damla()
    balon()
    cerceve()
    simgeler()
