"""Kurtarma sahneleri için ortak Blender takımı: malzemeler, taş/ahşap/metal parçalar, ışık, katman çizimi.

Bütün sahneler aynı kamerayı kullanır: 1 Blender birimi = 100 tuval birimi, x = 0 sahnenin ortası, z = 0 sahnenin
altı. Kral y = 0 düzleminde durur. Katmanlar ayrı ayrı, saydam zeminle çizilir; öteki nesneler o sırada kameraya
görünmez ama gölge ve ışık vermeyi sürdürür. Böylece parçalar Unity'de üst üste konunca ışık tutar.
"""
import math
import random

import bpy
from mathutils import Vector

GEN = 14.40   # sahne genişliği (1440 tuval birimi: iPad'in tamamı)
YUK = 12.00   # sahne yüksekliği (1200 tuval birimi: en uzun telefon)
UZAKLIK = 30.0


def temizle():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _dugum(mat):
    mat.use_nodes = True
    a = mat.node_tree
    a.nodes.clear()
    return a, a.nodes, a.links


def malzeme(ad, acik, koyu, puruz=0.85, metal=0.0, desen=2.2, kabart=0.25, kenar=0.35, ao=0.75, isima=None,
            isima_gucu=0.0, saydam=0.0, ior=1.45, kaplama=0.0, damar=False, alt_yuzey=0.0, ayrinti=6.0):
    """Çizgi film yüzeyi: iki tonlu gürültü, nesneye göre ton farkı, köşelerde açık çizgi, derzlerde koyuluk."""
    m = bpy.data.materials.get(ad)
    if m:
        return m
    m = bpy.data.materials.new(ad)
    agac, n, l = _dugum(m)
    cikis = n.new("ShaderNodeOutputMaterial")
    b = n.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], cikis.inputs[0])
    koor = n.new("ShaderNodeTexCoord")
    bilgi = n.new("ShaderNodeObjectInfo")
    harita = n.new("ShaderNodeMapping")
    l.new(koor.outputs["Object"], harita.inputs["Vector"])
    # Aynı malzemeli nesneler aynı deseni göstermesin.
    kaydir = n.new("ShaderNodeVectorMath")
    kaydir.operation = "SCALE"
    kaydir.inputs[0].default_value = (17.0, 31.0, 47.0)
    l.new(bilgi.outputs["Random"], kaydir.inputs["Scale"])
    l.new(kaydir.outputs[0], harita.inputs["Location"])
    if damar:
        harita.inputs["Scale"].default_value = (7.0, 7.0, 0.7)
    g = n.new("ShaderNodeTexNoise")
    g.inputs["Scale"].default_value = desen
    g.inputs["Detail"].default_value = ayrinti
    g.inputs["Roughness"].default_value = 0.6
    l.new(harita.outputs[0], g.inputs["Vector"])
    r = n.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].position = 0.32
    r.color_ramp.elements[1].position = 0.68
    r.color_ramp.elements[0].color = (*koyu, 1)
    r.color_ramp.elements[1].color = (*acik, 1)
    l.new(g.outputs[0], r.inputs[0])
    # Nesneye göre ton farkı.
    hsv = n.new("ShaderNodeHueSaturation")
    fark = n.new("ShaderNodeMapRange")
    fark.inputs["To Min"].default_value = 0.82
    fark.inputs["To Max"].default_value = 1.14
    l.new(bilgi.outputs["Random"], fark.inputs["Value"])
    l.new(fark.outputs[0], hsv.inputs["Value"])
    l.new(r.outputs[0], hsv.inputs["Color"])
    # Köşe parlatma (boya fırçası izi gibi).
    geo = n.new("ShaderNodeNewGeometry")
    kr = n.new("ShaderNodeValToRGB")
    kr.color_ramp.elements[0].position = 0.51
    kr.color_ramp.elements[1].position = 0.60
    l.new(geo.outputs["Pointiness"], kr.inputs[0])
    ekle = n.new("ShaderNodeMix")
    ekle.data_type = "RGBA"
    ekle.blend_type = "SCREEN"
    l.new(hsv.outputs[0], ekle.inputs[6])
    ekle.inputs[7].default_value = (*[min(1, c * 1.1 + 0.08) for c in acik], 1)
    carp = n.new("ShaderNodeMath")
    carp.operation = "MULTIPLY"
    carp.inputs[1].default_value = kenar
    l.new(kr.outputs[0], carp.inputs[0])
    l.new(carp.outputs[0], ekle.inputs[0])
    # Derzlerde koyuluk.
    aon = n.new("ShaderNodeAmbientOcclusion")
    aon.inputs["Distance"].default_value = 0.6
    aon.samples = 8
    karart = n.new("ShaderNodeMix")
    karart.data_type = "RGBA"
    karart.blend_type = "MULTIPLY"
    karart.inputs[0].default_value = ao
    l.new(ekle.outputs[2], karart.inputs[6])
    l.new(aon.outputs[0], karart.inputs[7])
    l.new(karart.outputs[2], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = puruz
    b.inputs["Metallic"].default_value = metal
    b.inputs["IOR"].default_value = ior
    b.inputs["Transmission Weight"].default_value = saydam
    b.inputs["Coat Weight"].default_value = kaplama
    b.inputs["Coat Roughness"].default_value = 0.12
    if alt_yuzey > 0:
        b.inputs["Subsurface Weight"].default_value = alt_yuzey
        b.inputs["Subsurface Radius"].default_value = (0.5, 0.4, 0.3)
    if isima is not None:
        b.inputs["Emission Color"].default_value = (*isima, 1)
        b.inputs["Emission Strength"].default_value = isima_gucu
    if kabart > 0:
        kab = n.new("ShaderNodeBump")
        kab.inputs["Strength"].default_value = kabart
        kab.inputs["Distance"].default_value = 0.12
        l.new(g.outputs[0], kab.inputs["Height"])
        l.new(kab.outputs[0], b.inputs["Normal"])
    return m


def isik_malzemesi(ad, renk, guc):
    m = bpy.data.materials.new(ad)
    agac, n, l = _dugum(m)
    cikis = n.new("ShaderNodeOutputMaterial")
    e = n.new("ShaderNodeEmission")
    e.inputs[0].default_value = (*renk, 1)
    e.inputs[1].default_value = guc
    l.new(e.outputs[0], cikis.inputs[0])
    return m


# ---------------------------------------------------------------- malzeme takımı
def TAS(): return malzeme("tas", (0.50, 0.41, 0.33), (0.30, 0.23, 0.20), kabart=0.45)
def TAS_KOYU(): return malzeme("tas_koyu", (0.24, 0.20, 0.27), (0.12, 0.10, 0.16), kabart=0.45)
def TAS_MOR(): return malzeme("tas_mor", (0.36, 0.30, 0.42), (0.19, 0.15, 0.26), kabart=0.45)
def AHSAP(): return malzeme("ahsap", (0.46, 0.23, 0.09), (0.21, 0.09, 0.035), puruz=0.6, damar=True, desen=1.6, kabart=0.35, kenar=0.5)
def AHSAP_ACIK(): return malzeme("ahsap_acik", (0.66, 0.40, 0.18), (0.40, 0.20, 0.08), puruz=0.6, damar=True, desen=1.6, kabart=0.35, kenar=0.5)
def ALTIN(): return malzeme("altin", (1.0, 0.62, 0.12), (0.85, 0.42, 0.05), puruz=0.28, metal=0.85, kabart=0.05, kenar=0.6, ao=0.5)
def DEMIR(): return malzeme("demir", (0.20, 0.19, 0.25), (0.10, 0.09, 0.14), puruz=0.45, metal=0.7, kabart=0.2, kenar=0.9)
def KUMAS_MOR(): return malzeme("kumas_mor", (0.30, 0.07, 0.52), (0.17, 0.03, 0.34), puruz=0.9, kabart=0.15, kenar=0.3)


# ---------------------------------------------------------------- parçalar
def _nesne(ad, veri, mat, yer=(0, 0, 0), don=(0, 0, 0)):
    o = bpy.data.objects.new(ad, veri)
    bpy.context.scene.collection.objects.link(o)
    o.location = yer
    o.rotation_euler = don
    if mat is not None:
        veri.materials.append(mat)
    return o


def duzgun(o, aci=40):
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def kutu(ad, boy, yer, mat, pah=0.06, dilim=3, don=(0, 0, 0), bozuk=0.0, tohum=0):
    """Köşeleri yuvarlatılmış kutu; bozuk > 0 ise taş gibi hafif eğri büğrü."""
    import bmesh
    m = bpy.data.meshes.new(ad)
    b = bmesh.new()
    bmesh.ops.create_cube(b, size=1.0)
    for v in b.verts:
        v.co = Vector((v.co.x * boy[0], v.co.y * boy[1], v.co.z * boy[2]))
    if bozuk > 0:
        r = random.Random(tohum)
        for v in b.verts:
            v.co += Vector([r.uniform(-bozuk, bozuk) for _ in range(3)])
    b.to_mesh(m)
    b.free()
    o = _nesne(ad, m, mat, yer, don)
    p = o.modifiers.new("pah", "BEVEL")
    p.width = min(pah, min(boy) * 0.45)
    p.segments = dilim
    if bozuk > 0:
        s = o.modifiers.new("bol", "SUBSURF")
        s.subdivision_type = "SIMPLE"
        s.levels = s.render_levels = 3
        d = o.modifiers.new("yipran", "DISPLACE")
        t = bpy.data.textures.get("yipranma") or bpy.data.textures.new("yipranma", "CLOUDS")
        t.noise_scale = 0.35
        d.texture = t
        d.texture_coords = "GLOBAL"
        d.strength = bozuk * 1.6
        d.mid_level = 0.5
    duzgun(o)
    return o


def silindir(ad, yaricap, boy, yer, mat, don=(0, 0, 0), pah=0.04, kenar=40, ust=None):
    import bmesh
    m = bpy.data.meshes.new(ad)
    b = bmesh.new()
    bmesh.ops.create_cone(b, cap_ends=True, segments=kenar, radius1=yaricap, radius2=yaricap if ust is None else ust, depth=boy)
    b.to_mesh(m)
    b.free()
    o = _nesne(ad, m, mat, yer, don)
    if pah > 0:
        p = o.modifiers.new("pah", "BEVEL")
        p.width = pah
        p.segments = 3
        p.limit_method = "ANGLE"
    return duzgun(o)


def kure(ad, yaricap, yer, mat, olcek=(1, 1, 1), don=(0, 0, 0), dilim=48):
    import bmesh
    m = bpy.data.meshes.new(ad)
    b = bmesh.new()
    bmesh.ops.create_uvsphere(b, u_segments=dilim, v_segments=dilim // 2, radius=yaricap)
    b.to_mesh(m)
    b.free()
    o = _nesne(ad, m, mat, yer, don)
    o.scale = olcek
    return duzgun(o)


def halka(ad, buyuk, kucuk, yer, mat, don=(0, 0, 0), olcek=(1, 1, 1)):
    bpy.ops.mesh.primitive_torus_add(major_radius=buyuk, minor_radius=kucuk, major_segments=48, minor_segments=16,
                                     location=yer, rotation=don)
    o = bpy.context.object
    o.name = ad
    o.scale = olcek
    o.data.materials.append(mat)
    return duzgun(o)


def boru(ad, noktalar, kalinlik, mat, cozunurluk=8, yaricaplar=None, kapali=False):
    """Noktalardan geçen yumuşak boru (ip, hortum, sarmaşık)."""
    c = bpy.data.curves.new(ad, "CURVE")
    c.dimensions = "3D"
    c.bevel_depth = kalinlik
    c.bevel_resolution = 6
    c.resolution_u = cozunurluk
    c.use_fill_caps = True
    s = c.splines.new("BEZIER")
    s.bezier_points.add(len(noktalar) - 1)
    for i, (p, k) in enumerate(zip(s.bezier_points, noktalar)):
        p.co = k
        p.handle_left_type = p.handle_right_type = "AUTO"
        p.radius = yaricaplar[i] if yaricaplar else 1.0
    s.use_cyclic_u = kapali
    return _nesne(ad, c, mat)


def cokgen(ad, noktalar, kalinlik, yer, mat, pah=0.05, don=(0, 0, 0), dilim=4):
    """Düz çizilmiş (x, z) biçimi öne doğru kalınlaştırır (pati, balık, kemer parçası)."""
    c = bpy.data.curves.new(ad, "CURVE")
    c.dimensions = "2D"
    c.fill_mode = "BOTH"
    c.extrude = kalinlik / 2
    c.bevel_depth = pah
    c.bevel_resolution = dilim
    s = c.splines.new("POLY")
    s.points.add(len(noktalar) - 1)
    for p, (x, z) in zip(s.points, noktalar):
        p.co = (x, z, 0, 1)
    s.use_cyclic_u = True
    return _nesne(ad, c, mat, yer, (math.radians(90) + don[0], don[1], don[2]))


def elips(rx, rz, mx=0.0, mz=0.0, n=40, don=0.0):
    cikti = []
    for i in range(n):
        a = 2 * math.pi * i / n
        x, z = rx * math.cos(a), rz * math.sin(a)
        cikti.append((mx + x * math.cos(don) - z * math.sin(don), mz + x * math.sin(don) + z * math.cos(don)))
    return cikti


def pati(ad, boy, yer, mat, kalinlik=0.08, don=(0, 0, 0)):
    """Pati kabartması: bir büyük, dört küçük yastık."""
    parcalar = [
        elips(0.30, 0.24, 0, -0.16),
        elips(0.115, 0.155, -0.34, 0.10, don=0.35), elips(0.12, 0.17, -0.125, 0.30, don=0.1),
        elips(0.12, 0.17, 0.125, 0.30, don=-0.1), elips(0.115, 0.155, 0.34, 0.10, don=-0.35),
    ]
    return [cokgen(ad, [(x * boy, z * boy) for x, z in p], kalinlik, yer, mat, pah=0.04 * boy, don=don) for p in parcalar]


def duvar(ad, x0, x1, z0, z1, y, mat, sira=1.0, en=(1.2, 2.2), derin=0.8, tohum=1, bozuk=0.035, delik=None, pah=0.09):
    """Taş örgü duvar. delik(x, z) True dönerse o taş konmaz."""
    r = random.Random(tohum)
    z, no = z0, 0
    taslar = []
    while z < z1 - 0.01:
        h = min(sira * r.uniform(0.9, 1.1), z1 - z)
        x = x0 - r.uniform(0, en[0])
        while x < x1:
            w = r.uniform(*en)
            mx, mz = x + w / 2, z + h / 2
            if delik is None or not delik(mx, mz, w, h):
                taslar.append(kutu(f"{ad}_{no}", (w - 0.05, derin, h - 0.05), (mx, y + r.uniform(-0.07, 0.07), mz), mat,
                                   pah=pah, bozuk=bozuk, tohum=r.random()))
            no += 1
            x += w
        z += h
    return taslar


def zemin(ad, y0, y1, mat, x0=-9, x1=9, en=(1.3, 2.2), tohum=5, z=0.0):
    """Taş döşeme: öne doğru uzanan levhalar."""
    r = random.Random(tohum)
    y, no, cikti = y0, 0, []
    while y < y1:
        d = r.uniform(1.0, 1.5)
        x = x0 - r.uniform(0, en[0])
        while x < x1:
            w = r.uniform(*en)
            cikti.append(kutu(f"{ad}_{no}", (w - 0.06, d - 0.06, 0.4), (x + w / 2, y + d / 2, z - 0.2 + r.uniform(-0.02, 0.02)),
                              mat, pah=0.07, bozuk=0.025, tohum=r.random()))
            no += 1
            x += w
        y += d
    return cikti


def zincir(ad, bas, son, boy, kalinlik, mat):
    """İki nokta arasında halkalı zincir."""
    a, b = Vector(bas), Vector(son)
    yon = b - a
    adim = boy * 1.35
    n = max(1, int(yon.length / adim))
    aci = yon.to_track_quat("Z", "Y").to_euler()
    cikti = []
    for i in range(n + 1):
        p = a + yon * (i / n)
        o = halka(f"{ad}_{i}", boy * 0.5, kalinlik, p, mat, olcek=(0.72, 1.35, 1.0))
        o.rotation_mode = "XYZ"
        from mathutils import Euler, Matrix
        q = aci.to_matrix() @ Euler((math.radians(90), 0, math.radians(90 if i % 2 else 0)), "XYZ").to_matrix()
        # Halka uzun ekseniyle zincir yönünde dursun, komşular birbirine dik.
        temel = Euler((math.radians(90), 0, 0)).to_matrix()
        cevir = Matrix.Rotation(math.radians(90 if i % 2 else 0), 3, "Z")
        o.rotation_euler = (aci.to_matrix() @ cevir @ temel).to_euler()
        cikti.append(o)
    return cikti


def fener(ad, yer, olcek=1.0, guc=60.0):
    """Asılı, sıcak ışıklı fener."""
    x, y, z = yer
    s = olcek
    alt = ALTIN()
    cam = isik_malzemesi(ad + "_cam", (1.0, 0.55, 0.16), 5.0)
    p = [silindir(ad + "_ust", 0.30 * s, 0.22 * s, (x, y, z + 0.42 * s), alt, ust=0.08 * s),
         silindir(ad + "_alt", 0.27 * s, 0.10 * s, (x, y, z - 0.36 * s), alt),
         silindir(ad + "_cam", 0.19 * s, 0.62 * s, (x, y, z), cam, pah=0.06 * s),
         halka(ad + "_kulp", 0.13 * s, 0.03 * s, (x, y, z + 0.62 * s), alt, don=(math.radians(90), 0, 0))]
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        p.append(silindir(f"{ad}_tel{i}", 0.03 * s, 0.72 * s, (x + 0.24 * s * math.cos(a), y + 0.24 * s * math.sin(a), z), alt, pah=0))
    nokta_isik(ad + "_isik", (x, y - 0.5 * s, z), (1.0, 0.58, 0.22), guc, 0.35)
    return p


# ---------------------------------------------------------------- ışık, kamera, çizim
def nokta_isik(ad, yer, renk, guc, boy=0.3):
    v = bpy.data.lights.new(ad, "POINT")
    v.color = renk
    v.energy = guc
    v.shadow_soft_size = boy
    o = bpy.data.objects.new(ad, v)
    o.location = yer
    bpy.context.scene.collection.objects.link(o)
    return o


def alan_isik(ad, yer, hedef, renk, guc, boy=4.0):
    v = bpy.data.lights.new(ad, "AREA")
    v.color = renk
    v.energy = guc
    v.size = boy
    o = bpy.data.objects.new(ad, v)
    o.location = yer
    o.rotation_euler = (Vector(hedef) - Vector(yer)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)
    return o


def ortam(renk, guc):
    w = bpy.data.worlds.new("ortam")
    bpy.context.scene.world = w
    w.use_nodes = True
    b = w.node_tree.nodes.get("Background") or w.node_tree.nodes.new("ShaderNodeBackground")
    b.inputs[0].default_value = (*renk, 1)
    b.inputs[1].default_value = guc


def kamera(yukari=2.2):
    """Önden bakan, hafif perspektifli kamera; y = 0 düzlemi tam GEN x YUK kaplar."""
    c = bpy.data.cameras.new("kamera")
    o = bpy.data.objects.new("kamera", c)
    bpy.context.scene.collection.objects.link(o)
    o.location = (0, -UZAKLIK, YUK / 2)
    o.rotation_euler = (math.radians(90), 0, 0)
    c.sensor_fit = "HORIZONTAL"
    c.sensor_width = 36
    c.lens = 36 * UZAKLIK / GEN
    # Göz yukarıda, görüntü düzlemi dik kalsın diye kaydırma kullanılır (döşeme görünür, duvarlar eğilmez).
    o.location.z += yukari * 2.0
    c.shift_y = -(yukari * 2.0) / GEN
    c.clip_end = 200
    bpy.context.scene.camera = o
    return o


def ayarla(ornek=96, en=1440):
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.cycles.samples = ornek
    s.cycles.use_adaptive_sampling = True
    s.cycles.adaptive_threshold = 0.03
    s.cycles.use_denoising = True
    s.cycles.max_bounces = 5
    s.cycles.caustics_reflective = s.cycles.caustics_refractive = False
    s.cycles.sample_clamp_indirect = 4
    s.render.film_transparent = True
    s.render.resolution_x = en
    s.render.resolution_y = int(en * YUK / GEN)
    s.render.resolution_percentage = 100
    s.render.image_settings.file_format = "PNG"
    s.render.image_settings.color_mode = "RGBA"
    s.view_settings.view_transform = "Standard"
    s.view_settings.look = "None"
    s.view_settings.exposure = 0.0
    s.view_settings.gamma = 1.0


def ciz(yol, gorunen=None, gizli=(), kirp=None):
    """Bir katmanı çizer. gorunen None ise her şey; değilse yalnız o nesneler kameraya görünür.

    gizli: hiç yokmuş gibi (gölgesi de) davranılacak nesneler.
    """
    gorunen = None if gorunen is None else set(o.name for o in gorunen)
    gizli = set(o.name for o in gizli)
    for o in bpy.context.scene.objects:
        if o.type in ("MESH", "CURVE"):
            o.hide_render = o.name in gizli
            o.visible_camera = gorunen is None or o.name in gorunen
    r = bpy.context.scene.render
    if kirp:
        x0, z0, x1, z1 = kirp
        r.use_border = r.use_crop_to_border = True
        r.border_min_x, r.border_max_x = (x0 + GEN / 2) / GEN, (x1 + GEN / 2) / GEN
        r.border_min_y, r.border_max_y = z0 / YUK, z1 / YUK
    else:
        r.use_border = r.use_crop_to_border = False
    r.filepath = yol
    bpy.ops.render.render(write_still=True)


# ---------------------------------------------------------------- katman üretimi
def secenekler():
    """Komut satırı: -- <ham klasörü> [--kisa] [katman adları...]. --kisa: yarı boy, az örnekli deneme."""
    import sys
    arg = sys.argv[sys.argv.index("--") + 1:]
    kisa = "--kisa" in arg
    arg = [a for a in arg if a != "--kisa"]
    return arg[0], kisa, set(arg[1:])


def katman(ham, ad, nesneler, gizli=(), olcek=1.0, ornek=96, kisa=False, secili=()):
    """Bir katmanı tam sahne karesinde, saydam zeminle <ham>/<ad>.png olarak çizer (bitir.py kırpar, boyar, yerleştirir).

    olcek: küçük ama ekranda büyüyen parçalarda 1'den büyük verilir (1.5 = 1,5 kat keskin).
    secili: boş değilse yalnız adı geçen katmanlar çizilir.
    """
    import os
    if secili and ad not in secili:
        return
    ayarla(20 if kisa else ornek, int(1440 * (0.5 if kisa else olcek)))
    os.makedirs(ham, exist_ok=True)
    ciz(os.path.join(ham, ad + ".png"), nesneler, gizli)
