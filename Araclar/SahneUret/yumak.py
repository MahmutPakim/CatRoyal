"""2. sahne: yumak kazası. Kral kırmızı yünle mermer sütuna dolanmış, soldan kurmalı kraliyet süpürgesi geliyor.

Ölçü kolaylığı: dn(x, y, d) tuval birimindeki bir noktayı (x sahne ortasına, y sahne altına göre) kameradan d derinliğindeki
düzleme taşır; yani nesne ekranda tam o noktada görünür. Süpürge kendi grubunda, 1 birim = 100 tuval birimi ölçüsünde kurulur.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Matrix, Vector

import takim as t

GOZ = 10.4                       # kamera yüksekliği
KRAL_X, SUTUN_X, SUTUN_D = 190, 190, 6.7
SUTUN_R = 1.49                   # ekranda ±122
DUVAR_D = 9.4


# ---------------------------------------------------------------- ölçü
def oran(d): return (t.UZAKLIK + d) / t.UZAKLIK


def dn(x, y, d):
    return Vector((x / 100 * oran(d), d, GOZ + (y / 100 - GOZ) * oran(d)))


def doseme_d(y):
    """Döşemenin ekranda y yüksekliğinde göründüğü derinlik."""
    return t.UZAKLIK / (1 - y / 100 / GOZ) - t.UZAKLIK


def yumusak(a, b, x):
    x = min(1.0, max(0.0, (x - a) / (b - a)))
    return x * x * (3 - 2 * x)


def ara(tablo, x):
    """Noktalar arasında yumuşak (Catmull-Rom) değer; tablo: [(x, değer), ...]."""
    if x <= tablo[0][0]:
        return tablo[0][1]
    if x >= tablo[-1][0]:
        return tablo[-1][1]
    for i in range(len(tablo) - 1):
        if tablo[i][0] <= x <= tablo[i + 1][0]:
            break
    x1, p1 = tablo[i]
    x2, p2 = tablo[i + 1]
    x0, p0 = tablo[i - 1] if i else (2 * x1 - x2, p1)
    x3, p3 = tablo[i + 2] if i + 2 < len(tablo) else (2 * x2 - x1, p2)
    u, h = (x - x1) / (x2 - x1), x2 - x1
    m1, m2 = (p2 - p0) / (x2 - x0) * h, (p3 - p1) / (x3 - x1) * h
    return (2 * u**3 - 3 * u**2 + 1) * p1 + (u**3 - 2 * u**2 + u) * m1 + (-2 * u**3 + 3 * u**2) * p2 + (u**3 - u**2) * m2


# ---------------------------------------------------------------- malzeme
def kontur(m, derin, kenar=0.75, ao=0.7, bas=0.55, uzak=0.45):
    """Boya resmi gibi: girintiler ve bakışa dik kenarlar siyaha değil kendi koyu rengine döner."""
    n, l = m.node_tree.nodes, m.node_tree.links
    b = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    kaynak = b.inputs["Base Color"].links[0].from_socket if b.inputs["Base Color"].links else None
    lw = n.new("ShaderNodeLayerWeight")
    lw.inputs[0].default_value = 0.35
    r = n.new("ShaderNodeMapRange")
    r.interpolation_type = "SMOOTHSTEP"
    r.inputs["From Min"].default_value, r.inputs["From Max"].default_value = bas, 1.0
    r.inputs["To Max"].default_value = kenar
    l.new(lw.outputs["Facing"], r.inputs["Value"])
    a = n.new("ShaderNodeAmbientOcclusion")
    a.inputs["Distance"].default_value = uzak
    a.samples = 8
    ar = n.new("ShaderNodeMapRange")
    ar.inputs["From Min"].default_value, ar.inputs["From Max"].default_value = 0.15, 0.85
    ar.inputs["To Min"].default_value, ar.inputs["To Max"].default_value = ao, 0.0
    l.new(a.outputs["AO"], ar.inputs["Value"])
    enb = n.new("ShaderNodeMath")
    enb.operation = "MAXIMUM"
    l.new(r.outputs[0], enb.inputs[0])
    l.new(ar.outputs[0], enb.inputs[1])
    k = n.new("ShaderNodeMix")
    k.data_type = "RGBA"
    l.new(enb.outputs[0], k.inputs[0])
    if kaynak:
        l.new(kaynak, k.inputs[6])
    else:
        k.inputs[6].default_value = b.inputs["Base Color"].default_value
    k.inputs[7].default_value = (*derin, 1)
    l.new(k.outputs[2], b.inputs["Base Color"])
    return m


def _yap(ad, acik, koyu, derin, kadife=0.0, kenar_koyu=0.75, ao_koyu=0.7, bas=0.55, uzak=0.45, **ek):
    if bpy.data.materials.get(ad):
        return bpy.data.materials[ad]
    ek.setdefault("ao", 0.15)
    m = kontur(t.malzeme(ad, acik, koyu, **ek), derin, kenar_koyu, ao_koyu, bas, uzak)
    if kadife:
        b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
        b.inputs["Sheen Weight"].default_value = kadife
        b.inputs["Sheen Roughness"].default_value = 0.35
        b.inputs["Sheen Tint"].default_value = (*[min(1, c * 1.5 + 0.12) for c in acik], 1)
    return m


def PIRINC(): return _yap("pirinc", (0.98, 0.50, 0.115), (0.86, 0.37, 0.065), (0.27, 0.060, 0.012), kenar_koyu=0.9, bas=0.5, puruz=0.27, metal=0.75,
                          kabart=0.03, kenar=0.45, kaplama=0.35, desen=1.2, ayrinti=2.0)
def ALTIN(): return _yap("altin2", (1.0, 0.66, 0.16), (0.95, 0.52, 0.08), (0.36, 0.10, 0.014), kenar_koyu=0.85, bas=0.55, puruz=0.24, metal=0.62,
                         kabart=0.02, kenar=0.6, kaplama=0.4, desen=1.2, ayrinti=2.0)
def ALTIN_IP(): return _yap("altin_ip", (1.0, 0.64, 0.18), (0.80, 0.43, 0.075), (0.30, 0.10, 0.015), puruz=0.6, metal=0.15,
                            kabart=0.15, kenar=0.5, kadife=0.3, desen=5.0)
def MINE_MOR(): return _yap("mine_mor", (0.27, 0.055, 0.56), (0.20, 0.035, 0.44), (0.055, 0.008, 0.14), puruz=0.25, kabart=0.02,
                            kenar=0.5, kaplama=0.8, desen=1.0, ayrinti=2.0)
def KADIFE_MOR(): return _yap("kadife_mor", (0.27, 0.06, 0.52), (0.18, 0.03, 0.38), (0.06, 0.008, 0.15), puruz=0.8, kabart=0.10,
                              kenar=0.35, kadife=0.55, desen=1.6, bas=0.7)
def KADIFE_KOYU(): return _yap("kadife_koyu", (0.17, 0.035, 0.36), (0.11, 0.018, 0.25), (0.04, 0.006, 0.10), puruz=0.85, kabart=0.08,
                               kenar=0.3, kadife=0.45, desen=1.4, bas=0.7)
def LASTIK(): return _yap("lastik", (0.16, 0.075, 0.20), (0.10, 0.045, 0.14), (0.035, 0.012, 0.055), puruz=0.5, kabart=0.05, kenar=0.7, kaplama=0.2)
def YAKUT(): return _yap("yakut", (0.85, 0.02, 0.05), (0.60, 0.008, 0.03), (0.20, 0.0, 0.015), puruz=0.12, kabart=0.0, kenar=0.3, kaplama=1.0)
def AGIZ(): return _yap("agiz", (0.17, 0.025, 0.085), (0.11, 0.014, 0.06), (0.030, 0.003, 0.018), puruz=0.6, kabart=0.05, kenar=0.2, uzak=1.0, ao_koyu=0.9)
def DIL(): return _yap("dil", (0.95, 0.25, 0.30), (0.82, 0.15, 0.22), (0.42, 0.03, 0.08), puruz=0.45, kabart=0.04, kenar=0.3, kaplama=0.3, kadife=0.3)
def KIL(): return _yap("kil", (0.58, 0.18, 0.040), (0.22, 0.050, 0.014), (0.060, 0.012, 0.008), puruz=0.5, kabart=0.05, kenar=0.7, desen=3.0, uzak=0.15, ao_koyu=0.85)
def TOZ(): return _yap("toz", (0.66, 0.58, 0.76), (0.46, 0.38, 0.58), (0.24, 0.16, 0.36), puruz=0.95, kabart=0.0, kenar=0.2, kadife=0.3, uzak=0.2)
def HASIR(): return _yap("hasir", (0.66, 0.35, 0.12), (0.44, 0.20, 0.055), (0.16, 0.05, 0.012), puruz=0.7, kabart=0.2, kenar=0.5, desen=5.0, uzak=0.2)
def KREM_KUMAS(): return _yap("krem_kumas", (0.86, 0.62, 0.34), (0.70, 0.45, 0.20), (0.30, 0.13, 0.05), puruz=0.85, kabart=0.12, kenar=0.35, kadife=0.3, desen=3.0)
def YAPRAK(): return _yap("yaprak", (0.18, 0.46, 0.11), (0.07, 0.25, 0.055), (0.02, 0.09, 0.03), puruz=0.45, kabart=0.05, kenar=0.6)
def PENCERE_AHSAP(): return _yap("pencere_ahsap", (0.62, 0.33, 0.12), (0.42, 0.19, 0.06), (0.16, 0.055, 0.02), puruz=0.5, kabart=0.1, kenar=0.6)


def mermer(ad, acik, koyu, damar, derin, puruz=0.35, kaplama=0.25, ao=0.55, oylum=0.55):
    """Damarlı parlak mermer: geniş yumuşak ton geçişi + ince, soluk damarlar."""
    m = bpy.data.materials.get(ad)
    if m:
        return m
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cik, b = n.new("ShaderNodeOutputMaterial"), n.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], cik.inputs[0])
    koor, bilgi = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeObjectInfo")
    kay = n.new("ShaderNodeVectorMath")
    kay.operation = "SCALE"
    kay.inputs[0].default_value = (17, 31, 47)
    l.new(bilgi.outputs["Random"], kay.inputs["Scale"])
    top = n.new("ShaderNodeVectorMath")
    l.new(koor.outputs["Object"], top.inputs[0])
    l.new(kay.outputs[0], top.inputs[1])
    g = n.new("ShaderNodeTexNoise")
    g.inputs["Scale"].default_value = oylum
    g.inputs["Detail"].default_value = 4
    l.new(top.outputs[0], g.inputs["Vector"])
    r = n.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].position, r.color_ramp.elements[1].position = 0.30, 0.68
    r.color_ramp.elements[0].color, r.color_ramp.elements[1].color = (*koyu, 1), (*acik, 1)
    l.new(g.outputs[0], r.inputs[0])
    # Damar: gürültünün 0.5 geçişi ince bir çizgidir.
    v = n.new("ShaderNodeTexNoise")
    v.inputs["Scale"].default_value = oylum * 0.9
    v.inputs["Detail"].default_value = 5
    v.inputs["Distortion"].default_value = 1.2
    l.new(top.outputs[0], v.inputs["Vector"])
    vr = n.new("ShaderNodeValToRGB")
    e = vr.color_ramp.elements
    e[0].position, e[1].position = 0.485, 0.515
    e[0].color = e[1].color = (0, 0, 0, 1)
    o = vr.color_ramp.elements.new(0.50)
    o.color = (0.42, 0.42, 0.42, 1)
    l.new(v.outputs[0], vr.inputs[0])
    k = n.new("ShaderNodeMix")
    k.data_type = "RGBA"
    l.new(vr.outputs[0], k.inputs[0])
    l.new(r.outputs[0], k.inputs[6])
    k.inputs[7].default_value = (*damar, 1)
    hsv, fark = n.new("ShaderNodeHueSaturation"), n.new("ShaderNodeMapRange")
    fark.inputs["To Min"].default_value, fark.inputs["To Max"].default_value = 0.88, 1.08
    l.new(bilgi.outputs["Random"], fark.inputs["Value"])
    l.new(fark.outputs[0], hsv.inputs["Value"])
    l.new(k.outputs[2], hsv.inputs["Color"])
    # Pah parlaması
    geo, kr = n.new("ShaderNodeNewGeometry"), n.new("ShaderNodeMapRange")
    kr.inputs["From Min"].default_value, kr.inputs["From Max"].default_value, kr.inputs["To Max"].default_value = 0.51, 0.60, 0.4
    l.new(geo.outputs["Pointiness"], kr.inputs["Value"])
    ek = n.new("ShaderNodeMix")
    ek.data_type = "RGBA"
    ek.blend_type = "SCREEN"
    l.new(kr.outputs[0], ek.inputs[0])
    l.new(hsv.outputs[0], ek.inputs[6])
    ek.inputs[7].default_value = (*acik, 1)
    l.new(ek.outputs[2], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = puruz
    b.inputs["Coat Weight"].default_value = kaplama
    b.inputs["Coat Roughness"].default_value = 0.1
    return kontur(m, derin, 0.35, ao, 0.75, 0.8)


def MERMER(): return mermer("mermer", (0.86, 0.70, 0.53), (0.74, 0.57, 0.44), (0.62, 0.44, 0.36), (0.30, 0.17, 0.18))
def MERMER_SUTUN(): return mermer("mermer_sutun", (0.66, 0.53, 0.50), (0.53, 0.41, 0.42), (0.42, 0.30, 0.34), (0.20, 0.11, 0.19), oylum=0.32)
def MERMER_DOSEME(): return mermer("mermer_doseme", (0.88, 0.70, 0.52), (0.74, 0.56, 0.42), (0.58, 0.40, 0.31), (0.28, 0.15, 0.15), puruz=0.22, kaplama=0.5)
def MERMER_MOR(): return mermer("mermer_mor", (0.25, 0.14, 0.31), (0.16, 0.085, 0.22), (0.40, 0.27, 0.42), (0.06, 0.025, 0.10), puruz=0.3, kaplama=0.4)


def YUN(ad="yun", acik=(0.88, 0.175, 0.165), orta=(0.72, 0.085, 0.088), derin=(0.25, 0.010, 0.020), parlak=(1.0, 0.42, 0.38)):
    """Bükümlü yün. 'oyuk' (büküm derzi) ve 'iz' (lif yönü) iplik() tarafından ağa yazılır."""
    m = bpy.data.materials.get(ad)
    if m:
        return m
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cik, b = n.new("ShaderNodeOutputMaterial"), n.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], cik.inputs[0])
    iz, oy = n.new("ShaderNodeAttribute"), n.new("ShaderNodeAttribute")
    iz.attribute_name, oy.attribute_name = "iz", "oyuk"
    g = n.new("ShaderNodeTexNoise")
    g.inputs["Scale"].default_value = 1.0
    g.inputs["Detail"].default_value = 3
    l.new(iz.outputs["Vector"], g.inputs["Vector"])
    r = n.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].position, r.color_ramp.elements[1].position = 0.35, 0.65
    r.color_ramp.elements[0].color, r.color_ramp.elements[1].color = (*orta, 1), (*acik, 1)
    l.new(g.outputs[0], r.inputs[0])
    us = n.new("ShaderNodeMath")
    us.operation = "MULTIPLY"
    us.inputs[1].default_value = 0.80
    us.use_clamp = True
    l.new(oy.outputs["Fac"], us.inputs[0])
    k = n.new("ShaderNodeMix")
    k.data_type = "RGBA"
    l.new(us.outputs[0], k.inputs[0])
    # Bakışa dönük sırt açık, yanlar doygun: boyanmış yün gibi.
    lw, sr, ac = n.new("ShaderNodeLayerWeight"), n.new("ShaderNodeMapRange"), n.new("ShaderNodeMix")
    lw.inputs[0].default_value = 0.5
    sr.inputs["From Min"].default_value, sr.inputs["From Max"].default_value = 0.0, 0.45
    sr.inputs["To Min"].default_value, sr.inputs["To Max"].default_value = 0.50, 0.0
    ac.data_type = "RGBA"
    l.new(lw.outputs["Facing"], sr.inputs["Value"])
    l.new(sr.outputs[0], ac.inputs[0])
    l.new(r.outputs[0], ac.inputs[6])
    ac.inputs[7].default_value = (*parlak, 1)
    l.new(ac.outputs[2], k.inputs[6])
    k.inputs[7].default_value = (*derin, 1)
    l.new(k.outputs[2], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.62
    b.inputs["Sheen Weight"].default_value = 0.22
    b.inputs["Sheen Roughness"].default_value = 0.4
    b.inputs["Sheen Tint"].default_value = (*parlak, 1)
    kab = n.new("ShaderNodeBump")
    kab.inputs["Strength"].default_value = 0.35
    kab.inputs["Distance"].default_value = 0.04
    l.new(g.outputs[0], kab.inputs["Height"])
    l.new(kab.outputs[0], b.inputs["Normal"])
    return kontur(m, derin, 0.85, 0.75, 0.62, 0.18)


def cam_malzemesi(ad, renk, parlak=0.0):
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*renk, 1)
    b.inputs["Roughness"].default_value = 0.08
    b.inputs["Coat Weight"].default_value = 1.0
    b.inputs["Coat Roughness"].default_value = 0.03
    if parlak:
        b.inputs["Emission Color"].default_value = (*renk, 1)
        b.inputs["Emission Strength"].default_value = parlak
    return m


# ---------------------------------------------------------------- ağ yardımcıları
def ag(ad, noktalar, yuzler, mat, yer=(0, 0, 0), don=(0, 0, 0)):
    m = bpy.data.meshes.new(ad)
    m.from_pydata([tuple(p) for p in noktalar], [], yuzler)
    m.update()
    return t.duzgun(t._nesne(ad, m, mat, yer, don))


def izgara(ad, satirlar, mat, kapali=False, kapak=False, ters=False, **ek):
    """Nokta satırlarından yüzey. kapali: her satır halka; kapak: ilk ve son halka doldurulur."""
    nu, nv = len(satirlar), len(satirlar[0])
    p = [q for s in satirlar for q in s]
    y = []
    for i in range(nu - 1):
        for j in range(nv if kapali else nv - 1):
            k = (j + 1) % nv
            f = (i * nv + j, i * nv + k, (i + 1) * nv + k, (i + 1) * nv + j)
            y.append(f[::-1] if ters else f)
    if kapak:
        y.append(tuple(range(nv))[::-1] if not ters else tuple(range(nv)))
        y.append(tuple((nu - 1) * nv + j for j in range(nv)) if not ters else tuple((nu - 1) * nv + j for j in range(nv))[::-1])
    o = ag(ad, p, y, mat, **ek)
    # Yönler ne olursa olsun yüzler dışa baksın.
    import bmesh
    b = bmesh.new()
    b.from_mesh(o.data)
    if kapak:
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
    b.to_mesh(o.data)
    b.free()
    return o


def kalinlastir(o, kalin, yon=0.0):
    s = o.modifiers.new("kalin", "SOLIDIFY")
    s.thickness = kalin
    s.offset = yon
    return o


def torna(ad, kesit, mat, eksen="Z", dilim=64, ince=6, **ek):
    """Kesiti ekseni çevresinde döndürür. kesit: [(eksen boyu, yarıçap)], aralar yumuşatılır."""
    kes = []
    for i in range(len(kesit) - 1):
        n = ince if abs(kesit[i][0] - kesit[i + 1][0]) > 1e-6 else 1
        for j in range(n):
            u = j / n
            a = kesit[i][0] + (kesit[i + 1][0] - kesit[i][0]) * u
            r = ara(kesit, a) if n > 1 else kesit[i][1]
            kes.append((a, max(0.0005, r)))
    kes.append((kesit[-1][0], max(0.0005, kesit[-1][1])))
    s = []
    for a, r in kes:
        h = []
        for k in range(dilim):
            f = 2 * math.pi * k / dilim
            x, y = r * math.cos(f), r * math.sin(f)
            h.append({"Z": (x, y, a), "X": (a, x, y), "Y": (x, a, y)}[eksen])
        s.append(h)
    return izgara(ad, s, mat, kapali=True, kapak=True, **ek)


def ust_elips(a, b, n=64, us=2.0):
    """Köşeli-yuvarlak halka (us = 2 elips, büyüdükçe köşelenir)."""
    c = []
    for i in range(n):
        f = 2 * math.pi * i / n
        x, y = math.cos(f), math.sin(f)
        c.append((a * math.copysign(abs(x) ** (2 / us), x), b * math.copysign(abs(y) ** (2 / us), y)))
    return c


def cerceveler(p, kapali=False):
    """Eğri boyunca burulmayan çerçeveler."""
    n = len(p)
    te = []
    for i in range(n):
        a = p[(i - 1) % n] if kapali or i else p[0]
        b = p[(i + 1) % n] if kapali or i < n - 1 else p[-1]
        te.append((b - a).normalized())
    ref = Vector((0, -1, 0)) if abs(te[0].y) < 0.9 else Vector((0, 0, 1))
    u = (ref - te[0] * ref.dot(te[0])).normalized()
    c = []
    for i in range(n):
        if i:
            u = (u - te[i] * u.dot(te[i])).normalized()
        c.append((te[i], u, te[i].cross(u)))
    return c


def iplik(ad, p, r, mat, kapali=False, lob=3, m=24, adim=5.2, derin=0.19, evre=0.0, uc=True, yaricap=None, cizgi=1.0, merkez=None):
    """Bükümlü ip: üç katlı, kat derzleri helis çizer. p: sık örneklenmiş Vector listesi."""
    c = cerceveler(p, kapali)
    n = len(p)
    boy = [0.0]
    for i in range(1, n):
        boy.append(boy[-1] + (p[i] - p[i - 1]).length)
    tur = 2 * math.pi / (adim * r)
    if kapali:   # halka kapanınca büküm de tutsun
        tamboy = boy[-1] + (p[0] - p[-1]).length
        # çerçevenin turdaki kayması
        te, u, w = c[-1]
        u0 = (u - c[0][0] * u.dot(c[0][0])).normalized()
        kayma = math.atan2(u0.dot(c[0][2]), u0.dot(c[0][1]))
        adet = max(1, round((tamboy * tur + kayma) / (2 * math.pi / lob)))
        tur = (adet * 2 * math.pi / lob - kayma) / tamboy
    s, oyuk, iz = [], [], []
    for i in range(n):
        te, u, w = c[i]
        rr = r * (yaricap(i / (n - 1)) if yaricap else 1.0)
        if uc and not kapali:
            bas = min(boy[i], boy[-1] - boy[i]) / r
            rr *= math.sqrt(max(0.02, 1 - max(0.0, 1 - bas) ** 2))
        h = []
        for k in range(m):
            v = k / m
            d = abs(math.cos(lob * math.pi * v))
            ro = rr * (1 - derin * (1 - d ** 0.75))
            f = 2 * math.pi * v + tur * boy[i] + evre
            yon = u * math.cos(f) + w * math.sin(f)
            h.append(p[i] + yon * ro)
            o_ = cizgi * max(0.0, 1 - d * 2.6) ** 1.1
            if merkez is not None:   # yumakta yan yana iplerin arası koyu çizgi olur
                o_ = max(o_, 1.35 * (1 - yumusak(0.25, 0.86, yon.dot((p[i] - merkez).normalized()))))
            oyuk.append(o_)
            iz += [boy[i] / r * 0.35 + evre * 7, math.cos(2 * math.pi * v) * 3.2, math.sin(2 * math.pi * v) * 3.2]
        s.append(h)
    nv = m
    yuz = []
    for i in range(n if kapali else n - 1):
        j2 = (i + 1) % n
        kay = 0
        if kapali and i == n - 1:   # son halka başa bağlanırken katları eşle
            en, kay = None, 0
            for q in range(nv):
                uz = (s[i][0] - s[0][q]).length
                if en is None or uz < en:
                    en, kay = uz, q
        for k in range(nv):
            a, b_ = k, (k + 1) % nv
            yuz.append((i * nv + a, i * nv + b_, j2 * nv + (b_ + kay) % nv, j2 * nv + (a + kay) % nv))
    if not kapali:
        yuz.append(tuple(range(nv))[::-1])
        yuz.append(tuple((n - 1) * nv + k for k in range(nv)))
    o = ag(ad, [q for h in s for q in h], yuz, mat)
    a1 = o.data.attributes.new("oyuk", "FLOAT", "POINT")
    a1.data.foreach_set("value", oyuk)
    a2 = o.data.attributes.new("iz", "FLOAT_VECTOR", "POINT")
    a2.data.foreach_set("vector", iz)
    return o


def tup(ad, p, r, mat, kapali=False, m=16, yaricap=None):
    """Sık noktalı düz tüp (fitil, halka, kenar)."""
    c = cerceveler(p, kapali)
    n, s = len(p), []
    for i in range(n):
        te, u, w = c[i]
        rr = r * (yaricap(i / (n - 1)) if yaricap else 1.0)
        s.append([p[i] + (u * math.cos(2 * math.pi * k / m) + w * math.sin(2 * math.pi * k / m)) * rr for k in range(m)])
    if kapali:
        kay = min(range(m), key=lambda q: (s[-1][0] - s[0][q]).length)
        s.append([s[0][(k + kay) % m] for k in range(m)])
    return izgara(ad, s, mat, kapali=True, kapak=not kapali)


def egri(noktalar, n=60, kapali=False):
    """Seyrek noktalardan yumuşak, sık örneklenmiş eğri."""
    q = [Vector(p) for p in noktalar]
    k = len(q)
    c = []
    parca = k if kapali else k - 1
    adet = max(2, n // parca)
    for i in range(parca):
        p1, p2 = q[i], q[(i + 1) % k]
        p0 = q[(i - 1) % k] if kapali or i else p1 * 2 - p2
        p3 = q[(i + 2) % k] if kapali or i + 2 < k else p2 * 2 - p1
        for j in range(adet):
            u = j / adet
            c.append(0.5 * (2 * p1 + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (3 * p1 - p0 - 3 * p2 + p3) * u**3))
    if not kapali:
        c.append(q[-1])
    return c


def grup(ad, yer=(0, 0, 0), olcek=1.0, don=(0, 0, 0), ust=None):
    e = bpy.data.objects.new(ad, None)
    bpy.context.scene.collection.objects.link(e)
    e.location, e.scale, e.rotation_euler = yer, (olcek,) * 3, don
    if ust:
        e.parent = ust
    return e


def bagla(nesneler, g):
    for o in nesneler:
        if o.parent is None:
            o.parent = g
    return nesneler


def onden(nesneler, g, dunya):
    """Dönecek parçalar: kamera yukarıdan baksa da tam önden görünsün (derinlik bakış ışını boyunca kaydırılır)."""
    kx, kz = dunya.x / (t.UZAKLIK + dunya.y), (dunya.z - GOZ) / (t.UZAKLIK + dunya.y)
    m = Matrix(((1, kx, 0, 0), (0, 1, 0, 0), (0, kz, 1, 0), (0, 0, 0, 1)))
    for o in nesneler:
        o.parent = g
        o.matrix_parent_inverse = m
    return nesneler


def kabarik(ad, yuzey, rx, rz, mx, mz, mat, h=0.03, don=0.0, halka=6, n=28):
    """Bir yüzeye işlenmiş kabarık elips. yuzey(x, z, yukseklik) -> nokta."""
    s = []
    for i in range(halka, 0, -1):
        k = i / halka
        s.append([yuzey(mx + x * k, mz + z * k, h * math.sqrt(max(0, 1 - k * k)) - (0.01 if i == halka else 0)) for x, z in
                  [(a * math.cos(don) - b * math.sin(don), a * math.sin(don) + b * math.cos(don)) for a, b in ust_elips(rx, rz, n)]])
    s.append([yuzey(mx, mz, h)] * n)
    return izgara(ad, s, mat, kapali=True)


PATI = [(0.30, 0.24, 0, -0.16, 0), (0.115, 0.155, -0.34, 0.10, 0.35), (0.12, 0.17, -0.125, 0.30, 0.1),
        (0.12, 0.17, 0.125, 0.30, -0.1), (0.115, 0.155, 0.34, 0.10, -0.35)]


def pati_isle(ad, yuzey, boy, mx, mz, mat, h=0.03, zc=1.0, n=28):
    return [kabarik(f"{ad}{i}", yuzey, a * boy, b * boy * zc, mx + x * boy, mz + z * boy * zc, mat, h, d if zc == 1 else 0, n=n)
            for i, (a, b, x, z, d) in enumerate(PATI)]


def puskul(ad, yer, boy, mat, don=(0, 0, 0)):
    """Altın püskül: boncuk, boğum ve yivli etek."""
    s = []
    for i in range(15):
        u = i / 14
        r = ara([(0, 0.10), (0.12, 0.15), (0.5, 0.20), (0.9, 0.23), (1, 0.21)], u)
        h = []
        for k in range(72):
            f = 2 * math.pi * k / 72
            q = r * (1 - 0.13 * (0.5 + 0.5 * math.cos(12 * f + 0.6 * math.sin(3 * f))))
            h.append((q * math.cos(f) * boy, q * math.sin(f) * boy, (-0.32 - 0.62 * u - 0.03 * math.cos(12 * f) * u) * boy))
        s.append(h)
    g = grup(ad + "_g", yer, 1, don)
    return bagla([izgara(ad + "_etek", s, mat, kapali=True, kapak=True),
                  t.kure(ad + "_bas", 0.17 * boy, (0, 0, -0.15 * boy), mat, (1, 1, 0.95), dilim=28),
                  t.halka(ad + "_bogum", 0.115 * boy, 0.04 * boy, (0, 0, -0.31 * boy), ALTIN())], g)


def halat(ad, p, r, mat=None, kapali=False):
    """Burgulu altın kordon."""
    return iplik(ad, p, r, mat or YUN("altin_halat", (0.95, 0.58, 0.15), (0.78, 0.40, 0.07), (0.27, 0.085, 0.01), (1.0, 0.85, 0.5)),
                 kapali, m=18, adim=5.0, derin=0.28)


# ---------------------------------------------------------------- kumaş
def perde(ad, ic, dis, z_ust, z_alt, y, kat, mat, bag=None, genlik=0.20, evre=0.0, pati_boy=0.0, puskul_boy=0.0, sacak=True):
    """Tavandan inen, bağda toplanan perde. ic/dis: z'ye göre iç ve dış kenarın x'i ([(z, x)] artan z)."""
    P = []
    yon = 1 if dis[0][1] > ic[0][1] else -1

    def daralma(z):
        return 1.0 if bag is None else 1 - 0.62 * math.exp(-((z - bag) / 0.62) ** 2)

    def S(u, z, h=0.0):
        a, b = ara(ic, z), ara(dis, z)
        x = a + (b - a) * u
        g = genlik * daralma(z)
        f = 2 * math.pi * kat * u + evre + 0.35 * math.sin(z * 0.7 + u * 5)
        yy = y - g * (math.sin(f) + 0.28 * math.sin(2 * f + 0.8 + z * 0.35)) - h
        if bag is not None:
            yy += 0.25 * math.exp(-((z - bag) / 0.5) ** 2)
        x += 0.055 * math.cos(f) * daralma(z) * yon
        return Vector((x, yy, z))

    nz, nu = 90, int(kat * 18)
    s = [[S(j / nu, z_alt + (z_ust - z_alt) * i / nz) for j in range(nu + 1)] for i in range(nz + 1)]
    P.append(kalinlastir(izgara(ad, s, mat), 0.03))

    # Altın şerit: iç kenar ve etek
    def genislik(z): return abs(ara(dis, z) - ara(ic, z))
    s = [[S(j / 4 * 0.13 / genislik(z), z, 0.035) for j in range(5)] for z in [z_alt + (z_ust - z_alt) * i / nz for i in range(nz + 1)]]
    P.append(kalinlastir(izgara(ad + "_serit", s, ALTIN_IP()), 0.035))
    P.append(tup(ad + "_fitil", [S(0, z_alt + (z_ust - z_alt) * i / nz, 0.02) for i in range(nz + 1)], 0.045, ALTIN_IP(), m=10))
    if sacak:
        s = [[S(j / nu, z_alt + 0.05 + 0.17 * i / 3, 0.035) for j in range(nu + 1)] for i in range(4)]
        P.append(kalinlastir(izgara(ad + "_etek", s, ALTIN_IP()), 0.035))
        P += sacak_diz(ad + "_sacak", [S(j / 400, z_alt + 0.03, 0.03) for j in range(401)], 0.075, 0.30)
    if pati_boy:
        z = z_alt + 0.75
        while z < z_ust - 0.5:
            if bag is None or z - bag > 1.1:
                w = genislik(z)
                P += pati_isle(f"{ad}_p{z:.1f}", lambda x, zz, h, z0=z, w=w: S((0.62 + yon * x) / w, z0 + zz, 0.04 + h), pati_boy, 0, 0, ALTIN_IP(), 0.03, n=16)
            z += 1.05
    if bag is not None:
        a, b = ara(ic, bag), ara(dis, bag)
        cev = [Vector(((a + b) / 2 + math.cos(f) * (abs(b - a) / 2 + 0.10), y + 0.10 + 0.42 * math.sin(f), bag + 0.10 * yon * math.cos(f) + 0.03 * math.sin(3 * f)))
               for f in [2 * math.pi * i / 90 for i in range(90)]]
        P.append(halat(ad + "_halat", cev, 0.075, kapali=True))
        P.append(halat(ad + "_halat2", [v + Vector((0, 0.02, 0.13)) for v in cev], 0.065, kapali=True))
        if puskul_boy:
            x = a + yon * 0.22
            P += puskul(ad + "_pus1", (x, y - 0.50, bag - 0.02), puskul_boy, ALTIN_IP(), (0, 0.10, 0))
            P += puskul(ad + "_pus2", (x + yon * 0.24, y - 0.46, bag - 0.12), puskul_boy * 0.9, ALTIN_IP(), (0, -0.08, 0))
    return P


_sacak_veri = {}


def sacak_diz(ad, yol, aralik, boy):
    """Yol boyunca yan yana ince altın saçak telleri."""
    anahtar = (aralik, boy)
    if anahtar not in _sacak_veri:
        o = torna(ad + "_tel", [(-boy, 0.38 * aralik), (-boy * 0.9, 0.52 * aralik), (-boy * 0.4, 0.50 * aralik), (-0.02, 0.30 * aralik), (0, 0.2 * aralik)],
                  ALTIN_IP(), dilim=10, ince=2)
        _sacak_veri[anahtar] = o.data
        bpy.data.objects.remove(o)
    P, son, no, r = [], None, 0, random.Random(3)
    for p in yol:
        if son is None or (p - son).length >= aralik * 0.95:
            o = t._nesne(f"{ad}{no}", _sacak_veri[anahtar], None, p, (r.uniform(-0.1, 0.1), r.uniform(-0.07, 0.07), 0))
            o.scale.z = r.uniform(0.92, 1.06)
            P.append(o)
            son = p
            no += 1
    return P


def feston(ad, a, b, sarkma, y, mat, kat=5, boy=0.75):
    """İki nokta arasında sarkan kıvrımlı kumaş; alt kenarı altın şeritli ve saçaklı."""
    def S(u, v, h=0.0):
        k = (4 * u * (1 - u)) ** 0.85
        x = a[0] + (b[0] - a[0]) * u
        z0 = a[1] + (b[1] - a[1]) * u
        z = z0 - (sarkma * v * k) - boy * v * (0.35 + 0.65 * k)
        yy = y - 0.42 * math.sin(math.pi * min(1, v * 0.95)) * k - 0.10 * math.sin(v * 2 * math.pi * kat) * (0.3 + 0.7 * k) - h - 0.12 * v
        return Vector((x, yy, z + 0.05 * math.sin(v * 2 * math.pi * kat)))
    nu, nv = 60, 70
    P = [kalinlastir(izgara(ad, [[S(i / nu, j / nv) for i in range(nu + 1)] for j in range(nv + 1)], mat), 0.03)]
    P.append(kalinlastir(izgara(ad + "_serit", [[S(i / nu, 0.93 + 0.07 * j / 3, 0.04) for i in range(nu + 1)] for j in range(4)], ALTIN_IP()), 0.04))
    P += sacak_diz(ad + "_sacak", [S(i / 600, 1.0, 0.02) for i in range(601)], 0.085, 0.32)
    return P


# ---------------------------------------------------------------- yün
def yumak_topu(ad, merkez, R, r, mat, altin=False, nf=520):
    """Yumak: kürenin her noktası, en üstteki kuşağın hangi ipine düştüğüne göre kabartılır ve boyanır (tahtadaki yumak gibi)."""
    w = 2 * r / R      # bir ipin açısal eni
    # (eksen, ilk ip, son ip): önce yazılan üsttedir; sonuncusu bütün küreyi örter
    kus = [((-0.80, -0.20, 0.54), -4, 0), ((0.66, -0.34, 0.64), -10, 0), ((-0.52, -0.22, 0.82), 1, 5),
           ((0.10, -0.25, 0.96), -7, -3), ((0.86, 0.12, 0.50), -99, 99)]
    adimlar = (0.0, 0.26, 0.46, 0.46, 0.66)
    K = []
    for i, (e, a, b) in enumerate(kus):
        e = Vector(e).normalized()
        u = e.cross(Vector((0, 1, 0.01))).normalized()
        K.append((e, u, e.cross(u), a * w, b * w, adimlar[i]))
    nt = nf // 2
    p, oyuk, iz = [], [], []
    merkez = Vector(merkez)
    for i in range(nt + 1):
        te = math.pi * i / nt
        for j in range(nf):
            f = 2 * math.pi * j / nf
            v = Vector((math.sin(te) * math.cos(f), math.cos(te), math.sin(te) * math.sin(f)))   # kutuplar önde ve arkada
            golge = 0.0
            for no, (e, u, u2, a, b, kat) in enumerate(K):
                en = math.asin(max(-1, min(1, v.dot(e))))
                if a <= en <= b:
                    break
                uz = min(abs(en - a), abs(en - b)) / w       # üstteki kuşağın kenarına yakınlık: gölge
                golge = max(golge, 1 - uz / 0.24)
            q = en / w
            t_ = (q - math.floor(q)) * 2 - 1
            boylam = math.atan2(v.dot(u2), v.dot(u)) * math.cos(en) / w
            kt = boylam * 1.25 + 0.50 * t_ + math.floor(q) * 0.37
            kc = abs((kt - math.floor(kt)) * 2 - 1)
            ro = R + r * (1.15 * (math.sqrt(max(0, 1 - t_ * t_)) - 1) - kat - 0.10 * yumusak(0.6, 1.0, kc))
            p.append(merkez + v * ro)
            oyuk.append(min(1.35, max(1.35 * yumusak(0.52, 0.88, abs(t_)), 0.62 * yumusak(0.60, 0.95, kc), 1.2 * golge)))
            iz += [boylam * 0.5 + no * 3, kt * 2.2, math.floor(q) * 1.7]
    yuz = [(i * nf + j, i * nf + (j + 1) % nf, (i + 1) * nf + (j + 1) % nf, (i + 1) * nf + j) for i in range(nt) for j in range(nf)]
    o = ag(ad, p, yuz, mat)
    o.data.attributes.new("oyuk", "FLOAT", "POINT").data.foreach_set("value", oyuk)
    o.data.attributes.new("iz", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", iz)
    P = [o]
    if altin:      # tahtadaki yumağın altın yuvalı yakut boncuğu
        e = K[0][0]
        q = Vector((0.27, -0.92, 0.22))
        q = (q - e * q.dot(e)).normalized()
        h = math.sin(-1.5 * w)
        n_ = q * math.sqrt(1 - h * h) + e * h
        don = n_.to_track_quat("Z", "Y").to_euler()
        P.append(t.halka(ad + "_boncuk", 1.65 * r, 0.52 * r, merkez + n_ * R * 1.01, ALTIN(), don=don))
        P.append(t.kure(ad + "_yakut", 1.35 * r, merkez + n_ * R * 1.01, YAKUT(), (1, 1, 0.75), don=don, dilim=32))
    return P


def ilmek(ad, y, yari, sarkma, egim, r=11.2, on=1.5, bukum=None, dalga=2.0, tohum=0, uc=1.95):
    """Kralın önünden geçip sütunun arkasına kıvrılan ilmek; ölçüler tuval biriminde. bukum: (konum, yarıçap) küçük düğüm halkası."""
    rn = random.Random(tohum)
    e1, e2 = rn.uniform(0, 6), rn.uniform(0, 6)
    n, p = 480, []
    d_kral = 3.9
    for i in range(n + 1):
        f = -uc + 2 * uc * i / n
        x = KRAL_X + (yari - r) * math.copysign(abs(math.sin(f)) ** 0.92, math.sin(f)) * (1 if abs(f) < math.pi / 2 else 0.97)
        k = math.cos(f)
        z = y - sarkma * (k if k > 0 else k * 0.6) + egim * math.sin(f) + dalga * math.sin(2.3 * f + e1) + dalga * 0.6 * math.sin(4.1 * f + e2)
        d = SUTUN_D - (SUTUN_D - d_kral + on) * k if k > 0 else SUTUN_D - 1.7 * k
        if bukum:
            b0, br, bg = bukum
            u = (f - b0) / bg + 0.5
            if 0 < u < 1:
                x += br * 1.05 * math.sin(2 * math.pi * u)
                z -= br * (1 - math.cos(2 * math.pi * u))
                d -= 0.30 * math.sin(2 * math.pi * u) + 0.15 * math.sin(math.pi * u)
        p.append(dn(x, z, d))
    rw = r / 100 * oran(3.4)
    return iplik(ad, p, rw, YUN(), m=30, evre=tohum * 1.3)


def tuy_topu(ad, yer, r, tohum=0, n=260):
    """Toz yumağı: sönük leylak, dağınık tüylü."""
    rn = random.Random(tohum)
    c = bpy.data.curves.new(ad, "CURVE")
    c.dimensions = "3D"
    c.bevel_depth = r * 0.055
    c.bevel_resolution = 1
    c.resolution_u = 4
    for i in range(n):
        z = 1 - 2 * (i + 0.5) / n
        f = i * 2.39996
        a = Vector((math.sqrt(1 - z * z) * math.cos(f), math.sqrt(1 - z * z) * math.sin(f), z))
        yan = a.cross(Vector((rn.uniform(-1, 1), rn.uniform(-1, 1), rn.uniform(-1, 1)))).normalized()
        b = r * rn.uniform(0.9, 1.25)
        s = c.splines.new("BEZIER")
        s.bezier_points.add(2)
        for q, (k, y, kal) in zip(s.bezier_points, [(0.55, 0, 1.6), (0.9, 0.18, 1.1), (1.12, 0.55, 0.15)]):
            q.co = (a * k + yan * y * 0.55) * b
            q.radius = kal
            q.handle_left_type = q.handle_right_type = "AUTO"
    o = t._nesne(ad, c, TOZ(), yer)
    return [o, t.kure(ad + "_ic", r * 0.82, yer, TOZ(), dilim=24)]


# ---------------------------------------------------------------- arka plan
def sutun():
    """Kralın arkasındaki kalın sütun (ilmek katmanlarında delik olarak da kullanılır)."""
    x = SUTUN_X / 100 * oran(SUTUN_D)
    ust = dn(0, 868, SUTUN_D).z
    P = [torna("sutun", [(0.0, SUTUN_R * 1.03), (0.5, SUTUN_R * 1.0), (3.5, SUTUN_R * 1.0), (ust, SUTUN_R * 0.95)], MERMER_SUTUN(), yer=(x, SUTUN_D, 0), dilim=96),
         t.halka("sutun_alt", SUTUN_R * 1.03, 0.13, (x, SUTUN_D, 0.15), ALTIN()),
         t.halka("sutun_alt2", SUTUN_R * 1.0, 0.055, (x, SUTUN_D, 0.36), ALTIN())]
    return P


def orgu(ad, x0, x1, z0, z1, y, mat, bosluk, sira=1.05, en=(1.5, 2.5), tohum=1):
    """Düzgün kesilmiş taş örgü; bosluk(z) -> [(x0, x1)] o sırada boş bırakılacak aralıklar."""
    r = random.Random(tohum)
    z, no, P = z0, 0, []
    while z < z1 - 0.05:
        h = min(sira, z1 - z)
        ar, bas = [], x0
        for a, b in sorted(bosluk(z + h / 2)):
            ar.append((bas, a))
            bas = b
        ar.append((bas, x1))
        for a, b in ar:
            x = a - (r.uniform(0, 1.2) if a == x0 else 0)
            while x < b - 0.02:
                w = r.uniform(*en)
                if b - (x + w) < 0.7:
                    w = b - x
                P.append(t.kutu(f"{ad}{no}", (w - 0.02, 0.34, h - 0.02), (x + w / 2, y + 0.17 + r.uniform(-0.015, 0.015), z + h / 2), mat, pah=0.07))
                no += 1
                x += w
        z += h
    return P


def cizgi_isik(ad, a, b, c, d, renk, guc):
    """Pencereden süzülen ışık huzmesi: dört köşeli, kenarları ve ucu sönen saydam yüzey."""
    nu, nv = 24, 24
    a, b, c, d = map(Vector, (a, b, c, d))   # a-b üst kenar, c-d alt kenar
    p, deg = [], []
    for i in range(nv + 1):
        v = i / nv
        for j in range(nu + 1):
            u = j / nu
            p.append((a.lerp(b, u)).lerp(c.lerp(d, u), v))
            deg.append((math.sin(math.pi * u) ** 1.3) * (1 - v) ** 0.8 * min(1, v * 6 + 0.2))
    y = [(i * (nu + 1) + j, i * (nu + 1) + j + 1, (i + 1) * (nu + 1) + j + 1, (i + 1) * (nu + 1) + j) for i in range(nv) for j in range(nu)]
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cik, mx, s, e, at = [n.new(k) for k in ("ShaderNodeOutputMaterial", "ShaderNodeAddShader", "ShaderNodeBsdfTransparent", "ShaderNodeEmission", "ShaderNodeAttribute")]
    at.attribute_name = "sol"
    e.inputs[0].default_value = (*renk, 1)
    cr = n.new("ShaderNodeMath")
    cr.operation = "MULTIPLY"
    cr.inputs[1].default_value = guc
    l.new(at.outputs["Fac"], cr.inputs[0])
    l.new(cr.outputs[0], e.inputs[1])
    l.new(s.outputs[0], mx.inputs[0])
    l.new(e.outputs[0], mx.inputs[1])
    l.new(mx.outputs[0], cik.inputs[0])
    o = ag(ad, p, y, m)
    o.data.attributes.new("sol", "FLOAT", "POINT").data.foreach_set("value", deg)
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    return o


def gok_malzemesi():
    """Pencerenin dışı: açık gökten sıcak ufka, altta bulanık bahçe yeşili."""
    m = bpy.data.materials.new("gok")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cik, e, k, s = [n.new(x) for x in ("ShaderNodeOutputMaterial", "ShaderNodeEmission", "ShaderNodeTexCoord", "ShaderNodeSeparateXYZ")]
    g = n.new("ShaderNodeTexNoise")
    g.inputs["Scale"].default_value = 0.9
    g.inputs["Detail"].default_value = 3
    l.new(k.outputs["Object"], g.inputs["Vector"])
    l.new(k.outputs["Object"], s.inputs[0])
    ek = n.new("ShaderNodeMath")
    ek.operation = "MULTIPLY_ADD"
    ek.inputs[1].default_value, ek.inputs[2].default_value = 2.6, -1.3
    l.new(g.outputs[0], ek.inputs[0])
    top = n.new("ShaderNodeMath")
    l.new(s.outputs["Z"], top.inputs[0])
    l.new(ek.outputs[0], top.inputs[1])
    mr = n.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = -5.2, 4.6
    l.new(top.outputs[0], mr.inputs["Value"])
    r = n.new("ShaderNodeValToRGB")
    el = r.color_ramp.elements
    el[0].position, el[0].color = 0.20, (0.16, 0.34, 0.10, 1)
    el[1].position, el[1].color = 0.95, (0.30, 0.58, 0.92, 1)
    for p, c in ((0.34, (0.38, 0.55, 0.16)), (0.44, (0.80, 0.82, 0.40)), (0.52, (1.0, 0.86, 0.60)), (0.72, (0.70, 0.84, 0.94))):
        el.new(p).color = (*c, 1)
    l.new(mr.outputs[0], r.inputs[0])
    l.new(r.outputs[0], e.inputs[0])
    e.inputs[1].default_value = 0.98
    l.new(e.outputs[0], cik.inputs[0])
    return m


def balik(ad, yer, boy, mat, kalin=0.03, don=(0, 0, 0)):
    """Dik duran balık arması (başı yukarıda)."""
    govde = [(0.30 * math.sin(math.pi * u) ** 0.75 * 1.0, 0.75 - 1.25 * u) for u in [i / 16 for i in range(17)]]
    sag = govde + [(0.10, -0.52), (0.30, -0.88), (0.02, -0.76)]
    sekil = [(x * boy, z * boy) for x, z in sag] + [(-x * boy, z * boy) for x, z in reversed(sag)]
    x, y, z = yer
    P = [t.cokgen(ad, sekil, kalin, yer, mat, pah=0.02, don=don)]
    for i, zz in enumerate((0.30, 0.10, -0.10, -0.28)):
        w = 0.24 * (1 - abs(zz - 0.05) * 1.1)
        P.append(tup(f"{ad}_pul{i}", [Vector((x + math.sin(a) * w * boy, y - kalin - 0.03, z + (zz - 0.10 * math.cos(a)) * boy)) for a in [-1.3 + 2.6 * k / 14 for k in range(15)]],
                     0.018 * boy, KADIFE_KOYU(), m=8))
    P.append(t.kure(ad + "_goz", 0.05 * boy, (x, y - kalin - 0.02, z + 0.52 * boy), KADIFE_KOYU(), dilim=16))
    return P


def arka_plan():
    P = []
    mer, dos, mor, alt, krem = MERMER(), MERMER_DOSEME(), MERMER_MOR(), ALTIN(), ALTIN_IP()
    k = oran(DUVAR_D)
    px, py = -3.05 * k, 1.42 * k                # pencere merkezi ve yarı eni
    pz0, pz1 = dn(0, 446, DUVAR_D).z, dn(0, 800, DUVAR_D).z

    # Duvar: krem mermer örgü, altta mor mermer lambri
    def bosluk(z):
        if z < pz0:
            return []
        if z < pz1:
            return [(px - py, px + py)]
        h = z - pz1
        return [(px - math.sqrt(py * py - h * h), px + math.sqrt(py * py - h * h))] if h < py else []
    rz = dn(0, 424, DUVAR_D).z
    harc = _yap("harc", (0.62, 0.46, 0.38), (0.52, 0.38, 0.32), (0.30, 0.18, 0.17), puruz=0.9, kabart=0.1)
    for i, (a, b, za, zb) in enumerate(((-11, px - py - 0.12, 0, 12), (px + py + 0.12, 11, 0, 12), (px - py - 0.2, px + py + 0.2, pz1 + py + 0.1, 12))):
        P.append(t.kutu(f"harc{i}", (b - a, 0.2, zb - za), ((a + b) / 2, DUVAR_D + 0.17, (za + zb) / 2), harc, pah=0))
    P += orgu("duvar", -11, 11, rz, 11.2, DUVAR_D, mer, bosluk)
    P.append(t.kutu("lambri", (22, 0.3, rz), (0, DUVAR_D + 0.12, rz / 2), mer, pah=0.02))
    P.append(t.kutu("supurgelik", (22, 0.36, 0.34), (0, DUVAR_D - 0.12, 0.17), mer, pah=0.07))
    P.append(t.kutu("korkuluk", (22, 0.5, 0.20), (0, DUVAR_D - 0.10, rz + 0.02), mer, pah=0.08))
    P.append(tup("korkuluk_a", [Vector((-11 + 22 * i / 20, DUVAR_D - 0.30, rz - 0.14)) for i in range(21)], 0.055, alt, m=10))
    en = 2.35
    for i in range(-4, 5):
        x = i * en + 0.25
        P.append(t.kutu(f"pano{i}", (en - 0.42, 0.14, rz - 0.92), (x, DUVAR_D - 0.02, (rz + 0.22) / 2), mor, pah=0.05))
        yol = [Vector((x + a, DUVAR_D - 0.11, (rz + 0.22) / 2 + b)) for a, b in ust_elips((en - 0.42) / 2 - 0.13, (rz - 0.92) / 2 - 0.13, 80, 9)]
        P.append(tup(f"pano_c{i}", yol, 0.028, alt, True, m=8))

    # Pencere: sövesi, çıtaları, dışarısı
    P.append(t.kutu("gokyuzu", (9, 0.05, 11), (px, 14, 5), gok_malzemesi(), pah=0))
    P[-1].visible_shadow = False
    soz = MERMER_SUTUN()
    for i in range(11):
        a = math.pi * (i + 0.5) / 11
        P.append(t.kutu(f"soz{i}", (0.60, 0.75, 0.66), (px + (py + 0.18) * math.cos(a), DUVAR_D + 0.05, pz1 + (py + 0.18) * math.sin(a)), soz, pah=0.08, don=(0, -a + math.pi / 2 + math.pi / 2, 0)))
    for s in (-1, 1):
        for i in range(5):
            h = (pz1 - pz0) / 5
            P.append(t.kutu(f"soy{s}{i}", (0.62, 0.75, h - 0.03), (px + s * (py + 0.18), DUVAR_D + 0.05, pz0 + h * (i + 0.5)), soz, pah=0.08))
    P.append(t.kutu("denizlik", (2 * py + 1.3, 1.0, 0.26), (px, DUVAR_D - 0.18, pz0 - 0.02), mer, pah=0.10))
    ah = PENCERE_AHSAP()
    yol = [Vector((px + s * py * 0.97, DUVAR_D + 0.32, z)) for s, z in ((-1, pz0), (-1, (pz0 + pz1) / 2))]
    kemer = [Vector((px + py * 0.96 * math.cos(a), DUVAR_D + 0.34, pz1 + py * 0.96 * math.sin(a))) for a in [math.pi * i / 40 for i in range(41)]]
    P.append(tup("cerceve", [Vector((px + py * 0.96, DUVAR_D + 0.34, pz0))] + kemer + [Vector((px - py * 0.96, DUVAR_D + 0.34, pz0))], 0.11, ah, m=12))
    P.append(tup("kemer_ic", [Vector((px + py * 0.48 * math.cos(a), DUVAR_D + 0.34, pz1 + py * 0.48 * math.sin(a))) for a in [math.pi * i / 30 for i in range(31)]], 0.055, ah, m=10))
    for u in (-0.48, 0, 0.48):
        P.append(tup(f"cita{u}", [Vector((px + u * py, DUVAR_D + 0.34, pz0)), Vector((px + u * py, DUVAR_D + 0.34, pz1))], 0.06, ah, m=10))
    for a in (0.6, math.pi / 2, math.pi - 0.6):
        P.append(tup(f"isin{a:.1f}", [Vector((px + py * q * math.cos(a), DUVAR_D + 0.34, pz1 + py * q * math.sin(a))) for q in (0.48, 0.96)], 0.05, ah, m=10))
    for i in range(3):
        z = pz0 + (pz1 - pz0) * (i + 1) / 3
        P.append(tup(f"yatay{i}", [Vector((px - py, DUVAR_D + 0.33, z)), Vector((px + py, DUVAR_D + 0.33, z))], 0.055 if i < 2 else 0.085, ah, m=10))
    # Denizlikte saksı
    sx, sy, sz = px + py * 0.42, DUVAR_D - 0.30, pz0 + 0.11
    P.append(torna("saksi", [(0, 0.22), (0.12, 0.30), (0.36, 0.34), (0.44, 0.33), (0.45, 0.39), (0.56, 0.39), (0.57, 0.30)], _yap("comlek", (0.72, 0.30, 0.14), (0.52, 0.18, 0.08), (0.2, 0.05, 0.02), puruz=0.6),
                   yer=(sx, sy, sz), dilim=40))
    r = random.Random(4)
    for i in range(22):
        a, e, b = i * 2.4, r.uniform(0.35, 1.25), r.uniform(0.55, 0.85)
        yol = [Vector((sx + math.cos(a) * math.cos(e) * b * u, sy + math.sin(a) * math.cos(e) * b * u * 0.6, sz + 0.5 + math.sin(e) * b * u - 0.35 * u * u * math.cos(e))) for u in [j / 8 for j in range(9)]]
        o = tup(f"yap{i}", yol, 0.075, YAPRAK(), m=8, yaricap=lambda u: 0.25 + 1.0 * math.sin(math.pi * min(1, u * 0.98 + 0.02)) ** 0.8)
        P.append(o)

    # Döşeme: parlak krem levhalar, köşelerde mor baklava
    e = 1.9
    P.append(t.kutu("derz", (24, 16, 0.1), (0, 2, -0.085), _yap("derz", (0.38, 0.25, 0.20), (0.30, 0.19, 0.16), (0.12, 0.06, 0.06)), pah=0))
    for i in range(-6, 7):
        for j in range(-3, 6):
            P.append(t.kutu(f"dos{i}_{j}", (e - 0.05, e - 0.05, 0.24), (i * e + 0.35, j * e + 0.2, -0.12), dos, pah=0.03))
            P.append(t.kutu(f"bak{i}_{j}", (0.50, 0.50, 0.26), (i * e + 0.35 + e / 2, j * e + 0.2 + e / 2, -0.115), mor, pah=0.03, don=(0, 0, math.pi / 4)))

    P += hali()
    P += sutun()
    # Sütun başlığı ve kiriş
    sx = SUTUN_X / 100 * oran(SUTUN_D)
    z0, z1 = dn(0, 862, SUTUN_D).z, dn(0, 968, SUTUN_D).z
    P.append(torna("baslik", [(z0 - 0.10, SUTUN_R * 0.97), (z0, SUTUN_R * 1.10), (z0 + 0.14, SUTUN_R * 1.02), (z0 + 0.5, SUTUN_R * 1.08), (z1 - 0.32, SUTUN_R * 1.30), (z1 - 0.16, SUTUN_R * 1.38), (z1, SUTUN_R * 1.38)],
                   alt, yer=(sx, SUTUN_D, 0), dilim=96))
    P.append(t.halka("baslik_h", SUTUN_R * 1.0, 0.10, (sx, SUTUN_D, z0 - 0.12), alt))
    P.append(t.silindir("baslik_m", 0.42, 0.14, (sx, SUTUN_D - SUTUN_R * 1.2 - 0.06, (z0 + z1) / 2 - 0.10), MINE_MOR(), don=(math.pi / 2, 0, 0)))
    P.append(t.halka("baslik_mh", 0.44, 0.055, (sx, SUTUN_D - SUTUN_R * 1.2 - 0.14, (z0 + z1) / 2 - 0.10), alt, don=(math.pi / 2, 0, 0)))
    P += t.pati("baslik_p", 0.58, (sx, SUTUN_D - SUTUN_R * 1.2 - 0.16, (z0 + z1) / 2 - 0.12), krem, 0.06)
    kz = dn(0, 968, SUTUN_D).z
    P.append(t.kutu("kiris", (24, 3.4, 3.6), (0, SUTUN_D, kz + 1.8), MERMER_SUTUN(), pah=0.08))
    for i, (z, h, d) in enumerate(((0.12, 0.26, 0.14), (0.42, 0.12, 0.08), (2.0, 0.30, 0.24), (1.75, 0.12, 0.12))):
        P.append(t.kutu(f"silme{i}", (24, 0.4 + d * 2, h), (0, SUTUN_D - 1.7, kz + z), alt, pah=0.06))
    for i in range(-3, 4):
        x = i * 2.6 + 0.1
        P.append(t.silindir(f"madalya{i}", 0.52, 0.12, (x, SUTUN_D - 1.75, kz + 1.09), KADIFE_KOYU(), don=(math.pi / 2, 0, 0)))
        P.append(t.halka(f"madalya_h{i}", 0.54, 0.055, (x, SUTUN_D - 1.80, kz + 1.09), alt, don=(math.pi / 2, 0, 0)))
        P += t.pati(f"madalya_p{i}", 0.72, (x, SUTUN_D - 1.84, kz + 1.07), krem, 0.05)

    # Festonlar kirişten sarkar
    kad = KADIFE_MOR()
    fz = kz + 0.12
    P += feston("fes1", (-9.2, fz), (-5.0, fz), 0.75, SUTUN_D - 1.95, kad)
    P += feston("fes2", (-5.1, fz), (0.75, fz), 0.95, SUTUN_D - 2.0, kad)
    P += feston("fes3", (3.9, fz), (9.0, fz), 0.85, SUTUN_D - 1.95, kad)
    # Pencere perdeleri
    u = 1.0
    P += perde("p_sag", [(0.1, px + py + 0.45), (2.4, px + py + 0.42), (3.4, px + py + 0.55), (4.6, px + py + 0.10), (7, px + py - 0.55), (11, px + py - 1.1)],
               [(0.1, px + py + 1.95), (2.4, px + py + 1.75), (3.4, px + py + 1.45), (4.6, px + py + 1.65), (7, px + py + 1.8), (11, px + py + 1.9)],
               10.6, 0.42, 8.3, 5, kad, bag=3.4, genlik=0.17, evre=0.6, puskul_boy=0.75)
    P += perde("p_sol", [(0.1, px - py - 0.45), (3.4, px - py - 0.55), (4.6, px - py - 0.10), (7, px - py + 0.35), (11, px - py + 0.9)],
               [(0.1, px - py - 2.2), (3.4, px - py - 1.7), (4.6, px - py - 1.9), (11, px - py - 2.2)],
               10.6, 0.42, 8.3, 5, kad, bag=3.4, genlik=0.17, evre=0.2, puskul_boy=0.75)

    # Sağda balıklı flama, altında renkli yumak sepeti
    fx, fy = 4.02 * oran(8.9), 8.95
    fu, fa = dn(0, 800, 8.9).z, dn(0, 500, 8.9).z
    w = 0.70
    P.append(t.cokgen("flama_k", [(-w, fu), (w, fu), (w, fa + 0.6), (0, fa), (-w, fa + 0.6)], 0.05, (fx, fy, 0), ALTIN_IP(), pah=0.03))
    w -= 0.09
    P.append(t.cokgen("flama", [(-w, fu - 0.05), (w, fu - 0.05), (w, fa + 0.67), (0, fa + 0.13), (-w, fa + 0.67)], 0.05, (fx, fy - 0.05, 0), kad, pah=0.03))
    P += balik("flama_b", (fx, fy - 0.10, (fu + fa) / 2 + 0.45), 1.05, ALTIN_IP())
    P += t.pati("flama_p", 0.55, (fx, fy - 0.10, fa + 1.02), ALTIN_IP(), 0.03)
    P.append(tup("flama_c", [Vector((fx - 1.05, fy - 0.08, fu + 0.04)), Vector((fx + 1.05, fy - 0.08, fu + 0.04))], 0.07, alt))
    for s in (-1, 1):
        P.append(t.kure(f"flama_u{s}", 0.13, (fx + s * 1.08, fy - 0.08, fu + 0.04), alt, dilim=20))
    P += sepet(4.95 * oran(7.8), 7.8)

    # Sütunla perde arasında altın aplik
    ax, ay, az = dn(22, 655, DUVAR_D - 0.42)
    P += t.fener("aplik", (ax, ay, az), 0.82, 26)
    P.append(tup("aplik_kol", egri([(ax, ay, az + 0.52), (ax, ay + 0.10, az + 0.74), (ax, DUVAR_D - 0.05, az + 0.70), (ax, DUVAR_D, az + 0.35)], 30), 0.045, alt, m=10))
    P.append(t.silindir("aplik_t", 0.20, 0.10, (ax, DUVAR_D - 0.04, az + 0.45), alt, don=(math.pi / 2, 0, 0)))

    # Işık huzmeleri
    hz = 8.0
    for i, (x0, x1, gu) in enumerate(((-4.15, -3.35, 0.13), (-3.25, -2.60, 0.16), (-2.45, -1.95, 0.10))):
        P.append(cizgi_isik(f"huzme{i}", dn(x0 * 100, 900, hz), dn(x1 * 100, 900, hz), dn(x0 * 100 + 290, 230, hz), dn(x1 * 100 + 400, 230, hz), (1.0, 0.66, 0.30), gu))
    return P


def hali():
    """Soldan sağa uzanan mor-altın yolluk."""
    y0, y1 = doseme_d(68), doseme_d(149)
    ku, al = KADIFE_MOR(), ALTIN_IP()
    P = []

    def S(x, y, h=0.0):
        return Vector((x, y + 0.03 * math.sin(x * 1.1), 0.05 + 0.012 * math.sin(x * 1.7 + y) + h))

    def bant(ad, a, b, h, mat):
        return kalinlastir(izgara(ad, [[S(-11 + 22 * i / 160, a + (b - a) * j / 6, h) for i in range(161)] for j in range(7)], mat), 0.05)
    P.append(bant("hali", y0, y1, 0.0, ku))
    P.append(bant("hali_kenar1", y0 + 0.02, y0 + 0.20, 0.022, al))
    P.append(bant("hali_kenar2", y1 - 0.24, y1 - 0.02, 0.022, al))
    P.append(bant("hali_koyu1", y0 + 0.20, y0 + 0.62, 0.010, KADIFE_KOYU()))
    P.append(bant("hali_koyu2", y1 - 0.70, y1 - 0.24, 0.010, KADIFE_KOYU()))
    P.append(bant("hali_ince1", y0 + 0.62, y0 + 0.70, 0.022, al))
    P.append(bant("hali_ince2", y1 - 0.80, y1 - 0.70, 0.022, al))
    P.append(halat("hali_h1", [S(-11 + 22 * i / 700, y0 - 0.01, 0.01) for i in range(701)], 0.062))
    P.append(halat("hali_h2", [S(-11 + 22 * i / 700, y1 + 0.01, 0.01) for i in range(701)], 0.062))
    om = (y0 + y1) / 2 - 0.02
    for i in range(-5, 6):
        x = i * 2.1 + 0.45
        yuz = lambda a, b, h, x=x: S(x + a, om + b, 0.03 + h * 0.6)
        P += pati_isle(f"hali_p{i}", yuz, 0.80, 0, 0, al, 0.035, zc=1.55, n=20)
        # patiler arasında baklava ve kıvrımlar
        for s in (-1, 1):
            q = [yuz(1.05 + s * (0.10 + 0.32 * u), 0.52 * math.sin(math.pi * u) * v, 0.02) for v in (1, -1) for u in [k / 12 for k in range(13)]]
            P.append(tup(f"hali_k{i}{s}", q[:13], 0.035, al, m=8))
            P.append(tup(f"hali_m{i}{s}", q[13:], 0.035, al, m=8))
        P.append(kabarik(f"hali_n{i}", yuz, 0.09, 0.22, 1.05, 0, al, 0.03, n=16))
        for j in range(6):
            for a, b in ((y0 + 0.41, 0.05), (y1 - 0.47, 0.055)):
                P.append(kabarik(f"hali_b{i}_{j}_{a:.1f}", lambda u, v, h, x=x, j=j, a=a: S(x + j * 0.35 + u, a + v, 0.02 + h), 0.055, 0.10, 0, 0, al, 0.025, n=10, halka=3))
    return P


def sepet(x, y):
    """Hasır sepet, içinde renkli yumaklar; yanında kaçmış bir yumak."""
    P = []
    s = []
    for i in range(61):
        u = i / 60
        z = 0.02 + 1.15 * u
        r = 0.72 + 0.22 * u + 0.05 * math.sin(math.pi * u)
        h = []
        for k in range(192):
            f = 2 * math.pi * k / 192
            sat = math.floor(u * 10)
            dal = 0.045 * math.cos(12 * f + math.pi * sat) * math.sin(math.pi * (u * 10 - sat)) + 0.03 * abs(math.sin(math.pi * u * 10))
            h.append((x + (r + dal) * math.cos(f), y + (r + dal) * math.sin(f), z))
        s.append(h)
    P.append(izgara("sepet", s, HASIR(), kapali=True))
    P.append(t.silindir("sepet_ic", 0.86, 0.1, (x, y, 0.85), AGIZ()))
    ag_ = [Vector((x + 0.99 * math.cos(f), y + 0.99 * math.sin(f), 1.18)) for f in [2 * math.pi * i / 120 for i in range(120)]]
    hs = YUN("hasir_halat", (0.72, 0.40, 0.15), (0.50, 0.24, 0.07), (0.15, 0.05, 0.012), (0.9, 0.6, 0.3))
    P.append(iplik("sepet_agiz", ag_, 0.11, hs, True, adim=6))
    for q in (-1, 1):
        P.append(iplik(f"sepet_kulp{q}", [Vector((x + q * (0.98 + 0.26 * math.sin(a)), y - 0.25 * math.cos(a), 1.02 + 0.30 * math.sin(a) + 0.10)) for a in [math.pi * i / 30 for i in range(31)]], 0.075, hs, adim=6))
    mavi = YUN("yun_mavi", (0.10, 0.36, 0.70), (0.045, 0.22, 0.52), (0.008, 0.045, 0.16), (0.4, 0.7, 1.0))
    sari = YUN("yun_sari", (0.92, 0.56, 0.10), (0.75, 0.38, 0.04), (0.26, 0.09, 0.005), (1.0, 0.85, 0.4))
    yesil = YUN("yun_yesil", (0.12, 0.50, 0.42), (0.05, 0.34, 0.30), (0.01, 0.09, 0.09), (0.5, 0.9, 0.8))
    mor = YUN("yun_mor", (0.48, 0.18, 0.74), (0.32, 0.09, 0.56), (0.08, 0.015, 0.18), (0.8, 0.6, 1.0))
    for i, (dx, dy, dz, R, m) in enumerate(((-0.42, -0.35, 1.28, 0.44, mavi), (0.42, -0.30, 1.30, 0.42, sari), (0.02, 0.25, 1.62, 0.46, mor), (0.0, -0.62, 1.22, 0.30, yesil))):
        P += yumak_topu(f"syum{i}", (x + dx, y + dy, dz), R, 0.055, m, nf=300)
    return P


# ---------------------------------------------------------------- süpürge
S_X, S_D = -330, 4.5
S_K = oran(S_D) * 0.95


def supurge():
    """Kurmalı kraliyet süpürgesi. Dönen/oynayan parçalar ayrı listelerde döner."""
    pir, alt, mor, kad = PIRINC(), ALTIN(), MINE_MOR(), KADIFE_MOR()
    G = grup("supurge", (S_X / 100 * S_K, S_D, 0), S_K)
    bpy.context.view_layer.update()

    def dunya(p): return Vector(G.location) + Vector(p) * S_K
    govde = []

    # --- Kazan (gövde): yatık şişman fıçı
    FA = math.radians(-20)
    F = grup("fici", (-0.55, 0.15, 1.42), 1, (0, 0, FA), G)
    kesit = [(-1.44, 0.0), (-1.44, 0.26), (-1.38, 0.50), (-1.24, 0.73), (-1.02, 0.91), (-0.72, 1.03), (-0.35, 1.085), (0.05, 1.085), (0.45, 1.04), (0.80, 0.95), (1.05, 0.8), (1.05, 0)]
    r_x = [(a, b) for a, b in kesit[1:-1]]
    f = [torna("kazan", kesit, pir, "X", 96)]
    for i, x in enumerate((-0.95, 0.42)):
        rr = ara(r_x, x)
        f.append(tup(f"cember{i}", [Vector((x, rr * math.cos(a), rr * math.sin(a))) for a in [2 * math.pi * k / 96 for k in range(96)]], 0.075, alt, True))
        for k in range(18):
            a = 2 * math.pi * k / 18
            x2 = x + (0.17 if i == 0 else -0.17)
            r2 = ara(r_x, x2)
            f.append(t.kure(f"percin{i}_{k}", 0.042, (x2, r2 * math.cos(a), r2 * math.sin(a)), alt, dilim=16))

    # Eyer örtüsü: sırttan iki yana dökülen mor kadife, altın kenarlı, pati işlemeli
    def ortu(x, a, h=0.0):
        """x: fıçı ekseni boyunca, a: tepeden öne doğru açı."""
        r = ara(r_x, x) + 0.035 + h
        return Vector((x, -r * math.sin(a), r * math.cos(a)))
    x0, x1, a1 = -0.66, 0.16, 1.50
    dal = lambda x, a: 0.022 * math.sin(x * 16) * yumusak(0.7, 1.5, abs(a))
    f.append(kalinlastir(izgara("ortu", [[ortu(x0 + (x1 - x0) * i / 40, -a1 + 2 * a1 * j / 60, dal(x0 + (x1 - x0) * i / 40, -a1 + 2 * a1 * j / 60)) for i in range(41)] for j in range(61)], kad), 0.05))
    for i, (xa, xb) in enumerate(((x0, x0 + 0.075), (x1 - 0.075, x1))):
        f.append(kalinlastir(izgara(f"ortu_k{i}", [[ortu(xa + (xb - xa) * k / 3, -a1 + 2 * a1 * j / 60, 0.03 + dal(xa, -a1 + 2 * a1 * j / 60)) for k in range(4)] for j in range(61)], alt), 0.03))
    f.append(kalinlastir(izgara("ortu_alt", [[ortu(x0 + (x1 - x0) * i / 40, a1 - 0.075 + 0.075 * j / 3, 0.03 + dal(x0 + (x1 - x0) * i / 40, a1)) for i in range(41)] for j in range(4)], alt), 0.03))
    f += sacak_diz("ortu_sacak", [ortu(x0 + (x1 - x0) * i / 200, a1, 0.02 + dal(x0 + (x1 - x0) * i / 200, a1)) for i in range(201)], 0.062, 0.17)
    f += pati_isle("ortu_p", lambda x, z, h: ortu((x0 + x1) / 2 + x, 0.98 - z, 0.03 + h), 0.56, 0, 0, alt, 0.035)

    # Eyer: kapitone minder, iki ucu kalkık
    def eyer(u, v, h=0.0):
        a, b = u * 0.52, v * 0.60
        z = 1.085 + 0.10 + 0.14 * abs(u) ** 2.4 - 0.16 * v * v
        return Vector((a - 0.25, b, z + h))
    def eyer_h(u, v):
        """Kapitone şişkinlik: baklava çizgilerinde çökük."""
        k = max(abs(u), abs(v), (abs(u) ** 3 + abs(v) ** 3) ** (1 / 3))
        g = min(abs(math.sin(math.pi * (u / 0.84 + v / 0.90))), abs(math.sin(math.pi * (u / 0.84 - v / 0.90))))
        return 0.27 * max(0, 1 - k ** 5) ** 0.5 * (0.74 + 0.26 * min(1, g * 1.6) ** 0.6)
    s = []
    for i in range(33):
        k = 1 - (1 - i / 32) ** 1.4
        s.append([eyer(x * k, y * k, eyer_h(x * k, y * k)) for x, y in ust_elips(1, 1, 96, 3)])
    for i in range(1, 6):
        k = 1 - i / 5 * 0.25
        s.insert(0, [eyer(x * k, y * k, -0.16 * (i / 5)) for x, y in ust_elips(1, 1, 96, 3)])
    f.append(izgara("eyer", s, kad, kapali=True))
    f.append(halat("eyer_fitil", [eyer(x * 1.01, y * 1.01, 0.0) for x, y in ust_elips(1, 1, 110, 3)], 0.042, kapali=True))
    for u, v in ((0, 0), (-0.42, -0.45), (0.42, -0.45), (-0.42, 0.45), (0.42, 0.45), (0, -0.80)):
        k = max(abs(u), abs(v))
        f.append(t.kure(f"eyer_dugme{u}{v}", 0.045, eyer(u, v, eyer_h(u, v)), alt, (1, 1, 0.7), dilim=16))

    # Arka kapak: iç içe altın halka ve havalandırma yarıkları
    f.append(tup("kapak_h", [Vector((-1.41, 0.40 * math.cos(a), 0.40 * math.sin(a))) for a in [2 * math.pi * k / 60 for k in range(60)]], 0.05, alt, True))
    bagla(f, F)
    govde += f

    # --- Şasi: mor mineli etek, altın fitil
    A = grup("sasi", (-0.50, 0.12, 0), 1, (0, 0, FA), G)
    s = []
    for z, kk in ((0.24, 0.86), (0.28, 0.95), (0.40, 1.0), (0.70, 1.0), (0.86, 0.96), (0.93, 0.88)):
        s.append([Vector((x, y, z)) for x, y in ust_elips(1.42 * kk, 0.86 * kk, 72, 3.2)])
    a = [izgara("sasi_g", s, mor, kapali=True, kapak=True)]
    a.append(tup("sasi_f", [Vector((x, y, 0.84)) for x, y in ust_elips(1.42, 0.87, 110, 3.2)], 0.055, alt, True))
    a.append(tup("sasi_f2", [Vector((x, y, 0.30)) for x, y in ust_elips(1.38, 0.84, 110, 3.2)], 0.05, alt, True))
    govde += bagla(a, A)

    # --- Tekerlek yerleri: çamurluk ve mil
    teker_yer = [(-1.28, -0.72, 0.50), (0.02, -1.02, 0.50)]
    for i, (x, y, z) in enumerate(teker_yer):
        c = []
        yay = [math.radians(8 + 164 * k / 40) for k in range(41)]
        s = [[Vector((x + (rr) * math.cos(q), y + dy, z + (rr) * math.sin(q))) for q in yay] for dy, rr in ((0.55, 0.60), (0.20, 0.635), (0.0, 0.64), (-0.14, 0.62))]
        c.append(kalinlastir(izgara(f"camurluk{i}", s, mor), 0.05))
        c.append(tup(f"camurluk_k{i}", [Vector((x + 0.62 * math.cos(q), y - 0.15, z + 0.62 * math.sin(q))) for q in yay], 0.055, alt))
        for q in (yay[0], yay[-1]):
            c.append(t.kure(f"camurluk_u{i}{q:.1f}", 0.075, (x + 0.62 * math.cos(q), y - 0.15, z + 0.62 * math.sin(q)), alt, dilim=20))
        c.append(t.silindir(f"yuva{i}", 0.50, 0.12, (x, y + 0.30, z), LASTIK(), don=(math.pi / 2, 0, 0)))
        c.append(t.silindir(f"mil{i}", 0.09, 0.6, (x, y + 0.20, z), alt, don=(math.pi / 2, 0, 0)))
        govde += bagla(c, G)

    # --- Kafa: şişman kubbe, geniş ağız
    KA = math.radians(-46)
    H = grup("kafa", (0.60, -0.12, 1.50), 1, (0, 0, KA), G)
    h = [t.kure("kubbe", 1.0, (0, 0, 0), pir, (0.96, 1.04, 0.98), dilim=72)]

    def halka_(f0, l, zz, zc, egik=0.0, n=80, us=2.5):
        return [Vector((f0 - egik * y / zz, x, zc + y)) for x, y in ust_elips(l, zz, n, us)]
    dis = [(0.20, 0.78, 0.60, -0.40, 0.0), (0.55, 0.79, 0.60, -0.50, 0.02), (0.80, 0.82, 0.58, -0.60, 0.05), (0.98, 0.90, 0.57, -0.70, 0.09), (1.10, 1.00, 0.58, -0.77, 0.13)]
    h.append(izgara("huni", [halka_(*q) for q in dis], pir, kapali=True))
    ic = [(1.10, 0.98, 0.56, -0.77, 0.13), (0.92, 0.80, 0.46, -0.74, 0.10), (0.62, 0.64, 0.38, -0.68, 0.05), (0.30, 0.48, 0.30, -0.62, 0.0), (0.05, 0.30, 0.2, -0.60, 0)]
    h.append(izgara("agiz_ic", [halka_(*q) for q in ic], AGIZ(), kapali=True, kapak=True))
    for i, q in enumerate(((0.80, 0.735, 0.43, -0.71, 0.08), (0.52, 0.59, 0.355, -0.66, 0.03))):
        h.append(tup(f"agiz_h{i}", halka_(*q), 0.035, AGIZ(), True))
    dudak = halka_(1.12, 1.01, 0.59, -0.78, 0.14, 120)
    h.append(tup("dudak", dudak, 0.105, alt, True, yaricap=lambda u: 1 + 0.28 * max(0, -math.sin(2 * math.pi * u))))
    h.append(tup("bogaz", halka_(0.62, 0.86, 0.66, -0.52, 0.03), 0.06, alt, True))
    # Dil: ağızdan taşan pembe keçe
    yol = egri([(0.45, 0.02, -1.05), (0.85, 0.03, -1.08), (1.16, 0.03, -1.17), (1.36, 0.02, -1.24), (1.46, 0.0, -1.36), (1.47, -0.02, -1.46)], 40)
    s = []
    for i, p in enumerate(yol):
        u = i / (len(yol) - 1)
        te = (yol[min(i + 1, len(yol) - 1)] - yol[max(i - 1, 0)]).normalized()
        ust = te.cross(Vector((0, 1, 0))) * -1
        w = 0.40 * (1 + 0.12 * math.sin(math.pi * u)) * math.sqrt(max(0.03, 1 - max(0, (u - 0.72) / 0.28) ** 2))
        s.append([p + Vector((0, 1, 0)) * x + ust * (y - (0.05 * math.exp(-(x / 0.05) ** 2) if y > 0 else 0)) for x, y in ust_elips(w, 0.085, 40, 2.4)])
    h.append(izgara("dil", s, DIL(), kapali=True, kapak=True))
    # Burun: altın yuvada yakut
    h.append(t.kure("burun_y", 0.17, (0.955, 0, 0.18), alt, (0.55, 1.15, 0.9), dilim=32))
    h.append(t.kure("burun", 0.125, (1.035, 0, 0.185), YAKUT(), (0.6, 1.15, 0.85), dilim=32))
    # Kaş hizasında perçinli kuşak
    kus = [Vector((0.98 * math.cos(b) * math.cos(-0.30) * 0.98, 1.06 * math.sin(b) * math.cos(0.30), 1.0 * math.sin(0.40))) for b in [2 * math.pi * k / 96 for k in range(96)]]
    # Kulaklar: pirinç, içi mor mine
    for i, (yan, ile, don) in enumerate(((-0.70, -0.30, 0.20), (0.66, -0.34, -0.16))):
        E = grup(f"kulak{i}", (ile, yan, 0.60), 1, (0, don, math.radians(24)), H)
        dis_ = [(-0.36, 0), (-0.27, 0.34), (-0.12, 0.66), (0.0, 0.82), (0.12, 0.66), (0.27, 0.34), (0.36, 0)]
        ic_ = [(-0.20, 0.10), (-0.14, 0.34), (0, 0.60), (0.14, 0.34), (0.20, 0.10)]
        yy = [tuple(v.xz) for v in egri([(a_, 0, b_) for a_, b_ in dis_], 36)]
        ii = [tuple(v.xz) for v in egri([(a_, 0, b_) for a_, b_ in ic_], 24)]
        govde += bagla([t.cokgen(f"kulak_d{i}", yy, 0.10, (0, 0, 0), pir, pah=0.07), t.cokgen(f"kulak_i{i}", ii, 0.10, (0, -0.045, 0), mor, pah=0.03)], E)
    bagla(h, H)
    govde += h
    bpy.context.view_layer.update()

    # --- Göz yuvaları: gözün oturduğu altın kadeh
    ust = H.matrix_local
    goz_yer = [ust @ Vector((0.52, -0.55, 0.80)), ust @ Vector((0.44, 0.55, 0.72))]
    for i, p in enumerate(goz_yer):
        E = grup(f"yuva_g{i}", p, 1, (0, 0, 0), G)
        c = [torna(f"goz_yuva{i}", [(0.55, 0.12), (0.30, 0.20), (0.12, 0.36), (0.0, 0.385), (-0.04, 0.36), (-0.03, 0.31), (0.06, 0.27), (0.10, 0.0)][::-1], alt, "Y", 48),
             t.silindir(f"goz_delik{i}", 0.31, 0.04, (0, -0.02, 0), AGIZ(), don=(math.pi / 2, 0, 0))]
        govde += onden(c, E, dunya(p))

    # --- Anahtar yuvası
    an_yer = F.matrix_local @ Vector((-0.86, -0.74, 0.64))
    E = grup("an_yuva_g", an_yer, 1, (0, 0, 0), G)
    c = [t.silindir("an_yuva", 0.20, 0.16, (0, 0.16, 0), alt, don=(math.pi / 2, 0, 0), pah=0.05), t.silindir("an_mil", 0.085, 0.55, (0, 0.06, 0), pir, don=(math.pi / 2, 0, 0))]
    govde += onden(c, E, dunya(an_yer))

    # --- Torba borusu (arkadan yukarı dirsek)
    boyun = Vector((-1.98, 0.60, 2.02))
    yol = egri([(-1.45, 0.45, 1.45), (-1.85, 0.56, 1.42), (-2.02, 0.60, 1.62), (-1.98, 0.60, 1.98)], 36)
    c = [tup("dirsek", yol, 0.17, pir), t.halka("dirsek_h", 0.19, 0.055, tuple(boyun - Vector((0, 0, 0.06))), alt, don=(0, -0.10, 0)),
         t.halka("dirsek_h2", 0.185, 0.05, (-1.78, 0.545, 1.43), alt, don=(0, math.pi / 2, 0))]
    govde += bagla(c, G)

    # --- Ağız kenarına yapışmış toz tüyleri ve yutulan ip ucu
    M = H.matrix_local
    tz = tuy_topu("toz1", M @ Vector((1.30, 0.62, -1.22)), 0.17, 1) + tuy_topu("toz2", M @ Vector((1.20, 0.86, -1.00)), 0.12, 2) + tuy_topu("toz3", M @ Vector((1.34, -0.66, -1.24)), 0.13, 3)
    ipu = egri([M @ Vector(q) for q in ((0.60, 0.50, -0.80), (0.95, 0.55, -1.00), (1.20, 0.52, -1.12), (1.38, 0.47, -1.18), (1.46, 0.40, -1.32), (1.60, 0.30, -1.43), (1.78, 0.42, -1.44))], 90)
    tz.append(iplik("yutulan_ip", ipu, 0.062, YUN(), m=18))
    govde += bagla(tz, G)

    # ------------------------------------------------ ayrı parçalar
    # Tekerlek (öndekinin yerinde)
    p = Vector(teker_yer[1])
    E = grup("teker_g", p, 1, (0, 0, 0), G)
    teker = [tup("lastik", [Vector((0.435 * math.cos(q), 0, 0.435 * math.sin(q))) for q in [2 * math.pi * k / 96 for k in range(96)]], 0.075, LASTIK(), True),
             tup("jant", [Vector((0.355 * math.cos(q), -0.05, 0.355 * math.sin(q))) for q in [2 * math.pi * k / 96 for k in range(96)]], 0.038, alt, True),
             t.silindir("teker_ic", 0.36, 0.05, (0, 0.05, 0), KADIFE_KOYU(), don=(math.pi / 2, 0, 0), pah=0.01),
             t.silindir("gobek", 0.105, 0.14, (0, -0.06, 0), alt, don=(math.pi / 2, 0, 0), pah=0.04),
             t.kure("gobek_t", 0.062, (0, -0.13, 0), YAKUT(), (1, 0.7, 1), dilim=24)]
    for i in range(3):
        q = i * 2 * math.pi / 3
        kol = [t.kutu(f"kol{i}", (0.085, 0.07, 0.12), (0, -0.04, 0.10), alt, pah=0.03)]
        for j, (rx, rz, mx, mz, dd) in enumerate(((0.098, 0.066, 0, 0.165, 0), (0.030, 0.043, -0.142, 0.212, 0.50), (0.033, 0.046, -0.052, 0.279, 0.15), (0.033, 0.046, 0.052, 0.279, -0.15), (0.030, 0.043, 0.142, 0.212, -0.50))):
            kol.append(t.cokgen(f"kolp{i}{j}", t.elips(rx, rz, mx, mz, 24, dd), 0.05, (0, -0.06, 0), alt, pah=0.016))
        K = grup(f"kolg{i}", (0, 0, 0), 1, (0, q, 0), E)
        for o in kol:
            o.parent = K
        teker += kol
    kx, kz = dunya(p).x / (t.UZAKLIK + dunya(p).y), (dunya(p).z - GOZ) / (t.UZAKLIK + dunya(p).y)
    kay = Matrix(((1, kx, 0, 0), (0, 1, 0, 0), (0, kz, 1, 0), (0, 0, 0, 1)))
    onden([o for o in teker if o.parent is None], E, dunya(p))
    for o in E.children:
        if o.type == "EMPTY":
            o.matrix_parent_inverse = kay

    # Kurma anahtarı
    E = grup("anahtar_g", an_yer, 1, (0, 0, 0), G)
    anahtar = [t.silindir("an_gobek", 0.115, 0.16, (0, -0.20, 0), alt, don=(math.pi / 2, 0, 0), pah=0.045),
               t.kure("an_tas", 0.075, (0, -0.28, 0), YAKUT(), (1, 0.7, 1), dilim=24)]
    for s_ in (-1, 1):
        # kelebek kanadı: kalp biçimli, ortası delik
        d = []
        for q in [2 * math.pi * k / 90 for k in range(90)]:
            u = 0.5 - 0.5 * math.cos(q)
            d.append(Vector((s_ * (0.05 + 0.46 * u), -0.20, 0.285 * math.sin(q) * (0.45 + 0.55 * u ** 0.6))))
        anahtar.append(tup(f"kanat{s_}", d, 0.074, alt, True))
        anahtar.append(kalinlastir(izgara(f"kanat_ic{s_}", [[Vector((s_ * (0.31) + (v.x - s_ * 0.31) * k_, -0.20, v.z * k_)) for v in d] for k_ in (1.0, 0.80, 0.60)], pir, kapali=True), 0.05))
    onden(anahtar, E, dunya(an_yer))

    # Toz torbası
    E = grup("torba_g", boyun, 1, (0, 0, 0), G)
    ek = [(0.0, 0.0), (0.25, 0.04), (0.5, 0.42), (0.75, 0.62), (1.0, 0.78)]
    pr = [(0.0, 0.17), (0.05, 0.15), (0.09, 0.22), (0.18, 0.62), (0.32, 0.97), (0.50, 1.10), (0.66, 1.05), (0.80, 0.82), (0.91, 0.46), (0.97, 0.20), (1.0, 0.10)]

    def torba(f_, u, hh=0.0):
        r = ara(pr, u)
        kir = 0.085 * (math.exp(-(u / 0.24) ** 2) + math.exp(-((1 - u) / 0.22) ** 2)) + 0.012
        q = r * (1 + kir * 2.0 * math.cos(11 * f_ + 0.8 * math.sin(2 * f_)) * (1 if u > 0.05 else 0.4)) + 0.05 * math.sin(3 * f_ + u * 7) * math.sin(math.pi * u) + hh
        return Vector((ara(ek, u) - 0.05 + q * math.cos(f_), 0.25 * u - q * 0.80 * math.sin(f_), 2.18 * u + 0.05 * math.sin(2 * f_ + 1) * math.sin(math.pi * u)))
    tb = [izgara("torba", [[torba(2 * math.pi * k / 132, i / 60) for k in range(132)] for i in range(61)], kad, kapali=True, kapak=True)]
    for i, f_ in enumerate((0.35, 1.05, 2.15, 2.85)):
        tb.append(tup(f"torba_d{i}", [torba(f_, 0.10 + 0.84 * k / 50, 0.012) for k in range(51)], 0.030, ALTIN_IP(), m=8))
    tb.append(halat("torba_ip", [torba(2 * math.pi * k / 70, 0.05, 0.035) for k in range(70)], 0.055, kapali=True))
    tb.append(halat("torba_ip2", [torba(2 * math.pi * k / 60, 0.965, 0.03) for k in range(60)], 0.045, kapali=True))
    tepe = torba(0, 1.0) * 0.5 + torba(math.pi, 1.0) * 0.5
    tb += tuy_topu("torba_toz", tepe + Vector((0.02, -0.02, 0.13)), 0.20, 9) + tuy_topu("torba_toz2", tepe + Vector((0.17, -0.10, 0.06)), 0.12, 12)
    # Yama ve üstünde altın pati
    ya = _yap("yama", (0.80, 0.34, 0.66), (0.62, 0.20, 0.52), (0.24, 0.04, 0.22), puruz=0.85, kabart=0.1, kenar=0.3, kadife=0.4)
    f0, u0 = 1.60, 0.53
    yz = lambda x, z, hh: torba(f0 - x / 1.0, u0 + z / 2.18, 0.018 + hh)
    kose = ust_elips(0.36, 0.33, 60, 4.5)
    tb.append(kalinlastir(izgara("yama_g", [[yz(x * k_, z * k_, 0) for x, z in kose] for k_ in (1, 0.8, 0.6, 0.4, 0.2, 0.01)], ya, kapali=True), 0.035))
    for i in range(0, 60, 4):
        (xa, za) = kose[i]
        tb.append(tup(f"dikis{i}", [yz(xa * k_, za * k_, 0.03) for k_ in (0.84, 1.0, 1.16)], 0.020, ALTIN_IP(), m=8))
    tb += pati_isle("yama_p", yz, 0.42, 0, -0.01, ALTIN_IP(), 0.03, n=20)
    bagla(tb, E)

    # Göz (yakın olanın yerinde)
    E = grup("goz_g", goz_yer[0], 1, (0, 0, 0), G)
    camm = cam_malzemesi("goz_cam", (0.90, 0.93, 0.90), 0.06)
    kontur(camm, (0.36, 0.50, 0.62), 0.75, 0.55, 0.45, 0.25)
    goz = [t.kure("goz_kure", 0.335, (0, -0.04, 0), camm, (1, 0.62, 1), dilim=64),
           tup("goz_cerceve", [Vector((0.345 * math.cos(q), -0.10, 0.345 * math.sin(q))) for q in [2 * math.pi * k / 96 for k in range(96)]], 0.062, alt, True),
           tup("goz_cerceve2", [Vector((0.365 * math.cos(q), 0.02, 0.365 * math.sin(q))) for q in [2 * math.pi * k / 96 for k in range(96)]], 0.05, pir, True)]
    # Uykulu bakış: üstte pirinç siperlik
    kap = lambda a_, b, q=0.352: Vector((q * math.cos(a_), -0.05 - 0.70 * q * math.sin(a_) * math.cos(b), q * math.sin(a_) * math.sin(b)))
    b0 = math.radians(33)
    s = [[kap(math.pi * k / 40, b0 + (math.radians(100) - b0) * j / 12) for k in range(41)] for j in range(13)]
    goz.append(kalinlastir(izgara("goz_kapak", s, pir), 0.03))
    goz.append(tup("goz_kapak_k", [kap(math.pi * k / 40, b0, 0.36) for k in range(41)], 0.026, alt))
    onden(goz, E, dunya(goz_yer[0]))

    # Bıyık fırça: iki yana kıvrılan gür kıllar, ortada altın kelepçe
    B = grup("biyik_g", M @ Vector((1.16, -0.02, -0.12)), 1, (0, 0, math.radians(-66)), G)
    biyik = biyik_kil(B, alt)

    return {"supurge": govde, "teker": teker, "anahtar": anahtar, "torba": tb, "goz": goz, "biyik": biyik,
            "teker_yer": teker_yer, "goz_yer": goz_yer, "dunya": dunya}


def biyik_kil(B, alt):
    """Yerel: X ileri, Y yana (ekranda sağa), Z yukarı."""
    rn = random.Random(11)
    kil = KIL()
    P = []
    c = bpy.data.curves.new("biyik", "CURVE")
    c.dimensions = "3D"
    c.bevel_depth = 0.040
    c.bevel_resolution = 2
    c.resolution_u = 8

    def tel(bas, orta, son, kalin):
        s = c.splines.new("BEZIER")
        s.bezier_points.add(2)
        for q, co, k in zip(s.bezier_points, (bas, orta, son), (kalin * 0.8, kalin * 1.1, 0.12)):
            q.co = co
            q.radius = k
            q.handle_left_type = q.handle_right_type = "AUTO"
    for yon in (-1, 1):
        for kat in range(3):
            n = 34
            for i in range(n):
                q = (i + 0.5) / n + rn.uniform(-0.012, 0.012)     # 0: üst tel (ucu kıvrık), 1: ortadan aşağı inen tel
                ys = 1.02 * math.cos(q * 1.35) + 0.02
                zs = 0.30 - 1.05 * q ** 0.62 + 0.28 * q * q
                on = 0.05 * kat
                son = Vector((0.16 + on - 0.42 * (ys / 1.02) ** 2, yon * ys, zs + rn.uniform(-0.03, 0.03)))
                bas = Vector((0.04 + on, yon * (0.03 + 0.10 * (1 - q)), 0.13 - 0.22 * q))
                orta = Vector((0.20 + on - 0.22 * (ys / 1.02) ** 2, yon * (0.10 + ys * 0.52), 0.12 - 0.42 * q ** 0.8 - 0.10 * (1 - q)))
                tel(bas, orta, son, rn.uniform(0.85, 1.25))
    P.append(t._nesne("biyik", c, kil))
    # iç dolgu: kıllar arasından altın görünmesin
    for yon in (-1, 1):
        s = []
        for i in range(15):
            u = i / 14
            r = 0.17 * math.sin(math.pi * min(1, 0.18 + 0.82 * u)) ** 0.8
            m_ = Vector((0.10 - 0.30 * u * u, yon * (0.04 + 0.78 * u), 0.02 - 0.24 * math.sin(math.pi * u * 0.8) + 0.10 * u))
            s.append([m_ + Vector((0.5 * r * math.cos(f), 0, 1.0 * r * math.sin(f))) for f in [2 * math.pi * k / 20 for k in range(20)]])
        P.append(izgara(f"biyik_ic{yon}", s, kil, kapali=True, kapak=True))
    P.append(t.kutu("kelepce", (0.16, 0.30, 0.24), (0.20, 0, 0.06), alt, pah=0.07))
    P.append(t.kure("kelepce_p", 0.045, (0.285, 0, 0.06), alt, dilim=16))
    return bagla(P, B)


# ---------------------------------------------------------------- ön plan
def on_plan():
    P = []
    kad = KADIFE_MOR()
    d = -1.0
    k = oran(d)

    def zz(y): return dn(0, y, d).z
    for s in (-1, 1):
        ic = [(zz(-60), s * 5.85 * k), (zz(120), s * 5.72 * k), (zz(300), s * 5.68 * k), (zz(400), s * 5.95 * k), (zz(560), s * 5.35 * k), (zz(760), s * 4.80 * k), (zz(960), s * 4.05 * k), (zz(1240), s * 2.8 * k)]
        dis = [(zz(-60), s * 8.4 * k), (zz(400), s * 7.7 * k), (zz(560), s * 8.1 * k), (zz(1240), s * 8.6 * k)]
        P += perde(f"on{s}", ic, dis, zz(1240), zz(-20), d, 6 if s < 0 else 5.6, kad, bag=zz(400), genlik=0.24, evre=0.4 + s, pati_boy=0.42, puskul_boy=1.15)
    P += yastik("yas1", dn(-616, 28, -2.2), 1.75, 1.0, KREM_KUMAS(), kad, (math.radians(50), math.radians(-6), math.radians(12)))
    P += yastik("yas2", dn(628, 24, -2.2), 1.70, 1.0, KADIFE_MOR(), ALTIN_IP(), (math.radians(48), math.radians(10), math.radians(-14)))
    return P


def yastik(ad, yer, en, kalin, kumas, isleme, don):
    """Dört köşesi püsküllü, pati işlemeli kare minder; yatık durur."""
    G = grup(ad + "_g", yer, 1, don)
    n = 36

    def S(u, v, yon):
        # u, v: -1..1; köşeler sivrilir, ortası şişer
        k = (1 - abs(u) ** 2.6) * (1 - abs(v) ** 2.6)
        cek = 1 - 0.10 * (1 - abs(u * v))
        return Vector((u * en / 2 * cek, v * en / 2 * cek, yon * kalin / 2 * max(0, k) ** 0.45))
    P = [izgara(f"{ad}{y}", [[S(-1 + 2 * i / n, -1 + 2 * j / n, y) for i in range(n + 1)] for j in range(n + 1)], kumas) for y in (-1, 1)]
    kenar = [S(-1 + 2 * i / 30, -1, 0) for i in range(30)] + [S(1, -1 + 2 * i / 30, 0) for i in range(30)] + [S(1 - 2 * i / 30, 1, 0) for i in range(30)] + [S(-1, 1 - 2 * i / 30, 0) for i in range(30)]
    P.append(halat(ad + "_f", kenar, 0.045, kapali=True))
    P += pati_isle(ad + "_p", lambda x, z, h: S(x / en * 2.1, z / en * 2.1, 1) + Vector((0, 0, h)), en * 0.50, 0, 0, isleme, 0.03)
    bagla(P, G)
    for a in (-1, 1):
        for b in (-1, 1):
            q = puskul(f"{ad}_{a}{b}", (a * en * 0.52, b * en * 0.52, 0), 0.36, ALTIN_IP(), (0, math.radians(90) * -a, math.radians(45) * a * b))
            q[0].parent.parent = G
            P += q
    return P


# ---------------------------------------------------------------- ışık
def ortam_isigi():
    """Yönlü ortam: üstten sıcak krem, alttan halı moru; metaller böylece renkli yansır."""
    w = bpy.data.worlds.new("ortam")
    bpy.context.scene.world = w
    w.use_nodes = True
    n, l = w.node_tree.nodes, w.node_tree.links
    n.clear()
    cik, b, k, s, r = [n.new(x) for x in ("ShaderNodeOutputWorld", "ShaderNodeBackground", "ShaderNodeTexCoord", "ShaderNodeSeparateXYZ", "ShaderNodeValToRGB")]
    l.new(k.outputs["Generated"], s.inputs[0])
    m = n.new("ShaderNodeMapRange")
    m.inputs["From Min"].default_value, m.inputs["From Max"].default_value = -1, 1
    l.new(s.outputs["Z"], m.inputs["Value"])
    l.new(m.outputs[0], r.inputs[0])
    e = r.color_ramp.elements
    e[0].position, e[0].color = 0.08, (0.30, 0.12, 0.32, 1)
    e[1].position, e[1].color = 0.95, (1.10, 0.95, 0.74, 1)
    # Ufuk çizgisi: metalin üstünde açık-koyu geçiş yapar; hemen altı aydınlık döşemenin yansıması.
    for p, c in ((0.34, (0.74, 0.47, 0.33)), (0.44, (0.46, 0.25, 0.27)), (0.49, (0.20, 0.09, 0.15)), (0.555, (0.80, 0.62, 0.52))):
        e.new(p).color = (*c, 1)
    l.new(r.outputs[0], b.inputs[0])
    b.inputs[1].default_value = 0.48
    l.new(b.outputs[0], cik.inputs[0])


def isiklar(doseme=()):
    ortam_isigi()
    t.alan_isik("ana", (-9, -13, 15), (-0.5, 3, 3), (1.0, 0.86, 0.66), 1750, 5)
    t.alan_isik("dolgu", (11, -9, 6), (1, 4, 3), (0.60, 0.52, 1.0), 520, 7)
    t.alan_isik("tepe", (-3, 8.0, 12), (-1, 3.0, 1.0), (1.0, 0.80, 0.55), 260, 4)
    if doseme:
        t.alan_isik("pencere", (-3.6, 6.2, 8.2), (1.2, 6.6, 3.0), (1.0, 0.74, 0.42), 210, 2.5)
        t.alan_isik("serin", (9.5, 1.0, 9.0), (4.0, 9.0, 4.0), (0.50, 0.42, 1.0), 150, 4)
        g = bpy.data.lights.new("gunes", "SUN")
        g.color, g.energy, g.angle = (1.0, 0.72, 0.38), 4.5, 0.03
        o = bpy.data.objects.new("gunes", g)
        bpy.context.scene.collection.objects.link(o)
        o.rotation_euler = Vector((0.42, -0.72, -0.80)).to_track_quat("-Z", "Y").to_euler()
        kol = bpy.data.collections.new("gunes_alan")
        for q in doseme:
            kol.objects.link(q)
        o.light_linking.receiver_collection = kol


# ---------------------------------------------------------------- katmanlar
def main():
    ham, kisa, secili = t.secenekler()
    istenen = lambda *ad: not secili or any(a in secili for a in ad)
    ek = dict(kisa=kisa, secili=secili)
    t.temizle()
    t.kamera()

    if istenen("arka"):
        P = arka_plan()
        isiklar([o for o in P if o.name.startswith(("dos", "bak", "hali", "derz"))])
        t.katman(ham, "arka", None, ornek=80, **ek)
        if secili == {"arka"}:
            return
        t.temizle()
        _sacak_veri.clear()
        t.kamera()

    isiklar()
    ilmekler = {}
    if istenen(*[f"ip_{b}_{i}" for b in ("gogus", "bel", "ayak") for i in range(1, 5)]):
        S = sutun()
        for o in S:
            o.is_holdout = True
        # Her öbekte ikişer ikişer çaprazlanır: aralarından kralın paltosu görünür.
        olcu = {
            "gogus": [(338, 163, 16, 17, None), (334, 158, 18, -16, (0.55, 17, 0.42)), (310, 167, 20, 9, None), (307, 162, 20, -11, None)],
            "bel": [(270, 166, 22, -13, None), (266, 171, 22, 15, (-0.62, 17, 0.42)), (241, 169, 24, -10, None), (238, 163, 24, 11, None)],
            "ayak": [(208, 148, 31, 13, None), (204, 153, 32, -13, None), (180, 151, 35, 8, (0.45, 16, 0.44)), (177, 146, 36, -8, None)],
        }
        for b, liste in olcu.items():
            for i, (y, yari, sarkma, egim, bukum) in enumerate(liste, 1):
                ad = f"ip_{b}_{i}"
                if istenen(ad):
                    ilmekler[ad] = ilmek(ad, y, yari, sarkma, egim, bukum=bukum, tohum=i + len(b) * 3)
        for ad, o in ilmekler.items():
            t.katman(ham, ad, [o] + S, gizli=[q for q in ilmekler.values() if q is not o], ornek=64, olcek=1.25, **ek)
        for o in S + list(ilmekler.values()):
            bpy.data.objects.remove(o)

    if istenen("supurge", "supurge_teker", "supurge_anahtar", "supurge_torba", "supurge_goz", "supurge_biyik"):
        s = supurge()
        parca = {"supurge": "supurge", "supurge_teker": "teker", "supurge_anahtar": "anahtar", "supurge_torba": "torba", "supurge_goz": "goz", "supurge_biyik": "biyik"}
        hepsi = {ad: s[k] for ad, k in parca.items()}
        for ad, n in hepsi.items():
            # Gövde, oynayan parçaların gölgesini taşımaz; parçalar da gövdesiz, temiz ışıkta çizilir.
            t.katman(ham, ad, n, gizli=[o for a, l in hepsi.items() if a != ad for o in l], ornek=80, olcek=1.5, **ek)
        for i, p in enumerate(s["teker_yer"] + [tuple(q) for q in s["goz_yer"]]):
            w = s["dunya"](p)
            print("YER", ["teker_arka", "teker_on", "goz_yakin", "goz_uzak"][i], round(w.x / oran(w.y) * 100, 1), round((GOZ + (w.z - GOZ) / oran(w.y)) * 100, 1))
        for l in hepsi.values():
            for o in l:
                bpy.data.objects.remove(o)

    if istenen("yumak"):
        d = doseme_d(118)
        m = dn(442, 170, d)
        P = yumak_topu("yumak", (m.x, d, 0.75 * oran(d)), 0.75 * oran(d), 0.073 * oran(d), YUN(), altin=True, nf=900)
        t.katman(ham, "yumak", P, ornek=80, olcek=1.5, **ek)
        for o in P:
            bpy.data.objects.remove(o)

    if istenen("on"):
        P = on_plan()
        t.katman(ham, "on", P, ornek=80, **ek)


main()
