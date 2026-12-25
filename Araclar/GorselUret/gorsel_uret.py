#!/usr/bin/env python3
"""
CatRoyal AI görsel hattı (API'siz, Gemini aboneliğiyle).

Akış:
  1. `python3 Araclar/GorselUret/gorsel_uret.py galeri` -> http://127.0.0.1:8765 açılır.
  2. Galeride bir sayfanın prompt'unu kopyala, Gemini'ye yapıştır, çıkan görseli indir.
  3. O sayfanın "İndirilenlerden al" düğmesine bas: betik ~/Downloads'taki en yeni Gemini görselini alır,
     arka planı siler, nesneleri tek tek keser, şartnamedeki ölçüye getirir ve aday olarak gösterir.
  4. Beğendiğin adaya tıkla: Unity/Assets/Resources/Gorseller/<anahtar>.png olarak yazılır, oyun hemen kullanır.

Diğer komutlar:
  promptlar            Tüm sayfaların prompt'larını cikti/promptlar.md dosyasına yazar.
  al <sayfa> [dosya]   Dosyayı (verilmezse İndirilenler'deki en yeni görseli) sayfaya atar ve işler.
  kur <sayfa> [sira]   Sayfadaki her anahtarın adayını (sira: 0 en eski, -1 en yeni; varsayılan -1)
                       Resources/Gorseller'e yazar.
  isle <dosya> <sayfa> Bir görseli elle işler (galerisiz).
"""
import html
import json
import shutil
import sys
import time
import urllib.parse
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

KOK = Path(__file__).resolve().parent
PROJE = KOK.parent.parent
GORSELLER = PROJE / "Unity" / "Assets" / "Resources" / "Gorseller"
GELEN = KOK / "gelen"
ADAY = KOK / "aday"
CIKTI = KOK / "cikti"
INDIRILENLER = Path.home() / "Downloads"
UZANTILAR = {".png", ".jpg", ".jpeg", ".webp"}

# arayuz_takimi.py'nin çizdikleri: sayfadan kesilen aday bunların üstüne yazmaz.
KODLA_CIZILEN = {"ui/dugme", "ui/panel"}

# Tahta görselleri ve arayüz simgeleri şartname ölçüsünün iki katı kesilir: telefonda hücre 150-180, kurdele 1200
# piksel çizilir, şartname ölçüsünde bulanır. Oyundaki boyları değişmez; Unity içe aktarıcısı (GorselIceAktarici) tam
# katı görünce PPU'yu da katlar.
KESKIN_GRUPLAR = {"tas", "ozel", "engel", "katman", "hucre", "efekt"}
KESKIN_ONEKLER = ("ui/simge_", "ui/arac_", "ui/serit", "ui/hap", "ui/yuvarlak_dugme")
KESKIN_KAT = 2


# --------------------------------------------------------------------------- veri

def katalog():
    """Şartname anahtarları; ölçüler kesilecek piksel ölçüsüdür (keskin gruplarda şartnamenin iki katı)."""
    tanimlar = json.loads((KOK / "katalog.json").read_text(encoding="utf-8"))
    for tanim in tanimlar:
        if tanim["grup"] in KESKIN_GRUPLAR or tanim["anahtar"].startswith(KESKIN_ONEKLER):
            for alan in ("genislik", "yukseklik", "kenar_payi"):
                tanim[alan] *= KESKIN_KAT
    return {k["anahtar"]: k for k in tanimlar}


def sayfalar():
    return json.loads((KOK / "sayfalar.json").read_text(encoding="utf-8"))["sayfalar"]


def sayfa_bul(sayfa_id):
    for s in sayfalar():
        if s["id"] == sayfa_id:
            return s
    raise KeyError("Sayfa yok: " + sayfa_id)


def kurulu_yol(anahtar):
    return GORSELLER / (anahtar + ".png")


def denetle():
    """Kataloğda olup hiçbir sayfada geçmeyen anahtarları döndürür."""
    sayfadakiler = {o["anahtar"] for s in sayfalar() for satir in s["satirlar"] for o in satir}
    return [a for a in katalog() if a not in sayfadakiler]


# --------------------------------------------------------------------------- prompt

RENK_ADI = {"#FF00FF": "pure magenta (#FF00FF)", "#00FF00": "pure green (#00FF00)",
            "#00FFFF": "pure cyan (#00FFFF)", "#000000": "pure black (#000000)"}


def prompt(sayfa):
    stil = (KOK / "stil.md").read_text(encoding="utf-8").strip()
    satirlar = sayfa["satirlar"]
    en_uzun = max(len(s) for s in satirlar)
    bg = RENK_ADI.get(sayfa["arkaplan"].upper(), sayfa["arkaplan"])
    parcalar = [
        "Create ONE square image (1:1) that is a sprite sheet for a 2D mobile game.",
        "",
        stil,
        "",
        "Sheet content: " + sayfa["aciklama"],
        f"Layout: exactly {len(satirlar)} row(s), up to {en_uzun} item(s) per row, items evenly spaced on a grid,",
        "with WIDE empty gaps between items (at least 1/8 of the image). Rows from top to bottom, items left to right:",
    ]
    for i, satir in enumerate(satirlar, 1):
        parcalar.append(f"Row {i}: " + " | ".join(f"({j}) {o['tarif']}" for j, o in enumerate(satir, 1)))
    parcalar += [
        "",
        f"Background: perfectly flat, solid {bg} everywhere, with no gradient, no floor, no cast shadow, no vignette,",
        "no frame, no labels, no grid lines. Nothing else in the image besides the listed items.",
        "The background color must NOT reflect on or tint the objects; light the objects with neutral white light.",
    ]
    return "\n".join(parcalar)


def promptlari_yaz():
    CIKTI.mkdir(exist_ok=True)
    md = ["# Gemini prompt paketi\n"]
    for s in sayfalar():
        md.append(f"## {s['id']}\n\n```\n{prompt(s)}\n```\n")
    (CIKTI / "promptlar.md").write_text("\n".join(md), encoding="utf-8")
    print("Yazıldı:", CIKTI / "promptlar.md")


# --------------------------------------------------------------------------- işleme

def hex_rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)])


def alfa_cikar(rgb, bg, anahtarlama):
    """rgb: HxWx3 (0..1). Saydamlığı çıkarır, arka plan rengini kenarlardan temizler. HxWx4 döndürür."""
    if anahtarlama == "isik":
        a = np.clip(rgb.max(axis=2) * 1.15, 0, 1)
        renk = np.clip(rgb / np.maximum(a, 1e-3)[..., None], 0, 1)
        return np.dstack([renk, a])

    # Gemini rengi birebir tutturmayabilir: arka planı görselin kenar şeridinden ölç, eşikleri gürültüye göre kur.
    # Tarz çizgisiz olduğu için eşikler dardır; yoksa arka plana yakın renkli nesnelerin kenarı da silinir.
    serit_px = max(4, rgb.shape[0] // 128)
    kenar_piks = np.concatenate([rgb[:serit_px].reshape(-1, 3), rgb[-serit_px:].reshape(-1, 3),
                                 rgb[:, :serit_px].reshape(-1, 3), rgb[:, -serit_px:].reshape(-1, 3)])
    olculen = np.median(kenar_piks, axis=0)
    yayilim = np.percentile(np.linalg.norm(kenar_piks - olculen, axis=1) / np.sqrt(3), 90)
    if yayilim < 0.08 or np.linalg.norm(olculen - bg) / np.sqrt(3) < 0.3:
        bg = olculen
    gurultu = np.percentile(np.linalg.norm(kenar_piks - bg, axis=1) / np.sqrt(3), 90)
    t0 = float(np.clip(gurultu * 1.5, 0.05, 0.14))
    t1 = t0 + 0.12
    d = np.linalg.norm(rgb - bg, axis=2) / np.sqrt(3)
    yakin = d < t1
    if anahtarlama == "kenar":
        etiket, _ = ndimage.label(yakin)
        kenar = np.unique(np.concatenate([etiket[0], etiket[-1], etiket[:, 0], etiket[:, -1]]))
        kenar = kenar[kenar != 0]
        bolge = np.isin(etiket, kenar)
        # Kapalı boşluklar (çan halkasının içi gibi): arka plana neredeyse birebir eşit, kenara bağlı olmayan delikler.
        delik, _ = ndimage.label((d < t0 * 1.2) & ~bolge)
        boy = np.bincount(delik.ravel())
        boy[0] = 0
        bolge |= ndimage.binary_dilation(boy[delik] >= 20, iterations=2) & yakin
    else:
        bolge = yakin
    a = np.where(bolge, np.clip((d - t0) / (t1 - t0), 0, 1), 1.0)

    # Kenar şeridi: çizgisiz tarzda nesne kenarı arka planla karışır. Her kenar pikselinin "ön rengini" en yakın
    # iç pikselden alıp saydamlığı c = a*F + (1-a)*B karışımından çöz; böylece kenarda arka plan tonu kalmaz.
    renk = rgb.copy()
    ic = ~ndimage.binary_dilation(bolge, iterations=4)
    if ic.any():
        _, (iy, ix) = ndimage.distance_transform_edt(~ic, return_indices=True)
        on = rgb[iy, ix]
        serit = ndimage.binary_dilation(bolge, iterations=3) & ~ic & (a > 0)
        fb = on[serit] - bg
        a_tah = np.clip(((rgb[serit] - bg) * fb).sum(1) / ((fb * fb).sum(1) + 1e-6), 0, 1)
        a[serit] = np.minimum(a[serit], a_tah)
        ayik = np.clip((rgb[serit] - (1 - a_tah[:, None]) * bg) / np.maximum(a_tah, 1e-3)[:, None], 0, 1)
        renk[serit] = np.where((a_tah > 0.35)[:, None], ayik, on[serit])
    return np.dstack([renk, a])


def bilesenler(alfa):
    """Ayrı nesneleri bulur: [(y0, y1, x0, x1, maske)], parçalı nesneler yakınlıkla birleşir."""
    maske = alfa > 0.5
    boy = max(alfa.shape)
    birlesik = ndimage.binary_dilation(maske, iterations=max(2, int(boy * 0.012)))
    etiket, n = ndimage.label(birlesik)
    sonuc = []
    for i, dilim in enumerate(ndimage.find_objects(etiket), 1):
        bolge = (etiket[dilim] == i) & maske[dilim]
        alan = int(bolge.sum())
        if alan == 0:
            continue
        ys, xs = np.nonzero(bolge)
        y0, x0 = dilim[0].start + ys.min(), dilim[1].start + xs.min()
        y1, x1 = dilim[0].start + ys.max() + 1, dilim[1].start + xs.max() + 1
        tam = np.zeros_like(maske)
        tam[dilim] = etiket[dilim] == i
        sonuc.append({"y0": y0, "y1": y1, "x0": x0, "x1": x1, "alan": alan, "bolge": tam})
    if not sonuc:
        return []
    en_buyuk = max(b["alan"] for b in sonuc)
    return [b for b in sonuc if b["alan"] >= en_buyuk * 0.02]


def satirlara_diz(parcalar, beklenen):
    """Nesneleri satırlara ayırır ve beklenen düzenle eşler. (eşleşme listesi, hata) döndürür."""
    toplam = sum(beklenen)
    parcalar = sorted(parcalar, key=lambda b: -b["alan"])
    # Fazlalık küçük kırıntıları (logo, kıvılcım) at.
    while len(parcalar) > toplam:
        medyan = np.median([b["alan"] for b in parcalar[:toplam]])
        if parcalar[-1]["alan"] < medyan * 0.3:
            parcalar.pop()
        else:
            break
    if len(parcalar) != toplam:
        return None, f"{len(parcalar)} nesne bulundu, {toplam} bekleniyordu"

    parcalar.sort(key=lambda b: (b["y0"] + b["y1"]) / 2)
    yukseklik = np.median([b["y1"] - b["y0"] for b in parcalar])
    satirlar, simdiki = [], [parcalar[0]]
    for b in parcalar[1:]:
        orta = np.mean([(p["y0"] + p["y1"]) / 2 for p in simdiki])
        if (b["y0"] + b["y1"]) / 2 - orta > yukseklik * 0.5:
            satirlar.append(simdiki)
            simdiki = [b]
        else:
            simdiki.append(b)
    satirlar.append(simdiki)
    if [len(s) for s in satirlar] != list(beklenen):
        return None, f"satırlar {[len(s) for s in satirlar]} bulundu, {list(beklenen)} bekleniyordu"
    return [p for s in satirlar for p in sorted(s, key=lambda b: b["x0"])], None


def olcekle(rgba, parca, tanim, mod):
    y0, y1, x0, x1 = parca["y0"], parca["y1"], parca["x0"], parca["x1"]
    kesit = rgba[y0:y1, x0:x1].copy()
    kesit[..., 3] *= parca["bolge"][y0:y1, x0:x1]
    resim = Image.fromarray((kesit * 255 + 0.5).astype(np.uint8), "RGBA")
    g, y, p = tanim["genislik"], tanim["yukseklik"], tanim["kenar_payi"]
    if mod == "dokuz":
        return resim.resize((g, y), Image.LANCZOS)
    ic_g, ic_y = g - 2 * p, y - 2 * p
    oran = min(ic_g / resim.width, ic_y / resim.height)
    yeni = resim.resize((max(1, round(resim.width * oran)), max(1, round(resim.height * oran))), Image.LANCZOS)
    tuval = Image.new("RGBA", (g, y), (0, 0, 0, 0))
    tuval.paste(yeni, ((g - yeni.width) // 2, (y - yeni.height) // 2))
    return tuval


def tasma_temizle(resim, bg):
    """Arka plan rengine kayan pikselleri (ör. macenta parıltı) saydamlaştırır ve renklerini arındırır.
    Yalnız arka plan renginde öğe bulunmayan nesnelerde kullanılır: mor bir nesneye uygulanırsa onu da siler."""
    a = np.asarray(resim, dtype=np.float64) / 255.0
    yuksek, dusuk = bg > 0.5, bg <= 0.5
    if not yuksek.any() or not dusuk.any():
        return resim
    rgb = a[..., :3]
    m = np.clip(rgb[..., yuksek].min(axis=2) - rgb[..., dusuk].max(axis=2), 0, 1)
    a[..., 3] *= np.clip(1 - m * 1.6, 0, 1)
    for k in np.nonzero(yuksek)[0]:
        rgb[..., k] -= m
    a[..., :3] = np.clip(rgb, 0, 1)
    return Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGBA")


def kutu_temizle(resim, bg, kutular):
    """Nesnenin bir köşesine karışan arka planı çözer: bomba fitilinin parıltısı, kurdele ilmeğinin içi gibi.
    Her kutu {"kutu": [x0, y0, x1, y1], "esik": 0.02, "sonme": [cx, cy, r0, r1]}; ölçüler görselin oranıdır. Eşiğin
    altındaki piksele dokunulmaz; sönme verilirse kalan parıltı merkezden r0 ile r1 arasında kaybolur ve sıcak renge
    çekilir. Yalnız arka planın iki kanalı doluyken çalışır (macenta, camgöbeği)."""
    a = np.asarray(resim, dtype=np.float64) / 255.0
    yuksek, dusuk = bg > 0.5, bg <= 0.5
    if yuksek.sum() != 2:
        return resim
    boy, en = a.shape[:2]
    y, x = np.mgrid[0:boy, 0:en]
    for k in kutular:
        x0, y0, x1, y1 = k["kutu"]
        ic = (x >= x0 * en) & (x < x1 * en) & (y >= y0 * boy) & (y < y1 * boy)
        rgb = a[..., :3]
        m = np.clip(rgb[..., yuksek].min(axis=2) - rgb[..., dusuk].max(axis=2), 0, 1) * ic
        esik = k.get("esik", 0.02)
        m *= np.clip((m - esik) / 0.08, 0, 1)
        kalan = np.clip(1 - m, 0, 1)
        ayik = np.clip((rgb - m[..., None] * bg) / np.maximum(kalan, 0.05)[..., None], 0, 1)
        saydam = np.clip((kalan - 0.08) / 0.92, 0, 1)
        if "sonme" in k:
            cx, cy, r0, r1 = k["sonme"]
            uzak = np.hypot(x / en - cx, y / boy - cy)
            solma = np.clip((r1 - uzak) / (r1 - r0), 0, 1)
            solma = solma * solma * (3 - 2 * solma)
            pay = np.clip(m * 6, 0, 1)
            saydam *= 1 - pay + pay * solma
            sicak = ayik.copy()
            sicak[..., 1] = np.maximum(ayik[..., 1], 0.55 * ayik[..., 0])
            sicak[..., 2] = np.minimum(ayik[..., 2], 0.75 * sicak[..., 1])
            ayik = ayik * (1 - pay[..., None]) + sicak * pay[..., None]
        a[..., :3] = np.where((m > 0)[..., None], ayik, rgb)
        a[..., 3] *= saydam
    return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def kenar_temizle(resim):
    """Sert kenarlı nesnenin çevresini temizler: neredeyse görünmez pikselleri siler, yarı saydam kenarın ve boşluğun
    rengini en yakın dolu pikselden alır. Yoksa küçültmeden kalan beyaz kırıntılar sıkıştırılmış dokuda çizgi olur."""
    k = np.asarray(resim).copy()
    a = k[..., 3].astype(np.float64)
    a = np.clip((a - 12) * 255 / 243, 0, 255)
    dolu = a >= 235
    if not dolu.any():
        return resim
    _, (iy, ix) = ndimage.distance_transform_edt(~dolu, return_indices=True)
    k[..., :3] = np.where((a < 170)[..., None], k[iy, ix, :3], k[..., :3])
    k[..., 3] = (a + 0.5).astype(np.uint8)
    return Image.fromarray(k, "RGBA")


def yumusak_mi(tanim, nesne):
    """Işık, parıltı ve buz gibi yarı saydam görsel mi (kenarı temizlenmez)?"""
    return tanim["grup"] == "efekt" or bool(nesne.get("renk_temizle")) or "opaklik" in nesne


def isle(dosya, sayfa):
    """Bir Gemini görselini işler; adayları aday/<anahtar>/<dosya>.png'ye yazar. Hata metni ya da None."""
    tanimlar = katalog()
    rgb = np.asarray(Image.open(dosya).convert("RGB"), dtype=np.float64) / 255.0
    rgba = alfa_cikar(rgb, hex_rgb(sayfa["arkaplan"]), sayfa.get("anahtarlama", "kenar"))
    eslesme, hata = satirlara_diz(bilesenler(rgba[..., 3]), [len(s) for s in sayfa["satirlar"]])
    if hata:
        return hata
    nesneler = [o for satir in sayfa["satirlar"] for o in satir]
    for nesne, parca in zip(nesneler, eslesme):
        tanim = tanimlar.get(nesne["anahtar"])
        if tanim is None or nesne["anahtar"] in KODLA_CIZILEN:
            continue
        hedef = ADAY / nesne["anahtar"] / (Path(dosya).stem + ".png")
        hedef.parent.mkdir(parents=True, exist_ok=True)
        resim = olcekle(rgba, parca, tanim, nesne.get("mod"))
        if not yumusak_mi(tanim, nesne):
            resim = kenar_temizle(resim)
        if nesne.get("temiz_kutular"):  # nesnenin yalnız bir köşesine karışan arka plan (bombanın kıvılcımı gibi)
            resim = kutu_temizle(resim, hex_rgb(sayfa["arkaplan"]), nesne["temiz_kutular"])
        if nesne.get("renk_temizle"):  # parıltıya karışan arka plan rengini saydamlığa çevir (halka parıltısı gibi)
            resim = tasma_temizle(resim, hex_rgb(sayfa["arkaplan"]))
        if "opaklik" in nesne:  # taşın üstüne binen yarı saydam katmanlar (buz gibi)
            a = np.asarray(resim, dtype=np.float64)
            a[..., 3] *= float(nesne["opaklik"])
            resim = Image.fromarray((a + 0.5).astype(np.uint8), "RGBA")
        resim.save(hedef)
    return None


# --------------------------------------------------------------------------- gelen kutusu

def gelen_dosyalari():
    GELEN.mkdir(exist_ok=True)
    return sorted((p for p in GELEN.iterdir() if p.suffix.lower() in UZANTILAR), key=lambda p: p.stat().st_mtime)


def sayfa_dosyalari(sayfa_id):
    return [p for p in gelen_dosyalari() if p.name.startswith(sayfa_id + "__")]


def _kayit():
    """İndirilenler'den alınanların kaydı: yalnız hat başladıktan sonra inen görseller aday sayılır."""
    yol = GELEN / ".alinanlar.json"
    veri = json.loads(yol.read_text()) if yol.exists() else None
    if not isinstance(veri, dict):
        veri = {"zaman": time.time(), "alinanlar": veri or []}
        GELEN.mkdir(exist_ok=True)
        yol.write_text(json.dumps(veri))
    return yol, veri


def gelene_kopyala(kaynak, sayfa_id):
    """Bir görseli bu sayfanın gelen dosyası yapar ve işler. (dosya, hata) döndürür."""
    kaynak = Path(kaynak)
    hedef = GELEN / f"{sayfa_id}__{int(time.time() * 1000)}{kaynak.suffix.lower()}"
    GELEN.mkdir(exist_ok=True)
    shutil.copy2(kaynak, hedef)
    yol, veri = _kayit()
    veri["alinanlar"] = sorted(set(veri["alinanlar"]) | {kaynak.name})
    yol.write_text(json.dumps(veri))
    return hedef, isle(hedef, sayfa_bul(sayfa_id))


def indirilenden_al(sayfa_id):
    """~/Downloads'a hat başladıktan sonra inen, henüz alınmamış en yeni görseli bu sayfaya atar
    (Gemini 'Gemini_Generated_Image_*', Flow ise prompt'tan türeyen bir ad verir)."""
    _, veri = _kayit()
    adaylar = [p for p in INDIRILENLER.iterdir()
               if p.suffix.lower() in UZANTILAR and p.name not in veri["alinanlar"]
               and p.stat().st_mtime >= veri["zaman"]]
    if not adaylar:
        return None, "İndirilenler klasöründe yeni görsel yok."
    return gelene_kopyala(max(adaylar, key=lambda p: p.stat().st_mtime), sayfa_id)


# --------------------------------------------------------------------------- galeri

CSS = """
body{font-family:-apple-system,system-ui,sans-serif;margin:0;background:#1e1b24;color:#eee}
header{position:sticky;top:0;background:#2a2533;padding:12px 20px;z-index:2;display:flex;gap:16px;align-items:center}
main{padding:20px;max-width:1300px;margin:auto}
section{background:#2a2533;border-radius:12px;padding:16px;margin-bottom:20px}
h2{margin:0 0 8px} .eksik{color:#ffb36b} .tamam{color:#7be08a} .hata{color:#ff7b7b}
textarea{width:100%;height:120px;background:#14121a;color:#ddd;border:1px solid #444;border-radius:6px;font:12px monospace}
button{background:#7c5cff;color:#fff;border:0;border-radius:6px;padding:7px 12px;cursor:pointer;font-weight:600}
button.ikincil{background:#444}
.anahtar{display:inline-block;vertical-align:top;margin:8px 10px 8px 0;padding:8px;background:#1e1b24;border-radius:8px}
.anahtar b{display:block;font-size:12px;margin-bottom:4px}
.adaylar{display:flex;gap:6px;flex-wrap:wrap}
.aday{width:84px;height:84px;object-fit:contain;cursor:pointer;border:3px solid transparent;border-radius:6px;
 background:repeating-conic-gradient(#555 0 25%,#333 0 50%) 0 0/16px 16px}
.aday.secili{border-color:#7be08a} .ham{max-height:160px;border-radius:6px;margin:4px}
.tahta{display:grid;grid-template-columns:repeat(7,56px);gap:0;background:#3a5f3a;padding:10px;border-radius:10px;width:max-content}
.tahta div{width:56px;height:56px;background-size:contain;position:relative}
.tahta img{position:absolute;inset:0;width:100%;height:100%}
"""

JS = """
async function istek(yol, veri){
  const r = await fetch(yol,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(veri||{})});
  const t = await r.text(); if(t) alert(t); location.reload();
}
function kopyala(id){navigator.clipboard.writeText(document.getElementById(id).value);}
"""


def url(yol):
    return "/dosya?y=" + urllib.parse.quote(str(Path(yol).relative_to(PROJE)))


def tahta_onizleme():
    zemin = kurulu_yol("hucre/zemin")
    hucreler = []
    rng = np.random.default_rng(3)
    for _ in range(49):
        renk = int(rng.integers(0, 6))
        tas = kurulu_yol(f"tas/renk_{renk}")
        ic = f'<img src="{url(zemin)}">' if zemin.exists() else ""
        if tas.exists():
            ic += f'<img src="{url(tas)}">'
        hucreler.append(f"<div>{ic}</div>")
    return '<div class="tahta">' + "".join(hucreler) + "</div>"


def galeri_html():
    tanimlar = katalog()
    kullanilan = [a for a, t in tanimlar.items() if t["kullaniliyor"]]
    kurulu = sum(1 for a in kullanilan if kurulu_yol(a).exists())
    parca = [f"<html><head><meta charset='utf-8'><title>CatRoyal görsel hattı</title><style>{CSS}</style>"
             f"<script>{JS}</script></head><body><header><b>CatRoyal görsel hattı</b>"
             f"<span>{kurulu}/{len(kullanilan)} oyunda kullanılan anahtar dolu</span></header><main>"]
    disarida = denetle()
    if disarida:
        parca.append(f"<section class='hata'>Hiçbir sayfada olmayan anahtarlar: {', '.join(disarida)}</section>")
    parca.append(f"<section><h2>Tahta önizlemesi</h2>{tahta_onizleme()}</section>")

    for s in sayfalar():
        anahtarlar = [o["anahtar"] for satir in s["satirlar"] for o in satir]
        eksik = [a for a in anahtarlar if not kurulu_yol(a).exists()]
        durum = f"<span class='eksik'>{len(eksik)} eksik</span>" if eksik else "<span class='tamam'>tamam</span>"
        pid = "p_" + s["id"]
        parca.append(f"<section id='{s['id']}'><h2>{s['id']} · {durum}</h2>"
                     f"<textarea id='{pid}' readonly>{html.escape(prompt(s))}</textarea><br>"
                     f"<button onclick=\"kopyala('{pid}')\">Prompt'u kopyala</button> "
                     f"<button onclick=\"istek('/al',{{sayfa:'{s['id']}'}})\">İndirilenlerden al</button><div>")
        for d in sayfa_dosyalari(s["id"]):
            parca.append(f"<img class='ham' src='{url(d)}' title='{d.name}'>")
        parca.append("</div>")
        for a in anahtarlar:
            kur = kurulu_yol(a)
            kur_bayt = kur.read_bytes() if kur.exists() else None
            adaylar = sorted((ADAY / a).glob("*.png"), key=lambda p: -p.stat().st_mtime) if (ADAY / a).exists() else []
            resimler = []
            for ad in adaylar:
                secili = " secili" if kur_bayt is not None and ad.read_bytes() == kur_bayt else ""
                resimler.append(f"<img class='aday{secili}' src='{url(ad)}' title='{ad.name}' "
                                f"onclick=\"istek('/sec',{{anahtar:'{a}',aday:'{ad.name}'}})\">")
            renk = "tamam" if kur.exists() else "eksik"
            parca.append(f"<div class='anahtar'><b class='{renk}'>{a}</b><div class='adaylar'>"
                         + ("".join(resimler) or "<i>aday yok</i>") + "</div></div>")
        parca.append("</section>")
    parca.append("</main></body></html>")
    return "".join(parca)


class Isleyici(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def gonder(self, kod, govde, tur="text/html; charset=utf-8"):
        veri = govde if isinstance(govde, bytes) else govde.encode("utf-8")
        self.send_response(kod)
        self.send_header("Content-Type", tur)
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(veri)

    def do_GET(self):
        u = urllib.parse.urlparse(self.path)
        if u.path == "/":
            return self.gonder(200, galeri_html())
        if u.path == "/dosya":
            yol = (PROJE / urllib.parse.parse_qs(u.query)["y"][0]).resolve()
            izinli = any(yol.is_relative_to(k) for k in (GELEN, ADAY, GORSELLER))
            if not izinli or not yol.is_file():
                return self.gonder(404, "yok")
            tur = "image/png" if yol.suffix == ".png" else "image/jpeg"
            return self.gonder(200, yol.read_bytes(), tur)
        self.gonder(404, "yok")

    def do_POST(self):
        uzunluk = int(self.headers.get("Content-Length", 0))
        veri = json.loads(self.rfile.read(uzunluk) or b"{}")
        try:
            if self.path == "/al":
                dosya, hata = indirilenden_al(veri["sayfa"])
                if dosya is None:
                    return self.gonder(200, hata)
                return self.gonder(200, ("Kesme başarısız: " + hata + ". Görsel gelen/ klasöründe; Gemini'den yeniden "
                                         "üretmeyi dene.") if hata else "")
            if self.path == "/sec":
                anahtar = veri["anahtar"]
                if anahtar not in katalog() or "/" in veri["aday"] or ".." in veri["aday"]:
                    return self.gonder(400, "Geçersiz seçim")
                hedef = kurulu_yol(anahtar)
                hedef.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(ADAY / anahtar / veri["aday"], hedef)
                return self.gonder(200, "")
        except Exception as e:  # galeri açık kalsın, hatayı göster
            return self.gonder(200, f"Hata: {e}")
        self.gonder(404, "yok")


def galeri(port=8765):
    _kayit()
    sunucu = ThreadingHTTPServer(("127.0.0.1", port), Isleyici)
    print(f"Galeri: http://127.0.0.1:{port}  (durdurmak için Ctrl+C)")
    sunucu.serve_forever()


if __name__ == "__main__":
    komut = sys.argv[1] if len(sys.argv) > 1 else "galeri"
    if komut == "galeri":
        galeri(int(sys.argv[2]) if len(sys.argv) > 2 else 8765)
    elif komut == "promptlar":
        promptlari_yaz()
    elif komut == "al":
        _, h = gelene_kopyala(sys.argv[3], sys.argv[2]) if len(sys.argv) > 3 else indirilenden_al(sys.argv[2])
        print(h or "Tamam")
    elif komut == "kur":
        # Sayfadaki her anahtarın en yeni adayını oyuna yazar (galeriden sonra değiştirilebilir).
        for satir in sayfa_bul(sys.argv[2])["satirlar"]:
            for o in satir:
                if o["anahtar"] in KODLA_CIZILEN:
                    continue
                adaylar = sorted((ADAY / o["anahtar"]).glob("*.png"), key=lambda p: p.stat().st_mtime)
                sira = int(sys.argv[3]) if len(sys.argv) > 3 else -1
                if adaylar:
                    adaylar = [adaylar[max(-len(adaylar), min(sira, len(adaylar) - 1))]]
                    kurulu_yol(o["anahtar"]).parent.mkdir(parents=True, exist_ok=True)
                    shutil.copyfile(adaylar[-1], kurulu_yol(o["anahtar"]))
                    print("kuruldu:", o["anahtar"])
    elif komut == "karakter":
        # Tek karakter görseli: arka planı sil, en büyük nesneyi kes, kare tuvale sığdır.
        # karakter <dosya> <cikti.png> [arkaplan=#00FF00] [boyut=1024]
        bg = sys.argv[4] if len(sys.argv) > 4 else "#00FF00"
        boyut = int(sys.argv[5]) if len(sys.argv) > 5 else 1024
        rgb = np.asarray(Image.open(sys.argv[2]).convert("RGB"), dtype=np.float64) / 255.0
        rgba = alfa_cikar(rgb, hex_rgb(bg), "kenar")
        parca = max(bilesenler(rgba[..., 3]), key=lambda b: b["alan"])
        tanim = {"genislik": boyut, "yukseklik": boyut, "kenar_payi": boyut // 40}
        Path(sys.argv[3]).parent.mkdir(parents=True, exist_ok=True)
        olcekle(rgba, parca, tanim, None).save(sys.argv[3])
        print("Yazıldı:", sys.argv[3])
    elif komut == "isle":
        h = isle(sys.argv[2], sayfa_bul(sys.argv[3]))
        print(h or "Tamam")
    else:
        print(__doc__)
