"""Kraliyet Oyun Odası: oyuncunun yıldızla döşediği oda. Ana ekranın sahnesi, 16 adımlık katmanlar.

Sahne 1440 x 1700 tuval birimi; 1 Blender birimi = 100 birim (y = 0 düzleminde). Arka duvar d = 12'de, döşeme ekranda
y = 420'ye kadar uzanır. Yapı (duvar, sütun, kemer) harap ve yeni odada aynı geometridir; yalnız malzemesi değişir,
böylece adımlar hangi arada kalırsa kalsın katmanlar birbirine oturur.

Kullanım: ciz.sh saray [--kisa] [katman ...], sonra python3 saray_bitir.py
Eşyalar `esya(x, y)` grubunda ekran ölçüsüyle kurulur: yerel 1 birim = ekranda 100 birim, taban y çizgisinde.
"""
import math
import os
import random
import sys
import time
import types

KOK = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, KOK)
import bpy
from mathutils import Vector

import takim as t


def _yumak():
    """yumak.py'nin malzeme, kumaş, ip ve ağ takımı; sonundaki main() çağrısı çalıştırılmadan alınır."""
    kaynak = open(os.path.join(KOK, "yumak.py"), encoding="utf-8").read().rstrip()
    assert kaynak.endswith("main()")
    m = types.ModuleType("yumak")
    m.__file__ = os.path.join(KOK, "yumak.py")
    exec(compile(kaynak[:-len("main()")], m.__file__, "exec"), m.__dict__)
    return m


Y = _yumak()
GOZ = Y.GOZ = 14.7
t.YUK = 17.0
D = 12.0                    # arka duvar
SD, SX, SR = 8.0, 622, 0.60  # ön sütunlar: derinlik, ekran x'i, yarıçap
PX, PY, PZ0, PZ1 = 350, 116, 762, 1010   # pencere: merkez, yarı en, alt, kemer başlangıcı (ekran)
LAMBRI, SACAK = 632, 1236
oran, dn, doseme_d, tup, egri, izgara, torna, halat = Y.oran, Y.dn, Y.doseme_d, Y.tup, Y.egri, Y.izgara, None, Y.halat
yap = Y._yap
PI = math.pi
R = math.radians
halka_n = lambda r, n=72, z=0.0, ry=None: [Vector((r * math.cos(2 * PI * i / n), (ry or r) * math.sin(2 * PI * i / n), z)) for i in range(n)]


def torna(ad, kesit, mat, dilim=64, ince=6, yer=(0, 0, 0)):
    """Kesiti dikey eksende döndürür; içe kıvrılan kâse ağzı gibi geri dönen kesitleri de işler. kesit: [(yükseklik, yarıçap)]."""
    if all(a[0] <= b[0] for a, b in zip(kesit, kesit[1:])):
        return Y.torna(ad, kesit, mat, dilim=dilim, ince=ince, yer=yer)
    q = egri([(r, 0, z) for z, r in kesit], ince * (len(kesit) - 1))
    return izgara(ad, [[Vector((max(5e-4, v.x) * math.cos(f), max(5e-4, v.x) * math.sin(f), v.z)) for f in [2 * PI * i / dilim for i in range(dilim)]] for v in q],
                  mat, kapali=True, kapak=True, yer=yer)


# ---------------------------------------------------------------- malzeme
_oda_altini = False


def ALTIN():
    """Odanın yapısında koyu konturlu, küçük eşyada daha aydınlık altın."""
    if _oda_altini:
        return Y.ALTIN()
    return yap("altin_esya", (1.0, 0.635, 0.115), (1.0, 0.53, 0.065), (0.52, 0.14, 0.012), kenar_koyu=0.62, ao_koyu=0.55, bas=0.62, uzak=0.13, puruz=0.25,
               metal=0.36, kabart=0.0, kenar=0.6, kaplama=0.5, desen=1.2, ayrinti=2.0)


def altin_sec(oda):
    global _oda_altini
    _oda_altini = oda
def KREM(): return yap("krem_boya", (0.90, 0.77, 0.63), (0.80, 0.65, 0.52), (0.40, 0.22, 0.20), puruz=0.4, kabart=0.03, kenar=0.5, kaplama=0.3)
def LILA(): return yap("lila_boya", (0.55, 0.38, 0.66), (0.44, 0.28, 0.57), (0.18, 0.07, 0.28), puruz=0.5, kabart=0.03, kenar=0.4, kaplama=0.2)
def SISAL(): return yap("sisal", (0.86, 0.62, 0.34), (0.68, 0.43, 0.20), (0.30, 0.13, 0.045), puruz=0.85, kabart=0.25, kenar=0.5, desen=6.0, uzak=0.12)
def PELUS(): return yap("pelus", (0.42, 0.13, 0.68), (0.30, 0.07, 0.54), (0.10, 0.015, 0.22), puruz=0.9, kabart=0.22, kenar=0.3, kadife=0.7, desen=5.0, bas=0.7, uzak=0.25)
def PELUS_KREM(): return yap("pelus_krem", (0.95, 0.82, 0.66), (0.84, 0.67, 0.50), (0.45, 0.25, 0.18), puruz=0.95, kabart=0.25, kenar=0.3, kadife=0.5, desen=5.0, uzak=0.25)
def KIRMIZI(): return yap("kirmizi_kadife", (0.72, 0.055, 0.12), (0.52, 0.025, 0.075), (0.20, 0.004, 0.03), puruz=0.8, kabart=0.12, kenar=0.35, kadife=0.5, desen=2.5, bas=0.7)
def EMAYE(ad, r): return yap("emaye_" + ad, r, tuple(c * 0.8 for c in r), tuple(c * 0.28 for c in r), puruz=0.22, kabart=0.0, kenar=0.5, kaplama=0.8, uzak=0.2)
def TURUNCU(): return EMAYE("turuncu", (0.95, 0.36, 0.06))
def TURKUAZ(): return EMAYE("turkuaz", (0.06, 0.55, 0.60))
def SIVA(): return yap("siva", (0.60, 0.50, 0.47), (0.44, 0.355, 0.36), (0.20, 0.13, 0.16), puruz=0.95, kabart=0.2, kenar=0.35, desen=0.45, uzak=0.6)
def TUGLA(): return yap("tugla", (0.50, 0.25, 0.19), (0.34, 0.15, 0.13), (0.13, 0.05, 0.06), puruz=0.95, kabart=0.4, kenar=0.5, desen=2.0, uzak=0.2)
def ESKI_TAS(): return yap("eski_tas", (0.52, 0.45, 0.46), (0.37, 0.31, 0.345), (0.16, 0.10, 0.15), puruz=0.9, kabart=0.3, kenar=0.45, desen=0.9)
def ESKI_ALTIN(): return yap("eski_altin", (0.52, 0.36, 0.17), (0.34, 0.22, 0.12), (0.12, 0.06, 0.05), puruz=0.6, metal=0.3, kabart=0.2, kenar=0.5, desen=3.0)
def ESKI_TAHTA(): return yap("eski_tahta", (0.50, 0.355, 0.255), (0.315, 0.205, 0.155), (0.10, 0.05, 0.05), puruz=0.9, damar=True, desen=1.5, kabart=0.45, kenar=0.5, uzak=0.3)
def KOYU_BOSLUK(): return yap("koyu_bosluk", (0.085, 0.05, 0.075), (0.05, 0.03, 0.05), (0.02, 0.01, 0.025), puruz=1.0, kabart=0.1, kenar=0.0)
def PARKE(): return yap("parke", (0.68, 0.32, 0.105), (0.46, 0.18, 0.05), (0.24, 0.075, 0.025), puruz=0.24, damar=True, desen=1.3, kabart=0.05, kenar=0.5, kaplama=0.7, uzak=0.10)
def PARKE_KOYU(): return yap("parke_koyu", (0.36, 0.13, 0.075), (0.25, 0.075, 0.05), (0.09, 0.02, 0.02), puruz=0.24, damar=True, desen=1.3, kabart=0.05, kenar=0.5, kaplama=0.7, uzak=0.10)
def SUTLU(): return yap("sut", (0.98, 0.95, 0.88), (0.94, 0.88, 0.80), (0.70, 0.60, 0.62), puruz=0.2, kabart=0.0, kenar=0.2, kaplama=0.6)
def KAGIT(): return yap("kagit", (0.93, 0.84, 0.66), (0.80, 0.68, 0.49), (0.42, 0.28, 0.18), puruz=0.9, kabart=0.08, kenar=0.3)


def cizgili(ad, a, b, c, donem, derin, ince=0.05, puruz=0.55):
    """Dikey çizgili duvar kâğıdı: a ve b kuşakları, aralarında ince c çizgisi (nesnenin x'ine göre)."""
    if bpy.data.materials.get(ad):
        return bpy.data.materials[ad]
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b_ = n["Principled BSDF"]
    k, s = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeSeparateXYZ")
    l.new(k.outputs["Object"], s.inputs[0])
    m1 = n.new("ShaderNodeMath")
    m1.operation = "MULTIPLY_ADD"
    m1.inputs[1].default_value, m1.inputs[2].default_value = 1 / donem, 100.25
    l.new(s.outputs["X"], m1.inputs[0])
    m2 = n.new("ShaderNodeMath")
    m2.operation = "FRACT"
    l.new(m1.outputs[0], m2.inputs[0])
    r = n.new("ShaderNodeValToRGB")
    r.color_ramp.interpolation = "CONSTANT"
    e = r.color_ramp.elements
    e[0].position, e[0].color = 0.0, (*c, 1)
    e[1].position, e[1].color = ince, (*a, 1)
    for p, q in ((0.5, c), (0.5 + ince, b)):
        e.new(p).color = (*q, 1)
    l.new(m2.outputs[0], r.inputs[0])
    l.new(r.outputs[0], b_.inputs["Base Color"])
    b_.inputs["Roughness"].default_value = puruz
    return Y.kontur(m, derin, 0.3, 0.6, 0.8, 1.2)


def KAGITDUVAR(): return cizgili("duvar_kagidi", (0.30, 0.145, 0.49), (0.415, 0.235, 0.60), (0.80, 0.58, 0.40), 1.70, (0.13, 0.04, 0.26), 0.030)


def isikli(ad, renk, guc=1.0):
    return bpy.data.materials.get(ad) or t.isik_malzemesi(ad, renk, guc)


def hacimli(ad, acik, koyu):
    """Pencere dışındaki ışıksız biçimler: yukarı bakan yüz açık, aşağı bakan koyu."""
    if bpy.data.materials.get(ad):
        return bpy.data.materials[ad]
    m = t.isik_malzemesi(ad, acik, 1.0)
    n, l = m.node_tree.nodes, m.node_tree.links
    e = next(x for x in n if x.type == "EMISSION")
    g, dt, r = n.new("ShaderNodeNewGeometry"), n.new("ShaderNodeVectorMath"), n.new("ShaderNodeMapRange")
    dt.operation = "DOT_PRODUCT"
    dt.inputs[1].default_value = (-0.45, -0.35, 0.82)
    l.new(g.outputs["Normal"], dt.inputs[0])
    l.new(dt.outputs["Value"], r.inputs["Value"])
    r.interpolation_type = "SMOOTHSTEP"
    r.inputs["From Min"].default_value, r.inputs["From Max"].default_value = -0.45, 0.95
    k = n.new("ShaderNodeMix")
    k.data_type = "RGBA"
    l.new(r.outputs[0], k.inputs[0])
    k.inputs[6].default_value, k.inputs[7].default_value = (*koyu, 1), (*acik, 1)
    l.new(k.outputs[2], e.inputs[0])
    return m


def saydam_malzeme(ad, renk, guc):
    """'sol' özniteliğiyle sönen düz renk (gölge, parıltı, cam yansıması)."""
    if bpy.data.materials.get(ad):
        return bpy.data.materials[ad]
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cik, mx, s, e, at, cr = [n.new(k) for k in ("ShaderNodeOutputMaterial", "ShaderNodeMixShader", "ShaderNodeBsdfTransparent", "ShaderNodeEmission", "ShaderNodeAttribute", "ShaderNodeMath")]
    at.attribute_name = "sol"
    e.inputs[0].default_value = (*renk, 1)
    cr.operation = "MULTIPLY"
    cr.inputs[1].default_value = guc
    l.new(at.outputs["Fac"], cr.inputs[0])
    l.new(cr.outputs[0], mx.inputs[0])
    l.new(s.outputs[0], mx.inputs[1])
    l.new(e.outputs[0], mx.inputs[2])
    l.new(mx.outputs[0], cik.inputs[0])
    return m


def leke(ad, merkez, rx, ry, guc=0.5, renk=(0.035, 0.010, 0.055), duzlem="yer", us=2.0, dolu=0.35):
    """Yumuşak kenarlı elips leke; duzlem 'yer' (temas gölgesi) ya da 'duvar'."""
    p, sol, n, ha = [], [], 48, 12
    for i in range(ha + 1):
        k = i / ha
        for x, y in Y.ust_elips(rx * k + 1e-4, ry * k + 1e-4, n, us):
            p.append((x, y, 0) if duzlem == "yer" else (x, 0, y))
            sol.append(1 - Y.yumusak(dolu, 1.0, k))
    yz = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(ha) for j in range(n)]
    o = Y.ag(ad, p, yz, saydam_malzeme(f"leke_{renk}_{guc}", renk, guc), yer=merkez)
    o.data.attributes.new("sol", "FLOAT", "POINT").data.foreach_set("value", sol)
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    return o


# ---------------------------------------------------------------- yardımcılar
def esya(ad, x, y, d=None):
    d = doseme_d(y) if d is None else d
    return Y.grup(ad + "_grup", (x / 100 * oran(d), d, 0), oran(d))


def bag(P, G):
    for o in P:
        k = o
        while k.parent is not None:
            k = k.parent
        if k is not G:
            k.parent = G
    return P


def levha(ad, dis, delikler, kalin, yer, mat, pah=0.03, dilim=3):
    """Delikli düz levha (x, z): duvar, kemer alnı."""
    c = bpy.data.curves.new(ad, "CURVE")
    c.dimensions, c.fill_mode = "2D", "BOTH"
    c.extrude, c.bevel_depth, c.bevel_resolution = kalin / 2, pah, dilim
    for n in [dis] + list(delikler):
        s = c.splines.new("POLY")
        s.points.add(len(n) - 1)
        for p, (x, z) in zip(s.points, n):
            p.co = (x, z, 0, 1)
        s.use_cyclic_u = True
    return t._nesne(ad, c, mat, yer, (PI / 2, 0, 0))


def erit(ad, P, mat, voksel=0.04, yumusat=6):
    """Parçaları tek, akışkan bir yüzeyde eritir (heykel, hamur gibi biçimler)."""
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    p, yz = [], []
    for o in P:
        e = o.evaluated_get(dg)
        m = e.to_mesh()
        k = len(p)
        p += [o.matrix_world @ v.co for v in m.vertices]
        yz += [tuple(i + k for i in f.vertices) for f in m.polygons]
        e.to_mesh_clear()
    for o in P:
        bpy.data.objects.remove(o)
    o = Y.ag(ad, p, yz, mat)
    r = o.modifiers.new("erit", "REMESH")
    r.mode, r.voxel_size, r.use_smooth_shade = "VOXEL", voksel, True
    s = o.modifiers.new("yum", "SMOOTH")
    s.factor, s.iterations = 0.6, yumusat
    return o


def tac(ad, r, h, yer=(0, 0, 0), uc=5, don=(0, 0, 0), mat=None, tas=True):
    """Yuvarlak altın taç: dalgalı dişler, uçlarda toplar, önde yakut."""
    al = mat or ALTIN()
    G = Y.grup(ad + "_g", yer, 1, don)
    n = uc * 16
    s = []
    for j in range(9):
        v = j / 8
        s.append([Vector(((r * (1 + 0.22 * v * v)) * math.cos(f), (r * (1 + 0.22 * v * v)) * math.sin(f),
                          h * v * (0.42 + 0.58 * (0.5 + 0.5 * math.cos(uc * (f + PI / 2))) ** 1.5))) for f in [2 * PI * i / n for i in range(n)]])
    P = [Y.kalinlastir(izgara(ad, s, al, kapali=True), 0.10 * r), tup(ad + "_b", halka_n(r * 1.02, z=0.03 * h), 0.13 * r, al, True, m=12)]
    for i in range(uc):
        f = -PI / 2 + 2 * PI * i / uc
        P.append(t.kure(f"{ad}_t{i}", 0.15 * r, (1.24 * r * math.cos(f), 1.24 * r * math.sin(f), h * 1.05), al, dilim=20))
        if tas:
            P.append(t.kure(f"{ad}_y{i}", (0.17 if i == 0 else 0.11) * r, (1.12 * r * math.cos(f), 1.12 * r * math.sin(f), h * 0.42), Y.YAKUT(), (0.8, 0.8, 1.25), dilim=16))
    return Y.bagla(P, G)


def kulak(ad, x, z, boy, mat, ic, y=0.0, egim=0.0, kalin=0.12):
    """Önden kedi kulağı: yuvarlatılmış üçgen ve iç kısmı."""
    def ucgen(k):
        q = egri([(-0.5 * k, 0, 0), (-0.27 * k, 0, 0.52 * k), (0, 0, 0.92 * k), (0.27 * k, 0, 0.52 * k), (0.5 * k, 0, 0)], 28)
        return [(v.x * boy, v.z * boy) for v in q]
    P = [t.cokgen(ad, ucgen(1), kalin * boy, (x, y, z), mat, pah=0.09 * boy, don=(0, egim, 0))]
    if ic:
        P.append(t.cokgen(ad + "_ic", ucgen(0.58), kalin * boy, (x + 0.08 * boy * math.sin(egim), y - 0.13 * boy, z + 0.10 * boy), ic, pah=0.03 * boy, don=(0, egim, 0)))
    return P


def pati2(ad, boy, yer, mat, kalin=0.04, don=(0, 0, 0)):
    return t.pati(ad, boy, yer, mat, kalin, don)


def kivrim(ad, yer, boy, yon, r, mat, tur=1.35, don=0.0):
    """Altın kıvrık süs (duvar düzleminde salyangoz)."""
    x, y, z = yer
    q = []
    for i in range(41):
        u = i / 40
        a = don + yon * tur * 2 * PI * u
        k = boy * (1 - u) ** 1.1
        q.append(Vector((x + (k * math.cos(a)) - boy * math.cos(don), y, z + k * math.sin(a) - boy * math.sin(don))))
    return tup(ad, q, r, mat, m=10, yaricap=lambda u: 1.0 - 0.45 * u)


# ---------------------------------------------------------------- oda yapısı
def pencere_sekli(s, buyut=0.0, n=40):
    """Kemerli pencere boşluğunun duvar düzlemindeki (x, z) çevresi."""
    k = oran(D)
    px, py = s * PX / 100 * k, PY / 100 * k + buyut
    z0, z1 = dn(0, PZ0, D).z - buyut, dn(0, PZ1, D).z
    return [(px - py, z0), (px + py, z0)] + [(px + py * math.cos(PI * i / n), z1 + py * math.sin(PI * i / n)) for i in range(n + 1)]


def yirtik(cx, cz, rx, rz, tohum, n=26):
    r = random.Random(tohum)
    c = []
    for i in range(n):
        a = 2 * PI * i / n
        k = r.uniform(0.70, 1.08)
        c.append((cx + rx * k * math.cos(a), cz + rz * k * math.sin(a)))
    return c


def catlak(ad, x, z, y, aci, boy, mat, r, kat=0, kalin=0.030):
    """Dallanan sıva çatlağı."""
    P, q = [], [Vector((x, y, z))]
    n = int(boy / 0.22) + 2
    for i in range(n):
        aci += r.uniform(-0.55, 0.55)
        x += 0.22 * math.cos(aci)
        z += 0.22 * math.sin(aci)
        q.append(Vector((x, y, z)))
        if kat < 2 and r.random() < 0.24:
            P += catlak(f"{ad}_{i}", x, z, y, aci + r.choice((-1, 1)) * r.uniform(0.6, 1.1), boy * (1 - i / n) * 0.55, mat, r, kat + 1, kalin * 0.7)
    P.append(tup(ad, q, kalin, mat, m=6, yaricap=lambda u: 1.15 - u))
    return P


def yapi(harap):
    """Duvar, lambri, sütunlar ve ön kemer. Harap ve yeni odada aynı ölçü."""
    P = []
    k = oran(D)
    zt = dn(0, 1760, D).z
    lz, sz = dn(0, LAMBRI, D).z, dn(0, SACAK, D).z
    al = ESKI_ALTIN() if harap else ALTIN()
    duv = SIVA() if harap else KAGITDUVAR()
    krem = ESKI_TAS() if harap else KREM()
    pano = SIVA() if harap else LILA()
    tas = ESKI_TAS() if harap else Y.MERMER_SUTUN()

    pencereler = [pencere_sekli(s) for s in (-1, 1)]
    dis = [(-11.5, lz - 0.1), (11.5, lz - 0.1), (11.5, sz + 0.2), (-11.5, sz + 0.2)]
    delik = list(pencereler)
    if harap:
        for i, (x, y, rx, rz) in enumerate(((-105, 1130, 0.95, 0.62), (128, 690, 0.80, 0.50), (-170, 735, 0.42, 0.55), (505, 930, 0.6, 0.9), (-520, 860, 0.55, 0.8), (165, 1120, 0.5, 0.35))):
            q = dn(x, y, D)
            delik.append(yirtik(q.x, q.z, rx, rz, 7 + i))
        # Dökülen sıvanın altından tuğla
        z, no = lz, 0
        r = random.Random(3)
        P.append(t.kutu("tugla_harc", (23, 0.1, sz - lz + 1), (0, D + 0.42, (sz + lz) / 2), Y._yap("harc_e", (0.36, 0.28, 0.28), (0.26, 0.20, 0.22), (0.1, 0.06, 0.08), puruz=1.0, kabart=0.2), pah=0))
        P[-1].name = "tugla_harc"
        while z < sz:
            for i in range(-9, 10):
                x = i * 0.92 + (0.46 if no % 2 else 0)
                if any(abs(x - s * PX / 100 * k) < PY / 100 * k + 0.4 for s in (-1, 1)) and dn(0, PZ0, D).z - 0.4 < z < dn(0, PZ1 + PY, D).z + 0.3:
                    continue
                P.append(t.kutu(f"tugla{no}_{i}", (0.85, 0.22, 0.34), (x, D + 0.30 + r.uniform(-0.02, 0.02), z + 0.18), TUGLA(), pah=0.05, bozuk=0.012, tohum=no * 40 + i))
            z += 0.40
            no += 1
        P = [o for o in P if o.name != "tugla_harc" or True]
    P.append(levha("duvar", dis, delik, 0.24, (0, D + 0.12, 0), duv, pah=0.035))
    if harap:
        # Harç yüzeyi pencere boşluğunu kapatmasın
        for o in list(P):
            if o.name == "tugla_harc":
                P.remove(o)
                bpy.data.objects.remove(o)
        P.append(levha("tugla_harc", dis, [pencere_sekli(s, 0.12) for s in (-1, 1)], 0.05, (0, D + 0.44, 0), Y._yap("harc_e", (0.36, 0.28, 0.28), (0.26, 0.20, 0.22), (0.1, 0.06, 0.08), puruz=1.0, kabart=0.2), pah=0))
        r = random.Random(12)
        for i, (x, y, a, b) in enumerate(((-30, 1215, -1.2, 2.6), (195, 1225, -1.9, 2.4), (-205, 1180, -1.4, 3.0), (90, 1010, -0.6, 2.2), (-90, 650, 1.9, 2.4), (510, 1210, -1.8, 2.5), (-510, 1215, -1.3, 2.2), (60, 660, 1.2, 1.6), (-150, 960, -0.4, 1.8))):
            q = dn(x, y, D)
            P += catlak(f"cat{i}", q.x, q.z, D - 0.035, a, b, KOYU_BOSLUK(), r)
    else:
        # Kâğıdın altın kabartmaları: kaydırmalı düzende pati ve filiz
        ip = yap("kagit_altin", (0.72, 0.48, 0.52), (0.66, 0.42, 0.48), (0.32, 0.15, 0.32), puruz=0.35, metal=0.2, kabart=0.0, kenar=0.3)
        for i in range(-13, 14):
            for j in range(12):
                x, z = i * 0.85 + 0.0, lz + 0.55 + j * 1.36 + (0.68 if i % 2 else 0)
                if z > sz - 0.35:
                    continue
                if any(abs(x - s * PX / 100 * k) < PY / 100 * k + 0.55 and dn(0, PZ0, D).z - 0.6 < z < dn(0, PZ1 + PY, D).z + 0.4 for s in (-1, 1)):
                    continue
                if i % 2 == 0:
                    P += pati2(f"kp{i}_{j}", 0.40, (x, D - 0.045, z), ip, 0.01)
                else:
                    for m, (dx, dz, a, bb, c) in enumerate(((0, 0.16, 0.055, 0.17, 0), (-0.13, 0.02, 0.045, 0.13, 0.75), (0.13, 0.02, 0.045, 0.13, -0.75), (0, -0.17, 0.035, 0.10, 0))):
                        P.append(t.cokgen(f"kf{i}_{j}_{m}", t.elips(a, bb, 0, 0, 16, c), 0.01, (x + dx, D - 0.045, z + dz), ip, pah=0.015, dilim=2))

    # Lambri: çerçeveli panolar, süpürgelik, korkuluk
    P.append(t.kutu("lambri", (23, 0.3, lz), (0, D + 0.13, lz / 2), krem, pah=0.02))
    P.append(t.kutu("supurgelik", (23, 0.42, 0.40), (0, D - 0.12, 0.20), krem, pah=0.10))
    P.append(t.kutu("supurgelik2", (23, 0.30, 0.10), (0, D - 0.12, 0.44), al, pah=0.04))
    P.append(t.kutu("korkuluk", (23, 0.50, 0.20), (0, D - 0.08, lz), krem, pah=0.08))
    P.append(t.kutu("korkuluk2", (23, 0.34, 0.09), (0, D - 0.10, lz - 0.17), al, pah=0.04))
    en = 2.42
    for i in range(-4, 5):
        x = i * en
        if harap and i in (1, -3):
            P.append(t.kutu(f"pbos{i}", (en - 0.5, 0.05, lz - 1.05), (x, D - 0.03, 0.5 + (lz - 0.72) / 2), KOYU_BOSLUK(), pah=0.02))
            P.append(t.kutu(f"pano{i}", (en - 0.46, 0.10, lz - 1.0), (x + 0.12, D - 0.10, 0.44 + (lz - 0.72) / 2), pano, pah=0.05, don=(0.05, 0.13, 0)))
            continue
        P.append(t.kutu(f"pano{i}", (en - 0.46, 0.14, lz - 1.0), (x, D - 0.02, 0.5 + (lz - 0.72) / 2), pano, pah=0.06))
        yol = [Vector((x + a, D - 0.11, 0.5 + (lz - 0.72) / 2 + b)) for a, b in Y.ust_elips((en - 0.46) / 2 - 0.15, (lz - 1.0) / 2 - 0.15, 80, 7)]
        P.append(tup(f"pano_c{i}", yol, 0.032, al, True, m=8))
        if not harap:
            P += pati2(f"pano_p{i}", 0.52, (x, D - 0.12, 0.46 + (lz - 0.72) / 2), al, 0.03)

    # Pencere içi (kalınlık) ve denizlik
    for s in (-1, 1):
        px = s * PX / 100 * k
        q = pencere_sekli(s)
        P.append(izgara(f"sove{s}", [[Vector((x, yy, z)) for x, z in q + q[:1]] for yy in (D + 0.02, D + 0.75)], krem, ters=True))
        P.append(t.kutu(f"denizlik{s}", (2 * PY / 100 * k + 0.72, 0.85, 0.24), (px, D - 0.20, dn(0, PZ0, D).z - 0.10), krem, pah=0.10))
        P.append(t.kutu(f"denizlik_a{s}", (2 * PY / 100 * k + 0.46, 0.5, 0.12), (px, D - 0.12, dn(0, PZ0, D).z - 0.27), al, pah=0.05))

    # Duvar üstü: silme, sonra altın kaburgalı istiridye tavan
    for i, (h, b, c, m) in enumerate(((0.0, 0.30, 0.55, krem), (0.24, 0.16, 0.80, al), (0.46, 0.30, 0.66, krem))):
        P.append(t.kutu(f"silme{i}", (23, c, b), (0, D - c / 2 + 0.2, sz + h), m, pah=0.05))
    kubbe = SIVA() if harap else Y.KADIFE_MOR()
    P.append(t.kutu("silme_ust", (23, 1.1, 0.24), (0, D - 0.12, sz + 0.68), kubbe, pah=0.02))
    cz = sz + 0.5
    s_ = []
    for i in range(25):
        a = PI / 2 * i / 24
        s_.append([Vector((9.6 * math.cos(a) * math.cos(b), D + 0.3 - 0.0 - 2.4 * math.sin(a) * 0.6, cz + 7.2 * math.cos(a) * math.sin(b))) for b in [PI * j / 60 for j in range(61)]])
    P.append(izgara("kubbe", s_, kubbe))
    for i in range(2, 13):
        b = PI * i / 14
        yol = [Vector((9.55 * u * math.cos(b), D + 0.18 - 1.44 * math.sqrt(max(0, 1 - u * u)), cz + 7.15 * u * math.sin(b))) for u in [0.10 + 0.90 * j / 24 for j in range(25)]]
        P.append(tup(f"kaburga{i}", yol, 0.085, al, m=10, yaricap=lambda u: 0.6 + 0.9 * u))
    for r_, kk in ((1.02, 0.11),):
        P.append(tup(f"kubbe_g{kk}", [Vector((r_ * 1.33 * math.cos(PI * i / 40), D - 1.42 - 0.1, cz + r_ * math.sin(PI * i / 40))) for i in range(41)], kk, al, m=12))
    P += pati2("kubbe_p", 0.62, (0, D - 1.55, cz + 0.36), al, 0.04)
    if harap:
        r = random.Random(8)
        for i, (x, y, a, b) in enumerate(((-260, 1500, -1.0, 3), (240, 1420, 2.0, 3), (30, 1520, -1.7, 2.4))):
            q = dn(x, y, D - 1.6)
            P += catlak(f"kcat{i}", q.x, q.z, D - 1.5, a, b, KOYU_BOSLUK(), r)

    P += on_kemer(harap, tas, al)
    return P


def on_kemer(harap, tas, al):
    P = []
    k = oran(SD)
    z0, z1 = dn(0, 1165, SD).z, dn(0, 1262, SD).z
    ic, tepe = 5.52 * k, dn(0, 1588, SD).z
    for s in (-1, 1):
        x = s * SX / 100 * k
        P.append(t.kutu(f"kaide{s}", (1.75, 1.75, 1.05), (x, SD, 0.52), tas, pah=0.08))
        P.append(t.kutu(f"kaide_u{s}", (1.95, 1.95, 0.18), (x, SD, 1.10), tas, pah=0.07))
        P.append(torna(f"sutun{s}", [(1.15, SR * 1.05), (2.0, SR), (z0 - 2, SR * 0.96), (z0, SR * 0.90)], tas, yer=(x, SD, 0), dilim=72))
        for i, (zz, rr, kk) in enumerate(((1.30, SR * 1.16, 0.13), (1.52, SR * 1.04, 0.06), (z0 - 0.05, SR * 0.98, 0.09))):
            P.append(t.halka(f"sutun_h{s}{i}", rr, kk, (x, SD, zz), al))
        P.append(torna(f"baslik{s}", [(z0, SR * 0.95), (z0 + 0.15, SR * 1.02), (z0 + 0.55, SR * 1.14), (z1 - 0.32, SR * 1.42), (z1 - 0.16, SR * 1.50), (z1, SR * 1.50)], al, yer=(x, SD, 0), dilim=72))
        P += pati2(f"baslik_p{s}", 0.58, (x - s * 0.12, SD - SR * 1.36, (z0 + z1) / 2 + 0.05), tas if harap else Y.MINE_MOR(), 0.05)
        P += pati2(f"kaide_p{s}", 0.60, (x, SD - 0.90, 0.52), al, 0.04)
    # Kemer alnı: içi elips oyuk, köşelerde altın pati panoları
    yay = lambda b, n=60: [(((ic + b) * math.cos(PI * i / n)), z1 + (tepe - z1 + b) * math.sin(PI * i / n)) for i in range(n + 1)]
    dis = [(-10.2, z1), (-ic, z1)] + yay(0)[::-1][1:-1] + [(ic, z1), (10.2, z1), (10.2, tepe + 3.4), (-10.2, tepe + 3.4)]
    P.append(levha("kemer", dis, [], 1.3, (0, SD, 0), tas, pah=0.06))
    y = SD - 0.72
    n = 13
    for i in range(n):       # kemer taşları
        a0, a1 = PI * i / n, PI * (i + 1) / n
        q = [((ic + 0.06) * math.cos(a), z1 + (tepe - z1 + 0.06) * math.sin(a)) for a in [a0 + 0.012 + (a1 - a0 - 0.024) * j / 8 for j in range(9)]]
        q2 = [((ic + 0.86) * math.cos(a), z1 + (tepe - z1 + 0.86) * math.sin(a)) for a in [a1 - 0.012 - (a1 - a0 - 0.024) * j / 8 for j in range(9)]]
        P.append(levha(f"kemer_t{i}", q + q2, [], 0.16, (0, y, 0), tas, pah=0.05))
    for b, r in ((0.02, 0.085), (0.95, 0.075)):
        P.append(tup(f"kemer_a{b}", [Vector((x, y - 0.10, z)) for x, z in yay(b, 90)], r, al, m=12))
    for s in (-1, 1):
        q = dn(s * 494, 1616, SD - 0.8)
        P.append(t.silindir(f"mad{s}", 0.54, 0.14, (q.x, y - 0.02, q.z), KOYU_BOSLUK() if harap else Y.KADIFE_KOYU(), don=(PI / 2, 0, 0)))
        P.append(t.halka(f"mad_h{s}", 0.57, 0.075, (q.x, y - 0.08, q.z), al, don=(PI / 2, 0, 0)))
        P += pati2(f"mad_p{s}", 0.74, (q.x, y - 0.12, q.z), al, 0.06)
    # Kilit taşı: kedi kulaklı arma
    P.append(t.silindir("kilit_t", 0.60, 0.30, (0, y - 0.05, tepe + 0.48), al, don=(PI / 2, 0, 0), pah=0.08))
    P += kulak("kilit_k1", -0.36, tepe + 0.86, 0.52, al, None, y - 0.05, -0.35, 0.3) + kulak("kilit_k2", 0.36, tepe + 0.86, 0.52, al, None, y - 0.05, 0.35, 0.3)
    P.append(t.silindir("kilit_m", 0.44, 0.10, (0, y - 0.20, tepe + 0.48), KOYU_BOSLUK() if harap else Y.MINE_MOR(), don=(PI / 2, 0, 0)))
    P += pati2("kilit_p", 0.62, (0, y - 0.28, tepe + 0.47), al, 0.05)
    return P


def harap_doseme():
    P = [t.kutu("dos_alt", (26, 16, 0.2), (0, 5.5, -0.55), KOYU_BOSLUK(), pah=0)]
    r = random.Random(21)
    m = ESKI_TAHTA()
    for i in range(6):
        P.append(t.kutu(f"kiris{i}", (0.4, 15, 0.25), (-9 + i * 3.6, 5.5, -0.32), m, pah=0.05))
    eksik = {(3, 1), (8, 4), (5, 4), (11, 2), (1, 4)}
    e = 0.92
    for j in range(17):
        x, i = -11.5 + r.uniform(-1.5, 0), 0
        y = -1.4 + j * e
        while x < 11:
            w = r.uniform(2.6, 4.4)
            if (j, i) not in eksik:
                o = t.kutu(f"tah{j}_{i}", (e - 0.06, 0.20, w - 0.06), (x + w / 2, y + e / 2, -0.10 + r.uniform(-0.03, 0.02)), m, pah=0.045, bozuk=0.018, tohum=j * 20 + i,
                           don=(PI / 2, r.uniform(-0.012, 0.012), PI / 2 + r.uniform(-0.012, 0.012)))
                P.append(o)
            elif (j, i) != (5, 4):      # kırık uç yerinde kalmış
                k = w * 0.42
                o = t.kutu(f"kir{j}_{i}", (e - 0.08, 0.18, k), (x + k / 2, y + e / 2, -0.14), m, pah=0.05, bozuk=0.05, tohum=j, don=(PI / 2, 0.05, PI / 2 + 0.03))
                P.append(o)
            x += w
            i += 1
    return P


def eski_pencere():
    """Tozlu camlar, solgun çıtalar, sağdakine çakılmış tahta."""
    P = []
    k = oran(D)
    ah = ESKI_TAHTA()
    if not bpy.data.materials.get("tozlu_cam"):
        m = bpy.data.materials.new("tozlu_cam")
        m.use_nodes = True
        n, l = m.node_tree.nodes, m.node_tree.links
        n.clear()
        cik, e, kr, g, r = [n.new(x) for x in ("ShaderNodeOutputMaterial", "ShaderNodeEmission", "ShaderNodeTexCoord", "ShaderNodeTexNoise", "ShaderNodeValToRGB")]
        g.inputs["Scale"].default_value, g.inputs["Detail"].default_value = 0.7, 5
        l.new(kr.outputs["Object"], g.inputs["Vector"])
        l.new(g.outputs[0], r.inputs[0])
        el = r.color_ramp.elements
        el[0].position, el[0].color = 0.36, (0.30, 0.29, 0.30, 1)
        el[1].position, el[1].color = 0.66, (0.66, 0.60, 0.47, 1)
        l.new(r.outputs[0], e.inputs[0])
        l.new(e.outputs[0], cik.inputs[0])
    for s in (-1, 1):
        px, py = s * PX / 100 * k, PY / 100 * k
        z0, z1 = dn(0, PZ0, D).z, dn(0, PZ1, D).z
        P.append(t.kutu(f"cam{s}", (2 * py + 0.8, 0.05, 6.8), (px, D + 0.65, (z0 + z1) / 2 + 0.5), bpy.data.materials["tozlu_cam"], pah=0))
        P += citalar(f"ec{s}", px, py, z0, z1, D + 0.42, ah, ah, 0.12)
        r = random.Random(4 + s)
        P += catlak(f"camcat{s}", px + s * 0.5, z0 + 2.2, D + 0.58, 1.0, 1.6, isikli("cam_kirik", (0.86, 0.82, 0.74), 1.0), r, 0, 0.022)
        P += catlak(f"camcat2{s}", px + s * 0.5, z0 + 2.2, D + 0.58, 3.6, 1.4, isikli("cam_kirik", (0.86, 0.82, 0.74), 1.0), r, 0, 0.022)
    px = PX / 100 * k
    for i, (z, a) in enumerate(((dn(0, 850, D).z, 0.12), (dn(0, 985, D).z, -0.17))):
        P.append(t.kutu(f"cakili{i}", (0.48, 0.14, 4.1), (px, D - 0.16, z), ah, pah=0.05, bozuk=0.03, tohum=i, don=(0, PI / 2 + a, 0)))
        for q in (-1, 1):
            P.append(t.kure(f"civi{i}{q}", 0.07, (px + q * 1.82, D - 0.27, z - q * 1.82 * math.tan(a)), t.DEMIR(), dilim=12))
    return P


def citalar(ad, px, py, z0, z1, y, mat, ince, kalin):
    P = []
    kemer = [Vector((px + py * 0.97 * math.cos(a), y, z1 + py * 0.97 * math.sin(a))) for a in [PI * i / 40 for i in range(41)]]
    P.append(tup(ad + "_c", [Vector((px + py * 0.97, y, z0 + 0.1))] + kemer + [Vector((px - py * 0.97, y, z0 + 0.1))], kalin, mat, m=12))
    P.append(tup(ad + "_alt", [Vector((px - py, y, z0 + 0.10)), Vector((px + py, y, z0 + 0.10))], kalin, mat, m=12))
    P.append(tup(ad + "_k", [Vector((px + py * 0.45 * math.cos(a), y, z1 + py * 0.45 * math.sin(a))) for a in [PI * i / 30 for i in range(31)]], kalin * 0.5, ince, m=10))
    for u in (-0.45, 0.45):
        P.append(tup(f"{ad}_d{u}", [Vector((px + u * py, y, z0)), Vector((px + u * py, y, z1))], kalin * 0.55, ince, m=10))
    for a in (0.72, PI / 2, PI - 0.72):
        P.append(tup(f"{ad}_i{a:.1f}", [Vector((px + py * q * math.cos(a), y, z1 + py * q * math.sin(a))) for q in (0.45, 0.97)], kalin * 0.5, ince, m=10))
    for i in range(3):
        z = z0 + (z1 - z0) * (i + 1) / 3
        P.append(tup(f"{ad}_y{i}", [Vector((px - py, y - 0.01, z)), Vector((px + py, y - 0.01, z))], kalin * (0.55 if i < 2 else 0.8), ince, m=10))
    return P


def baliksirti(x0, x1, y0, y1, L=2.0, W=0.5, aci=PI / 4):
    """Balıksırtı parke döşemenin tahta merkezleri ve yönleri."""
    ca, sa = math.cos(aci), math.sin(aci)
    N = int(max(x1 - x0, y1 - y0) / W) + 8
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for a in range(-N * 2, N * 2):
        for b in range(-N // 2, N // 2):
            ox, oy = a * W + b * L, a * W - b * L
            for dik, (mx, my) in ((0, (L / 2, W / 2)), (1, (2 * L - W / 2, L / 2))):
                u, v = ox + mx, oy + my
                x, y = cx + u * ca - v * sa, cy + u * sa + v * ca
                if x0 - L / 2 < x < x1 + L / 2 and y0 - L / 2 < y < y1 + L / 2:
                    yield x, y, aci + (PI / 2 if dik else 0)


def zemin():
    P = [t.kutu("z_alt", (26, 15, 0.2), (0, 5.2, -0.30), PARKE_KOYU(), pah=0)]
    m = PARKE()
    for i, (x, y, a) in enumerate(baliksirti(-10.6, 10.6, -1.0, 12.2)):
        P.append(t.kutu(f"z{i}", (0.485, 0.2, 1.985), (x, y, -0.10), m, pah=0.018, don=(PI / 2, 0, a + PI / 2)))
    # Koyu ceviz bordür, iki yanında altın çizgi, köşelerde pati
    al = ALTIN()
    X, y0, y1, g = 6.35, 0.55, 10.95, 0.42
    ko = PARKE_KOYU()
    for i, (a, b, c, d) in enumerate(((-X - g, X + g, y0 - g, y0 + g), (-X - g, X + g, y1 - g, y1 + g), (-X - g, -X + g, y0 - g, y1 + g), (X - g, X + g, y0 - g, y1 + g))):
        yat = b - a > d - c
        P.append(t.kutu(f"zb{i}", (min(b - a, d - c), 0.10, max(b - a, d - c)), ((a + b) / 2, (c + d) / 2, -0.035 + 0.002 * i), ko, pah=0.01, don=(PI / 2, 0, PI / 2 if yat else 0)))
    for i, s in enumerate((1, -1)):
        x, a, b = X + s * g, y0 - s * g, y1 + s * g
        for j, (p, q) in enumerate((((-x, a), (x, a)), ((x, a), (x, b)), ((x, b), (-x, b)), ((-x, b), (-x, a)))):
            u = abs(p[0] - q[0]) + 0.10, abs(p[1] - q[1]) + 0.10
            P.append(t.kutu(f"za{i}{j}", (u[0], u[1], 0.07), ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, -0.005 + 0.004 * (j % 2)), al, pah=0.02))
    yer = lambda x, y: (lambda a, b, h: Vector((x + a, y + b, 0.02 + h * 0.5)))
    for sx in (-1, 1):
        for i, (x, y) in enumerate([(sx * X, y0), (sx * X, y1)] + [(sx * X, y0 + (y1 - y0) * k / 4) for k in (1, 2, 3)] + [(sx * X * k / 3, y1) for k in (1, 2)]):
            P += Y.pati_isle(f"zp{sx}{i}", yer(x, y), 0.62, 0, 0, al, 0.03, zc=1.25, n=18)
    return P


def pencere(yalniz=0):
    P = []
    k = oran(D)
    al = ALTIN()
    gok = bpy.data.materials.get("gok") or Y.gok_malzemesi()
    for s in (-1, 1):
        if yalniz and s != yalniz:
            continue
        px, py = s * PX / 100 * k, PY / 100 * k
        z0, z1 = dn(0, PZ0, D).z, dn(0, PZ1, D).z
        P.append(t.kutu(f"gok{s}", (4.4, 0.05, 8.5), (px, D + 5.0, 6.6), gok, pah=0))
        r = random.Random(5 + s)
        ya, yk = hacimli("agac_a", (0.56, 0.76, 0.22), (0.13, 0.36, 0.12)), hacimli("agac_k", (0.36, 0.62, 0.20), (0.07, 0.25, 0.12))
        for i in range(9):       # bahçe: yuvarlak ağaçlar ve çit
            x = px + (i - 4) * 0.55 + r.uniform(-0.2, 0.2)
            P.append(t.kure(f"cit{s}{i}", r.uniform(0.40, 0.58), (x, D + 3.4, z0 - 0.35 + r.uniform(0, 0.25)), yk if i % 2 else ya, dilim=24))
        for i, (dx, h, rr) in enumerate(((-0.95, 1.55, 0.62), (1.05, 1.20, 0.50))):
            P.append(t.silindir(f"govde{s}{i}", 0.09, 2.2, (px + dx, D + 3.8, z0 + h - 1.1), isikli("agac_g", (0.42, 0.22, 0.10), 0.9), pah=0))
            for j, (a, b, c) in enumerate(((0, 0, 1), (-0.38, -0.18, 0.7), (0.40, -0.12, 0.72), (0.08, 0.42, 0.72))):
                P.append(t.kure(f"tac{s}{i}{j}", rr * c, (px + dx + a * rr * 1.4, D + 3.7 - 0.05 * j, z0 + h + b * rr * 1.4), ya if j % 2 == 0 else yk, dilim=24))
        for i, (dx, h, rr) in enumerate(((0.3, 4.1, 0.42), (-0.7, 3.3, 0.30))):
            for j, (a, b) in enumerate(((-0.7, -0.1), (0, 0.15), (0.75, -0.12))):
                P.append(t.kure(f"bul{s}{i}{j}", rr * (1 if j == 1 else 0.72), (px + dx + a * rr * 1.3, D + 4.5, z0 + h + b * rr), hacimli("bulut", (1.0, 1.0, 0.98), (0.80, 0.82, 0.92)), (1, 0.3, 0.72), dilim=24))
        P += citalar(f"pc{s}", px, py, z0, z1, D + 0.36, al, al, 0.115)
        # Dış altın pervaz ve kilit süsü (duvarın önünde)
        q = pencere_sekli(s, 0.13)[1:]
        P.append(tup(f"pervaz{s}", [Vector((x, D - 0.10, z)) for x, z in ([(px + py + 0.13, z0 + 0.04)] + q[1:] + [(px - py - 0.13, z0 + 0.04)])], 0.15, al, m=14))
        P.append(tup(f"pervaz2{s}", [Vector((x, D - 0.16, z)) for x, z in ([(px + py + 0.33, z0 + 0.04)] + pencere_sekli(s, 0.33)[2:] + [(px - py - 0.33, z0 + 0.04)])], 0.055, al, m=10))
        P.append(t.kure(f"pkilit{s}", 0.17, (px, D - 0.28, z1 + py + 0.16), Y.YAKUT(), (1, 0.6, 1.2), dilim=24))
        P.append(t.halka(f"pkilit_h{s}", 0.20, 0.06, (px, D - 0.25, z1 + py + 0.16), al, don=(PI / 2, 0, 0), olcek=(1, 1.2, 1)))
        # Camda çapraz parıltı
        for i, (dx, w) in enumerate(((-0.55, 0.30), (0.0, 0.13))):
            a = px + dx
            P.append(serit_isik(f"yansi{s}{i}", (a, D + 0.30, z0 + 0.7), (a + 1.1, D + 0.30, z1 + 0.5), w, (1, 1, 1), 0.26))
    if not yalniz:
        hz = 6.5
        for s in (-1, 1):
            for i, (x0, x1, gu) in enumerate(((-88, -12, 0.12), (6, 84, 0.14))):
                a, b = s * PX + x0, s * PX + x1
                kay = -s * 95
                P.append(Y.cizgi_isik(f"huzme{s}{i}", dn(a, 1040, hz), dn(b, 1040, hz), dn(a + kay * 1.5 - 22, 235, hz), dn(b + kay * 1.5 + 22, 235, hz), (1.0, 0.74, 0.40), gu))
    return P


def serit_isik(ad, a, b, w, renk, guc):
    a, b = Vector(a), Vector(b)
    p, sol = [], []
    for i in range(9):
        c = a.lerp(b, i / 8)
        for j in (-1, 1):
            p.append(c + Vector((j * w / 2, 0, 0)))
            sol.append(math.sin(PI * i / 8) ** 0.6)
    o = Y.ag(ad, p, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(8)], saydam_malzeme(f"ser_{renk}_{guc}", renk, guc))
    o.data.attributes.new("sol", "FLOAT", "POINT").data.foreach_set("value", sol)
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    return o


def perde(yalniz=0):
    P = []
    kad, al = Y.KADIFE_MOR(), ALTIN()
    d = D - 0.95
    k = oran(d) / 100
    z = lambda y: dn(0, y, d).z
    for s in (-1, 1):
        if yalniz and s != yalniz:
            continue
        # iç ve dış kanat: üstte toplu, bağda sıkışır, yere kadar iner
        P += Y.perde(f"pi{s}", [(z(440), s * 262 * k), (z(740), s * 236 * k), (z(860), s * 262 * k), (z(1010), s * 300 * k), (z(1190), s * 338 * k)],
                     [(z(440), s * 194 * k), (z(740), s * 200 * k), (z(860), s * 198 * k), (z(1190), s * 192 * k)], z(1190), z(446), d, 3.2, kad, bag=z(742), genlik=0.15, evre=0.5 + s, puskul_boy=0.62)
        P += Y.perde(f"pd{s}", [(z(440), s * 432 * k), (z(740), s * 462 * k), (z(860), s * 440 * k), (z(1010), s * 404 * k), (z(1190), s * 366 * k)],
                     [(z(440), s * 548 * k), (z(740), s * 520 * k), (z(860), s * 540 * k), (z(1190), s * 556 * k)], z(1190), z(446), d, 4.6, kad, bag=z(742), genlik=0.15, evre=0.2 - s, puskul_boy=0.62)
        P += Y.feston(f"fe{s}", (s * 350 * k - 178 * k, z(1200)), (s * 350 * k + 178 * k, z(1200)), 0.62, d - 0.35, kad, boy=0.66)
        for q in (-1, 1):
            P += Y.puskul(f"fp{s}{q}", (s * 350 * k + q * 176 * k, d - 0.55, z(1190)), 1.15, Y.ALTIN_IP())
        P.append(tup(f"korn{s}", [Vector((s * 350 * k - 192 * k, d - 0.35, z(1204))), Vector((s * 350 * k + 192 * k, d - 0.35, z(1204)))], 0.12, al))
        for q in (-1, 1):
            P.append(t.kure(f"kornu{s}{q}", 0.21, (s * 350 * k + q * 196 * k, d - 0.35, z(1204)), al, dilim=24))
        P.append(t.silindir(f"kmad{s}", 0.36, 0.16, (s * 350 * k, d - 0.60, z(1206)), al, don=(PI / 2, 0, 0), pah=0.05))
        P += kulak(f"kmk{s}", s * 350 * k - 0.22, z(1206) + 0.22, 0.34, al, None, d - 0.60, -0.35, 0.3) + kulak(f"kml{s}", s * 350 * k + 0.22, z(1206) + 0.22, 0.34, al, None, d - 0.60, 0.35, 0.3)
        P += pati2(f"kmp{s}", 0.40, (s * 350 * k, d - 0.72, z(1206)), Y.MINE_MOR(), 0.04)
    return P


# ---------------------------------------------------------------- eşyalar (yerel: 1 birim = ekranda 100)
def hali():
    """Kralın bastığı yuvarlak halı; merkezi ayak çizgisinde."""
    yc = doseme_d(150)
    G = Y.grup("hali_g", (0, yc, 0), 1)
    rx, ry = 4.55, 3.35
    al, mor, kir, koy = Y.ALTIN_IP(), Y.KADIFE_MOR(), KIRMIZI(), Y.KADIFE_KOYU()
    P = [leke("hali_go", (0, 0, 0.004), rx * 1.07, ry * 1.07, 0.55, dolu=0.80)]

    def S(x, y, h=0.0):
        return Vector((x, y, 0.07 + 0.010 * math.sin(x * 1.4 + y) + h))

    def bant(ad, a, b, h, m):
        return Y.kalinlastir(izgara(ad, [[S(rx * k * math.cos(f), ry * k * math.sin(f), h) for f in [2 * PI * i / 160 for i in range(160)]] for k in [a + (b - a) * j / 5 for j in range(6)]], m, kapali=True), 0.05)
    P += [bant("h_mor", 0.985, 0.80, 0.0, mor), bant("h_a1", 0.99, 0.955, 0.02, al), bant("h_a2", 0.815, 0.785, 0.02, al), bant("h_kir", 0.80, 0.02, 0.0, kir),
          bant("h_a3", 0.475, 0.455, 0.02, al), bant("h_ic", 0.46, 0.005, 0.012, mor)]
    P.append(halat("h_halat", [S(rx * math.cos(f), ry * math.sin(f), 0.0) for f in [2 * PI * i / 420 for i in range(420)]], 0.085, kapali=True))
    for i in range(16):
        f = 2 * PI * i / 16 + PI / 16
        x, y = rx * 0.885 * math.cos(f), ry * 0.885 * math.sin(f)
        P += Y.pati_isle(f"h_p{i}", lambda a, b, h, x=x, y=y: S(x + a, y + b, 0.03 + h * 0.6), 0.52, 0, 0, al, 0.03, zc=1.0, n=16)
    for i in range(12):
        f = 2 * PI * i / 12
        c, s = math.cos(f), math.sin(f)
        for j, (r0, a, b) in enumerate(((0.635, 0.36, 0.13), (0.535, 0.12, 0.09), (0.735, 0.10, 0.07))):
            P.append(Y.kabarik(f"h_y{i}{j}", lambda u, v, h, c=c, s=s, r0=r0: S(rx * r0 * c + u * c - v * s, ry * r0 * s + u * s + v * c, 0.02 + h), a, b, 0, 0, al if j or i % 2 else mor, 0.03, n=20))
        g = f + PI / 12
        P.append(Y.kabarik(f"h_n{i}", lambda u, v, h, g=g: S(rx * 0.635 * math.cos(g) + u, ry * 0.635 * math.sin(g) + v, 0.02 + h), 0.10, 0.10, 0, 0, al, 0.03, n=16))
    P += Y.pati_isle("h_o", lambda a, b, h: S(a, b, 0.045 + h), 1.95, 0, 0, al, 0.04, zc=1.0, n=40)
    return bag(P, G)


def avize():
    d = 6.0
    m = dn(0, 1092, d)
    G = Y.grup("avize_g", m, oran(d) * 1.18)
    al = ALTIN()
    P = [torna("av_govde", [(-1.02, 0.03), (-0.95, 0.10), (-0.84, 0.07), (-0.74, 0.20), (-0.55, 0.36), (-0.40, 0.30), (-0.32, 0.14), (-0.10, 0.12), (0.10, 0.20), (0.28, 0.16), (0.42, 0.08), (0.75, 0.07), (0.86, 0.16), (0.98, 0.10), (1.06, 0.05)], al, dilim=48)]
    P.append(t.kure("av_tas", 0.13, (0, -0.33, -0.56), Y.YAKUT(), (1, 0.6, 1.2), dilim=24))
    P += zincir2("av_z", (0, 0, 1.08), (0, 0, 6.0), 0.15, 0.040, al)
    kri = bpy.data.materials.get("kristal")
    if not kri:
        kri = Y.cam_malzemesi("kristal", (0.80, 0.86, 1.0), 0.35)
        Y.kontur(kri, (0.38, 0.42, 0.85), 0.75, 0.3, 0.35, 0.1)

    def kristal(ad, x, y, z, b):
        return [torna(ad, [(-1.0 * b, 0.02 * b), (-0.72 * b, 0.27 * b), (-0.5 * b, 0.31 * b), (0, 0.03 * b)], kri, dilim=8, ince=1, yer=(x, y, z)), t.kure(ad + "k", 0.09 * b, (x, y, z + 0.03 * b), al, dilim=12)]
    alev, hale = isikli("alev", (1.0, 0.56, 0.10), 1.25), saydam_malzeme("av_hale", (1.0, 0.72, 0.30), 0.42)
    mum = yap("mum", (1.0, 0.90, 0.72), (0.96, 0.82, 0.62), (0.62, 0.36, 0.2), puruz=0.5, kabart=0.0, isima=(1.0, 0.75, 0.4), isima_gucu=0.15)
    n = 8
    for i in range(n):
        a = 2 * PI * (i + 0.5) / n
        c, s = math.cos(a), math.sin(a)
        q = egri([(0.12, 0, -0.42), (0.55, 0, -0.62), (1.02, 0, -0.52), (1.22, 0, -0.24), (1.18, 0, -0.10)], 40)
        P.append(tup(f"av_k{i}", [Vector((v.x * c, v.x * s, v.z)) for v in q], 0.055, al, m=12))
        q = egri([(0.10, 0, 0.20), (0.34, 0, 0.42), (0.55, 0, 0.30), (0.50, 0, 0.12), (0.38, 0, 0.16)], 30)
        P.append(tup(f"av_u{i}", [Vector((v.x * c, v.x * s, v.z)) for v in q], 0.035, al, m=10))
        x, y = 1.18 * c, 1.18 * s
        P.append(torna(f"av_t{i}", [(-0.12, 0.05), (-0.06, 0.16), (0.0, 0.20), (0.03, 0.21), (0.04, 0.08)], al, yer=(x, y, 0), dilim=28))
        P.append(t.silindir(f"av_m{i}", 0.075, 0.30, (x, y, 0.18), mum, pah=0.02, kenar=20))
        P.append(torna(f"av_a{i}", [(0, 0.02), (0.05, 0.062), (0.11, 0.055), (0.24, 0.006)], alev, yer=(x, y, 0.35), dilim=16))
        P += kristal(f"av_c{i}", x, y, -0.13, 0.30)
        P += kristal(f"av_d{i}", 0.62 * c, 0.62 * s, -0.66, 0.24)
    for r, z in ((1.20, -0.16),):     # kollar arasında sarkan boncuk dizileri
        for i in range(n):
            a0, a1 = 2 * PI * (i + 0.5) / n, 2 * PI * (i + 1.5) / n
            for j in range(1, 8):
                u = j / 8
                a = a0 + (a1 - a0) * u
                P.append(t.kure(f"av_b{i}{j}", 0.040 if j != 4 else 0.058, (r * math.cos(a), r * math.sin(a), z - 0.15 * math.sin(PI * u)), kri if j % 2 == 0 else al, dilim=12))
    for i in range(6):
        a = 2 * PI * i / 6
        P += kristal(f"av_e{i}", 0.30 * math.cos(a), 0.30 * math.sin(a), -0.72, 0.22)
    P += tac("av_tac", 0.24, 0.26, (0, 0, 0.62))
    P += kristal("av_son", 0, 0, -1.02, 0.36)
    bag(P, G)
    for i in range(n):      # alevlerin yumuşak ışıltısı
        a = 2 * PI * (i + 0.5) / n
        o = leke(f"av_h{i}", (1.18 * math.cos(a), 1.18 * math.sin(a) - 0.25, 0.44), 0.27, 0.27, 0.42, (1.0, 0.74, 0.32), "duvar", dolu=0.0)
        P += bag([o], G)
    return P


def zincir2(ad, a, b, boy, kalin, mat):
    P, n = [], int((b[2] - a[2]) / (boy * 1.25))
    for i in range(n + 1):
        P.append(t.halka(f"{ad}{i}", boy * 0.5, kalin, (a[0], a[1], a[2] + i * boy * 1.25), mat, don=(PI / 2, 0, PI / 2 if i % 2 else 0), olcek=(0.72, 1.2, 1)))
    return P


def sisal(ad, r, z0, z1, yer=(0, 0, 0)):
    """Halatla sarılı direk: küçük tümsekler ve hafif büküm."""
    n = max(6, int((z1 - z0) / 0.075))
    s = []
    for i in range(n * 6 + 1):
        z = z0 + (z1 - z0) * i / (n * 6)
        h = []
        for k in range(56):
            f = 2 * PI * k / 56
            u = i / 6 + k / 56
            e = abs(math.sin(PI * u))
            h.append(Vector((yer[0] + (r * (0.90 + 0.13 * e ** 0.6)) * math.cos(f), yer[1] + (r * (0.90 + 0.13 * e ** 0.6)) * math.sin(f), yer[2] + z)))
        s.append(h)
    return izgara(ad, s, SISAL(), kapali=True, kapak=True)


def minder(ad, rx, ry, h, z, mat, yer=(0, 0), kordon=True, us=2.6):
    """Şişkin yuvarlak köşeli minder, ek yerinde altın kordon."""
    s, n = [], 72
    for i in range(17):
        a = -PI / 2 + PI * i / 16
        k = max(0.02, math.cos(a)) ** 0.45
        s.append([Vector((yer[0] + x, yer[1] + y, z + h / 2 + h / 2 * math.sin(a))) for x, y in Y.ust_elips(rx * k, ry * k, n, us)])
    P = [izgara(ad, s, mat, kapali=True, kapak=True)]
    if kordon:
        P.append(halat(ad + "_k", [Vector((yer[0] + x, yer[1] + y, z + h / 2)) for x, y in Y.ust_elips(rx * 1.005, ry * 1.005, 260, us)], 0.035, kapali=True))
    return P


def kat(ad, rx, ry, z, x=0.0, y=0.0):
    """Kule katı: altın kenarlı mor platform + şişkin minder."""
    P = [Y.kalinlastir(izgara(ad, [[Vector((x + a * k, y + b * k, z)) for a, b in Y.ust_elips(rx, ry, 64, 2.8)] for k in (1, 0.6, 0.02)], PELUS(), kapali=True), 0.14)]
    P.append(tup(ad + "_a", [Vector((x + a, y + b, z)) for a, b in Y.ust_elips(rx + 0.01, ry + 0.01, 96, 2.8)], 0.085, ALTIN(), True, m=12))
    P += minder(ad + "_m", rx * 0.90, ry * 0.88, 0.24, z + 0.06, PELUS(), (x, y), False)
    return P


def kule():
    G = esya("kule", -412, 322)
    al = ALTIN()
    P = [leke("kule_g", (0.05, -0.05, 0.01), 1.06, 1.05, 0.62)]
    P += kat("k0", 0.90, 0.72, 0.10)
    P += [sisal("kd1", 0.145, 0.2, 2.05, (-0.50, 0.15, 0)), sisal("kd2", 0.145, 0.2, 3.5, (0.48, 0.30, 0))]
    # Kedi evi: kemer kapılı, kulaklı
    ev = [t.kutu("ev", (1.02, 0.80, 0.94), (0.05, -0.02, 0.78), PELUS(), pah=0.20, dilim=8)]
    ev += [t.silindir("ev_kapi", 0.30, 0.05, (0.05, -0.43, 0.70), Y.AGIZ(), don=(PI / 2, 0, 0)), t.halka("ev_h", 0.315, 0.052, (0.05, -0.45, 0.70), al, don=(PI / 2, 0, 0))]
    ev += kulak("ev_k1", -0.28, 1.16, 0.40, PELUS(), PELUS_KREM(), -0.05, -0.18, 0.35) + kulak("ev_k2", 0.38, 1.16, 0.40, PELUS(), PELUS_KREM(), -0.05, 0.18, 0.35)
    ev += pati2("ev_p", 0.24, (0.05, -0.44, 1.10), al, 0.03)
    P += ev
    P += kat("k1", 0.66, 0.56, 2.08, -0.28, 0.02)
    P += [sisal("kd3", 0.135, 2.2, 4.55, (-0.42, 0.18, 0))]
    P += kat("k2", 0.62, 0.52, 3.42, 0.34, 0.10)
    # Tepe: taçlı yuva sepeti
    P += [t.silindir("kt_a", 0.30, 0.10, (-0.22, 0.12, 4.52), al, pah=0.04)]
    s = [[Vector((-0.10 + r * math.cos(f), 0.10 + r * 0.86 * math.sin(f), 4.58 + z)) for f in [2 * PI * i / 72 for i in range(72)]]
         for z, r in ((0.0, 0.42), (0.03, 0.56), (0.14, 0.68), (0.30, 0.73), (0.40, 0.72), (0.44, 0.66), (0.40, 0.60), (0.26, 0.56), (0.18, 0.30), (0.17, 0.02))]
    P.append(izgara("kt", s, PELUS(), kapali=True))
    P.append(halat("kt_h", [Vector((-0.10 + 0.70 * math.cos(f), 0.10 + 0.60 * math.sin(f), 5.03)) for f in [2 * PI * i / 240 for i in range(240)]], 0.045, kapali=True))
    P += minder("kt_m", 0.55, 0.47, 0.26, 4.78, PELUS_KREM(), (-0.10, 0.10), False)
    P += pati2("kt_p", 0.34, (-0.10, -0.56, 4.80), al, 0.04, don=(-0.18, 0, 0))
    # Direk halkaları, sarkan ponpon ve balık
    for i, (x, y, z) in enumerate(((-0.50, 0.15, 0.24), (-0.50, 0.15, 1.96), (0.48, 0.30, 1.42), (0.48, 0.30, 3.30), (-0.42, 0.18, 2.42), (-0.42, 0.18, 4.42))):
        P.append(t.halka(f"kh{i}", 0.150, 0.045, (x, y, z), al))
    for i, (x, z0, z1, m) in enumerate(((0.62, 3.30, 2.72, 0), (-0.72, 1.96, 1.52, 1))):
        P.append(tup(f"kip{i}", [Vector((x, -0.40, z0 + (z1 - z0) * j / 8)) for j in range(9)], 0.017, Y.ALTIN_IP(), m=8))
        if m == 0:
            P.append(t.kure("ponpon", 0.17, (x, -0.40, z1 - 0.13), PELUS_KREM(), dilim=32))
            P.append(t.halka("ponpon_h", 0.05, 0.022, (x, -0.40, z1 + 0.03), al, don=(PI / 2, 0, 0)))
        else:
            P += balikcik("kbal", (x, -0.42, z1 - 0.20), 0.36, TURKUAZ(), don=PI / 2)
    # Rampa merdiveni
    for q in (-0.13, 0.13):
        P.append(tup(f"mer{q}", [Vector((-0.55 + q, -0.62, 0.22)), Vector((-0.72 + q, -0.30, 1.98))], 0.032, al, m=10))
    for i in range(5):
        u = (i + 0.7) / 5.4
        P.append(tup(f"bas{i}", [Vector((-0.55 - 0.17 * u + q, -0.62 + 0.32 * u, 0.22 + 1.76 * u)) for q in (-0.13, 0.13)], 0.030, SISAL(), m=10))
    return bag(P, G)


def balikcik(ad, yer, boy, mat, don=0.0, ayna=1, yuzgec=None, goz=True):
    """Yandan görünen tombul balık (oyuncak ve akvaryum). don: ekran düzleminde açı."""
    G = Y.grup(ad + "_g", yer, 1, (0, -don, 0))
    y = yuzgec or ALTIN()
    b, a = boy, ayna
    P = [t.kure(ad + "_b", 0.34 * b, (0, 0, 0), mat, (1.25, 0.55, 0.88), dilim=32)]
    kuy = [(-0.30 * a, 0.0), (-0.52 * a, 0.27), (-0.70 * a, 0.25), (-0.58 * a, 0.0), (-0.70 * a, -0.25), (-0.52 * a, -0.27)]
    P.append(t.cokgen(ad + "_k", [(p.x * b, p.z * b) for p in egri([(x, 0, z) for x, z in kuy], 36, True)], 0.03 * b, (0, 0, 0), y, pah=0.03 * b))
    ust = [(0.16 * a, 0.24), (-0.04 * a, 0.46), (-0.22 * a, 0.38), (-0.22 * a, 0.18)]
    P.append(t.cokgen(ad + "_u", [(p.x * b, p.z * b) for p in egri([(x, 0, z) for x, z in ust], 24, True)], 0.03 * b, (0, 0, 0), y, pah=0.03 * b))
    P.append(t.kure(ad + "_y", 0.11 * b, (-0.04 * a * b, -0.18 * b, -0.10 * b), y, (1.2, 0.4, 0.7), (0, 0.5 * a, 0), dilim=16))
    if goz:
        P.append(t.kure(ad + "_g1", 0.085 * b, (0.22 * a * b, -0.135 * b, 0.07 * b), SUTLU(), (1, 0.6, 1), dilim=16))
        P.append(t.kure(ad + "_g2", 0.052 * b, (0.24 * a * b, -0.185 * b, 0.07 * b), Y.AGIZ(), (1, 0.5, 1), dilim=12))
    return Y.bagla(P, G)


def yatak():
    G = esya("yatak", 357, 250)
    al, pel = ALTIN(), PELUS()
    P = [leke("yat_g", (0, -0.05, 0.008), 1.56, 1.42, 0.62)]
    rx, ry = 1.34, 1.18
    H = lambda f, r=1.0, z=0.0: Vector((rx * r * math.cos(f), ry * r * math.sin(f), z))
    P.append(Y.kalinlastir(izgara("yat_t", [[H(f, k, 0.12) for f in [2 * PI * i / 96 for i in range(96)]] for k in (1.0, 0.5, 0.02)], al, kapali=True), 0.16))
    P.append(tup("yat_ta", [H(2 * PI * i / 120, 1.0, 0.12) for i in range(120)], 0.10, al, True))
    for i in range(5):
        f = -PI / 2 + (i - 2) * 0.62
        P.append(t.kure(f"yat_a{i}", 0.13, H(f, 0.95, 0.06), al, (1, 1, 0.75), dilim=20))
    # Kenar yastığı: arkada yükselen, boğumlu kadife
    s, n, m = [], 168, 28
    for i in range(n):
        f = 2 * PI * i / n
        arka = 0.5 + 0.5 * math.sin(f)
        r = 0.27 + 0.10 * arka
        bog = 1 - 0.10 * abs(math.cos(f * 7)) ** 10
        c = H(f, 0.84, 0.38 + 0.20 * arka)
        yon = Vector((math.cos(f), math.sin(f), 0))
        s.append([c + yon * (r * bog * math.cos(q)) + Vector((0, 0, r * bog * (1.0 + 0.35 * arka) * math.sin(q))) for q in [2 * PI * j / m for j in range(m)]])
    s.append(s[0])
    P.append(izgara("yat_k", s, pel, kapali=True))
    P.append(halat("yat_h", [H(f, 0.84 + (0.27 + 0.10 * (0.5 + 0.5 * math.sin(f))) / 1.30, 0.36 + 0.16 * (0.5 + 0.5 * math.sin(f))) for f in [2 * PI * i / 420 for i in range(420)]], 0.045, kapali=True))
    # İç minder: kapitone kırmızı kadife
    def M(x, y):
        k = min(1.0, math.hypot(x / (rx * 0.74), y / (ry * 0.74)))
        dg = 0.045 * (abs(math.sin((x + y) * 4.6)) ** 0.5 + abs(math.sin((x - y) * 4.6)) ** 0.5)
        return Vector((x, y, 0.36 + 0.17 * (1 - k ** 3) + dg * (1 - k ** 4)))
    P.append(izgara("yat_m", [[M(rx * 0.76 * k * math.cos(f), ry * 0.76 * k * math.sin(f)) for f in [2 * PI * i / 160 for i in range(160)]] for k in [1 - j / 44 * 0.995 for j in range(45)]], KIRMIZI(), kapali=True))
    q = PI / 4.6
    for i in range(-4, 5):
        for j in range(-4, 5):
            x, y = (i + j) * q / 2, (i - j) * q / 2
            if math.hypot(x / rx, y / ry) < 0.60:
                P.append(t.kure(f"yat_d{i}{j}", 0.036, M(x, y) + Vector((0, 0, 0.0)), al, dilim=12))
    # Başlık: kedi kulaklı altın çerçeve, taç
    yb = ry * 0.86
    kd = [(-1.02, 0.30), (-1.06, 0.95), (-0.92, 1.30), (-0.78, 1.72), (-0.42, 1.52), (0, 1.60), (0.42, 1.52), (0.78, 1.72), (0.92, 1.30), (1.06, 0.95), (1.02, 0.30)]
    e = egri([(x, 0, z * 0.90) for x, z in kd], 120)
    P.append(t.cokgen("yat_b", [(v.x, v.z) for v in e], 0.14, (0, yb, 0), pel, pah=0.08))
    P.append(tup("yat_bc", [Vector((v.x * 1.02, yb - 0.08, v.z * 1.02)) for v in e], 0.075, al, m=14))
    P += pati2("yat_p", 0.52, (0, yb - 0.20, 1.18), al, 0.05)
    P += tac("yat_tac", 0.27, 0.32, (0, yb - 0.02, 1.47))
    # Küçük kare yastık
    ys = Y.yastik("yat_y", (0.50, 0.34, 0.80), 0.66, 0.34, PELUS_KREM(), al, (R(62), R(-10), R(-16)))
    P += ys
    return bag(P, G)


def akvaryum():
    d = D - 0.85
    G = esya("akv", 366, 0, d)
    al = ALTIN()
    taban = GOZ * d / (30 + d)        # zeminin ekrandaki yeri (birim)
    P = [leke("akv_g", (0, 0, 0.01), 1.5, 0.75, 0.55)]
    # Konsol: kıvrık ayaklı krem dolap
    P.append(t.kutu("akv_k", (2.34, 0.80, 0.62), (0, 0, 0.60), KREM(), pah=0.09, dilim=4))
    P.append(t.kutu("akv_ks", (2.56, 0.98, 0.15), (0, 0, 0.98), al, pah=0.06))
    P.append(t.kutu("akv_ka", (2.44, 0.88, 0.10), (0, 0, 0.29), al, pah=0.04))
    for s in (-1, 1):
        P.append(t.kure(f"akv_a{s}", 0.16, (s * 1.05, -0.34, 0.13), al, (0.9, 0.9, 1.05), dilim=24))
        P.append(tup(f"akv_kp{s}", [Vector((s * 0.56 + a, -0.42, 0.62 + b)) for a, b in Y.ust_elips(0.47, 0.19, 60, 6)], 0.026, al, True, m=8))
        P += pati2(f"akv_kd{s}", 0.24, (s * 0.56, -0.43, 0.62), al, 0.03)
    # Su kutusu
    z0, h, w = 1.06, 1.86, 1.17
    su = bpy.data.materials.new("su")
    su.use_nodes = True
    n, l = su.node_tree.nodes, su.node_tree.links
    n.clear()
    cik, e, k, sp, mr, r = [n.new(x) for x in ("ShaderNodeOutputMaterial", "ShaderNodeEmission", "ShaderNodeTexCoord", "ShaderNodeSeparateXYZ", "ShaderNodeMapRange", "ShaderNodeValToRGB")]
    l.new(k.outputs["Object"], sp.inputs[0])
    l.new(sp.outputs["Z"], mr.inputs["Value"])
    mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = -h / 2, h / 2
    l.new(mr.outputs[0], r.inputs[0])
    el = r.color_ramp.elements
    el[0].position, el[0].color = 0.0, (0.015, 0.16, 0.36, 1)
    el[1].position, el[1].color = 1.0, (0.40, 0.86, 0.92, 1)
    el.new(0.55).color = (0.05, 0.45, 0.68, 1)
    l.new(r.outputs[0], e.inputs[0])
    l.new(e.outputs[0], cik.inputs[0])
    P.append(t.kutu("akv_su", (2 * w, 0.04, h), (0, 0.34, z0 + h / 2), su, pah=0))
    for s in (-1, 1):
        P.append(t.kutu(f"akv_sy{s}", (0.04, 0.70, h), (s * w, 0, z0 + h / 2), su, pah=0))
    # Işık perdeleri, kum, taş, bitki, küçük kale
    for i, x in enumerate((-0.75, -0.2, 0.35, 0.8)):
        P.append(serit_isik(f"akv_i{i}", (x - 0.25, 0.28, z0 + 0.3), (x + 0.12, 0.28, z0 + h), 0.20, (0.85, 1.0, 1.0), 0.14))
    kum = yap("kum", (0.98, 0.76, 0.42), (0.86, 0.58, 0.28), (0.40, 0.2, 0.12), puruz=0.9, kabart=0.3, desen=9.0, uzak=0.2)
    P.append(izgara("akv_kum", [[Vector((-w + 2 * w * i / 40, -0.34 + 0.68 * j / 10, z0 + 0.16 + 0.05 * math.sin(i * 0.5 + j) + 0.02 * j)) for i in range(41)] for j in range(11)], kum))
    P.append(t.kutu("akv_kum2", (2 * w, 0.05, 0.2), (0, -0.33, z0 + 0.08), kum, pah=0))
    r_ = random.Random(6)
    for i in range(12):
        P.append(t.kure(f"akv_c{i}", r_.uniform(0.04, 0.085), (r_.uniform(-1.05, 1.05), r_.uniform(-0.3, 0.0), z0 + 0.21), (PELUS_KREM(), Y.MINE_MOR(), TURKUAZ())[i % 3], (1, 1, 0.8), dilim=14))
    yos = [yap("yosun1", (0.20, 0.72, 0.22), (0.08, 0.48, 0.16), (0.02, 0.16, 0.12), puruz=0.5, kabart=0.0, kenar=0.5), yap("yosun2", (0.85, 0.22, 0.52), (0.62, 0.10, 0.40), (0.25, 0.02, 0.2), puruz=0.5, kabart=0.0, kenar=0.5)]
    for x0, n_, by, m in ((-0.80, 6, 1.10, 0), (0.86, 6, 0.95, 0), (-0.52, 5, 0.50, 1), (0.68, 4, 0.42, 1)):
        for i in range(n_):
            x, f = x0 + (i - n_ / 2) * 0.065, r_.uniform(0, 6)
            b = by * r_.uniform(0.6, 1.05)
            P.append(tup(f"akv_y{x0}{i}", [Vector((x + 0.07 * math.sin(u * 5 + f) * u + (i - n_ / 2) * 0.03 * u, 0.10 - 0.03 * i, z0 + 0.15 + b * u)) for u in [j / 12 for j in range(13)]], 0.042, yos[m], m=8, yaricap=lambda u: 0.5 + 0.8 * math.sin(PI * min(1, 0.15 + 0.85 * u))))
    tas = LILA()
    kx = 0.22
    for x, hh, rr in ((-0.20, 0.44, 0.115), (0.20, 0.44, 0.115), (0.0, 0.62, 0.14)):
        P.append(t.silindir(f"kale{x}", rr, hh, (kx + x, 0.05, z0 + 0.15 + hh / 2), tas, pah=0.02))
        P.append(torna(f"kalec{x}", [(0, rr * 1.35), (0.03, rr * 1.35), (0.26, 0.01)], Y.MINE_MOR(), yer=(kx + x, 0.05, z0 + 0.15 + hh), dilim=32, ince=1))
        P.append(t.kure(f"kalet{x}", 0.03, (kx + x, 0.05, z0 + 0.43 + hh), al, dilim=10))
    P.append(t.kutu("kale_k", (0.18, 0.06, 0.24), (kx, -0.09, z0 + 0.27), Y.AGIZ(), pah=0.07))
    sar = EMAYE("sari", (1.0, 0.66, 0.08))
    for i, (x, z, b, m, dd, a, yy) in enumerate(((-0.45, 1.24, 0.74, TURUNCU(), 0.10, 1, sar), (0.55, 1.46, 0.60, EMAYE("mavi", (0.12, 0.30, 0.90)), -0.12, -1, sar), (0.72, 0.92, 0.48, sar, 0.12, -1, TURUNCU()),
                                                    (-0.66, 0.66, 0.46, EMAYE("pembe", (0.95, 0.25, 0.48)), -0.08, 1, sar), (0.06, 1.60, 0.38, EMAYE("mor", (0.55, 0.18, 0.85)), 0.05, 1, sar))):
        P += balikcik(f"ab{i}", (x, -0.12, z0 + z), b, m, dd, a, yy)
    kab = isikli("kabarcik", (0.86, 1.0, 1.0), 0.95)
    for i in range(13):
        P.append(t.halka(f"kab{i}", r_.uniform(0.022, 0.048), 0.010, (r_.choice((-0.18, 0.93, -0.95)) + r_.uniform(-0.06, 0.06), -0.25, z0 + r_.uniform(0.5, 1.7)), kab, don=(PI / 2, 0, 0)))
    # Altın çerçeve, kulaklı tepelik, cam parıltısı
    P.append(tup("akv_c", [Vector((a, -0.38, z0 + h / 2 + b)) for a, b in Y.ust_elips(w + 0.07, h / 2 + 0.06, 200, 12)], 0.078, al, True, m=16))
    P.append(tup("akv_ci", [Vector((a, -0.44, z0 + h / 2 + b)) for a, b in Y.ust_elips(w - 0.04, h / 2 - 0.05, 160, 12)], 0.030, al, True, m=8))
    zt = z0 + h + 0.07
    P.append(t.kutu("akv_ust", (2 * w + 0.30, 0.86, 0.13), (0, 0, zt + 0.02), al, pah=0.05))
    for s in (-1, 1):
        P += kulak(f"akv_ku{s}", s * 0.92, zt + 0.06, 0.36, al, Y.MINE_MOR(), -0.25, s * 0.12, 0.3)
        P.append(kivrim(f"akv_kv{s}", (s * 0.62, -0.32, zt + 0.13), 0.15, -s, 0.032, al, don=0 if s < 0 else PI))
        for zz in (z0 + 0.02, z0 + h):
            P.append(t.kure(f"akv_t{s}{zz}", 0.115, (s * (w + 0.05), -0.42, zz), al, dilim=20))
    P += balikcik("akv_arma", (0, -0.30, zt + 0.25), 0.44, al, 0, 1, goz=False)
    P.append(serit_isik("akv_p1", (-0.95, -0.42, z0 + 0.35), (-0.35, -0.42, z0 + h - 0.12), 0.20, (1, 1, 1), 0.17))
    P.append(serit_isik("akv_p2", (-0.62, -0.42, z0 + 0.35), (-0.08, -0.42, z0 + h - 0.12), 0.07, (1, 1, 1), 0.22))
    return bag(P, G)


def tirmalama():
    G = esya("tir", -322, 226)
    al = ALTIN()
    P = [leke("tir_g", (0, 0, 0.008), 0.62, 0.66, 0.6)]
    P.append(torna("tir_t", [(0.0, 0.46), (0.05, 0.49), (0.14, 0.49), (0.20, 0.44), (0.21, 0.20)], PELUS(), dilim=72))
    P.append(tup("tir_ta", halka_n(0.485, z=0.06), 0.045, al, True, m=12))
    P.append(sisal("tir_d", 0.185, 0.22, 1.30))
    P.append(t.halka("tir_h1", 0.20, 0.055, (0, 0, 0.26), al))
    P.append(t.halka("tir_h2", 0.20, 0.055, (0, 0, 1.28), al))
    P.append(torna("tir_b", [(1.28, 0.16), (1.36, 0.25), (1.44, 0.28), (1.48, 0.20)], al, dilim=48))
    P.append(t.kure("tir_k", 0.255, (0, 0, 1.66), al, (1.08, 1, 0.92), dilim=48))
    P += kulak("tir_ku1", -0.155, 1.82, 0.22, al, Y.MINE_MOR(), -0.02, -0.30, 0.45) + kulak("tir_ku2", 0.155, 1.82, 0.22, al, Y.MINE_MOR(), -0.02, 0.30, 0.45)
    P += pati2("tir_p", 0.24, (0, -0.255, 1.65), Y.MINE_MOR(), 0.03, don=(-0.05, 0, 0))
    return bag(P, G)


def yumaklar():
    G = esya("yum", -424, 92)
    P = [leke("yum_g", (0, 0, 0.008), 0.90, 0.80, 0.6)]
    S = Y.grup("sepet_olcek", (-0.04, 0.05, 0), 0.60)
    P += bag(Y.sepet(0, 0), S)
    S2 = Y.grup("kacak_olcek", (0.52, -0.58, 0.20), 0.60)
    kir = Y.YUN()
    top = Y.yumak_topu("kacak", (0, 0, 0), 0.33, 0.052, kir, nf=360)
    top.append(Y.iplik("kacak_ip", egri([(-0.05, -0.20, -0.29), (-0.45, -0.30, -0.28), (-0.80, 0.0, -0.28), (-1.15, -0.25, -0.28), (-1.48, 0.0, -0.28)], 130), 0.045, kir, m=18))
    P += bag(top, S2)
    P.append(leke("yum_g2", (0.52, -0.58, 0.01), 0.27, 0.28, 0.5))
    # Fiyonk
    fy = PELUS()
    for s in (-1, 1):
        P.append(t.kure(f"fiy{s}", 0.15, (-0.04 + s * 0.15, -0.50, 0.48), fy, (1.15, 0.5, 0.75), (0, s * -0.3, 0), dilim=28))
    P.append(t.kure("fiy_o", 0.075, (-0.04, -0.58, 0.48), ALTIN(), (1, 0.7, 1), dilim=20))
    return bag(P, G)


def tablo():
    """Oval altın çerçevede taçlı kraliyet balığı portresi."""
    m = dn(0, 770, D - 0.2)
    G = Y.grup("tablo_g", m, oran(D - 0.2))
    al = ALTIN()
    rx, rz = 1.18, 1.02
    ov = lambda k=0.0, n=240: Y.ust_elips(rx + k, rz + k, n, 2.25)
    P = [leke("tab_g", (0.05, 0.14, -0.12), rx + 0.50, rz + 0.48, 0.5, duzlem="duvar", us=2.2, dolu=0.74)]
    tuval = yap("tuval", (0.10, 0.52, 0.62), (0.03, 0.27, 0.46), (0.01, 0.08, 0.20), puruz=0.6, kabart=0.08, kenar=0.1, desen=0.8, ao_koyu=0.8, uzak=0.35)
    P.append(t.cokgen("tab_t", ov(0.06), 0.04, (0, 0.02, 0), tuval, pah=0))
    # Tuvalde ışık halkası, deniz dalgaları ve kabarcıklar
    P.append(leke("tab_i", (0, -0.03, 0.10), 1.0, 0.86, 0.55, (0.62, 0.96, 0.92), "duvar", dolu=0.1))
    for i, (z, r) in enumerate(((-0.52, (0.03, 0.34, 0.58)), (-0.68, (0.02, 0.24, 0.48)))):
        q = [(x, z + 0.055 * math.sin(x * 9 + i * 2)) for x in [-1.1 + 2.2 * j / 80 for j in range(81)]]
        q = [(x, y) for x, y in q if abs(x / (rx + 0.04)) ** 2.25 + abs(y / (rz + 0.04)) ** 2.25 < 1]
        alt = [(x, y) for x, y in ov(0.02) if y < q[0][1] - 0.01]
        alt = sorted(alt, key=lambda p: -p[0])
        P.append(t.cokgen(f"dalga{i}", q + alt, 0.03, (0, -0.05 - 0.04 * i, 0), EMAYE(f"dalga{i}", r), pah=0.012))
    P += balikcik("portre", (-0.03, -0.24, -0.08), 1.42, EMAYE("kral_balik", (0.10, 0.44, 0.92)), 0.06, 1, al)
    for i in range(7):      # altın pullar
        x, z = -0.36 + 0.13 * (i % 4) + (0.065 if i > 3 else 0), -0.02 + (0.12 if i > 3 else 0)
        P.append(tup(f"portre_p{i}", [Vector((x + 0.055 * math.cos(a), -0.24 - 0.262 * math.sqrt(max(0.05, 1 - ((x + 0.03) / 0.60) ** 2 - ((z + 0.08) / 0.42) ** 2)) - 0.005, z + 0.055 * math.sin(a))) for a in [-PI / 2 + PI * j / 10 - PI for j in range(11)]], 0.013, al, m=8))
    P += tac("portre_t", 0.21, 0.25, (0.16, -0.26, 0.30), don=(-0.08, 0.18, 0))
    P.append(tup("portre_a", [Vector((0.42 + 0.07 * math.cos(a), -0.44, -0.16 + 0.055 * math.sin(a))) for a in [PI + PI * i / 12 for i in range(13)]], 0.018, Y.AGIZ(), m=8))
    for i, (x, z, r) in enumerate(((0.72, 0.18, 0.055), (0.80, 0.36, 0.038), (0.70, 0.50, 0.028), (-0.80, 0.42, 0.040), (-0.70, 0.58, 0.026))):
        P.append(t.halka(f"tab_k{i}", r, 0.012, (x, -0.10, z), isikli("kabarcik", (0.86, 1.0, 1.0), 0.95), don=(PI / 2, 0, 0)))
    # Çerçeve: iç bilezik, geniş gövde, burgulu kordon, inci dizisi
    P.append(tup("tab_c2", [Vector((a, -0.10, b)) for a, b in ov(-0.01)], 0.045, al, True, m=12))
    P.append(tup("tab_c0", [Vector((a, -0.04, b)) for a, b in ov(0.17)], 0.165, al, True, m=20))
    P.append(halat("tab_c1", [Vector((a, -0.03, b)) for a, b in ov(0.33, 620)], 0.060, kapali=True))
    for i, (a, b) in enumerate(ov(0.17, 28)):
        P.append(t.kure(f"tab_n{i}", 0.052 if i % 7 else 0.10, (a, -0.21, b), al if i % 7 else Y.YAKUT(), (1, 0.7, 1), dilim=16))
    for s in (-1, 1):
        P += kulak(f"tab_ku{s}", s * 0.70, rz + 0.18, 0.46, al, Y.MINE_MOR(), 0.0, s * 0.42, 0.35)
        P.append(kivrim(f"tab_kv{s}", (s * 0.34, -0.10, -(rz + 0.36)), 0.17, s, 0.040, al, don=0 if s < 0 else PI))
    P.append(t.kure("tab_alt", 0.12, (0, -0.12, -(rz + 0.36)), al, dilim=24))
    P += tac("tab_tac", 0.30, 0.32, (0, -0.06, rz + 0.28))
    return bag(P, G)


def mama():
    G = esya("mama", -268, 96)
    al, mor = ALTIN(), Y.MINE_MOR()
    P = [leke("mam_g", (0, 0.1, 0.006), 0.86, 1.15, 0.5)]
    # Süt çeşmesi: iki katlı, tepesinde balık
    F = Y.grup("cesme", (0.10, 0.74, 0), 1.08)
    sut = SUTLU()
    c = [torna("ces_t", [(0, 0.36), (0.05, 0.40), (0.10, 0.36), (0.14, 0.16), (0.24, 0.12)], al, dilim=48)]
    for i, (z, r) in enumerate(((0.24, 0.52), (0.66, 0.29))):
        c.append(torna(f"ces_k{i}", [(z, 0.10), (z + 0.03, r * 0.62), (z + 0.10, r * 0.92), (z + 0.17, r * 1.02), (z + 0.19, r * 1.0), (z + 0.17, r * 0.90)], al, dilim=56))
        c.append(t.silindir(f"ces_s{i}", r * 0.92, 0.03, (0, 0, z + 0.182), sut, pah=0.01))
        c.append(t.silindir(f"ces_m{i}", 0.075, 0.46, (0, 0, z + 0.30), al, pah=0.02))
    for i in range(8):      # üst kâseden taşan süt ipleri
        a = -PI / 2 + i * PI / 4
        q = egri([(0.22, 0, 0.825), (0.30, 0, 0.845), (0.355, 0, 0.76), (0.385, 0, 0.58), (0.39, 0, 0.40)], 28)
        c.append(tup(f"ces_d{i}", [Vector((v.x * math.cos(a), v.x * math.sin(a), v.z)) for v in q], 0.042, sut, m=10, yaricap=lambda u: 1.25 - 0.45 * math.sin(PI * u)))
        c.append(t.halka(f"ces_h{i}", 0.065, 0.014, (0.39 * math.cos(a), 0.39 * math.sin(a), 0.415), sut))
    c.append(t.kure("ces_top", 0.10, (0, 0, 0.93), al, dilim=24))
    c += balikcik("ces_b", (0, 0, 1.13), 0.44, al, 0.7, -1, goz=False)
    P += bag(c, F)
    # İki altın kâse: biri mama, biri balıklı
    r = random.Random(2)
    for no, (x, y, m) in enumerate(((-0.30, -0.18, 0), (0.33, -0.36, 1))):
        k = 0.34
        P.append(torna(f"kase{no}", [(0, k * 0.80), (0.04, k * 0.86), (0.18, k * 0.98), (0.24, k * 1.04), (0.27, k * 1.02), (0.25, k * 0.90), (0.18, k * 0.84)], al, yer=(x, y, 0), dilim=64))
        P.append(tup(f"kase_b{no}", [v + Vector((x, y, 0.10)) for v in halka_n(k * 0.93)], 0.030, mor, True, m=10))
        P += pati2(f"kase_p{no}", 0.15, (x, y - k * 0.96, 0.15), mor, 0.02)
        P.append(t.kure(f"kase_i{no}", k * 0.88, (x, y, 0.19), yap("mama_ic", (0.62, 0.30, 0.10), (0.42, 0.17, 0.05), (0.18, 0.05, 0.02), puruz=0.7), (1, 1, 0.42), dilim=32))
        ren = [TURUNCU(), yap("kur1", (0.80, 0.42, 0.13), (0.62, 0.28, 0.07), (0.25, 0.08, 0.02), puruz=0.6, uzak=0.1), EMAYE("pembe", (0.95, 0.38, 0.45))]
        for i in range(26):
            a, q = i * 2.4, k * 0.80 * math.sqrt((i + 0.5) / 26)
            zz = 0.20 + 0.14 * math.sqrt(max(0, 1 - (q / (k * 0.88)) ** 2)) * 1.0
            if m and i % 3 == 0:
                P += balikcik(f"mb{no}{i}", (x + q * math.cos(a), y + q * math.sin(a) - 0.02, zz + 0.06), 0.25, ren[i % 2 * 2], r.uniform(-0.5, 0.5), r.choice((-1, 1)), ren[i % 2 * 2], goz=False)
            else:
                P.append(t.kure(f"mk{no}{i}", 0.056, (x + q * math.cos(a), y + q * math.sin(a), zz + 0.02), ren[i % 3], (1.15, 1.0, 0.75), (r.uniform(-1, 1), r.uniform(-1, 1), 0), dilim=14))
    return bag(P, G)


def oyuncak():
    """Kurmalı altın-mor oyuncak tren: kedi yüzlü lokomotif ve yük dolu iki vagon."""
    G = esya("oyn", 357, 88)
    al, mor, kir = ALTIN(), Y.MINE_MOR(), EMAYE("kirmizi", (0.80, 0.06, 0.09))
    P = [leke("oyn_g", (0, 0, 0.006), 1.62, 0.62, 0.5)]
    tah = yap("ray_tahta", (0.72, 0.42, 0.19), (0.54, 0.27, 0.10), (0.2, 0.07, 0.03), puruz=0.5, kabart=0.1, kenar=0.6)
    for i in range(12):
        P.append(t.kutu(f"trv{i}", (0.12, 0.70, 0.06), (-1.38 + 2.76 * i / 11, 0, 0.03), tah, pah=0.02))
    for s in (-1, 1):
        P.append(tup(f"ray{s}", [Vector((-1.46 + 2.92 * i / 20, s * 0.22, 0.085)) for i in range(21)], 0.028, al, m=10))

    def teker(ad, x, r):
        c = []
        for s in (-1, 1):
            c.append(t.silindir(f"{ad}{s}", r, 0.07, (x, s * 0.27, 0.11 + r), kir, don=(PI / 2, 0, 0), pah=0.02))
        c.append(t.halka(f"{ad}h", r * 0.98, 0.030, (x, -0.31, 0.11 + r), al, don=(PI / 2, 0, 0)))
        c.append(t.kure(f"{ad}g", r * 0.32, (x, -0.32, 0.11 + r), al, (1, 0.6, 1), dilim=16))
        return c
    # Lokomotif (sola bakar)
    P += teker("t1", -1.12, 0.13) + teker("t2", -0.84, 0.13) + teker("t3", -0.47, 0.19)
    P.append(t.kutu("l_sasi", (1.18, 0.50, 0.12), (-0.78, 0, 0.36), al, pah=0.04))
    P.append(t.silindir("l_kazan", 0.255, 0.74, (-0.90, 0, 0.65), mor, don=(0, PI / 2, 0), pah=0.05))
    for x in (-1.12, -0.80):
        P.append(t.halka(f"l_c{x}", 0.258, 0.034, (x, 0, 0.65), al, don=(0, PI / 2, 0)))
    P.append(t.kutu("l_kabin", (0.44, 0.56, 0.72), (-0.42, 0, 0.76), kir, pah=0.07, dilim=4))
    P.append(t.kutu("l_pen", (0.25, 0.02, 0.26), (-0.42, -0.285, 0.88), isikli("tren_cam", (1.0, 0.80, 0.42), 0.95), pah=0.05))
    P.append(tup("l_penc", [Vector((-0.42 + a, -0.30, 0.88 + b)) for a, b in Y.ust_elips(0.135, 0.14, 48, 5)], 0.026, al, True, m=10))
    P.append(t.kutu("l_cati", (0.60, 0.70, 0.10), (-0.42, 0, 1.16), al, pah=0.045))
    P += pati2("l_p", 0.17, (-0.42, -0.30, 0.60), al, 0.02)
    P.append(torna("l_baca", [(0.86, 0.075), (1.04, 0.075), (1.12, 0.14), (1.22, 0.15), (1.24, 0.09)], al, yer=(-1.10, 0, 0), dilim=32))
    P.append(t.kure("l_can", 0.09, (-0.80, 0, 0.95), al, dilim=20))
    for i, (x, z, r) in enumerate(((-1.06, 1.36, 0.10), (-0.94, 1.50, 0.13), (-0.76, 1.58, 0.10))):
        pass
    # Kedi yüzlü burun
    P.append(t.kure("l_yuz", 0.27, (-1.27, -0.02, 0.65), al, (0.55, 1, 0.95), dilim=36))
    for s in (-1, 1):
        P += kulak(f"l_ku{s}", -1.27 + s * 0.03, 0.85, 0.20, al, None, s * 0.13, 0, 0.5)
    P.append(t.kure("l_goz", 0.058, (-1.375, -0.155, 0.71), SUTLU(), (0.7, 0.8, 1.1), dilim=16))
    P.append(t.kure("l_goz2", 0.034, (-1.405, -0.185, 0.71), Y.AGIZ(), (0.7, 0.8, 1.1), dilim=12))
    P.append(t.kure("l_bur", 0.040, (-1.425, -0.05, 0.64), Y.YAKUT(), dilim=12))
    P.append(t.kutu("l_kur", (0.16, 0.56, 0.16), (-1.36, 0, 0.27), al, pah=0.05, don=(0, 0.5, 0)))
    # Vagonlar
    for no, x in enumerate((0.36, 1.12)):
        P += teker(f"v{no}a", x - 0.20, 0.11) + teker(f"v{no}b", x + 0.20, 0.11)
        g = (TURKUAZ(), mor)[no]
        P.append(t.kutu(f"v{no}", (0.66, 0.54, 0.34), (x, 0, 0.47), g, pah=0.07, dilim=4))
        P.append(tup(f"v{no}k", [Vector((x + a, b, 0.64)) for a, b in Y.ust_elips(0.335, 0.275, 80, 7)], 0.038, al, True, m=10))
        P += pati2(f"v{no}p", 0.22, (x, -0.285, 0.46), al, 0.02)
        P.append(tup(f"v{no}b", [Vector((x - 0.52, 0, 0.36)), Vector((x - 0.30, 0, 0.36))], 0.035, al, m=8))
    S = Y.grup("vy", (0.36, 0, 0.80), 1)
    P += bag(Y.yumak_topu("vyum", (0, 0, 0), 0.235, 0.035, Y.YUN(), nf=260), S)
    # İkinci vagonda oyuncak fare ve toplar
    P.append(t.kure("fare", 0.165, (1.06, -0.04, 0.76), yap("fare", (0.72, 0.68, 0.80), (0.56, 0.50, 0.66), (0.26, 0.2, 0.36), puruz=0.9, kadife=0.5, uzak=0.15), (1.25, 0.85, 0.95), dilim=32))
    for s in (-1, 1):
        P.append(t.kure(f"fare_k{s}", 0.075, (0.97, -0.04 + s * 0.09, 0.91), EMAYE("pembe", (0.95, 0.38, 0.45)), (0.5, 1, 1), (0, 0, 0.5), dilim=16))
    P.append(t.kure("fare_g", 0.024, (0.905, -0.135, 0.80), Y.AGIZ(), dilim=12))
    P.append(t.kure("fare_b", 0.030, (0.855, -0.05, 0.755), EMAYE("pembe", (0.95, 0.38, 0.45)), dilim=12))
    P.append(t.kure("top1", 0.13, (1.30, -0.05, 0.76), EMAYE("sari", (1.0, 0.66, 0.08)), dilim=24))
    # Kurma anahtarı
    P.append(tup("kur_m", [Vector((-0.42, 0, 1.20)), Vector((-0.42, 0, 1.33))], 0.035, al, m=8))
    for s in (-1, 1):
        P.append(t.halka(f"kur{s}", 0.075, 0.030, (-0.42 + s * 0.09, 0, 1.38), al, don=(PI / 2, 0, 0)))
    return bag(P, G)


def heykel():
    G = esya("hey", -250, 404)
    al = ALTIN()
    P = [leke("hey_g", (0, 0, 0.01), 0.74, 0.66, 0.6)]
    mer, mor = KREM(), Y.MINE_MOR()
    P.append(t.kutu("hk_1", (1.02, 0.86, 0.18), (0, 0, 0.09), mer, pah=0.05))
    P.append(t.kutu("hk_2", (0.92, 0.76, 0.08), (0, 0, 0.21), al, pah=0.03))
    P.append(t.kutu("hk_3", (0.80, 0.64, 0.72), (0, 0, 0.56), mor, pah=0.05))
    P.append(tup("hk_3c", [Vector((a, -0.335, 0.57 + b)) for a, b in Y.ust_elips(0.31, 0.25, 60, 6)], 0.022, al, True, m=8))
    P += pati2("hk_p", 0.32, (0, -0.335, 0.57), al, 0.03)
    P.append(t.kutu("hk_4", (0.94, 0.78, 0.10), (0, 0, 0.95), al, pah=0.04))
    P.append(t.kutu("hk_5", (1.02, 0.86, 0.12), (0, 0, 1.05), mer, pah=0.05))
    # Oturan kedi: eriyen yumuşak hacimler
    b = 1.10
    K = []
    k_ = lambda ad, r, yer, ol=(1, 1, 1), don=(0, 0, 0): K.append(t.kure(ad, r, (yer[0], yer[1], b + yer[2]), None, ol, don, dilim=36))
    k_("g1", 0.36, (0, 0.06, 0.33), (1.06, 0.95, 0.98))
    k_("g2", 0.27, (0, -0.02, 0.62), (0.98, 0.88, 1.15))
    k_("g3", 0.20, (0, -0.09, 0.80), (1.0, 0.9, 0.9))
    for s in (-1, 1):
        k_(f"but{s}", 0.22, (s * 0.26, -0.03, 0.22), (0.85, 1.15, 1.0))
        k_(f"ayak{s}", 0.105, (s * 0.25, -0.31, 0.08), (0.95, 1.35, 0.78))
        K.append(t.silindir(f"kol{s}", 0.095, 0.52, (s * 0.115, -0.25, b + 0.33), None, (0.08, 0, 0), pah=0.03, kenar=24, ust=0.11))
        k_(f"pat{s}", 0.105, (s * 0.115, -0.33, 0.075), (0.95, 1.25, 0.80))
    k_("bas", 0.315, (0, -0.10, 1.10), (1.16, 0.95, 0.94))
    for s in (-1, 1):
        k_(f"yan{s}", 0.17, (s * 0.20, -0.17, 1.01), (1, 0.9, 0.85))
        k_(f"agiz{s}", 0.095, (s * 0.065, -0.385, 1.015), (1.05, 0.8, 0.85))
        u = torna(f"kul{s}", [(0, 0.155), (0.16, 0.095), (0.30, 0.018)], None, dilim=24, yer=(s * 0.215, -0.07, b + 1.29))
        u.rotation_euler, u.scale = (0, s * 0.30, 0), (1, 0.6, 1)
        K.append(u)
    P.append(erit("kedi", K, al, 0.022, 7))
    q = egri([(0.24, 0.10, b + 0.08), (0.46, -0.02, b + 0.10), (0.44, -0.26, b + 0.09), (0.28, -0.40, b + 0.09)], 40)
    P.append(tup("kuyruk", q, 0.085, al, yaricap=lambda u: 0.85 + 0.25 * math.sin(PI * u)))
    P.append(t.kure("kuyruk_u", 0.092, q[-1], al, dilim=20))
    for s in (-1, 1):
        P.append(tup(f"hgoz{s}", [Vector((s * 0.145 + 0.062 * math.cos(a), -0.392 + 0.03 * abs(math.cos(a)), b + 1.125 + 0.042 * math.sin(a))) for a in [PI * i / 14 for i in range(15)]], 0.017, Y.AGIZ(), m=8))
        for i in (-1, 1):
            P.append(tup(f"hbiy{s}{i}", [Vector((s * (0.17 + 0.24 * u), -0.40 + 0.14 * u, b + 1.0 + i * 0.03 + i * 0.05 * u)) for u in (0, 0.5, 1)], 0.010, al, m=6))
    P.append(t.kure("hburun", 0.034, (0, -0.465, b + 1.055), Y.YAKUT(), (1.2, 0.7, 0.8), dilim=16))
    # Boyun kurdelesi ve künye
    P.append(tup("tasma", [Vector((0.225 * math.cos(f), -0.09 + 0.20 * math.sin(f), b + 0.83 - 0.05 * (0.5 - 0.5 * math.sin(f)))) for f in [2 * PI * i / 60 for i in range(60)]], 0.045, mor, True))
    P.append(t.kure("kunye", 0.075, (0, -0.335, b + 0.72), Y.YAKUT(), (1, 0.6, 1.1), dilim=24))
    P.append(t.halka("kunye_h", 0.082, 0.022, (0, -0.33, b + 0.72), al, don=(PI / 2, 0, 0)))
    P += tac("hey_tac", 0.175, 0.24, (0, -0.08, b + 1.37), don=(-0.06, 0, 0))
    return bag(P, G)


def daginik():
    P = []
    m = ESKI_TAHTA()
    # Kırık sandık (sağ önde): eksik tahtalı, yan yatmış, bir köşesi çökmüş
    G = esya("sandik", 348, 132)
    c = [leke("san_g", (0, 0, 0.01), 1.45, 1.15, 0.6)]
    S = Y.grup("san_i", (0.05, 0.1, 0.02), 1, (0, R(-5), R(14)))
    an = t.AHSAP()
    s_ = []
    for yy in (-0.62, 0.62):
        for i, (z, w, a) in enumerate(((0.20, 1.9, 0), (0.56, 1.9 if yy > 0 else 1.05, 0.0), (0.92, 1.9 if yy > 0 else 0.62, 0.05))):
            s_.append(t.kutu(f"san{yy}{i}", (w, 0.12, 0.33), (-(1.9 - w) / 2, yy, z), an, pah=0.05, bozuk=0.018, tohum=i, don=(0, a, 0)))
        for x in (-0.88, 0.88):
            s_.append(t.kutu(f"sdik{yy}{x}", (0.18, 0.10, 1.10 if yy > 0 or x < 0 else 0.72), (x, yy - 0.08, 0.58 if yy > 0 or x < 0 else 0.38), an, pah=0.04, bozuk=0.02, tohum=3))
    for x in (-0.94, 0.94):
        for i in range(3 if x < 0 else 2):
            s_.append(t.kutu(f"syan{x}{i}", (0.12, 1.2, 0.33), (x, 0, 0.20 + 0.36 * i), an, pah=0.05, bozuk=0.018, tohum=i + 9))
    s_.append(t.kutu("sdip", (1.8, 1.2, 0.08), (0, 0, 0.06), an, pah=0.02))
    s_.append(t.kutu("skapak", (1.75, 0.10, 0.34), (0.42, -0.86, 0.42), an, pah=0.05, bozuk=0.02, tohum=30, don=(0.35, -0.55, 0.12)))
    for x, z in ((-0.88, 0.20), (-0.88, 0.92), (0.88, 0.20)):
        s_.append(t.kutu(f"skose{x}{z}", (0.24, 0.05, 0.22), (x, -0.74, z), ESKI_ALTIN(), pah=0.05))
        s_.append(t.kure(f"sciv{x}{z}", 0.035, (x, -0.78, z), ESKI_ALTIN(), dilim=12))
    s_ += pati2("spa", 0.40, (-0.36, -0.69, 0.50), ESKI_ALTIN(), 0.02)
    # içinden taşan eski kumaş ve toz
    ek = yap("eski_kumas", (0.44, 0.30, 0.48), (0.32, 0.20, 0.37), (0.14, 0.07, 0.18), puruz=0.95, kabart=0.3, kadife=0.3, desen=3.0)
    s_.append(izgara("skum", [[Vector((-0.75 + 1.5 * i / 30, 0.45 - 1.12 * j / 24 - 0.02, 0.62 + 0.26 * math.sin(PI * j / 24) + 0.09 * math.sin(i * 0.8 + j * 0.3) * math.sin(j * 0.4 + 1) - 0.30 * max(0, j / 24 - 0.75) * 4)) for i in range(31)] for j in range(25)], ek))
    bag(s_, S)
    c += s_ + bag(Y.tuy_topu("st1", (0.55, 0.05, 1.02), 0.26, 3), S)
    c += [t.kutu("yer_t", (0.26, 0.10, 1.35), (-0.72, -1.02, 0.06), an, pah=0.04, bozuk=0.03, tohum=5, don=(PI / 2, 0, R(74)))]
    P += bag(c, G)
    # Sol: kırık çerçeve duvara dayalı, devrik saksı
    G = esya("cerc", -352, 330)
    f = [leke("cer_g", (0, 0, 0.01), 0.95, 0.5, 0.55)]
    E = Y.grup("cer_i", (0, 0.2, 0.74), 1, (R(-14), R(-9), 0))
    e_ = [t.kutu("cer_t", (1.15, 0.05, 1.05), (0, 0.03, 0), yap("eski_tuval", (0.30, 0.34, 0.36), (0.20, 0.22, 0.27), (0.08, 0.08, 0.12), puruz=0.9, kabart=0.2, desen=1.2), pah=0)]
    for i, (x, z, w, h, a) in enumerate(((0, 0.60, 1.45, 0.17, 0.0), (-0.65, 0, 0.17, 1.3, 0.0), (0.65, 0.08, 0.17, 1.15, 0.05), (-0.05, -0.62, 1.35, 0.17, 0.07))):
        e_.append(t.kutu(f"cer{i}", (w, 0.14, h), (x, -0.02, z), ESKI_ALTIN(), pah=0.06, bozuk=0.012, tohum=i, don=(0, a, 0)))
    e_ += pati2("cer_p", 0.62, (0.10, -0.015, 0.0), yap("eski_mor", (0.40, 0.32, 0.42), (0.30, 0.23, 0.34), (0.14, 0.08, 0.16), puruz=0.9), 0.01)
    e_ += catlak("cer_y", -0.15, 0.32, -0.015, -1.2, 0.55, KOYU_BOSLUK(), random.Random(3), 2, 0.020)
    bag(e_, E)
    P += bag(f + e_, G)
    G = esya("saksi", -412, 118)
    com = yap("comlek", (0.66, 0.31, 0.18), (0.48, 0.19, 0.11), (0.2, 0.06, 0.04), puruz=0.8, kabart=0.15)
    f = [leke("sak_g", (0.05, 0, 0.01), 0.95, 0.6, 0.55)]
    o = torna("sak", [(0, 0.24), (0.10, 0.31), (0.42, 0.40), (0.50, 0.40), (0.51, 0.47), (0.66, 0.47), (0.67, 0.40), (0.50, 0.35), (0.12, 0.27), (0.10, 0.02)], com)
    E = Y.grup("sak_i", (-0.42, 0.10, 0.42), 1, (R(8), R(68), R(-14)))
    bag([o], E)
    top_ = yap("toprak", (0.26, 0.15, 0.11), (0.16, 0.085, 0.07), (0.06, 0.03, 0.03), puruz=1.0, kabart=0.5, desen=7.0)
    f += [o, t.kure("sak_t", 0.30, (0.52, -0.02, 0.03), top_, (1.35, 1.0, 0.45)), t.kure("sak_t3", 0.33, (0.13, 0.0, 0.50), top_, (0.35, 1, 1)), t.kure("sak_t2", 0.13, (0.78, -0.22, 0.05), top_, (1.2, 1, 0.6))]
    kuru = yap("kuru_dal", (0.52, 0.42, 0.20), (0.36, 0.26, 0.12), (0.14, 0.08, 0.04), puruz=0.9)
    for i in range(6):
        a = -0.45 + i * 0.22
        q = egri([(0.40, 0, 0.18), (0.70, 0.25 * math.sin(a * 3), 0.34 + 0.25 * a), (0.98 - 0.06 * i, 0.35 * math.sin(a * 3), 0.16 + 0.30 * a + 0.1)], 16)
        f.append(tup(f"dal{i}", q, 0.035, kuru, m=8, yaricap=lambda u: 1.6 * math.sin(PI * min(1, 0.12 + 0.9 * u)) + 0.15))
    P += bag(f, G)
    # Kâğıtlar: hafif kıvrık, üstünde solgun çizgiler
    r = random.Random(9)
    for i, (x, y, a) in enumerate(((-232, 86, 0.4), (-262, 232, -0.5), (238, 70, 0.9), (-455, 236, 0.2), (232, 300, -0.3), (470, 78, -0.6), (420, 316, 0.7))):
        G = esya(f"kag{i}", x, y)
        w, h = 0.36, 0.46
        s1 = lambda u, v, q=0.0: Vector((w * u, h * v, 0.02 + 0.10 * (abs(u) ** 3) * (1 if u > 0 else 0.35) + 0.03 * math.sin(3 * v + i) + 0.03 + q))
        g = [leke(f"kag_g{i}", (0.02, -0.02, 0.006), w * 1.25, h * 1.2, 0.45, us=4), Y.kalinlastir(izgara(f"kag{i}", [[s1(-1 + 2 * j / 14, -1 + 2 * q / 14) for j in range(15)] for q in range(15)], KAGIT()), 0.012)]
        for j in range(4):
            g.append(tup(f"kagc{i}{j}", [s1(-0.65 + (1.3 if j < 3 else 0.7) * q / 8, 0.55 - 0.32 * j, 0.012) for q in range(9)], 0.014, yap("murekkep", (0.50, 0.34, 0.30), (0.42, 0.27, 0.26), (0.2, 0.1, 0.1)), m=6))
        bag(g, G)
        G.rotation_euler = (0, 0, a)
        P += g
    for i, (x, y, q) in enumerate(((-318, 62, 0.17), (-478, 176, 0.13), (218, 196, 0.14), (497, 200, 0.16), (-212, 356, 0.12))):
        G = esya(f"toz{i}", x, y)
        P += bag([leke(f"toz_g{i}", (0, 0, 0.006), q * 1.5, q * 1.4, 0.4)] + Y.tuy_topu(f"toz{i}", (0, 0, q * 0.95), q, i, 200), G)
    # Örümcek ağı: sol üst köşe (sütun başlığı ile duvar arası) ve küçük örümcek
    ip = isikli("ag_ip", (0.82, 0.80, 0.86), 0.9)
    for s, bx, by, by_, n_ in ((1, -556, 1048, 2.35, 6), (-1, 556, 1040, 1.55, 5)):
        G = Y.grup(f"ag{s}", dn(bx, by, 7.0), oran(7.0))
        g, us = [], []
        for i in range(n_):
            a = -PI / 2 * i / (n_ - 1)
            L = by_ * (1 - 0.20 * math.sin(2 * a) ** 2 * (i % 2) + (0.12 if i % 3 == 0 else 0))
            us.append((a, L))
            g.append(tup(f"agr{s}{i}", [Vector((s * L * u * math.cos(a), 0, L * u * math.sin(a) - 0.05 * math.sin(PI * u) * math.cos(a))) for u in [j / 10 for j in range(11)]], 0.010, ip, m=5))
        for j in range(1, 6):
            u = j / 5.6
            for i in range(n_ - 1):
                (a0, l0), (a1, l1) = us[i], us[i + 1]
                p0, p1 = Vector((l0 * u * math.cos(a0), 0, l0 * u * math.sin(a0))), Vector((l1 * u * math.cos(a1), 0, l1 * u * math.sin(a1)))
                mm = (p0 + p1) / 2 * 0.90
                g.append(tup(f"agh{s}{j}{i}", [Vector((s * v.x, 0, v.z)) for v in egri([p0, mm, p1], 12)], 0.007, ip, m=5))
        if s == 1:
            sx, sz = 1.05, -1.55
            g.append(tup("or_ip", [Vector((sx, -0.05, -0.80)), Vector((sx, -0.05, sz))], 0.008, ip, m=5))
            oc = yap("orumcek", (0.36, 0.20, 0.50), (0.24, 0.12, 0.38), (0.08, 0.03, 0.15), puruz=0.6, kadife=0.5)
            g.append(t.kure("or_g", 0.12, (sx, -0.06, sz - 0.10), oc, dilim=24))
            for q in (-1, 1):
                g.append(t.kure(f"or_z{q}", 0.040, (sx + q * 0.045, -0.165, sz - 0.08), SUTLU(), dilim=12))
                g.append(t.kure(f"or_b{q}", 0.020, (sx + q * 0.040, -0.20, sz - 0.085), Y.AGIZ(), dilim=10))
                for j in range(4):
                    b_ = -0.7 + j * 0.42
                    g.append(tup(f"or_a{q}{j}", egri([(sx + q * 0.08, -0.06, sz - 0.10), (sx + q * 0.21, -0.06, sz - 0.06 + 0.10 * b_ + 0.05), (sx + q * 0.25, -0.06, sz - 0.22 + 0.13 * b_)], 12), 0.012, oc, m=6))
        P += bag(g, G)
    return P


# ---------------------------------------------------------------- simge nesneleri (sahne ortasında, tek başına)
def s_daginik():
    G = Y.grup("sg", (0, 0, 7.0), 1, (0, R(24), 0))
    al, tah = ALTIN(), Y.PENCERE_AHSAP()
    P = [t.silindir("sup_s", 0.17, 4.6, (0, 0, 3.0), tah, pah=0.05), t.kure("sup_t", 0.30, (0, 0, 5.35), al), torna("sup_b", [(0.35, 0.62), (0.45, 0.70), (0.80, 0.62), (1.05, 0.30), (1.25, 0.22)], al, dilim=48)]
    r = random.Random(1)
    kil = SISAL()
    for i in range(150):
        a, q = i * 2.4, math.sqrt((i + 0.5) / 150)
        x, y = 0.58 * q * math.cos(a), 0.45 * q * math.sin(a)
        P.append(tup(f"kil{i}", egri([(x, y, 0.45), (x * 1.6, y * 1.5, -0.5), (x * 2.5 + 0.10, y * 2.0, -1.75 + r.uniform(-0.12, 0.12) + 0.35 * q * q)], 10), 0.075, kil, m=8))
    P.append(halat("sup_i", [Vector((0.70 * math.cos(f), 0.56 * math.sin(f), 0.02)) for f in [2 * PI * i / 160 for i in range(160)]], 0.11, kapali=True))
    P += pati2("sup_p", 0.42, (0, -0.62, 0.70), Y.MINE_MOR(), 0.05)
    P.append(tup("sup_f", halka_n(0.20, z=1.35), 0.10, Y.MINE_MOR(), True))
    return bag(P, G)


def s_zemin():
    G = Y.grup("sg", (0, 0, 8.0), 1, (R(38), 0, 0))
    P = []
    m = PARKE()
    n = 0
    for x, y, a in baliksirti(-2.3, 2.3, -2.3, 2.3, 1.6, 0.4):
        if abs(x) < 2.75 and abs(y) < 2.75:
            P.append(t.kutu(f"sz{n}", (0.385, 0.35, 1.585), (x, y, 0), m, pah=0.03, don=(PI / 2, 0, a + PI / 2)))
            n += 1
    # Kareye kesen çerçeve: taşan tahtalar boole ile kırpılır
    k = t.kutu("kes", (4.4, 4.4, 3), (0, 0, 0), None, pah=0)
    k.parent = G
    k.hide_render = True
    bag(P, G)
    for o in P:
        b = o.modifiers.new("kes", "BOOLEAN")
        b.operation, b.object = "INTERSECT", k
    al, ko = ALTIN(), PARKE_KOYU()
    Q = []
    for s in (-1, 1):
        Q.append(t.kutu(f"sc{s}", (5.3, 0.45, 0.50), (0, s * 2.42, 0), ko, pah=0.06))
        Q.append(t.kutu(f"sd{s}", (0.45, 5.3, 0.50), (s * 2.42, 0, 0), ko, pah=0.06))
        Q.append(t.kutu(f"se{s}", (4.55, 0.10, 0.44), (0, s * 2.17, 0.06), al, pah=0.03))
        Q.append(t.kutu(f"sf{s}", (0.10, 4.55, 0.44), (s * 2.17, 0, 0.06), al, pah=0.03))
        for q in (-1, 1):
            Q.append(t.kutu(f"sk{s}{q}", (0.62, 0.62, 0.56), (s * 2.42, q * 2.42, 0), al, pah=0.10))
    Q += Y.pati_isle("szp", lambda a, b, h: Vector((a, b, 0.19 + h)), 1.7, 0, 0.05, al, 0.08)
    s_zemin.gizli = k
    return P + bag(Q, G)


def s_pencere():
    """Tek pencere; manzara yalnız kemerin içinden görünsün diye görünmez bir duvarla."""
    P = pencere(1)
    dv = levha("maske", [(-2, 0), (12, 0), (12, 16), (-2, 16)], [pencere_sekli(1)], 0.2, (0, D + 0.12, 0), KREM(), pah=0)
    dv.is_holdout = True
    x = PX / 100 * oran(D)
    z = dn(0, PZ0, D).z
    return P + [dv, t.kutu("s_deniz", (4.1, 0.85, 0.26), (x, D - 0.20, z - 0.10), KREM(), pah=0.10), t.kutu("s_deniz2", (3.8, 0.5, 0.14), (x, D - 0.12, z - 0.29), ALTIN(), pah=0.05)]


def s_duvar():
    """Yarı açılmış rulo duvar kâğıdı."""
    G = Y.grup("sg", (0, 0, 8.0), 1, (0, R(-8), 0))
    m = cizgili("rulo", (0.42, 0.22, 0.62), (0.80, 0.66, 0.80), (0.95, 0.62, 0.24), 1.15, (0.12, 0.03, 0.25), 0.07)
    w = 1.75
    yol = [(0.0 + 0.62 * math.cos(a) * k, 1.55 + 0.62 * math.sin(a) * k) for a, k in [(0.2 + 4 * PI * i / 90, 0.35 + 0.65 * i / 90) for i in range(90)]]
    son = [(-0.60 + 0.02 * u, 1.55 - u) for u in [j / 24 * 3.7 for j in range(1, 25)]]
    # önden sarkan yaprak: rulo saat yönünde açılır
    prof = [(-y0 if False else y0, z0) for y0, z0 in yol]
    prof = [(0.62 * k * math.cos(a), 1.55 + 0.62 * k * math.sin(a)) for a, k in [(PI + 4 * PI * (1 - i / 90) * -1, 0.40 + 0.60 * i / 90) for i in range(91)]] + [(-0.62 - 0.12 * math.sin(u * 0.9), 1.55 - u) for u in [j / 24 * 3.6 for j in range(1, 25)]]
    prof += [(-0.62 - 0.12 * math.sin(3.24) - 0.40 * math.sin(a), 1.55 - 3.6 - 0.40 * (1 - math.cos(a)) * -0.2 - 0.32 * math.sin(a / 2)) for a in [PI * 0.6 * j / 10 for j in range(1, 11)]]
    P = [Y.kalinlastir(izgara("rulo", [[Vector((-w + 2 * w * i / 24, y, z)) for i in range(25)] for y, z in prof], m), 0.05)]
    al = ALTIN()
    for s in (-1, 1):
        P.append(t.silindir(f"mil{s}", 0.22, 0.5, (s * (w + 0.15), 0, 1.55), al, don=(0, PI / 2, 0), pah=0.05))
        P.append(t.kure(f"milk{s}", 0.27, (s * (w + 0.45), 0, 1.55), al, dilim=24))
    for i, (x, z, b) in enumerate(((-1.16, 0.35, 0.62), (0.0, -0.55, 0.62), (1.16, 0.35, 0.62), (-1.16, -1.40, 0.62), (1.16, -1.40, 0.62))):
        P += pati2(f"rp{i}", b, (x, -0.76, z), al, 0.03)
    return bag(P, G)


# ---------------------------------------------------------------- ışık ve çizim
def isiklar(los=False, oda=False):
    Y.ortam_isigi()
    k = 0.62 if los else 1.0 if oda else 1.12
    bpy.context.scene.world.node_tree.nodes["Background"].inputs[1].default_value = (0.45 if oda else 0.62) if not los else 0.40
    t.alan_isik("ana", (-10, -14, 21), (-0.5, 5, 5), (1.0, 0.88, 0.70) if not los else (0.94, 0.86, 0.80), 3100 * k, 6)
    t.alan_isik("dolgu", (12, -10, 9), (1, 5, 4), (0.62, 0.54, 1.0), 760 * k, 8)
    if oda:
        t.alan_isik("ust", (0, 3.5, 13.5), (0, 11, 6), (1.0, 0.80, 0.55) if not los else (0.75, 0.70, 0.85), 330 * k, 5)
        for s in (-1, 1):
            t.alan_isik(f"pen{s}", (s * 4.6, 9.5, 8.2), (s * 2.4, 4.0, 0), (1.0, 0.76, 0.46) if not los else (0.9, 0.80, 0.62), 230 * k, 2.2)


def sahne():
    t.temizle()
    Y._sacak_veri.clear()
    t.kamera((GOZ - t.YUK / 2) / 2)


ESYA = {"hali": hali, "avize": avize, "kule": kule, "yatak": yatak, "akvaryum": akvaryum, "tirmalama": tirmalama, "yumaklar": yumaklar, "tablo": tablo,
        "mama": mama, "oyuncak": oyuncak, "heykel": heykel, "daginik": daginik,
        "s_daginik": s_daginik, "s_zemin": s_zemin, "s_duvar": s_duvar, "s_pencere": s_pencere, "s_perde": lambda: perde(1)}


def main():
    ham, kisa, secili = t.secenekler()
    istenen = lambda *ad: not secili or any(a in secili for a in ad)
    ek = dict(kisa=kisa, secili=secili)

    def bas(ad):
        print(ad, time.strftime("%H:%M:%S"), len(bpy.context.scene.objects), "nesne", flush=True)

    altin_sec(True)
    if istenen("arka"):
        sahne()
        yapi(True), harap_doseme(), eski_pencere()
        isiklar(True, True)
        bas("arka")
        t.katman(ham, "arka", None, ornek=72, **ek)
    if istenen("duvar", "zemin", "pencere", "perde"):
        sahne()
        d = yapi(False)
        z = zemin()
        isiklar(oda=True)
        bas("oda")
        t.katman(ham, "duvar", d, ornek=72, **ek)
        for o in d:
            o.is_holdout = True
        t.katman(ham, "zemin", z + d, ornek=72, **ek)
        if istenen("pencere"):
            t.katman(ham, "pencere", pencere() + d, ornek=72, **ek)
        if istenen("perde"):
            for o in list(bpy.context.scene.objects):
                if o.type == "MESH" and o not in d and o not in z:
                    bpy.data.objects.remove(o)
            t.katman(ham, "perde", perde() + d, ornek=72, **ek)
    altin_sec(False)
    for ad, kur in ESYA.items():
        if not istenen(ad):
            continue
        sahne()
        P = kur()
        isiklar()
        bas(ad)
        # Işıma lekesi ve alevler ekranda; kesme kutusu gibi yardımcılar gizli
        gizli = [o for o in bpy.context.scene.objects if o.type == "MESH" and o not in P]
        t.katman(ham, ad, P, gizli=gizli, ornek=80, olcek=1.5 if ad not in ("hali", "daginik") else 1.0, **ek)


if __name__ == "__main__":
    main()
