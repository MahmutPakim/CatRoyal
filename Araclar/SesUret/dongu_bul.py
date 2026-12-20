"""Uzun bir müzik parçasından dikişsiz döngü çıkarır.

Kullanım: python3 dongu_bul.py <girdi.mp3> <cikti.wav> [bas_min bas_max son_min son_max] [hedef_rms_db]
Başlangıç ve bitiş adayları arasında, ses rengi (kroma + enerji) birkaç saniye boyunca en çok benzeyen çifti seçer,
dalga biçimiyle milisaniye düzeyinde hizalar ve dönüş noktasını eşit güçlü çapraz geçişle örter.
"""
import subprocess
import sys
import tempfile
import wave
from pathlib import Path

import numpy as np

SR = 44100
HOP = 1024


def oku(yol):
    ham = subprocess.run(["ffmpeg", "-v", "error", "-i", str(yol), "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(ham, np.float32).reshape(-1, 2).astype(np.float64)


def ozellikler(m):
    pencere = np.hanning(4096)
    kare = (len(m) - 4096) // HOP
    idx = np.arange(4096)[None, :] + HOP * np.arange(kare)[:, None]
    spek = np.abs(np.fft.rfft(m[idx] * pencere, axis=1))
    fr = np.fft.rfftfreq(4096, 1 / SR)
    gecerli = (fr > 60) & (fr < 5000)
    sinif = (np.round(12 * np.log2(fr[gecerli] / 440.0)) % 12).astype(int)
    kroma = np.zeros((kare, 12))
    for k in range(12):
        kroma[:, k] = spek[:, gecerli][:, sinif == k].sum(1)
    kroma /= kroma.sum(1, keepdims=True) + 1e-9
    enerji = np.log(spek.sum(1) + 1e-9)
    # Vuruş zarfı: spektral akı (ritim hizası için).
    aki = np.maximum(0, np.diff(np.log(spek + 1e-6), axis=0)).sum(1)
    aki = np.concatenate([[0], aki])
    aki = (aki - aki.mean()) / (aki.std() + 1e-9)
    return kroma, enerji, aki


def benzerlik(kroma, enerji, aki, a, b, uz):
    ka, kb = kroma[a:a + uz], kroma[b:b + uz]
    kos = (ka * kb).sum() / (np.linalg.norm(ka) * np.linalg.norm(kb) + 1e-9)
    en = -np.abs(enerji[a:a + uz] - enerji[b:b + uz]).mean()
    rit = np.corrcoef(aki[a:a + uz], aki[b:b + uz])[0, 1]
    return kos * 2 + en * 0.5 + rit


def main():
    girdi, cikti = Path(sys.argv[1]), Path(sys.argv[2])
    sinir = [float(v) for v in sys.argv[3:7]] if len(sys.argv) >= 7 else [5, 40, 110, 160]
    hedef = float(sys.argv[7]) if len(sys.argv) >= 8 else -18.0
    x = oku(girdi)
    m = x.mean(1)
    kroma, enerji, aki = ozellikler(m)
    fps = SR / HOP
    uz = int(4 * fps)  # 4 saniyelik pencere
    en_iyi = (-1e9, 0, 0)
    for a in range(int(sinir[0] * fps), int(sinir[1] * fps), 2):
        for b in range(int(sinir[2] * fps), int(sinir[3] * fps), 2):
            s = benzerlik(kroma, enerji, aki, a, b, uz)
            if s > en_iyi[0]:
                en_iyi = (s, a, b)
    s, a, b = en_iyi
    A, B = a * HOP, b * HOP
    # İnce hizalama: B'yi ±40 ms kaydırıp dalga biçimi ilintisini en büyüt.
    w = int(0.5 * SR)
    kay = int(0.04 * SR)
    ref = m[A:A + w]
    en, en_k = -1e9, 0
    for k in range(-kay, kay + 1, 8):
        c = float(np.dot(ref, m[B + k:B + k + w]))
        if c > en:
            en, en_k = c, k
    B += en_k
    print(f"başlangıç {A / SR:.2f} sn, bitiş {B / SR:.2f} sn, döngü {(B - A) / SR:.1f} sn, puan {s:.3f}")

    # Döngü: x[A:B]; sonu, A'dan önceki parçayla eşit güçlü geçişle örtülür (dönüşte x[A] doğal devamıdır).
    F = int(1.5 * SR)
    dongu = x[A:B].copy()
    t = np.linspace(0, np.pi / 2, F)[:, None]
    dongu[-F:] = dongu[-F:] * np.cos(t) + x[A - F:A] * np.sin(t)

    rms = np.sqrt((dongu ** 2).mean())
    dongu *= 10 ** (hedef / 20) / (rms + 1e-9)
    tepe = np.abs(dongu).max()
    if tepe > 0.98:
        dongu *= 0.98 / tepe
    print(f"rms hedef {hedef} dB, tepe {np.abs(dongu).max():.2f}")

    with tempfile.TemporaryDirectory() as gecici:
        wav = Path(gecici) / "d.wav"
        with wave.open(str(wav), "wb") as f:
            f.setnchannels(2)
            f.setsampwidth(2)
            f.setframerate(SR)
            f.writeframes((np.clip(dongu, -1, 1) * 32767).astype(np.int16).tobytes())
        if cikti.suffix.lower() == ".wav":
            cikti.write_bytes(wav.read_bytes())
        else:
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(wav), str(cikti)], check=True)
        dinle = cikti.with_name(cikti.stem + "_dinle.m4a")
        iki = Path(gecici) / "iki.wav"
        with wave.open(str(iki), "wb") as f:
            f.setnchannels(2)
            f.setsampwidth(2)
            f.setframerate(SR)
            son = dongu[-int(12 * SR):]
            bas = dongu[:int(12 * SR)]
            f.writeframes((np.clip(np.concatenate([son, bas]), -1, 1) * 32767).astype(np.int16).tobytes())
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(iki), "-c:a", "aac", "-b:a", "192k", str(dinle)], check=True)
    print("yazıldı:", cikti, "ve dönüş noktası dinleme kopyası:", dinle.name)


if __name__ == "__main__":
    main()
