"""Ana ekran simgeleri ve iki kart resminin Blender yarısı.

Kullanım: ciz.sh simgeler_ana [--kisa] [ad ...]    sonra: python3 simgeler_ana_bitir.py [ad ...]

Her simge kendi boş sahnesinde kurulur; kamera aynı açıdan (hafif yukarıdan) bakar ve nesneyi kareye oturtur, ışık hep
sol üsttendir. Birim simgeye göredir: nesneler yaklaşık 2 birim, önleri -y yönüne bakar.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector

import darphane as dp
import takim as t
import zindan as zn


def _yukle(ad):
    """Sahne dosyasını araç takımı olarak yükler: içe aktarınca kendi çizimini başlatan son main() satırı atlanır."""
    import types
    yol = os.path.join(os.path.dirname(os.path.abspath(__file__)), ad + ".py")
    kaynak = open(yol, encoding="utf-8").read().rstrip()
    if kaynak.endswith("\nmain()"):
        kaynak = kaynak[:-len("main()")]
    m = types.ModuleType(ad)
    m.__file__ = yol
    exec(compile(kaynak, yol, "exec"), m.__dict__)
    return m


ym = _yukle("yumak")

R = math.radians
BAKIS = R(13)          # kameranın yukarıdan bakış açısı
UZAK = 13.0


# ---------------------------------------------------------------- malzemeler
def MOR(): return dp.malz("s_mor", (0.33, 0.055, 0.76), (0.225, 0.025, 0.60), 0.45, puruz=0.24, kabart=0.0, kenar=0.45, kaplama=0.7, desen=0.8, ao=0.6)
def MOR_ACIK(): return dp.malz("s_mor_acik", (0.50, 0.17, 0.92), (0.37, 0.09, 0.80), 0.4, puruz=0.24, kabart=0.0, kenar=0.45, kaplama=0.7, desen=0.8, ao=0.6)
def MOR_KOYU(): return dp.malz("s_mor_koyu", (0.13, 0.025, 0.30), (0.09, 0.015, 0.22), 0.4, puruz=0.35, kabart=0.0, kenar=0.4, kaplama=0.4, desen=0.8)
def KADIFE(): return dp.malz("s_kadife", (0.38, 0.09, 0.72), (0.26, 0.05, 0.55), 0.45, puruz=0.55, kabart=0.04, kenar=0.25, desen=1.2, ao=0.7, kaplama=0.15)
def ALTIN(): return dp.malz("s_altin", (1.0, 0.72, 0.10), (1.0, 0.56, 0.035), 0.62, puruz=0.22, metal=0.42, kabart=0.0, kenar=0.6, ao=0.65, desen=0.9, kaplama=0.4)
def ALTIN_KOYU(): return dp.malz("s_altin_koyu", (0.86, 0.42, 0.055), (0.70, 0.29, 0.03), 0.5, puruz=0.3, metal=0.5, kabart=0.0, kenar=0.5, ao=0.7, kaplama=0.3)
def GUMUS(): return dp.malz("s_gumus", (0.80, 0.87, 1.0), (0.56, 0.64, 0.90), 0.8, puruz=0.2, metal=0.55, kabart=0.0, kenar=0.5, ao=0.6, kaplama=0.5)
def KREM(): return dp.malz("s_krem", (1.0, 0.93, 0.75), (1.0, 0.87, 0.64), 0.3, puruz=0.35, kabart=0.0, kenar=0.2, ao=0.65, desen=0.6, kaplama=0.4)
def TAS(): return dp.malz("s_tas", (1.0, 0.84, 0.60), (0.92, 0.70, 0.45), 0.35, puruz=0.55, kabart=0.05, kenar=0.5, ao=0.75, desen=1.4, kaplama=0.15)
def KIRMIZI(): return dp.malz("s_kirmizi", (0.92, 0.035, 0.05), (0.78, 0.012, 0.035), 0.5, puruz=0.18, kabart=0.0, kenar=0.25, kaplama=0.9, ao=0.5)
def PEMBE(): return dp.malz("s_pembe", (1.0, 0.40, 0.46), (0.94, 0.28, 0.36), 0.35, puruz=0.3, kabart=0.0, kenar=0.3, kaplama=0.6)
def MAVI(): return dp.malz("s_mavi", (0.08, 0.45, 0.95), (0.04, 0.32, 0.85), 0.4, puruz=0.2, kabart=0.0, kenar=0.3, kaplama=0.8)
def YESIL(): return dp.malz("s_yesil", (0.20, 0.72, 0.12), (0.10, 0.55, 0.07), 0.4, puruz=0.2, kabart=0.0, kenar=0.3, kaplama=0.8)
def AHSAP(): return dp.malz("s_ahsap", (0.66, 0.30, 0.095), (0.42, 0.155, 0.042), 0.4, puruz=0.42, damar=True, desen=1.5, kabart=0.2, kenar=0.5, kaplama=0.35)
def KARANLIK(): return dp.malz("s_karanlik", (0.075, 0.018, 0.14), (0.05, 0.01, 0.10), 0.0, puruz=0.6, kabart=0.0, kenar=0.0)
def SICAK(guc=1.6): return bpy.data.materials.get("s_sicak") or t.isik_malzemesi("s_sicak", (1.0, 0.50, 0.085), guc)


# ---------------------------------------------------------------- ortak parçalar
def don(nesneler, yaw=0.0, pitch=0.0, roll=0.0, yer=(0, 0, 0), olcek=1.0):
    """Parçaları birlikte döndürür: önce yana yatış (roll), sonra öne eğim (pitch), sonra dönüş (yaw)."""
    bpy.context.view_layer.update()
    m = Matrix.Translation(Vector(yer)) @ Matrix.Rotation(R(yaw), 4, "Z") @ Matrix.Rotation(R(pitch), 4, "X") @ Matrix.Rotation(R(roll), 4, "Y") @ Matrix.Scale(olcek, 4)
    kok = bpy.data.objects.new("grup", None)
    bpy.context.scene.collection.objects.link(kok)
    kume = set(nesneler)
    for o in nesneler:
        if o.parent in kume:
            continue
        ust = o
        while ust.parent is not None:
            ust = ust.parent
        if ust is not kok:
            ust.parent = kok
    kok.matrix_world = m
    return nesneler


def tas_kesim(ad, x, y, z, b, mat=None, yuz_mat=None):
    """Altın yuvalı, eşkenar dörtgen kesme taş; öne bakar."""
    mat = mat or KIRMIZI()
    p = [t.cokgen(ad + "y", [(0, 1.32 * b), (b, 0), (0, -1.32 * b), (-b, 0)], 0.05 * b, (x, y, z), yuz_mat or ALTIN(), pah=0.17 * b)]
    k = [(0, 1.05 * b), (0.78 * b, 0), (0, -1.05 * b), (-0.78 * b, 0)]
    ic = [(a * 0.55, c * 0.55) for a, c in k]
    kose = [(a, 0, c) for a, c in k] + [(a, -0.30 * b, c) for a, c in ic]
    yuz = [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)] + [(4, 5, 6, 7)]
    o = dp.ag(ad, kose, yuz, mat, (x, y - 0.18 * b, z))
    for q in o.data.polygons:
        q.use_smooth = False
    return p + [o]


def tac(ad, r, boy, yer, dilim=5, ic=None, taslar=True, basla=-90):
    """Kraliyet tacı: dışa açılan, uçları boncuklu, dilimli çember."""
    x0, y0, z0 = yer
    n, m, kose, yuz = 200, 12, [], []
    def yari(v): return r * (1 + 0.24 * v ** 1.4)
    for i in range(n):
        a = 2 * math.pi * i / n
        f = ((a - R(basla)) / (2 * math.pi) * dilim + 0.5) % 1.0 - 0.5     # 0: dilimin ucu
        h = 0.42 + 0.58 * (1 - min(1, abs(f) * 2 / 0.98)) ** 1.15
        for j in range(m + 1):
            v = h * j / m
            q = yari(v)
            kose.append((q * math.cos(a), q * math.sin(a), v * boy))
    for i in range(n):
        for j in range(m):
            a, b = i * (m + 1) + j, ((i + 1) % n) * (m + 1) + j
            yuz.append((a, b, b + 1, a + 1))
    o = dp.ag(ad, kose, yuz, ALTIN(), yer)
    ym.kalinlastir(o, 0.075 * r)
    pah = o.modifiers.new("pah", "BEVEL")
    pah.width, pah.segments, pah.limit_method = 0.022 * r, 3, "ANGLE"
    p = [o]
    for z, k in ((0.02, 0.085), (0.27, 0.05)):
        p.append(t.halka(f"{ad}b{z}", yari(z) + 0.02 * r, k * r, (x0, y0, z0 + z * boy), ALTIN()))
    if ic:
        p.append(t.kure(ad + "ic", r * 0.99, (x0, y0, z0 + 0.10 * boy), ic, olcek=(1, 1, 0.62)))
    for i in range(dilim):
        a = R(basla) + 2 * math.pi * i / dilim
        q = yari(1.0)
        p.append(t.kure(f"{ad}u{i}", 0.125 * r, (x0 + q * math.cos(a), y0 + q * math.sin(a), z0 + boy * 1.05), ALTIN(), dilim=32))
        if taslar and math.sin(a) < 0.35:
            g = tas_kesim(f"{ad}t{i}", 0, 0, 0, (0.27 if i == 0 else 0.15) * r)
            v = 0.52
            q = yari(v) + 0.05 * r
            e = math.atan2(0.24 * r * 1.4 * v ** 0.4, boy)
            for k in g:
                k.matrix_world = Matrix.Translation((x0 + q * math.cos(a), y0 + q * math.sin(a), z0 + v * boy)) @ Matrix.Rotation(a + math.pi / 2, 4, "Z") @ Matrix.Rotation(e, 4, "X") @ k.matrix_basis
            p += g
    return p


def pati(ad, boy, yer, mat, kalinlik=0.05): return zn.pati(ad, boy, yer, mat, kalinlik)


def madalyon(ad, r, yer, zemin, cerceve, isaret, kal=0.12, boy=None):
    """Yuvarlak mühür: çerçeve, zemin ve pati."""
    x, y, z = yer
    return [t.silindir(ad + "z", r, kal, yer, zemin, don=(R(90), 0, 0), pah=0.03, kenar=64),
            t.halka(ad + "c", r, 0.15 * r, (x, y - kal * 0.45, z), cerceve, don=(R(90), 0, 0))] + pati(ad + "p", boy or r * 1.15, (x, y - kal / 2 - 0.01, z - 0.02 * r), isaret, 0.04)


def arma(ad, r, yer, zemin, isaret, kal=0.16):
    """Kedi kulaklı altın pati arması (tabela, kilit)."""
    x, y, z = yer
    p = []
    for s in (-1, 1):
        b = dp.yuvarlat([(-0.40 * r, -0.30 * r), (0.40 * r, -0.30 * r), (s * 0.24 * r, 0.78 * r)], [0.05 * r, 0.05 * r, 0.16 * r])
        p.append(dp.yontu(f"{ad}k{s}", b, kal * 0.9, (x + s * 0.66 * r, y + 0.03, z + 0.74 * r), ALTIN(), don=(0, R(16 * s), 0), voksel=0.045 * r, tur=6))
        p.append(dp.yontu(f"{ad}ki{s}", [(a * 0.5 + s * 0.02 * r, c * 0.5 + 0.06 * r) for a, c in b], 0.05, (x + s * 0.66 * r, y - kal * 0.45, z + 0.74 * r), zemin, don=(0, R(16 * s), 0), voksel=0.035 * r, tur=3))
    return p + madalyon(ad, r, (x, y - 0.02, z), zemin, ALTIN(), isaret, kal=kal, boy=1.22 * r)


def yildiz(ad, r, kal, yer, mat, don_=(0, 0, 0)):
    n = []
    for i in range(10):
        a, q = math.pi / 2 + i * math.pi / 5, r * (1 if i % 2 == 0 else 0.54)
        n.append((q * math.cos(a), q * math.sin(a)))
    return kabart(ad, dp.yuvarlat(n, r * 0.16, 5), kal, yer, mat, don_)


def kabart(ad, dis, yuk, yer, mat, don_=(0, 0, 0), voksel=0.02, tur=10):
    """Dış çizgiyi tombul oyuncak gibi şişirir: kenardan içeri uzaklığa göre kalınlık."""
    d = np.array(dis)
    x0, z0, x1, z1 = d[:, 0].min(), d[:, 1].min(), d[:, 0].max(), d[:, 1].max()
    b = max(x1 - x0, z1 - z0)
    n = 260
    xs, zs = np.linspace(x0 - 0.03 * b, x1 + 0.03 * b, n), np.linspace(z0 - 0.03 * b, z1 + 0.03 * b, n)
    X, Z = np.meshgrid(xs, zs)
    s = dp.s_cokgen(X, Z, dis)
    en = max(1e-6, (-s).max())
    # Kubbe: kenarda dik, ortada yumuşak; uzaklık alanının sırtları yumuşatılır.
    h = np.clip(-s, 0, None) / en
    for _ in range(40):
        h = (h + np.roll(h, 1, 0) + np.roll(h, -1, 0) + np.roll(h, 1, 1) + np.roll(h, -1, 1)) / 5 * (s < 0)
    h = h / h.max()
    y = yuk * np.sqrt(np.clip(1 - (1 - h) ** 2.2, 0, 1))
    kose, yuz, no = [], [], {}
    for i in range(n):
        for j in range(n):
            if s[i, j] < 0:
                no[i, j] = len(kose)
                kose += [(X[i, j], -y[i, j] - 0.02 * b, Z[i, j]), (X[i, j], y[i, j] + 0.02 * b, Z[i, j])]
    kenar = {}
    for (i, j), a in no.items():
        q = [no.get(k) for k in ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))]
        if None in q:
            continue
        yuz += [tuple(q), tuple(k + 1 for k in q[::-1])]
        for u, v in zip(q, q[1:] + q[:1]):
            if (v, u) in kenar:
                del kenar[v, u]
            else:
                kenar[u, v] = 1
    yuz += [(v, u, u + 1, v + 1) for u, v in kenar]
    o = dp.ag(ad, kose, yuz, mat, yer, don_)
    r = o.modifiers.new("vok", "REMESH")
    r.mode, r.voxel_size, r.use_smooth_shade = "VOXEL", voksel, True
    u = o.modifiers.new("yum", "SMOOTH")
    u.factor, u.iterations = 0.5, tur
    return o


def kaynas(ad, parcalar, mat, voksel=0.03, tur=20):
    """Parçaları tek, yumuşak bir gövdede eritir."""
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    kose, yuz = [], []
    for o in parcalar:
        m = o.evaluated_get(dg).to_mesh()
        s = len(kose)
        kose += [tuple(o.matrix_world @ v.co) for v in m.vertices]
        yuz += [tuple(s + i for i in p.vertices) for p in m.polygons]
    for o in parcalar:
        bpy.data.objects.remove(o, do_unlink=True)
    o = dp.ag(ad, kose, yuz, mat)
    r = o.modifiers.new("vok", "REMESH")
    r.mode, r.voxel_size, r.use_smooth_shade = "VOXEL", voksel, True
    u = o.modifiers.new("yum", "SMOOTH")
    u.factor, u.iterations = 0.5, tur
    return o


def sikke(ad, r, yer, yon=(0, -1, 0), tur=0.0):
    m = bpy.data.meshes.get("s_sikke") or dp.sikke_agi("s_sikke", 1.0, dp.pati_yuksekligi, nr=60, na=96, tirtil=32)
    return dp.sikke_koy(ad, m, yer, yon, tur, r)


def cati(ad, r, boy, yer, mat, n=48, sivri=0.0):
    """Hafif içbükey külah çatı; eteği yuvarlak."""
    p = [(0.0, 0.03 * boy), (r * 0.9, -0.02 * boy)]
    p += [(r * 1.0, 0.0), (r * 1.03, 0.04 * boy)]
    for i in range(1, 15):
        u = i / 14
        p.append((max(0.0008, r * (1 - u) ** 1.12 * (1 - sivri * 0.2 * math.sin(math.pi * u))), boy * (0.05 + 0.95 * u)))
    return dp.torna(ad, p, yer, mat, n)


# ---------------------------------------------------------------- simgeler
def sekme_magaza():
    p = []
    p.append(t.kutu("zemin", (2.05, 1.30, 0.16), (0, 0, 0.08), ALTIN(), pah=0.07, dilim=4))
    p.append(t.kutu("govde", (1.78, 1.02, 1.18), (0, 0.04, 0.72), KREM(), pah=0.07, dilim=4))
    for x in (-0.86, 0.86):
        p.append(t.silindir(f"direk{x}", 0.095, 1.16, (x, -0.47, 0.72), MOR(), pah=0.02))
    # Vitrin: sıcak ışıklı, içinde yumak ve taç gibi parlak eşyalar
    p.append(t.kutu("vitrinc", (0.86, 0.10, 0.66), (0.33, -0.48, 0.77), ALTIN(), pah=0.045, dilim=4))
    p.append(t.kutu("vitrin", (0.70, 0.08, 0.50), (0.33, -0.515, 0.77), SICAK(1.0), pah=0.02))
    p.append(t.kure("top1", 0.125, (0.16, -0.56, 0.645), KIRMIZI(), olcek=(1, 0.5, 1)))
    p.append(t.kure("top2", 0.105, (0.39, -0.56, 0.625), MAVI(), olcek=(1, 0.5, 1)))
    p.append(t.kure("top3", 0.09, (0.57, -0.56, 0.61), YESIL(), olcek=(1, 0.5, 1)))
    # Kapı
    k = [(-0.21, 0), (0.21, 0), (0.21, 0.50)] + [(0.21 * math.cos(a), 0.50 + 0.21 * math.sin(a)) for a in [math.pi * i / 14 for i in range(1, 14)]] + [(-0.21, 0.50)]
    p.append(t.cokgen("kapic", [(x * 1.22, z * 1.08) for x, z in k], 0.05, (-0.46, -0.49, 0.17), ALTIN(), pah=0.02))
    p.append(t.cokgen("kapi", k, 0.05, (-0.46, -0.53, 0.17), MOR(), pah=0.02))
    p.append(t.kure("tokmak", 0.045, (-0.33, -0.59, 0.46), ALTIN()))
    # Tente: beş bombeli şerit, etekleri yuvarlak
    n, gen = 5, 2.24
    for i in range(n):
        w = gen / n
        s = []
        for j in range(17):
            u = -1 + 2 * j / 16
            x = -gen / 2 + w * (i + 0.5) + u * w / 2 * 0.995
            sis = 0.045 * math.sqrt(max(0, 1 - u * u))
            sutun_ = []
            for q in range(15):
                v = q / 14
                a = v * math.pi / 2
                sutun_.append((x, 0.22 - 1.06 * math.sin(a) ** 0.92 - sis, 1.30 + 0.52 * math.cos(a) + sis))
            etek = 0.13 + 0.17 * math.sqrt(max(0, 1 - (abs(u) ** 2.2)))
            for q in range(1, 9):
                sutun_.append((x, -0.84 - sis - 0.02 * q / 8, 1.30 + sis - etek * q / 8))
            s.append(sutun_)
        o = ym.izgara(f"tente{i}", s, MOR() if i % 2 == 0 else KREM())
        ym.kalinlastir(o, 0.05)
        p.append(o)
    p.append(t.boru("bant", [(-gen / 2, 0.20, 1.84), (0, 0.20, 1.84), (gen / 2, 0.20, 1.84)], 0.075, ALTIN()))
    for x in (-1, 1):
        p.append(t.kure(f"bas{x}", 0.115, (x * gen / 2, 0.20, 1.84), ALTIN()))
    # Kulaklı altın pati tabelası
    p += arma("tab", 0.44, (0, -0.30, 2.08), MOR(), ALTIN(), kal=0.20)
    return don(p, yaw=-20)


def sekme_saray():
    p = []
    p.append(t.silindir("ada", 1.36, 0.20, (0, 0.05, 0.10), MOR_KOYU(), pah=0.08, kenar=64))
    p.append(t.silindir("ada2", 1.27, 0.14, (0, 0.05, 0.23), ALTIN(), pah=0.06, kenar=64))
    # Orta kule: kedi kafası gibi iki kulaklı mor kubbe
    p.append(t.silindir("orta", 0.62, 1.52, (0, 0.10, 0.98), TAS(), pah=0.03, kenar=64))
    p.append(t.silindir("ortab", 0.72, 0.16, (0, 0.10, 1.70), ALTIN(), pah=0.06, kenar=64))
    p.append(t.kure("kubbe", 0.69, (0, 0.10, 1.76), MOR(), olcek=(1, 1, 0.82)))
    for s in (-1, 1):
        b = dp.yuvarlat([(-0.27, -0.12), (0.27, -0.12), (s * 0.13, 0.58)], [0.04, 0.04, 0.09])
        p.append(dp.yontu(f"kul{s}", b, 0.30, (s * 0.41, 0.02, 2.13), MOR(), don=(0, R(12 * s), 0), voksel=0.016, tur=9))
        p.append(dp.yontu(f"kuli{s}", [(x * 0.56 + s * 0.02, z * 0.58 + 0.03) for x, z in b], 0.08, (s * 0.41, -0.15, 2.13), PEMBE(), don=(0, R(12 * s), 0), voksel=0.012, tur=4))
    p.append(t.kure("tepe", 0.10, (0, 0.05, 2.36), ALTIN()))
    # Yan kuleler: külah çatı
    for s in (-1, 1):
        x, y = s * 0.86, -0.16
        p.append(t.silindir(f"yan{s}", 0.33, 1.06, (x, y, 0.80), TAS(), pah=0.03, kenar=48))
        p.append(t.silindir(f"yanb{s}", 0.41, 0.13, (x, y, 1.32), ALTIN(), pah=0.05, kenar=48))
        p.append(cati(f"yanc{s}", 0.47, 0.84, (x, y, 1.38), MOR()))
        p.append(t.kure(f"yant{s}", 0.085, (x, y, 2.24), ALTIN()))
        pen = [(-0.11, 0), (0.11, 0), (0.11, 0.24), (0.06, 0.34), (-0.06, 0.34), (-0.11, 0.24)]
        p.append(t.cokgen(f"penc{s}", [(a * 1.45, b * 1.25 - 0.04) for a, b in pen], 0.05, (x, y - 0.32, 0.80), ALTIN(), pah=0.02))
        p.append(t.cokgen(f"pen{s}", pen, 0.05, (x, y - 0.36, 0.80), SICAK(1.0), pah=0.01))
        p.append(t.kutu(f"penk{s}", (0.035, 0.05, 0.34), (x, y - 0.385, 0.97), ALTIN(), pah=0.01))
        p.append(t.kutu(f"peny{s}", (0.22, 0.05, 0.035), (x, y - 0.385, 0.95), ALTIN(), pah=0.01))
    # Sur ve kapı
    p.append(t.kutu("sur", (1.5, 0.5, 0.66), (0, -0.28, 0.60), TAS(), pah=0.05))
    for i in range(3):
        p.append(t.kutu(f"dis{i}", (0.24, 0.50, 0.18), (-0.40 + i * 0.40, -0.28, 0.98), TAS(), pah=0.05, dilim=4))
    k = [(-0.24, 0), (0.24, 0), (0.24, 0.30)] + [(0.24 * math.cos(a), 0.30 + 0.24 * math.sin(a)) for a in [math.pi * i / 14 for i in range(1, 14)]] + [(-0.24, 0.30)]
    p.append(t.cokgen("kapic", [(x * 1.30, z * 1.13) for x, z in k], 0.08, (0, -0.54, 0.28), ALTIN(), pah=0.03))
    p.append(t.cokgen("kapi", k, 0.05, (0, -0.60, 0.28), AHSAP(), pah=0.02))
    p += pati("kp", 0.27, (0, -0.65, 0.54), ALTIN(), 0.03)
    # Orta kulede pati madalyonu
    p += madalyon("mad", 0.27, (0, -0.52, 1.36), MOR(), ALTIN(), ALTIN(), kal=0.12)
    return don(p, yaw=0)


def minder(en, kalin, yer, mat, puskul=True):
    n, p = 40, []
    x0, y0, z0 = yer

    def S(u, v, yon):
        k = (1 - abs(u) ** 3.0) * (1 - abs(v) ** 3.0)
        c = 1 - 0.13 * (1 - abs(u * v))
        return Vector((x0 + u * en / 2 * c, y0 + v * en / 2 * c, z0 + yon * kalin / 2 * max(0, k) ** 0.42))
    for yon in (-1, 1):
        p.append(ym.izgara(f"minder{yon}", [[S(-1 + 2 * i / n, -1 + 2 * j / n, yon) for i in range(n + 1)] for j in range(n + 1)], mat, ters=yon < 0))
    k = [S(-1 + 2 * i / 30, -1, 0) for i in range(30)] + [S(1, -1 + 2 * i / 30, 0) for i in range(30)] + [S(1 - 2 * i / 30, 1, 0) for i in range(30)] + [S(-1, 1 - 2 * i / 30, 0) for i in range(30)]
    p.append(ym.halat("fitil", k, 0.075, kapali=True))
    if puskul:
        for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            p.append(t.kure(f"kose{a}{b}", 0.125, S(a * 1.02, b * 1.02, 0), ALTIN(), dilim=32))
            p.append(cati(f"pus{a}{b}", 0.15, 0.42, S(a * 1.06, b * 1.06, 0) + Vector((0, 0, -0.42)), ALTIN(), 32))
    return p


def sekme_ana():
    p = minder(1.86, 0.86, (0, 0, 0.42), KADIFE())
    don(p, yaw=45)
    q = tac("tac", 0.86, 1.26, (0, -0.02, 0.76), 5, ic=KIRMIZI())
    return p + don(q, yaw=0, pitch=4)


def sekme_oyunlar():
    g = [t.kure("a", 0.62, (-0.62, 0, 0.12), None, olcek=(1.05, 0.50, 0.94)), t.kure("b", 0.62, (0.62, 0, 0.12), None, olcek=(1.05, 0.50, 0.94)),
         t.kutu("c", (1.45, 0.56, 0.92), (0, 0, 0.16), None, pah=0.24, dilim=6)]
    for s in (-1, 1):
        g.append(t.kure(f"k{s}", 0.36, (s * 0.90, -0.02, -0.42), None, olcek=(0.98, 0.76, 1.42), don=(0, R(-20 * s), 0)))
    p = [kaynas("govde", g, MOR(), 0.030, 22)]
    # Kedi kulağı biçimli omuz tuşları
    for s in (-1, 1):
        b = dp.yuvarlat([(-0.29, -0.14), (0.29, -0.14), (s * 0.16, 0.42)], [0.05, 0.05, 0.10])
        p.append(dp.yontu(f"kul{s}", b, 0.36, (s * 0.66, 0.06, 0.70), MOR(), don=(0, R(10 * s), 0), voksel=0.018, tur=10))
        p.append(dp.yontu(f"kuli{s}", [(x * 0.56 + 0.02 * s, z * 0.56 + 0.04) for x, z in b], 0.08, (s * 0.66, -0.14, 0.70), PEMBE(), don=(0, R(10 * s), 0), voksel=0.014, tur=4))
    # Yön tuşu
    w, u = 0.115, 0.34
    ar = [(-w, -u), (w, -u), (w, -w), (u, -w), (u, w), (w, w), (w, u), (-w, u), (-w, w), (-u, w), (-u, -w), (-w, -w)]
    p.append(t.silindir("yonz", 0.45, 0.10, (-0.64, -0.29, 0.17), MOR_KOYU(), don=(R(90), 0, 0), pah=0.04, kenar=64))
    p.append(dp.yontu("yon", dp.yuvarlat(ar, 0.045), 0.20, (-0.64, -0.37, 0.17), KREM(), voksel=0.015, tur=6))
    # Pati düğmesi ve renkli düğmeler
    p.append(t.silindir("patz", 0.45, 0.10, (0.64, -0.29, 0.17), MOR_KOYU(), don=(R(90), 0, 0), pah=0.04, kenar=64))
    p += pati("pat", 0.74, (0.64, -0.36, 0.15), ALTIN(), 0.14)
    for x, m in ((-0.12, KIRMIZI()), (0.12, MAVI())):
        p.append(t.kure(f"dug{x}", 0.095, (x, -0.29, 0.40), m, olcek=(1, 0.75, 1), dilim=32))
    # Ortada küçük taç kabartması
    b = [(-0.17, -0.10), (0.17, -0.10), (0.21, 0.13), (0.085, 0.03), (0, 0.17), (-0.085, 0.03), (-0.21, 0.13)]
    p.append(t.cokgen("tacik", b, 0.05, (0, -0.31, 0.03), ALTIN(), pah=0.03))
    return don(p, yaw=-10, pitch=-14, roll=-9)


def sekme_oduller():
    p = [t.kutu("kutu", (1.62, 1.62, 1.16), (0, 0, 0.58), MOR(), pah=0.07, dilim=4),
         t.kutu("kapak", (1.84, 1.84, 0.40), (0, 0, 1.26), MOR_ACIK(), pah=0.09, dilim=5)]
    for e in (0, 1):
        b = lambda en, kal: (en, 0.40, kal) if e else (0.40, en, kal)
        p.append(t.kutu(f"serit{e}", b(1.68, 1.18), (0, 0, 0.585), ALTIN(), pah=0.03))
        p.append(t.kutu(f"seritk{e}", b(1.90, 0.45), (0, 0, 1.265), ALTIN(), pah=0.05, dilim=4))
    don(p, yaw=-33)
    # Fiyonk (kameraya bakar) ve ortasında pati mühür
    q = []
    for s in (-1, 1):
        def ilmek(ad, yol, en, mat, kal):
            """Yolu izleyen kurdele şeridi; ortaya yakın dar, uçta geniş."""
            v = zn.yumusat([(s * x, z) for x, z in yol], 3)
            sat = []
            for x, z in v:
                w = en * (0.45 + 0.55 * min(1, abs(x) / 0.55))
                sat.append([(x, w * (k / 5 - 1), z) for k in range(11)])
            o = ym.izgara(ad, [list(c) for c in zip(*sat)], mat, kapali=True)
            ym.kalinlastir(o, kal)
            b = o.modifiers.new("pah", "BEVEL")
            b.width, b.segments, b.limit_method = 0.03, 3, "ANGLE"
            return o
        o = ilmek(f"fiy{s}", [(0.02, 0.0), (0.42, -0.20), (0.94, -0.24), (1.14, 0.10), (0.98, 0.56), (0.55, 0.54), (0.05, 0.10)], 0.38, ALTIN(), 0.10)
        don([o], yaw=s * 24, pitch=14, yer=(0, -0.06, 1.74))
        q.append(o)
    q += madalyon("muh", 0.37, (0, -0.56, 1.72), KIRMIZI(), ALTIN(), KREM(), kal=0.20)
    return p + don(q, yaw=-6)


def ana_gunluk():
    p = [t.kutu("arka", (1.96, 0.16, 2.02), (0, 0.06, 0.98), ALTIN(), pah=0.075, dilim=5)]
    for i in range(3):
        p.append(t.kutu(f"yap{i}", (1.76, 0.05, 1.80 - 0.02 * i), (0, -0.05 - 0.045 * i, 0.95 + 0.012 * i), KREM(), pah=0.02))
    p.append(t.kutu("bas", (1.96, 0.30, 0.52), (0, -0.04, 1.77), MOR(), pah=0.10, dilim=5))
    for i in range(4):
        x = -0.66 + 0.44 * i
        p.append(t.kure(f"del{i}", 0.085, (x, -0.18, 1.72), KARANLIK(), olcek=(1, 0.35, 1)))
        p.append(t.halka(f"spi{i}", 0.205, 0.060, (x, -0.10, 1.90), ALTIN(), don=(0, R(90), 0), olcek=(1.15, 1, 1)))
    p += pati("pt", 1.10, (-0.10, -0.17, 0.86), KIRMIZI(), 0.05)
    p.append(yildiz("yil", 0.50, 0.17, (0.72, -0.38, 0.32), ALTIN(), (0, R(12), 0)))
    return don(p, yaw=-14, pitch=-7)


def ana_sezon():
    w, h, r = 1.30, 0.80, 0.24

    def bilet(k=0.0):
        W, H, q = w - k, h - k, r + k * 0.55
        n = [(-W, -H), (W, -H)] + [(W - q * math.sin(a), -q * math.cos(a)) for a in [math.pi * i / 16 for i in range(17)]]
        n += [(W, H), (-W, H)] + [(-W + q * math.sin(a), q * math.cos(a)) for a in [math.pi * i / 16 for i in range(17)]]
        c = []
        for i, (x, z) in enumerate(n):
            c += dp.yuvarlat([n[i - 1], (x, z), n[(i + 1) % len(n)]], 0.10, 5)[6:-6] if abs(x) > W - 1e-6 and abs(z) > H - 1e-6 else [(x, z)]
        return c
    p = [dp.levha("altin", bilet(0), 0.20, (0, 0, 0), ALTIN(), pah=0.06), dp.levha("mor", bilet(0.115), 0.12, (0, -0.075, 0), MOR(), pah=0.035)]
    ic = bilet(0.215)
    p.append(t.boru("cizgi", [(x, -0.145, z) for x, z in ic[::2]], 0.020, ALTIN(), 4, kapali=True))
    for s in (-1, 1):
        for i in range(5):
            p.append(t.kure(f"del{s}{i}", 0.050, (s * 0.80, -0.14, -0.42 + 0.21 * i), ALTIN(), olcek=(1, 0.5, 1), dilim=20))
    # Kabartma taç
    b = [(-0.46, -0.32), (0.46, -0.32), (0.60, 0.26), (0.27, 0.02), (0, 0.44), (-0.27, 0.02), (-0.60, 0.26)]
    p.append(kabart("tac", dp.yuvarlat(b, 0.05, 4), 0.16, (0, -0.17, 0.02), ALTIN(), voksel=0.016, tur=6))
    p.append(t.boru("tacb", [(-0.44, -0.30, -0.29), (0, -0.33, -0.30), (0.44, -0.30, -0.29)], 0.075, ALTIN()))
    for x, z in ((-0.62, 0.32), (0, 0.51), (0.62, 0.32)):
        p.append(t.kure(f"tu{x}", 0.095, (x, -0.24, z), ALTIN(), dilim=32))
    p += tas_kesim("tas", 0, -0.37, 0.01, 0.135)
    for x in (-0.29, 0.29):
        p += tas_kesim(f"tas{x}", x, -0.33, -0.08, 0.075)
    arka = [dp.levha("altin2", bilet(0), 0.16, (0, 0.24, 0), ALTIN(), pah=0.05), dp.levha("mor2", bilet(0.115), 0.10, (0, 0.18, 0), MOR_ACIK(), pah=0.03)]
    don(arka, yaw=-14, pitch=-8, roll=17)
    return don(p, yaw=-14, pitch=-8, roll=-13) + arka


def ana_haftalik():
    p = [t.silindir("tab", 0.62, 0.24, (0, 0, 0.12), MOR(), pah=0.06, kenar=64), t.silindir("tab2", 0.52, 0.13, (0, 0, 0.29), ALTIN(), pah=0.05, kenar=64)]
    p.append(dp.torna("ayak", [(0.44, 0.34), (0.30, 0.42), (0.16, 0.52), (0.125, 0.62), (0.13, 0.72), (0.20, 0.80), (0.001, 0.82)], (0, 0, 0), ALTIN()))
    p.append(t.halka("bog", 0.16, 0.065, (0, 0, 0.66), ALTIN()))
    dis = [(0.001, 0.76), (0.18, 0.765), (0.36, 0.82), (0.52, 0.93), (0.64, 1.10), (0.70, 1.30), (0.72, 1.52), (0.735, 1.78)]
    o = dp.torna("canak", dis, (0, 0, 0), GUMUS(), 96)
    o.modifiers.new("bol", "SUBSURF").render_levels = 1
    p.append(o)
    p.append(t.kure("icic", 0.70, (0, 0, 1.74), KARANLIK(), olcek=(1, 1, 0.12)))
    p.append(t.halka("agiz", 0.735, 0.082, (0, 0, 1.79), ALTIN()))
    p.append(t.halka("kus", 0.60, 0.050, (0, 0, 1.035), ALTIN()))
    for s in (-1, 1):
        b = dp.yuvarlat([(-0.29, -0.10), (0.29, -0.10), (s * 0.13, 0.54)], [0.04, 0.04, 0.09])
        p.append(dp.yontu(f"kul{s}", b, 0.32, (s * 0.46, -0.32, 1.88), GUMUS(), don=(0, R(10 * s), R(8)), voksel=0.015, tur=8))
        p.append(dp.yontu(f"kuli{s}", [(x * 0.55 + 0.02 * s, z * 0.56 + 0.03) for x, z in b], 0.07, (s * 0.46 - 0.02, -0.50, 1.88), PEMBE(), don=(0, R(10 * s), R(8)), voksel=0.012, tur=4))
        k = [(0.66, 1.66), (0.92, 1.70), (1.05, 1.54), (0.97, 1.28), (0.72, 1.08), (0.58, 1.04)]
        p.append(t.boru(f"kulp{s}", [(s * x, 0.0, z) for x, z in k], 0.080, ALTIN(), 10, yaricaplar=[1.1, 1, 1, 1, 0.9, 0.8]))
        # Defne dalı: çanağın altından yanlara yükselir
        n = 7
        yol = []
        for i in range(n + 1):
            a = R(-86 + 104 * i / n)
            yol.append(Vector((s * 1.05 * math.cos(a), -0.42, 0.98 + 0.86 * math.sin(a))))
        p.append(t.boru(f"dal{s}", yol, 0.032, ALTIN_KOYU()))
        for i in range(1, n + 1):
            q, yon = yol[i], (yol[i] - yol[i - 1]).normalized()
            for ic in (-1, 1):
                a = math.atan2(yon.z, yon.x) + ic * R(38)
                b = 0.20 - 0.008 * i
                c = q + Vector((math.cos(a), -0.05, math.sin(a))) * b * 0.85
                p.append(t.kure(f"yap{s}{i}{ic}", b, c, ALTIN(), olcek=(1.0, 0.28, 0.42), don=(0, -a, 0), dilim=24))
    p += madalyon("mad", 0.30, (0, -0.72, 1.40), MOR(), ALTIN(), ALTIN(), kal=0.16)
    return don(p, yaw=-8)


def sandik(acik=False):
    W, D, H = 1.90, 1.22, 0.86
    al, mo, p = ALTIN(), MOR(), []
    if acik:
        # Boş gövde: dört duvar
        for y, d in ((-D / 2 + 0.06, 0.12), (D / 2 - 0.06, 0.12)):
            p.append(t.kutu(f"duv{y}", (W, d, H), (0, y, 0.10 + H / 2), mo, pah=0.04))
        for x in (-W / 2 + 0.06, W / 2 - 0.06):
            p.append(t.kutu(f"yan{x}", (0.12, D, H), (x, 0, 0.10 + H / 2), mo, pah=0.04))
        p.append(t.kutu("dip", (W - 0.1, D - 0.1, 0.45), (0, 0, 0.33), KARANLIK(), pah=0.02))
    else:
        p.append(t.kutu("govde", (W, D, H), (0, 0, 0.10 + H / 2), mo, pah=0.05))
    # Altın kuşaklar ve köşeler
    p.append(t.kutu("alt", (W + 0.14, D + 0.14, 0.20), (0, 0, 0.13), al, pah=0.06, dilim=4))
    z = 0.10 + H - 0.045
    for y in (-1, 1):
        p.append(t.kutu(f"ust{y}", (W + 0.14, 0.16, 0.17), (0, y * D / 2, z), al, pah=0.055, dilim=4))
        for x in (-1, 1):
            p.append(t.kutu(f"kose{x}{y}", (0.25, 0.25, H + 0.02), (x * (W / 2 - 0.05), y * (D / 2 - 0.05), 0.10 + H / 2), al, pah=0.06, dilim=4))
    for x in (-1, 1):
        p.append(t.kutu(f"ustx{x}", (0.16, D + 0.14, 0.17), (x * W / 2, 0, z), al, pah=0.055, dilim=4))
        p.append(t.kutu(f"kusak{x}", (0.17, 0.10, H - 0.1), (x * 0.50, -D / 2 - 0.015, 0.10 + H / 2), al, pah=0.04))
        for q in (0.34, 0.66):
            p.append(t.kure(f"per{x}{q}", 0.05, (x * 0.50, -D / 2 - 0.07, q), al, dilim=20))
        p.append(t.halka(f"kulp{x}", 0.17, 0.045, (x * (W / 2 + 0.10), 0, 0.52), al, don=(0, R(90), 0)))
    # Yarım silindir kapak; yerel eksen x, menteşe arkada
    k, r, zk = [], D / 2, 0.0
    def yarim(ad, x0, x1, ro, mat, ici=False):
        n, kose, yuz = 28, [], []
        for x in (x0, x1):
            for i in range(n + 1):
                a = math.pi * i / n
                kose.append((x, -ro * math.cos(a), zk + 0.92 * ro * math.sin(a)))
        for i in range(n):
            yuz.append((i, i + 1, n + 2 + i, n + 1 + i))
        yuz += [tuple(range(n, -1, -1)), tuple(range(n + 1, 2 * n + 2)), (0, n + 1, 2 * n + 1, n)]
        o = dp.ag(ad, kose, yuz, mat)
        q = o.modifiers.new("pah", "BEVEL")
        q.width, q.segments, q.limit_method, q.angle_limit = 0.045, 4, "ANGLE", R(35)
        return o
    k.append(yarim("kapak", -W / 2, W / 2, r, mo))
    for x, w in ((-W / 2 + 0.02, 0.24), (-0.50, 0.17), (0.50, 0.17), (W / 2 - 0.02, 0.24)):
        k.append(yarim(f"kk{x}", x - w / 2, x + w / 2, r + 0.055, al))
    for y in (-1, 1):
        k.append(t.kutu(f"kke{y}", (W + 0.14, 0.15, 0.16), (0, y * r, 0.055), al, pah=0.05, dilim=4))
    for x in (-0.50, 0.50):
        for a in (35, 70):
            k.append(t.kure(f"kp{x}{a}", 0.05, (x, -(r + 0.05) * math.cos(R(a)), 0.92 * (r + 0.05) * math.sin(R(a))), al, dilim=20))
    if acik:
        # Kapağın içi: kırmızı kadife astar
        ic = t.kutu("astar", (W - 0.30, D - 0.30, 0.05), (0, 0, -0.03), dp.malz("s_astar", (0.80, 0.05, 0.16), (0.60, 0.02, 0.10), 0.3, puruz=0.8, kabart=0.05, kenar=0.0), pah=0.02)
        k.append(ic)
        k.append(t.kutu("astarc", (W + 0.08, D + 0.06, 0.05), (0, 0, -0.005), al, pah=0.02))
    bpy.context.view_layer.update()
    men = Vector((0, D / 2, 0.10 + H + 0.03))
    m = Matrix.Translation(men) @ Matrix.Rotation(R(-68 if acik else 0), 4, "X") @ Matrix.Translation((0, -D / 2, 0))
    for o in k:
        o.matrix_world = m @ o.matrix_world
    p += k
    # Pati kilit
    kz = 0.86 if not acik else 0.58
    p += arma("kilit", 0.29, (0, -D / 2 - 0.13, kz), KIRMIZI(), ALTIN(), kal=0.18)
    if acik:
        rs = random.Random(4)
        for i in range(46):
            a, q = rs.uniform(0, 6.28), math.sqrt(rs.random())
            x, y = 0.76 * q * math.cos(a), 0.42 * q * math.sin(a)
            zz = 0.84 + 0.40 * (1 - q * q) + rs.uniform(-0.03, 0.03)
            p.append(sikke(f"s{i}", 0.215, (x, y - 0.04, zz), (rs.uniform(-0.8, 0.8), -1.0 + rs.uniform(-0.3, 0.5), rs.uniform(0.3, 1.6)), rs.uniform(-0.6, 0.6)))
        for i, (x, y, zz, yon) in enumerate(((-0.62, -0.62, 1.02, (-0.3, -1, 0.5)), (0.60, -0.64, 1.02, (0.3, -1, 0.35)), (0.30, -0.70, 0.98, (0.0, -1, 0.7)), (-0.28, -0.68, 1.03, (-0.1, -1, 0.9)),
                                             (0.86, -0.92, 0.17, (0.35, -1, 0.5)), (-0.80, -0.94, 0.17, (-0.3, -1, 0.7)), (0.48, -1.08, 0.12, (0.1, -1, 1.7)))):
            p.append(sikke(f"d{i}", 0.225, (x, y, zz), yon, 0.2 * i))
        for i, (x, y, zz, mat) in enumerate(((-0.36, -0.40, 1.27, KIRMIZI()), (0.40, -0.36, 1.27, MAVI()))):
            o = t.kure(f"mc{i}", 0.17, (x, y, zz), mat, dilim=8)
            for f in o.data.polygons:
                f.use_smooth = False
            p.append(o)
        t.nokta_isik("ic", (0, -0.25, 1.75), (1.0, 0.72, 0.25), 26, 0.6)
    return don(p, yaw=-24)


def ana_sandik(): return sandik(False)
def ana_sandik_acik(): return sandik(True)


def ana_cekic():
    p = [t.silindir("sap", 0.135, 2.0, (0, 0, -0.35), AHSAP(), pah=0.04, kenar=48, ust=0.155)]
    p.append(t.kure("topuz", 0.20, (0, 0, -1.38), ALTIN(), olcek=(1, 1, 0.85)))
    p.append(t.halka("bil1", 0.150, 0.050, (0, 0, -1.18), ALTIN()))
    for i in range(5):
        p.append(t.halka(f"sar{i}", 0.140, 0.042, (0, 0, -1.02 + 0.075 * i), MOR(), don=(0, R(6), 0)))
    p.append(t.halka("bil2", 0.150, 0.050, (0, 0, -0.64), ALTIN()))
    z = 0.78
    p.append(t.silindir("yaka", 0.23, 0.18, (0, 0, z - 0.50), ALTIN(), pah=0.05, kenar=48))
    # Fıçı biçimli altın baş, mor kuşak, iki ucunda kalın bilezik
    pr = [(0.001, -0.93), (0.40, -0.93), (0.47, -0.90), (0.50, -0.84), (0.50, -0.68), (0.47, -0.62), (0.43, -0.60), (0.46, -0.30), (0.475, 0.0)]
    pr = pr + [(r, -q) for r, q in pr[-2::-1]]
    p.append(dp.torna("bas", pr, (0, 0, z), ALTIN(), 96, don=(0, R(90), 0)))
    p.append(dp.torna("kusak", [(0.44, -0.30), (0.495, -0.28), (0.51, -0.24), (0.515, 0), (0.51, 0.24), (0.495, 0.28), (0.44, 0.30)], (0, 0, z), MOR(), 96, don=(0, R(90), 0)))
    for s in (-1, 1):
        p.append(t.halka(f"bh{s}", 0.485, 0.045, (s * 0.31, 0, z), ALTIN(), don=(0, R(90), 0)))
    p += madalyon("mad", 0.25, (0, -0.49, z), ALTIN(), ALTIN(), MOR_KOYU(), kal=0.14)
    p.append(t.kure("ust", 0.15, (0, 0, z + 0.53), ALTIN(), olcek=(1, 1, 0.8)))
    return don(p, yaw=-24, pitch=-4, roll=32)


def ana_sonsuz_can():
    b = []
    for i in range(90):
        a = 2 * math.pi * i / 90
        b.append((16 * math.sin(a) ** 3 / 16 * 1.22, (13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a)) / 16 * 1.22))
    p = [kabart("cerceve", [(x * 1.085, z * 1.085 + 0.010) for x, z in b], 0.26, (0, 0.05, 0), ALTIN(), voksel=0.017, tur=16),
         kabart("kalp", b, 0.54, (0, 0, 0), KIRMIZI(), voksel=0.017, tur=26)]
    # Eğik sonsuzluk halkası: şeridin üstte geçen kolu öne çıkar
    nok = []
    for i in range(48):
        a = 2 * math.pi * i / 48
        q = 1.0 / (1 + 0.55 * math.sin(a) ** 2)
        nok.append((1.06 * math.cos(a) * q, -0.62 - 0.10 * math.sin(a), 0.88 * math.sin(a) * math.cos(a) * q))
    s = [t.boru("sonsuz", nok, 0.128, ALTIN(), 6, kapali=True), t.boru("sonsuzk", [(x, y + 0.055, z) for x, y, z in nok], 0.165, MOR_KOYU(), 6, kapali=True)]
    don(s, roll=-10, yer=(0, 0, -0.34))
    return don(p, yaw=-6) + s


SIMGELER = [sekme_magaza, sekme_saray, sekme_ana, sekme_oyunlar, sekme_oduller, ana_gunluk, ana_sezon, ana_haftalik,
            ana_sandik, ana_sandik_acik, ana_cekic, ana_sonsuz_can]


# ---------------------------------------------------------------- ışık ve kamera
def isiklar(m, b):
    """m: nesnenin ortası, b: yarı boyu."""
    dp.ortam(0.78, ust=(1.0, 0.93, 0.86), alt=(0.42, 0.20, 0.36), yan=(0.78, 0.62, 1.0))
    def yer(x, y, z): return (m.x + x * b, m.y + y * b, m.z + z * b)
    k = b * b
    t.alan_isik("ana", yer(-3.2, -4.2, 4.6), m, (1.0, 0.93, 0.82), 285 * k, 2.6 * b)
    t.alan_isik("dolgu", yer(4.6, -4.0, 0.6), m, (0.80, 0.68, 1.0), 120 * k, 4.0 * b)
    t.alan_isik("sirt", yer(3.0, 3.6, 4.2), m, (1.0, 0.86, 0.95), 300 * k, 2.5 * b)
    t.alan_isik("alt", yer(0, -3.0, -3.6), m, (1.0, 0.60, 0.72), 45 * k, 3.0 * b)


def noktalar():
    dg = bpy.context.evaluated_depsgraph_get()
    c = []
    for o in bpy.context.scene.objects:
        if o.type not in ("MESH", "CURVE"):
            continue
        e = o.evaluated_get(dg)
        me = e.to_mesh()
        a = np.empty(len(me.vertices) * 3, np.float32)
        me.vertices.foreach_get("co", a)
        a = a.reshape(-1, 3)
        w = np.array(o.matrix_world)
        c.append(a @ w[:3, :3].T + w[:3, 3])
        e.to_mesh_clear()
    return np.concatenate(c)


def kamera_oturt(boy, pay=0.03):
    bpy.context.view_layer.update()
    n = noktalar()
    lo, hi = n.min(0), n.max(0)
    m = Vector(((lo + hi) / 2).tolist())
    yarim = float(max(hi[0] - lo[0], hi[2] - lo[2]) / 2)
    d = UZAK * yarim / 1.1
    kon = m + Vector((0, -math.cos(BAKIS), math.sin(BAKIS))) * d
    c = bpy.data.cameras.new("kamera")
    o = bpy.data.objects.new("kamera", c)
    bpy.context.scene.collection.objects.link(o)
    o.location, o.rotation_euler = kon, (R(90) - BAKIS, 0, 0)
    q = (n - np.array(kon)) @ np.array(o.rotation_euler.to_matrix())
    u, v = q[:, 0] / -q[:, 2], q[:, 1] / -q[:, 2]
    en = max(u.max() - u.min(), v.max() - v.min()) * (1 + 2 * pay)
    c.sensor_width = c.sensor_height = 36
    c.lens = 36 / en
    c.shift_x, c.shift_y = (u.max() + u.min()) / 2 / en, (v.max() + v.min()) / 2 / en
    c.clip_end = 200
    s = bpy.context.scene
    s.camera = o
    s.render.resolution_x = s.render.resolution_y = boy
    return m, yarim


def cizim_ayari(ornek):
    t.ayarla(ornek)
    s = bpy.context.scene
    s.cycles.max_bounces = 5
    s.cycles.adaptive_threshold = 0.02


def simge_ciz(ham, f, kisa):
    t.temizle()
    f()
    cizim_ayari(24 if kisa else 110)
    m, b = kamera_oturt(384 if kisa else 1024)
    isiklar(m, b)
    t.ciz(os.path.join(ham, f.__name__ + ".png"))
    print("TAMAM", f.__name__, flush=True)


# ---------------------------------------------------------------- kart: fırlat-birleştir
DOKU = "doku"     # ham/simgeler_ana/doku/nesne_N.png: simgeler_ana_bitir.py --doku yazar
KG, KY = 16.0, 9.0


def jeton_malzemesi(ham, no):
    m = bpy.data.materials.new(f"jeton{no}")
    _, n, l = t._dugum(m)
    c, b, k, h, r = (n.new("ShaderNode" + a) for a in ("OutputMaterial", "BsdfPrincipled", "TexCoord", "Mapping", "TexImage"))
    r.image = bpy.data.images.load(os.path.join(ham, DOKU, f"nesne_{no}.png"))
    r.extension = "EXTEND"
    h.inputs["Rotation"].default_value = (R(-90), 0, 0)
    h.inputs["Location"].default_value = (0.5, 0.5, 0)
    h.inputs["Scale"].default_value = (0.5, 0.5, 0.5)
    l.new(k.outputs["Object"], h.inputs[0])
    l.new(h.outputs[0], r.inputs[0])
    l.new(r.outputs[0], b.inputs["Base Color"])
    l.new(r.outputs[0], b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = 0.16
    b.inputs["Roughness"].default_value = 0.3
    b.inputs["Coat Weight"].default_value = 0.35
    b.inputs["Coat Roughness"].default_value = 0.12
    l.new(b.outputs[0], c.inputs[0])
    return m


def jeton(ham, no, r, yer, yaw=0, pitch=0, roll=0, kenar=(0.9, 0.6, 0.2)):
    """Mini oyunun nesnesi: resimli, kalın kenarlı oyuncak jeton; altında altın pati."""
    n = 96
    pr = [(0.0008, -0.10), (0.88, -0.10), (0.94, -0.13), (0.985, -0.10), (1.0, -0.03), (1.0, 0.16), (0.96, 0.22), (0.0008, 0.22)]
    kose = [(q * math.cos(2 * math.pi * i / n), y, q * math.sin(2 * math.pi * i / n)) for q, y in pr for i in range(n)]
    yuz = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(pr) - 1) for i in range(n)]
    o = dp.ag(f"j{no}{yer}", kose, yuz, jeton_malzemesi(ham, no))
    s = sikke(f"js{no}{yer}", 0.285, (0, -0.17, -0.74))
    return don([o, s], yaw=yaw, pitch=pitch, roll=roll, yer=yer, olcek=r)


def yun(ad, renk):
    a = np.array(renk)
    return ym.YUN(ad, tuple(a), tuple(a * 0.72), tuple(a * 0.18), tuple(np.clip(a * 1.1 + 0.25, 0, 1)))


def kart_firlat(ham, kisa):
    t.temizle()
    # Masa: yaldızlı kenarlı ahşap
    masa = [t.kutu(f"tah{i}", (24, 1.56, 0.4), (0, -5.0 + 1.6 * i, -0.2), AHSAP_MASA(), pah=0.06) for i in range(9)]
    masa += [t.kutu("mkenar", (24, 0.55, 0.7), (0, 9.2, 0.0), ALTIN(), pah=0.16, dilim=5)]
    for i in range(13):
        masa.append(t.kure(f"mp{i}", 0.17, (-9 + 1.5 * i, 8.9, 0.05), MOR(), olcek=(1, 0.8, 1), dilim=24))
    # Arkada kıvrımlı kadife perde
    n, nz, kose, yuz = 260, 12, [], []
    for i in range(n + 1):
        x = -15 + 30 * i / n
        for j in range(nz + 1):
            z = -3 + 16 * j / nz
            kose.append((x, 14 + 0.55 * math.sin(x * 2.3 + 0.5 * math.sin(x * 0.9)) + 0.15 * math.sin(x * 5.1 + z * 0.2), z))
    for i in range(n):
        for j in range(nz):
            a = i * (nz + 1) + j
            yuz.append((a, a + nz + 1, a + nz + 2, a + 1))
    perde = [dp.ag("perde", kose, yuz, KADIFE())]
    # Nesneler: ortada birleşip büyüyen kraliçe, çevresinde savrulan ötekiler. y ne kadar küçükse kameraya o kadar yakın.
    o = jeton(ham, 8, 2.75, (0, -0.4, 4.15), roll=-6, pitch=-6)
    o += jeton(ham, 7, 1.95, (-4.35, 0.9, 4.45), yaw=24, roll=-20, pitch=-4)
    o += jeton(ham, 5, 1.95, (4.35, 0.9, 4.55), yaw=-24, roll=18, pitch=-4)
    o += jeton(ham, 3, 1.45, (-7.30, 2.6, 6.75), yaw=30, roll=-34, pitch=6)
    o += jeton(ham, 6, 1.45, (7.40, 2.6, 6.85), yaw=-30, roll=30, pitch=6)
    o += jeton(ham, 2, 1.32, (-3.05, -2.8, 1.34), yaw=16, roll=20, pitch=-10)
    o += jeton(ham, 4, 1.32, (3.15, -2.8, 1.36), yaw=-16, roll=-20, pitch=-10)
    nf = 200 if kisa else 420
    o += ym.yumak_topu("y1", (-6.15, -1.4, 1.62), 1.45, 0.150, yun("y_kir", (0.90, 0.10, 0.12)), altin=True, nf=nf)
    o += ym.yumak_topu("y2", (6.2, -1.4, 1.55), 1.40, 0.145, yun("y_tur", (0.05, 0.55, 0.72)), nf=nf)
    o += ym.yumak_topu("y3", (0.1, -4.6, 0.66), 0.66, 0.085, yun("y_sar", (1.0, 0.55, 0.06)), nf=nf)
    o += [q for i, (x, y, z, r, u) in enumerate(((-2.9, 1.0, 6.9, 0.34, 0.5), (3.1, 1.0, 7.0, 0.30, -0.6), (-7.6, -1.0, 3.9, 0.30, 0.9), (7.7, -1.0, 3.8, 0.33, -0.3), (4.45, -3.0, 0.42, 0.40, -0.2), (-4.35, -3.6, 0.40, 0.38, 0.3)))
          for q in [sikke(f"sk{i}", r, (x, y, z), (u, -1, 0.35), u)]]
    cizim_ayari(24 if kisa else 130)
    s = bpy.context.scene
    s.render.resolution_x, s.render.resolution_y = (768, 432) if kisa else (1536, 864)
    c = bpy.data.cameras.new("kamera")
    k = bpy.data.objects.new("kamera", c)
    s.collection.objects.link(k)
    k.location = (0, -27, 10.2)
    k.rotation_euler = (Vector((0, 0, 3.75)) - k.location).to_track_quat("-Z", "Y").to_euler()
    c.sensor_width, c.lens = 36, 36 * 27.6 / 17.4
    s.camera = k
    dp.ortam(0.75, ust=(1.0, 0.92, 0.84), alt=(0.42, 0.20, 0.30), yan=(0.78, 0.62, 1.0))
    t.alan_isik("ana", (-9, -14, 17), (0, 1, 2), (1.0, 0.90, 0.76), 2700, 6)
    t.alan_isik("dolgu", (14, -12, 5), (0, 0, 3), (0.75, 0.62, 1.0), 1100, 8)
    t.alan_isik("sirt", (3, 11, 13), (0, 0, 3), (1.0, 0.84, 0.80), 1500, 6)
    t.nokta_isik("patlama", (0, 1.6, 4.2), (1.0, 0.72, 0.28), 520, 0.8)
    for ad, g in (("perde", perde), ("masa", masa), ("on", o)):
        t.ciz(os.path.join(ham, f"kart_firlat_{ad}.png"), g)


def AHSAP_MASA(): return dp.malz("s_masa", (0.46, 0.17, 0.05), (0.27, 0.085, 0.028), 0.2, puruz=0.42, desen=0.9, kabart=0.12, kenar=0.45, kaplama=0.35, ayrinti=4.0)


def main():
    ham, kisa, secili = t.secenekler()
    for f in SIMGELER:
        if not secili or f.__name__ in secili:
            simge_ciz(ham, f, kisa)
    if not secili or "kart_firlat" in secili:
        kart_firlat(ham, kisa)


if __name__ == "__main__":
    main()
