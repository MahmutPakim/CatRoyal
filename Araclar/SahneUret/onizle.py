"""Sahnenin katmanlarını kralla birlikte üst üste koyup önizleme çıkarır.

Kullanım: python3 onizle.py <sahne> <cikti.png> <kral x> <kral ayak y> <kral boy> katman[@dx,dy[,ölçek[,açı]]] ... 
"kral" katman listesinde kralın çizileceği sıraya yazılır. Çıktıda üç çerçeve gösterilir: uzun telefon (sarı),
16:9 telefon (kırmızı), tablet (mavi).
"""
import json
import os
import sys

from PIL import Image, ImageDraw

KOK = os.path.dirname(os.path.abspath(__file__))


def main():
    sahne, cikti, kx, ky, kb = sys.argv[1], sys.argv[2], *map(float, sys.argv[3:6])
    kl = os.path.join(KOK, "..", "..", "Unity", "Assets", "Resources", "Gorseller", "kurtarma", sahne)
    yer = {p["ad"]: p for p in json.load(open(os.path.join(kl, "yerlesim.json")))["parcalar"]}
    im = Image.new("RGBA", (1440, 1200), (60, 40, 80, 255))
    for w in sys.argv[6:]:
        ad, _, ek = w.partition("@")
        dx, dy, ol, ac = (list(map(float, ek.split(","))) + [0, 0, 1, 0][len(ek.split(",")):]) if ek else (0, 0, 1, 0)
        if ad.startswith("kral"):
            k = Image.open(os.path.join(KOK, "referans", (ad if ad != "kral" else "kral_imdat") + ".png"))
            k = k.resize((round(k.width * kb / k.height), round(kb)), Image.LANCZOS)
            im.alpha_composite(k, (round(720 + kx - k.width / 2), round(1200 - ky - kb)))
            continue
        p = yer[ad]
        k = Image.open(os.path.join(kl, ad + ".png")).convert("RGBA").resize((max(1, round(p["en"] * ol)), max(1, round(p["boy"] * ol))), Image.LANCZOS)
        if ac:
            k = k.rotate(ac, expand=True, resample=Image.BICUBIC)
        gx, gy = round(720 + p["x"] + dx - k.width / 2), round(1200 - p["y"] - dy - k.height / 2)
        tam = Image.new("RGBA", im.size, (0, 0, 0, 0))
        tam.paste(k, (gx, gy))
        im = Image.alpha_composite(im, tam)
    d = ImageDraw.Draw(im)
    d.rectangle((180, 60, 1260, 1199), outline=(255, 220, 60, 255), width=3)
    d.rectangle((180, 460, 1260, 1199), outline=(255, 70, 70, 255), width=3)
    d.rectangle((0, 460, 1439, 1199), outline=(80, 160, 255, 255), width=2)
    im.convert("RGB").save(cikti)


if __name__ == "__main__":
    main()
