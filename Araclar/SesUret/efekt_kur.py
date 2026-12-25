"""Gemini ile üretilen ses kitlerinden (gemini/kit/*.mp3) oyunun efektlerini keser ve kurar.

NOT: Oyunda şu an ses_uret.py'nin sentez efektleri kullanılıyor (oyunda denendi, daha iyi bulundu).
Bu betik çalıştırılırsa onların üstüne Gemini sürümlerini yazar; yalnız bilerek geri dönmek için kullan.

Kullanım: python3 efekt_kur.py          -> Unity/Assets/Resources/Sesler/<ad>.wav + gemini/efekt_vitrini.m4a
          python3 efekt_kur.py patlama  -> yalnız adı verilenler
Her efekt bir kitten (dosya, başlangıç sn, süre sn) olarak alınır; başı ve sonu yumuşatılır, tepe değeri
ayarlanır. Beğenilmeyen bir efekt için ses_uret.py'deki sentez sürümü (python3 ses_uret.py <ad>) geri getirilebilir.
"""
import subprocess
import sys
import tempfile
import wave
from pathlib import Path

import numpy as np

SR = 44100
KOK = Path(__file__).resolve().parent
KIT = KOK / "gemini" / "kit"
CIKIS = KOK.parents[1] / "Unity" / "Assets" / "Resources" / "Sesler"

# ad: (kit, başlangıç, süre, tepe)
EFEKTLER = {
    "patlama":     ("kit1",           12.45, 0.35, 0.75),
    "tik":         ("kit1",           16.27, 0.12, 0.5),
    "degistir":    ("kit3_marimba",   34.04, 0.25, 0.5),
    "dusme":       ("kit3_marimba",    0.03, 0.22, 0.35),
    "engel":       ("kit3_marimba",    4.04, 0.50, 0.85),
    "gecersiz":    ("kit3_marimba",   12.04, 0.45, 0.8),
    "para":        ("kit2_glock",     35.18, 0.60, 0.8),
    "toplama":     ("kit2_glock",     37.13, 0.80, 0.8),
    "ozel_dogdu":  ("kit2_glock",      1.71, 1.20, 0.85),
    "kombo_2":     ("kit2_glock",     36.11, 0.80, 0.85),
    "kombo_3":     ("kit2_glock",     38.26, 0.80, 0.85),
    "kombo_4":     ("kit2_glock",     39.56, 0.80, 0.85),
    "kombo_5":     ("kit2_glock",     40.70, 0.80, 0.85),
    "cizgi":       ("kit4_arp",       22.00, 0.80, 0.85),
    "gudumlu":     ("kit4_arp",       38.50, 0.80, 0.85),
    "kure":        ("kit4_arp",       52.40, 1.30, 0.85),
    "karistir":    ("kit4_arp",        0.60, 1.00, 0.85),
    "bomba":       ("kit5_orkestra",  46.36, 1.00, 0.95),
    "kombinasyon": ("kit5_orkestra",  42.00, 1.60, 0.9),
    "kaybetme":    ("kit5_orkestra",   9.20, 2.20, 0.85),
    "kazanma":     ("kit5_orkestra",  60.00, 4.00, 0.9),
}

_onbellek = {}


def oku(kit):
    if kit not in _onbellek:
        ham = subprocess.run(["ffmpeg", "-v", "error", "-i", str(KIT / f"{kit}.mp3"), "-ac", "1", "-ar", str(SR),
                              "-f", "f32le", "-"], check=True, capture_output=True).stdout
        _onbellek[kit] = np.frombuffer(ham, np.float32).astype(np.float64)
    return _onbellek[kit]


def kes(kit, bas, sure, tepe):
    x = oku(kit)
    a = max(0, int((bas - 0.005) * SR))
    p = x[a:a + int(sure * SR)].copy()
    p -= p.mean()
    gir = int(0.003 * SR)
    p[:gir] *= np.linspace(0, 1, gir)
    son = min(len(p) // 3, int(0.08 * SR))
    p[-son:] *= np.linspace(1, 0, son) ** 2
    return p * (tepe / (np.abs(p).max() + 1e-9))


def yaz(yol, x):
    with wave.open(str(yol), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes())


def main():
    secilen = sys.argv[1:] or list(EFEKTLER)
    vitrin = []
    for ad in secilen:
        p = kes(*EFEKTLER[ad])
        yaz(CIKIS / f"{ad}.wav", p)
        vitrin += [p, np.zeros(int(0.7 * SR))]
        print(f"{ad:12s} {len(p) / SR:.2f} sn")
    with tempfile.TemporaryDirectory() as g:
        w = Path(g) / "v.wav"
        yaz(w, np.concatenate(vitrin))
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(w), "-c:a", "aac", "-b:a", "160k",
                        str(KOK / "gemini" / "efekt_vitrini.m4a")], check=True)
    print("sıra:", ", ".join(secilen))


if __name__ == "__main__":
    main()
