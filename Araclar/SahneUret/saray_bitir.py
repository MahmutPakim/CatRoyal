"""Kraliyet Oyun Odası'nın ham katmanlarını oyuna hazırlar (bitir.py'nin 1440 x 1700 ölçülü eşi).

Kullanım: python3 saray_bitir.py [katman ...]            boya + kırp + Unity'ye yaz + yerlesim.json + simgeler
          python3 saray_bitir.py --onizle <klasör>       harap, 8. adım ve bitmiş oda önizlemesi
          python3 saray_bitir.py --ham <klasör>          aynısı ama Unity'ye yazmadan, ham katmanlardan (hızlı deneme)
"""
import json
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import boya

KOK = os.path.dirname(os.path.abspath(__file__))
HAM = os.path.join(KOK, "ham", "saray")
CIKIS = os.path.join(KOK, "..", "..", "Unity", "Assets", "Resources", "Gorseller", "saray")
GEN, YUK = 1440, 1700
ADIM = ["daginik", "zemin", "duvar", "pencere", "perde", "hali", "avize", "kule", "yatak", "akvaryum", "tirmalama", "yumaklar", "tablo", "mama", "oyuncak", "heykel"]
SIRA = ["arka", "duvar", "zemin", "pencere", "perde", "tablo", "akvaryum", "avize", "hali", "oyuncak", "kule", "heykel", "yatak", "tirmalama", "kral", "yumaklar", "mama", "daginik"]
# Simgede eşyanın yalnız kendisi görünsün diye kırpılacak ekran alanı (x0, y0, x1, y1)
KIRP = {"avize": (-200, 900, 200, 1235)}


def boyali(ad):
    im = cv2.imread(os.path.join(HAM, ad + ".png"), cv2.IMREAD_UNCHANGED)
    if im.shape[2] == 3:
        im = np.dstack([im, np.full(im.shape[:2], 255, np.uint8)])
    kat = im.shape[1] / GEN
    o = boya.canli(boya.boya(im, max(2, round((4 if ad in ("arka", "duvar", "zemin") else 3) * min(kat, 1.35)))))
    o = (o * 255 + 0.5).astype(np.uint8)
    o[o[..., 3] <= 3] = 0
    return o, kat


def isle(ad, yaz=True):
    o, kat = boyali(ad)
    dolu = o[..., 3] > 6
    if not dolu.any():
        print("BOŞ:", ad)
        return None
    satir, sutun = np.where(dolu.any(1))[0], np.where(dolu.any(0))[0]
    pay = 2
    y0, y1 = max(0, satir[0] - pay), min(o.shape[0], satir[-1] + 1 + pay)
    x0, x1 = max(0, sutun[0] - pay), min(o.shape[1], sutun[-1] + 1 + pay)
    k = o[y0:y1, x0:x1]
    if yaz:
        opak = ad == "arka" or (k[..., 3] >= 250).all()
        cv2.imwrite(os.path.join(CIKIS, "oda", ad + ".png"), k[..., :3] if opak else k)
    return {"ad": ad, "x": round(((x0 + x1) / 2) / kat - GEN / 2, 1), "y": round(YUK - ((y0 + y1) / 2) / kat, 1),
            "en": round((x1 - x0) / kat, 1), "boy": round((y1 - y0) / kat, 1)}


def simge(ad):
    """Eşyayı 256 kareye sığdırır; altına yumuşak gölge koyar, yerdeki temas lekesini atar."""
    ozel = os.path.exists(os.path.join(HAM, "s_" + ad + ".png"))
    o, kat = boyali("s_" + ad if ozel else ad)
    if ad in KIRP:
        x0, y0, x1, y1 = KIRP[ad]
        o = o[int((YUK - y1) * kat):int((YUK - y0) * kat), int((x0 + GEN / 2) * kat):int((x1 + GEN / 2) * kat)]
    im = Image.fromarray(cv2.cvtColor(o, cv2.COLOR_BGRA2RGBA))
    a = np.array(im.getchannel("A")).astype(np.float32)
    a = np.clip((a - 165) / 80, 0, 1) * 255          # yarı saydam temas gölgesi simgede görünmez
    im.putalpha(Image.fromarray(a.astype(np.uint8)))
    im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 20 else 0).getbbox())
    boy, pay = 256 * 4, 14 * 4
    s = (boy - 2 * pay) / max(im.size)
    en, yk = round(im.width * s), round(im.height * s)
    im = im.convert("RGBa").resize((en, yk), Image.LANCZOS).convert("RGBA")
    kat_ = Image.new("RGBA", (boy, boy))
    kat_.paste(im, ((boy - en) // 2, (boy - yk) // 2))
    g = Image.new("RGBA", (boy, boy), (34, 10, 58, 0))
    m = Image.new("L", (boy, boy))
    m.paste(kat_.getchannel("A"), (0, 5 * 4))
    g.putalpha(m.filter(ImageFilter.GaussianBlur(4 * 4)).point(lambda v: int(v * 0.55)))
    g.alpha_composite(kat_)
    g.convert("RGBa").resize((256, 256), Image.LANCZOS).convert("RGBA").save(os.path.join(CIKIS, "simge", ad + ".png"))


def birlestir(adlar, yer, ham=False, kral="kral_bekliyor"):
    im = Image.new("RGBA", (GEN, YUK), (255, 0, 255, 255))
    for ad in SIRA:
        if ad == "kral":
            k = Image.open(os.path.join(KOK, "referans", kral + ".png")).convert("RGBA")
            k = k.resize((round(k.width * 400 / k.height), 400), Image.LANCZOS)
            im.alpha_composite(k, (GEN // 2 - k.width // 2, YUK - 130 - 400))
        elif ad in adlar and ham:
            p = os.path.join(HAM, ad + ".png")
            if os.path.exists(p):
                im.alpha_composite(Image.open(p).convert("RGBA").resize((GEN, YUK), Image.LANCZOS))
        elif ad in adlar:
            p = yer[ad]
            k = Image.open(os.path.join(CIKIS, "oda", ad + ".png")).convert("RGBA").resize((max(1, round(p["en"])), max(1, round(p["boy"]))), Image.LANCZOS)
            tam = Image.new("RGBA", im.size)
            tam.paste(k, (round(GEN / 2 + p["x"] - p["en"] / 2), round(YUK - p["y"] - p["boy"] / 2)))
            im = Image.alpha_composite(im, tam)
    return im


def onizle(klasor, ham=False):
    os.makedirs(klasor, exist_ok=True)
    yer = {} if ham else {p["ad"]: p for p in json.load(open(os.path.join(CIKIS, "oda", "yerlesim.json")))["parcalar"]}
    for dosya, n in (("1_harap", 0), ("2_adim8", 8), ("3_bitmis", 16)):
        adlar = {"arka"} | set(ADIM[:n]) - {"daginik"}
        if n == 0:
            adlar.add("daginik")
        im = birlestir(adlar, yer, ham)
        im.convert("RGB").save(os.path.join(klasor, dosya + ".png"))


def main():
    arg = sys.argv[1:]
    if arg and arg[0] in ("--onizle", "--ham"):
        return onizle(arg[1], arg[0] == "--ham")
    os.makedirs(os.path.join(CIKIS, "oda"), exist_ok=True)
    os.makedirs(os.path.join(CIKIS, "simge"), exist_ok=True)
    kayit = os.path.join(CIKIS, "oda", "yerlesim.json")
    parca = {p["ad"]: p for p in json.load(open(kayit))["parcalar"]} if os.path.exists(kayit) else {}
    for ad in ["arka"] + ADIM:
        if arg and ad not in arg:
            continue
        if not os.path.exists(os.path.join(HAM, ad + ".png")):
            print("YOK:", ad)
            continue
        p = isle(ad)
        if p:
            parca[ad] = p
            print(p)
        if ad != "arka":
            simge(ad)
    json.dump({"sahne": "saray", "parcalar": [parca[a] for a in sorted(parca)]}, open(kayit, "w"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main()
