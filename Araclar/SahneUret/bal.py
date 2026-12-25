"""4. sahne: bal tuzağı (öğleden sonra çayırı, kovan, devrilmiş bal küpü, krala bulaşmış bal).

Yuvarlak, akışkan biçimler (bal, küp, gövde, arı) uzaklık alanıyla kurulur: parçalar birbirine yumuşak birleşir,
sonra ağa çevrilir. Her katman kendi boş sahnesinde kurulup çizilir.
"""
import math
import os
import random
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
import openvdb
from mathutils import Euler, Matrix, Vector

import takim as t

GOZ = 10.4        # kameranın yüksekliği (takim.kamera): izdüşüm hesabı için
ZEMIN = 1.20      # kralın bastığı yer (tuvalde y = 120)
KX = -1.10        # kralın ekseni


# ---------------------------------------------------------------- ölçü ve renk
def yer(cx, cy, d=0.0):
    """Tuvaldeki (cx, cy) noktasının (birim: 100 tuval) d derinliğindeki dünya karşılığı."""
    k = (t.UZAKLIK + d) / t.UZAKLIK
    return (cx * k, d, GOZ - (GOZ - cy) * k)


def renk(onalti):
    """#rrggbb -> doğrusal renk."""
    c = [int(onalti[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)


def egri(noktalar, adim=8):
    """Noktalardan geçen yumuşak eğri (Catmull-Rom); her noktada istenen kadar değer taşınabilir."""
    p = [np.array(n, float) for n in noktalar]
    p = [2 * p[0] - p[1]] + p + [2 * p[-1] - p[-2]]
    cikti = []
    for i in range(1, len(p) - 2):
        for j in range(adim):
            u = j / adim
            cikti.append(0.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * u + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * u * u
                                + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * u ** 3))
    cikti.append(p[-2])
    return cikti


# ---------------------------------------------------------------- uzaklık alanı
class Hacim:
    """Yumuşak birleşen biçimler: her parça uzaklık alanına eklenir, sonunda tek ağ çıkar."""

    def __init__(s, alt, ust, h=0.02):
        s.alt, s.h = np.array(alt, float), h
        s.n = [int(math.ceil((u - a) / h)) + 1 for a, u in zip(alt, ust)]
        s.eksen = [(a + np.arange(n) * h).astype(np.float32) for a, n in zip(alt, s.n)]
        s.d = np.full(s.n, 50.0, np.float32)

    def _bolge(s, lo, hi, pay):
        dil = []
        for i in range(3):
            a = max(0, int((lo[i] - pay - s.alt[i]) / s.h))
            b = min(s.n[i], int((hi[i] + pay - s.alt[i]) / s.h) + 2)
            dil.append(slice(a, max(a, b)))
        dil = tuple(dil)
        X, Y, Z = np.meshgrid(s.eksen[0][dil[0]], s.eksen[1][dil[1]], s.eksen[2][dil[2]], indexing="ij")
        return dil, X, Y, Z

    def kat(s, dil, d2, k, cikar=False):
        a = s.d[dil]
        if cikar:
            h = np.maximum(k - np.abs(-d2 - a), 0) / max(k, 1e-6)
            s.d[dil] = np.maximum(a, -d2) + h * h * k * 0.25
        else:
            h = np.maximum(k - np.abs(a - d2), 0) / max(k, 1e-6)
            s.d[dil] = np.minimum(a, d2) - h * h * k * 0.25

    def zincir(s, noktalar, k=0.08, cikar=False, adim=6):
        """noktalar: (x, y, z, yarıçap) listesi; içinden geçen yumuşak, kalınlığı değişen boru."""
        p = np.array(egri(noktalar, adim) if len(noktalar) > 2 and adim > 1 else noktalar, np.float32)
        r = p[:, 3].max()
        dil, X, Y, Z = s._bolge(p[:, :3].min(0) - r, p[:, :3].max(0) + r, k + 3 * s.h)
        if X.size == 0:
            return
        d2 = np.full(X.shape, 50.0, np.float32)
        pay = k + 4 * s.h
        for a, b in zip(p[:-1], p[1:]):
            # Her parça yalnız kendi çevresinde hesaplanır (uzun damarlarda çok daha hızlı).
            rr = max(a[3], b[3]) + pay
            ic = tuple(slice(max(0, int((min(a[i], b[i]) - rr - s.eksen[i][dil[i].start]) / s.h)), max(0, int((max(a[i], b[i]) + rr - s.eksen[i][dil[i].start]) / s.h) + 2)) for i in range(3))
            x, y, z = X[ic], Y[ic], Z[ic]
            if x.size == 0:
                continue
            v = b[:3] - a[:3]
            u = np.clip(((x - a[0]) * v[0] + (y - a[1]) * v[1] + (z - a[2]) * v[2]) / max(float(v @ v), 1e-9), 0, 1)
            m = np.sqrt((x - a[0] - u * v[0]) ** 2 + (y - a[1] - u * v[1]) ** 2 + (z - a[2] - u * v[2]) ** 2) - (a[3] + (b[3] - a[3]) * u)
            d2[ic] = np.minimum(d2[ic], m)
        s.kat(dil, d2, k, cikar)

    def elips(s, m, r, k=0.08, don=(0, 0, 0), cikar=False):
        r = [r] * 3 if np.isscalar(r) else list(r)
        b = max(r)
        dil, X, Y, Z = s._bolge([c - b for c in m], [c + b for c in m], k + 3 * s.h)
        if X.size == 0:
            return
        M = np.array(Euler(don).to_matrix().transposed(), np.float32)
        q = np.stack([X - m[0], Y - m[1], Z - m[2]])
        q = np.tensordot(M, q, 1)
        rr = np.array(r, np.float32)[:, None, None, None]
        k0 = np.sqrt(((q / rr) ** 2).sum(0))
        k1 = np.sqrt(((q / rr ** 2) ** 2).sum(0))
        s.kat(dil, k0 * (k0 - 1) / np.maximum(k1, 1e-6), k, cikar)

    def islev(s, lo, hi, f, k=0.05, cikar=False):
        dil, X, Y, Z = s._bolge(lo, hi, k + 3 * s.h)
        s.kat(dil, f(X, Y, Z).astype(np.float32), k, cikar)

    def dalga(s, guc, boy, tohum=0, esnet=(1, 1, 1)):
        X, Y, Z = np.meshgrid(*s.eksen, indexing="ij")
        s.d += guc * gurultu(X * esnet[0], Y * esnet[1], Z * esnet[2], boy, tohum)

    def ag(s, ad, mat, yumusat=4, renkci=None):
        g = openvdb.FloatGrid(1.0)
        g.copyFromArray(np.clip(s.d, -1, 1))
        p, q = g.convertToQuads(0.0)
        p = np.asarray(p) * s.h + s.alt
        q = np.asarray(q)
        # Yüzler dışa baksın (işaretli hacim eksi çıkarsa ters çevrilir).
        if (p[q[:, 0]] * np.cross(p[q[:, 1]] - p[q[:, 0]], p[q[:, 2]] - p[q[:, 0]])).sum() < 0:
            q = q[:, ::-1]
        o = agdan(ad, p, q, mat, None if renkci is None else np.hstack([renkci(p), np.ones((len(p), 1))]))
        if yumusat:
            m = o.modifiers.new("yumusat", "SMOOTH")
            m.factor, m.iterations = 0.5, yumusat
        return o


def gurultu(X, Y, Z, boy, tohum=0):
    """-1..1 arası yumuşak gürültü."""
    g = np.random.default_rng(tohum).uniform(-1, 1, (32, 32, 32)).astype(np.float32)
    a = [np.asarray(v, np.float32) / boy + 100 for v in (X, Y, Z)]
    i = [np.floor(v).astype(np.int32) for v in a]
    f = [v - j for v, j in zip(a, i)]
    f = [v * v * (3 - 2 * v) for v in f]
    top = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[0] if dx else 1 - f[0]) * (f[1] if dy else 1 - f[1]) * (f[2] if dz else 1 - f[2])
                top = top + w * g[(i[0] + dx) & 31, (i[1] + dy) & 31, (i[2] + dz) & 31]
    return top


def agdan(ad, noktalar, yuzler, mat, renkler=None, duz=False):
    """numpy dizilerinden ağ. renkler verilirse nokta rengi ("Col") olur."""
    noktalar, yuzler = np.asarray(noktalar, np.float32), np.asarray(yuzler, np.int32)
    m = bpy.data.meshes.new(ad)
    kose = yuzler.shape[1]
    m.vertices.add(len(noktalar))
    m.vertices.foreach_set("co", noktalar.ravel())
    m.loops.add(yuzler.size)
    m.loops.foreach_set("vertex_index", yuzler.ravel())
    m.polygons.add(len(yuzler))
    m.polygons.foreach_set("loop_start", np.arange(0, yuzler.size, kose, dtype=np.int32))
    m.update(calc_edges=True)
    m.validate()
    m.polygons.foreach_set("use_smooth", np.full(len(m.polygons), not duz))
    if renkler is not None:
        a = m.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        a.data.foreach_set("color", np.asarray(renkler, np.float32).ravel())
    return t._nesne(ad, m, mat)


# ---------------------------------------------------------------- malzemeler
class Agac:
    """Kısa düğüm yazımı."""

    def __init__(s, ad):
        s.m = bpy.data.materials.new(ad)
        s.m.use_nodes = True
        s.a = s.m.node_tree
        s.a.nodes.clear()

    def d(s, tur, girdi=None, **ayar):
        n = s.a.nodes.new("ShaderNode" + tur)
        for k, v in ayar.items():
            setattr(n, k, v)
        for k, v in (girdi or {}).items():
            g = n.inputs[k]
            if isinstance(v, bpy.types.NodeSocket):
                s.a.links.new(v, g)
            else:
                g.default_value = (*v, 1) if isinstance(v, tuple) and len(v) == 3 and g.type == "RGBA" else v
        return n

    def rampa(s, giris, duraklar, yumusak=True):
        n = s.d("ValToRGB", {0: giris})
        r = n.color_ramp
        r.interpolation = "EASE" if yumusak else "LINEAR"
        while len(r.elements) < len(duraklar):
            r.elements.new(0.5)
        for e, (p, c) in zip(r.elements, duraklar):
            e.position = p
            e.color = (*c, 1) if len(c) == 3 else c
        return n.outputs[0]

    def kar(s, oran, a, b, tur="MIX"):
        n = s.d("Mix", data_type="RGBA", blend_type=tur, clamp_result=False)
        for i, v in ((0, oran), (6, a), (7, b)):
            if isinstance(v, bpy.types.NodeSocket):
                s.a.links.new(v, n.inputs[i])
            else:
                n.inputs[i].default_value = (*v, 1) if isinstance(v, tuple) and len(v) == 3 else v
        return n.outputs[2]

    def islem(s, tur, a, b=0.0, c=0.0):
        return s.d("Math", {0: a, 1: b, 2: c}, operation=tur).outputs[0]

    def aralik(s, deger, a0, a1, b0=0.0, b1=1.0):
        return s.d("MapRange", {"Value": deger, "From Min": a0, "From Max": a1, "To Min": b0, "To Max": b1},
                   interpolation_type="SMOOTHSTEP").outputs[0]

    def yon(s, vektor):
        """Yüzeyin verilen yöne ne kadar baktığı (-1..1)."""
        v = Vector(vektor).normalized()
        g = s.d("NewGeometry")
        return s.d("VectorMath", {0: g.outputs["Normal"], 1: tuple(v)}, operation="DOT_PRODUCT").outputs["Value"]

    def bitir(s, golge):
        s.d("OutputMaterial", {0: golge})
        return s.m


def _var(ad):
    return bpy.data.materials.get(ad)


def BAL(yassi=False):
    """Tahtadaki bal: parlak kehribar. Alta bakan yüzler ışığı geçirmiş gibi sarı, kenarlar koyu turuncu.

    yassi: yere yayılan balda üst yüz hep yan göründüğü için kenar koyuluğu daha geç başlar.
    """
    ad = "bal_yassi" if yassi else "bal"
    if _var(ad):
        return _var(ad)
    a = Agac(ad)
    bak = a.d("LayerWeight", {"Blend": 0.5}).outputs["Facing"]
    ince = a.d("AmbientOcclusion", {"Distance": 0.34}, inside=True, samples=8).outputs["AO"]
    ince = a.aralik(ince, 0.05, 0.75, 1.0, 0.0)
    kalin = a.aralik(a.d("AmbientOcclusion", {"Distance": 0.75}, inside=True, samples=8).outputs["AO"], 0.10, 0.60)
    # Işık üstten girer, içeride kırılıp alt sağ kenarda toplanır: parlamanın altı koyu kehribar, alt kenarın hemen içi parlak sarı.
    dik = a.aralik(a.yon((0.32, -0.30, -0.90)), -0.80, 0.80)
    r = a.rampa(dik, [(0.0, renk("#e8a23c")), (0.20, renk("#cc7410")), (0.45, renk("#dc8a14")), (0.70, renk("#eca220")), (0.94, renk("#f6b82c"))])
    # Balın içindeki yoğunluk farkı.
    lk = a.d("TexNoise", {"Vector": a.d("NewGeometry").outputs["Position"], "Scale": 0.9 if yassi else 1.9, "Detail": 1.5}).outputs[0]
    r = a.kar(a.aralik(lk, 0.44, 0.66, 0.0, 0.70 if yassi else 0.50), r, renk("#c4640c"))
    r = a.kar(a.islem("MULTIPLY", kalin, a.aralik(dik, 0.45, 0.85, 0.50, 0.0)), r, renk("#b85a0a"))
    r = a.kar(a.islem("MULTIPLY", ince, 0.30), r, renk("#f8bc34"))
    sar = a.islem("MULTIPLY", a.aralik(dik, 0.62, 0.92), a.islem("MULTIPLY", a.aralik(bak, 0.10, 0.34), a.aralik(bak, 0.50, 0.68, 1.0, 0.0)))
    r = a.kar(sar, r, renk("#ffe45c"))
    if yassi:
        r = a.kar(a.aralik(bak, 0.74, 0.97, 0.0, 0.90), r, renk("#a04c0a"))
    else:
        r = a.kar(a.aralik(bak, 0.46, 0.78, 0.0, 0.92), r, renk("#a24a0a"))
        r = a.kar(a.aralik(bak, 0.84, 0.97, 0.0, 0.75), r, renk("#e2a062"))
    # Üst üste binen dilimlerin arası koyu çizgi.
    ao = a.d("AmbientOcclusion", {"Distance": 0.15}, samples=8).outputs["AO"]
    r = a.kar(a.aralik(ao, 0.35, 0.90, 0.95, 0.0), r, renk("#8a3e08"))
    # Rengin çoğu balın kendi içinden gelir; güneş yalnız hafif gölge ekler.
    b = a.d("BsdfPrincipled", {"Base Color": a.kar(1.0, r, (0.30, 0.30, 0.28), "MULTIPLY"), "Roughness": 0.35, "IOR": 1.45, "Coat Weight": 0.8, "Coat Roughness": 0.03,
                               "Emission Color": r, "Emission Strength": 0.60})
    # İnce yerlerden arkası hafifçe seçilir.
    gecir = a.d("BsdfTransparent", {"Color": (1.0, 0.80, 0.45)})
    oran = a.islem("MULTIPLY", ince, a.aralik(bak, 0.12, 0.50, 0.34, 0.0))
    return a.bitir(a.d("MixShader", {0: oran, 1: b.outputs[0], 2: gecir.outputs[0]}).outputs[0])


# ---------------------------------------------------------------- ışık
def dunya(ust, orta, alt, guc=1.0):
    """Yukarıdan aşağıya renk değiştiren ortam (parlak yüzeylere yansır)."""
    w = bpy.data.worlds.new("dunya")
    bpy.context.scene.world = w
    w.use_nodes = True
    n, l = w.node_tree.nodes, w.node_tree.links
    n.clear()
    k = n.new("ShaderNodeTexCoord")
    ay = n.new("ShaderNodeSeparateXYZ")
    l.new(k.outputs["Generated"], ay.inputs[0])
    r = n.new("ShaderNodeValToRGB")
    e = r.color_ramp.elements
    e.new(0.5)
    for x, (p, c) in zip(e, ((0.30, alt), (0.52, orta), (0.95, ust))):
        x.position, x.color = p, (*c, 1)
    ek = n.new("ShaderNodeMapRange")
    ek.inputs[1].default_value = -1
    l.new(ay.outputs[2], ek.inputs[0])
    l.new(ek.outputs[0], r.inputs[0])
    b = n.new("ShaderNodeBackground")
    b.inputs[1].default_value = guc
    l.new(r.outputs[0], b.inputs[0])
    c = n.new("ShaderNodeOutputWorld")
    l.new(b.outputs[0], c.inputs[0])


def gunes(yon, rnk, guc, aci=4):
    v = bpy.data.lights.new("gunes", "SUN")
    v.color, v.energy, v.angle = rnk, guc, math.radians(aci)
    o = bpy.data.objects.new("gunes", v)
    o.rotation_euler = Vector(yon).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)
    return o


def parlama(ad, bas, hedef, rnk, guc, en, boy, don=0.0):
    """Yalnız parlak yüzeylerde görünen pencere ışığı (dağınık ışık vermez)."""
    v = bpy.data.lights.new(ad, "AREA")
    v.shape, v.size, v.size_y = "RECTANGLE", en, boy
    v.color, v.energy = rnk, guc * math.pi * en * boy
    o = bpy.data.objects.new(ad, v)
    o.location = bas
    q = (Vector(hedef) - Vector(bas)).to_track_quat("-Z", "Y") @ Euler((0, 0, don)).to_quaternion()
    o.rotation_euler = q.to_euler()
    o.visible_diffuse = o.visible_transmission = False
    bpy.context.scene.collection.objects.link(o)
    return o


def yer_parlamasi(m):
    """Yere yayılan balın üst yüzünde görünen gök parlamaları."""
    x, y, z = m
    parlama("gok1", (x - 5.0, y + 12, z + 4.4), m, (1.0, 0.95, 0.80), 3.2, 3.4, 1.0, 0.1)
    parlama("gok2", (x + 3.5, y + 12, z + 5.6), m, (1.0, 0.92, 0.72), 2.2, 4.6, 0.8, -0.1)


def parca_isigi(m, guc=3.0):
    """Tek tek parçalar için ışık: sol üstte sıcak güneş, keskin kenarlı pencere parlaması; sağda soğuk dolgu."""
    x, y, z = m
    dunya(renk("#fff2e0"), renk("#e8d0a8"), renk("#5a5a22"), 0.30)
    gunes((0.55, 0.75, -0.95), (1.0, 0.90, 0.74), guc)
    parlama("pencere", (x - 3.0, y - 4.2, z + 4.0), m, (1.0, 0.98, 0.93), 62, 4.0, 1.5, 0.25)
    parlama("pencere2", (x + 3.6, y - 3.4, z + 2.4), m, (1.0, 0.95, 0.85), 9, 0.7, 2.2)
    t.alan_isik("dolgu", (x + 4.5, y - 3.0, z + 0.8), m, (0.80, 0.74, 1.0), 25 * guc, 2.5)
    t.kamera()


# ---------------------------------------------------------------- bal
def _govde(aci, cy, rx, ry, yc=0.35):
    """Kralın yuvarlak göbeği üzerinde bir nokta: aci 0 önde, ±90 yanlarda; cy tuval yüksekliği."""
    a = math.radians(aci)
    d = yc - ry * math.cos(a)
    x, _, z = yer(KX + rx * math.sin(a), cy, d)
    return x, d, z


def _kabarcik(o, sayi, tohum, bolge, r=(0.018, 0.045), esik=0.72):
    """Balın yüzündeki küçük hava kabarcıkları."""
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    e = o.evaluated_get(dg)
    rnd, c, dene = random.Random(tohum), [], 0
    goz = Vector((0, -t.UZAKLIK, GOZ))
    while len(c) < sayi and dene < 400:
        dene += 1
        hedef = Vector(yer(rnd.uniform(bolge[0], bolge[2]), rnd.uniform(bolge[1], bolge[3]), 0))
        ok, p, nor, _ = e.ray_cast(goz, (hedef - goz).normalized())
        if ok and nor.dot((goz - p).normalized()) > esik:
            y = rnd.uniform(*r)
            c.append(t.kure(f"kabarcik{len(c)}", y, p - nor * y * 0.35, BAL(), dilim=20))
    return c


def damla_zinciri(s, p, uzun, r=0.10, k=0.16, son=1.25):
    """Bir noktadan aşağı süzülen damla: boynu ince, ucu tombul, kökü geniş."""
    x, y, z = p
    s.zincir([(x, y + 0.05, z + 0.16, r * 1.5), (x, y, z, r * 1.1), (x + 0.01, y - 0.01, z - uzun * 0.5, r * 0.78),
              (x, y - 0.01, z - uzun, r * son)], k)


def bal_bel():
    s = Hacim((-3.4, -2.2, 1.0), (1.2, 1.0, 3.8), 0.018)
    sin = lambda d: math.sin(math.radians(d))
    aralik = range(-108, 109, 6)
    # Göbeği saran bal: ince üst kenar gövdeye yapışır, orta tombul, alt kenar dalgalı.
    s.zincir([(*_govde(a, 2.50 + 0.06 * sin(a * 3.2 + 60) + 0.24 * abs(sin(a)) ** 1.5, 1.10, 1.10), 0.115 + 0.02 * sin(a * 5)) for a in aralik], 0.10, adim=2)
    s.zincir([(*_govde(a, 2.35 + 0.05 * sin(a * 3.2 + 60) + 0.15 * abs(sin(a)) ** 1.5, 1.27, 1.20), 0.19 + 0.05 * sin(a * 3.1 + 70)) for a in aralik], 0.20, adim=2)
    s.zincir([(*_govde(a, 2.27 + 0.09 * sin(a * 4.3 + 20) + 0.05 * abs(sin(a)), 1.33, 1.22), 0.14 + 0.05 * sin(a * 4.3 + 200)) for a in aralik], 0.16, adim=2)
    for a, cy, u, r in ((-80, 2.22, 0.26, 0.135), (-46, 2.17, 0.07, 0.15), (-19, 2.18, 0.24, 0.135), (12, 2.20, 0.03, 0.14), (41, 2.18, 0.29, 0.145),
                        (64, 2.20, 0.05, 0.13), (90, 2.28, 0.16, 0.15)):
        damla_zinciri(s, _govde(a, cy, 1.33, 1.26), u, r)
    # Üstten akıp kabarıklığın üzerinde duran ikinci kat: kenarı koyu çizgi verir.
    for a, y0, y1, r in ((-63, 2.74, 2.34, 0.12), (-6, 2.56, 2.24, 0.115), (27, 2.60, 2.20, 0.13), (74, 2.80, 2.42, 0.11)):
        s.zincir([(*_govde(a - 9, y0, 1.18, 1.14), r * 1.5), (*_govde(a - 3, (y0 + y1) / 2 + 0.06, 1.48, 1.42), r * 0.95), (*_govde(a, y1, 1.56, 1.50), r * 1.25)], 0.012)
    o = s.ag("bal_bel", BAL())
    return [o] + _kabarcik(o, 9, 4, (-2.7, 2.2, 0.5, 2.75))


def bal_gogus():
    s = Hacim((-3.4, -2.2, 2.0), (1.2, 1.4, 4.6), 0.018)
    # İki omuzdan sarkıp göğüste birleşen kalın bal; kolları da yakalar.
    d = lambda x: 0.10 - 0.95 * math.sqrt(max(0.0, 1 - (x / 1.75) ** 2))
    n = lambda x, cy, r, ek=0.0: (*yer(KX + x, cy, d(x) - ek), r)
    s.zincir([n(-1.50, 3.20, 0.13), n(-1.28, 3.37, 0.20), n(-0.95, 3.36, 0.20), n(-0.62, 3.18, 0.17), n(-0.25, 3.04, 0.13), n(0.12, 3.00, 0.13),
              n(0.50, 3.08, 0.16), n(0.86, 3.30, 0.20), n(1.20, 3.42, 0.19), n(1.48, 3.28, 0.14)], 0.10)
    s.zincir([n(-1.38, 3.18, 0.15), n(-1.0, 3.10, 0.20), n(-0.6, 3.02, 0.14), n(-0.2, 2.96, 0.10)], 0.14)
    s.zincir([n(1.36, 3.22, 0.14), n(1.0, 3.16, 0.17), n(0.7, 3.04, 0.15), n(0.35, 2.97, 0.10)], 0.14)
    for x, cy, u, r in ((-1.42, 3.10, 0.20, 0.125), (-1.02, 3.02, 0.02, 0.14), (-0.60, 2.96, 0.17, 0.13), (0.05, 2.95, 0.02, 0.12),
                        (0.72, 2.95, 0.19, 0.135), (1.08, 3.06, 0.02, 0.13), (1.42, 3.12, 0.24, 0.12)):
        damla_zinciri(s, yer(KX + x, cy, d(x) - 0.05), u, r)
    for x, y0, y1, r in ((-1.10, 3.46, 3.14, 0.12), (-0.42, 3.10, 2.98, 0.08), (0.80, 3.38, 3.04, 0.11), (1.30, 3.44, 3.22, 0.09)):
        s.zincir([n(x - 0.10, y0, r * 1.5, 0.0), n(x - 0.02, (y0 + y1) / 2 + 0.03, r * 0.95, 0.17), n(x + 0.02, y1, r * 1.25, 0.20)], 0.012)
    o = s.ag("bal_gogus", BAL())
    return [o] + _kabarcik(o, 7, 9, (-2.7, 2.8, 0.5, 3.5))


def bal_ayak():
    s = Hacim((-3.3, -2.8, 0.2), (1.1, 1.2, 2.9), 0.018)
    n = lambda x, cy, r, d=-0.75: (*yer(KX + x, cy, d), r)
    # Yere yayılan etek: farklı uzunlukta yassı loblar.
    for x, cy, rx, ry, r in ((-1.24, 1.17, 0.34, 0.34, 0.12), (-0.80, 1.13, 0.46, 0.55, 0.14), (-0.30, 1.12, 0.42, 0.80, 0.15), (0.12, 1.14, 0.40, 0.62, 0.14),
                             (0.58, 1.12, 0.44, 0.84, 0.15), (0.98, 1.14, 0.38, 0.50, 0.13), (1.30, 1.18, 0.30, 0.32, 0.11)):
        s.elips(yer(KX + x, cy, -0.30), (rx, ry, r), 0.10)
    # İki bacağı saran, aşağı indikçe açılan bal; üzerinde kalın kıvrımlar.
    for m, ust, kivrim in ((-0.52, 1.72, ((-0.42, 0.13), (-0.10, 0.16), (0.24, 0.12))), (0.50, 1.68, ((-0.22, 0.12), (0.12, 0.16), (0.42, 0.13)))):
        s.zincir([n(m, ust, 0.17, -0.25), n(m, 1.46, 0.26, -0.30), n(m * 1.08, 1.24, 0.36, -0.30)], 0.16)
        for dx, r in kivrim:
            s.zincir([n(m + dx * 0.55, ust + 0.02, r * 0.9, -0.42), n(m + dx * 0.95, 1.46, r, -0.60), n(m + dx * 1.7, 1.25, r * 0.95, -0.88), n(m + dx * 2.2, 1.15, r * 0.45, -1.10)], 0.07)
    s.zincir([n(-0.45, 1.36, 0.14, -0.40), n(0, 1.26, 0.12, -0.45), n(0.45, 1.36, 0.14, -0.40)], 0.20)
    # Ayaklara yapışıp yukarı uzayan uçlar.
    for x0, x1, y0, cy, r in ((-0.78, -0.84, 1.52, 1.84, 0.09), (-0.46, -0.44, 1.66, 1.99, 0.13), (-0.02, -0.05, 1.28, 1.58, 0.10), (0.42, 0.36, 1.62, 1.92, 0.12), (0.72, 0.76, 1.50, 1.78, 0.09)):
        s.zincir([n(x0, y0, r * 1.7, -0.40), n(x0 * 0.6 + x1 * 0.4, y0 + (cy - y0) * 0.42, r * 0.80, -0.42), n(x1, cy - 0.08, r * 0.46, -0.42), n(x1, cy, r * 0.60, -0.42)], 0.16)
    o = s.ag("bal_ayak", BAL())
    return [o] + _kabarcik(o, 7, 3, (-2.5, 1.05, 0.3, 1.5))


def bal_birikinti():
    s = Hacim((-4.4, -2.4, 0.7), (2.4, 2.6, 1.9), 0.022)
    loblar = ((-1.1, 0.0, 1.50), (-2.3, 0.25, 1.10), (0.15, 0.2, 1.15), (-3.05, 0.1, 0.72), (0.95, -0.1, 0.70), (-1.9, -0.85, 0.72), (-0.3, -0.95, 0.66),
              (-1.0, 1.0, 0.72), (0.9, 0.62, 0.42), (-2.9, 0.75, 0.50), (-2.75, -0.62, 0.42), (0.55, -0.80, 0.36), (1.42, -0.02, 0.30))

    def levha(liste, z, r, dalga):
        def f(X, Y, Z):
            d2 = np.full(X.shape, 9.0, np.float32)
            for x, y, c in liste:
                b = np.sqrt((X - x) ** 2 + (Y - y) ** 2) - c
                h = np.maximum(0.35 - np.abs(d2 - b), 0) / 0.35
                d2 = np.minimum(d2, b) - h * h * 0.35 * 0.25
            q = d2 + r
            uz = np.sqrt((X - KX) ** 2 + (Y * 1.3) ** 2)
            tepe = Z - z - dalga * np.cos(uz * 7.5) * np.exp(-uz * 0.55) - 0.05 * gurultu(X, Y, Y * 0, 0.55, 5)
            return np.sqrt(np.maximum(q, 0) ** 2 + tepe ** 2) + np.minimum(q, 0) * 0.0 - r
        return f

    yer_parlamasi((KX, 0, 1.2))
    s.islev((-4.3, -2.3, 0.9), (2.3, 2.5, 1.6), levha(loblar, 1.13, 0.12, 0.02), 0.02)
    # Üstte, kralın çevresinde ikinci kat.
    s.islev((-3.6, -1.6, 1.0), (1.5, 1.6, 1.7), levha(((-1.1, 0.0, 1.05), (-1.95, 0.15, 0.62), (-0.2, 0.2, 0.62), (-1.6, -0.55, 0.42), (-0.55, -0.62, 0.40), (-2.45, -0.1, 0.30), (0.42, 0.0, 0.26)),
                                                      1.27, 0.10, 0.045), 0.03)
    o = s.ag("bal_birikinti", BAL(True), 6)
    return [o] + _kabarcik(o, 16, 21, (-3.8, 0.72, 1.6, 1.6), (0.03, 0.07), 0.2)


def damla():
    s = Hacim((-1.8, -0.7, 2.8), (-0.4, 0.7, 4.0), 0.012)
    s.zincir([(KX + 0.05, 0, 3.66, 0.015), (KX + 0.02, 0, 3.55, 0.05), (KX, 0, 3.38, 0.14), (KX, 0, 3.20, 0.235), (KX, 0, 3.17, 0.24)], 0.02)
    o = s.ag("damla", BAL(), 8)
    return [o] + _kabarcik(o, 3, 2, (-1.3, 3.0, -0.95, 3.3), (0.016, 0.028))


def donel(ad, profil, mat, dilim=128, renkci=None, adim=6):
    """Çömlek gibi: (yarıçap, yükseklik) profilini kendi ekseni çevresinde döndürür."""
    p = np.array(egri(profil, adim))
    n, m = len(p), dilim
    a = np.linspace(0, 2 * math.pi, m, endpoint=False)
    nok = np.stack([np.outer(np.maximum(p[:, 0], 1e-4), np.cos(a)), np.outer(np.maximum(p[:, 0], 1e-4), np.sin(a)), np.repeat(p[:, 1:2], m, 1)], -1).reshape(-1, 3)
    i, j = np.meshgrid(np.arange(n - 1), np.arange(m), indexing="ij")
    k = (j + 1) % m
    yuz = np.stack([i * m + j, (i + 1) * m + j, (i + 1) * m + k, i * m + k], -1).reshape(-1, 4)
    rk = None
    if renkci:
        rk = np.array([(*renkci(i // m, 2 * math.pi * (i % m) / m, p[i // m]), 1) for i in range(len(nok))])
    return agdan(ad, nok, yuz[:, ::-1], mat, rk)


def cerceve(m, on, ust):
    """Yerel eksenleri olan yer: z ekseni 'on' yönüne, y ekseni 'ust' yönüne bakar."""
    z = Vector(on).normalized()
    x = Vector(ust).cross(z).normalized()
    y = z.cross(x)
    return Matrix.Translation(Vector(m)) @ Matrix((x, y, z)).transposed().to_4x4()


def SIR(ad="sir"):
    """Sırlı çömlek: nokta rengini kullanır, cam gibi parlar."""
    if _var(ad):
        return _var(ad)
    a = Agac(ad)
    r = a.d("Attribute", attribute_name="Col").outputs["Color"]
    ao = a.d("AmbientOcclusion", {"Distance": 0.35}, samples=8).outputs["AO"]
    r = a.kar(a.aralik(ao, 0.2, 0.9, 0.55, 0.0), r, a.kar(1.0, r, (0.42, 0.22, 0.30), "MULTIPLY"))
    b = a.d("BsdfPrincipled", {"Base Color": r, "Roughness": 0.35, "Coat Weight": 0.9, "Coat Roughness": 0.05, "Subsurface Weight": 0.15,
                               "Subsurface Radius": (0.3, 0.2, 0.15), "Subsurface Scale": 0.3})
    return a.bitir(b.outputs[0])


def KURDELE(): return t.malzeme("kurdele", renk("#8a3fd0"), renk("#6a24ac"), puruz=0.45, kabart=0.05, kenar=0.35, kaplama=0.35)
def ALTIN(): return t.malzeme("altin_bal", (1.0, 0.60, 0.10), (0.92, 0.46, 0.05), puruz=0.25, metal=0.55, kabart=0.03, kenar=0.5, ao=0.6, kaplama=0.6)


def fiyonk(ad, cer, boy=1.0, kuyruk=1.0):
    """Tombul mor fiyonk (yerel: x sağ, y yukarı, z bakana)."""
    s = Hacim((-0.75, -0.70, -0.25), (0.75, 0.50, 0.35), 0.014)
    for y in (-1, 1):
        # Kulak: dışa doğru genişleyen halka; içi oyuk görünür.
        s.zincir([(y * 0.08, 0.0, 0.03, 0.08), (y * 0.28, 0.07, 0.04, 0.17), (y * 0.44, 0.10, 0.03, 0.17)], 0.03)
        s.elips((y * 0.47, 0.11, 0.20), (0.085, 0.13, 0.13), 0.05, (0, y * 0.5, 0), cikar=True)
        for dy in (-0.05, 0.05):
            s.zincir([(y * 0.12, dy * 0.6, 0.13, 0.014), (y * 0.27, 0.06 + dy * 1.3, 0.215, 0.008)], 0.04, cikar=True)
        s.zincir([(y * 0.07, -0.05, 0.0, 0.07), (y * 0.17, -0.26 * kuyruk, 0.02, 0.09), (y * 0.24, -0.50 * kuyruk, 0.0, 0.11)], 0.03)
        s.elips((y * 0.25, -0.50 * kuyruk - 0.13, 0.0), (0.055, 0.11, 0.2), 0.03, cikar=True)
    # Kumaş yassı dursun.
    s.elips((0, 0.01, 0.09), (0.115, 0.13, 0.12), 0.015)
    o = s.ag(ad, KURDELE(), 4)
    o.matrix_world = cer @ Matrix.Diagonal((boy, boy, boy * 0.8, 1))
    return o


def patik(ad, nokta, boy, mat, kalin=0.05):
    """Yüzeye oturan kabarık pati: nokta(u, v) -> (yer, normal, sağ yön)."""
    c = []
    for i, (u, v, rx, rz, d) in enumerate(((0, -0.16, 0.30, 0.235, 0), (-0.335, 0.10, 0.11, 0.15, 0.35), (-0.125, 0.30, 0.115, 0.165, 0.1), (0.125, 0.30, 0.115, 0.165, -0.1),
                                          (0.335, 0.10, 0.11, 0.15, -0.35))):
        p, nor, sag = nokta(u * boy, v * boy)
        o = t.kure(f"{ad}{i}", 1.0, (0, 0, 0), mat, dilim=32)
        o.matrix_world = cerceve(p, nor, Vector(nor).cross(Vector(sag))) @ Matrix.Rotation(d, 4, "Z") @ Matrix.Diagonal((rx * boy, rz * boy, kalin, 1))
        c.append(o)
    return c


def kup():
    d0 = 0.55
    eksen = Vector((0.80, -0.56, -0.17)).normalized()
    mer = Vector(yer(-3.98, 2.12, d0))
    # Yerel çerçeve: z ağız yönü, y yukarı.
    OL = 0.92
    M = cerceve(mer, eksen, (0, 0, 1)) @ Matrix.Scale(OL, 4)
    krem, mor, altin_r = renk("#fff0d2"), renk("#7a34c4"), renk("#f2b233")

    def boyama(_, aci, p):
        # Mor sır, krem gövdeye doğru dalga dalga akmış; aralarında ince altın çizgi.
        sinir = -0.52 + 0.09 * math.sin(aci * 7) + 0.05 * math.sin(aci * 11 + 1)
        u = p[1] - sinir
        c = [np.array(v) for v in (mor, altin_r, krem)]
        g1, g2 = np.clip(u / 0.02 + 0.5, 0, 1), np.clip((u - 0.055) / 0.02 + 0.5, 0, 1)
        return tuple((c[0] * (1 - g1) + c[1] * g1) * (1 - g2) + c[2] * g2)
    # Dış yüz, dudak, iç yüz tek profilde.
    dis = [(0.02, -1.06), (0.40, -1.06), (0.58, -1.00), (0.80, -0.72), (0.93, -0.30), (0.90, 0.12), (0.74, 0.48), (0.60, 0.66), (0.60, 0.78), (0.66, 0.88)]
    ic = [(0.66, 0.96), (0.58, 1.00), (0.52, 0.94), (0.50, 0.72), (0.64, 0.46), (0.80, 0.10), (0.82, -0.30), (0.60, -0.80), (0.02, -0.92)]
    govde = donel("kup_govde", dis + ic, SIR(), 288, boyama, 18)
    govde.matrix_world = M
    p = [govde]
    # Altın dudak halkası, boyunda kurdele, mor sır ile krem arasında altın çizgi.
    for ad, R, r, z, mt in (("dudak", 0.62, 0.075, 0.95, ALTIN()), ("bant", 0.605, 0.075, 0.70, KURDELE()), ("dip", 0.50, 0.06, -1.04, ALTIN())):
        o = t.halka("kup_" + ad, R, r, (0, 0, 0), mt)
        o.matrix_world = M @ Matrix.Translation((0, 0, z)) @ Matrix.Diagonal((1, 1, 1.25 if ad == "bant" else 1.0, 1))
        p.append(o)
    # Bakana dönük yüzün açısı (yerel x-y düzleminde).
    goz = (M.inverted().to_3x3() @ (Vector((0, -t.UZAKLIK, GOZ)) - mer)).normalized()
    fi = math.atan2(goz.y, goz.x)
    p.append(fiyonk("kup_fiyonk", M @ Matrix.Translation((0.66 * math.cos(fi + 0.12), 0.66 * math.sin(fi + 0.12), 0.70)) @ cerceve((0, 0, 0), (math.cos(fi + 0.12), math.sin(fi + 0.12), 0.25), (0, 0, 1)), 0.90, 0.62))
    yari = lambda z: float(np.interp(z, [-0.72, -0.30, 0.12, 0.48], [0.80, 0.93, 0.90, 0.74]))

    def yuzey(u, v):
        z = -0.05 + v
        a = fi - 0.30 + u / 0.92
        n = Vector((math.cos(a), math.sin(a), (z + 0.15) * 0.5)).normalized()
        q = Vector((yari(z) * math.cos(a), yari(z) * math.sin(a), z))
        return M @ q, M.to_3x3() @ n, M.to_3x3() @ Vector((-math.sin(a), math.cos(a), 0))
    p += patik("kup_pati", yuzey, 0.70, ALTIN(), 0.045)

    # Ağızdan akan bal: içeride göl, dudaktan taşma, yerde krala doğru dil.
    s = Hacim((-5.2, -2.2, 0.8), (-1.6, 1.6, 3.4), 0.018)
    ag = lambda x, y, z: tuple(M @ Vector((x, y, z)))
    s.zincir([(*ag(0, -0.30, 0.2), 0.30), (*ag(0, -0.30, 0.75), 0.27), (*ag(0, -0.36, 1.02), 0.24), (*ag(0.02, -0.60, 1.16), 0.21)], 0.1)
    a0 = ag(0.02, -0.60, 1.16)
    s.zincir([(*a0, 0.22), (a0[0] + 0.10, a0[1] - 0.06, 1.42, 0.24), (a0[0] + 0.28, a0[1] - 0.12, 1.24, 0.24), (a0[0] + 0.50, a0[1] - 0.10, 1.20, 0.17)], 0.14)
    s.zincir([(*ag(-0.38, -0.46, 0.92), 0.12), (*ag(-0.40, -0.60, 1.06), 0.115), (*ag(-0.38, -0.80, 1.02), 0.11)], 0.08)
    s.zincir([(*ag(0.36, -0.48, 0.92), 0.11), (*ag(0.38, -0.62, 1.05), 0.10), (*ag(0.36, -0.80, 1.02), 0.11)], 0.08)
    for dx, dy, rx, ry, r in ((0.05, -0.10, 0.46, 0.42, 0.13), (0.42, -0.22, 0.42, 0.34, 0.12), (0.72, 0.0, 0.30, 0.26, 0.10), (-0.25, -0.36, 0.34, 0.24, 0.10), (0.30, 0.22, 0.42, 0.26, 0.10)):
        s.elips((a0[0] + dx, a0[1] + dy, 1.20), (rx, ry, r), 0.12)
    s.d = np.maximum(s.d, 1.10 - s.eksen[2][None, None, :])     # yerin altına taşmasın
    o = s.ag("kup_bal", BAL())
    p.append(o)
    p += _kabarcik(o, 6, 8, (-3.6, 1.0, -2.4, 1.9))
    # İçteki karanlık yerine sıcak bal ışığı.
    t.nokta_isik("kup_ic", M @ Vector((0, 0.1, 0.25)), (1.0, 0.62, 0.20), 9, 0.2)

    # Yere düşmüş kedi kulaklı altın kapak, küpe yaslanır.
    K = cerceve((mer.x - 0.62, mer.y - 1.12, 1.60), (-0.10, -0.93, 0.30), (-0.16, 0.25, 1))
    kap = donel("kapak", [(0.02, 0.07), (0.22, 0.07), (0.29, 0.06), (0.32, 0.11), (0.38, 0.14), (0.44, 0.10), (0.45, 0.0), (0.42, -0.08), (0.30, -0.11), (0.02, -0.11)], ALTIN(), 96)
    kap.matrix_world = K
    s = Hacim((-0.7, 0.0, -0.3), (0.7, 0.9, 0.3), 0.012)
    ic = Hacim((-0.7, 0.0, -0.3), (0.7, 0.9, 0.3), 0.012)
    for y in (-1, 1):
        s.zincir([(y * 0.13, 0.36, 0, 0.07), (y * 0.40, 0.62, 0, 0.045), (y * 0.42, 0.16, 0, 0.07)], 0.02, adim=1)
        s.elips((y * 0.32, 0.38, 0), (0.12, 0.13, 0.055), 0.05)
        ic.elips((y * 0.335, 0.43, -0.045), (0.065, 0.085, 0.10), 0.02, (0, 0, -y * 0.6))
    p += [kap, s.ag("kapak_kulak", ALTIN()), ic.ag("kapak_kulak_ic", KURDELE())]
    p[-1].matrix_world = p[-2].matrix_world = K
    kg = patik("kapak_pati", lambda u, v: ((u, v - 0.01, 0.075), (0, 0, 1), (1, 0, 0)), 0.40, KURDELE(), 0.03)
    for o in kg:
        o.matrix_world = K @ o.matrix_world
    return p + kg


def kasik():
    """Yivli tahta bal kaşığı: ucu göle batmış, sapı sağa uzanır."""
    ahsap = t.malzeme("kasik_ahsap", renk("#d99a52"), renk("#a9652c"), puruz=0.5, damar=True, desen=1.6, kabart=0.2, kenar=0.5, kaplama=0.35)
    uc, son = Vector(yer(1.55, 1.16, -0.55)), Vector(yer(2.92, 1.66, -0.35))
    M = cerceve(uc, son - uc, (0, 0, 1))
    b = (son - uc).length
    p = []
    sap = donel("kasik_sap", [(0.02, 0.42), (0.10, 0.42), (0.10, 0.60), (0.08, 0.85), (0.085, b - 0.42), (0.125, b - 0.35), (0.085, b - 0.27), (0.12, b - 0.20), (0.02, b - 0.13)], ahsap, 48)
    p.append(sap)
    basl = [(0.02, -0.34)]
    for i in range(6):
        z, r = -0.30 + i * 0.135, 0.265 * math.sqrt(max(0.1, 1 - ((i - 2.4) / 3.6) ** 2))
        basl += [(0.12, z), (r * 0.92, z), (r, z + 0.035), (r * 0.92, z + 0.075), (0.12, z + 0.08)]
    basl += [(0.09, 0.50), (0.02, 0.52)]
    p.append(donel("kasik_bas", basl, ahsap, 64, adim=3))
    for o in p:
        o.matrix_world = M
    p += [t.kure("kasik_topuz", 0.14, M @ Vector((0, 0, b - 0.10)), ALTIN(), dilim=32), t.halka("kasik_bilezik", 0.11, 0.035, (0, 0, 0), ALTIN())]
    p[-1].matrix_world = M @ Matrix.Translation((0, 0, 0.50))
    s = Hacim((0.6, -1.4, 0.7), (2.8, 0.5, 2.2), 0.014)
    q = lambda x, y, z: tuple(M @ Vector((x, y, z)))
    for z, r in ((-0.22, 0.17), (0.02, 0.20), (0.24, 0.15)):
        s.zincir([(*q(-0.16, 0.13, z), r * 0.55), (*q(0.02, 0.19, z), r * 0.75), (*q(0.16, 0.08, z), r * 0.6), (*q(0.22, -0.10, z), r * 0.45)], 0.10)
    for z, u in ((-0.18, 0.20), (0.06, 0.28)):
        x, y, zz = q(0.16, 0.0, z)
        damla_zinciri(s, (x, y - 0.04, zz), u, 0.07, 0.08)
    for dx, dy, rx, ry in ((0.02, 0, 0.42, 0.30), (0.35, -0.12, 0.26, 0.18), (-0.30, -0.10, 0.24, 0.18)):
        s.elips((uc.x + dx, uc.y + dy, 1.14), (rx, ry, 0.09), 0.10)
    o = s.ag("kasik_bal", BAL())
    return p + [o]


# ---------------------------------------------------------------- kovan ve arılar
def BOYA(ad, puruz=0.6, kaplama=0.0, alt=0.0, ao_renk="#6a2c10", ao=0.7, uzak=0.25, isima=0.0):
    """Nokta rengiyle boyanan yüzey; köşelerde sıcak koyuluk."""
    if _var(ad):
        return _var(ad)
    a = Agac(ad)
    r = a.d("Attribute", attribute_name="Col").outputs["Color"]
    v = a.d("AmbientOcclusion", {"Distance": uzak}, samples=8).outputs["AO"]
    r = a.kar(a.aralik(v, 0.25, 0.95, ao, 0.0), r, a.kar(0.65, r, renk(ao_renk), "MULTIPLY"))
    b = a.d("BsdfPrincipled", {"Base Color": r, "Roughness": puruz, "Coat Weight": kaplama, "Coat Roughness": 0.06, "Subsurface Weight": alt,
                               "Subsurface Radius": (0.4, 0.25, 0.15), "Subsurface Scale": 0.25, "Emission Color": r, "Emission Strength": isima})
    return a.bitir(b.outputs[0])


def DUZ(ad, rnk, puruz=0.4, kaplama=0.0, isima=0.0):
    """Tek renkli küçük parça (göz, anten)."""
    if _var(ad):
        return _var(ad)
    a = Agac(ad)
    b = a.d("BsdfPrincipled", {"Base Color": rnk, "Roughness": puruz, "Coat Weight": kaplama, "Coat Roughness": 0.04, "Emission Color": rnk, "Emission Strength": isima})
    return a.bitir(b.outputs[0])


def saman_halka(ad, m, R, r, tohum, egim=0.0):
    """Örgü sepetin bir sırası: burulmuş saman demeti, aralıklı koyu bağlarla."""
    n, k = 420, 20
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    b = np.linspace(0, 2 * math.pi, k, endpoint=False)
    A, B = np.meshgrid(a, b, indexing="ij")
    bag = max(8, round(R * 16))
    faz = (A * bag / (2 * math.pi) + B * 0.16 + tohum * 0.37) % 1.0
    ip = np.exp(-((faz - 0.5) / 0.11) ** 2)
    lif = 0.5 + 0.5 * np.sin(B * 7 + A * 30 * R + tohum)
    rr = r * (1 + 0.05 * lif + 0.10 * ip - 0.07 * np.exp(-((np.abs(faz - 0.5) - 0.20) / 0.06) ** 2))
    x, y = (R + rr * np.cos(B)) * np.cos(A), (R + rr * np.cos(B)) * np.sin(A)
    z = rr * np.sin(B) + egim * np.cos(A)
    ren = np.array(renk("#e0a03a"))[None, None] * (1 - lif[..., None]) + np.array(renk("#f7cf6c"))[None, None] * lif[..., None]
    g = gurultu(A * 9 * R, B, A * 0 + tohum, 1.0, 7)[..., None] * 0.14 + 1.0
    ren = ren * g * (1 - ip[..., None]) + np.array(renk("#b0691c")) * ip[..., None]
    i, j = np.meshgrid(np.arange(n), np.arange(k), indexing="ij")
    i2, j2 = (i + 1) % n, (j + 1) % k
    yuz = np.stack([i * k + j, i2 * k + j, i2 * k + j2, i * k + j2], -1).reshape(-1, 4)
    return agdan(ad, np.stack([x + m[0], y + m[1], z + m[2]], -1).reshape(-1, 3), yuz, BOYA("saman", 0.62, 0.15, 0.1, "#7a3208", 0.9, 0.22),
                 np.concatenate([ren, np.ones((n, k, 1))], -1).reshape(-1, 4))


KOVAN = (3.90, 5.85)
DAL_BAG = (3.90, 7.62)      # kovan ipinin dala bağlandığı yer (sallanma ekseni)


def kovan():
    d0 = -0.4
    x, y, z = yer(*KOVAN, d0)
    p = []
    # Alttan üste sıralar.
    say, alt, boy = 9, -1.02, 2.02
    yaric = [0.80, 0.94, 1.00, 1.00, 0.95, 0.85, 0.70, 0.50, 0.26]
    for i, R in enumerate(yaric):
        p.append(saman_halka(f"sira{i}", (x, y, z + alt + 0.14 + i * (boy - 0.2) / (say - 1)), R - 0.06, 0.158, i))
    p.append(t.kure("tepe", 0.30, (x, y, z + 0.98), BOYA("saman"), olcek=(1, 1, 0.55)))
    p[-1].data.color_attributes.new("Col", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.tile([*renk("#e8ae48"), 1], len(p[-1].data.vertices)))
    # Yuvarlak kapı: ortası boş, içinden ılık ışık sızar.
    kap = Vector((x, y - 1.04, z - 0.10))
    K = cerceve(kap, (0, -1, 0.10), (0, 0, 1))
    a = Agac("kovan_ic")
    kr = a.d("TexCoord").outputs["Object"]
    yk = a.d("SeparateXYZ", {0: kr}).outputs[1]
    uz = a.d("VectorMath", {0: kr}, operation="LENGTH").outputs["Value"]
    rk = a.kar(a.aralik(yk, -0.30, 0.16, 0.85, 0.0), renk("#4a1e08"), renk("#d8801a"))
    rk = a.kar(a.aralik(uz, 0.16, 0.34, 0.0, 0.85), rk, renk("#5a260a"))
    ic = donel("kapi_ic", [(0.0, 0.0), (0.2, 0.0), (0.36, 0.0)], a.bitir(a.d("Emission", {0: rk, 1: 1.0}).outputs[0]), 64)
    ic.matrix_world = K @ Matrix.Translation((0, 0, 0.075))
    cer = donel("kapi_cerceve", [(0.30, -0.12), (0.30, 0.04), (0.345, 0.11), (0.42, 0.13), (0.485, 0.09), (0.50, 0.0), (0.49, -0.14)],
                t.malzeme("kovan_ahsap", renk("#b06a30"), renk("#7e4218"), puruz=0.55, desen=3, kabart=0.25, kenar=0.7, kaplama=0.3), 96)
    cer.matrix_world = K
    p += [ic, cer]
    # Konma tahtası.
    b = donel("konma", [(0.02, 0.05), (0.40, 0.05), (0.44, 0.0), (0.40, -0.05), (0.02, -0.05)], t.malzeme("kovan_ahsap", (0, 0, 0), (0, 0, 0)), 64)
    b.matrix_world = Matrix.Translation((x, y - 1.06, z - 0.62)) @ Matrix.Diagonal((0.95, 0.75, 1, 1))
    p.append(b)
    # Saman kedi kulakları.
    s = Hacim((x - 1.3, y - 0.6, z + 0.2), (x + 1.3, y + 0.6, z + 1.7), 0.016)
    e = Hacim((x - 1.3, y - 0.6, z + 0.2), (x + 1.3, y + 0.6, z + 1.7), 0.016)
    for q in (-1, 1):
        uc, i1, i2 = (x + q * 0.82, z + 1.27), (x + q * 0.34, z + 0.94), (x + q * 0.92, z + 0.62)
        s.zincir([(i1[0], y, i1[1], 0.13), (uc[0], y, uc[1], 0.075), (i2[0], y, i2[1], 0.13)], 0.03, adim=1)
        s.elips((x + q * 0.70, y, z + 0.80), (0.24, 0.11, 0.24), 0.10)
        s.elips((x + q * 0.74, y - 0.13, z + 0.86), (0.17, 0.075, 0.22), 0.05, (0, -q * 0.35, 0), cikar=True)
        e.elips((x + q * 0.74, y - 0.055, z + 0.86), (0.17, 0.075, 0.21), 0.02, (0, -q * 0.35, 0))

    def kulak(v):
        w = 0.5 + 0.5 * np.sin(v[:, 2] * 55 + 5 * np.sin(v[:, 0] * 5))
        return np.array(renk("#dd9c36")) * (1 - w[:, None]) + np.array(renk("#f6cd68")) * w[:, None]
    p += [s.ag("kovan_kulak", BOYA("saman"), 4, kulak), e.ag("kovan_kulak_ic", t.malzeme("kulak_ic", renk("#f3a08c"), renk("#e07f70"), puruz=0.7, kabart=0.05, ao=0.6))]
    # Tepeden süzülen bal: kalın örtü, dalgalı etek, birkaç uzun damla.
    s = Hacim((x - 1.4, y - 1.5, z - 0.2), (x + 1.4, y + 0.6, z + 1.5), 0.018)
    yr = lambda h: float(np.interp(h, [-0.7, -0.3, 0.1, 0.45, 0.75, 1.0], [1.08, 1.12, 1.06, 0.92, 0.68, 0.34]))
    s.elips((x, y, z + 0.98), (0.46, 0.46, 0.20), 0.1)
    for h, r in ((0.86, 0.13), (0.72, 0.12)):
        s.zincir([(x + yr(h) * math.sin(w), y - yr(h) * math.cos(w), z + h + 0.03 * math.sin(w * 6), r) for w in np.linspace(-1.75, 1.75, 16)], 0.14, adim=2)
    for ac, son, r in ((-72, 0.40, 0.125), (-44, 0.56, 0.12), (-16, 0.34, 0.135), (14, 0.60, 0.12), (40, 0.24, 0.135), (68, 0.50, 0.12)):
        w = math.radians(ac)
        yol = [h for h in (0.92, 0.76, 0.60, 0.46, 0.34) if h > son + 0.06] + [son]
        s.zincir([(x + yr(h) * math.sin(w), y - yr(h) * math.cos(w), z + h, r * (1.4 if h > 0.7 else 1.22 if h == son else 0.95)) for h in yol], 0.13)
    p.append(s.ag("kovan_bal", BAL()))
    s = Hacim((x - 0.5, kap.y - 0.7, z - 1.2), (x + 0.3, kap.y + 0.2, z - 0.3), 0.014)
    s.zincir([(x - 0.13, kap.y - 0.12, z - 0.46, 0.07), (x - 0.13, kap.y - 0.20, z - 0.55, 0.08), (x - 0.13, kap.y - 0.33, z - 0.58, 0.085), (x - 0.13, kap.y - 0.37, z - 0.70, 0.06), (x - 0.13, kap.y - 0.37, z - 0.80, 0.085)], 0.05)
    p.append(s.ag("konma_bal", BAL()))
    # Dala bağlayan ip ve kurdele.
    ip = t.malzeme("ip", renk("#e0b070"), renk("#a87434"), puruz=0.8, desen=9, kabart=0.5, kenar=0.4)
    ust = z + 1.10
    son = yer(DAL_BAG[0], DAL_BAG[1] - 0.06, d0 - 0.45)
    for q in (-1, 1):
        p.append(t.boru(f"aski{q}", [(x + q * 0.07, y - 0.02 * q, ust - 0.05), (x - q * 0.045, y - 0.10 + 0.03 * q, ust + 0.16), (x + q * 0.05, (y + son[1]) / 2, (ust + son[2]) / 2 + 0.05), (son[0] - q * 0.02, son[1], son[2])], 0.058, ip))
    p.append(t.kure("aski_dugum", 0.105, son, ip, olcek=(1.15, 0.9, 1)))
    p.append(fiyonk("kovan_fiyonk", cerceve((x, y - 0.26, ust + 0.06), (0, -1, 0.15), (0, 0, 1)), 0.62))
    return p


ARI = (2.6, 5.2)


def ari():
    x, _, z = yer(*ARI, 0)
    s = Hacim((x - 0.5, -0.5, z - 0.45), (x + 0.5, 0.5, z + 0.45), 0.008)
    s.elips((x + 0.10, 0, z - 0.03), (0.225, 0.21, 0.205), 0.03, (0, 0.15, 0))
    s.elips((x + 0.16, 0, z - 0.04), (0.185, 0.18, 0.175), 0.06)

    def govde(v):
        u = (v[:, 0] - x - 0.10) + 0.15 * (v[:, 2] - z) - 0.25 * v[:, 1] ** 2
        w = np.clip((np.cos((u + 0.015) * 2 * math.pi / 0.185) - 0.05) * 5, 0, 1)
        w = np.where(u > 0.20, 0, w)[:, None]
        return karis("#ff9a14", "#ffc522", (v[:, 2] - z) * 2.6 + 0.62) * (1 - w) + np.array(renk("#5c2e14")) * w
    tuy = BOYA("ari_boya", 0.45, 0.45, 0.15, "#c0601a", 0.45, 0.10, 0.38)
    p = [s.ag("ari_govde", tuy, 3, govde)]
    kc, kr = Vector((x - 0.13, -0.05, z + 0.05)), 0.185
    b = Hacim(kc - Vector((0.3, 0.3, 0.3)), kc + Vector((0.3, 0.3, 0.3)), 0.008)
    b.elips(kc, (kr, kr, kr * 0.95), 0.02)

    # Yüz: sola ve bize bakar; her parça kafanın yüzeyine oturur.
    def yuz(sag, ust, dis=0.0):
        a, e = math.radians(-36 + sag), math.radians(ust)
        n = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
        return kc + Vector((n.x * kr, n.y * kr, n.z * kr * 0.95)) + n * dis, n
    p.append(b.ag("ari_kafa", tuy, 3, lambda v: karis("#ffa21e", "#ffd340", (v[:, 2] - kc.z) * 3.0 + 0.62)))
    # Tüylü yaka.
    c = Hacim((x - 0.3, -0.45, z - 0.4), (x + 0.4, 0.45, z + 0.4), 0.008)
    for tur, (dx, R, r) in enumerate(((0.035, 0.150, 0.060), (-0.005, 0.135, 0.050))):
        for i in range(15):
            w = 2 * math.pi * (i + 0.5 * tur) / 15
            c.elips((x + dx, R * math.sin(w), z - 0.005 + R * math.cos(w)), (r * 1.05, r, r), 0.022)
    p.append(c.ag("ari_yaka", BOYA("ari_tuy", 0.9, 0, 0.3, "#b06a20", 0.6, 0.08, 0.2), 1, lambda v: np.tile(renk("#fff2cc"), (len(v), 1))))
    koyu, beyaz, pembe = DUZ("ari_koyu", renk("#4a2210"), 0.25, 0.7, 0.05), DUZ("ari_beyaz", (1, 1, 1), 0.3, 0, 0.7), DUZ("ari_pembe", renk("#ff8a72"), 0.7, 0, 0.35)

    def yapistir(ad, sag, ust, boy, mat, dis=0.0, don=0.0):
        q, n = yuz(sag, ust, dis)
        o = t.kure(ad, 1.0, (0, 0, 0), mat, dilim=32)
        o.matrix_world = cerceve(q, n, (0, 0, 1)) @ Matrix.Rotation(don, 4, "Z") @ Matrix.Diagonal((*boy, 1))
        return o
    for i, sag in enumerate((-34, 32)):
        p += [yapistir(f"ari_goz{i}", sag, 12, (0.062, 0.084, 0.026), koyu), yapistir(f"ari_isik{i}", sag - 5, 22, (0.031, 0.033, 0.012), beyaz, 0.020)]
    p += [yapistir("ari_yanak", 58, -20, (0.050, 0.036, 0.008), pembe), yapistir("ari_yanak2", -54, -20, (0.044, 0.034, 0.008), pembe)]
    p.append(t.boru("ari_agiz", [yuz(k, u, 0.002)[0] for k, u in ((-17, -14), (-9, -27), (1, -31), (11, -27), (19, -14))], 0.018, koyu))
    for i, (k, u) in enumerate(((-28, 58), (28, 60))):
        q, n = yuz(k, u)
        uc = q + n * 0.12 + Vector((-0.075 + 0.03 * i, 0, 0.05))
        p += [t.boru(f"ari_anten{i}", [q - n * 0.02, q + n * 0.085 + Vector((0.01, 0, 0.02)), uc], 0.021, koyu), t.kure(f"ari_anten_uc{i}", 0.046, uc, koyu, dilim=32)]
    for i, dx in enumerate((-0.03, 0.09, 0.20)):
        p.append(t.kure(f"ari_ayak{i}", 0.052, (x + dx, -0.09, z - 0.215 + 0.012 * i), koyu, olcek=(0.85, 0.9, 1.2), don=(0, 0.35, 0), dilim=32))
    return p


def ari_kanat():
    """İki saydam kanat; kökü alt ortada."""
    x, _, z = yer(ARI[0] + 0.10, ARI[1] + 0.40, 0)
    a = Agac("kanat")
    bak = a.d("LayerWeight", {"Blend": 0.5}).outputs["Facing"]
    kr = a.d("TexCoord").outputs["Object"]
    r = a.rampa(bak, [(0.0, renk("#d2ecff")), (0.45, renk("#e6f5ff")), (0.72, renk("#ffffff")), (0.95, renk("#7fb0ea"))])
    damar = a.d("Attribute", attribute_name="Col").outputs["Color"]
    r = a.kar(1.0, r, damar, "MULTIPLY")
    b = a.d("BsdfPrincipled", {"Base Color": r, "Roughness": 0.2, "Coat Weight": 1.0, "Coat Roughness": 0.05, "Emission Color": r, "Emission Strength": 0.45})
    al = a.aralik(bak, 0.08, 0.60, 0.50, 1.0)
    mat = a.bitir(a.d("MixShader", {0: al, 1: a.d("BsdfTransparent").outputs[0], 2: b.outputs[0]}).outputs[0])
    p = []
    for i, (ac, boy, en, dd) in enumerate(((-0.42, 0.40, 0.112, 0.02), (0.62, 0.38, 0.105, -0.03))):
        s = Hacim((-0.2, -0.06, -0.04), (0.2, 0.06, 0.50), 0.006)
        s.zincir([(0, 0, 0, 0.022), (0, 0, boy * 0.35, en * 0.70), (0, 0, boy * 0.68, en), (0, 0, boy * 0.76, en * 0.92)], 0.02)
        s.d = np.maximum(s.d, np.abs(np.meshgrid(*s.eksen, indexing="ij")[1]) - 0.020)

        def damarla(v, boy=boy):
            u = v[:, 0] / np.maximum(0.03, v[:, 2])
            w = np.exp(-(((np.abs(u) - 0.20) / 0.045) ** 2)) * (v[:, 2] < boy * 0.8) + np.exp(-((u / 0.03) ** 2)) * (v[:, 2] < boy * 0.7)
            w = np.clip(w, 0, 1)[:, None] * 0.6
            return (1 - w) + np.array(renk("#7fb2e6")) * w
        o = s.ag(f"kanat{i}", mat, 3, damarla)
        o.matrix_world = Matrix.Translation((x, dd, z - 0.2)) @ Matrix.Rotation(ac, 4, "Y")
        p.append(o)
    return p


def papatya_agi(ad, M, tohum=0, dilim=11, kat=2, ince=0.016):
    """Papatya: iki kat tombul taç yaprağı, altın göbek (yerel: z bakana)."""
    r = random.Random(tohum)
    beyaz = BOYA("papatya_beyaz", 0.55, 0.15, 0.25, "#8a7ab8", 0.65, 0.16, 0.10)
    p = []
    n, m = 18, 9
    U, V = np.meshgrid(np.linspace(0, 1, n) ** 0.8, np.linspace(-1, 1, m), indexing="ij")
    nok, yuz, ren, say = [], [], [], 0
    for q in range(kat):
        for i in range(dilim):
            a = 2 * math.pi * (i + 0.5 * q) / dilim + r.uniform(-0.05, 0.05)
            boy = (0.98 if q == 0 else 0.86) * r.uniform(0.94, 1.04)
            en = 0.185 * np.interp(U, [0, 0.25, 0.55, 0.78, 0.90, 0.97, 1.0], [0.42, 0.66, 0.95, 1.0, 0.82, 0.50, 0.14])
            X = 0.18 + U * (boy - 0.18)
            Y = V * en
            Z = 0.10 * q - 0.02 + 0.16 * U - (0.26 + r.uniform(-0.05, 0.06)) * U ** 2.4 - 0.07 * V ** 2 + 0.03 * np.cos(V * 3 * math.pi) * (1 - U * 0.4)
            c, s = math.cos(a), math.sin(a)
            nok.append(np.stack([X * c - Y * s, X * s + Y * c, Z], -1).reshape(-1, 3))
            f = np.clip(U * 1.7, 0, 1)[..., None]
            ren.append((np.array(renk("#ffe9a8")) * (1 - f) + np.array(renk("#f4f2f6")) * f).reshape(-1, 3))
            I, J = np.meshgrid(np.arange(n - 1), np.arange(m - 1), indexing="ij")
            yuz.append(np.stack([I * m + J, (I + 1) * m + J, (I + 1) * m + J + 1, I * m + J + 1], -1).reshape(-1, 4) + say)
            say += n * m
    rr = np.vstack(ren)
    o = agdan(ad + "_yaprak", np.vstack(nok), np.vstack(yuz), beyaz, np.hstack([rr, np.ones((len(rr), 1))]))
    k = o.modifiers.new("kalin", "SOLIDIFY")
    k.thickness = 0.035
    y = o.modifiers.new("yumusak", "SUBSURF")
    y.levels = y.render_levels = 1
    p.append(o)
    altin = BOYA("papatya_gobek", 0.5, 0.35, 0.2, "#a04a08", 0.8, 0.10, 0.12)
    s = Hacim((-0.4, -0.4, -0.1), (0.4, 0.4, 0.42), ince)
    s.elips((0, 0, 0.12), (0.30, 0.30, 0.17), 0.02)
    for i in range(60):
        rad, ac = 0.285 * math.sqrt((i + 0.5) / 60), i * 2.39996
        s.elips((rad * math.cos(ac), rad * math.sin(ac), 0.12 + 0.165 * math.sqrt(max(0, 1 - (rad / 0.30) ** 2))), 0.030, 0.012)
    p.append(s.ag(ad + "_gobek", altin, 1, lambda v: np.array(renk("#ffc526")) + (np.array(renk("#f08a12")) - np.array(renk("#ffc526"))) * np.clip((np.hypot(v[:, 0], v[:, 1]) / 0.30), 0, 1)[:, None] ** 3))
    for o in p:
        o.matrix_world = M
    return p


def papatya():
    M = cerceve(yer(-1.1, 5.0, 0), (-0.10, -1, 0.22), (0, 0, 1)) @ Matrix.Scale(0.41, 4)
    return papatya_agi("papatya", M, 3)


# ---------------------------------------------------------------- çayır
SIS = "#b2d6de"


def UZAK(ad, sis, ao=0.6, puruz=0.9, uzak=0.6, isima=0.10, dogal=0.0):
    """Uzaktaki şeyler: nokta rengi + havanın mavimsi sisi. dogal: yüzey yönü yerine verilen yumuşak yön ("Yon") payı."""
    if _var(ad):
        return _var(ad)
    a = Agac(ad)
    r = a.d("Attribute", attribute_name="Col").outputs["Color"]
    v = a.d("AmbientOcclusion", {"Distance": uzak}, samples=6).outputs["AO"]
    r = a.kar(a.aralik(v, 0.2, 0.95, ao, 0.0), r, a.kar(1.0, r, (0.30, 0.42, 0.62), "MULTIPLY"))
    b = a.d("BsdfPrincipled", {"Base Color": r, "Roughness": puruz, "Specular IOR Level": 0.15, "Emission Color": r, "Emission Strength": isima})
    if dogal:
        y = a.d("Attribute", attribute_name="Yon").outputs["Vector"]
        g = a.d("NewGeometry").outputs["Normal"]
        k = a.d("Mix", data_type="VECTOR")
        k.inputs[0].default_value = dogal
        a.a.links.new(g, k.inputs[4])
        a.a.links.new(y, k.inputs[5])
        n = a.d("VectorMath", {0: k.outputs[1]}, operation="NORMALIZE").outputs[0]
        a.a.links.new(n, b.inputs["Normal"])
    if sis <= 0:
        return a.bitir(b.outputs[0])
    e = a.d("Emission", {0: renk(SIS), 1: 1.0})
    return a.bitir(a.d("MixShader", {0: sis, 1: b.outputs[0], 2: e.outputs[0]}).outputs[0])


def yonlu(o, yonler):
    a = o.data.attributes.new("Yon", "FLOAT_VECTOR", "POINT")
    a.data.foreach_set("vector", np.asarray(yonler, np.float32).ravel())
    return o


def karis(a, b, u):
    """İki #renk arasında dizi olarak geçiş."""
    u = np.clip(np.asarray(u, float), 0, 1)[..., None]
    a = np.array(renk(a)) if isinstance(a, str) else a
    b = np.array(renk(b)) if isinstance(b, str) else b
    return a * (1 - u) + b * u


def yer_z(x, y):
    """Çayırın yüksekliği: kralın çevresi düz, yanlar ve ağacın dibi hafif yükselir, arkada aşağı döner."""
    x, y = np.asarray(x, float), np.asarray(y, float)
    dz = 1 - np.exp(-(np.abs((x - KX) / 3.6) ** 4 + np.abs(y / 2.2) ** 4))
    z = ZEMIN + dz * 0.13 * gurultu(x, y, y * 0, 2.6, 11)
    z = z + 0.45 * np.clip((np.abs(x) - 5.4) / 4, 0, 1) ** 1.4 + 0.30 * np.exp(-((x - 6.2) ** 2 + (y - 1.0) ** 2) / 3.2)
    return z + 0.10 * np.clip(y - 2, 0, 3) - 0.055 * np.clip(y - 6.2, 0, 9) ** 2


def cim_rengi(x, y):
    g = 0.5 + 0.5 * gurultu(x, y, y * 0, 1.9, 21) + 0.22 * gurultu(x, y, y * 0, 0.7, 22)
    r = karis("#4c8e34", "#84b440", g)
    # Kralın çevresinde güneş lekesi, ön köşelerde ve ağacın dibinde serin gölge.
    leke = np.exp(-(((x + 0.7) / 4.2) ** 2 + ((y - 0.6) / 2.8) ** 2))
    r = karis(r, "#b0c850", leke * 0.42)
    golge = np.clip((-y - 1.6) / 2.6, 0, 1) * 0.55 + 0.55 * np.exp(-((x - 6.4) ** 2 / 5 + (y - 0.6) ** 2 / 3))
    r = karis(r, "#2c7238", np.clip(golge, 0, 0.8))
    return karis(r, "#7cc06a", np.clip((y - 4.5) / 4.5, 0, 0.6))


ORTU = (3.05, 4.3)      # piknik örtüsünün ortası


def cayir(rnd):
    xs, ys = np.linspace(-11, 11, 300), np.linspace(-5.5, 11, 220)
    X, Y = np.meshgrid(xs, ys, indexing="ij")
    Z = yer_z(X, Y)
    i, j = np.meshgrid(np.arange(299), np.arange(219), indexing="ij")
    yuz = np.stack([i * 220 + j, (i + 1) * 220 + j, (i + 1) * 220 + j + 1, i * 220 + j + 1], -1).reshape(-1, 4)
    ren = np.concatenate([cim_rengi(X, Y) * 0.72, np.ones((*X.shape, 1))], -1).reshape(-1, 4)
    yer_ = yonlu(agdan("cayir", np.stack([X, Y, Z], -1).reshape(-1, 3), yuz, UZAK("cim", 0.0, 0.5, dogal=0.75), ren), np.tile((0, -0.18, 0.98), (X.size, 1)))
    # Öbek öbek tombul çimenler.
    N = 15000
    ox, oy = rnd.uniform(-9.5, 9.5, N), -4.6 + 12.6 * rnd.random(N) ** 1.25
    ok = gurultu(ox, oy, oy * 0, 0.8, 31) * 0.9 + rnd.random(N) > 0.30
    # Bal gölünün altı ile kralın önü daha seyrek ve kısa.
    ic = np.exp(-(((ox - KX) / 3.0) ** 4 + ((oy - 0.1) / 1.7) ** 4))
    ok &= rnd.random(N) > ic * 0.75
    ok &= ~((np.abs(ox - ORTU[0]) < 1.72) & (np.abs(oy - ORTU[1]) < 1.45))
    ox, oy, ic = ox[ok], oy[ok], ic[ok]
    T = 5
    n = len(ox) * T
    k = np.tile(np.linspace(-1, 1, T), len(ox)) + rnd.normal(0, 0.18, n)
    bx, by, ic = np.repeat(ox, T), np.repeat(oy, T), np.repeat(ic, T)
    boy = np.repeat(rnd.uniform(0.16, 0.34, len(ox)), T) * (1 - 0.28 * np.abs(k)) * (1 - 0.55 * ic) * (1 + 0.25 * np.clip(-by - 1.5, 0, 2))
    en = np.repeat(rnd.uniform(0.030, 0.048, len(ox)), T) * (1 + 0.2 * np.clip(-by - 1.5, 0, 2))
    x0, y0 = bx + k * 0.055, by + rnd.normal(0, 0.03, n)
    z0 = yer_z(x0, y0) - 0.03
    egx = k * 0.60 * boy + 0.10 * boy
    nok, col = [], []
    kr = cim_rengi(bx, by) * (1 + 0.13 * np.repeat(rnd.uniform(-1, 1, len(ox)), T))[:, None]
    for u, w in ((0, 1.0), (0.38, 1.05), (0.75, 0.72), (1.0, 0.10)):
        cx, cz = x0 + egx * u ** 1.7, z0 + boy * (u - 0.12 * u * u * np.abs(k))
        for q in (-1, 1):
            nok.append(np.stack([cx + q * en * w, y0 - 0.05 * u * boy, cz], -1))
            col.append(kr * (0.66 + 0.62 * u) + np.array([0.10, 0.09, 0.0]) * u ** 2)
    nok, col = np.stack(nok, 1), np.stack(col, 1)
    ta = np.arange(n)[:, None] * 8
    yuz = np.concatenate([ta + np.array([[2 * h, 2 * h + 1, 2 * h + 3, 2 * h + 2]]) for h in range(3)], 1).reshape(-1, 4)
    ren = np.concatenate([np.clip(col, 0, 1), np.ones((n, 8, 1))], -1).reshape(-1, 4)
    ot = yonlu(agdan("cimen", nok.reshape(-1, 3), yuz, UZAK("cimen", 0.0, 0.25, uzak=0.2, dogal=0.85, isima=0.14), ren), np.tile((-0.10, -0.25, 0.96), (n * 8, 1)))
    return [yer_, ot]


def tepe(ad, d, sirt, sis, acik, koyu, tohum, derin=6.0, yuk=2.6):
    """Uzaktaki yumuşak tepe: sirt, tuval noktalarından geçen sırt çizgisi."""
    sirt = np.array(egri(sirt, 12))
    u, v = np.linspace(-9.5, 9.5, 260), np.linspace(0, 1, 60)
    U, V = np.meshgrid(u, v, indexing="ij")
    C = np.interp(U, sirt[:, 0], sirt[:, 1]) - yuk * V ** 1.7
    Y = d - derin * V
    K = (t.UZAKLIK + Y) / t.UZAKLIK
    X, Z = U * K, GOZ - (GOZ - C) * K
    Z = Z + 0.16 * gurultu(X, Y * 0.6, Y * 0, 2.4, tohum) * np.clip(V * 6, 0, 1)
    g = 0.5 + 0.45 * gurultu(X, Y * 1.6, Y * 0, 2.8, tohum + 1) + 0.18 * gurultu(X, Y * 2, Y * 0, 0.9, tohum + 2)
    ren = np.concatenate([karis(koyu, acik, g), np.ones((*U.shape, 1))], -1).reshape(-1, 4)
    i, j = np.meshgrid(np.arange(259), np.arange(59), indexing="ij")
    yuz = np.stack([i * 60 + j, i * 60 + j + 1, (i + 1) * 60 + j + 1, (i + 1) * 60 + j], -1).reshape(-1, 4)
    return agdan(ad, np.stack([X, Y, Z], -1).reshape(-1, 3), yuz, UZAK(f"tepe{sis}", sis, 0.3), ren)


def cali_agi(ad, tohum, mat, acik, koyu, uzun=1.0):
    """Tombul ağaç/çalı öbeği (birim boy); uzaktan yumuşak top top görünür."""
    r = random.Random(tohum)
    s = Hacim((-1.3, -1.1, -0.35), (1.3, 1.1, 1.5 * uzun + 0.4), 0.05)
    for i in range(13):
        a, h = r.uniform(0, 6.28), r.random()
        R = 0.62 * math.sqrt(1 - 0.7 * h) * r.uniform(0.7, 1.1)
        s.elips((R * math.cos(a), R * math.sin(a) * 0.8, 0.25 + h * 0.85 * uzun), r.uniform(0.28, 0.42), 0.05)
    s.elips((0, 0, 0.45 * uzun), (0.6, 0.5, 0.55 * uzun), 0.05)
    s.dalga(0.05, 0.22, tohum)

    def rk(v):
        h = v[:, 2] / (1.2 * uzun) + 0.25 * -v[:, 0] + 0.3 * gurultu(v[:, 0], v[:, 1], v[:, 2], 0.3, tohum)
        return karis(koyu, acik, h)
    return s.ag(ad, mat, 1, rk)


def ornek(kaynak, ad, yer_, boy, don=0.0):
    o = bpy.data.objects.new(ad, kaynak.data)
    for m in kaynak.modifiers:
        if m.type == "SMOOTH":
            y = o.modifiers.new("yumusat", "SMOOTH")
            y.factor, y.iterations = m.factor, m.iterations
    bpy.context.scene.collection.objects.link(o)
    o.location, o.rotation_euler = yer_, (0, 0, don)
    o.scale = boy if hasattr(boy, "__len__") else (boy,) * 3
    return o


def gokyuzu():
    a = Agac("gok")
    p = a.d("NewGeometry").outputs["Position"]
    ay = a.d("SeparateXYZ", {0: p})
    k = (t.UZAKLIK + 60) / t.UZAKLIK
    # Dünya -> tuval.
    cx = a.islem("DIVIDE", ay.outputs[0], k)
    cy = a.islem("ADD", a.islem("DIVIDE", a.islem("SUBTRACT", ay.outputs[2], GOZ), k), GOZ)
    r = a.rampa(a.islem("DIVIDE", cy, 12.0), [(0.33, renk("#dcebe0")), (0.44, renk("#b2dcea")), (0.62, renk("#8ac2e6")), (0.82, renk("#68a8dc")), (1.0, renk("#5692ce"))], False)
    # Solda alçalan güneşin sıcaklığı.
    gx, gy = a.islem("DIVIDE", a.islem("ADD", cx, 7.6), 4.6), a.islem("DIVIDE", a.islem("SUBTRACT", cy, 6.6), 4.2)
    uz = a.islem("SQRT", a.islem("ADD", a.islem("MULTIPLY", gx, gx), a.islem("MULTIPLY", gy, gy)))
    r = a.kar(a.aralik(uz, 0.0, 1.25, 0.85, 0.0), r, renk("#fff0c0"))
    # Geniş, çok hafif ışık hüzmeleri.
    ac = a.islem("ARCTAN2", a.islem("SUBTRACT", cy, 13.4), a.islem("ADD", cx, 9.0))
    h = a.d("TexNoise", {"W": a.islem("MULTIPLY", ac, 5.5), "Detail": 0.0}, noise_dimensions="1D").outputs[0]
    r = a.kar(a.islem("MULTIPLY", a.aralik(h, 0.35, 0.80), a.aralik(cy, 5.0, 11.0, 0.02, 0.24)), r, renk("#fff6dc"))
    m = a.bitir(a.d("Emission", {0: r, 1: 1.0}).outputs[0])
    o = agdan("gok", [(-40, 60, -20), (40, 60, -20), (40, 60, 40), (-40, 60, 40)], [(0, 1, 2, 3)], m)
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    return o


def bulut(ad, cx, cy, en, tohum, d=45, soluk=0.0):
    """Tabanı düz, tepesi top top bulut."""
    r = random.Random(tohum)
    k = (t.UZAKLIK + d) / t.UZAKLIK
    s = Hacim((-1.25, -0.5, -0.25), (1.25, 0.5, 0.85), 0.018)
    for i in range(15):
        x = r.uniform(-0.95, 0.95)
        tav = (1 - (x / 1.05) ** 2)
        h = r.uniform(0.05, 0.52) * tav
        s.elips((x, r.uniform(-0.12, 0.12), h), r.uniform(0.13, 0.25) * (0.55 + 0.5 * tav), 0.05)
    s.elips((0, 0, 0.06), (1.0, 0.25, 0.13), 0.08)
    s.dalga(0.030, 0.11, tohum)
    s.d = np.maximum(s.d, -0.02 - s.eksen[2][None, None, :])
    a = Agac(ad)
    u = a.aralik(a.yon((-0.50, -0.35, 0.80)), -0.55, 0.85)
    c = a.rampa(u, [(0.0, renk("#b4cbea")), (0.32, renk("#dde8f4")), (0.62, renk("#f8f3ea")), (1.0, renk("#fffaf0"))])
    ke = a.d("LayerWeight", {"Blend": 0.5}).outputs["Facing"]
    al = a.islem("MULTIPLY", a.aralik(ke, 0.55, 1.0, 1.0, 0.0), 1 - soluk)
    m = a.bitir(a.d("MixShader", {0: al, 1: a.d("BsdfTransparent").outputs[0], 2: a.d("Emission", {0: c, 1: 0.98}).outputs[0]}).outputs[0])
    o = s.ag(ad, m, 6)
    x, y, z = yer(cx, cy, d)
    o.location, o.scale = (x, y, z), (en / 2 * k,) * 3
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    return o


def saray(cx, cy, d, boy):
    """Uzaktaki küçük kedi sarayı: krem kuleler, mor külahlar, altın toplar; ortadaki yapının çatısı iki kulaklı."""
    sis = 0.26
    m = {ad: UZAK("saray_" + ad, sis, 0.5, uzak=0.8, isima=0.12) for ad in ("a",)}["a"]
    K = Matrix.Translation(yer(cx, cy, d)) @ Matrix.Scale(boy * (t.UZAKLIK + d) / t.UZAKLIK, 4)
    p = []

    def renkle(o, c):
        n = len(o.data.vertices)
        o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.tile([*renk(c), 1], n))
        o.matrix_world = K @ o.matrix_basis
        p.append(o)
        return o
    def kule(x, y, r, h, kul, tas="#f3dcb4"):
        renkle(t.silindir("kule", r, h, (x, y, h / 2), m, pah=0.0, kenar=28), tas)
        renkle(t.silindir("kule_ag", r * 1.22, 0.06, (x, y, h), m, pah=0.012, kenar=28), "#ffeccb")
        renkle(donel("kulah", [(r * 1.32, h + 0.02), (r * 1.0, h + kul * 0.22), (r * 0.52, h + kul * 0.60), (r * 0.12, h + kul * 0.95), (0.005, h + kul)], m, 32), "#7a3cc0").location = (x, y, 0)
        p[-1].matrix_world = K @ Matrix.Translation((x, y, 0))
        renkle(t.kure("kule_top", 0.035, (x, y, h + kul + 0.02), m, dilim=16), "#ffc83c")
        for i in range(max(1, int(h / 0.28))):
            renkle(t.kutu("kule_pen", (r * 0.42, 0.05, 0.11), (x - r * 0.1, y - r * 0.99, h - 0.14 - 0.28 * i), m, pah=0.02), "#7a6aa8")
    kule(-0.52, 0.0, 0.15, 0.74, 0.40)
    kule(0.52, 0.0, 0.15, 0.62, 0.36)
    kule(-0.24, 0.22, 0.13, 1.06, 0.42)
    kule(0.30, 0.25, 0.11, 0.92, 0.36)
    renkle(t.kutu("saray_govde", (0.86, 0.40, 0.58), (0, 0.02, 0.29), m, pah=0.02), "#f6e2be")
    renkle(t.kutu("saray_kat", (0.44, 0.34, 0.90), (0.02, 0.05, 0.45), m, pah=0.02), "#fbe9c8")
    for q in (-1, 1):
        renkle(t.cokgen("saray_kulak", [(-0.115, 0.0), (0.115, 0.0), (q * 0.055, 0.25)], 0.26, (0.02 + q * 0.12, 0.04, 0.90), m, pah=0.015) and _agla(bpy.context.scene.objects[-1]), "#8644cc")
    for i in range(7):
        renkle(t.kutu("saray_dis", (0.065, 0.06, 0.07), (-0.39 + i * 0.13, -0.17, 0.61), m, pah=0.012), "#ffeccb")
    renkle(t.kutu("saray_kapi", (0.17, 0.05, 0.22), (0.02, -0.18, 0.11), m, pah=0.03), "#8a5230")
    renkle(t.kure("saray_kemer", 0.085, (0.02, -0.18, 0.22), m, olcek=(1, 0.3, 1), dilim=20), "#8a5230")
    renkle(t.kure("saray_gul", 0.07, (0.02, -0.13, 0.70), m, olcek=(1, 0.3, 1), dilim=20), "#ffcf50")
    for q in (-1, 1):
        renkle(t.kutu("saray_pen", (0.07, 0.05, 0.13), (0.02 + q * 0.27, -0.19, 0.36), m, pah=0.02), "#7a6aa8")
    return p


def _agla(o):
    """Eğri nesneyi ağa çevirir (nokta rengi verilebilsin)."""
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    m = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    y = bpy.data.objects.new(o.name + "_ag", m)
    y.matrix_basis = o.matrix_basis.copy()
    bpy.context.scene.collection.objects.link(y)
    bpy.data.objects.remove(o)
    return y


def KABUK():
    if _var("kabuk"):
        return _var("kabuk")
    a = Agac("kabuk")
    r = a.d("Attribute", attribute_name="Col").outputs["Color"]
    v = a.d("AmbientOcclusion", {"Distance": 0.35}, samples=8).outputs["AO"]
    r = a.kar(a.aralik(v, 0.25, 0.95, 0.85, 0.0), r, renk("#4a2430"))
    nk = a.d("NewGeometry").outputs["Pointiness"]
    r = a.kar(a.aralik(nk, 0.51, 0.58, 0.0, 0.5), r, renk("#e0a468"))
    yos = a.islem("MULTIPLY", a.aralik(a.yon((-0.2, -0.1, 1)), 0.45, 0.85), a.aralik(a.d("TexNoise", {"Scale": 1.6, "Vector": a.d("NewGeometry").outputs["Position"]}).outputs[0], 0.45, 0.60))
    r = a.kar(a.islem("MULTIPLY", yos, 0.85), r, renk("#7fae38"))
    # Boyuna uzanan kabuk çatlakları.
    es = a.d("Mapping", {"Vector": a.d("NewGeometry").outputs["Position"], "Scale": (3.4, 3.4, 0.75)}).outputs[0]
    ct = a.d("TexNoise", {"Vector": es, "Scale": 1.7, "Detail": 3.0, "Distortion": 0.6}).outputs[0]
    cz = a.aralik(a.islem("ABSOLUTE", a.islem("SUBTRACT", ct, 0.5)), 0.0, 0.045, 0.0, 1.0)
    r = a.kar(a.islem("MULTIPLY", a.islem("SUBTRACT", 1.0, cz), 0.55), r, renk("#54302c"))
    kb = a.d("Bump", {"Height": cz, "Strength": 0.7, "Distance": 0.05}).outputs[0]
    b = a.d("BsdfPrincipled", {"Base Color": r, "Roughness": 0.8, "Specular IOR Level": 0.2, "Emission Color": r, "Emission Strength": 0.08, "Normal": kb})
    return a.bitir(b.outputs[0])


def agac(rnd):
    """Sağdaki yaşlı ağaç: burulan kalın damarlardan örülmüş gövde, yayılan kökler, kovanın asıldığı dal."""
    d0 = 1.0
    # Gövdenin ekseni (tuval) ve yarıçapı.
    eks = lambda h: (float(np.interp(h, [1, 2.5, 5, 7.5, 10, 13], [6.05, 5.98, 5.88, 5.92, 6.15, 6.5])), float(np.interp(h, [1, 1.7, 3, 6, 9, 13], [1.02, 0.86, 0.72, 0.66, 0.66, 0.55])))
    s = Hacim((1.4, -2.2, 0.6), (9.6, 3.2, 13.2), 0.036)
    n = 13
    for h0, h1 in zip(np.arange(1, 12.5, 0.8), np.arange(1.8, 13.3, 0.8)):
        (a0, r0), (a1, r1) = eks(h0), eks(h1)
        s.zincir([(*yer(a0, h0, d0), r0 * 0.82), (*yer(a1, h1, d0), r1 * 0.82)], 0.05, adim=1)
    for i in range(n):
        f = 2 * math.pi * i / n + rnd.uniform(-0.15, 0.15)
        kal = rnd.uniform(0.17, 0.27)
        yol = []
        for h in np.linspace(1.35, 13, 26):
            c, r = eks(h)
            w = f + 0.13 * h + 0.20 * math.sin(h * 0.9 + i * 1.7)
            x, y, z = yer(c, h, d0)
            yol.append((x + r * 0.88 * math.cos(w), y + r * 0.88 * math.sin(w), z, kal * (0.85 + 0.3 * math.sin(h * 1.3 + i * 2.1))))
        # Kök: aynı damar yerde dışa açılır.
        c, r = eks(1.3)
        x, y, _ = yer(c, 1.3, d0)
        w = f + 0.13 * 1.3
        uz = rnd.uniform(1.5, 2.1) if math.sin(w) < 0.3 else 1.3
        kx, ky = x + uz * math.cos(w), y + uz * 0.95 * math.sin(w)
        yol = [(kx + 0.35 * math.cos(w + 0.6), ky + 0.35 * math.sin(w + 0.6), float(yer_z(kx, ky)) - 0.14, 0.06), (kx, ky, float(yer_z(kx, ky)) + 0.02, kal * 0.62),
               (x + 1.18 * math.cos(w), y + 1.12 * math.sin(w), 1.62, kal * 0.95)] + yol[1:]
        s.zincir(yol, 0.05, adim=3)
    # Kovanın dalı: gövdeden sola, hafif yukarı kıvrılan üç damar.
    for i in range(4):
        yol = []
        for j, (cx, cy, r, d) in enumerate(((5.75, 6.75, 0.44, 0.6), (5.15, 7.30, 0.34, 0.1), (4.50, 7.60, 0.27, -0.15), (3.85, 7.68, 0.24, -0.28), (3.15, 7.80, 0.20, -0.25), (2.45, 8.12, 0.14, -0.1), (1.85, 8.62, 0.07, 0.1))):
            w = i * math.pi / 2 + j * 0.75
            x, y, z = yer(cx, cy, d)
            yol.append((x + 0.42 * r * math.cos(w) * 0.6, y + 0.55 * r * math.cos(w), z + 0.55 * r * math.sin(w), r * 0.72))
        s.zincir(yol, 0.05, adim=5)
    for yol in ([(4.35, 7.62, 0.15), (3.95, 8.15, 0.11), (3.75, 8.80, 0.06)], [(2.95, 7.86, 0.12), (2.55, 7.70, 0.08), (2.20, 7.78, 0.045)], [(5.9, 8.6, 0.32), (4.9, 9.5, 0.22), (3.9, 10.3, 0.12)]):
        s.zincir([(*yer(cx, cy, -0.05), r) for cx, cy, r in yol], 0.10, adim=5)
    # Kovuk ve üç pençe çiziği.
    q = yer(5.62, 4.55, 0.0)
    s.elips((q[0], q[1] + 0.28, q[2]), (0.27, 0.32, 0.36), 0.12, cikar=True)
    s.zincir([(q[0] + 0.36 * math.sin(w), q[1] + 0.14 + 0.05 * math.cos(w), q[2] + 0.46 * math.cos(w), 0.10) for w in np.linspace(0, 2 * math.pi, 14)], 0.05, adim=2)

    def rk(v):
        g = 0.5 + 0.5 * gurultu(v[:, 0] * 2.2, v[:, 1] * 2.2, v[:, 2] * 0.45, 0.5, 3) + 0.25 * gurultu(v[:, 0], v[:, 1], v[:, 2] * 0.4, 0.13, 4)
        c = karis("#6c4632", "#b07e50", g)
        c = karis(c, "#8a5a58", np.clip((v[:, 0] - 6.3) / 1.5, 0, 0.5))
        ic = ((v[:, 0] - q[0]) / 0.27) ** 2 + ((v[:, 2] - q[2]) / 0.36) ** 2
        return karis(c, "#4a2a2a", (ic < 0.9) * (v[:, 1] < 1.0) * 0.85)
    p = [s.ag("agac", KABUK(), 2, rk)]
    # Üç pençe çiziği: kabuğun üstünde açık renk, ucu incelen yaylar.
    bpy.context.view_layer.update()
    e = p[0].evaluated_get(bpy.context.evaluated_depsgraph_get())
    goz = Vector((0, -t.UZAKLIK, GOZ))
    for i in range(3):
        yol = []
        for u in np.linspace(0, 1, 7):
            h = Vector(yer(5.30 + i * 0.20 + 0.26 * u - 0.10 * u * u, 2.92 + 0.62 * u + 0.05 * i, 0))
            ok, n, nor, _ = e.ray_cast(goz, (h - goz).normalized())
            if ok:
                yol.append(tuple(n + nor * 0.004))
        if len(yol) > 3:
            r = [max(0.12, math.sin(math.pi * (0.08 + 0.84 * j / (len(yol) - 1)))) for j in range(len(yol))]
            p.append(t.boru(f"cizik{i}", yol, 0.042, DUZ("cizik", renk("#eab87c"), 0.8), yaricaplar=r))
    # Kovan ipinin dala dolanan sarımları.
    ip = t.malzeme("ip", renk("#e0b070"), renk("#a87434"), puruz=0.8, desen=9, kabart=0.5, kenar=0.4)
    for i in range(4):
        m = yer(DAL_BAG[0] - 0.17 + i * 0.115, DAL_BAG[1] + 0.05, -0.28)
        p.append(t.halka(f"sarim{i}", 0.34, 0.062, m, ip, don=(0.06 * (i % 2), math.radians(90), 0.10 - 0.05 * i)))
    return p


def yaprak_agi(ad, obekler, rnd, mat, acik, orta, koyu, boy=(0.30, 0.46), sik=95):
    """Yaprak öbekleri: her öbek kürenin yüzeyine dağılmış tombul, ortadan kırık yapraklar. obekler: (x, y, z, yarıçap)."""
    # Birim yaprak: 5 x 3 ızgara, sivri olmayan uç.
    U = np.array([0, 0.18, 0.42, 0.68, 0.88, 1.0])
    W = np.array([0.06, 0.27, 0.37, 0.31, 0.17, 0.03])
    bir = np.array([[(w * q, u, -0.10 * abs(q) * 0 + 0.13 * w * abs(q) * 2 - 0.22 * u * u) for q in (-1, 0, 1)] for u, w in zip(U, W)]).reshape(-1, 3)
    yb = np.array([(3 * i + j, 3 * i + j + 1, 3 * i + j + 4, 3 * i + j + 3) for i in range(5) for j in range(2)])
    nok, yuz, ren, yon, say = [], [], [], [], 0
    for ox, oy, oz, R in obekler:
        n = int(sik * R * R) + 26
        g = rnd.normal(size=(n, 3))
        g[:, 1] = -np.abs(g[:, 1]) * 0.9 + 0.25 * np.abs(rnd.normal(size=n))
        g /= np.linalg.norm(g, axis=1)[:, None]
        rr = R * rnd.uniform(0.70, 1.04, n)
        m = np.array([ox, oy, oz]) + g * rr[:, None] * np.array([1, 0.8, 0.92])
        # Yaprak ekseni: dışa ve aşağı.
        e = g * 0.75 + np.array([0, -0.15, -0.55]) + rnd.normal(0, 0.35, (n, 3))
        e /= np.linalg.norm(e, axis=1)[:, None]
        nn = g * 0.8 + np.array([-0.2, -0.75, 0.45]) + rnd.normal(0, 0.28, (n, 3))
        x = np.cross(e, nn)
        x /= np.linalg.norm(x, axis=1)[:, None]
        nn = np.cross(x, e)
        b = rnd.uniform(*boy, n)
        P = m[:, None] + b[:, None, None] * (bir[None, :, 0:1] * x[:, None] + bir[None, :, 1:2] * e[:, None] + bir[None, :, 2:3] * nn[:, None])
        nok.append(P.reshape(-1, 3))
        yuz.append((yb[None] + np.arange(n)[:, None, None] * 18).reshape(-1, 4) + say)
        say += n * 18
        isik = np.clip(0.52 + 0.42 * (g @ np.array([-0.50, -0.25, 0.80])) + (rr / R - 0.9) * 0.9 + rnd.normal(0, 0.10, n), 0, 1)
        c = np.where(isik[:, None] < 0.5, karis(koyu, orta, isik * 2), karis(orta, acik, isik * 2 - 1))
        # Orta damar açık.
        dam = np.tile([0, 1, 0], 6)[None, :, None] * 0.16 + np.repeat(U, 3)[None, :, None] * 0.10
        ren.append(np.clip(c[:, None] * (0.94 + dam * 2.0), 0, 1).reshape(-1, 3))
        yon.append((g[:, None] * 0.7 + nn[:, None] * 0.5).repeat(18, 1).reshape(-1, 3))
    c = np.vstack(ren)
    o = yonlu(agdan(ad, np.vstack(nok), np.vstack(yuz), mat, np.hstack([c, np.ones((len(c), 1))])), np.vstack(yon))
    s = o.modifiers.new("yumusak", "SUBSURF")
    s.levels = s.render_levels = 1
    ic = []
    for i, (ox, oy, oz, R) in enumerate(obekler):
        k = t.kure(f"{ad}_ic{i}", R * 0.66, (ox, oy + R * 0.25, oz), mat, dilim=24)
        v = len(k.data.vertices)
        k.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.tile([*(np.array(renk(koyu)) * 0.95), 1], v))
        kk = np.empty(v * 3, np.float32)
        k.data.vertices.foreach_get("co", kk)
        yonlu(k, kk)
        ic.append(k)
    return [o] + ic


def YAPRAK(): return UZAK("yaprak", 0.0, 0.55, 0.55, 0.45, 0.16, 0.75)


def papatyalar(noktalar, rnd, ad="cp"):
    """Çayıra serpilmiş papatyalar: (x, y, boy, yükseklik); her biri biraz başka yöne bakar."""
    p, kal = [], []
    for i in range(3):
        kal.append(papatya_agi(f"{ad}_kalip{i}", Matrix.Translation((0, 200, 0)), 40 + i, dilim=10, kat=2, ince=0.034))
    for i, (x, y, b, h) in enumerate(noktalar):
        z = float(yer_z(x, y))
        kal_ = kal[i % 3]
        M = cerceve((x, y, z + h), (rnd.uniform(-0.45, 0.35), -0.72, rnd.uniform(0.45, 0.85)), (0, 0, 1)) @ Matrix.Rotation(rnd.uniform(0, 1), 4, "Z") @ Matrix.Scale(b, 4)
        for k in kal_:
            o = bpy.data.objects.new(f"{ad}{i}", k.data)
            for m in k.modifiers:
                if m.type == "SOLIDIFY":
                    o.modifiers.new("kalin", "SOLIDIFY").thickness = m.thickness
                elif m.type == "SUBSURF":
                    ys = o.modifiers.new("yumusak", "SUBSURF")
                    ys.levels = ys.render_levels = 1
            bpy.context.scene.collection.objects.link(o)
            o.matrix_world = M
            p.append(o)
        p.append(t.boru(f"{ad}_sap{i}", [(x + 0.03, y + 0.02, z - 0.02), (x - 0.02, y + 0.03, z + h * 0.5), (x, y + 0.03, z + h - 0.02)], 0.022, DUZ("sap", renk("#5f9f34"), 0.7)))
    return p


def piknik():
    """Kralın yarım kalan pikniği: tahtadaki kapitone mor örtü, altın şerit, balık kuyruğu görünen sepet."""
    m = Vector((*ORTU, 0))
    A = 0.16
    ca, sa = math.cos(A), math.sin(A)
    n = 90
    U, V = np.meshgrid(np.linspace(-1, 1, n), np.linspace(-1, 1, n), indexing="ij")
    X, Y = U * 1.62, V * 1.30
    kiv = 0.05 * np.sin(U * 6 + V * 2) * np.clip(np.maximum(np.abs(U), np.abs(V)) * 2 - 1, 0, 1)
    px, py = m.x + X * ca - Y * sa, m.y + X * sa + Y * ca
    dik = np.minimum(np.abs(((U + V) * 3.5) % 1 - 0.5), np.abs(((U - V) * 3.5) % 1 - 0.5)) * 2
    Z = yer_z(px, py) + 0.13 + kiv + 0.05 * np.clip(dik * 1.6, 0, 1) ** 0.6
    kare = (dik > 0.16)
    ren = karis("#4c1c86", "#8b45cf", np.clip(dik * 1.3, 0, 1))
    i, j = np.meshgrid(np.arange(n - 1), np.arange(n - 1), indexing="ij")
    yuz = np.stack([i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1], -1).reshape(-1, 4)
    p = [agdan("ortu", np.stack([px, py, Z], -1).reshape(-1, 3), yuz, BOYA("ortu", 0.7, 0.1, 0.0, "#5a2a80", 0.6, 0.3), np.concatenate([ren, np.ones((n, n, 1))], -1).reshape(-1, 4))]
    k = [(i, 0) for i in range(n)] + [(n - 1, j) for j in range(n)] + [(i, n - 1) for i in range(n - 1, -1, -1)] + [(0, j) for j in range(n - 1, -1, -1)]
    p.append(t.boru("ortu_serit", [(px[a, b], py[a, b], Z[a, b]) for a, b in k[::6]], 0.052, ALTIN(), 4, kapali=True))
    for a in range(-3, 4):
        for b in range(-3, 4):
            u, v = (a + b) / 7, (a - b) / 7
            ii, jj = int((u + 1) / 2 * (n - 1)), int((v + 1) / 2 * (n - 1))
            if 0 < ii < n and 0 < jj < n:
                p.append(t.kure("ortu_dugme", 0.034, (px[ii, jj], py[ii, jj], Z[ii, jj] + 0.01), ALTIN(), dilim=12))
    # Sepet
    sx, sy = m.x + 0.38, m.y + 0.15
    sz = float(yer_z(sx, sy)) + 0.22
    for i, R in enumerate((0.44, 0.50, 0.54, 0.57, 0.60)):
        o = saman_halka(f"sepet{i}", (0, 0, 0), R, 0.082, i + 20)
        o.matrix_world = Matrix.Translation((sx, sy, sz + 0.07 + i * 0.125)) @ Matrix.Diagonal((1.12, 0.85, 1, 1))
        p.append(o)
    dol = donel("sepet_dolu", [(0.02, 0.50), (0.40, 0.48), (0.52, 0.42)], KURDELE(), 48)
    dol.matrix_world = Matrix.Translation((sx, sy, sz)) @ Matrix.Diagonal((1.12, 0.85, 1, 1))
    p.append(dol)
    kulp = [(sx + 0.66 * math.cos(w), sy + 0.1, sz + 0.52 + 0.62 * math.sin(w)) for w in np.linspace(0, math.pi, 9)]
    p.append(t.boru("sepet_kulp", kulp, 0.055, t.malzeme("kovan_ahsap", renk("#b06a30"), renk("#7e4218"), puruz=0.55, desen=3, kabart=0.25, kenar=0.7, kaplama=0.3)))
    # Sepetten başını uzatan mavi balık (tahtadaki balık) ve somun.
    s = Hacim((-0.4, -0.35, -0.5), (0.4, 0.35, 0.6), 0.014)
    s.zincir([(0, 0, -0.4, 0.17), (0, 0, 0.0, 0.215), (0, 0, 0.22, 0.17)], 0.03)
    s.zincir([(0.18, 0, -0.20, 0.05), (0.32, 0, 0.0, 0.055), (0.24, 0, 0.12, 0.03)], 0.05)
    s.zincir([(-0.15, -0.14, 0.275, 0.022), (-0.06, -0.18, 0.225, 0.022), (0.02, -0.19, 0.24, 0.018)], 0.02, cikar=True)
    B = Matrix.Translation((sx - 0.24, sy - 0.10, sz + 0.62)) @ Matrix.Rotation(-0.42, 4, "Y")
    bal = s.ag("balik", BOYA("balik", 0.4, 0.6, 0.1, "#2a4a90", 0.5, 0.15), 3, lambda v: karis("#2f86d4", "#9ae0f8", 0.45 - v[:, 0] * 1.8 - v[:, 1] * 0.8))
    gz = [t.kure("balik_goz", 0.075, (-0.02, -0.185, 0.115), DUZ("bocek_beyaz", (1, 1, 1), 0.3, 0, 0.6), olcek=(1, 0.5, 1.1), dilim=24),
          t.kure("balik_bebek", 0.045, (-0.03, -0.222, 0.12), DUZ("bocek_koyu", renk("#3c1c24"), 0.3, 0.6, 0.05), olcek=(1, 0.4, 1.1), dilim=24)]
    bpy.context.view_layer.update()
    for o in [bal] + gz:
        o.matrix_world = B @ o.matrix_world
        p.append(o)
    som = t.kure("somun", 0.27, (sx + 0.24, sy - 0.06, sz + 0.56), t.malzeme("somun", renk("#f0b060"), renk("#d08436"), puruz=0.6, kabart=0.2, kaplama=0.3), olcek=(1, 0.8, 0.75), don=(0, 0.3, 0))
    p.append(som)
    return p


def karartma():
    """Kenarları hafifçe koyulaştıran, yalnız kameranın gördüğü ince perde."""
    a = Agac("karartma")
    ay = a.d("SeparateXYZ", {0: a.d("NewGeometry").outputs["Position"]})
    k = (t.UZAKLIK - 12) / t.UZAKLIK
    cx = a.islem("DIVIDE", ay.outputs[0], k)
    cy = a.islem("ADD", a.islem("DIVIDE", a.islem("SUBTRACT", ay.outputs[2], GOZ), k), GOZ)
    gx, gy = a.islem("DIVIDE", a.islem("ADD", cx, 0.4), 8.6), a.islem("DIVIDE", a.islem("SUBTRACT", cy, 5.6), 8.4)
    uz = a.islem("SQRT", a.islem("ADD", a.islem("MULTIPLY", gx, gx), a.islem("MULTIPLY", gy, gy)))
    c = a.kar(a.aralik(uz, 0.55, 1.12, 0.0, 0.42), (1, 1, 1), renk("#6f6fb0"))
    o = agdan("karartma", [(-9, -12, -3), (9, -12, -3), (9, -12, 15), (-9, -12, 15)], [(0, 1, 2, 3)], a.bitir(a.d("BsdfTransparent", {0: c}).outputs[0]))
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = o.visible_transmission = False
    return o


def cayir_isigi():
    dunya(renk("#8fc0f0"), renk("#f6e6c0"), renk("#5a8a3a"), 0.75)
    gunes((0.62, 0.62, -0.72), (1.0, 0.83, 0.57), 3.4, 3)
    t.alan_isik("dolgu", (9, -12, 7), (1, 2, 4), (0.62, 0.66, 1.0), 260, 8)
    t.kamera()


def arka():
    rnd = np.random.default_rng(4)
    p = [gokyuzu()]
    p += [bulut("bulut1", -3.6, 8.55, 4.6, 3), bulut("bulut2", 0.9, 10.35, 3.6, 8), bulut("bulut3", 1.45, 7.25, 2.0, 5, soluk=0.25), bulut("bulut4", -5.9, 6.5, 2.4, 12, soluk=0.2),
          bulut("bulut5", -2.2, 5.75, 2.6, 21, 50, 0.45), bulut("bulut6", 3.3, 5.30, 2.4, 25, 50, 0.62)]
    p.append(tepe("tepe3", 34, [(-9.5, 4.7, 0), (-6.5, 5.25, 0), (-3.8, 4.75, 0), (-1.0, 5.05, 0), (1.6, 4.70, 0), (4.4, 5.20, 0), (7, 4.8, 0), (9.5, 5.0, 0)], 0.58, "#7cb088", "#5c9a84", 60, 8))
    p.append(tepe("tepe2", 24, [(-9.5, 4.75, 0), (-6.2, 4.72, 0), (-4.2, 4.60, 0), (-2.0, 4.15, 0), (0.6, 4.35, 0), (3.2, 4.10, 0), (6.0, 4.55, 0), (9.5, 4.3, 0)], 0.30, "#a4c45a", "#5e9f50", 70, 7))
    p.append(tepe("tepe1", 14.5, [(-9.5, 4.25, 0), (-6.4, 3.85, 0), (-3.6, 3.35, 0), (-0.6, 3.55, 0), (2.2, 3.40, 0), (5.0, 3.75, 0), (9.5, 4.0, 0)], 0.12, "#a6c44c", "#55953f", 80, 6, 2.2))
    p += saray(-4.45, 4.50, 23, 1.22)
    # Ağaç öbekleri: uzaktakiler mavimsi, yakındakiler yeşil.
    c2 = [cali_agi(f"cali2{i}", i + 5, UZAK("cali2", 0.40, 0.5, uzak=1.0), "#7cbc58", "#2f7a52") for i in range(2)]
    c1 = [cali_agi(f"cali1{i}", i + 15, UZAK("cali1", 0.20, 0.6, uzak=0.8), "#7dbb44", "#26703f") for i in range(2)]
    sv = [cali_agi("selvi", 33, UZAK("cali2", 0.40), "#6cb054", "#2a6e50", 2.0)]
    for o in c2 + c1 + sv:
        o.location = (0, 300, 0)
    for i, (cx, cy, b) in enumerate(((-6.9, 4.55, 0.62), (-6.1, 4.55, 0.50), (-3.35, 4.42, 0.42), (-2.85, 4.25, 0.50), (-2.2, 4.05, 0.42), (0.2, 4.20, 0.46), (0.75, 4.22, 0.58), (1.4, 4.20, 0.44), (3.6, 4.02, 0.44), (4.25, 4.10, 0.60), (4.9, 4.2, 0.5), (7.0, 4.4, 0.6))):
        d = 23.4
        k = (30 + d) / 30
        p.append(ornek(c2[i % 2], f"c2_{i}", yer(cx, cy, d), b * k * 0.72, i * 1.3))
    for i, (cx, cy, b, h) in enumerate(((-5.42, 4.55, 0.28, 0.5), (-5.18, 4.50, 0.24, 0.42), (-3.62, 4.42, 0.26, 0.46), (5.6, 4.3, 0.25, 0.5))):
        k = (30 + 22.0) / 30
        p.append(ornek(sv[0], f"sv{i}", yer(cx, cy, 22.0), (b * k, b * k, h * k), i))
    for i, (cx, cy, b) in enumerate(((-7.0, 3.70, 0.80), (-6.0, 3.52, 0.62), (-3.0, 3.12, 0.50), (-2.35, 3.20, 0.62), (-1.6, 3.26, 0.52), (-0.8, 3.30, 0.60), (0.0, 3.26, 0.52), (0.75, 3.22, 0.46), (3.9, 3.28, 0.56), (4.7, 3.36, 0.74), (7.2, 3.6, 0.8))):
        d = 13.6
        k = (30 + d) / 30
        p.append(ornek(c1[i % 2], f"c1_{i}", yer(cx, cy, d), b * k * 0.80, i * 2.1))
    p += cayir(rnd)
    p += agac(random.Random(6))
    ob = lambda liste, d: [(*yer(x, y, d + dd), r) for x, y, dd, r in liste]
    # Tepe tacı, dal ucundaki öbekler, sol üst köşeden sarkan dal.
    p += yaprak_agi("tac", ob([(6.6, 9.6, 0.3, 1.25), (5.5, 10.6, 0.0, 1.45), (4.1, 11.3, -0.2, 1.25), (7.2, 11.2, 0.2, 1.6), (4.6, 9.75, -0.5, 0.85), (3.1, 10.7, -0.4, 0.72), (6.0, 8.75, -0.7, 0.72), (2.6, 11.7, 0, 0.95), (5.2, 12.0, -0.6, 1.1)], 0.6),
                    rnd, YAPRAK(), "#a4c854", "#549a3c", "#23603c", (0.34, 0.52), 110)
    p += yaprak_agi("dal_ucu", ob([(1.85, 8.70, 0, 0.55), (2.45, 8.45, -0.2, 0.42), (2.15, 7.86, -0.2, 0.26), (3.72, 8.85, 0, 0.48), (4.62, 8.12, -0.35, 0.40), (3.2, 8.22, -0.35, 0.30)], 0.0), rnd, YAPRAK(), "#a4c854", "#549a3c", "#23603c", (0.26, 0.40), 210)
    p.append(t.boru("sol_dal", [yer(-8.4, 11.2, -0.6), yer(-7.0, 11.0, -0.7), yer(-5.6, 11.25, -0.8), yer(-4.5, 11.0, -0.8)], 0.11, t.AHSAP(), yaricaplar=[1.6, 1.2, 0.8, 0.35]))
    p += yaprak_agi("sol_tac", ob([(-7.1, 11.2, 0, 1.05), (-6.0, 11.7, 0, 0.95), (-4.9, 11.5, -0.1, 0.62), (-7.3, 10.0, 0, 0.62), (-4.25, 11.05, -0.1, 0.30)], -0.9), rnd, YAPRAK(), "#98c050", "#4a903a", "#1f583c", (0.34, 0.50), 115)
    p += piknik()
    # Papatyalar: kralın arkası boş, yanlar ve ağacın dibi dolu.
    c = []
    for (mx, my, n, sx, sy) in ((-5.7, 2.6, 9, 1.1, 0.9), (4.9, -0.9, 9, 0.8, 0.6), (1.75, 2.0, 5, 0.6, 0.4), (-3.9, 5.6, 7, 1.3, 0.5), (6.9, 3.4, 5, 0.8, 0.6), (5.9, 6.0, 5, 1.2, 0.4), (-6.7, -0.6, 6, 0.6, 1.0), (2.9, -1.8, 5, 0.9, 0.4), (-0.4, 6.2, 5, 2.0, 0.3)):
        for i in range(n):
            x, y = rnd.normal(mx, sx * 0.62), rnd.normal(my, sy * 0.62)
            if all((x - a) ** 2 + ((y - b) * 0.6) ** 2 > 0.10 for a, b, *_ in c) and not (abs(x - 3.05) < 1.6 and abs(y - 4.3) < 1.5) and not (1.0 < x < 3.4 and -1.4 < y < 0.4) and not (-5.6 < x < -2.0 and -1.6 < y < 1.6):
                c.append((x, y, rnd.uniform(0.17, 0.25), rnd.uniform(0.22, 0.36)))
    p += papatyalar(c, rnd)
    p.append(karartma())
    # Küp hep yerinde durur: gölgesi çimende kalsın (kendisi bu katmanda görünmez).
    kup()
    return p


# ---------------------------------------------------------------- ön plan
def iri_cimen(ad, obek, rnd, acik="#a0c850", orta="#4c9638", koyu="#1c5636"):
    """Kameraya yakın, ortası oluklu tombul çimenler. obek: (cx, cy, d, boy, eğim, en) tuval ölçüsünde kök noktaları."""
    U = np.linspace(0, 1, 9)
    W = np.interp(U, [0, 0.25, 0.55, 0.8, 0.93, 1], [0.75, 1.0, 0.92, 0.60, 0.28, 0.05])
    nok, ren, yon, yuz = [], [], [], []
    for i, (cx, cy, d, boy, eg, en) in enumerate(obek):
        kx, ky, kz = yer(cx, cy, d)
        dy = rnd.uniform(-0.5, 0.1)
        for u, w in zip(U, W):
            ex, ez = eg * boy * u ** 1.8, boy * (u - 0.22 * abs(eg) * u ** 2.6)
            ax = np.array([1 + 0.9 * eg * u * 1.8, 0, 0])
            n = np.array([1.0, 0.0, -1.5 * eg * u ** 0.8])
            n /= np.linalg.norm(n)
            for q in (-1, 0, 1):
                nok.append((kx + ex + q * en * w * n[0], ky + dy * u * boy * 0.4 + 0.35 * en * w * abs(q), kz + ez + q * en * w * n[2]))
                c = karis(koyu, orta, u * 1.7) if u < 0.55 else karis(orta, acik, (u - 0.55) * 2.0)
                ren.append(np.clip(c * (1.16 if q == 0 else 0.92) * (1 + 0.10 * math.sin(i * 7.3)), 0, 1))
                yon.append((-0.35 + q * 0.45, -0.55, 0.65))
        t0 = i * 27
        yuz += [(t0 + 3 * a + b, t0 + 3 * a + b + 1, t0 + 3 * a + b + 4, t0 + 3 * a + b + 3) for a in range(8) for b in range(2)]
    ren = np.array(ren)
    o = yonlu(agdan(ad, nok, yuz, UZAK("on_cimen", 0.0, 0.7, 0.45, 0.22, 0.14, 0.6), np.hstack([ren, np.ones((len(ren), 1))])), yon)
    m = o.modifiers.new("kalin", "SOLIDIFY")
    m.thickness = 0.03
    m = o.modifiers.new("yumusak", "SUBSURF")
    m.levels = m.render_levels = 1
    return o


def ugur_bocegi(ad, M):
    """Tombul uğur böceği (yerel: x öne, z yukarı)."""
    s = Hacim((-0.42, -0.36, -0.08), (0.42, 0.36, 0.42), 0.012)
    s.elips((-0.03, 0, 0.0), (0.31, 0.27, 0.27), 0.02)
    s.d = np.maximum(s.d, 0.0 - s.eksen[2][None, None, :])
    s.zincir([(0.22, 0, 0.215, 0.012), (0.0, 0, 0.285, 0.014), (-0.22, 0, 0.215, 0.012), (-0.33, 0, 0.08, 0.012)], 0.02, cikar=True)
    benek = ((0.10, 0.13, 0.085), (0.10, -0.13, 0.085), (-0.12, 0.17, 0.08), (-0.12, -0.17, 0.08), (-0.22, 0.05, 0.05), (-0.22, -0.05, 0.05))

    def rk(v):
        c = karis("#d81f2a", "#ff5a3c", v[:, 2] * 3.2)
        for x, y, r in benek:
            c = karis(c, "#3a1a20", np.clip((r - np.hypot(v[:, 0] - x, v[:, 1] - y)) / 0.012, 0, 1))
        return c
    koyu, beyaz = DUZ("bocek_koyu", renk("#3c1c24"), 0.3, 0.6, 0.05), DUZ("bocek_beyaz", (1, 1, 1), 0.3, 0, 0.6)
    p = [s.ag(ad, BOYA("bocek", 0.3, 1.0, 0.1, "#7a1010", 0.5, 0.1, 0.12), 3, rk), t.kure(ad + "_kafa", 0.145, (0.29, 0, 0.10), koyu, olcek=(0.9, 1.1, 1), dilim=32)]
    for q in (-1, 1):
        p += [t.kure(f"{ad}_goz{q}", 0.055, (0.37, q * 0.085, 0.155), beyaz, dilim=24), t.kure(f"{ad}_bebek{q}", 0.028, (0.418, q * 0.088, 0.16), koyu, dilim=20),
              t.boru(f"{ad}_anten{q}", [(0.33, q * 0.05, 0.22), (0.42, q * 0.10, 0.31), (0.50, q * 0.13, 0.33)], 0.016, koyu), t.kure(f"{ad}_anten_uc{q}", 0.032, (0.50, q * 0.13, 0.33), koyu, dilim=20)]
        p += [t.kure(f"{ad}_ayak{q}{i}", 0.05, (x, q * 0.24, 0.0), koyu, olcek=(1.2, 1, 0.7), dilim=20) for i, x in enumerate((0.14, -0.04, -0.22))]
    bpy.context.view_layer.update()
    for o in p:
        o.matrix_world = M @ o.matrix_world
    return p


def on():
    rnd = np.random.default_rng(12)
    c = []
    # Sol köşe: küpün önünü kapatmasın diye alçak, dışa doğru uzayan; sağ köşe: ağacın dibinde yüksekçe.
    for x0, x1, n, ust in ((-7.6, -5.55, 40, lambda x: 1.05 + 0.75 * (-5.4 - x)), (-5.6, -4.35, 16, lambda x: 0.62), (5.25, 7.6, 44, lambda x: 1.15 + 0.62 * (x - 5.2)), (4.25, 5.3, 14, lambda x: 0.70)):
        for i in range(n):
            x = rnd.uniform(x0, x1)
            b = ust(x) * rnd.uniform(0.60, 1.12) + 0.45
            c.append((x, -0.42 + rnd.uniform(-0.05, 0.10), -2.4 + rnd.uniform(-0.8, 0.8), b, float(np.clip(rnd.normal(0.10 if x < 0 else -0.10, 0.34), -0.75, 0.75)), rnd.uniform(0.085, 0.135)))
    c.sort(key=lambda v: -v[2])
    p = [iri_cimen("on_cimen", c, rnd)]
    # Büyük papatyalar.
    for i, (cx, cy, d, b, kok, yn) in enumerate(((-6.05, 1.62, -2.9, 0.46, -6.25, 0.10), (-5.05, 0.62, -3.3, 0.36, -5.10, 0.22), (-6.95, 0.95, -3.4, 0.42, -6.9, 0.25), (5.45, 1.38, -3.0, 0.44, 5.62, -0.22), (6.62, 2.10, -2.8, 0.50, 6.5, -0.15), (6.25, 0.72, -3.5, 0.40, 6.3, -0.3), (4.72, 0.42, -3.2, 0.30, 4.75, -0.1))):
        q = Vector(yer(cx, cy, d))
        p.append(t.boru(f"on_sap{i}", [yer(kok, -0.6, d + 0.1), yer((kok + cx) / 2 + 0.05, cy * 0.45 - 0.2, d + 0.12), (q.x, q.y + 0.06, q.z)], 0.05, DUZ("sap", renk("#4f9434"), 0.6)))
        p += papatya_agi(f"on_papatya{i}", cerceve(q, (yn, -1, 0.42), (0, 0, 1)) @ Matrix.Rotation(i * 0.4, 4, "Z") @ Matrix.Scale(b, 4), 60 + i)
    # Mor çan çiçekleri: kraliyet rengi.
    mor = BOYA("can_cicek", 0.5, 0.3, 0.2, "#4a2080", 0.6, 0.12, 0.12)
    for i, (cx, cy, d) in enumerate(((-6.62, 2.15, -2.7), (-6.42, 1.95, -2.75), (-6.80, 1.86, -2.72), (6.98, 1.55, -3.0), (7.14, 1.32, -3.0), (6.86, 1.24, -3.05))):
        o = donel(f"can{i}", [(0.02, 0.24), (0.10, 0.22), (0.155, 0.10), (0.16, -0.02), (0.22, -0.13), (0.19, -0.13), (0.13, 0.0), (0.02, 0.12)], mor, 40,
                  lambda _, a, v: tuple(karis("#c08cf4", "#7a3ed0", (v[1] + 0.13) * 2.6)))
        o.matrix_world = Matrix.Translation(yer(cx, cy, d)) @ Matrix.Rotation(0.3 if i % 2 else -0.25, 4, "Y") @ Matrix.Rotation(-0.25, 4, "X") @ Matrix.Scale(1.05, 4)
        p.append(o)
    for i, (x0, x1, h, d) in enumerate(((-6.70, -6.62, 2.42, -2.6), (7.05, 6.98, 1.82, -2.9))):
        p.append(t.boru(f"can_sap{i}", [yer(x0, -0.6, d), yer(x0 - 0.05, h * 0.55, d), yer(x1, h, d), yer(x1 + 0.16, h + 0.02, d)], 0.045, DUZ("sap", renk("#4f9434"), 0.6)))
    # Uğur böcekleri: biri solda çimende, biri sağda papatyanın üstünde.
    p += ugur_bocegi("bocek1", cerceve(yer(-5.62, 1.02, -3.5), (-0.15, -0.55, 0.85), (-0.35, 0.3, 1)) @ Matrix.Rotation(0.5, 4, "Z") @ Matrix.Scale(0.72, 4))
    p += ugur_bocegi("bocek2", cerceve(yer(5.02, 0.98, -3.5), (0.15, -0.60, 0.80), (0.2, 0.3, 1)) @ Matrix.Rotation(2.4, 4, "Z") @ Matrix.Scale(0.78, 4))
    return p


KATMANLAR = {
    "arka": (arka, None, 1.0),
    "bal_birikinti": (bal_birikinti, (KX, 0, 1.2), 1.0),
    "bal_ayak": (bal_ayak, (KX, -0.6, 1.5), 1.0),
    "bal_bel": (bal_bel, (KX, -0.6, 2.6), 1.0),
    "bal_gogus": (bal_gogus, (KX, -0.6, 3.4), 1.0),
    "damla": (damla, (KX, 0, 3.3), 1.5),
    "kup": (kup, (-3.9, 0, 2.0), 1.0),
    "kovan": (kovan, (3.9, -0.5, 5.9), 1.0),
    "ari": (ari, (2.6, 0, 5.2), 2.0),
    "ari_kanat": (ari_kanat, (2.7, 0, 5.6), 2.0),
    "papatya": (papatya, (-1.1, 0, 5.0), 1.5),
    "on": (on, None, 1.0),
    "kasik": (kasik, (2.2, -0.4, 1.4), 1.0),
}


if __name__ == "__main__":
    ham, kisa, secili = t.secenekler()
    for ad, (kur, orta, olcek) in KATMANLAR.items():
        if secili and ad not in secili:
            continue
        t.temizle()
        if orta:
            parca_isigi(orta)
        else:
            cayir_isigi()
        bas = time.time()
        nesneler = kur()
        print(f"{ad}: {len(nesneler)} nesne, kurulum {time.time() - bas:.0f} sn", flush=True)
        t.katman(ham, ad, nesneler, olcek=olcek, ornek=72 if ad == "arka" else 96, kisa=kisa, secili=secili)
