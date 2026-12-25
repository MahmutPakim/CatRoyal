"""Logonun kenarında kalan yeşil perde yansımasını temizler (gorsel_uret.py logoyu yeniden kurduysa çalıştırılır).

Kullanım: python3 Araclar/GorselUret/leke_temizle.py
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

LOGO = Path(__file__).resolve().parents[2] / "Unity/Assets/Resources/Gorseller/ui/logo.png"


def main():
    im = np.asarray(Image.open(LOGO).convert("RGBA")).copy()
    a = im[..., 3]
    kenar = (a > 0) & ndimage.binary_dilation(a < 200, iterations=5)
    r, g, b = (im[..., i].astype(int) for i in range(3))
    sinir = np.maximum(r, b)
    im[..., 1] = np.where(kenar & (g > sinir), sinir, g).astype("uint8")
    Image.fromarray(im).save(LOGO)


if __name__ == "__main__":
    main()
