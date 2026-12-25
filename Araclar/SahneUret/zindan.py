"""1. sahne: su basan zindan.

Derinlikler (Blender y): arka duvar 7,0 · kapının taş çıkması 4,3 · kapı çerçevesinin önü 3,75 · zincirler 3,3 ·
kilit 2,95 · boru 2,6 · kemer 1,6 · ön plan sütunları -1,2. Konumlar tuval birimiyle yazılır, X() ve Z() bunları
verilen derinlikteki Blender koordinatına çevirir.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import takim as t
from mathutils import Vector, noise

GOZ = 6.0 + 2.2 * 2.0   # takim.kamera() göz yüksekliği
DUVAR, CIKMA, CERCEVE, KAPI, ZINCIR, KILIT, BORU, KEMER, ON = 7.0, 4.3, 3.75, 4.42, 3.3, 2.95, 2.6, 1.6, -1.2
KAPI_X, KAPI_YARIM, KAPI_OMUZ = 340, 127, 475   # kapı boşluğu: orta, yarı en, kemerin başladığı yükseklik
ZINCIR_Y = (480, 360, 240)
D90 = math.radians(90)


def oran(y): return (t.UZAKLIK + y) / t.UZAKLIK
def X(sx, y): return sx / 100 * oran(y)
def Z(sy, y): return GOZ + (sy / 100 - GOZ) * oran(y)
def U(boy, y): return boy / 100 * oran(y)


# ---------------------------------------------------------------- malzemeler
def _karistir(n, l, tur, a, b, k):
    m = n.new("ShaderNodeMix")
    m.data_type = "RGBA"
    m.blend_type = tur
    m.clamp_factor = True
    for giris, deger in ((6, a), (7, b), (0, k)):
        if isinstance(deger, (int, float)):
            m.inputs[giris].default_value = deger
        elif isinstance(deger, tuple):
            m.inputs[giris].default_value = (*deger, 1)
        else:
            l.new(deger, m.inputs[giris])
    return m.outputs[2]


def _aralik(n, l, giris, a, b, c=0.0, d=1.0):
    m = n.new("ShaderNodeMapRange")
    m.interpolation_type = "SMOOTHSTEP"
    m.inputs["From Min"].default_value, m.inputs["From Max"].default_value = a, b
    m.inputs["To Min"].default_value, m.inputs["To Max"].default_value = c, d
    l.new(giris, m.inputs["Value"])
    return m.outputs[0]


def _hesap(n, l, tur, a, b):
    m = n.new("ShaderNodeMath")
    m.operation = tur
    m.use_clamp = True
    for i, d in enumerate((a, b)):
        if isinstance(d, (int, float)):
            m.inputs[i].default_value = d
        else:
            l.new(d, m.inputs[i])
    return m.outputs[0]


def boyali(ad, acik, koyu, golge, puruz=0.8, metal=0.0, kenar=0.5, kenar_renk=None, desen=0.9, kabart=0.2, damar=None,
           degrade=0.22, ton=0.14, catlak=0.0, yosun=0.0, islak=0.0, kaplama=0.0, alt_yuzey=0.0, ao=0.9, ao_boy=0.7, parlak=0.3,
           isima=0.0):
    """Elle boyanmış gibi yüzey: üstü açık altı koyu geçiş, renkli gölge, açık kenar çizgisi; istenirse çatlak, yosun, ıslaklık.

    damar: ahşabın lif yönü ("x", "y", "z"; nesnenin kendi ekseni).
    """
    m = bpy.data.materials.get(ad)
    if m:
        return m
    m = bpy.data.materials.new(ad)
    _, n, l = t._dugum(m)
    cikis = n.new("ShaderNodeOutputMaterial")
    b = n.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], cikis.inputs[0])
    koor, bilgi, geo = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeObjectInfo"), n.new("ShaderNodeNewGeometry")
    harita = n.new("ShaderNodeMapping")
    l.new(koor.outputs["Object"], harita.inputs["Vector"])
    kaydir = n.new("ShaderNodeVectorMath")
    kaydir.operation = "SCALE"
    kaydir.inputs[0].default_value = (17.0, 31.0, 47.0)
    l.new(bilgi.outputs["Random"], kaydir.inputs["Scale"])
    l.new(kaydir.outputs[0], harita.inputs["Location"])
    if damar:
        harita.inputs["Scale"].default_value = tuple(0.55 if e == damar else 6.0 for e in "xyz")
    g = n.new("ShaderNodeTexNoise")
    g.inputs["Scale"].default_value = desen
    g.inputs["Detail"].default_value = 3.0
    g.inputs["Roughness"].default_value = 0.5
    g.inputs["Distortion"].default_value = 0.6
    l.new(harita.outputs[0], g.inputs["Vector"])
    renk = _karistir(n, l, "MIX", koyu, acik, _aralik(n, l, g.outputs[0], 0.33, 0.67))
    # Parçanın üstü aydınlık, altı koyu; her parça biraz başka tonda.
    ayir = n.new("ShaderNodeSeparateXYZ")
    l.new(koor.outputs["Generated"], ayir.inputs[0])
    hsv = n.new("ShaderNodeHueSaturation")
    fark = n.new("ShaderNodeMapRange")
    fark.inputs["To Min"].default_value, fark.inputs["To Max"].default_value = 1 - ton, 1 + ton
    l.new(bilgi.outputs["Random"], fark.inputs["Value"])
    ust = n.new("ShaderNodeMapRange")
    ust.inputs["To Min"].default_value, ust.inputs["To Max"].default_value = 1 - degrade, 1 + degrade
    l.new(ayir.outputs["Z"], ust.inputs["Value"])
    deger = n.new("ShaderNodeMath")
    deger.operation = "MULTIPLY"
    l.new(fark.outputs[0], deger.inputs[0])
    l.new(ust.outputs[0], deger.inputs[1])
    l.new(deger.outputs[0], hsv.inputs["Value"])
    kay2 = n.new("ShaderNodeMath")
    kay2.operation = "MULTIPLY_ADD"
    kay2.inputs[1].default_value, kay2.inputs[2].default_value = ton * 0.22, 0.5 - ton * 0.11
    l.new(bilgi.outputs["Random"], kay2.inputs[0])
    l.new(kay2.outputs[0], hsv.inputs["Hue"])
    l.new(renk, hsv.inputs["Color"])
    renk = hsv.outputs[0]
    yukseklik = g.outputs[0]
    if catlak > 0:
        v = n.new("ShaderNodeTexVoronoi")
        v.feature = "DISTANCE_TO_EDGE"
        v.inputs["Scale"].default_value = 0.75
        egri = n.new("ShaderNodeTexNoise")
        egri.inputs["Scale"].default_value = 2.2
        l.new(harita.outputs[0], egri.inputs["Vector"])
        top = n.new("ShaderNodeVectorMath")
        top.operation = "MULTIPLY_ADD"
        top.inputs[1].default_value = (0.7, 0.7, 0.7)
        l.new(egri.outputs[1], top.inputs[0])
        l.new(harita.outputs[0], top.inputs[2])
        l.new(top.outputs[0], v.inputs["Vector"])
        cizgi = _aralik(n, l, v.outputs[0], 0.0, 0.035, 1.0, 0.0)
        maske = _hesap(n, l, "MULTIPLY", cizgi, _aralik(n, l, g.outputs[0], 0.50, 0.60))
        renk = _karistir(n, l, "MIX", renk, golge, _hesap(n, l, "MULTIPLY", maske, catlak))
        yukseklik = _hesap(n, l, "SUBTRACT", g.outputs[0], _hesap(n, l, "MULTIPLY", maske, 0.5))
    # Yıpranmış açık kenarlar.
    kr = _aralik(n, l, geo.outputs["Pointiness"], 0.505, 0.57)
    renk = _karistir(n, l, "MIX", renk, kenar_renk or tuple(min(1.0, c * 1.9 + 0.04) for c in acik), _hesap(n, l, "MULTIPLY", kr, kenar))
    if yosun > 0:
        nz = n.new("ShaderNodeSeparateXYZ")
        l.new(geo.outputs["Normal"], nz.inputs[0])
        gy = n.new("ShaderNodeTexNoise")
        gy.inputs["Scale"].default_value = 1.1
        gy.inputs["Detail"].default_value = 4.0
        l.new(geo.outputs["Position"], gy.inputs["Vector"])
        yer = n.new("ShaderNodeSeparateXYZ")
        l.new(geo.outputs["Position"], yer.inputs[0])
        alcak = _aralik(n, l, yer.outputs["Z"], 0.0, 2.2, 0.10, 0.0)
        top = _hesap(n, l, "ADD", _hesap(n, l, "ADD", gy.outputs[0], alcak), _hesap(n, l, "MULTIPLY", nz.outputs["Z"], 0.17))
        maske = _aralik(n, l, top, 0.66, 0.74)
        yes = _karistir(n, l, "MIX", (0.055, 0.17, 0.10), (0.20, 0.36, 0.12), _aralik(n, l, g.outputs[0], 0.35, 0.65))
        renk = _karistir(n, l, "MIX", renk, yes, _hesap(n, l, "MULTIPLY", maske, yosun))
    a = n.new("ShaderNodeAmbientOcclusion")
    a.inputs["Distance"].default_value = ao_boy
    a.samples = 6
    renk = _karistir(n, l, "MIX", renk, golge, _hesap(n, l, "MULTIPLY", _aralik(n, l, a.outputs["AO"], 0.15, 0.95, 1.0, 0.0), ao))
    l.new(renk, b.inputs["Base Color"])
    b.inputs["Metallic"].default_value = metal
    b.inputs["Specular IOR Level"].default_value = parlak
    b.inputs["Coat Weight"].default_value = kaplama
    b.inputs["Coat Roughness"].default_value = 0.10
    if islak > 0:
        gi = n.new("ShaderNodeTexNoise")
        gi.inputs["Scale"].default_value = 0.55
        l.new(geo.outputs["Position"], gi.inputs["Vector"])
        l.new(_aralik(n, l, gi.outputs[0], 0.47, 0.60, puruz, 0.16), b.inputs["Roughness"])
        l.new(_aralik(n, l, gi.outputs[0], 0.47, 0.60, parlak, islak), b.inputs["Specular IOR Level"])
    else:
        b.inputs["Roughness"].default_value = puruz
    if alt_yuzey > 0:
        b.inputs["Subsurface Weight"].default_value = alt_yuzey
        b.inputs["Subsurface Radius"].default_value = (0.4, 0.25, 0.15)
    if isima > 0:
        l.new(renk, b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = isima
    if kabart > 0:
        kab = n.new("ShaderNodeBump")
        kab.inputs["Strength"].default_value = kabart
        kab.inputs["Distance"].default_value = 0.10
        l.new(yukseklik, kab.inputs["Height"])
        l.new(kab.outputs[0], b.inputs["Normal"])
    return m


def TAS_SOGUK(): return boyali("z_tas_soguk", (0.275, 0.305, 0.545), (0.175, 0.185, 0.385), (0.050, 0.044, 0.130), catlak=0.75, yosun=0.85, kenar=0.40, kenar_renk=(0.44, 0.50, 0.78))
def TAS_CIKMA(): return boyali("z_tas_cikma", (0.335, 0.285, 0.50), (0.215, 0.175, 0.36), (0.065, 0.042, 0.130), catlak=0.7, yosun=0.7, kenar=0.45, kenar_renk=(0.60, 0.54, 0.80))
def TAS_UST(): return boyali("z_tas_ust", (0.215, 0.180, 0.345), (0.135, 0.108, 0.240), (0.050, 0.034, 0.105), catlak=0.7, yosun=0.6, kenar=0.35, kenar_renk=(0.42, 0.37, 0.60))
def TAS_SICAK(): return boyali("z_tas_sicak", (0.70, 0.50, 0.32), (0.46, 0.30, 0.205), (0.15, 0.06, 0.085), catlak=0.55, yosun=0.35, kenar=0.55, kenar_renk=(0.95, 0.76, 0.54))
def TAS_ON(): return boyali("z_tas_on", (0.56, 0.375, 0.250), (0.330, 0.200, 0.160), (0.085, 0.030, 0.060), catlak=0.85, yosun=0.6, kenar=0.85, kenar_renk=(0.92, 0.68, 0.48), degrade=0.34, ton=0.18)
def TAS_YER(): return boyali("z_tas_yer", (0.34, 0.33, 0.52), (0.225, 0.21, 0.38), (0.060, 0.045, 0.125), catlak=0.7, yosun=0.25, kenar=0.5, kenar_renk=(0.58, 0.60, 0.86), islak=0.75, degrade=0.05)
def TAS_KREM(): return boyali("z_tas_krem", (0.85, 0.62, 0.36), (0.68, 0.44, 0.23), (0.32, 0.13, 0.05), kenar=0.5, kenar_renk=(1.0, 0.88, 0.6), kabart=0.1)
def HARC(): return boyali("z_harc", (0.115, 0.112, 0.235), (0.085, 0.082, 0.185), (0.045, 0.038, 0.105), kenar=0, degrade=0, ton=0)
def AHSAP(eks): return boyali("z_ahsap_" + eks, (0.50, 0.225, 0.075), (0.265, 0.100, 0.034), (0.075, 0.020, 0.022), puruz=0.5, kenar=0.6, kenar_renk=(0.86, 0.48, 0.20), damar=eks, desen=1.2, kabart=0.55, ton=0.2, ao_boy=0.35, parlak=0.4)
def ALTIN(): return boyali("z_altin", (1.0, 0.71, 0.20), (0.96, 0.57, 0.11), (0.42, 0.13, 0.02), puruz=0.24, metal=0.85, kenar=0.75, kenar_renk=(1.0, 0.86, 0.48), kabart=0.04, degrade=0.10, ton=0.04, ao_boy=0.22, ao=0.75)
def BRONZ(): return boyali("z_bronz", (0.95, 0.56, 0.17), (0.80, 0.38, 0.09), (0.26, 0.07, 0.02), puruz=0.27, metal=0.88, kenar=0.7, kenar_renk=(1.0, 0.80, 0.42), kabart=0.05, degrade=0.12, ton=0.05, ao_boy=0.25, ao=0.8)
def BAKIR(): return boyali("z_bakir", (0.78, 0.35, 0.17), (0.52, 0.19, 0.10), (0.16, 0.035, 0.04), puruz=0.33, metal=0.72, kenar=0.6, kenar_renk=(1.0, 0.68, 0.42), kabart=0.10, desen=1.6, degrade=0.18, ton=0.03, ao_boy=0.5)
def DEMIR(): return boyali("z_demir", (0.155, 0.155, 0.26), (0.085, 0.082, 0.16), (0.022, 0.018, 0.050), puruz=0.45, metal=0.15, parlak=0.55, kenar=0.7, kenar_renk=(0.42, 0.44, 0.68), kabart=0.15, desen=2.0, ton=0.08, ao_boy=0.3)
def KUMAS_MOR(): return boyali("z_kumas", (0.30, 0.075, 0.60), (0.20, 0.035, 0.44), (0.055, 0.008, 0.15), puruz=0.75, kenar=0.25, kenar_renk=(0.55, 0.25, 0.85), kabart=0.08, ton=0.03, degrade=0.15)
def KIRMIZI(): return boyali("z_kirmizi", (0.80, 0.030, 0.045), (0.62, 0.012, 0.030), (0.22, 0.0, 0.015), puruz=0.28, kenar=0.25, kenar_renk=(1.0, 0.30, 0.25), kabart=0.0, ton=0.0, kaplama=0.8, parlak=0.5, ao_boy=0.2)
def KOYU(): return boyali("z_koyu", (0.040, 0.020, 0.035), (0.030, 0.012, 0.028), (0.012, 0.004, 0.012), kenar=0, kabart=0, ton=0, degrade=0)


def toplam_isik(ad, renk, guc, tur="KURE", kuvvet=2.0):
    """Arkasına ışık ekleyen saydam yüzey: hale (KURE) ya da ay ışığı huzmesi (HUZME, uv ile)."""
    m = bpy.data.materials.new(ad)
    _, n, l = t._dugum(m)
    cikis, say, e, top = (n.new("ShaderNode" + a) for a in ("OutputMaterial", "BsdfTransparent", "Emission", "AddShader"))
    l.new(say.outputs[0], top.inputs[0])
    l.new(e.outputs[0], top.inputs[1])
    l.new(top.outputs[0], cikis.inputs[0])
    e.inputs[0].default_value = (*renk, 1)
    koor, ay = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeSeparateXYZ")
    if tur == "KURE":
        uz = n.new("ShaderNodeVectorMath")
        uz.operation = "LENGTH"
        l.new(koor.outputs["Object"], uz.inputs[0])
        k = _aralik(n, l, uz.outputs["Value"], 0.0, 1.0, 1.0, 0.0)
        k = _hesap(n, l, "POWER", k, kuvvet)
    else:
        l.new(koor.outputs["UV"], ay.inputs[0])
        yan = _hesap(n, l, "MULTIPLY", _aralik(n, l, ay.outputs[0], 0.0, 0.30), _aralik(n, l, ay.outputs[0], 0.70, 1.0, 1.0, 0.0))
        k = _hesap(n, l, "MULTIPLY", yan, _hesap(n, l, "MULTIPLY", _aralik(n, l, ay.outputs[1], 0.0, 0.95, 0.30, 1.0), _aralik(n, l, ay.outputs[1], 0.74, 0.90, 1.0, 0.12)))
        # Huzme düz bir perde gibi durmasın: ince ışık telleri.
        tel = n.new("ShaderNodeTexNoise")
        tel.noise_dimensions = "1D"
        tel.inputs["Scale"].default_value = 9.0
        l.new(ay.outputs[0], tel.inputs["W"])
        k = _hesap(n, l, "MULTIPLY", k, _aralik(n, l, tel.outputs[0], 0.25, 0.75, 0.45, 1.0))
    guc_ = n.new("ShaderNodeMath")
    guc_.operation = "MULTIPLY"
    guc_.inputs[1].default_value = guc
    l.new(k, guc_.inputs[0])
    l.new(guc_.outputs[0], e.inputs[1])
    return m


def yalniz_goruntu(o):
    """Yalnız kameranın gördüğü süs (hale, gök): ışığı ve gölgeyi etkilemez."""
    for a in ("visible_shadow", "visible_diffuse", "visible_glossy", "visible_transmission"):
        setattr(o, a, False)
    return o


def hale(ad, sx, sy, y, r, renk, guc, kuvvet=2.0):
    o = t.silindir(ad, 1.0, 0.001, (X(sx, y), y, Z(sy, y)), toplam_isik(ad, renk, guc, "KURE", kuvvet), don=(D90, 0, 0), pah=0)
    o.scale = (U(r, y), U(r, y), 1)
    return yalniz_goruntu(o)


# ---------------------------------------------------------------- parçalar
def orgu_nesne(ad, dugumler, yuzler, mat, yer=(0, 0, 0), don=(0, 0, 0)):
    m = bpy.data.meshes.new(ad)
    m.from_pydata(dugumler, [], yuzler)
    m.update()
    return t.duzgun(t._nesne(ad, m, mat, yer, don))


def tas(ad, boy, yer, mat, r=0.16, sis=0.05, egri=0.035, tohum=0, don=(0, 0, 0), orta=4):
    """Tombul taş: kenarları yuvarlak, yüzü hafif şiş, köşeleri çarpık."""
    rs = random.Random(tohum)
    h = [b / 2 for b in boy]
    r = min(r, min(h) * 0.8)
    kay = Vector([rs.uniform(0, 90) for _ in range(3)])
    kose = {(i, j, k): Vector([rs.uniform(-egri, egri) for _ in range(3)]) for i in (0, 1) for j in (0, 1) for k in (0, 1)}
    ornek = []
    for a in range(3):
        ic = h[a] - r
        o_ = [-ic - r * q for q in (1.0, 0.55, 0.25)] + [-ic + 2 * ic * i / orta for i in range(orta + 1)] + [ic + r * q for q in (0.25, 0.55, 1.0)]
        ornek.append(o_)
    dugum, sira, yuz = [], {}, []

    def nokta(p):
        anahtar = tuple(round(c, 5) for c in p)
        if anahtar in sira:
            return sira[anahtar]
        q = Vector([max(-(h[a] - r), min(h[a] - r, p[a])) for a in range(3)])
        yon = (Vector(p) - q).normalized()
        u = [p[a] / h[a] for a in range(3)]
        s = q + yon * r
        for a in range(3):
            b, c = (a + 1) % 3, (a + 2) % 3
            s[a] += yon[a] ** 2 * (1 if yon[a] > 0 else -1) * sis * (1 - u[b] ** 2) * (1 - u[c] ** 2)
        k = Vector()
        for (i, j, l_), v in kose.items():
            k += v * ((1 + (2 * i - 1) * u[0]) * (1 + (2 * j - 1) * u[1]) * (1 + (2 * l_ - 1) * u[2]) / 8)
        s += k + yon * (noise.noise(s * 1.7 + kay) * egri * 1.3 + noise.noise(s * 5.0 + kay) * egri * 0.45)
        sira[anahtar] = len(dugum)
        dugum.append(s)
        return sira[anahtar]

    for a in range(3):
        b, c = (a + 1) % 3, (a + 2) % 3
        for yon in (-1, 1):
            for i in range(len(ornek[b]) - 1):
                for j in range(len(ornek[c]) - 1):
                    kare = []
                    for di, dj in ((0, 0), (1, 0), (1, 1), (0, 1)):
                        p = [0, 0, 0]
                        p[a], p[b], p[c] = yon * h[a], ornek[b][i + di], ornek[c][j + dj]
                        kare.append(nokta(p))
                    yuz.append(kare if yon > 0 else kare[::-1])
    return orgu_nesne(ad, dugum, yuz, mat, yer, don)


def orgu_duvar(ad, x0, x1, z0, z1, y, mat, sira=1.0, en=(1.4, 2.4), derin=0.8, tohum=1, delikler=(), **ek):
    """Taş örgü; delikler (x0, x1, z0, z1) çevresinde taşlar tam kenarda biter. Arkasında harç dolgusu vardır."""
    r = random.Random(tohum)
    kesim = sorted({z0, z1, *[k for d in delikler for k in d[2:] if z0 < k < z1]})
    siralar = []
    for a, b in zip(kesim, kesim[1:]):
        adet = max(1, round((b - a) / sira))
        siralar += [(a + (b - a) * i / adet, a + (b - a) * (i + 1) / adet) for i in range(adet)]
    cikti, no = [], 0
    for a, b in siralar:
        parcalar = [(x0, x1)]
        for hx0, hx1, hz0, hz1 in delikler:
            if hz0 < (a + b) / 2 < hz1:
                parcalar = [p for p0, p1 in parcalar for p in ((p0, min(p1, hx0)), (max(p0, hx1), p1)) if p[1] - p[0] > 0.05]
        for p0, p1 in parcalar:
            adet = max(1, round((p1 - p0) / r.uniform(*en)))
            sinir = [p0] + [p0 + (p1 - p0) * (i + r.uniform(-0.28, 0.28)) / adet for i in range(1, adet)] + [p1]
            for s0, s1 in zip(sinir, sinir[1:]):
                cikti.append(tas(f"{ad}{no}", (s1 - s0 - 0.07, derin, b - a - 0.07), ((s0 + s1) / 2, y + derin / 2 + r.uniform(-0.09, 0.05), (a + b) / 2),
                                 mat, tohum=r.random(), **ek))
                no += 1
            cikti.append(t.kutu(f"{ad}harc{no}", (p1 - p0, derin, b - a + 0.02), ((p0 + p1) / 2, y + 0.24 + derin / 2, (a + b) / 2), HARC(), pah=0))
    return cikti


def kemer(ad, mx, mz, ric, rdis, y, derin, mat, adet, a0=0.0, a1=math.pi, tohum=0, rz=None, **ek):
    """Kemer taşları. rz verilirse basık (elips) kemer: ric yatay, rz dikey iç yarıçap."""
    cikti, rz = [], rz or ric
    kal = rdis - ric
    for i in range(adet):
        a = a0 + (a1 - a0) * (i + 0.5) / adet
        px, pz = (ric + kal / 2) * math.cos(a), (rz + kal / 2) * math.sin(a)
        tx, tz = -(ric + kal / 2) * math.sin(a), (rz + kal / 2) * math.cos(a)
        uz = math.hypot(tx, tz) * abs(a1 - a0) / adet
        cikti.append(tas(f"{ad}{i}", (uz - 0.045, derin, kal), (mx + px, y + derin / 2, mz + pz), mat, tohum=tohum + i,
                         don=(0, -math.atan2(tz, tx), 0), **ek))
    return cikti


def yumusat(noktalar, tur=2):
    """Çokgenin köşelerini yuvarlar."""
    for _ in range(tur):
        yeni = []
        for i, a in enumerate(noktalar):
            b = noktalar[(i + 1) % len(noktalar)]
            yeni += [(a[0] * 0.75 + b[0] * 0.25, a[1] * 0.75 + b[1] * 0.25), (a[0] * 0.25 + b[0] * 0.75, a[1] * 0.25 + b[1] * 0.75)]
        noktalar = yeni
    return noktalar


def olcekle(noktalar, k, kz=None, dx=0.0, dz=0.0):
    return [(x * k + dx, z * (kz or k) + dz) for x, z in noktalar]


def kedi_kafa(kulak=1.0):
    """Kedi kafası dış çizgisi: eni yaklaşık 1, boyu yaklaşık 1."""
    sol = [(0.0, 0.33), (-0.17, 0.33), (-0.30, 0.42 + 0.02 * kulak), (-0.43, 0.42 + 0.22 * kulak), (-0.50, 0.28), (-0.54, 0.02), (-0.47, -0.22), (-0.27, -0.38), (0.0, -0.42)]
    return yumusat(sol[:-1] + [sol[-1]] + [(-x, z) for x, z in sol[-2:0:-1]], 3)


def sisik(ad, noktalar, yuk, yer, mat, don=(0, 0, 0), etek=0.05):
    """Dış çizgisi (x, z) verilen yastık gibi kabarık yüz; düz levhanın tersine ışığı yumuşak alır. Öne (-y) şişer."""
    n, nok, yuz = len(noktalar), [(x, etek, z) for x, z in noktalar], []
    halkalar = [math.cos(math.pi / 2 * i / 8) for i in range(8)]
    for f in halkalar:
        nok += [(x * f, -yuk * math.sqrt(1 - f * f), z * f) for x, z in noktalar]
    nok.append((0, -yuk, 0))
    for j in range(len(halkalar)):
        yuz += [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for i in range(n)]
    son = len(halkalar) * n
    yuz += [(son + i, son + (i + 1) % n, len(nok) - 1) for i in range(n)]
    o = orgu_nesne(ad, nok, yuz, mat, yer, don)
    import bmesh
    b = bmesh.new()
    b.from_mesh(o.data)
    bmesh.ops.recalc_face_normals(b, faces=b.faces)
    b.to_mesh(o.data)
    b.free()
    return t.duzgun(o)


def kedi_yuzu(ad, boy, yer, mat, cizgi, burun, yuk=0.16):
    """Kabarık, uyuklayan kedi yüzü: kapalı gözler ve burun kabarıklığın üstüne oturur."""
    x, y, z = yer
    p = [sisik(ad, olcekle(kedi_kafa(1.15), boy), yuk * boy, yer, mat, etek=0.10 * boy)]
    for yan in (-1, 1):
        p.append(t.boru(f"{ad}goz{yan}", [(x + yan * q * boy, y - (yuk + 0.005) * boy * math.sqrt(1 - (q / 0.56) ** 2), z + h * boy)
                                          for q, h in ((0.10, 0.03), (0.155, 0.085), (0.22, 0.10), (0.285, 0.075), (0.33, 0.015))], 0.026 * boy, cizgi, 6))
    p.append(t.kure(f"{ad}burun", 0.060 * boy, (x, y - (yuk + 0.005) * boy, z - 0.075 * boy), burun, olcek=(1.25, 0.6, 0.85), dilim=20))
    return p


def pati(ad, boy, yer, mat, kalinlik=0.08):
    """Tombul pati kabartması: şişkin yastıklar ışığı yumuşak alır."""
    cikti = []
    for i, (rx, rz, mx, mz, a) in enumerate(((0.34, 0.265, 0, -0.17, 0), (0.135, 0.175, -0.365, 0.13, 0.35), (0.145, 0.195, -0.14, 0.33, 0.1),
                                             (0.145, 0.195, 0.14, 0.33, -0.1), (0.135, 0.175, 0.365, 0.13, -0.35))):
        c = t.cokgen(f"{ad}d{i}", olcekle(t.elips(rx * 0.86, rz * 0.86, n=28), boy), kalinlik, (yer[0] + mx * boy, yer[1], yer[2] + mz * boy), mat, pah=0.045 * boy, don=(0, -a, 0))
        k = t.kure(f"{ad}{i}", 1.0, (yer[0] + mx * boy, yer[1] - kalinlik / 2, yer[2] + mz * boy), mat, olcek=(rx * boy * 1.04, 0.062 * boy + kalinlik * 0.3, rz * boy * 1.04), don=(0, -a, 0), dilim=32)
        cikti += [c, k]
    return cikti


def fener(ad, sx, sy, y, olcek=1.0, guc=200.0, zincir_ust=None, hale_r=150, hale_guc=0.33):
    """Kedi kulaklı altın fener: camın içinde mum alevi, çevresinde sıcak hale."""
    x, z, s = X(sx, y), Z(sy, y), olcek * oran(y)
    al, p = ALTIN(), []
    cam = bpy.data.materials.get("z_fener_cam")
    if not cam:
        cam = bpy.data.materials.new("z_fener_cam")
        _, n, l = t._dugum(cam)
        cikis, e, kat, ram = (n.new("ShaderNode" + a) for a in ("OutputMaterial", "Emission", "LayerWeight", "ValToRGB"))
        kat.inputs[0].default_value = 0.35
        ram.color_ramp.elements[0].color, ram.color_ramp.elements[1].color = (1.0, 0.78, 0.30, 1), (0.95, 0.30, 0.04, 1)
        ram.color_ramp.elements[1].position = 0.8
        l.new(kat.outputs["Facing"], ram.inputs[0])
        l.new(ram.outputs[0], e.inputs[0])
        e.inputs[1].default_value = 1.15
        l.new(e.outputs[0], cikis.inputs[0])
    alev = bpy.data.materials.get("z_alev") or t.isik_malzemesi("z_alev", (1.0, 0.96, 0.72), 1.6)
    p.append(t.silindir(ad + "cam", 0.215 * s, 0.56 * s, (x, y, z), cam, pah=0.05 * s, ust=0.245 * s))
    p.append(t.kure(ad + "alev", 0.085 * s, (x, y - 0.24 * s, z - 0.03 * s), alev, olcek=(0.85, 0.3, 1.9)))
    p.append(t.silindir(ad + "taban", 0.32 * s, 0.10 * s, (x, y, z - 0.33 * s), al, pah=0.035 * s, ust=0.27 * s))
    p.append(t.kure(ad + "topuz", 0.09 * s, (x, y, z - 0.42 * s), al))
    p.append(t.silindir(ad + "sacak", 0.355 * s, 0.075 * s, (x, y, z + 0.30 * s), al, pah=0.03 * s))
    p.append(t.silindir(ad + "cati", 0.33 * s, 0.22 * s, (x, y, z + 0.43 * s), al, pah=0.04 * s, ust=0.10 * s))
    p.append(t.kure(ad + "tepe", 0.085 * s, (x, y, z + 0.56 * s), al))
    p.append(t.halka(ad + "kulp", 0.10 * s, 0.030 * s, (x, y, z + 0.70 * s), al, don=(D90, 0, 0)))
    for yan in (-1, 1):
        p.append(t.cokgen(f"{ad}kulak{yan}", yumusat([(-0.11 * s, -0.08 * s), (0.11 * s, -0.08 * s), (yan * 0.05 * s, 0.19 * s)], 2), 0.05 * s,
                          (x + yan * 0.215 * s, y - 0.12 * s, z + 0.42 * s), al, pah=0.02 * s, don=(0, 0, 0)))
    for i in range(6):
        a = math.pi / 6 + i * math.pi / 3
        p.append(t.boru(f"{ad}tel{i}", [(x + q * s * math.cos(a), y + q * s * math.sin(a), z + h * s) for q, h in ((0.27, -0.30), (0.285, 0.0), (0.30, 0.29))], 0.026 * s, al))
    if zincir_ust:
        p += bakla_zinciri(ad + "z", [(x, y, z + 0.80 * s), (x, y, Z(zincir_ust, y))], 0.24 * s, 0.030 * s, DEMIR())
    p.append(hale(ad + "hale", sx, sy, y - 0.6 * s, hale_r, (1.0, 0.50, 0.16), hale_guc))
    t.nokta_isik(ad + "isik", (x, y - 0.75 * s, z - 0.05), (1.0, 0.52, 0.20), guc, 0.35)
    return p


def bakla(ad, uz, en, kal, mat):
    """Tek zincir halkası: uzun ekseni yerel x, geniş yüzü -y'ye bakar."""
    r, d = en / 2 - kal, uz / 2 - en / 2
    nok = [(d + r * math.sin(a), 0, r * math.cos(a)) for a in [math.pi * i / 6 for i in range(7)]]
    nok += [(-x, 0, -z) for x, _, z in nok]
    return t.boru(ad, nok, kal, mat, 6, kapali=True)


def bakla_zinciri(ad, noktalar, uz, kal, mat, en=None, yatik=0.0):
    """Noktalardan geçen kalın halkalı zincir; komşu halkalar birbirine diktir."""
    v = [Vector(p) for p in noktalar]
    boylar = [(b - a).length for a, b in zip(v, v[1:])]
    toplam, en = sum(boylar), en or uz * 0.68
    adim = uz - 2.3 * kal
    adet = max(1, round(toplam / adim))
    if adet % 2 == 0:
        adet += 1

    def nerede(s):
        for (a, b), k in zip(zip(v, v[1:]), boylar):
            if s <= k or b is v[-1]:
                return a + (b - a) * (s / k), (b - a).normalized()
            s -= k
    cikti = []
    for i in range(adet):
        p, yon = nerede(toplam * (i + 0.5) / adet)
        o = bakla(f"{ad}{i}", toplam / adet + 2.3 * kal, en, kal, mat)
        o.location = p
        # Ortadaki halkanın geniş yüzü öne bakar.
        dik = (i - adet // 2) % 2
        o.rotation_mode = "XYZ"
        from mathutils import Matrix
        egim = Matrix.Rotation(math.radians(74 if dik else 0) + yatik, 3, "X")
        o.rotation_euler = (Matrix.Rotation(-math.atan2(yon.z, yon.x), 3, "Y") @ egim).to_euler()
        cikti.append(o)
    return cikti


# ---------------------------------------------------------------- sahnenin bölümleri
def arka_duvar():
    p = []
    wx, wy, yarim, alt, omuz = -118, DUVAR, 96, 588, 668
    cx, r = X(wx, wy), U(yarim, wy)
    z0, zo = Z(alt, wy), Z(omuz, wy)
    pencere = (cx - r, cx + r, z0, zo + r)
    sag = X(150, DUVAR)
    p += orgu_duvar("duvar", -9.8, sag + 0.9, 0, 13.4, DUVAR, TAS_SOGUK(), sira=1.12, en=(1.7, 2.7), tohum=11, delikler=[pencere], r=0.20, sis=0.07, egri=0.05)

    # Pencere: gece göğü, dolunay, parmaklık, kalın taş söve.
    gok = bpy.data.materials.new("z_gok")
    _, n, l = t._dugum(gok)
    cikis, e, koor, ay, ram = (n.new("ShaderNode" + a) for a in ("OutputMaterial", "Emission", "TexCoord", "SeparateXYZ", "ValToRGB"))
    l.new(koor.outputs["Generated"], ay.inputs[0])
    l.new(ay.outputs["Z"], ram.inputs[0])
    ram.color_ramp.elements[0].color, ram.color_ramp.elements[1].color = (0.060, 0.125, 0.42, 1), (0.014, 0.026, 0.15, 1)
    l.new(ram.outputs[0], e.inputs[0])
    l.new(e.outputs[0], cikis.inputs[0])
    gy = 9.5
    p.append(yalniz_goruntu(t.kutu("gok", (6, 0.05, U(250, gy)), (X(wx, gy), gy, Z(680, gy)), gok, pah=0)))
    ax, az, ar = -80, 690, 43
    p.append(hale("ayhale", ax, az, gy - 0.25, 120, (0.34, 0.50, 1.0), 0.42, 1.8))
    p.append(yalniz_goruntu(t.silindir("ay", U(ar, gy), 0.02, (X(ax, gy), gy - 0.4, Z(az, gy)), t.isik_malzemesi("z_ay", (1.0, 0.95, 0.76), 1.0), don=(D90, 0, 0), pah=0)))
    # Ayın lekeleri: silik bir pati.
    p += [yalniz_goruntu(o) for o in t.pati("ayleke", U(40, gy), (X(ax, gy), gy - 0.45, Z(az - 2, gy)), t.isik_malzemesi("z_ayleke", (0.84, 0.68, 0.42), 0.95), 0.001)]
    yildiz = t.isik_malzemesi("z_yildiz", (0.85, 0.92, 1.0), 1.0)
    for i, (sx, sy, b) in enumerate(((-196, 705, 3.2), (-170, 742, 2.4), (-190, 640, 2.2), (-150, 675, 2.6), (-48, 748, 2.4), (-166, 612, 2.0), (-36, 630, 2.6))):
        p.append(yalniz_goruntu(t.kure(f"yildiz{i}", U(b, gy), (X(sx, gy), gy - 0.3, Z(sy, gy)), yildiz, dilim=12)))
    bulut = t.isik_malzemesi("z_bulut", (0.14, 0.22, 0.52), 1.0)
    for i, (sx, sy, a, b) in enumerate(((-60, 622, 34, 9), (-88, 615, 26, 8), (-30, 612, 30, 10), (-190, 603, 34, 9), (-160, 598, 26, 8))):
        p.append(yalniz_goruntu(t.kure(f"bulut{i}", 1, (X(sx, gy), gy - 0.6, Z(sy, gy)), bulut, olcek=(U(a, gy), 0.02, U(b, gy)))))
    sic = TAS_SICAK()
    dis = r + U(54, wy)
    p += kemer("pk", cx, zo, r, dis, wy - 0.42, 1.1, sic, 9, tohum=20, r=0.13, sis=0.05, egri=0.03)
    for yan in (-1, 1):
        for i in range(2):
            h = (zo - z0) / 2
            p.append(tas(f"psove{yan}{i}", (dis - r, 1.1, h - 0.04), (cx + yan * (r + dis) / 2, wy + 0.13, z0 + h * (i + 0.5)), sic, tohum=40 + i + yan, r=0.13, egri=0.03))
    p.append(tas("pesik", (2 * dis + 0.26, 1.5, 0.42), (cx, wy - 0.05, z0 - 0.20), sic, tohum=47, r=0.14, egri=0.04, orta=8))
    for yan in (-1, 1):
        p.append(tas(f"pdestek{yan}", (0.42, 0.9, 0.42), (cx + yan * (dis - 0.3), wy - 0.1, z0 - 0.56), sic, tohum=49 + yan, r=0.14))
    dem = DEMIR()
    for i in range(4):
        x = cx + r * (-0.6 + 0.4 * i)
        p.append(t.silindir(f"par{i}", 0.075, 3.4, (x, wy + 0.25, zo + 0.1), dem, pah=0, kenar=16))
        p.append(t.halka(f"parhalka{i}", 0.09, 0.035, (x, wy + 0.25, Z(655, wy)), ALTIN()))
    p.append(t.silindir("paryatay", 0.062, 2 * r + 0.3, (cx, wy + 0.22, Z(655, wy)), dem, don=(0, D90, 0), pah=0, kenar=16))

    # Üst duvarda taş kabartma: halka içinde uyuyan kedi.
    kx, ky, kz = X(-118, DUVAR), DUVAR - 0.10, Z(906, DUVAR)
    kab = TAS_CIKMA()
    p.append(t.silindir("madalyon", 0.78, 0.20, (kx, ky, kz), kab, don=(D90, 0, 0), pah=0.05))
    p.append(t.halka("madalyonh", 0.78, 0.12, (kx, ky - 0.10, kz), sic, don=(D90, 0, 0)))
    p += kedi_yuzu("madalyonk", 0.98, (kx, ky - 0.10, kz), boyali("z_kabartma", (0.72, 0.50, 0.31), (0.60, 0.39, 0.25), (0.20, 0.08, 0.09), kenar=0.3, kabart=0.05, ton=0.02), HARC(), HARC(), 0.22)
    return p


def flama(sx, ust, alt, en, y):
    """Dalgalı mor flama: altın kenar, altın pati ve balık, sivri iki uç."""
    p, x, k = [], X(sx, y), oran(y) / 100
    w, zu, za = en * k / 2, Z(ust, y), Z(alt, y)
    boy, al = zu - za, ALTIN()

    def yer(u, v):
        """u -1..1, v 0 (üst)..1 (uç)."""
        uc = 1 - 0.17 * (1 - abs(u))
        dz = v * boy * uc
        return Vector((x + u * w * (1 - 0.05 * v), y + 0.085 * math.sin(u * 5.2 + 0.7) * (0.35 + v) - 0.10 * v, zu - dz))
    nu, nv = 30, 40
    dugum = [yer(-1 + 2 * i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)]
    yuz = [(j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i) for j in range(nv) for i in range(nu)]
    p.append(orgu_nesne("flama", dugum, yuz, KUMAS_MOR()))
    kat = p[0].modifiers.new("kal", "SOLIDIFY")
    kat.thickness = 0.05
    kenar = [yer(-0.97, j / 10) for j in range(11)] + [yer(-0.97 + 1.94 * i / 14, 1.0) for i in range(1, 14)] + [yer(0.97, 1 - j / 10) for j in range(11)]
    p.append(t.boru("fkenar", [q + Vector((0, -0.04, 0)) for q in kenar], 0.045, al, 6))
    ic = [yer(-0.80, j / 10 * 0.955 + 0.02) for j in range(11)] + [yer(-0.80 + 1.6 * i / 14, 0.955) for i in range(1, 14)] + [yer(0.80, (1 - j / 10) * 0.955 + 0.02) for j in range(11)]
    p.append(t.boru("fic", [q + Vector((0, -0.03, 0)) for q in ic], 0.014, al, 6))
    p += pati("fpati", 0.66 * en * k, (x, y - 0.17, zu - boy * 0.34), al, 0.03)
    # Balık
    bal = [(-0.30, 0.0), (-0.16, 0.13), (0.05, 0.14), (0.20, 0.03), (0.34, 0.15), (0.32, 0.0), (0.34, -0.15), (0.20, -0.03), (0.05, -0.14), (-0.16, -0.13)]
    p.append(t.cokgen("fbalik", yumusat(olcekle(bal, 0.80 * en * k), 2), 0.03, (x, y - 0.21, zu - boy * 0.66), al, pah=0.02))
    p.append(t.kure("fbalikg", 0.022 * en * k, (x - 0.165 * en * k, y - 0.25, zu - boy * 0.66 + 0.02 * en * k), KUMAS_MOR(), dilim=12))
    p.append(t.boru("fbaliks", [(x + q * en * k, y - 0.245, zu - boy * 0.66 + h * en * k) for q, h in ((-0.075, 0.075), (-0.045, 0.0), (-0.075, -0.075))], 0.014, KUMAS_MOR()))
    p.append(t.silindir("fcubuk", 0.065, w * 2 + 0.28, (x, y - 0.03, zu + 0.04), al, don=(0, D90, 0), pah=0.02, kenar=20))
    for yan in (-1, 1):
        p.append(t.kure(f"fuc{yan}", 0.115, (x + yan * (w + 0.15), y - 0.03, zu + 0.04), al))
        # Çubuğu tutan ip ve uçlardaki püsküller.
        p.append(t.boru(f"fip{yan}", [(x + yan * w * 0.9, y - 0.05, zu + 0.08), (x + yan * w * 0.4, y - 0.05, zu + 0.30), (x, y - 0.05, zu + 0.46)], 0.026, al))
        u = yer(yan * 0.97, 1.0)
        p.append(t.kure(f"fpust{yan}", 0.075, u + Vector((0, -0.05, -0.05)), al))
        p.append(t.silindir(f"fpusk{yan}", 0.10, 0.26, u + Vector((0, -0.05, -0.21)), al, ust=0.045, pah=0.03))
    p.append(t.kure("fcivi", 0.085, (x, y - 0.05, zu + 0.47), DEMIR()))
    return p


def ranza():
    """Duvara zincirle asılı tahta yatak, mor yastık; altında meraklı bir fare deliği."""
    p, y, k = [], DUVAR - 0.75, oran(DUVAR - 0.75)
    x0, x1, z = X(-428, y), X(-246, y), Z(300, y)
    for i in range(3):
        p.append(t.kutu(f"ranza{i}", (x1 - x0, 0.46, 0.20), ((x0 + x1) / 2, DUVAR - 0.28 - i * 0.48, z), AHSAP("x"), pah=0.07, bozuk=0.02, tohum=70 + i))
    al, dem = ALTIN(), DEMIR()
    for sx in (-412, -262):
        x = X(sx, y)
        p.append(t.kutu(f"rkusak{sx}", (0.16, 1.5, 0.27), (x, DUVAR - 0.76, z), dem, pah=0.05))
        p.append(t.kure(f"rcivi{sx}", 0.07, (x, DUVAR - 1.52, z), al))
        p += bakla_zinciri(f"rz{sx}", [(x, DUVAR - 1.45, z + 0.12), (x, DUVAR - 0.05, z + 1.55)], 0.27, 0.036, dem)
        p.append(t.kure(f"rduvar{sx}", 0.13, (x, DUVAR - 0.03, z + 1.6), dem))
    # Yastık
    yx, yz = X(-362, y), z + 0.53
    nok, yuz, n = [], [], 28
    for yan in (1, -1):
        for j in range(n + 1):
            for i in range(n + 1):
                u, v = -1 + 2 * i / n, -1 + 2 * j / n
                h = max(0.0, (1 - u ** 4) * (1 - v ** 4)) ** 0.42
                ic = 1 - 0.13 * (1 - abs(u * v)) * max(abs(u), abs(v)) ** 3
                nok.append((u * 0.60 * ic, v * 0.46 * ic, yan * (0.27 * h - 0.10 * math.exp(-(u * u + v * v) * 14) + 0.016 * math.sin(4 * math.atan2(v, u) + 1) * h * min(1, 2 * math.hypot(u, v)))))
    s = (n + 1) ** 2
    for j in range(n):
        for i in range(n):
            a = j * (n + 1) + i
            kare = (a, a + 1, a + n + 2, a + n + 1)
            yuz += [kare, tuple(s + q for q in kare[::-1])]
    yas = orgu_nesne("yastik", nok, yuz, KUMAS_MOR(), (yx, DUVAR - 0.95, yz), (math.radians(58), 0.12, 0.10))
    p.append(yas)
    bpy.context.view_layer.update()
    cev = yas.matrix_world.copy()
    p.append(t.kure("yasdugme", 0.065, cev @ Vector((0, 0, 0.19)), al))
    kon = []
    for i in range(48):
        a = 2 * math.pi * i / 48
        m_ = max(abs(math.cos(a)), abs(math.sin(a)))
        u, v = math.cos(a) / m_, math.sin(a) / m_
        ic = 1 - 0.13 * (1 - abs(u * v))
        kon.append(cev @ Vector((u * 0.60 * ic, v * 0.46 * ic, 0)))
    p.append(t.boru("yaskenar", kon, 0.035, al, 4, kapali=True))
    # Fare deliği: taş kemerli küçük kapı, içi mum ışığıyla ılık, eşikte bakan fare ve peyniri
    fx, fy, r = X(-330, DUVAR), DUVAR - 0.16, 0.36
    delik = [(-r, 0.0), (r, 0.0)] + [(r * math.cos(a), 0.30 + r * math.sin(a)) for a in [math.pi * i / 20 for i in range(21)]]
    p.append(t.cokgen("fdelik", delik, 0.02, (fx, fy, 0.0), t.isik_malzemesi("z_fare_evi", (0.115, 0.030, 0.022), 1.0), pah=0.0))
    h = t.silindir("fdelikisik", 1.0, 0.001, (fx, fy - 0.015, 0.34), toplam_isik("z_fare_isik", (1.0, 0.42, 0.10), 0.62, "KURE", 1.5), don=(D90, 0, 0), pah=0)
    h.scale = (0.36, 0.36, 1)
    p.append(yalniz_goruntu(h))
    ftas = boyali("z_tas_fare", (0.80, 0.55, 0.34), (0.58, 0.37, 0.24), (0.18, 0.07, 0.08), kenar=0.5, kenar_renk=(1.0, 0.80, 0.56), isima=0.05)
    kem = kemer("fk", fx, 0.30, r, r + 0.19, fy - 0.16, 0.36, ftas, 6, tohum=80, r=0.055, sis=0.025, egri=0.012)
    for o in kem:
        o.scale.x = 1.09
    p += kem + [tas(f"fsove{yan}", (0.20, 0.36, 0.31), (fx + yan * (r + 0.095), fy + 0.02, 0.15), ftas, tohum=90 + yan, r=0.055, egri=0.012, sis=0.025) for yan in (-1, 1)]
    fare = boyali("z_fare_post", (0.50, 0.43, 0.56), (0.41, 0.34, 0.48), (0.15, 0.08, 0.17), kenar=0, kabart=0, ton=0, isima=0.10)
    pembe = boyali("z_fare_pembe", (0.98, 0.45, 0.48), (0.90, 0.36, 0.42), (0.45, 0.12, 0.18), kenar=0, kabart=0, ton=0, isima=0.20)
    bx, by, bz = fx - 0.02, fy - 0.24, 0.215
    p.append(t.kure("farebas", 0.205, (bx, by, bz), fare, olcek=(1.08, 0.8, 0.95)))
    p.append(t.kure("faremuz", 0.085, (bx, by - 0.15, bz - 0.055), fare, olcek=(1.2, 0.9, 0.85)))
    parla = t.isik_malzemesi("z_fare", (1.0, 0.98, 0.92), 1.0)
    for yan in (-1, 1):
        p.append(t.kure(f"farekulak{yan}", 0.125, (bx + yan * 0.175, by + 0.04, bz + 0.195), fare, olcek=(1, 0.35, 1)))
        p.append(t.kure(f"farekulaki{yan}", 0.085, (bx + yan * 0.172, by - 0.005, bz + 0.192), pembe, olcek=(1, 0.3, 1)))
        p.append(t.kure(f"fgoz{yan}", 0.044, (bx + yan * 0.088, by - 0.150, bz + 0.040), KOYU(), olcek=(0.9, 0.6, 1.25)))
        p.append(t.kure(f"fparla{yan}", 0.015, (bx + yan * 0.088 - 0.012, by - 0.182, bz + 0.062), parla, dilim=12))
    p.append(t.kure("fareburun", 0.033, (bx, by - 0.235, bz - 0.030), pembe, dilim=20))
    peynir = boyali("z_peynir", (1.0, 0.72, 0.16), (1.0, 0.60, 0.08), (0.55, 0.20, 0.02), kenar=0.5, kabart=0, ton=0, isima=0.12)
    px = fx + 0.66
    p.append(t.cokgen("peynir", yumusat([(-0.17, 0.0), (0.17, 0.0), (0.17, 0.21), (-0.17, 0.05)], 1), 0.13, (px, fy - 0.36, 0.05), peynir, pah=0.025))
    for i, (u, v, q) in enumerate(((0.09, 0.115, 0.030), (0.005, 0.045, 0.022), (0.125, 0.035, 0.018))):
        p.append(t.kure(f"peynirg{i}", q, (px + u, fy - 0.452, 0.05 + v), boyali("z_peynirg", (0.72, 0.33, 0.03), (0.62, 0.26, 0.02), (0.4, 0.14, 0.0), kenar=0, kabart=0, ton=0), olcek=(1, 0.2, 1), dilim=16))
    # Kedi tırmığı izleri: koyu oyuk ve sağ yanında ışık alan ince dudak
    for i in range(3):
        x, zz = X(74 + i * 17, DUVAR), Z(456 - abs(i - 0.8) * 9, DUVAR)
        for ek, dx, kal, renk, one in (("", 0.0, 0.044, boyali("z_iz", (0.050, 0.044, 0.135), (0.042, 0.036, 0.115), (0.03, 0.02, 0.08), kenar=0, kabart=0, ton=0), 0.13),
                                       ("k", 0.034, 0.020, boyali("z_izk", (0.46, 0.50, 0.80), (0.40, 0.44, 0.72), (0.2, 0.2, 0.4), kenar=0, kabart=0, ton=0), 0.12)):
            iz = [(x + dx, DUVAR - one, zz), (x + dx - 0.05, DUVAR - one, zz - 0.30), (x + dx - 0.15, DUVAR - one, zz - 0.62)]
            p.append(t.boru(f"tirmik{i}{ek}", iz, kal, renk, 8, [0.25, 1.0, 0.12]))
    return p


def kapi_cikmasi():
    """Kapının durduğu öne çıkan duvar, kedi kulaklı taş kemer, zincir babaları."""
    p, kx = [], X(KAPI_X, CIKMA)
    x0 = X(128, CIKMA)
    r = X(KAPI_YARIM + 4, CIKMA)
    zo = Z(KAPI_OMUZ, CIKMA)
    p += orgu_duvar("cikma", x0, 9.8, 0, 13.2, CIKMA, TAS_CIKMA(), sira=1.05, en=(1.4, 2.1), tohum=23, derin=1.0, delikler=[(kx - r, kx + r, -1, zo + r)], r=0.19, sis=0.07, egri=0.05)
    # Çıkmanın sol yanağı duvara kadar iner.
    for i in range(13):
        p.append(tas(f"yanak{i}", (0.8, DUVAR - CIKMA - 0.9, 0.98), (x0 + 0.43, (DUVAR + CIKMA) / 2 + 0.5, 0.52 + i * 1.03), TAS_CIKMA(), tohum=210 + i, r=0.16))
    sic, al, dem = TAS_SICAK(), ALTIN(), DEMIR()
    kx, r, zo = X(KAPI_X, CERCEVE), U(KAPI_YARIM, CERCEVE), Z(KAPI_OMUZ, CERCEVE)
    dis = r + U(60, CERCEVE)
    p += kemer("kk", kx, zo, r, dis, CERCEVE, 0.85, sic, 9, tohum=130, r=0.13, sis=0.05, egri=0.028)
    for yan in (-1, 1):
        for i in range(4):
            h = zo / 4
            w = (dis - r) * (1.10 if i in (0,) else 1.0)
            p.append(tas(f"ks{yan}{i}", (w, 0.85, h - 0.05), (kx + yan * (r + w / 2), CERCEVE + 0.425, h * (i + 0.5)), sic, tohum=150 + i * 2 + yan, r=0.14, egri=0.03, sis=0.05))
        # Kemerin kedi kulakları
        a = math.radians(90 - yan * 40)
        ux, uz = kx + (dis - 0.10) * math.cos(a), zo + (dis - 0.10) * math.sin(a)
        kul = yumusat([(-0.62, -0.16), (0.62, -0.16), (0.34, 0.42), (0.07 + yan * 0.06, 0.95), (-0.07 + yan * 0.06, 0.95), (-0.34, 0.42)], 2)
        don = (0, math.radians(yan * 24), 0)
        p.append(t.cokgen(f"kulak{yan}", kul, 0.50, (ux, CERCEVE + 0.40, uz), sic, pah=0.09, don=don))
        ki = [(-0.33, -0.27), (0.33, -0.27), (0.19, 0.03), (0.045 + yan * 0.045, 0.37), (-0.045 + yan * 0.045, 0.37), (-0.19, 0.03)]
        c, s_ = math.cos(don[1]), math.sin(don[1])
        p.append(sisik(f"kulakic{yan}", yumusat(ki, 3), 0.13, (ux + 0.33 * s_, CERCEVE + 0.10, uz + 0.33 * c), al, don=don))
        # Zincir babaları
        for i, sy in enumerate(ZINCIR_Y):
            x, z = X(KAPI_X + yan * 157, CERCEVE), Z(sy + 6, CERCEVE)
            p.append(t.silindir(f"baba{yan}{i}", 0.215, 0.12, (x, CERCEVE - 0.09, z), dem, don=(D90, 0, 0), pah=0.04))
            p.append(t.kure(f"babagobek{yan}{i}", 0.125, (x, CERCEVE - 0.20, z), al, olcek=(1, 0.8, 1)))
            for j in range(4):
                b = math.pi / 4 + j * math.pi / 2
                p.append(t.kure(f"babacivi{yan}{i}{j}", 0.032, (x + 0.155 * math.cos(b), CERCEVE - 0.155, z + 0.155 * math.sin(b)), al, dilim=16))
    # Kilit taşı: altın çerçevede kırmızı taş
    kt = zo + (r + dis) / 2
    p.append(tas("kilittasi", (0.62, 1.05, dis - r + 0.20), (kx, CERCEVE + 0.38, kt + 0.04), sic, tohum=171, r=0.14, egri=0.02))
    p += kedi_yuzu("kedikabartma", 0.50, (kx, CERCEVE - 0.15, kt + 0.02), al, KOYU(), KIRMIZI(), 0.20)
    # Taşların eğri iç kenarını örten altın silme: kapı da, açılınca görünen merdiven de temiz bir kemerle biter.
    sr = r + 0.045
    sil = [(-sr, 0.10), (-sr, zo * 0.5)] + [(-sr * math.cos(math.pi * j / 24), zo + sr * math.sin(math.pi * j / 24)) for j in range(25)] + [(sr, zo * 0.5), (sr, 0.10)]
    p.append(t.boru("silme", [(kx + a_, CERCEVE - 0.02, b_) for a_, b_ in sil], 0.092, al, 6))
    for yan in (-1, 1):
        p.append(t.kutu(f"silmealt{yan}", (0.27, 0.30, 0.34), (kx + yan * sr, CERCEVE - 0.02, 0.22), al, pah=0.06, dilim=4))
    # Eşik
    p.append(tas("esik", (2 * r + 0.3, 0.75, 0.16), (kx, CERCEVE + 0.50, 0.03), sic, tohum=175, r=0.06, egri=0.02, orta=8))
    return p


def disari():
    """Kapının ardı: altın ışığa çıkan halılı saray merdiveni. Karşıdan görünsün diye derinlikle birlikte sağa kayar."""
    p, krem, al = [], TAS_KREM(), ALTIN()
    hali = boyali("z_hali", (0.72, 0.035, 0.055), (0.52, 0.015, 0.04), (0.20, 0.005, 0.02), puruz=0.8, kenar=0.35, kenar_renk=(1.0, 0.32, 0.22), kabart=0.15, ton=0.02, degrade=0.1)
    adet, y0, dy, dz = 7, 5.3, 0.80, 0.345
    for i in range(adet):
        y, z = y0 + i * dy, dz * (i + 1)
        x, k = X(KAPI_X, y), oran(y)
        p.append(t.kutu(f"bas{i}", (3.6 * k, dy + 0.12, dz), (x, y + dy / 2, z - dz / 2), krem, pah=0.06))
        p.append(t.kutu(f"hali{i}", (1.42 * k, dy + 0.12, dz), (x, y + dy / 2 - 0.045, z - dz / 2 + 0.045), hali, pah=0.07))
        for yan in (-1, 1):
            p.append(t.kutu(f"halik{i}{yan}", (0.10 * k, dy + 0.14, dz), (x + yan * 0.66 * k, y + dy / 2 - 0.052, z - dz / 2 + 0.052), al, pah=0.05))
        p.append(t.silindir(f"cubuk{i}", 0.030, 1.62 * k, (x, y - 0.075, z - dz + 0.09), al, don=(0, D90, 0), pah=0))
    # Koridor: giriş döşemesi, iki yan duvar, üstte ışıklı kemer.
    p.append(t.kutu("disyer", (3.0, 1.6, 0.2), (X(KAPI_X, 4.9), 4.9, -0.03), krem, pah=0.03))
    son = y0 + adet * dy
    ust = dz * adet
    for yan in (-1, 1):
        for i in range(5):
            y = 5.0 + i * 1.45
            x = X(KAPI_X + yan * 150, y + 0.7)
            for j in range(6):
                p.append(tas(f"dy{yan}{i}{j}", (0.55, 1.42, 1.0), (x, y + 0.7, 0.5 + j * 1.02), krem, tohum=300 + i * 9 + j + yan, r=0.12, don=(0, 0, -math.atan2(X(KAPI_X + yan * 150, 1) - X(KAPI_X + yan * 150, 0), 1))))
        # Merdiven başında altın topuzlu iki kısa baba, basamaklarda küçük mumlar
        x = X(KAPI_X + yan * 104, y0)
        p.append(t.silindir(f"trab{yan}", 0.10, 0.80, (x, y0 + 0.25, dz + 0.40), al, pah=0.02, ust=0.075))
        p.append(t.silindir(f"trabk{yan}", 0.155, 0.12, (x, y0 + 0.25, dz + 0.06), al, pah=0.03))
        p.append(t.kure(f"trabbas{yan}", 0.155, (x, y0 + 0.25, dz + 0.92), al))
        for i in (2, 4):
            y = y0 + i * dy + 0.42
            x = X(KAPI_X + yan * 104, y)
            p.append(t.silindir(f"mum{yan}{i}", 0.075, 0.30, (x, y, dz * (i + 1) + 0.15), boyali("z_mum", (1.0, 0.90, 0.70), (0.95, 0.78, 0.52), (0.6, 0.3, 0.1), kenar=0, kabart=0, ton=0), pah=0.02))
            p.append(t.kure(f"mumalev{yan}{i}", 0.060, (x, y, dz * (i + 1) + 0.40), bpy.data.materials.get("z_alev") or t.isik_malzemesi("z_alev", (1.0, 0.96, 0.72), 1.6), olcek=(0.8, 0.8, 1.7)))
    p.append(t.kutu("sahanlik", (7, 4, 0.4), (X(KAPI_X, son + 2), son + 2, ust - 0.2), krem, pah=0.04))
    isik = bpy.data.materials.new("z_kapi_isigi")
    _, n, l = t._dugum(isik)
    cikis, e, koor, ay, ram = (n.new("ShaderNode" + a) for a in ("OutputMaterial", "Emission", "TexCoord", "SeparateXYZ", "ValToRGB"))
    l.new(koor.outputs["Generated"], ay.inputs[0])
    l.new(ay.outputs["Z"], ram.inputs[0])
    ram.color_ramp.elements[0].color, ram.color_ramp.elements[1].color = (1.0, 0.52, 0.13, 1), (1.0, 0.84, 0.44, 1)
    l.new(ram.outputs[0], e.inputs[0])
    e.inputs[1].default_value = 1.05
    l.new(e.outputs[0], cikis.inputs[0])
    # Sahanlığın arkası: krem duvarda kedi kulaklı altın kemer, içinden taşan ışık.
    y = son + 1.5
    x, zk, k = X(KAPI_X, y), Z(522, y), oran(y)
    p.append(t.kutu("dduvar", (9, 0.2, 9), (x, y + 0.2, ust + 4), krem, pah=0))
    ri = 0.52 * k
    kem_ = [(-ri, ust - zk)] + [(-ri * math.cos(math.pi * i / 20), ri * math.sin(math.pi * i / 20)) for i in range(21)] + [(ri, ust - zk)]
    p.append(t.cokgen("ardisik", kem_ + [(ri, ust - zk - 0.1), (-ri, ust - zk - 0.1)], 0.02, (x, y + 0.05, zk), isik, pah=0))
    p.append(t.boru("dkemer", [(x + a * 1.12, y - 0.02, zk + (b * 1.12 if b > 0 else b)) for a, b in kem_], 0.095 * k, al))
    for yan in (-1, 1):
        p.append(t.cokgen(f"dkulak{yan}", yumusat([(-0.20 * k, 0), (0.20 * k, 0), (yan * 0.05 * k, 0.32 * k)], 2), 0.12, (x + yan * ri * 0.80, y, zk + ri * 0.92), al, pah=0.03, don=(0, yan * 0.45, 0)))
    # Kemerin iki yanında altın kuşakla toplanmış mor saray perdeleri
    y = son + 1.1
    for yan in (-1, 1):
        ks, ic_, dis_, zu = X(KAPI_X, y), 0.86 * oran(y) / 1.4, 2.1, Z(640, y)
        nu, nv, nok, yuz = 48, 24, [], []
        for j in range(nv + 1):
            v = j / nv
            bel = math.exp(-((v - 0.66) / 0.13) ** 2)
            i0 = ic_ - 0.34 * (1 - v) ** 2 + 0.34 * bel
            for i in range(nu + 1):
                u = i / nu
                nok.append((ks + yan * (i0 + (dis_ - i0) * u), y - 0.10 * math.sin(u * 24 + 0.6) * (1 - 0.45 * bel), zu + (ust - zu) * v))
        for j in range(nv):
            yuz += [(j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i) for i in range(nu)]
        p.append(orgu_nesne(f"dperde{yan}", nok, yuz, KUMAS_MOR()))
        p.append(t.boru(f"dperdek{yan}", [Vector(nok[j * (nu + 1)]) + Vector((0, -0.05, 0)) for j in range(0, nv + 1, 2)], 0.045, al, 6))
        zb = zu + (ust - zu) * 0.66
        p.append(t.boru(f"dkusak{yan}", [(ks + yan * (ic_ + 0.27), y - 0.14, zb - 0.02), (ks + yan * (ic_ + 0.55), y - 0.20, zb + 0.02), (ks + yan * (dis_ - 0.1), y - 0.16, zb + 0.16)], 0.075, al))
    g = [hale("dhale", KAPI_X, 520, 5.0, 190, (1.0, 0.58, 0.20), 0.24, 1.8)]
    t.alan_isik("disk", (X(KAPI_X, 9), 9.6, 7.0), (X(KAPI_X, 6), 6, 0.3), (1.0, 0.76, 0.42), 330, 2.5)
    t.nokta_isik("disk2", (X(KAPI_X, 5.6), 5.6, 4.6), (1.0, 0.72, 0.38), 75, 0.5)
    return p, g


def kapi():
    p, y = [], KAPI
    kx, r, zo = X(KAPI_X, y), U(KAPI_YARIM - 1, y), Z(KAPI_OMUZ, y)
    ah, dem, al = AHSAP("y"), DEMIR(), ALTIN()
    adet, pah = 5, 0.045
    ust = lambda x: zo + math.sqrt(max(0.0, r * r - x * x))
    for i in range(adet):
        a, b = -r + 2 * r * i / adet + 0.012 + pah, -r + 2 * r * (i + 1) / adet - 0.012 - pah
        nok = [(a, 0.12 + pah), (b, 0.12 + pah)] + [(b + (a - b) * j / 10, ust((b + (a - b) * j / 10) * 1.0) - pah * 1.3) for j in range(11)]
        # Dalgalı kenarlı kalın tahta
        p.append(t.cokgen(f"tahta{i}", nok, 0.24, (kx, y + 0.17 + 0.012 * ((i * 7) % 3), 0), ah, pah=pah))
    # Çerçeve kuşağı
    cev = [(-r + 0.075, 0.19)] + [(-(r - 0.075) * math.cos(math.pi * j / 20), zo + (r - 0.075) * math.sin(math.pi * j / 20)) for j in range(21)] + [(r - 0.075, 0.19)]
    p.append(t.boru("kcerceve", [(kx + a, y - 0.03, b) for a, b in cev], 0.085, boyali("z_demir_acik", (0.27, 0.265, 0.42), (0.17, 0.165, 0.30), (0.075, 0.062, 0.145), puruz=0.45, metal=0.15, parlak=0.55, kenar=0.7, kenar_renk=(0.52, 0.54, 0.80), kabart=0.1, ton=0.05, ao_boy=0.3), 6))
    for j in range(13):
        b = math.pi * j / 12
        p.append(t.kure(f"kcivi{j}", 0.040, (kx - (r - 0.075) * math.cos(b), y - 0.115, zo + (r - 0.075) * math.sin(b)), al, dilim=16))
    # Demir kuşaklar: menteşeden sola uzanır, ucu pati gibi yuvarlanır.
    for i, sy in enumerate((420, 300, 180)):
        z = Z(sy, y)
        w = 2 * r - 0.30
        nok = [(r - 0.02, 0.165), (r - 0.02, -0.165), (-r + 0.62, -0.135), (-r + 0.52, -0.20), (-r + 0.30, -0.17), (-r + 0.17, 0.0), (-r + 0.30, 0.17), (-r + 0.52, 0.20), (-r + 0.62, 0.135)]
        p.append(t.cokgen(f"kusak{i}", yumusat(nok, 2), 0.09, (kx, y - 0.03, z), dem, pah=0.035))
        for j in range(5):
            p.append(t.kure(f"percin{i}{j}", 0.068, (kx - r + 0.40 + j * (w - 0.25) / 4, y - 0.115, z), al, olcek=(1, 0.75, 1), dilim=24))
        p.append(t.silindir(f"mentese{i}", 0.105, 0.52, (kx + r - 0.02, y - 0.14, z), dem, pah=0.03))
        for u in (-1, 1):
            p.append(t.kure(f"mentesetop{i}{u}", 0.085, (kx + r - 0.02, y - 0.14, z + u * 0.28), al, dilim=24))
    p += pati("kpati", U(80, y), (kx, y - 0.06, Z(546, y)), al, 0.10)
    # Halka tokmak
    hx, hz = kx - r + 0.36, Z(300, y)
    p.append(t.kure("tokmaktop", 0.10, (hx, y - 0.17, hz), al))
    p.append(t.halka("tokmak", 0.185, 0.038, (hx, y - 0.23, hz - 0.20), al, don=(D90 - 0.18, 0, 0)))
    return p


def zincirler():
    cikti = []
    for i, sy in enumerate(ZINCIR_Y):
        yarim, sark = 157, 13
        nok = []
        for j in range(13):
            u = -1 + j / 6
            nok.append((X(KAPI_X + u * yarim, ZINCIR), ZINCIR, Z(sy + 6 - sark * (1 - u * u), ZINCIR)))
        cikti.append(bakla_zinciri(f"zin{i}_", nok, 0.60, 0.096, BRONZ(), en=0.455, yatik=math.radians(8)))
    return cikti


def kilit_yap(ad, acik=False):
    """Tahtadaki kırmızı kalpli altın kilit. Asılma noktası (kemerin içi) birinci zincirin ortasıdır."""
    y, s = KILIT, 0.96
    x, z = X(KAPI_X, y), Z(ZINCIR_Y[0] - 46, y)
    al, kir, p = ALTIN(), KIRMIZI(), []
    kalkan = yumusat([(-0.43, 0.34), (0.43, 0.34), (0.43, -0.10), (0.34, -0.31), (0.0, -0.53), (-0.34, -0.31), (-0.43, -0.10)], 2)
    p.append(t.cokgen(ad + "govde", olcekle(kalkan, s), 0.26 * s, (x, y, z), al, pah=0.05 * s))
    on = y - 0.13 * s
    p.append(t.boru(ad + "cerceve", [(x + a * 0.93 * s, on - 0.045 * s, z + b * 0.93 * s) for a, b in kalkan[::2]], 0.050 * s, al, 4, kapali=True))
    ic = t.cokgen(ad + "mine", olcekle(kalkan, 0.80 * s), 0.05 * s, (x, on - 0.055 * s, z), kir, pah=0.045 * s, dilim=6)
    p.append(ic)
    # Üst kuşak ve iki perçinli kulak
    p.append(t.kutu(ad + "kusak", (0.98 * s, 0.36 * s, 0.17 * s), (x, y - 0.03 * s, z + 0.355 * s), al, pah=0.05 * s, dilim=4))
    for yan in (-1, 1):
        p.append(t.kutu(ad + f"kulak{yan}", (0.25 * s, 0.38 * s, 0.29 * s), (x + yan * 0.39 * s, y - 0.035 * s, z + 0.30 * s), al, pah=0.06 * s, dilim=4))
        p.append(t.kure(ad + f"percin{yan}", 0.062 * s, (x + yan * 0.39 * s, y - 0.235 * s, z + 0.29 * s), al, olcek=(1, 0.7, 1)))
        # Kıvrım süsleri: tek sarımlı salyangoz ve aşağı uzanan sapı
        sar = []
        for i in range(13):
            a = i / 12 * math.pi * 1.75
            q = 0.030 + 0.050 * i / 12
            sar.append((x + yan * (0.245 + q * math.cos(a)) * s, on - 0.125 * s, z + (0.055 + q * math.sin(a)) * s))
        sar += [(x + yan * 0.305 * s, on - 0.125 * s, z - 0.07 * s), (x + yan * 0.225 * s, on - 0.12 * s, z - 0.17 * s), (x + yan * 0.145 * s, on - 0.115 * s, z - 0.25 * s)]
        p.append(t.boru(ad + f"kivrim{yan}", sar, 0.034 * s, al, 4))
    # Anahtar deliği
    delik = [(0.10 * math.sin(a), 0.055 + 0.10 * math.cos(a)) for a in [math.radians(-140 + 280 * i / 16) for i in range(17)]] + [(0.105, -0.20), (-0.105, -0.20)]
    p.append(t.cokgen(ad + "dcerceve", olcekle(delik, 1.12 * s, dz=0.055 * s), 0.05 * s, (x, on - 0.125 * s, z), al, pah=0.03 * s))
    p.append(t.cokgen(ad + "delik", olcekle(delik, 0.72 * s, dz=0.050 * s), 0.02 * s, (x, on - 0.185 * s, z), KOYU(), pah=0.012 * s))
    # Uçtaki yakut
    p.append(t.cokgen(ad + "yakutc", [(0, 0.115 * s), (0.10 * s, 0), (0, -0.115 * s), (-0.10 * s, 0)], 0.05 * s, (x, on - 0.10 * s, z - 0.405 * s), al, pah=0.025 * s))
    ya = t.silindir(ad + "yakut", 0.088 * s, 0.06 * s, (x, on - 0.17 * s, z - 0.405 * s), kir, don=(D90, 0, 0), pah=0, kenar=4, ust=0.045 * s)
    for q in ya.data.polygons:
        q.use_smooth = False
    p.append(ya)
    # Kemer: açıkken sol ayağı yuvada kalır, yukarı çıkıp yana döner.
    kb, kr = 0.27 * s, 0.088 * s
    nok = [(-kb, 0.0), (-kb, 0.11 * s)] + [(-kb * math.cos(math.pi * i / 8), (0.155 + 0.25 * math.sin(math.pi * i / 8)) * s) for i in range(9)] + [(kb, 0.11 * s), (kb, 0.0)]
    if acik:
        a = math.radians(24)
        d = []
        for u, v in nok:
            u, v = u + kb, v - 0.05 * s
            d.append((-kb + u * math.cos(a) - v * math.sin(a) * 0.55, v * math.cos(a) + u * math.sin(a) + 0.15 * s))
        nok = [(-kb, 0.0)] + d[1:]
    p.append(t.boru(ad + "kemer", [(x + u, y + 0.02 * s, z + 0.33 * s + v) for u, v in nok], kr, al, 8))
    for yan in ((-1,) if acik else (-1, 1)):
        p.append(t.halka(ad + f"yuva{yan}", 0.10 * s, 0.032 * s, (x + yan * kb, y + 0.02 * s, z + 0.445 * s), al))
    if acik:
        p.append(t.silindir(ad + "bosyuva", 0.085 * s, 0.03 * s, (x + kb, y + 0.02 * s, z + 0.445 * s), KOYU(), pah=0))
        p.append(t.halka(ad + "yuvab", 0.10 * s, 0.032 * s, (x + kb, y + 0.02 * s, z + 0.445 * s), al))
    return p


def boru_yap():
    """Kırık bakır boru: altın bilezikler, kırmızı vana, yamuk ağız. Sol ucu ön plandaki sütunun arkasında kalır."""
    y, p = BORU, []
    bak, al = BAKIR(), ALTIN()
    P = lambda sx, sy, one=0.0: (X(sx, y - one), y - one, Z(sy, y - one))
    kal = U(38, y)
    yol = [P(-720, 668), P(-600, 668), P(-505, 666), P(-455, 652, 0.1), P(-433, 618, 0.36), P(-430, 594, 0.76)]
    p.append(t.boru("bgovde", yol, kal, bak, 14))
    for ad_, sx, g in (("a", -600, 1.0), ("b", -510, 1.0)):
        p.append(t.silindir("bilezik" + ad_, kal * 1.24, U(20, y), P(sx, 667), al, don=(0, D90, 0), pah=0.05))
        for i in range(8):
            a = 2 * math.pi * i / 8 + 0.2
            q = P(sx, 667)
            p.append(t.kure(f"bilcivi{ad_}{i}", 0.055, (q[0], q[1] + kal * 1.22 * math.cos(a), q[2] + kal * 1.22 * math.sin(a)), al, dilim=16))
    # Ağız: öne doğru hafif dönük, içi görünür, kenarı yamulmuş.
    ex, ey, ez = P(-430, 590, 0.80)
    don = (math.radians(-46), math.radians(-3), 0)
    from mathutils import Euler
    cev = Euler(don).to_matrix()
    def yer(q): return Vector((ex, ey, ez)) + cev @ Vector(q)
    p.append(t.halka("agizust", kal * 1.12, 0.105, yer((0, 0, -0.02)), al, don=don, olcek=(1, 1, 1.25)))
    # Yırtık bakır dudak: dişli dişli, dışa açılan kısa parça.
    n = 72
    rnd = random.Random(12)
    disler = [rnd.uniform(0.04, 0.20) if i % 2 else rnd.uniform(-0.04, 0.05) for i in range(14)]
    nok, yuz = [], []
    prof = [(1.02, 0.02), (1.06, -0.10), (1.13, -0.20), (1.23, -0.30)]
    for j, (r_, z_) in enumerate(prof):
        for i in range(n):
            a = 2 * math.pi * i / n
            q = i / n * 14
            f = q - int(q)
            uc = disler[int(q)] * (1 - f) + disler[(int(q) + 1) % 14] * f
            nok.append(yer((kal * r_ * math.cos(a), kal * r_ * math.sin(a), z_ + uc * j / 3)))
    for j in range(len(prof) - 1):
        for i in range(n):
            yuz.append((j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n))
    ag = orgu_nesne("agiz", nok, yuz, bak)
    s = ag.modifiers.new("kal", "SOLIDIFY")
    s.thickness, s.offset = 0.075, 0
    b = ag.modifiers.new("pah", "BEVEL")
    b.width, b.segments = 0.03, 3
    p.append(ag)
    p.append(t.silindir("agizic", kal * 1.03, 0.03, yer((0, 0, -0.06)), boyali("z_agizic", (0.045, 0.05, 0.12), (0.03, 0.03, 0.09), (0.02, 0.015, 0.05), kenar=0, kabart=0, ton=0), don=don, pah=0))
    # Vana: kırmızı çark
    v = Vector(P(-477, 684, 0.62))
    vr = U(31, y)
    p.append(t.silindir("vanamil", 0.075, 0.7, (v.x, v.y + 0.33, v.z - 0.02), al, don=(D90 + 0.12, 0, 0), pah=0.02))
    p.append(t.halka("vana", vr, 0.062, v, KIRMIZI(), don=(D90 - 0.10, 0, 0)))
    for i in range(5):
        a = 2 * math.pi * i / 5 + 0.3
        u = v + Vector((vr * math.cos(a), 0, vr * math.sin(a)))
        p.append(t.boru(f"vanakol{i}", [v, (v + u) / 2 + Vector((0, 0.02, 0)), u], 0.042, KIRMIZI()))
        p.append(t.kure(f"vanatop{i}", 0.072, u, KIRMIZI(), dilim=20))
    p.append(t.kure("vanagobek", 0.115, v + Vector((0, -0.05, 0)), al, olcek=(1, 0.8, 1)))
    return p


def fici(ad, sx, taban, y, yaricap, boy):
    """Altın kuşaklı fıçı; tahtaları tek tek."""
    p, k = [], oran(y) / 100
    R, H, x, z0 = yaricap * k, boy * k, X(sx, y), Z(taban, y)
    prof = lambda v: R * (1 - 0.17 * (2 * v - 1) ** 2)
    adet, nu, nv = 14, 8, 14
    for i in range(adet):
        a0 = 2 * math.pi * i / adet
        nok, yuz = [], []
        for ic in (0, 1):
            for j in range(nv + 1):
                for q in range(nu + 1):
                    u = -1 + 2 * q / nu
                    a = a0 + u * math.pi / adet * 0.985
                    r = prof(j / nv) * (0.88 if ic else 1.0) - (0 if ic else 0.045 * abs(u) ** 5)
                    nok.append((x + r * math.cos(a), y + r * math.sin(a), z0 + H * j / nv))
        s = (nu + 1) * (nv + 1)
        for j in range(nv):
            for q in range(nu):
                a = j * (nu + 1) + q
                kare = (a, a + 1, a + nu + 2, a + nu + 1)
                yuz += [kare, tuple(s + w for w in kare[::-1])]
        ust = [nv * (nu + 1) + q for q in range(nu + 1)]
        yuz += [(a, b, s + b, s + a) for a, b in zip(ust, ust[1:])]
        o = orgu_nesne(f"{ad}{i}", [Vector(q) - Vector((x, y, z0)) for q in nok], yuz, AHSAP("z"), (x, y, z0))
        p.append(o)
    for v, g in ((0.10, 0.075), (0.30, 0.06), (0.70, 0.06), (0.90, 0.075)):
        r = prof(v)
        h = t.halka(f"{ad}k{v}", r + 0.005, 0.055, (x, y, z0 + H * v), ALTIN())
        h.scale = (1, 1, g / 0.032)
        p.append(h)
    kr = prof(1.0) * 0.90
    for i in range(5):
        a, b = -kr + 2 * kr * i / 5 + 0.03, -kr + 2 * kr * (i + 1) / 5 - 0.03
        nok = [(a + (b - a) * j / 6, math.sqrt(max(0, kr * kr - (a + (b - a) * j / 6) ** 2))) for j in range(7)]
        nok = nok + [(u, -v) for u, v in nok[::-1]]
        o = t.cokgen(f"{ad}kapak{i}", nok, 0.08, (x, y, z0 + H * 0.955), AHSAP("y"), pah=0.025, don=(-D90, 0, 0))
        p.append(o)
    p += pati(ad + "pati", 0.55 * R, (x - 0.22 * R, y - R * 0.985, z0 + H * 0.5), ALTIN(), 0.05)
    return p


def kova(sx, taban, y, yaricap, boy):
    """Kuyruğu dışarıda kalmış mavi balıklı tahta kova."""
    p, k = [], oran(y) / 100
    R, H, x, z0 = yaricap * k, boy * k, X(sx, y), Z(taban, y)
    adet, nu, nv = 11, 7, 8
    prof = lambda v: R * (0.80 + 0.20 * v)
    for i in range(adet):
        a0 = 2 * math.pi * i / adet + 0.2
        nok, yuz = [], []
        for ic in (0, 1):
            for j in range(nv + 1):
                for q in range(nu + 1):
                    u = -1 + 2 * q / nu
                    a = a0 + u * math.pi / adet * 0.98
                    r = prof(j / nv) - (0.09 if ic else 0.035 * abs(u) ** 5)
                    nok.append((r * math.cos(a), r * math.sin(a), H * j / nv + 0.012 * ((i * 5) % 4) * (j == nv)))
        s = (nu + 1) * (nv + 1)
        for j in range(nv):
            for q in range(nu):
                a = j * (nu + 1) + q
                kare = (a, a + 1, a + nu + 2, a + nu + 1)
                yuz += [kare, tuple(s + w for w in kare[::-1])]
        ust = [nv * (nu + 1) + q for q in range(nu + 1)]
        yuz += [(a, b, s + b, s + a) for a, b in zip(ust, ust[1:])]
        p.append(orgu_nesne(f"kova{i}", nok, yuz, AHSAP("z"), (x, y, z0)))
    for v in (0.20, 0.76):
        h = t.halka(f"kovak{v}", prof(v) + 0.004, 0.030, (x, y, z0 + H * v), ALTIN())
        h.scale = (1, 1, 2.0)
        p.append(h)
    su = boyali("z_kova_su", (0.10, 0.42, 0.72), (0.05, 0.25, 0.55), (0.01, 0.06, 0.2), puruz=0.12, kenar=0, kabart=0.05, ton=0, kaplama=0.8, parlak=0.6)
    p.append(t.silindir("kovasu", prof(0.8) - 0.07, 0.02, (x, y, z0 + H * 0.82), su, pah=0))
    # Kulp: yana yatmış
    for yan in (-1, 1):
        p.append(t.kure(f"kovakulak{yan}", 0.055, (x + yan * (R + 0.01), y, z0 + H * 0.90), ALTIN()))
    p.append(t.boru("kovakulp", [(x - R, y, z0 + H * 0.90), (x - R * 0.75, y - R * 0.75, z0 + H * 0.68), (x, y - R * 1.10, z0 + H * 0.54), (x + R * 0.75, y - R * 0.75, z0 + H * 0.68), (x + R, y, z0 + H * 0.90)], 0.027, DEMIR()))
    mavi = boyali("z_balik", (0.12, 0.50, 0.90), (0.05, 0.30, 0.70), (0.01, 0.07, 0.28), puruz=0.3, kenar=0.5, kenar_renk=(0.55, 0.85, 1.0), kabart=0.05, ton=0.0, kaplama=0.6, parlak=0.5)
    bx, bz = x + 0.03, z0 + H * 0.80
    p.append(t.boru("balikg", [(bx - 0.03, y, bz - 0.1), (bx, y, bz + 0.13), (bx + 0.07, y, bz + 0.30)], 0.13, mavi, 8, [1.25, 0.9, 0.42]))
    kuy = yumusat([(-0.055, -0.04), (-0.10, 0.07), (-0.27, 0.19), (-0.36, 0.40), (-0.20, 0.36), (-0.05, 0.27), (0.0, 0.22), (0.05, 0.27), (0.20, 0.36), (0.36, 0.40), (0.27, 0.19), (0.10, 0.07), (0.055, -0.04)], 1)
    p.append(t.cokgen("balikk", kuy, 0.05, (bx + 0.075, y, bz + 0.29), mavi, pah=0.030, don=(0, 0.22, 0)))
    from mathutils import Matrix
    cev = Matrix.Translation((bx + 0.075, y - 0.065, bz + 0.29)) @ Matrix.Rotation(0.22, 4, "Y")
    uc = boyali("z_balik_uc", (1.0, 0.72, 0.16), (0.95, 0.55, 0.08), (0.45, 0.16, 0.02), puruz=0.35, kenar=0, kabart=0, ton=0)
    for yan in (-1, 1):
        p.append(t.boru(f"balikuc{yan}", [cev @ Vector(q) for q in ((yan * 0.335, 0, 0.385), (yan * 0.20, 0, 0.335), (yan * 0.06, 0, 0.255), (0, 0, 0.215))], 0.026, uc, 6, [0.5, 1, 1, 0.8]))
        for a, b in ((0.05, 0.13), (0.10, 0.22)):
            p.append(t.boru(f"balikc{yan}{a}", [cev @ Vector((yan * a * 0.5, 0, 0.08)), cev @ Vector((yan * b, 0, 0.20 + b * 0.28))], 0.010, boyali("z_balik_cizgi", (0.03, 0.20, 0.55), (0.02, 0.16, 0.5), (0.01, 0.05, 0.2), kenar=0, kabart=0, ton=0)))
    return p


def mama_kabi(sx, taban, y):
    """Köşede altın mama kabı, içinde tek kılçık: zindan ikramı."""
    p, x, z, k = [], X(sx, y), Z(taban, y), oran(y)
    prof = [(0.40, 0.0), (0.46, 0.03), (0.40, 0.20), (0.36, 0.30), (0.40, 0.35), (0.33, 0.33), (0.30, 0.22), (0.0, 0.20)]
    n = 48
    nok = [((r * k) * math.cos(2 * math.pi * i / n), (r * k) * math.sin(2 * math.pi * i / n), h * k) for r, h in prof for i in range(n)]
    yuz = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(prof) - 1) for i in range(n)]
    o = orgu_nesne("mama", nok, yuz, ALTIN(), (x, y, z))
    s = o.modifiers.new("bol", "SUBSURF")
    s.levels = s.render_levels = 1
    p.append(o)
    p += pati("mamapati", 0.17, (x, y - 0.425 * k, z + 0.15 * k), KIRMIZI(), 0.03)
    kem = boyali("z_kemik", (1.0, 0.86, 0.62), (0.92, 0.72, 0.48), (0.55, 0.34, 0.24), puruz=0.6, kenar=0.3, kabart=0.05, ton=0, degrade=0.1, isima=0.18)
    a, b = Vector((x - 0.10, y - 0.05, z + 0.27)), Vector((x + 0.30, y - 0.05, z + 0.74))
    p.append(t.boru("kilcik", [a, (a + b) / 2 + Vector((-0.03, 0, 0.03)), b], 0.028, kem))
    yon = (b - a).normalized()
    dik = Vector((-yon.z, 0, yon.x))
    for i, g in enumerate((0.13, 0.17, 0.15, 0.10)):
        q = a + (b - a) * (0.30 + 0.17 * i)
        p.append(t.boru(f"kilc{i}", [q - dik * g - yon * 0.05, q, q + dik * g - yon * 0.05], 0.022, kem, 6, [0.7, 1.1, 0.7]))
    p.append(t.cokgen("kilckuy", yumusat([(-0.03, -0.03), (-0.17, 0.14), (0.0, 0.09), (0.17, 0.14), (0.03, -0.03)], 2), 0.03, tuple(b), kem, pah=0.02, don=(0, 0.70, 0)))
    return p


def on_plan():
    p, y = [], ON
    m, al = TAS_ON(), ALTIN()
    for yan in (-1, 1):
        ic, dis_ = X(566, y), X(800, y)
        kap = Z(905, y)
        z, i, r = 0.0, 0, random.Random(5 + yan)
        while z < kap - 0.2:
            h = min(r.uniform(1.0, 1.35), kap - z)
            if kap - z - h < 0.6:
                h = kap - z
            tasma = 0.26 if i == 0 else (0.13 if i == 1 else r.uniform(-0.04, 0.06))
            a = ic - tasma
            p.append(tas(f"sutun{yan}{i}", (dis_ - a, 2.0, h - 0.05), (yan * (a + dis_) / 2, y + 1.0, z + h / 2), m, tohum=400 + i * 3 + yan, r=0.17, sis=0.05, egri=0.06, orta=6))
            z += h
            i += 1
        # Sütun başlığı: altın silme ve pati kabartması
        p.append(tas(f"baslik{yan}a", (dis_ - ic + 0.24, 2.1, 0.30), (yan * (ic - 0.24 + dis_) / 2, y + 0.95, kap + 0.14), al, tohum=430, r=0.13, egri=0.008, sis=0.02))
        p.append(tas(f"baslik{yan}b", (dis_ - ic + 0.10, 2.0, 1.02), (yan * (ic - 0.10 + dis_) / 2, y + 1.0, kap + 0.80), m, tohum=431 + yan, r=0.20, egri=0.03, sis=0.05))
        p.append(tas(f"baslik{yan}c", (dis_ - ic + 0.42, 2.2, 0.36), (yan * (ic - 0.42 + dis_) / 2, y + 0.9, kap + 1.48), al, tohum=432, r=0.15, egri=0.008, sis=0.02))
        p += pati(f"bpati{yan}", 0.78, (yan * X(640, y), y - 0.08, kap + 0.78), al, 0.10)
        p.append(tas(f"baslik{yan}d", (dis_ - ic + 0.12, 2.0, 1.7), (yan * (ic - 0.12 + dis_) / 2, y + 1.0, kap + 2.5), m, tohum=436 + yan, r=0.22, egri=0.04, sis=0.08))
        # Yosunlu taş parçaları
    p += fici("fici", -556, 22, -2.6, 82, 205)
    p += kova(-503, 8, -4.0, 41, 88)
    # Sol sütunda kedi armalı kalkan, sağ sütunda flama: tablette yanlar boş kalmaz.
    kx, kz, r = X(-637, y), Z(520, y), 0.74
    p.append(sisik("kalkan", t.elips(r, r, n=48), 0.17, (kx, y - 0.10, kz), KUMAS_MOR(), etek=0.2))
    p.append(t.halka("kalkank", r, 0.10, (kx, y - 0.10, kz), al, don=(D90, 0, 0)))
    for i in range(8):
        a = math.pi * (i + 0.5) / 4
        p.append(t.kure(f"kalkanc{i}", 0.05, (kx + r * math.cos(a), y - 0.20, kz + r * math.sin(a)), BRONZ(), dilim=16))
    p += kedi_yuzu("kalkankedi", 0.84, (kx, y - 0.22, kz), al, KOYU(), KIRMIZI(), 0.20)
    p += flama(637, 630, 392, 104, y - 0.22)
    p += mama_kabi(490, 14, -3.6)
    return p


def tavan_kemeri():
    """Sütundan sütuna basık kemer; üstü taş örgüyle dolu, böylece uzun telefonda tavan boş kalmaz."""
    p, y = [], KEMER
    mz, rx, rz, kal = Z(800, y), U(590, y), Z(1010, y) - Z(800, y), U(94, y)
    p += kemer("tk", 0, mz, rx, rx + kal, y, 1.7, TAS_ON(), 19, tohum=500, rz=rz, r=0.17, sis=0.06, egri=0.04)
    z, i, ust = mz, 0, Z(1240, y)
    while z < ust:
        h = 0.86
        q = min(1.0, max(0.0, (z + h * 0.45 - mz) / (rz + kal * 0.62)))
        yarim = (rx + kal * 0.62) * math.sqrt(1 - q * q)
        delik = [(-yarim, yarim, z - 1, z + h + 1)] if yarim > 0.6 else []
        p += orgu_duvar(f"tu{i}_", -9.6, 9.6, z, z + h, y + 0.28, TAS_UST(), sira=h, en=(1.4, 2.2), derin=1.2, tohum=520 + i, delikler=delik, r=0.18, sis=0.06, egri=0.04)
        z += h
        i += 1
    return p


def anahtar():
    """Kedi kafalı altın anahtar; gövde ekseni katmanın ortasından geçer."""
    p, al = [], ALTIN()
    x, y, z = 0.0, 0.0, 6.0
    s = 0.76
    zk = z + 0.23 * s
    p += kedi_yuzu("ankafa", 0.52 * s, (x, y - 0.03 * s, zk), al, KOYU(), KIRMIZI(), 0.24)
    p.append(sisik("anarka", olcekle(kedi_kafa(1.15), 0.52 * s), 0.05 * s, (x, y + 0.02 * s, zk), al, don=(0, 0, math.pi)))
    p.append(t.boru("ankenar", [(x + a * 0.525 * s, y - 0.01 * s, zk + b * 0.525 * s) for a, b in kedi_kafa(1.15)[::3]], 0.038 * s, al, 4, kapali=True))
    for yan in (-1, 1):
        p.append(sisik(f"ankulak{yan}", yumusat([(-0.060 * s, -0.03 * s), (0.060 * s, -0.03 * s), (yan * 0.02 * s, 0.085 * s)], 2), 0.03 * s, (x + yan * 0.178 * s, y - 0.085 * s, zk + 0.195 * s), KIRMIZI()))
    p.append(t.silindir("angovde", 0.062 * s, 0.56 * s, (x, y, z - 0.23 * s), al, pah=0.015))
    for zz, r in ((-0.005, 0.088), (-0.05, 0.072), (-0.50, 0.075)):
        p.append(t.halka(f"anhalka{zz}", r * s * 0.72, 0.030 * s, (x, y, z + zz * s), al))
    for i, (zz, b) in enumerate(((-0.315, 0.150), (-0.445, 0.185))):
        p.append(t.kutu(f"andis{i}", (b * s, 0.115 * s, 0.092 * s), (x + (0.03 + b / 2) * s, y - 0.01 * s, z + zz * s), al, pah=0.038 * s, dilim=5))
    return p


def simit():
    """Ördek kafalı can simidi: halka kralın beline göre (x -90, y 232) durur."""
    mx, mz = -0.90, 2.42
    R, r = 1.64, 0.41
    egim = math.radians(5)
    sari = boyali("z_simit", (1.0, 0.72, 0.06), (1.0, 0.61, 0.03), (0.86, 0.30, 0.0), puruz=0.22, kenar=0.15, kenar_renk=(1.0, 0.9, 0.5), kabart=0.0, ton=0.0, degrade=0.12, kaplama=0.9, parlak=0.5, ao=0.5, ao_boy=0.4, alt_yuzey=0.12, isima=0.27)
    beyaz = boyali("z_simit_beyaz", (0.95, 0.93, 0.90), (0.88, 0.84, 0.82), (0.50, 0.33, 0.42), puruz=0.22, kenar=0, kabart=0, ton=0, degrade=0.08, kaplama=0.9, parlak=0.5, ao=0.6, ao_boy=0.4, isima=0.30)
    mor = boyali("z_simit_mor", (0.36, 0.07, 0.72), (0.27, 0.035, 0.58), (0.10, 0.0, 0.25), puruz=0.22, kenar=0, kabart=0, ton=0, degrade=0.08, kaplama=0.9, parlak=0.5, ao=0.6, ao_boy=0.4)
    tur = boyali("z_simit_turuncu", (1.0, 0.27, 0.02), (0.92, 0.18, 0.01), (0.45, 0.05, 0.0), puruz=0.22, kenar=0.1, kabart=0, ton=0, degrade=0.12, kaplama=0.9, parlak=0.5, ao=0.6, ao_boy=0.3, alt_yuzey=0.1, isima=0.15)
    from mathutils import Matrix
    cev = Matrix.Translation((mx, 0, mz)) @ Matrix.Rotation(egim, 4, "X")

    def yay(ad, a0, a1):
        """Halkanın bir yayı; şişme dikişi ve hafif boğumlarla. Renk dilimleri: sarı, aralarda beyaz ve mor çizgi."""
        dilimler = []
        n = 10
        kay = 0.36 * 2 * math.pi / n   # halkanın iki yan ucu düz sarıya denk gelsin
        for i in range(-1, n + 1):
            b0, b1 = 2 * math.pi * i / n - kay, 2 * math.pi * (i + 1) / n - kay
            c = b0 + (b1 - b0) * 0.72
            dilimler += [(b0, c, sari), (c, b1, beyaz if i % 2 else mor)]
        parca = []
        for j, (b0, b1, mat) in enumerate(dilimler):
            b0, b1 = max(b0, a0), min(b1, a1)
            if b1 - b0 < 1e-4:
                continue
            nu, nv = max(2, int((b1 - b0) * 26)), 40
            nok = []
            for i in range(nu + 1):
                a = b0 + (b1 - b0) * i / nu
                for k in range(nv):
                    f = 2 * math.pi * k / nv
                    rr = r * (1 + 0.012 * math.sin(a * 14))
                    q = R + rr * math.cos(f)
                    nok.append(cev @ Vector((q * math.cos(a), q * math.sin(a), rr * math.sin(f) * 0.97)))
            yuz = [(i * nv + k, (i + 1) * nv + k, (i + 1) * nv + (k + 1) % nv, i * nv + (k + 1) % nv) for i in range(nu) for k in range(nv)]
            parca.append(orgu_nesne(f"{ad}{j}", nok, yuz, mat))
        dikis = [cev @ Vector(((R + r * 1.02 * math.cos(1.05)) * math.cos(a), (R + r * 1.02 * math.cos(1.05)) * math.sin(a), r * 1.0 * math.sin(1.05))) for a in [a0 + (a1 - a0) * i / 40 for i in range(41)]]
        parca.append(t.boru(ad + "dikis", dikis, 0.014, sari, 4))
        return parca
    # Ön yarı tam yarım halka; arka yarı ön yarının altına 9 derece girer, eklem yeri görünmez.
    pay = math.radians(9)
    on = yay("simon", math.pi, 2 * math.pi)
    arka = []
    arka += yay("simark", 0, math.pi)
    arka += yay("simark2", 2 * math.pi - pay, 2 * math.pi) + yay("simark3", math.pi, math.pi + pay)

    # Ördek kafası: ön ortanın biraz solunda, karşıya bakar.
    a = math.radians(-90 - 7)
    kok = cev @ Vector(((R + 0.16) * math.cos(a), (R + 0.16) * math.sin(a), r * 0.55))
    K = kok + Vector((0, -0.16, 0.60))
    on.append(t.kure("orgogus", 0.42, kok + Vector((0, 0.0, 0.0)), sari, olcek=(1.12, 0.85, 0.92)))
    on.append(t.kure("orkafa", 0.545, K, sari, olcek=(1.08, 0.95, 0.94)))
    for yan in (-1, 1):
        on.append(t.kure(f"oryanak{yan}", 0.12, K + Vector((yan * 0.36, -0.40, -0.13)), boyali("z_yanak", (1.0, 0.33, 0.14), (1.0, 0.30, 0.12), (0.8, 0.2, 0.05), kenar=0, kabart=0, ton=0, degrade=0), olcek=(1, 0.35, 0.7), don=(0, 0, yan * 0.75)))
        on.append(t.kure(f"orgoz{yan}", 0.165, K + Vector((yan * 0.205, -0.425, 0.115)), beyaz, olcek=(0.86, 0.45, 1.12), don=(-0.18, 0, yan * 0.36)))
        on.append(t.kure(f"orbebek{yan}", 0.112, K + Vector((yan * 0.185, -0.497, 0.105)), boyali("z_goz_siyah", (0.022, 0.012, 0.030), (0.018, 0.010, 0.025), (0.01, 0.004, 0.012), puruz=0.12, kenar=0, kabart=0, ton=0, degrade=0, kaplama=1.0, parlak=0.6), olcek=(0.84, 0.35, 1.12), don=(-0.18, 0, yan * 0.36)))
        on.append(t.kure(f"orparla{yan}", 0.036, K + Vector((yan * 0.185 - 0.035, -0.548, 0.165)), t.isik_malzemesi(f"z_orp{yan}", (1, 1, 1), 1.0), olcek=(1, 0.5, 1), dilim=16))
        # Kanatçıklar halkanın iki yanında
        ka = math.radians(-90 + yan * 52)
        kp = cev @ Vector(((R + r * 0.86) * math.cos(ka), (R + r * 0.86) * math.sin(ka), 0.10))
        for i in range(3):
            on.append(t.kure(f"orkanat{yan}{i}", 0.26, kp + Vector((yan * 0.10 * i, 0.10 * i - 0.02, 0.10 - 0.105 * i)), sari, olcek=(1.35 - 0.18 * i, 0.42, 0.52), don=(0, yan * (0.30 + 0.12 * i), yan * 0.65)))
    # Gaga
    ust = t.kure("orgagau", 0.26, K + Vector((0, -0.56, -0.105)), tur, olcek=(1.08, 0.95, 0.36), don=(0.10, 0, 0))
    alt = t.kure("orgagaa", 0.20, K + Vector((0, -0.52, -0.185)), tur, olcek=(1.0, 0.85, 0.36), don=(0.32, 0, 0))
    on += [ust, alt]
    for yan in (-1, 1):
        on.append(t.kure(f"orburun{yan}", 0.018, K + Vector((yan * 0.06, -0.735, -0.055)), KOYU(), dilim=12))
    # Tepedeki tutam ve minik taç
    al = ALTIN()
    ty = K + Vector((0, 0.0, 0.49))
    n, nok = 60, []
    for ic in (1.0, 0.86):
        for ust in (0, 1):
            for i in range(n):
                b = 2 * math.pi * i / n
                f = abs(((i / n * 5 + 0.25 * 5) % 1.0) * 2 - 1)
                rr = (0.205 + 0.035 * ust * f) * ic
                nok.append(ty + Vector((rr * math.cos(b), rr * math.sin(b), 0.0 if not ust else 0.10 + 0.15 * f)))
    yuz = []
    for i in range(n):
        j = (i + 1) % n
        yuz += [(i, j, n + j, n + i), (2 * n + j, 2 * n + i, 3 * n + i, 3 * n + j), (n + i, n + j, 3 * n + j, 3 * n + i)]
    on.append(orgu_nesne("ortac", nok, yuz, al))
    on.append(t.halka("ortack", 0.207, 0.026, ty + Vector((0, 0, 0.015)), al))
    for i in range(5):
        b = 2 * math.pi * (i - 0.25 * 5 + 0.0) / 5
        on.append(t.kure(f"ortact{i}", 0.042, ty + Vector((0.238 * math.cos(b), 0.238 * math.sin(b), 0.275)), al, dilim=16))
    on.append(t.kure("ortacy", 0.050, ty + Vector((0, -0.215, 0.085)), KIRMIZI(), olcek=(1, 0.5, 1.15), dilim=16))
    # Kuyruk ve hava tıpası arkada
    kr = cev @ Vector((0.18, R + 0.30, r * 0.62))
    for i in range(3):
        arka.append(t.kure(f"orkuyruk{i}", 0.20, kr + Vector((0.16 * (i - 1), 0.05, 0.20 + 0.10 * (1 - abs(i - 1)))), sari, olcek=(0.62, 0.55, 1.35), don=(0, 0.42 * (i - 1), 0)))
    return arka, on


def isiklar(yer_taslari):
    # Ortam: loş mor-mavi. Parlak yüzeylerin yansıttığı ayrı bir gök verilir ki altın karanlıkta kararmasın.
    w = bpy.data.worlds.new("ortam")
    bpy.context.scene.world = w
    w.use_nodes = True
    a = w.node_tree
    a.nodes.clear()
    n, l = a.nodes, a.links
    cikis, b1, b2, kar, yol = (n.new("ShaderNode" + q) for q in ("OutputWorld", "Background", "Background", "MixShader", "LightPath"))
    koor, ay, ram = (n.new("ShaderNode" + q) for q in ("TexCoord", "SeparateXYZ", "ValToRGB"))
    b1.inputs[0].default_value, b1.inputs[1].default_value = (0.21, 0.20, 0.44, 1), 0.75
    l.new(koor.outputs["Generated"], ay.inputs[0])
    m = n.new("ShaderNodeMapRange")
    m.inputs["From Min"].default_value = -1
    l.new(ay.outputs["Z"], m.inputs["Value"])
    l.new(m.outputs[0], ram.inputs[0])
    el = ram.color_ramp.elements
    el[0].position, el[0].color = 0.22, (0.16, 0.07, 0.13, 1)
    el[1].position, el[1].color = 0.42, (0.50, 0.30, 0.22, 1)
    for yer, renk in ((0.52, (0.92, 0.76, 0.56, 1)), (0.66, (1.15, 1.0, 0.80, 1)), (0.80, (0.80, 0.70, 0.66, 1)), (0.96, (0.48, 0.45, 0.66, 1))):
        e = el.new(yer)
        e.color = renk
    l.new(ram.outputs[0], b2.inputs[0])
    b2.inputs[1].default_value = 1.05
    l.new(yol.outputs["Is Glossy Ray"], kar.inputs[0])
    l.new(b1.outputs[0], kar.inputs[1])
    l.new(b2.outputs[0], kar.inputs[2])
    l.new(kar.outputs[0], cikis.inputs[0])
    t.alan_isik("ana", (-7, -13, 15), (0.5, 3, 3.2), (1.0, 0.80, 0.62), 900, 6)
    t.alan_isik("dolgu", (10, -10, 6), (1, 4, 4), (0.45, 0.50, 1.0), 330, 7)
    # Pencereden süzülen ay ışığı: parmaklığın gölgesini döşemeye düşürür. Duvar kalın olduğu için ışığı yalnız duvarın
    # arkasına saklanmış pencere biçimli kalıp keser.
    pen, yer = Vector((X(-118, DUVAR), DUVAR, Z(668, DUVAR))), Vector((X(-62, 3.2), 3.2, 0))
    yon = (pen - yer).normalized()
    kalip = pen + yon * 3.0
    w, h = 0.86, 0.82
    dis_c = [(-5, -5), (5, -5), (5, 5), (-5, 5)]
    ic_c = [(-w, -h), (w, -h)] + [(w * math.cos(q), 0.1 + w * math.sin(q)) for q in [math.pi * i / 16 for i in range(17)]]
    c = bpy.data.curves.new("kalip", "CURVE")
    c.dimensions, c.fill_mode = "2D", "BOTH"
    for cizgi in (dis_c, ic_c):
        sp = c.splines.new("POLY")
        sp.points.add(len(cizgi) - 1)
        for q, (u, v) in zip(sp.points, cizgi):
            q.co = (u, v, 0, 1)
        sp.use_cyclic_u = True
    kume = bpy.data.collections.new("kalip")
    parca = [t._nesne("kalip", c, HARC(), kalip, (D90, 0, 0))]
    parca += [t.kutu(f"kalipc{i}", (0.10, 0.05, 2.6), kalip + Vector((w * (-0.6 + 0.4 * i), 0, 0)), HARC(), pah=0) for i in range(4)]
    parca.append(t.kutu("kalipy", (2, 0.05, 0.10), kalip + Vector((0, 0, -0.05)), HARC(), pah=0))
    for q in parca:
        kume.objects.link(q)
    v = bpy.data.lights.new("aytutam", "SPOT")
    v.color, v.energy, v.shadow_soft_size = (0.50, 0.69, 1.0), 11500, 0.10
    v.spot_size, v.spot_blend = math.radians(24), 0.1
    o = bpy.data.objects.new("aytutam", v)
    o.location = kalip + yon * 7.5
    o.rotation_euler = (-yon).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)
    o.light_linking.blocker_collection = kume
    # Denizlik ve söve bembeyaz yanmasın: güçlü tutam yalnız döşemeye düşer.
    alan = bpy.data.collections.new("ay_alan")
    for q in yer_taslari:
        alan.objects.link(q)
    o.light_linking.receiver_collection = alan
    t.nokta_isik("ayyayik", (X(-118, 6), 5.7, Z(640, 6)), (0.45, 0.62, 1.0), 60, 0.9)


def huzme():
    """Pencereden kralın arkasına inen ay ışığı."""
    y = 6.0
    ust, alt = ((-224, 760), (-12, 760)), ((-262, 170), (150, 170))
    n, nok, yuz = 16, [], []
    m = bpy.data.meshes.new("huzme")
    for j in range(n + 1):
        v = j / n
        for i in range(n + 1):
            u = i / n
            sx = (alt[0][0] + (alt[1][0] - alt[0][0]) * u) * (1 - v) + (ust[0][0] + (ust[1][0] - ust[0][0]) * u) * v
            sy = alt[0][1] * (1 - v) + ust[0][1] * v
            nok.append((X(sx, y), y, Z(sy, y)))
    for j in range(n):
        for i in range(n):
            a = j * (n + 1) + i
            yuz.append((a, a + 1, a + n + 2, a + n + 1))
    m.from_pydata(nok, [], yuz)
    uv = m.uv_layers.new(name="uv")
    for p in m.polygons:
        for d in p.loop_indices:
            i = m.loops[d].vertex_index
            uv.data[d].uv = ((i % (n + 1)) / n, (i // (n + 1)) / n)
    return yalniz_goruntu(t._nesne("huzme", m, toplam_isik("z_huzme", (0.36, 0.55, 1.0), 0.50, "HUZME")))


def main():
    ham, kisa, secili = t.secenekler()
    t.temizle()
    dis_o, dis_hale = disari()
    yer = []
    r, y, no = random.Random(8), -5.0, 0
    while y < 7.4:
        d = r.uniform(1.25, 1.6)
        x = -9.5 - r.uniform(0, 2)
        while x < 9.5:
            w = r.uniform(1.9, 3.0)
            yer.append(tas(f"yer{no}", (w - 0.06, d - 0.06, 0.4), (x + w / 2, y + d / 2, -0.2 + r.uniform(-0.03, 0.015)), TAS_YER(), tohum=no, r=0.09, sis=0.02, egri=0.03))
            x += w
            no += 1
        y += d
    yer.append(t.kutu("yerharc", (22, 14, 0.2), (0, 1, -0.22), HARC(), pah=0))
    arka = yer + arka_duvar() + flama(-331, 716, 492, 74, DUVAR - 0.45) + ranza() + kapi_cikmasi() + tavan_kemeri() + [huzme()]
    # Pencereyle kapı arasında duvar kancasına asılı fener; yukarıda iki tavan feneri.
    fy = DUVAR - 1.0
    arka += fener("fen1", 88, 598, fy, 1.0, 140, None, 160, 0.26)
    kx, kz = X(88, fy), Z(598, fy) + 0.92 * oran(fy)
    arka.append(t.boru("kanca", [(kx + 0.30, DUVAR - 0.05, kz + 0.02), (kx + 0.28, DUVAR - 0.55, kz + 0.34), (kx + 0.10, fy - 0.02, kz + 0.38), (kx, fy, kz + 0.16), (kx + 0.03, fy, kz - 0.13)], 0.045, DEMIR()))
    arka.append(t.silindir("kancataban", 0.17, 0.10, (kx + 0.30, DUVAR - 0.16, kz), DEMIR(), don=(D90, 0, 0), pah=0.03))
    arka += fener("fen2", -402, 850, 3.4, 1.2, 230, 1215, 190, 0.24)
    arka += fener("fen3", 338, 850, 2.9, 1.2, 230, 1215, 190, 0.24)
    kapi_o = kapi()
    zin = zincirler()
    kil, kil_acik = kilit_yap("kil"), kilit_yap("kac", True)
    boru_o, on_o, an = boru_yap(), on_plan(), anahtar()
    sim_arka, sim_on = simit()
    isiklar(yer)
    t.kamera()

    zin_hepsi = [o for z in zin for o in z]
    asili = zin_hepsi + kil + kil_acik + an + sim_arka + sim_on
    k = dict(kisa=kisa, secili=secili)
    t.katman(ham, "arka", arka + dis_o + dis_hale, gizli=asili, ornek=80, **k)
    # Boşluğun dışını kesen maske: çerçeve ve duvar bu katmanda delik açar.
    for o in arka:
        o.is_holdout = True
    t.katman(ham, "disari", dis_o + dis_hale + arka, gizli=asili + kapi_o + on_o, ornek=96, **k)
    for o in arka:
        o.is_holdout = False
    # Kapı temiz kemeriyle bütün çizilir ve altın silmeye birkaç birim biner; açılırken yırtık kenar görünmez.
    t.katman(ham, "kapi", kapi_o, gizli=asili, ornek=96, **k)
    for i, z in enumerate(zin):
        t.katman(ham, f"zincir_{i + 1}", z, gizli=[o for o in asili if o not in z], ornek=80, **k)
    t.katman(ham, "kilit", kil, gizli=[o for o in asili if o not in kil] + on_o, olcek=1.5, ornek=80, **k)
    t.katman(ham, "kilit_acik", kil_acik, gizli=[o for o in asili if o not in kil_acik] + on_o, olcek=1.5, ornek=80, **k)
    t.katman(ham, "boru", boru_o, gizli=asili + on_o, ornek=96, **k)
    t.katman(ham, "on", on_o, gizli=asili, ornek=96, **k)
    t.katman(ham, "anahtar", an, gizli=[o for o in asili if o not in an] + on_o, olcek=1.5, ornek=80, **k)
    t.katman(ham, "simit_arka", sim_arka, gizli=[o for o in asili if o not in sim_arka] + on_o + boru_o, ornek=80, **k)
    t.katman(ham, "simit_on", sim_on, gizli=[o for o in asili if o not in sim_on] + on_o + boru_o, ornek=80, **k)


if __name__ == "__main__":
    main()
