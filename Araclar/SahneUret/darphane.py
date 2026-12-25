"""3. sahne: darphane presi.

Her katman kendi boş sahnesinde kurulur (kur_<katman>): parçalar birbirinin ışığını bozmaz ve tek katman hızlı çizilir.
Arka planın göz yüksekliği 500 birimdir; pres aşağıdan bakılarak çizilir ki alt yüzündeki kedi kafası görünsün.
Göz yüksekliği değişse de y = 0 düzlemindeki ölçü hep aynı kalır (kamera kaydırması).
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Euler, Matrix, Quaternion, Vector

import takim as t

GOZ = 5.0    # arka planın göz yüksekliği
ZEM = 0.90   # döşemenin yüksekliği: kalıbın üstü tam y = 120 olur
DY = 8.0     # yan duvarların derinliği
R = math.radians


# ---------------------------------------------------------------- ölçü ve kamera
def kat(y):
    return (t.UZAKLIK + y) / t.UZAKLIK


def X(cx, y):
    """Tuval x'i (100'lük birim) y derinliğinde hangi x'e denk gelir."""
    return cx * kat(y)


def Z(cz, y, goz=GOZ):
    return goz + (cz - goz) * kat(y)


def bak(goz=GOZ, duz=False):
    """duz: derinliksiz (paralel) kamera; dönen ve üst üste dizilen parçalar için."""
    o = t.kamera()
    if duz:
        o.data.type = "ORTHO"
        o.data.ortho_scale = t.GEN
        o.location.z = t.YUK / 2
        o.data.shift_y = 0
    else:
        o.location.z = goz
        o.data.shift_y = (t.YUK / 2 - goz) / t.GEN
    return o


def hepsi():
    return [o for o in bpy.context.scene.objects if o.type in ("MESH", "CURVE")]


# ---------------------------------------------------------------- malzemeler
def cevre_koyult(m, guc=0.55, ton=(1.0, 0.82, 0.86)):
    """Yüzey yana döndükçe koyulaşır (tahta taşlarındaki yumuşak kontur gibi); gölge griye değil kendi rengine döner."""
    a = m.node_tree
    if a.nodes.get("kontur"):
        return m
    for ao in [n for n in a.nodes if n.type == "AMBIENT_OCCLUSION"]:
        hedef = ao.outputs[0].links[0].to_socket
        g = a.nodes.new("ShaderNodeValToRGB")
        g.color_ramp.elements[0].color = (*[c * 0.30 for c in ton], 1)
        g.color_ramp.elements[1].color = (1, 1, 1, 1)
        a.links.new(ao.outputs[1], g.inputs[0])
        a.links.new(g.outputs[0], hedef)
    b = next(n for n in a.nodes if n.type == "BSDF_PRINCIPLED")
    g = b.inputs["Base Color"]
    kaynak = g.links[0].from_socket
    lw = a.nodes.new("ShaderNodeLayerWeight")
    lw.inputs[0].default_value = 0.25
    r = a.nodes.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].position = 0.35
    r.color_ramp.elements[0].color = (1, 1, 1, 1)
    r.color_ramp.elements[1].position = 0.92
    k = 1 - guc
    r.color_ramp.elements[1].color = (*[k * c for c in ton], 1)
    a.links.new(lw.outputs["Facing"], r.inputs[0])
    x = a.nodes.new("ShaderNodeMix")
    x.name = "kontur"
    x.data_type = "RGBA"
    x.blend_type = "MULTIPLY"
    x.inputs[0].default_value = 1.0
    a.links.new(kaynak, x.inputs[6])
    a.links.new(r.outputs[0], x.inputs[7])
    a.links.new(x.outputs[2], g)
    return m


def malz(ad, acik, koyu, kontur=0.5, **kw):
    ton = [(c / max(koyu)) ** 0.6 for c in koyu]
    return cevre_koyult(t.malzeme(ad, acik, koyu, **kw), kontur, ton)


def TUGLA(): return malz("d_tugla", (0.47, 0.150, 0.075), (0.27, 0.070, 0.045), 0.2, puruz=0.78, kabart=0.35, desen=1.7, kenar=0.45)
def TUGLA_KOYU(): return malz("d_tugla_koyu", (0.175, 0.060, 0.085), (0.095, 0.030, 0.055), 0.2, puruz=0.85, kabart=0.3, desen=1.5, kenar=0.25)
def TUGLA_ACIK(): return malz("d_tugla_acik", (0.74, 0.45, 0.27), (0.50, 0.255, 0.145), 0.2, puruz=0.75, kabart=0.35, desen=1.7, kenar=0.5)
def HARC(): return malz("d_harc", (0.20, 0.085, 0.075), (0.13, 0.05, 0.05), 0.0, kabart=0.2, ao=0.55)
def HARC_KOYU(): return malz("d_harc_koyu", (0.085, 0.032, 0.055), (0.06, 0.022, 0.04), 0.0, kabart=0.2, ao=0.5)
def DOSEME(): return malz("d_doseme", (0.36, 0.215, 0.20), (0.245, 0.135, 0.145), 0.10, puruz=0.40, kabart=0.12, desen=1.1, kenar=0.40, kaplama=0.2, ayrinti=3.0)
def BAKIR(): return malz("d_bakir", (0.98, 0.40, 0.20), (0.66, 0.20, 0.09), puruz=0.30, metal=0.8, kabart=0.05, kenar=0.5, ao=0.6, desen=1.2)
def PIRINC(): return malz("d_pirinc", (1.0, 0.66, 0.19), (0.84, 0.44, 0.08), puruz=0.28, metal=0.68, kabart=0.04, kenar=0.6, ao=0.65, desen=1.2)
def TUNC(): return malz("d_tunc", (0.90, 0.47, 0.13), (0.62, 0.27, 0.050), puruz=0.30, metal=0.72, kabart=0.05, kenar=0.75, ao=0.8, desen=1.2)
def ALTIN(): return malz("d_altin", (1.0, 0.72, 0.20), (0.96, 0.52, 0.07), 0.55, puruz=0.26, metal=0.62, kabart=0.03, kenar=0.6, ao=0.6, desen=1.0, kaplama=0.3)
def CELIK(): return malz("d_celik", (0.29, 0.30, 0.52), (0.165, 0.165, 0.34), puruz=0.34, metal=0.55, kabart=0.08, kenar=0.75, ao=0.7, desen=1.1, kaplama=0.2)
def CELIK_KOYU(): return malz("d_celik_koyu", (0.20, 0.18, 0.30), (0.11, 0.095, 0.18), puruz=0.42, metal=0.5, kabart=0.1, kenar=0.6, ao=0.7, desen=1.1)
def CELIK_ACIK(): return malz("d_celik_acik", (0.50, 0.52, 0.72), (0.31, 0.32, 0.51), puruz=0.28, metal=0.55, kabart=0.04, kenar=0.8, ao=0.75, desen=1.1, kaplama=0.3)
def MINE_MOR(): return malz("d_mine_mor", (0.36, 0.08, 0.62), (0.22, 0.035, 0.42), puruz=0.18, kabart=0.0, kenar=0.2, kaplama=0.8, desen=0.8)
def KUMAS(): return malz("d_kumas", (0.37, 0.095, 0.60), (0.22, 0.045, 0.42), 0.35, puruz=0.8, kabart=0.12, kenar=0.35, desen=1.5)
def KREM(): return malz("d_krem", (0.98, 0.90, 0.72), (0.93, 0.80, 0.58), 0.25, puruz=0.45, kabart=0.0, kenar=0.0, ao=0.6, desen=0.6, kaplama=0.4)
def PEMBE(): return malz("d_pembe", (0.93, 0.36, 0.36), (0.78, 0.22, 0.25), puruz=0.35, kabart=0.0, kenar=0.3, kaplama=0.5)
def KIRMIZI(): return malz("d_kirmizi", (0.78, 0.07, 0.06), (0.52, 0.025, 0.04), puruz=0.28, kabart=0.0, kenar=0.4, kaplama=0.7)
def SIYAH(): return malz("d_siyah", (0.085, 0.035, 0.075), (0.05, 0.02, 0.05), 0.0, puruz=0.6, kabart=0.0, kenar=0.0)
def KASA(): return malz("d_kasa", (0.52, 0.225, 0.070), (0.31, 0.110, 0.030), 0.35, puruz=0.55, damar=True, desen=1.5, kabart=0.35, kenar=0.55)
def KASA_ACIK(): return malz("d_kasa_acik", (0.74, 0.345, 0.095), (0.47, 0.170, 0.038), 0.35, puruz=0.55, damar=True, desen=1.5, kabart=0.35, kenar=0.6)


def SIKKE():
    """Kabartma yüksekliğine göre renklenen altın: çukur turuncu, tepe açık sarı (küçükken de okunur)."""
    m = bpy.data.materials.get("d_sikke")
    if m:
        return m
    m = bpy.data.materials.new("d_sikke")
    a, n, l = t._dugum(m)
    c = n.new("ShaderNodeOutputMaterial")
    b = n.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], c.inputs[0])
    at = n.new("ShaderNodeAttribute")
    at.attribute_name = "yuk"
    r = n.new("ShaderNodeValToRGB")
    e = r.color_ramp.elements
    e[0].position, e[0].color = 0.0, (0.80, 0.31, 0.02, 1)
    e[1].position, e[1].color = 1.0, (1.0, 0.80, 0.25, 1)
    o = e.new(0.35)
    o.color = (1.0, 0.52, 0.055, 1)
    o = e.new(0.65)
    o.color = (1.0, 0.65, 0.11, 1)
    l.new(at.outputs["Fac"], r.inputs[0])
    ao = n.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.16
    x = n.new("ShaderNodeMix")
    x.data_type = "RGBA"
    x.blend_type = "MULTIPLY"
    x.inputs[0].default_value = 0.6
    l.new(r.outputs[0], x.inputs[6])
    l.new(ao.outputs[0], x.inputs[7])
    l.new(x.outputs[2], b.inputs["Base Color"])
    b.inputs["Metallic"].default_value = 0.55
    b.inputs["Roughness"].default_value = 0.27
    b.inputs["Coat Weight"].default_value = 0.35
    b.inputs["Coat Roughness"].default_value = 0.1
    return cevre_koyult(m, 0.45, (1.0, 0.62, 0.20))


def ates_malzemesi(ad, z0, z1, guc=2.4):
    """Fırın içi: altta sarı-beyaz, yukarı doğru turuncudan koyu kırmızıya."""
    m = bpy.data.materials.new(ad)
    a, n, l = t._dugum(m)
    c = n.new("ShaderNodeOutputMaterial")
    e = n.new("ShaderNodeEmission")
    l.new(e.outputs[0], c.inputs[0])
    g = n.new("ShaderNodeNewGeometry")
    s = n.new("ShaderNodeSeparateXYZ")
    l.new(g.outputs["Position"], s.inputs[0])
    gu = n.new("ShaderNodeTexNoise")
    gu.inputs["Scale"].default_value = 1.6
    l.new(g.outputs["Position"], gu.inputs["Vector"])
    top = n.new("ShaderNodeMath")
    top.operation = "MULTIPLY_ADD"
    top.inputs[1].default_value = 1.1
    l.new(gu.outputs[0], top.inputs[0])
    l.new(s.outputs[2], top.inputs[2])
    ar = n.new("ShaderNodeMapRange")
    ar.inputs[1].default_value = z0 + 0.5
    ar.inputs[2].default_value = z1 + 0.5
    l.new(top.outputs[0], ar.inputs[0])
    r = n.new("ShaderNodeValToRGB")
    el = r.color_ramp.elements
    el[0].position, el[0].color = 0.0, (1.0, 0.72, 0.22, 1)
    el[1].position, el[1].color = 1.0, (0.30, 0.03, 0.02, 1)
    o = el.new(0.35)
    o.color = (1.0, 0.36, 0.04, 1)
    o = el.new(0.7)
    o.color = (0.72, 0.12, 0.02, 1)
    l.new(ar.outputs[0], r.inputs[0])
    l.new(r.outputs[0], e.inputs[0])
    e.inputs[1].default_value = guc
    return m


def ortam(guc=0.6, ust=(1.0, 0.82, 0.66), alt=(0.30, 0.10, 0.10), yan=(0.45, 0.36, 0.85)):
    """Metallerin yansıtacağı boyalı çevre: üstte sıcak açık, altta bakır koyu, sağda serin mor."""
    w = bpy.data.worlds.new("d_ortam")
    bpy.context.scene.world = w
    w.use_nodes = True
    a = w.node_tree
    a.nodes.clear()
    n, l = a.nodes, a.links
    c = n.new("ShaderNodeOutputWorld")
    b = n.new("ShaderNodeBackground")
    l.new(b.outputs[0], c.inputs[0])
    k = n.new("ShaderNodeTexCoord")
    s = n.new("ShaderNodeSeparateXYZ")
    l.new(k.outputs["Generated"], s.inputs[0])
    ar = n.new("ShaderNodeMapRange")
    ar.inputs[1].default_value = -1
    l.new(s.outputs[2], ar.inputs[0])
    r = n.new("ShaderNodeValToRGB")
    e = r.color_ramp.elements
    e[0].position, e[0].color = 0.25, (*alt, 1)
    e[1].position, e[1].color = 0.85, (*ust, 1)
    o = e.new(0.50)
    o.color = (*[x * 0.75 + y * 0.12 for x, y in zip(alt, ust)], 1)
    o = e.new(0.60)
    o.color = (*[x * 0.62 for x in ust], 1)
    l.new(ar.outputs[0], r.inputs[0])
    yk = n.new("ShaderNodeMapRange")
    yk.inputs[1].default_value = 0.1
    yk.inputs[2].default_value = 0.95
    yk.inputs[4].default_value = 0.8
    l.new(s.outputs[0], yk.inputs[0])
    x = n.new("ShaderNodeMix")
    x.data_type = "RGBA"
    l.new(yk.outputs[0], x.inputs[0])
    l.new(r.outputs[0], x.inputs[6])
    x.inputs[7].default_value = (*yan, 1)
    l.new(x.outputs[2], b.inputs[0])
    b.inputs[1].default_value = guc


# ---------------------------------------------------------------- biçimler
def levha(ad, dis, kalinlik, yer, mat, delikler=(), pah=0.05, don=(0, 0, 0), dilim=4):
    """Düz (x, z) biçimi, içinde delikler olabilir. Pah biçimi büyütmez: çizilen ölçü son ölçüdür."""
    c = bpy.data.curves.new(ad, "CURVE")
    c.dimensions = "2D"
    c.fill_mode = "BOTH"
    c.extrude = max(0.001, kalinlik / 2 - pah)
    c.bevel_depth = pah
    c.bevel_resolution = dilim
    c.offset = -pah
    for nok in (dis, *delikler):
        s = c.splines.new("POLY")
        s.points.add(len(nok) - 1)
        for p, (x, z) in zip(s.points, nok):
            p.co = (x, z, 0, 1)
        s.use_cyclic_u = True
    return t._nesne(ad, c, mat, yer, (R(90) + don[0], don[1], don[2]))


def yontu(ad, dis, kalinlik, yer, mat, don=(0, 0, 0), voksel=0.010, tur=6):
    """Düz biçimden yontulmuş, bütün kenarları yumuşak parça. Sivri ve küçük biçimlerde pah bozulur, bu bozulmaz."""
    import bmesh
    m = bpy.data.meshes.new(ad)
    b = bmesh.new()
    y = b.faces.new([b.verts.new((x, -kalinlik / 2, z)) for x, z in dis])
    e = bmesh.ops.extrude_face_region(b, geom=[y])
    bmesh.ops.translate(b, vec=(0, kalinlik, 0), verts=[v for v in e["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.triangulate(b, faces=b.faces[:])
    bmesh.ops.recalc_face_normals(b, faces=b.faces[:])
    b.to_mesh(m)
    b.free()
    o = t._nesne(ad, m, mat, yer, don)
    r = o.modifiers.new("vok", "REMESH")
    r.mode, r.voxel_size, r.use_smooth_shade = "VOXEL", voksel, True
    u = o.modifiers.new("yum", "SMOOTH")
    u.factor, u.iterations = 0.5, tur
    return o


def yuvarlat(koseler, yaricap, n=6):
    """Çokgenin köşelerini yuvarlatır; yarıçap köşe başına da verilebilir."""
    cikti = []
    m = len(koseler)
    for i, p in enumerate(koseler):
        ra = yaricap[i] if isinstance(yaricap, (list, tuple)) else yaricap
        a, b, c = Vector(koseler[i - 1]), Vector(p), Vector(koseler[(i + 1) % m])
        u, v = (a - b), (c - b)
        d = min(ra, u.length * 0.49, v.length * 0.49)
        if d < 1e-4:
            cikti.append(tuple(b))
            continue
        s, e = b + u.normalized() * d, b + v.normalized() * d
        for j in range(n + 1):
            q = j / n
            cikti.append(tuple((1 - q) ** 2 * s + 2 * q * (1 - q) * b + q * q * e))
    return cikti


def dortgen(w, h, r=0.1, mx=0.0, mz=0.0):
    return yuvarlat([(mx - w / 2, mz - h / 2), (mx + w / 2, mz - h / 2), (mx + w / 2, mz + h / 2), (mx - w / 2, mz + h / 2)], r)


def daire(r, mx=0.0, mz=0.0, n=64):
    return t.elips(r, r, mx, mz, n)


def ag(ad, kose, yuz, mat, yer=(0, 0, 0), don=(0, 0, 0)):
    m = bpy.data.meshes.new(ad)
    m.from_pydata(kose, [], yuz)
    m.update()
    return t.duzgun(t._nesne(ad, m, mat, yer, don))


def torna(ad, profil, yer, mat, n=64, dalga=None, don=(0, 0, 0)):
    """(yarıçap, z) profilini döndürür. dalga(açı, z) yarıçapı çarpar (kumaş kıvrımı, tırtıl)."""
    kose, yuz = [], []
    for r, z in profil:
        for i in range(n):
            a = 2 * math.pi * i / n
            q = r * (dalga(a, z) if dalga else 1)
            kose.append((q * math.cos(a), q * math.sin(a), z))
    for j in range(len(profil) - 1):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            yuz.append((a, b, b + n, a + n))
    return ag(ad, kose, yuz, mat, yer, don)


def yumusak(profil, n=6):
    """Profil köşelerini yuvarlatır (açık çizgi)."""
    ic = yuvarlat(profil, 0.07, n)
    ilk = [profil[0]] + ic[n + 1:-(n + 1)] + [profil[-1]]
    return ilk


def percin(ad, x, y, z, r, mat, yass=0.55):
    return t.kure(ad, r, (x, y, z), mat, olcek=(1, yass, 1), dilim=20)


# ---------------------------------------------------------------- sikke kabartması (yükseklik haritası)
def s_elips(x, z, a, b, mx=0, mz=0, don=0.0):
    c, s = math.cos(don), math.sin(don)
    u, v = (x - mx) * c + (z - mz) * s, -(x - mx) * s + (z - mz) * c
    return (np.hypot(u / a, v / b) - 1) * min(a, b)


def s_cizgi(x, z, noktalar, r):
    """Kalın çizgi: noktaları izleyen yuvarlak uçlu şerit."""
    d = np.full_like(x, 9.0)
    for (ax, az), (bx, bz) in zip(noktalar, noktalar[1:]):
        px, pz, ex, ez = x - ax, z - az, bx - ax, bz - az
        h = np.clip((px * ex + pz * ez) / max(1e-9, ex * ex + ez * ez), 0, 1)
        d = np.minimum(d, np.hypot(px - ex * h, pz - ez * h))
    return d - r


def s_cokgen(x, z, nok):
    d = np.full_like(x, 1e9)
    ic = np.zeros(x.shape, bool)
    m = len(nok)
    for i in range(m):
        (ax, az), (bx, bz) = nok[i], nok[(i + 1) % m]
        ex, ez, wx, wz = bx - ax, bz - az, x - ax, z - az
        h = np.clip((wx * ex + wz * ez) / (ex * ex + ez * ez), 0, 1)
        d = np.minimum(d, (wx - ex * h) ** 2 + (wz - ez * h) ** 2)
        kos = (az > z) != (bz > z)
        with np.errstate(divide="ignore", invalid="ignore"):
            ic ^= kos & (x < (bx - ax) * (z - az) / (bz - az if bz != az else 1e-9) + ax)
    d = np.sqrt(d)
    return np.where(ic, -d, d)


def birles(a, b, k=0.06):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def yastik(s, en, yuk):
    """Uzaklıktan tombul kabartma: kenarda dik, ortada düz."""
    q = np.clip(-s / en, 0, 1)
    return yuk * np.sqrt(np.clip(1 - (1 - q) ** 2, 0, 1))


def ustune(h, s, taban, en, yuk):
    """Biçimin içinde yüzeyi taban + yastık yüksekliğine çıkarır; dışına dokunmaz."""
    w = np.clip(-s / 0.014, 0, 1)
    return h * (1 - w) + np.maximum(h, taban + yastik(s, en, yuk)) * w


def oluk(s, en, derin):
    return -derin * np.exp(-(np.clip(s, 0, None) / en) ** 2)


def kedi_yuksekligi(x, z, sersem=False):
    """Sikke yüzü (yarıçap 1): kenar çemberi + kedi kafası. sersem: taçlı, şaşkın kral."""
    ro = np.hypot(x, z)
    h = yastik(np.maximum(0.83 - ro, ro - 1.02), 0.07, 0.115)
    h = np.maximum(h, yastik(np.abs(ro - 0.775) - 0.014, 0.014, 0.03))
    ol, oz = (1.0, -0.15) if sersem else (1.05, -0.06)
    u, v = x / ol, (z - oz) / ol
    # Kafa: geniş yanaklı.
    kafa = birles(s_elips(u, v, 0.50, 0.40, 0, 0.02), s_elips(u, v, 0.575, 0.30, 0, -0.13), 0.10)
    for s in (-1, 1):
        kulak = s_cokgen(u, v, [(s * 0.45, 0.08), (s * 0.18, 0.31), (s * 0.425, 0.505)]) - 0.075
        kafa = birles(kafa, kulak, 0.05)
    h = np.maximum(h, yastik(kafa, 0.16, 0.15))
    for s in (-1, 1):
        h -= yastik(s_cokgen(u, v, [(s * 0.425, 0.25), (s * 0.275, 0.335), (s * 0.41, 0.445)]) - 0.030, 0.06, 0.055)
    # Ağız yastıkları, burun.
    for s in (-1, 1):
        h = ustune(h, s_elips(u, v, 0.150, 0.115, s * 0.118, -0.20), 0.13, 0.09, 0.065)
    h = ustune(h, s_cokgen(u, v, [(-0.062, -0.075), (0.062, -0.075), (0, -0.135)]) - 0.022, 0.15, 0.035, 0.075)
    # Bıyıklar
    for s in (-1, 1):
        for i, e in enumerate((0.10, 0.0, -0.10)):
            c = s_cizgi(u, v, [(s * 0.34, -0.175 + e * 0.45), (s * 0.48, -0.165 + e * 0.8), (s * 0.63, -0.15 + e * 1.25)], 0.016)
            w = np.clip(-c / 0.010, 0, 1)
            h = np.maximum(h, h * (1 - w) + (yastik(kafa, 0.16, 0.15) + yastik(c, 0.018, 0.045)) * w)
    if sersem:
        for s in (-1, 1):
            # Kocaman gözler, içinde sarmal: başı dönüyor.
            g = s_elips(u, v, 0.155, 0.165, s * 0.195, 0.085)
            h = ustune(h, g, 0.13, 0.07, 0.075)
            sar = [(s * 0.195 + q * 0.0165 * math.cos(q * s + 0.6), 0.085 + q * 0.0165 * math.sin(q * s + 0.6)) for q in np.linspace(0.4, 7.2, 46)]
            h += oluk(s_cizgi(u, v, sar, 0.010), 0.012, 0.085)
            ka = s_cizgi(u, v, [(s * 0.09, 0.30), (s * 0.19, 0.335), (s * 0.29, 0.285)], 0.022)
            h = ustune(h, ka, 0.14, 0.022, 0.05)
        # Dalgalı ağız ve sarkan dil.
        dil = birles(s_elips(u, v, 0.085, 0.115, 0.06, -0.345), s_elips(u, v, 0.085, 0.05, 0.06, -0.29), 0.03)
        h = np.where(dil < 0, 0.10 + yastik(dil, 0.05, 0.075), h)
        h += oluk(s_cizgi(u, v, [(0.06, -0.30), (0.063, -0.39)], 0.004), 0.010, 0.04)
        ag_ = [(q, -0.265 + 0.028 * math.sin(q * 26)) for q in np.linspace(-0.21, 0.21, 34)]
        h += oluk(s_cizgi(u, v, ag_, 0.010), 0.013, 0.085)
        # Taç: kafanın üstünde, hafif yana kaymış.
        ta, tx, tz, tb = 0.13, 0.02, 0.27, 1.15
        p = ((x - tx) * math.cos(ta) + (z - tz) * math.sin(ta)) / tb
        r = (-(x - tx) * math.sin(ta) + (z - tz) * math.cos(ta)) / tb
        gov = s_cokgen(p, r, [(-0.235, 0.0), (0.235, 0.0), (0.285, 0.235), (0.135, 0.125), (0.0, 0.30), (-0.135, 0.125), (-0.285, 0.235)]) - 0.018
        h = np.where(gov < 0.0, 0.12 + yastik(gov, 0.05, 0.085), np.where(gov < 0.022, np.minimum(h, 0.05), h))
        bant = s_cizgi(p, r, [(-0.225, 0.015), (0.225, 0.015)], 0.034)
        h = ustune(h, bant, 0.16, 0.034, 0.08)
        for bx, bz in ((-0.29, 0.255), (0, 0.325), (0.29, 0.255)):
            h = ustune(h, s_elips(p, r, 0.044, 0.044, bx, bz), 0.13, 0.044, 0.10)
        h = ustune(h, s_cokgen(p, r, [(0, 0.055), (0.05, 0.12), (0, 0.185), (-0.05, 0.12)]), 0.18, 0.035, 0.07)
    else:
        for s in (-1, 1):
            # Kapalı, memnun gözler: kısa yay oluk.
            yay = [(s * 0.215 + 0.095 * math.cos(q), 0.03 + 0.085 * math.sin(q)) for q in np.linspace(0.25, math.pi - 0.25, 12)]
            h += oluk(s_cizgi(u, v, yay, 0.020), 0.014, 0.12)
            ag_ = [(s * 0.005, -0.155), (s * 0.01, -0.235), (s * 0.08, -0.285), (s * 0.165, -0.255)]
            h += oluk(s_cizgi(u, v, ag_, 0.012), 0.013, 0.09)
        for e in (-0.12, 0, 0.12):
            h += oluk(s_cizgi(u, v, [(e, 0.24 + 0.02 * (e == 0)), (e * 0.8, 0.345 + 0.03 * (e == 0))], 0.016), 0.012, 0.07)
        for i in range(12):
            a = 2 * math.pi * (i + 0.5) / 12
            h = ustune(h, s_elips(x, z, 0.030, 0.030, 0.925 * math.cos(a), 0.925 * math.sin(a)), 0.10, 0.03, 0.055)
    return h


def pati_yuksekligi(x, z):
    """Yığınlardaki sikke: kenar çemberi ve tombul pati."""
    ro = np.hypot(x, z)
    h = yastik(np.maximum(0.82 - ro, ro - 1.02), 0.08, 0.085)
    for a, b, mx, mz, d in ((0.33, 0.25, 0, -0.20, 0), (0.12, 0.17, -0.40, 0.10, 0.35), (0.13, 0.19, -0.145, 0.33, 0.1),
                            (0.13, 0.19, 0.145, 0.33, -0.1), (0.12, 0.17, 0.40, 0.10, -0.35)):
        h = np.maximum(h, yastik(s_elips(x, z, a, b, mx, mz, d), 0.12, 0.095))
    return h


def sikke_agi(ad, yaricap, yukseklik, kalin=0.20, nr=90, na=160, tirtil=60, ton=0.0):
    """Sikkenin tek parça ağı: önü -y'ye bakar. kalin: yarıçapa göre kalınlık."""
    ro = np.concatenate([np.linspace(0.0, 0.965, nr), 0.965 + 0.035 * np.sin(np.linspace(0, math.pi / 2, 7))[1:]])
    a = np.arange(na) * 2 * math.pi / na
    rr, aa = np.meshgrid(ro, a, indexing="ij")
    x, z = rr * np.cos(aa), rr * np.sin(aa)
    h = yukseklik(x, z)
    son = h[nr - 1:nr, :]
    dus = 1 - np.cos(np.linspace(0, math.pi / 2, 7))[1:]
    h[nr:, :] = son - (dus[:, None]) * 0.045
    kose = [tuple(p) for p in np.stack([x * yaricap, -h * yaricap, z * yaricap], -1).reshape(-1, 3)]
    yuk = list(np.clip(h / (0.20 if np.max(h) < 0.24 else 0.26) + ton, 0, 1).reshape(-1))
    n = len(ro)
    yuz = [(i * na + j, i * na + (j + 1) % na, (i + 1) * na + (j + 1) % na, (i + 1) * na + j) for i in range(n - 1) for j in range(na)]
    # Tırtıllı kenar ve düz arka.
    taban = (n - 1) * na
    for k, (d, q) in enumerate(((0.02, 1.0), (kalin * 0.5, 1.0), (kalin, 1.0), (kalin + 0.03, 0.965), (kalin + 0.03, 0.001))):
        for j in range(na):
            g = q * (1.0 - (0.010 - 0.010 * math.cos(tirtil * a[j]) if k in (0, 1, 2) else 0))
            kose.append((g * math.cos(a[j]) * yaricap, d * yaricap, g * math.sin(a[j]) * yaricap))
            yuk.append((0.45 + 0.30 * math.cos(tirtil * a[j])) if k in (0, 1, 2) else 0.35)
        b = taban + k * na
        yuz += [(b + j, b + (j + 1) % na, b + na + (j + 1) % na, b + na + j) for j in range(na)]
    m = bpy.data.meshes.new(ad)
    m.from_pydata(kose, [], yuz)
    at = m.attributes.new("yuk", "FLOAT", "POINT")
    at.data.foreach_set("value", np.array(yuk, np.float32))
    m.update()
    for p in m.polygons:
        p.use_smooth = True
    m.materials.append(SIKKE())
    return m


def sikke_koy(ad, m, yer, yon=(0, -1, 0), tur=0.0, olcek=1.0):
    """Sikkeyi yüzü 'yon'e bakacak biçimde koyar."""
    o = bpy.data.objects.new(ad, m)
    bpy.context.scene.collection.objects.link(o)
    o.location = yer
    q = Vector((0, -1, 0)).rotation_difference(Vector(yon).normalized())
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = q @ Quaternion((0, 1, 0), tur)
    o.scale = (olcek,) * 3
    return o


def yigin(ad, m, r, cx, cy, rx, ry, yuk, adet, zem=ZEM, tohum=1):
    """Sikke tepesi: altında dolgu kümbet, üstünde yüzeye yatmış sikkeler."""
    g = random.Random(tohum)
    c = [t.kure(ad + "_ic", 1.0, (cx, cy, zem - 0.05), malz("d_yigin_ic", (0.80, 0.38, 0.05), (0.52, 0.20, 0.02), puruz=0.45, metal=0.4),
                olcek=(rx * 0.93, ry * 0.93, yuk * 0.92))]
    for i in range(adet):
        # Eşit dağılım (ayçiçeği düzeni) + sapma.
        q = math.sqrt((i + 0.5) / adet)
        a = i * 2.39996 + g.uniform(-0.25, 0.25)
        u, v = q * math.cos(a), q * math.sin(a)
        if v > 0.45:
            continue
        h = math.sqrt(max(0.0, 1 - q * q))
        n = Vector((u / rx, v / ry, max(0.18, h) / yuk)).normalized()
        # Hepsi aynı yana, izleyene doğru yatar: balık pulu gibi üst üste biner, iç içe geçmez.
        n = (n + Vector((0.12 + g.uniform(-0.18, 0.18), -0.62 + g.uniform(-0.16, 0.16), g.uniform(-0.05, 0.12)))).normalized()
        c.append(sikke_koy(f"{ad}_{i}", m, (cx + rx * u, cy + ry * v, zem + yuk * h + g.uniform(-0.02, 0.07)), n, g.uniform(-0.7, 0.7), g.uniform(0.92, 1.08)))
    return c


def deste(ad, m, r, x, y, adet, zem=ZEM, tohum=1, kalin=0.23):
    """Üst üste dizilmiş sikke kulesi."""
    g = random.Random(tohum)
    return [sikke_koy(f"{ad}_{i}", m, (x + g.uniform(-0.035, 0.035), y + g.uniform(-0.03, 0.03), zem + (i + 1) * r * kalin * 1.15), (g.uniform(-0.03, 0.03), 0, 1), g.uniform(0, 6))
            for i in range(adet)]


# ---------------------------------------------------------------- ortak parçalar
def kedi_kafasi_bicimi(b=1.0, n=10):
    """Kulaklı kedi kafası dış çizgisi (b: yarı en)."""
    p = [(-0.98, -0.10), (-0.94, 0.95), (-0.42, 0.62), (0.42, 0.62), (0.94, 0.95), (0.98, -0.10), (0.62, -0.72), (-0.62, -0.72)]
    return [(x * b, z * b) for x, z in yuvarlat(p, [0.35, 0.16, 0.25, 0.25, 0.16, 0.35, 0.45, 0.45], n)]


def kulak(ad, x, y, z, en, boy, s, mat, ic, derin=0.4, egim=0.22):
    """Kedi kulağı: kalın üçgen, içi ayrı renk."""
    b = yuvarlat([(-en / 2, 0), (en / 2, 0), (s * en * egim, boy)], [0.05, 0.05, en * 0.18])
    i = [(p * 0.55 + s * en * egim * 0.25, q * 0.58 + boy * 0.10) for p, q in b]
    return [yontu(ad, b, derin, (x, y, z), mat, voksel=max(0.010, boy * 0.02), tur=12), yontu(ad + "_ic", i, 0.07, (x, y - derin / 2 - 0.01, z), ic, voksel=max(0.008, boy * 0.02), tur=4)]


def pati(ad, boy, yer, mat, kalin=0.30, don=(0, 0, 0)):
    """Dolgun pati: basık yumurtalardan kabartma (tahtadaki kasanın patisi gibi)."""
    k = Matrix.LocRotScale(Vector(yer), Euler(don), None)
    c = []
    for i, (a, b, x, z, d) in enumerate(((0.300, 0.225, 0, -0.17, 0), (0.105, 0.145, -0.345, 0.075, 0.35), (0.115, 0.165, -0.130, 0.285, 0.1),
                                         (0.115, 0.165, 0.130, 0.285, -0.1), (0.105, 0.145, 0.345, 0.075, -0.35))):
        o = t.kure(f"{ad}{i}", 1.0, (0, 0, 0), mat, dilim=32)
        o.matrix_world = k @ Matrix.LocRotScale(Vector((x * boy, 0, z * boy)), Euler((0, -d, 0)), Vector((a * boy, kalin * boy * 0.32, b * boy)))
        c.append(o)
    return c


def gosterge(ad, x, y, z, r, cerceve, pim=False):
    """Basınç göstergesi: pirinç çerçeve, krem kadran, çentikler ve kırmızı bölge. İbresini oyun çizer."""
    c = [t.silindir(ad + "_kasa", r * 1.02, r * 0.5, (x, y + r * 0.12, z), CELIK_KOYU(), don=(R(90), 0, 0), pah=0.05),
         t.halka(ad + "_cer", r * 0.93, r * 0.155, (x, y - r * 0.13, z), cerceve, don=(R(90), 0, 0)),
         t.halka(ad + "_cer2", r * 0.79, r * 0.045, (x, y - r * 0.17, z), CELIK_KOYU(), don=(R(90), 0, 0)),
         t.silindir(ad + "_yuz", r * 0.85, 0.06, (x, y - r * 0.12, z), KREM(), don=(R(90), 0, 0), pah=0.02, kenar=64)]
    yy = y - r * 0.12 - 0.035
    # Kırmızı bölge: kadranın sağ alt yayı.
    a0, a1 = R(48), R(-38)
    yay = [(r * 0.735 * math.cos(a0 + (a1 - a0) * i / 14), r * 0.735 * math.sin(a0 + (a1 - a0) * i / 14)) for i in range(15)]
    ic = [(r * 0.60 * math.cos(a1 + (a0 - a1) * i / 14), r * 0.60 * math.sin(a1 + (a0 - a1) * i / 14)) for i in range(15)]
    c.append(levha(ad + "_kir", yay + ic, 0.03, (x, yy, z), KIRMIZI(), pah=0.008))
    for i in range(9):
        a = R(218 - i * 32)
        uz = 0.13 if i % 2 == 0 else 0.08
        c.append(t.kutu(f"{ad}_c{i}", (r * uz, 0.03, r * 0.055), (x + r * (0.70 - uz / 2) * math.cos(a), yy - 0.005, z + r * (0.70 - uz / 2) * math.sin(a)), SIYAH(),
                        pah=0.012, don=(0, -a, 0)))
    if pim:
        c.append(percin(ad + "_pim", x, yy, z, r * 0.12, cerceve))
    return c


def kasa(ad, x, y, z, b, don=0.0):
    """Tahtadaki ahşap kasa: çıtalı yüz, altın köşebent, altın pati."""
    dis, ic = KASA_ACIK(), KASA()
    p = [t.kutu(ad + "_ic", (b * 0.92, b * 0.92, b * 0.92), (0, 0, b / 2), ic, pah=0.03)]
    for i in range(4):
        p.append(t.kutu(f"{ad}_t{i}", (b * 0.80, 0.08, b * 0.19), (0, -b * 0.47, b * (0.20 + i * 0.20)), ic, pah=0.02, bozuk=0.006, tohum=i))
    for s in (-1, 1):
        p.append(t.kutu(f"{ad}_d{s}", (b * 0.16, 0.16, b * 0.98), (s * b * 0.42, -b * 0.49, b / 2), dis, pah=0.035, bozuk=0.008, tohum=8 + s))
        p.append(t.kutu(f"{ad}_y{s}", (b * 0.98, 0.18, b * 0.16), (0, -b * 0.485, b / 2 + s * b * 0.42), dis, pah=0.035, bozuk=0.008, tohum=12 + s))
        p.append(t.kutu(f"{ad}_u{s}", (b * 0.98, b * 0.16, 0.10), (0, s * b * 0.42, b * 0.98), dis, pah=0.03, bozuk=0.008, tohum=16 + s))
        for u in (-1, 1):
            l = [(0, 0), (0.30 * b, 0), (0.27 * b, 0.10 * b), (0.10 * b, 0.27 * b), (0, 0.30 * b)]
            l = [(-s * px, -u * pz) for px, pz in l]
            if s * u < 0:
                l = l[::-1]
            p.append(levha(f"{ad}_k{s}{u}", yuvarlat(l, 0.04), 0.09, (s * b * 0.52, -b * 0.545, b / 2 + u * b * 0.52), ALTIN(), pah=0.03))
            p.append(percin(f"{ad}_p{s}{u}", s * b * 0.42, -b * 0.545 - 0.05, b / 2 + u * b * 0.42, 0.035 * b + 0.01, ALTIN()))
    p += pati(ad + "_pati", b * 0.44, (0, -b * 0.50, b / 2), ALTIN())
    k = Matrix.Translation((x, y, z)) @ Matrix.Rotation(don, 4, "Z")
    for o in p:
        bpy.context.view_layer.update()
        o.matrix_world = k @ o.matrix_world
    return p


def cuval(ad, x, y, z, r, tohum=1):
    """Ağzı ipli mor para çuvalı, önünde altın pati."""
    g = random.Random(tohum)
    f = [g.uniform(0, 6) for _ in range(4)]
    pr = [(0.02, 0.0), (0.70, 0.0), (0.94, 0.12), (1.04, 0.42), (1.0, 0.75), (0.82, 1.08), (0.55, 1.33), (0.34, 1.45), (0.30, 1.52), (0.36, 1.60), (0.56, 1.76), (0.66, 1.86), (0.60, 1.88), (0.34, 1.70), (0.05, 1.62)]
    ince = []
    for (a, b), (c, d) in zip(pr, pr[1:]):
        ince += [(a + (c - a) * i / 4, b + (d - b) * i / 4) for i in range(4)]
    dal = lambda a, h: 1 + (0.05 + 0.05 * max(0, h / r - 0.9)) * math.sin(5 * a + f[0]) + 0.03 * math.sin(9 * a + f[1]) + 0.025 * math.sin(3 * a + f[2] + h * 2)
    p = [torna(ad, [(a * r, b * r) for a, b in ince], (x, y, z), KUMAS(), 72, dal)]
    s = p[0].modifiers.new("bol", "SUBSURF")
    s.levels = s.render_levels = 1
    p.append(t.halka(ad + "_ip", 0.33 * r, 0.075 * r, (x, y, z + 1.48 * r), ALTIN()))
    p += pati(ad + "_pt", 0.95 * r, (x, y - 1.01 * r, z + 0.58 * r), ALTIN(), don=(R(-4), 0, 0))
    return p


def doseme(mat):
    """Düzgün, iri levhalı döşeme: sıralar şaşırtmalı, kenarları yumuşak."""
    g = random.Random(21)
    y, i = -7.5, 0
    while y < DY + 2.2:
        d = 1.75
        x = -11.0 + (1.3 if i % 2 else 0)
        j = 0
        while x < 11:
            t.kutu(f"dos{i}_{j}", (2.52, d - 0.08, 0.4), (x + 1.3, y + d / 2, ZEM - 0.2 + g.uniform(-0.012, 0.012)), mat, pah=0.075, don=(g.uniform(-0.004, 0.004), g.uniform(-0.004, 0.004), 0))
            x += 2.6
            j += 1
        y += d
        i += 1


def flans(ad, yer, r, mat, yatay=True, en=0.16):
    d = (0, R(90), 0) if yatay else (0, 0, 0)
    c = [t.silindir(ad, r * 1.34, en, yer, mat, don=d, pah=0.05)]
    for i in range(6):
        a = i * math.pi / 3 + 0.3
        u, v = r * 1.18 * math.cos(a), r * 1.18 * math.sin(a)
        p = (yer[0] - en * 0.5, yer[1] + u, yer[2] + v) if yatay else (yer[0] + u, yer[1] + v, yer[2] - en * 0.5)
        c.append(t.kure(f"{ad}_c{i}", r * 0.15, p, mat, dilim=12))
    return c


def vana(ad, x, y, z, r, mat, kollar=5):
    """El çarkı: tombul çember, kollar, pirinç göbek."""
    c = [t.halka(ad, r, r * 0.15, (x, y, z), mat, don=(R(90), 0, 0)),
         t.kure(ad + "_gob", r * 0.27, (x, y - 0.02, z), PIRINC(), olcek=(1, 0.8, 1)),
         t.silindir(ad + "_mil", r * 0.12, 0.7, (x, y + 0.35, z), PIRINC(), don=(R(90), 0, 0))]
    for i in range(kollar):
        a = 2 * math.pi * i / kollar + 0.3
        c.append(t.boru(f"{ad}_k{i}", [(x, y, z), (x + r * 0.5 * math.cos(a), y + 0.02, z + r * 0.5 * math.sin(a)), (x + r * math.cos(a), y, z + r * math.sin(a))], r * 0.085, mat, 6))
    return c


# ---------------------------------------------------------------- arka plan
CARKLAR = {"cark_1": (-4.10, 5.60, 1.20, 12), "cark_2": (-4.00, 3.30, 0.95, 8), "cark_3": (4.15, 4.70, 1.25, 12)}


def ince_duvar(taslar, seviye=2):
    for o in taslar:
        s = o.modifiers.get("bol")
        if s:
            s.levels = s.render_levels = seviye
    return taslar


def kur_arka():
    y = DY
    k = kat(y)
    tug, koyu, acik = TUGLA(), TUGLA_KOYU(), TUGLA_ACIK()
    pir, celik, bakir, altin = PIRINC(), CELIK(), BAKIR(), ALTIN()

    # Orta niş: pres raylarının arası, sakin ve koyu tuğla (kralın arkası).
    yon = 2.72 * k
    yay = Z(7.7, y)

    def kemerde(x, z, w=0.0, h=0.0):
        if z < yay:
            return abs(x) < yon
        return math.hypot(x, z - yay) < yon

    nis_duvar = t.duvar("nis", -yon - 0.5, yon + 0.5, ZEM - 0.2, 14.6, y + 1.7, koyu, sira=0.78, en=(1.35, 2.0), derin=0.7, tohum=4, bozuk=0.03, pah=0.10)
    ince_duvar(nis_duvar)
    t.kutu("harc_nis", (12, 0.3, 18), (0, y + 1.64, 6), HARC_KOYU(), pah=0)
    for s in (-1, 1):
        t.kutu(f"harc_yan{s}", (8, 0.3, 18), (s * (yon + 4.05), y - 0.06, 6), HARC(), pah=0)
        t.kutu(f"nis_yan{s}", (0.3, 2.2, 18), (s * (yon + 0.1), y + 0.9, 6), koyu, pah=0)

    ince_duvar(t.duvar("yan", -10.4, 10.4, ZEM - 0.2, 14.6, y, tug, sira=0.60, en=(1.0, 1.55), derin=0.7, tohum=11, bozuk=0.028, pah=0.09,
                       delik=lambda x, z, w, h: abs(x) - w / 2 < yon + 0.05 and kemerde(max(0, abs(x) - w / 2 + 0.25), z)))
    g = random.Random(17)
    orta, mor = malz("d_tugla_orta", (0.58, 0.215, 0.10), (0.36, 0.11, 0.06), 0.2, puruz=0.76, kabart=0.35, desen=1.7, kenar=0.5), malz("d_tugla_mor", (0.33, 0.105, 0.085), (0.19, 0.05, 0.055), 0.2, puruz=0.8, kabart=0.35, desen=1.7, kenar=0.4)
    for o in hepsi():
        if o.name.startswith("yan_"):
            q = g.random()
            if q < 0.34:
                o.data.materials[0] = orta if q < 0.17 else mor
    # Taş kuşak: çarklarla üst duvarı ayırır, kazan bunun üstünde durur.
    kz = Z(6.93, y - 0.6)
    for s in (-1, 1):
        x = yon + 0.75
        i = 0
        while x < 10.2:
            t.kutu(f"kusak{s}{i}", (1.36, 0.95, 0.50), (s * (x + 0.70), y - 0.42, kz - 0.05), acik, pah=0.11, bozuk=0.012, tohum=500 + i)
            x += 1.40
            i += 1
        t.kutu(f"kusak_u{s}", (6.6, 1.15, 0.16), (s * (yon + 0.72 + 3.3), y - 0.46, kz + 0.28), PIRINC(), pah=0.06)
    # Nişin kemeri: açık bakır-taş bloklar.
    n = 13
    for i in range(n):
        a = math.pi * (i + 0.5) / n
        t.kutu(f"kemer{i}", (0.74, 1.0, (yon + 0.4) * math.pi / n - 0.05), ((yon + 0.36) * math.cos(a), y - 0.28, yay + (yon + 0.36) * math.sin(a)), acik, pah=0.10,
               don=(0, -a, 0), bozuk=0.02, tohum=300 + i)
    for s in (-1, 1):
        z = ZEM
        i = 0
        while z < yay - 0.05:
            h = min(0.95, yay - z)
            t.kutu(f"sove{s}{i}", (0.74 if i % 2 else 0.98, 1.0, h - 0.05), (s * (yon + (0.36 if i % 2 else 0.48)), y - 0.28, z + h / 2), acik, pah=0.10, bozuk=0.02, tohum=330 + i + s)
            z += h
            i += 1

    # Döşeme
    ds = DOSEME()
    doseme(ds)
    t.kutu("dos_harc", (26, 22, 0.2), (0, 2, ZEM - 0.17), HARC_KOYU(), pah=0)
    # Süpürgelik: duvarın dibinde pirinç çıta.
    for s in (-1, 1):
        t.kutu(f"supurgelik{s}", (6.4, 0.5, 0.42), (s * (yon + 0.95 + 3.2), y - 0.5, ZEM + 0.18), acik, pah=0.08, bozuk=0.01, tohum=4)

    # Pres tabanı: döşemeye gömülü çelik tabla ve pirinç çember.
    t.silindir("tabla", 2.95, 0.16, (0, 0.6, ZEM + 0.02), CELIK_KOYU(), pah=0.06, kenar=96)
    t.halka("tabla_cem", 2.72, 0.055, (0, 0.6, ZEM + 0.10), pir)
    for i in range(20):
        a = 2 * math.pi * i / 20
        t.kure(f"tabla_c{i}", 0.075, (2.45 * math.cos(a), 0.6 + 2.45 * math.sin(a), ZEM + 0.11), pir, olcek=(1, 1, 0.6), dilim=14)

    # Raylar
    ry = 2.2
    for s in (-1, 1):
        x = s * X(2.52, ry)
        t.kutu(f"ray{s}", (0.56, 0.60, 14.5), (x, ry, ZEM + 7.2), celik, pah=0.07)
        t.kutu(f"ray_ic{s}", (0.20, 0.12, 14.5), (x, ry - 0.29, ZEM + 7.2), CELIK_KOYU(), pah=0.03)
        for u in (-1, 1):
            t.kutu(f"ray_k{s}{u}", (0.13, 0.16, 14.5), (x + u * 0.205, ry - 0.33, ZEM + 7.2), CELIK_ACIK(), pah=0.045)
        for i, cz in enumerate((2.05, 3.95, 5.85, 7.75)):
            z = Z(cz, ry)
            t.kutu(f"ray_b{s}{i}", (0.76, 0.86, 0.30), (x, ry, z), pir, pah=0.09)
            for u in (-1, 1):
                percin(f"ray_p{s}{u}{i}", x + u * 0.24, ry - 0.44, z, 0.065, altin)
        # Ayak: basamaklı döküm kaide.
        t.kutu(f"ayak{s}a", (1.12, 1.3, 0.34), (x, ry - 0.05, ZEM + 0.17), celik, pah=0.10)
        t.kutu(f"ayak{s}b", (0.92, 1.05, 0.30), (x, ry - 0.05, ZEM + 0.46), pir, pah=0.10)
        for u in (-1, 1):
            t.silindir(f"ayak_c{s}{u}", 0.12, 0.14, (x + u * 0.42, ry - 0.55, ZEM + 0.38), pir, kenar=6, pah=0.03)

    # Üst kiriş: vidalı milin geçtiği kulaklı başlık.
    by = 1.9
    kz = Z(10.10, by)
    t.kutu("kiris", (6.5, 1.2, 1.12), (0, by, kz), celik, pah=0.16)
    for s in (-1, 1):
        t.kutu(f"kiris_c{s}", (6.7, 1.3, 0.20), (0, by - 0.03, kz + s * 0.52), pir, pah=0.07)
        t.kutu(f"kiris_u{s}", (0.95, 1.4, 1.36), (s * 2.68, by, kz), pir, pah=0.16)
        t.kutu(f"kiris_v{s}", (0.62, 0.2, 0.92), (s * 2.68, by - 0.72, kz), celik, pah=0.08)
        for u in (-1, 1):
            for v in (-1, 1):
                percin(f"kiris_p{s}{u}{v}", s * 2.68 + u * 0.20, by - 0.83, kz + v * 0.33, 0.085, altin)
        pati(f"kiris_pt{s}", 0.72, (s * 1.85, by - 0.61, kz), altin)
        kulak(f"kiris_kl{s}", s * 0.98, by + 0.1, kz + 0.62, 0.86, 0.72, s, pir, PEMBE(), 0.7)
    t.kutu("kiris_g", (2.75, 1.7, 1.42), (0, by - 0.05, kz), pir, pah=0.28, dilim=5)
    t.kutu("kiris_g2", (2.25, 0.2, 1.06), (0, by - 0.92, kz), CELIK_KOYU(), pah=0.09)

    # Çarkların yuvaları: demir göbek levhası, mil ucu ve raylara giden mil.
    for ad, (cx, cz, r, _) in CARKLAR.items():
        d = 7.0
        x, z, kk = X(cx, d), Z(cz, d), kat(d)
        s = 1 if cx > 0 else -1
        t.silindir(ad + "_y1", r * 0.66 * kk, 0.30, (x, d, z), celik, don=(R(90), 0, 0), pah=0.08, kenar=64)
        t.halka(ad + "_y2", r * 0.60 * kk, 0.07, (x, d - 0.16, z), pir, don=(R(90), 0, 0))
        t.silindir(ad + "_y3", r * 0.34 * kk, 0.5, (x, d - 0.15, z), CELIK_KOYU(), don=(R(90), 0, 0), pah=0.08, kenar=48)
        t.silindir(ad + "_y4", r * 0.17 * kk, 0.9, (x, d - 0.3, z), CELIK_ACIK(), don=(R(90), 0, 0), pah=0.06, kenar=32)
        for i in range(8):
            a = i * math.pi / 4 + 0.39
            percin(f"{ad}_yp{i}", x + r * 0.47 * kk * math.cos(a), d - 0.17, z + r * 0.47 * kk * math.sin(a), 0.075, altin)
        ic = s * X(2.6, 6.0)
        t.silindir(ad + "_mil", 0.17, abs(x - ic) + 0.4, ((x + ic) / 2, d - 0.05, z), CELIK_ACIK(), don=(0, R(90), 0), pah=0.02)
        t.silindir(ad + "_bil", 0.30, 0.42, (s * X(3.02, d), d - 0.05, z), pir, don=(0, R(90), 0), pah=0.07)
        # Çarkın duvara düşen yuvarlak gölgesi (çarkın kendisi ayrı katman).
        g = t.silindir("golge_" + ad, r * 0.90 * kk, 0.10, (x, d - 1.65, z), CELIK_KOYU(), don=(R(90), 0, 0), pah=0, kenar=48)
        GOLGE.append(g)

    # Fırın: sağ altta, 3. çarkın altında.
    fy, fx = 6.9, X(3.98, 6.9)
    fz = ZEM
    fr, fs = 0.86, 0.72
    t.kutu("firin_arka", (1.8, 0.1, 1.66), (fx, y - 0.50, fz + 0.80), ates_malzemesi("ates", fz - 0.3, fz + 1.35, 0.75), pah=0)
    t.kutu("firin_taban", (1.7, 1.3, 0.12), (fx, y - 0.9, fz + 0.02), t.isik_malzemesi("kor", (1.0, 0.30, 0.03), 1.5), pah=0.02)
    for i in range(9):
        a = math.pi * (i + 0.5) / 9
        t.kutu(f"fkemer{i}", (0.52, 1.7, (fr + 0.26) * math.pi / 9 - 0.03), (fx + (fr + 0.26) * math.cos(a), fy + 0.2, fz + fs + (fr + 0.26) * math.sin(a)), acik, pah=0.08,
               don=(0, -a, 0), bozuk=0.018, tohum=400 + i)
    for s in (-1, 1):
        for i in range(2):
            t.kutu(f"fsove{s}{i}", (0.60, 1.7, 0.35), (fx + s * (fr + 0.30), fy + 0.2, fz + 0.18 + i * 0.37), acik, pah=0.08, bozuk=0.018, tohum=420 + i + s)
    t.kutu("fesik", (2.7, 1.0, 0.20), (fx, fy - 0.75, fz + 0.09), celik, pah=0.07)
    t.halka("fcember", fr + 0.02, 0.07, (fx, fy - 0.72, fz + fs), pir, don=(R(90), 0, 0))
    # Potanın arkasında tombul alevler.
    for i, (dx, en, by_, rk, gc) in enumerate(((-0.56, 0.46, 1.10, (1.0, 0.36, 0.03), 1.1), (0.54, 0.50, 1.16, (1.0, 0.36, 0.03), 1.1), (-0.02, 0.74, 1.46, (1.0, 0.40, 0.03), 1.15),
                                             (-0.55, 0.25, 0.68, (1.0, 0.70, 0.14), 1.3), (0.54, 0.28, 0.72, (1.0, 0.70, 0.14), 1.3), (0.0, 0.44, 1.12, (1.0, 0.76, 0.18), 1.35))):
        alev = [(-0.5, 0.18), (-0.30, 0.0), (0.30, 0.0), (0.5, 0.18), (0.42, 0.45), (0.16, 0.70), (0.10, 1.0), (-0.14, 0.74), (-0.42, 0.48)]
        t.cokgen(f"alev{i}", yuvarlat([(p * en, q * by_) for p, q in alev], 0.10), 0.02, (fx + dx, y - 0.62 - 0.05 * (i // 3), fz + 0.05), t.isik_malzemesi(f"alev{i}", rk, gc), pah=0.02)
    # Potada erimiş altın.
    torna("pota", yumusak([(a * 0.86, b * 0.80) for a, b in [(0.05, 0.0), (0.36, 0.0), (0.50, 0.30), (0.55, 0.66), (0.62, 0.70), (0.62, 0.80), (0.50, 0.80), (0.46, 0.62), (0.02, 0.62)]]), (fx, fy - 0.1, fz + 0.12), CELIK_KOYU(), 48)
    t.silindir("eriyik", 0.42, 0.05, (fx, fy - 0.1, fz + 0.12 + 0.59), t.isik_malzemesi("eriyik", (1.0, 0.72, 0.20), 1.8), pah=0.01)
    for i, (dx, r) in enumerate(((-0.62, 0.17), (-0.42, 0.13), (0.58, 0.18), (0.40, 0.12), (0.72, 0.10))):
        t.kure(f"kor{i}", r, (fx + dx, fy - 0.15 - 0.1 * (i % 2), fz + 0.18), t.malzeme(f"korm{i}", (0.55, 0.12, 0.03), (0.15, 0.03, 0.02), isima=(1.0, 0.25, 0.02), isima_gucu=0.9), olcek=(1, 1, 0.8), dilim=16)

    # Kazan: sağ üstte, kedi kulaklı bakır tank.
    ky = 6.2
    kx, kk = X(4.22, ky), kat(ky)
    kb = Z(6.75, ky)
    r = 1.02 * kk
    h = Z(9.05, ky) - kb
    pr = [(0.05, 0.0), (r * 0.80, 0.02), (r, 0.22), (r, h), (r * 0.97, h + 0.22), (r * 0.80, h + 0.62), (r * 0.48, h + 0.92), (0.05, h + 1.0)]
    torna("kazan", yumusak(pr), (kx, ky, kb), bakir, 72)
    for i, hh in enumerate((0.34, h * 0.52, h - 0.02)):
        t.halka(f"kazan_b{i}", r * 1.0, 0.105, (kx, ky, kb + hh), pir)
        for j in range(18):
            a = 2 * math.pi * j / 18 + 0.1
            if math.sin(a) < 0.1:
                t.kure(f"kazan_p{i}{j}", 0.07, (kx + (r + 0.09) * math.cos(a), ky + (r + 0.09) * math.sin(a), kb + hh), altin, dilim=12)
    for s in (-1, 1):
        kulak(f"kazan_kl{s}", kx + s * 0.66, ky - 0.1, kb + h + 0.42, 0.80, 0.86, s, bakir, PEMBE(), 0.42)
    gosterge("kazan_gos", kx - 0.02, ky - r - 0.10, kb + h * 0.76, 0.46, pir, pim=True)
    t.boru("kazan_ibre", [(kx - 0.02, ky - r - 0.24, kb + h * 0.76), (kx - 0.24, ky - r - 0.24, kb + h * 0.76 + 0.20)], 0.035, KIRMIZI(), 4)
    # Kazanın ateş kapağı: ızgarasından turuncu ışık.
    t.silindir("kapak", 0.40, 0.20, (kx, ky - r + 0.02, kb + h * 0.24), CELIK_KOYU(), don=(R(90), 0, 0), pah=0.05)
    t.silindir("kapak_i", 0.29, 0.06, (kx, ky - r - 0.09, kb + h * 0.24), t.isik_malzemesi("kapak_is", (1.0, 0.38, 0.05), 1.3), don=(R(90), 0, 0), pah=0.01)
    for i in range(3):
        t.kutu(f"kapak_{i}", (0.66, 0.08, 0.07), (kx, ky - r - 0.13, kb + h * 0.24 + (i - 1) * 0.17), CELIK_KOYU(), pah=0.02)
    for s in (-1, 1):
        t.kutu(f"kazan_a{s}", (0.34, 0.6, 0.36), (kx + s * 0.72, ky - 0.10, kb - 0.14), celik, pah=0.08)
    t.kutu("raf", (2.95, 2.3, 0.20), (kx, ky + 0.55, kb - 0.40), celik, pah=0.07)
    t.kutu("raf_b", (3.05, 0.16, 0.26), (kx, ky - 0.62, kb - 0.40), pir, pah=0.06)
    for s in (-1, 1):
        yontu(f"raf_d{s}", yuvarlat([(-0.16, 0.0), (0.16, 0.0), (0.12, -0.42), (0.0, -0.62), (-0.12, -0.42)], 0.08), 0.9, (kx + s * 0.95, ky + 0.25, kb - 0.48), pir, voksel=0.02, tur=5)
    t.boru("kazan_t", [(kx, ky, kb + h + 0.8), (kx, ky, kb + h + 1.6), (kx, ky, kb + h + 3.2)], 0.30, bakir)
    flans("kazan_tf", (kx, ky, kb + h + 1.14), 0.30, pir, yatay=False)

    # Borular: üstte boydan boya kalın hat, inen kollar.
    by2 = 7.0
    uz = Z(11.05, by2)
    t.boru("hat", [(-11, by2, uz), (-4, by2, uz), (4, by2, uz), (11, by2, uz)], 0.34, bakir)
    for i, cx in enumerate((-6.4, -3.2, 3.0, 6.3)):
        flans(f"hat_f{i}", (X(cx, by2), by2, uz), 0.34, pir)
    for s, cx, alt in ((-1, -5.88, ZEM), (1, 5.88, ZEM)):
        x = X(cx, by2)
        t.boru(f"in{s}", [(x, by2, uz), (x, by2, uz - 3), (x, by2, alt)], 0.27, bakir)
        for i, cz in enumerate((3.6, 7.05, 9.8)):
            flans(f"in{s}f{i}", (x, by2, Z(cz, by2)), 0.27, pir, yatay=False)
        t.boru(f"kol{s}", [(x, by2, Z(5.35, by2)), (x + s * 0.6, by2 - 0.1, Z(5.35, by2)), (x + s * 3.5, by2, Z(5.35, by2))], 0.21, bakir)
        flans(f"kol{s}f", (x + s * 0.55, by2 - 0.05, Z(5.35, by2)), 0.21, pir)
        t.silindir(f"govde_v{s}", 0.36, 0.5, (x, by2 - 0.05, Z(5.35, by2)), pir, pah=0.08)
    vana("v1", X(-5.88, 6.4), 6.35, Z(5.35, 6.4), 0.46, KIRMIZI())
    gosterge("g1", X(5.88, 6.4), 6.55, Z(5.35, 6.4), 0.50, pir, pim=True)
    t.boru("g1i", [(X(5.88, 6.4), 6.40, Z(5.35, 6.4)), (X(5.88, 6.4) + 0.22, 6.40, Z(5.35, 6.4) + 0.22)], 0.035, KIRMIZI(), 4)

    # Mor flama: sol üstte, altın saçaklı, balık ve pati.
    fy = 7.0
    flama("flama", X(-4.50, fy), fy, Z(10.30, fy), 1.62 * kat(fy), 2.95 * kat(fy))

    # Sol: kasalar, çuvallar, sikke tepeleri. Sağ kenar: kasalar.
    m = sikke_agi("yigin_sikke", 0.38, pati_yuksekligi, 0.24, 26, 48, 24, 0.24)
    kasa("ks1", X(-6.35, 5.6), 5.6, ZEM, 1.55, 0.10)
    kasa("ks2", X(-6.55, 5.7), 5.7, ZEM + 1.58, 1.30, -0.16)
    kasa("ks3", X(6.45, 5.6), 5.6, ZEM, 1.50, -0.14)
    kasa("ks4", X(6.62, 5.8), 5.8, ZEM + 1.53, 1.15, 0.12)
    yigin("y1", m, 0.38, X(-4.35, 5.0), 5.0, 1.75, 1.2, 1.02, 84, tohum=3)
    yigin("y2", m, 0.38, X(-5.9, 3.0), 3.0, 1.35, 1.0, 0.72, 50, tohum=6)
    yigin("y3", m, 0.38, X(6.0, 3.2), 3.2, 1.35, 1.0, 0.70, 50, tohum=9)
    cuval("cv1", X(-3.42, 5.6), 5.6, ZEM, 0.62, 2)
    cuval("cv2", X(5.45, 5.2), 5.2, ZEM, 0.60, 5)
    deste("d1", m, 0.38, X(-3.32, 3.9), 3.9, 5, tohum=2)
    deste("d2", m, 0.38, X(-3.72, 3.5), 3.5, 3, tohum=4)
    deste("d3", m, 0.38, X(4.95, 3.9), 3.9, 6, tohum=7)
    g = random.Random(5)
    for i, (cx, yy) in enumerate(((-3.35, 1.6), (-4.6, 1.2), (-3.9, 0.0), (-5.4, -0.6), (3.5, 1.9), (4.5, 1.1), (3.75, -0.3), (5.6, 0.2), (-3.2, 5.2), (3.25, 4.6))):
        sikke_koy(f"yer{i}", m, (X(cx, yy), yy, ZEM + 0.08), (g.uniform(-0.12, 0.12), g.uniform(-0.12, 0.05), 1), g.uniform(0, 6))

    # Kalıbın yuvası: kalıptan bir parmak geniş koyu tabla, çevresinde ince değme gölgesi gibi görünür.
    t.silindir("kalip_yuva", 2.17, 0.06, (0, 0, ZEM + 0.10), malz("d_yuva", (0.060, 0.030, 0.060), (0.045, 0.020, 0.045), 0.0, kabart=0.0, kenar=0.0), pah=0.02, kenar=96)

    # Fenerler
    t.fener("fn1", (X(-6.55, 5.0), 5.0, Z(7.55, 5.0)), 1.1, 210)
    t.zincir("fnz1", (X(-6.55, 5.0), 5.0, Z(8.35, 5.0)), (X(-6.55, 5.0), 5.0, Z(11.9, 5.0)), 0.28, 0.045, t.DEMIR())
    t.fener("fn2", (X(6.55, 5.0), 5.0, Z(7.55, 5.0)), 1.1, 210)
    t.zincir("fnz2", (X(6.55, 5.0), 5.0, Z(8.35, 5.0)), (X(6.55, 5.0), 5.0, Z(11.9, 5.0)), 0.28, 0.045, t.DEMIR())

    for ad, cx in (("fn1", -6.55), ("fn2", 6.55)):
        t.kure(ad + "_alev", 0.12, (X(cx, 5.0), 4.66, Z(7.50, 5.0)), t.isik_malzemesi(ad + "_al", (1.0, 0.95, 0.72), 1.5), olcek=(0.95, 0.4, 1.9), dilim=24)
        e = next(n for n in bpy.data.materials[ad + "_cam"].node_tree.nodes if n.type == "EMISSION")
        e.inputs[0].default_value, e.inputs[1].default_value = (1.0, 0.56, 0.15, 1), 1.15

    # Işık
    ortam(0.42)
    t.alan_isik("ana", (-7, -13, 16), (0, 4, 4.5), (1.0, 0.82, 0.62), 1900, 6)
    t.alan_isik("dolgu", (11, -10, 7), (1, 4, 4), (0.58, 0.50, 1.0), 520, 7)
    t.nokta_isik("firin_is", (fx, fy - 1.6, fz + 1.0), (1.0, 0.42, 0.10), 240, 0.6)
    t.nokta_isik("firin_ic", (fx, fy + 0.6, fz + 1.1), (1.0, 0.42, 0.10), 60, 0.4)
    t.nokta_isik("sol_sicak", (X(-4.3, 2), 1.5, 3.2), (1.0, 0.62, 0.28), 110, 0.8)
    t.nokta_isik("nis_is", (0, 6.6, Z(3.4, 7)), (0.86, 0.40, 0.58), 170, 1.6)
    bak(GOZ)
    return [o for o in hepsi() if o not in GOLGE]


GOLGE = []


def flama(ad, x, y, z, en, boy):
    """Dalgalı kumaş flama; z üst kenarı. Kenarı altın şeritli, ucu üç dilimli."""
    def nokta(u, v, one=0.0):
        # u -1..1, v 0..1 (yukarıdan aşağı)
        uc = 1.0 + 0.13 * (1 - abs(u)) * (v ** 3)
        px = u * en / 2 * (1 - 0.05 * v)
        pz = -v * boy * uc
        py = -0.10 * math.sin(u * 5.0 + 0.5) * (0.3 + 0.7 * v) - 0.04 * math.sin(v * 6)
        return (px, py - one, pz)

    def serit(ad2, u0, u1, v0, v1, mat, one, nu, nv, kal):
        ko = [nokta(u0(v0 + (v1 - v0) * j / nv) + (u1(v0 + (v1 - v0) * j / nv) - u0(v0 + (v1 - v0) * j / nv)) * i / nu, v0 + (v1 - v0) * j / nv, one)
              for j in range(nv + 1) for i in range(nu + 1)]
        yu = [(j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i) for j in range(nv) for i in range(nu)]
        o = ag(ad2, ko, yu, mat, (x, y, z))
        s = o.modifiers.new("kal", "SOLIDIFY")
        s.thickness = kal
        p = o.modifiers.new("pah", "BEVEL")
        p.width = 0.015
        p.segments = 2
        p.limit_method = "ANGLE"
        return o

    serit(ad, lambda v: -1, lambda v: 1, 0, 1, KUMAS(), 0, 44, 40, 0.05)
    a = ALTIN()
    for s in (-1, 1):
        serit(f"{ad}_k{s}", lambda v, s=s: s * 0.90 - 0.055, lambda v, s=s: s * 0.90 + 0.055, 0.02, 1.0, a, 0.035, 3, 40, 0.03)
    serit(f"{ad}_a", lambda v: -0.95, lambda v: 0.95, 0.955, 1.0, a, 0.04, 40, 3, 0.03)
    serit(f"{ad}_u", lambda v: -0.95, lambda v: 0.95, 0.10, 0.125, a, 0.04, 40, 2, 0.03)
    t.silindir(ad + "_cub", 0.085, en * 1.22, (x, y - 0.02, z), a, don=(0, R(90), 0), pah=0.02)
    for s in (-1, 1):
        t.kure(f"{ad}_top{s}", 0.17, (x + s * en * 0.62, y - 0.02, z), a, dilim=24)
    for i in range(13):
        u = -0.90 + 1.8 * i / 12
        p = nokta(u, 1.0, 0.03)
        t.kure(f"{ad}_s{i}", 0.075, (x + p[0], y + p[1], z + p[2] - 0.10), a, olcek=(0.8, 0.8, 1.7), dilim=14)
    pati(ad + "_p", en * 0.58, (x, y - 0.10, z - boy * 0.40), a, 0.34)
    b = en * 0.30
    balik = [(-1.0, 0.0), (-0.55, 0.42), (0.05, 0.50), (0.55, 0.22), (1.05, 0.50), (0.92, 0.0), (1.05, -0.50), (0.55, -0.22), (0.05, -0.50), (-0.55, -0.42)]
    levha(ad + "_b", [(p * b, q * b) for p, q in yuvarlat(balik, 0.35)], 0.20, (x, y - 0.12, z - boy * 0.74), a, pah=0.095, dilim=6)
    t.kure(ad + "_bg", 0.06, (x - b * 0.52, y - 0.21, z - boy * 0.74 + b * 0.1), KUMAS(), dilim=12)


# ---------------------------------------------------------------- çarklar
def kur_cark(ad):
    cx, cz, r, n = CARKLAR[ad]
    x, z = cx, cz
    pir, altin, bak_ = PIRINC(), ALTIN(), BAKIR()
    # Dişler: tombul, ucu yuvarlak. Sayısı 4'ün katı: resmin ortası tam eksende kalır.
    kok, w = r * (0.84 if n > 8 else 0.80), math.pi / n
    dis = []
    for i in range(n):
        a = 2 * math.pi * i / n
        for f, q in ((-1.0, kok), (-0.62, kok * 1.005), (-0.44, r * 0.985), (-0.18, r), (0.18, r), (0.44, r * 0.985), (0.62, kok * 1.005)):
            dis.append((q * math.cos(a + f * w), q * math.sin(a + f * w)))
    dis = yuvarlat(dis, r * 0.035, 3)
    # Kolların arası boş: 5 ya da 6 gözlü.
    kol = 5 if n == 8 else 6
    goz = []
    for i in range(kol):
        a = 2 * math.pi * i / kol + math.pi / 2
        g, i1, i2 = math.pi / kol, r * 0.44, r * 0.64
        p = [(i2 * math.cos(a + g * q), i2 * math.sin(a + g * q)) for q in np.linspace(-0.66, 0.66, 11)]
        p += [(i1 * math.cos(a + g * q), i1 * math.sin(a + g * q)) for q in np.linspace(0.52, -0.52, 7)]
        goz.append(yuvarlat(p, r * 0.05, 3)[::-1])
    levha("cark", dis, 0.34, (x, 0, z), TUNC(), goz, pah=0.055 * r + 0.01)
    # Kalın dış halka ve perçinler
    t.halka("ch1", r * 0.735, r * 0.056, (x, -0.16, z), altin if ad != "cark_2" else bak_, don=(R(90), 0, 0))
    for i in range(kol):
        a = 2 * math.pi * (i + 0.5) / kol + math.pi / 2
        percin(f"cp{i}", x + r * 0.545 * math.cos(a), -0.17, z + r * 0.545 * math.sin(a), r * 0.050, altin)
    # Göbek: bakır çember, mor mine, altın pati
    t.silindir("cg0", r * 0.425, 0.36, (x, -0.10, z), bak_ if ad != "cark_2" else pir, don=(R(90), 0, 0), pah=0.07, kenar=64)
    t.halka("cg1", r * 0.36, r * 0.050, (x, -0.29, z), altin, don=(R(90), 0, 0))
    t.kure("cg2", r * 0.335, (x, -0.24, z), MINE_MOR(), olcek=(1, 0.22, 1))
    pati("cgp", r * 0.54, (x, -0.30, z + r * 0.005), altin, 0.36)
    # Işık: önden, yumuşak; parça dönerken ışık yönü göze batmasın.
    ortam(0.62, alt=(0.72, 0.38, 0.17), yan=(0.92, 0.58, 0.46))
    t.alan_isik("ana", (x - 4, -13, z + 6), (x, 0, z), (1.0, 0.88, 0.72), 900, 6)
    t.alan_isik("dolgu", (x + 5, -12, z - 3), (x, 0, z), (1.0, 0.62, 0.55), 380, 6)
    bak(duz=True)
    return hepsi()


# ---------------------------------------------------------------- pres
PRES_GOZ, PRES_DERIN, PRES_ALT = -5.0, 1.85, 7.20


def kur_pres():
    """Presin başı somurtkan bir kedi suratı: kadranlar göz, buhar yarıkları bıyık. Alt kenarı y = 720 (yukarıdayken)."""
    zf = PRES_GOZ + (PRES_ALT - PRES_GOZ) * (t.UZAKLIK + PRES_DERIN) / t.UZAKLIK
    d = PRES_DERIN
    cel, pir, altin, koyu, ac, bak_ = CELIK(), PIRINC(), ALTIN(), CELIK_KOYU(), CELIK_ACIK(), BAKIR()
    ust = 1.60
    dis = yuvarlat([(-2.08, 0.12), (2.08, 0.12), (2.10, 0.95), (1.86, ust), (-1.86, ust), (-2.10, 0.95)], [0.05, 0.05, 0.35, 0.34, 0.34, 0.35], 8)
    ic = [(x * 0.915, 0.86 + (z - 0.86) * 0.80) for x, z in dis]
    levha("govde", dis, d - 0.1, (0, d / 2, zf), cel, pah=0.12, dilim=6)
    levha("cerceve", dis, 0.20, (0, 0.02, zf), pir, [ic[::-1]], pah=0.055)
    levha("yuz", ic, 0.10, (0, 0.03, zf), cel, pah=0.03)
    # Alt kalıp tablası: kalın çelik, önünde pirinç bant. Alt kenarı dümdüz.
    t.kutu("tabla", (4.34, d, 0.36), (0, d / 2, zf + 0.18), koyu, pah=0.05)
    levha("tabla_cer", dortgen(4.34, d, 0.10), 0.10, (0, d / 2, zf + 0.03), ac, [dortgen(4.34 - 0.30, d - 0.30, 0.10)[::-1]], pah=0.03, don=(R(90), 0, 0))
    t.kutu("bant", (4.40, 0.16, 0.22), (0, -0.03, zf + 0.20), pir, pah=0.06)
    for i in range(9):
        percin(f"bp{i}", -1.96 + i * 0.49, -0.11, zf + 0.20, 0.055, altin)
    # Alt yüz: üç sikke kalıbı, ortada kedi kafası.
    asagi = (R(90), 0, 0)
    for cx, r in ((0, 0.74), (-1.36, 0.50), (1.36, 0.50)):
        t.silindir(f"kalip{cx}", r, 0.05, (cx, d * 0.5, zf - 0.005), malz("d_kalip_ic", (0.66, 0.26, 0.04), (0.50, 0.17, 0.02), puruz=0.4, metal=0.5, kabart=0), pah=0.01, kenar=64)
        t.halka(f"kalipc{cx}", r, 0.062, (cx, d * 0.5, zf - 0.02), pir, olcek=(1, 1, 0.7))
    # Kedi kafası: yuvarlak baş, iki ayrı kulak; aşağıdan basık göründüğü için kulaklar uzun tutulur.
    yk = d * 0.5
    t.kure("alt_kedi", 1.0, (0, yk + 0.16, zf - 0.02), altin, olcek=(0.56, 0.45, 0.13))
    for s in (-1, 1):
        ku = yuvarlat([(s * 0.52, -0.02), (s * 0.12, 0.22), (s * 0.44, 0.62)][::s], 0.10)
        yontu(f"alt_kul{s}", ku, 0.16, (0, yk, zf - 0.03), altin, don=asagi, tur=8)
        ki = [(s * 0.375 + (p - s * 0.375) * 0.50, 0.29 + (q - 0.29) * 0.50) for p, q in ku]
        yontu(f"alt_kulic{s}", ki, 0.05, (0, yk, zf - 0.105), PEMBE(), don=asagi, tur=3)
        t.kure(f"alt_goz{s}", 0.105, (s * 0.235, yk + 0.05, zf - 0.125), SIYAH(), olcek=(1, 1.45, 0.45), dilim=20)
        t.kure(f"alt_yanak{s}", 0.125, (s * 0.105, yk + 0.33, zf - 0.13), altin, olcek=(1, 0.9, 0.5), dilim=20)
        pati(f"alt_pati{s}", 0.84, (s * 1.36, d * 0.5, zf - 0.03), altin, 0.22, don=asagi)
    t.kure("alt_burun", 0.075, (0, yk + 0.20, zf - 0.16), PEMBE(), olcek=(1.25, 1.0, 0.6), dilim=16)

    # Gözler
    gz = zf + 0.93
    for s in (-1, 1):
        t.silindir(f"goz_yuva{s}", 0.565, 0.16, (s * 0.80, -0.03, gz), koyu, don=(R(90), 0, 0), pah=0.05, kenar=64)
        gosterge(f"goz{s}", s * 0.80, -0.12, gz, 0.50, pir)
        # Kaşlar: içe doğru inen kalın çelik kapak; huysuz ama şapşal.
        kas = yuvarlat([(-0.56, -0.03), (-0.50, -0.13), (0.50, -0.13), (0.56, -0.03), (0.44, 0.13), (0.0, 0.20), (-0.44, 0.13)], 0.08)
        yontu(f"kas{s}", kas, 0.32, (s * 0.84, -0.30, gz + 0.47), bak_, don=(0, R(13) * s, 0), voksel=0.012, tur=22)
        percin(f"kasp{s}", s * 0.84, -0.46, gz + 0.485, 0.07, altin)
    # Burun ve ağız
    yontu("burun", yuvarlat([(-0.24, 0.13), (0.24, 0.13), (0.0, -0.17)], 0.12), 0.26, (0, -0.10, zf + 0.70), PEMBE(), tur=22)
    for s in (-1, 1):
        t.boru(f"agiz{s}", [(0, -0.09, zf + 0.58), (s * 0.03, -0.09, zf + 0.47), (s * 0.15, -0.09, zf + 0.41), (s * 0.27, -0.09, zf + 0.48)], 0.040, SIYAH(), 10)
        # Bıyık yerine buhar yarıkları: yelpaze gibi üç yarık.
        for i, (e, bz, uz) in enumerate(((14, 0.86, 0.50), (0, 0.66, 0.56), (-13, 0.47, 0.48))):
            yer = (s * 1.60, -0.035, zf + bz)
            b = dortgen(uz, 0.135, 0.065)
            levha(f"by{s}{i}", b, 0.10, yer, pir, [dortgen(uz - 0.09, 0.055, 0.027)[::-1]], pah=0.02, don=(0, -R(e) * s, 0))
            levha(f"byi{s}{i}", dortgen(uz - 0.06, 0.08, 0.03), 0.04, yer, SIYAH(), pah=0.005, don=(0, -R(e) * s, 0))
    # Kulaklar
    for s in (-1, 1):
        kulak(f"kulak{s}", s * 1.50, 0.50, zf + ust - 0.10, 0.86, 0.70, s, pir, PEMBE(), 0.55, egim=0.26)
    # Milin girdiği bilezik
    torna("bilezik", yumusak([(0.05, -0.1), (0.98, -0.1), (0.98, 0.14), (0.80, 0.18), (0.78, 0.36), (0.05, 0.36)]), (0, 0.9, zf + ust), pir, 72)
    for i in range(12):
        a = 2 * math.pi * i / 12 + 0.13
        t.silindir(f"bilp{i}", 0.075, 0.10, (0.88 * math.cos(a), 0.9 + 0.88 * math.sin(a), zf + ust + 0.17), altin, kenar=6, pah=0.02)
    # Raylara oturan yan kızaklar
    for s in (-1, 1):
        t.kutu(f"kizak{s}", (0.34, 0.9, 0.84), (s * 2.18, 0.65, zf + 0.72), koyu, pah=0.09)
        for u in (-1, 1):
            t.silindir(f"teker{s}{u}", 0.17, 0.30, (s * 2.23, 0.16, zf + 0.72 + u * 0.23), pir, don=(R(90), 0, 0), pah=0.05, kenar=32)
            percin(f"tekerp{s}{u}", s * 2.23, 0.0, zf + 0.72 + u * 0.23, 0.06, altin)
    # Işık: üstten sıcak, alttan fırın kızıllığı (alt yüz karanlıkta kalmaz).
    ortam(0.60, alt=(0.62, 0.24, 0.12))
    t.alan_isik("ana", (-6, -11, 15), (0, 0, zf + 0.7), (1.0, 0.86, 0.68), 1250, 5)
    t.alan_isik("dolgu", (9, -9, 9), (0, 0, zf + 0.7), (0.60, 0.52, 1.0), 420, 6)
    t.alan_isik("alttan", (1.5, -5, 1.0), (0, 0.9, zf), (1.0, 0.56, 0.24), 420, 4)
    bak(PRES_GOZ)
    return hepsi()


MIL_ADIM = 0.75


def kur_pres_mil():
    """Vidalı mil: 12 diş x 75 birim = 900. Paralel kamera: üst üste dizilince dişler tutar."""
    alt, boy, nz, na = 1.5, 9.0, 480, 72
    kose, yuz = [], []
    for j in range(nz + 1):
        z = boy * j / nz
        for i in range(na):
            a = 2 * math.pi * i / na
            f = (z / MIL_ADIM - a / (2 * math.pi)) % 1.0
            # Yuvarlak omuzlu kare diş.
            u = 0.5 - 0.5 * math.cos(2 * math.pi * f)
            u = min(1.0, max(0.0, (u - 0.22) / 0.50))
            u = u * u * (3 - 2 * u)
            r = 0.435 + 0.165 * u
            kose.append((r * math.cos(a), r * math.sin(a), z))
    for j in range(nz):
        for i in range(na):
            b, c = j * na + i, j * na + (i + 1) % na
            yuz.append((b, c, c + na, b + na))
    ag("mil", kose, yuz, CELIK_ACIK(), (0, 0, alt))
    ortam(0.55)
    # Işık sonsuz uzakta gibi: diş diş aynı parlar.
    for ad, yon, renk, guc in (("g1", (0.55, 0.75, -0.55), (1.0, 0.86, 0.68), 3.4), ("g2", (-0.8, 0.5, 0.05), (0.62, 0.52, 1.0), 1.5)):
        v = bpy.data.lights.new(ad, "SUN")
        v.energy, v.color, v.angle = guc, renk, 0.35
        o = bpy.data.objects.new(ad, v)
        o.rotation_euler = Vector(yon).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.collection.objects.link(o)
    bak(duz=True)
    return hepsi()


# ---------------------------------------------------------------- kalıp ve kelepçe
def kur_kalip():
    """Kralın bastığı sikke kalıbı: çelik gövde, altın tabla. Üstü tam y = 120'de."""
    z = 1.20
    torna("kal_govde", yumusak([(0.05, -0.30), (2.02, -0.30), (2.10, -0.24), (2.10, -0.06), (2.0, -0.02), (1.94, -0.12), (0.05, -0.12)]), (0, 0, z), CELIK(), 128)
    # Tırtıl: sikke kenarı gibi dik dişler.
    for i in range(72):
        a = 2 * math.pi * (i + 0.5) / 72
        if math.sin(a) < 0.25:
            t.kutu(f"kt{i}", (0.075, 0.10, 0.17), (2.075 * math.cos(a), 2.075 * math.sin(a), z - 0.15), ALTIN(), pah=0.03, don=(0, 0, a + math.pi / 2))
    t.halka("kal_dis", 2.0, 0.080, (0, 0, z - 0.01), TUNC())
    m = sikke_agi("kal_yuz", 1.93, pati_yuksekligi, 0.02, 120, 200, 0)
    o = sikke_koy("kal_yuz", m, (0, 0, z - 0.06), (0, 0, 1))
    o.scale = (1, 0.6, 1)
    for i in range(16):
        a = 2 * math.pi * i / 16
        t.kure(f"kn{i}", 0.075, (1.70 * math.cos(a), 1.70 * math.sin(a), z + 0.02), ALTIN(), olcek=(1, 1, 0.6), dilim=16)
    ortam(0.62, alt=(0.72, 0.38, 0.17), yan=(0.90, 0.56, 0.48))
    t.alan_isik("ana", (-6, -11, 12), (0, 0, z), (1.0, 0.86, 0.68), 950, 5)
    t.alan_isik("dolgu", (9, -9, 5), (0, 0, z), (0.86, 0.56, 0.80), 380, 6)
    bak(GOZ)
    return hepsi()


def kur_kelepce():
    """Ayakların önünden geçen altın kelepçe: kalın yarım çember, iki yanda menteşe, ortada kedi kulaklı kilit."""
    z = 1.20
    altin, pir, cel = ALTIN(), PIRINC(), CELIK()
    rx, ry, bz = 1.30, 0.95, z + 0.47
    # Yassı bant: dikdörtgen kesitli yarım çember. Altından kralın parmakları görünür.
    kose, yuz, n = [], [], 60
    kesit = yuvarlat([(-0.07, -0.115), (0.07, -0.115), (0.07, 0.115), (-0.07, 0.115)], 0.05, 4)
    m = len(kesit)
    for i in range(n + 1):
        a = math.pi + math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        for p, q in kesit:
            kose.append(((rx + p) * c, (ry + p) * s, q))
    for i in range(n):
        for j in range(m):
            yuz.append((i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j))
    ag("bant", kose, yuz, altin, (0, 0, bz))
    for q in (-1, 1):
        t.boru(f"bant_k{q}", [((rx + 0.06) * math.cos(math.pi + math.pi * i / 16), (ry + 0.06) * math.sin(math.pi + math.pi * i / 16), bz + q * 0.105) for i in range(17)], 0.045, altin, 6)
    # Menteşe takozları: alttan pabuçlu, üstü yuvarlak başlı.
    for s in (-1, 1):
        t.kutu(f"tp{s}", (0.44, 0.50, 0.16), (s * 1.30, 0.0, z + 0.07), pir, pah=0.06)
        t.kutu(f"tk{s}", (0.32, 0.38, 0.50), (s * 1.30, 0.0, z + 0.32), cel, pah=0.10)
        t.silindir(f"tm{s}", 0.13, 0.12, (s * 1.30, -0.22, z + 0.36), pir, don=(R(90), 0, 0), pah=0.03)
        t.kure(f"tt{s}", 0.13, (s * 1.30, 0, z + 0.62), altin, dilim=24)
    # Kilit: tahtadaki kırmızı kalpli kilidin kedi kulaklısı.
    ky, kz = -ry - 0.14, z + 0.40
    for s in (-1, 1):
        kulak(f"kil_k{s}", s * 0.18, ky, kz + 0.20, 0.23, 0.17, s, altin, PEMBE(), 0.20, egim=0.12)
    levha("kilit", dortgen(0.66, 0.52, 0.17), 0.30, (0, ky, kz), altin, pah=0.09)
    levha("kilit_y", dortgen(0.44, 0.33, 0.13), 0.07, (0, ky - 0.155, kz), KIRMIZI(), pah=0.03)
    levha("delik", daire(0.062, 0, 0.045, 24), 0.05, (0, ky - 0.20, kz), SIYAH(), pah=0.01)
    levha("delik2", [(-0.030, 0.03), (-0.055, -0.115), (0.055, -0.115), (0.030, 0.03)], 0.05, (0, ky - 0.20, kz), SIYAH(), pah=0.008)
    ortam(0.62, alt=(0.72, 0.38, 0.17), yan=(0.90, 0.56, 0.48))
    t.alan_isik("ana", (-6, -11, 12), (0, 0, z), (1.0, 0.86, 0.68), 950, 4)
    t.alan_isik("dolgu", (9, -9, 5), (0, 0, z), (0.86, 0.56, 0.80), 360, 6)
    bak(GOZ)
    return hepsi()


# ---------------------------------------------------------------- küçük parçalar
def parca_isigi(z=6.0, ana=900):
    ortam(0.62, alt=(0.80, 0.44, 0.16), yan=(0.98, 0.60, 0.34))
    t.alan_isik("ana", (-6, -11, z + 8), (0, 0, z), (1.0, 0.88, 0.70), ana, 5)
    t.alan_isik("dolgu", (9, -9, z - 2), (0, 0, z), (1.0, 0.58, 0.42), 340, 6)
    bak(duz=True)


def kur_tahta():
    """Kırık kasa tahtası: solda altın köşebent, sağ ucu kırık. 150 x 40."""
    z = 6.0
    dis = [(-0.72, -0.17), (0.0, -0.185), (0.47, -0.195), (0.62, -0.145), (0.53, -0.085), (0.75, -0.035), (0.59, 0.015), (0.70, 0.075), (0.50, 0.105), (0.60, 0.165), (0.42, 0.195), (-0.10, 0.185), (-0.72, 0.18)]
    yontu("tahta", dis, 0.20, (0, 0, z), KASA_ACIK(), voksel=0.009, tur=7)
    # Kırığın iç rengi: taze, açık odun.
    taze = malz("d_taze", (0.92, 0.53, 0.20), (0.76, 0.37, 0.11), damar=True, kabart=0.2)
    yontu("taze", [(0.40, -0.145), (0.54, -0.130), (0.49, -0.080), (0.68, -0.036), (0.54, 0.018), (0.63, 0.073), (0.46, 0.100), (0.54, 0.155), (0.38, 0.150), (0.44, 0.105), (0.28, 0.075), (0.43, 0.035), (0.34, -0.01), (0.45, -0.045), (0.30, -0.10)], 0.06, (0, -0.085, z), taze, voksel=0.008, tur=4)
    # Damar olukları: koyu çizgiler.
    koyu = malz("d_kasa_oluk", (0.27, 0.090, 0.022), (0.19, 0.055, 0.014), kabart=0.0)
    for i, p in enumerate(([(-0.36, 0.085), (-0.10, 0.065), (0.12, 0.09), (0.34, 0.075)], [(-0.36, -0.015), (-0.14, -0.04), (0.10, -0.02)], [(-0.20, -0.115), (0.10, -0.125), (0.36, -0.105)])):
        t.boru(f"oluk{i}", [(x, -0.100, z + q) for x, q in p], 0.017, koyu, 8, yaricaplar=[0.4] + [1.0] * (len(p) - 2) + [0.4])
    t.kure("budak", 0.045, (0.24, -0.098, z + 0.0), koyu, olcek=(1.4, 0.25, 0.8), dilim=16)
    # Altın köşebent
    b = yuvarlat([(-0.78, -0.215), (-0.47, -0.215), (-0.39, 0.0), (-0.47, 0.215), (-0.78, 0.215)], [0.07, 0.06, 0.07, 0.06, 0.07])
    levha("kose", b, 0.30, (0, 0, z), ALTIN(), pah=0.055)
    for u in (-1, 1):
        percin(f"kp{u}", -0.625, -0.155, z + u * 0.10, 0.050, ALTIN(), 0.7)
    parca_isigi(z)
    return hepsi()


def kur_kiymik():
    """Küçük tahta parçası: yamuk, iki ucu kırık."""
    z = 6.0
    dis = [(-0.25, -0.05), (-0.13, -0.12), (0.10, -0.115), (0.25, -0.045), (0.16, 0.005), (0.23, 0.065), (0.06, 0.12), (-0.12, 0.11), (-0.16, 0.055), (-0.25, 0.045)]
    yontu("kiymik", dis, 0.15, (0, 0, z), KASA_ACIK(), voksel=0.006, tur=8)
    taze = malz("d_taze", (0.92, 0.53, 0.20), (0.76, 0.37, 0.11), damar=True, kabart=0.2)
    yontu("taze", [(0.08, -0.082), (0.21, -0.043), (0.12, 0.005), (0.19, 0.062), (0.05, 0.092), (0.10, 0.045), (0.02, 0.02), (0.09, -0.015), (0.03, -0.055)], 0.05, (0, -0.06, z), taze, voksel=0.005, tur=4)
    koyu = malz("d_kasa_oluk", (0.27, 0.090, 0.022), (0.19, 0.055, 0.014), kabart=0.0)
    for i, q in enumerate((0.045, -0.045)):
        t.boru(f"ol{i}", [(-0.14, -0.075, z + q), (-0.05, -0.075, z + q - 0.012), (0.06, -0.075, z + q + 0.006)], 0.013, koyu, 8, yaricaplar=[0.4, 1, 0.4])
    parca_isigi(z)
    return hepsi()


def kur_sikke():
    m = sikke_agi("sikke", 0.45, kedi_yuksekligi, 0.20, 150, 260, 52)
    sikke_koy("sikke", m, (0, 0, 6.0))
    parca_isigi(6.0)
    return hepsi()


def kur_sikke_yan():
    """Dönerken yandan görünen hâli: eni ≈ 45."""
    m = sikke_agi("sikke", 0.45, kedi_yuksekligi, 0.20, 150, 260, 52)
    a = R(-66)
    sikke_koy("sikke", m, (0, 0, 6.0), (math.sin(a), -math.cos(a), 0))
    parca_isigi(6.0)
    return hepsi()


def kur_kral_sikke():
    m = sikke_agi("kral_sikke", 2.0, lambda x, z: kedi_yuksekligi(x, z, True), 0.16, 420, 900, 90)
    sikke_koy("kral_sikke", m, (0, 0, 3.4))
    parca_isigi(3.4, 1000)
    return hepsi()


# ---------------------------------------------------------------- ön plan
def kur_on():
    m = sikke_agi("yigin_sikke", 0.45, pati_yuksekligi, 0.24, 40, 72, 30, 0.24)
    zem = 0.0
    y = -1.5

    def nx(cx):
        return X(cx, y)
    # Köşe tepeleri
    yigin("os1", m, 0.45, nx(-6.75), y + 0.3, 2.0, 1.5, 1.65, 74, zem - 0.15, 31)
    yigin("os2", m, 0.45, nx(6.95), y + 0.3, 1.9, 1.5, 1.28, 66, zem - 0.15, 33)
    cuval("ocv", nx(-6.45), y + 0.9, zem + 1.05, 0.72, 3)
    deste("od1", m, 0.45, nx(-4.72), y - 0.2, 4, zem + 0.05, 3)
    deste("od2", m, 0.45, nx(5.25), y - 0.4, 3, zem + 0.02, 8)
    # Sağda boru ve vana
    b = BAKIR()
    x = nx(6.2)
    t.boru("oboru", [(nx(8), y + 0.9, 2.35), (nx(6.9), y + 0.9, 2.35), (nx(6.25), y + 0.9, 2.20), (nx(6.05), y + 0.9, 1.5), (nx(6.05), y + 0.9, -0.5)], 0.30, b, 12)
    flans("of1", (nx(6.85), y + 0.9, 2.35), 0.30, PIRINC())
    flans("of2", (nx(6.05), y + 0.9, 1.42), 0.30, PIRINC(), yatay=False)
    t.silindir("ovg", 0.36, 0.5, (nx(6.05), y + 0.85, 0.98), PIRINC(), pah=0.08)
    vana("ov", nx(5.62), y - 0.05, 1.62, 0.50, KIRMIZI())
    ortam(0.45)
    t.alan_isik("ana", (-7, -13, 13), (0, 0, 1.0), (1.0, 0.84, 0.64), 1150, 6)
    t.alan_isik("dolgu", (11, -9, 5), (2, 0, 1), (0.60, 0.50, 1.0), 420, 7)
    bak(GOZ)
    return hepsi()


# ---------------------------------------------------------------- katmanlar
KATMANLAR = {
    "arka": (kur_arka, {"olcek": 1.2, "ornek": 80}),
    "cark_1": (lambda: kur_cark("cark_1"), {"olcek": 1.5}),
    "cark_2": (lambda: kur_cark("cark_2"), {"olcek": 1.5}),
    "cark_3": (lambda: kur_cark("cark_3"), {"olcek": 1.5}),
    "pres": (kur_pres, {"olcek": 1.5}),
    "pres_mil": (kur_pres_mil, {"olcek": 1.2}),
    "kalip": (kur_kalip, {"olcek": 1.5}),
    "kelepce": (kur_kelepce, {"olcek": 1.5}),
    "tahta": (kur_tahta, {"olcek": 1.5}),
    "kiymik": (kur_kiymik, {"olcek": 1.5}),
    "sikke": (kur_sikke, {"olcek": 1.5}),
    "sikke_yan": (kur_sikke_yan, {"olcek": 1.5}),
    "kral_sikke": (kur_kral_sikke, {"olcek": 1.5}),
    "on": (kur_on, {"olcek": 1.2}),
}


def cerceveli_ciz(yol, gorunen=None, gizli=(), kirp=None):
    """takim.ciz ile aynı işi yapar ama yalnız nesnelerin kapladığı yeri çizer; resim yine tam karedir.

    Küçük parçalarda (sikke, tahta) çizim süresini onda bire indirir.
    """
    from bpy_extras.object_utils import world_to_camera_view
    s = bpy.context.scene
    adlar = None if gorunen is None else set(o.name for o in gorunen)
    yok = set(o.name for o in gizli)
    for o in hepsi():
        o.hide_render = o.name in yok
        o.visible_camera = adlar is None or o.name in adlar
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    n = [world_to_camera_view(s, s.camera, o.matrix_world @ Vector(k)) for o in hepsi() if o.visible_camera and not o.hide_render
         for k in o.evaluated_get(dg).bound_box]
    pay = 0.012
    r = s.render
    r.use_border, r.use_crop_to_border = True, False
    r.border_min_x, r.border_max_x = max(0.0, min(p.x for p in n) - pay), min(1.0, max(p.x for p in n) + pay)
    r.border_min_y, r.border_max_y = max(0.0, min(p.y for p in n) - pay), min(1.0, max(p.y for p in n) + pay)
    r.filepath = yol
    bpy.ops.render.render(write_still=True)


def main():
    t.ciz = cerceveli_ciz
    ham, kisa, secili = t.secenekler()
    for ad, (kur, ek) in KATMANLAR.items():
        if secili and ad not in secili:
            continue
        t.temizle()
        GOLGE.clear()
        nesneler = kur()
        t.katman(ham, ad, nesneler, olcek=ek.get("olcek", 1.0), ornek=ek.get("ornek", 80), kisa=kisa, secili=secili)


if __name__ == "__main__":
    main()
