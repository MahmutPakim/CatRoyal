"""Blender'dan çıkan ham katmanları oyuna hazırlar.

Kullanım: python3 bitir.py <sahne> [katman ...]

ham/<sahne>/<ad>.png dosyalarını boyalı bitirişten geçirir, saydam kenarlarını kırpar, Unity klasörüne yazar ve
yerlesim.json'a konumunu ekler. Ölçüler tuval birimidir: x sahnenin ortasına göre katman merkezi, y sahnenin altına göre
katman merkezi, en/boy katmanın çizileceği boy. Ham dosyanın çözünürlüğü ne olursa olsun yerleşim aynı kalır.
"""
import json
import os
import sys

import cv2
import numpy as np

import boya

KOK = os.path.dirname(os.path.abspath(__file__))
UNITY = os.path.join(KOK, "..", "..", "Unity", "Assets", "Resources", "Gorseller", "kurtarma")
GEN, YUK = 1440, 1200


def main():
    sahne, secili = sys.argv[1], set(sys.argv[2:])
    ham = os.path.join(KOK, "ham", sahne)
    cikis = os.path.join(UNITY, sahne)
    os.makedirs(cikis, exist_ok=True)
    kayit = os.path.join(cikis, "yerlesim.json")
    parcalar = {p["ad"]: p for p in json.load(open(kayit))["parcalar"]} if os.path.exists(kayit) else {}
    for dosya in sorted(os.listdir(ham)):
        ad, uz = os.path.splitext(dosya)
        if uz != ".png" or (secili and ad not in secili):
            continue
        im = cv2.imread(os.path.join(ham, dosya), cv2.IMREAD_UNCHANGED)
        if im.shape[2] == 3:
            im = np.dstack([im, np.full(im.shape[:2], 255, np.uint8)])
        kat = im.shape[1] / GEN
        o = boya.canli(boya.boya(im, max(2, round(4 * kat))))
        o = (o * 255 + 0.5).astype(np.uint8)
        dolu = o[..., 3] > 6
        if not dolu.any():
            print("BOŞ:", ad)
            continue
        satir, sutun = np.where(dolu.any(1))[0], np.where(dolu.any(0))[0]
        pay = 2
        y0, y1 = max(0, satir[0] - pay), min(o.shape[0], satir[-1] + 1 + pay)
        x0, x1 = max(0, sutun[0] - pay), min(o.shape[1], sutun[-1] + 1 + pay)
        k = o[y0:y1, x0:x1]
        opak = (k[..., 3] >= 250).all()
        cv2.imwrite(os.path.join(cikis, ad + ".png"), k[..., :3] if opak else k)
        parcalar[ad] = {
            "ad": ad,
            "x": round(((x0 + x1) / 2) / kat - GEN / 2, 1),
            "y": round(YUK - ((y0 + y1) / 2) / kat, 1),
            "en": round((x1 - x0) / kat, 1),
            "boy": round((y1 - y0) / kat, 1),
        }
        print(ad, parcalar[ad])
    json.dump({"sahne": sahne, "parcalar": [parcalar[a] for a in sorted(parcalar)]}, open(kayit, "w"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main()
