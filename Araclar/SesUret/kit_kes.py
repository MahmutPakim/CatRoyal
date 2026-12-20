"""Gemini'nin seyrek solo parçalarından tek tek notaları/vuruşları keser.

Kullanım: python3 kit_kes.py <girdi.mp3> <cikti_klasoru> [azami_sure_sn=1.2]
Nota başlangıçlarını (spektral akı tepeleri) bulur; her notayı bir sonrakine (en çok azami süreye) kadar keser,
sonunu yumuşatır ve <klasor>/<kit>_NN.wav olarak yazar. Her biri için süre, tepe, temiz başlangıç oranı
(notanın önceki sesin kuyruğuna göre ne kadar baskın olduğu) ve perde/parlaklık özeti basılır.
"""
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np

SR = 44100


def oku(yol):
    ham = subprocess.run(["ffmpeg", "-v", "error", "-i", str(yol), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(ham, np.float32).astype(np.float64)


def yaz(yol, x):
    with wave.open(str(yol), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes())


def baslangiclar(x):
    n, h = 2048, 256
    kare = (len(x) - n) // h
    idx = np.arange(n)[None, :] + h * np.arange(kare)[:, None]
    spek = np.log1p(30 * np.abs(np.fft.rfft(x[idx] * np.hanning(n), axis=1)))
    aki = np.maximum(0, np.diff(spek, axis=0)).sum(1)
    aki = np.concatenate([[0], aki])
    yerel = np.array([aki[max(0, i - 40):i + 40].mean() for i in range(len(aki))])
    esik = yerel * 1.6 + aki.mean() * 0.4
    tepeler = []
    for i in range(1, len(aki) - 1):
        if aki[i] > esik[i] and aki[i] >= aki[i - 1] and aki[i] >= aki[i + 1]:
            if not tepeler or i - tepeler[-1] > int(0.09 * SR / h):
                tepeler.append(i)
    return [t * h for t in tepeler]


def perde(p):
    p = p[:int(0.25 * SR)]
    spek = np.abs(np.fft.rfft(p * np.hanning(len(p)), 8 * len(p)))
    fr = np.fft.rfftfreq(8 * len(p), 1 / SR)
    g = (fr > 150) & (fr < 5000)
    return fr[g][np.argmax(spek[g])]


def main():
    girdi, klasor = Path(sys.argv[1]), Path(sys.argv[2])
    azami = float(sys.argv[3]) if len(sys.argv) > 3 else 1.2
    klasor.mkdir(parents=True, exist_ok=True)
    x = oku(girdi)
    x /= max(1.0, np.abs(x).max())
    bas = baslangiclar(x)
    for n, a in enumerate(bas):
        b = min(bas[n + 1] if n + 1 < len(bas) else len(x), a + int(azami * SR))
        a0 = max(0, a - int(0.006 * SR))
        p = x[a0:b].copy()
        if len(p) < int(0.06 * SR):
            continue
        once = np.sqrt((x[max(0, a0 - int(0.05 * SR)):a0] ** 2).mean() + 1e-12)
        sonra = np.sqrt((p[:int(0.05 * SR)] ** 2).mean() + 1e-12)
        temiz = 20 * np.log10(sonra / once)
        son = min(len(p) // 3, int(0.06 * SR))
        p[-son:] *= np.linspace(1, 0, son) ** 2
        p[:48] *= np.linspace(0, 1, 48)
        ad = f"{girdi.stem}_{n:02d}.wav"
        yaz(klasor / ad, p)
        print(f"{ad}  {a / SR:6.2f}s  süre {len(p) / SR:4.2f}  tepe {np.abs(p).max():.2f}  temiz {temiz:5.1f} dB  perde {perde(p):5.0f} Hz")


if __name__ == "__main__":
    main()
