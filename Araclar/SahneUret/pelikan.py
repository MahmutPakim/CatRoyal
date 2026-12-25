"""5. sahne: obur pelikan. Güneşli liman, iskele, kralın sıkıştığı can simidi ve parça parça oynayan pelikan kuklası.

Pelikanın tüyleri gerçek tüy eğrileridir (tuylendir); gaga, ayak ve kanat yaprakları nokta nokta boyanan örgülerdir
(boyali malzeme "renk" özniteliğini okur). Kukla parçaları birbirinin gölgesini taşımaz, oyunda her pozda tutar.
"""
import math
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Vector

import takim as t

YUKARI = 0.1          # göz yüksekliği 6.2 birim: ufuk y = 620'de, kral bütünüyle denizin önünde kalır
GOZ = 6.0 + 2 * YUKARI
DOSEME = 1.2          # iskelenin üstü (kralın ayak çizgisi y = 120)


# ---------------------------------------------------------------- renk, malzeme
def h(kod):
    """#rrggbb -> doğrusal renk."""
    s = np.array([int(kod[i:i + 2], 16) for i in (1, 3, 5)]) / 255.0
    return np.where(s <= 0.04045, s / 12.92, ((s + 0.055) / 1.055) ** 2.4)


def karis(a, b, k):
    k = np.clip(np.asarray(k, float), 0, 1)[..., None]
    return np.asarray(a) * (1 - k) + np.asarray(b) * k


def yumusak(x, a, b):
    k = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return k * k * (3 - 2 * k)


def gecis(x, duraklar):
    """Renk geçişi: [(konum, '#renk'), ...]."""
    ks = [d[0] for d in duraklar]
    rs = np.array([h(d[1]) for d in duraklar])
    return np.stack([np.interp(x, ks, rs[:, i]) for i in range(3)], -1)


def boyali(ad, puruz=0.5, kaplama=0.0, sss=0.0, kabart=0.0, desen=6.0, ao=0.7, ao_mes=0.35, kenar=0.25, metal=0.0,
           leke=0.08, golge="#6a4a78", damar=(1, 1, 1), isima=0.0, tuy_golge=False):
    """Rengi örgünün "renk" özniteliğinden alan boyalı yüzey: lekeler, açık köşeler, morumsu derz gölgesi."""
    m = bpy.data.materials.get(ad)
    if m:
        return m
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cikis = n.new("ShaderNodeOutputMaterial")
    b = n.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], cikis.inputs[0])
    oz = n.new("ShaderNodeAttribute")
    oz.attribute_name = "renk"
    koor = n.new("ShaderNodeTexCoord")
    har = n.new("ShaderNodeMapping")
    har.inputs["Scale"].default_value = damar
    l.new(koor.outputs["Object"], har.inputs[0])
    g = n.new("ShaderNodeTexNoise")
    g.inputs["Scale"].default_value = desen
    g.inputs["Detail"].default_value = 4
    l.new(har.outputs[0], g.inputs["Vector"])
    ton = n.new("ShaderNodeMapRange")
    ton.inputs["From Min"].default_value, ton.inputs["From Max"].default_value = 0.3, 0.7
    ton.inputs["To Min"].default_value, ton.inputs["To Max"].default_value = 1 - leke * 1.6, 1 + leke
    l.new(g.outputs[0], ton.inputs[0])
    hsv = n.new("ShaderNodeHueSaturation")
    l.new(ton.outputs[0], hsv.inputs["Value"])
    l.new(oz.outputs["Color"], hsv.inputs["Color"])
    son = hsv.outputs[0]
    if kenar > 0:
        geo = n.new("ShaderNodeNewGeometry")
        kr = n.new("ShaderNodeMapRange")
        kr.inputs["From Min"].default_value, kr.inputs["From Max"].default_value = 0.51, 0.60
        kr.inputs["To Max"].default_value = kenar
        l.new(geo.outputs["Pointiness"], kr.inputs[0])
        e = n.new("ShaderNodeMix")
        e.data_type, e.blend_type = "RGBA", "SCREEN"
        l.new(kr.outputs[0], e.inputs[0])
        l.new(son, e.inputs[6])
        e.inputs[7].default_value = (1.0, 0.86, 0.62, 1)
        son = e.outputs[2]
    if ao > 0:
        a = n.new("ShaderNodeAmbientOcclusion")
        a.inputs["Distance"].default_value = ao_mes
        a.samples = 8
        ar = n.new("ShaderNodeMapRange")
        ar.inputs["From Min"].default_value, ar.inputs["From Max"].default_value = 0.15, 0.95
        ar.inputs["To Min"].default_value, ar.inputs["To Max"].default_value = ao, 0.0
        l.new(a.outputs["AO"], ar.inputs[0])
        k = n.new("ShaderNodeMix")
        k.data_type, k.blend_type = "RGBA", "MULTIPLY"
        l.new(ar.outputs[0], k.inputs[0])
        l.new(son, k.inputs[6])
        k.inputs[7].default_value = (*h(golge), 1)
        son = k.outputs[2]
    l.new(son, b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = puruz
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = kaplama
    b.inputs["Coat Roughness"].default_value = 0.14
    if sss > 0:
        b.inputs["Subsurface Weight"].default_value = sss
        b.inputs["Subsurface Radius"].default_value = (0.35, 0.18, 0.10)
        b.inputs["Subsurface Scale"].default_value = 0.6
    if isima > 0:
        l.new(son, b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = isima
    if kabart > 0:
        kab = n.new("ShaderNodeBump")
        kab.inputs["Strength"].default_value = kabart
        kab.inputs["Distance"].default_value = 0.06
        l.new(g.outputs[0], kab.inputs["Height"])
        l.new(kab.outputs[0], b.inputs["Normal"])
    return m


def TUY():
    """Tüy eğrisi malzemesi: altındaki yüzeyin yönüyle ışıklanır (pelüş gibi yumuşak), dibi koyu ucu açık."""
    m = bpy.data.materials.get("tuy")
    if m:
        return m
    m = bpy.data.materials.new("tuy")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cikis = n.new("ShaderNodeOutputMaterial")
    b = n.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], cikis.inputs[0])
    oz = n.new("ShaderNodeAttribute")
    oz.attribute_name = "renk"
    yn = n.new("ShaderNodeAttribute")
    yn.attribute_name = "yonu"
    kil = n.new("ShaderNodeHairInfo")
    dip = n.new("ShaderNodeValToRGB")
    dip.color_ramp.elements[0].position, dip.color_ramp.elements[1].position = 0.0, 0.6
    dip.color_ramp.elements[0].color = (*h("#cdbccb"), 1)
    dip.color_ramp.elements[1].color = (1, 1, 1, 1)
    l.new(kil.outputs["Intercept"], dip.inputs[0])
    c = n.new("ShaderNodeMix")
    c.data_type, c.blend_type = "RGBA", "MULTIPLY"
    c.inputs[0].default_value = 1.0
    l.new(oz.outputs["Color"], c.inputs[6])
    l.new(dip.outputs[0], c.inputs[7])
    l.new(c.outputs[2], b.inputs["Base Color"])
    l.new(yn.outputs["Vector"], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 0.8
    b.inputs["Specular IOR Level"].default_value = 0.15
    return m


# ---------------------------------------------------------------- örgü araçları
def orgu(ad, V, F, mat, renk=None, bol=0):
    m = bpy.data.meshes.new(ad)
    m.from_pydata([tuple(map(float, v)) for v in V], [], [tuple(int(i) for i in f) for f in F])
    m.update()
    o = bpy.data.objects.new(ad, m)
    bpy.context.scene.collection.objects.link(o)
    if mat is not None:
        m.materials.append(mat)
    if renk is not None:
        boya_yaz(o, renk)
    t.duzgun(o)
    if bol:
        s = o.modifiers.new("bol", "SUBSURF")
        s.levels = s.render_levels = bol
    return o


def boya_yaz(o, renk):
    """renk: N x 3 dizi, tek renk ya da işlev(dünya konumları)."""
    m = o.data
    if callable(renk):
        co = np.empty(len(m.vertices) * 3, np.float32)
        m.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3)
        M = np.array(o.matrix_basis)
        renk = renk(co @ M[:3, :3].T + M[:3, 3])
    renk = np.asarray(renk, float)
    if renk.ndim == 1:
        renk = np.tile(renk, (len(m.vertices), 1))
    a = m.attributes.get("renk") or m.attributes.new("renk", "FLOAT_COLOR", "POINT")
    a.data.foreach_set("color", np.concatenate([renk, np.ones((len(renk), 1))], 1).astype(np.float32).ravel())
    return o


def pisir(o, renk=None, mat=None):
    """Değiştiricileri ve dönüşümü örgüye işler (eğri nesneleri de örgüye çevirir).

    Ayrı, boş bir atölye sahnesinde yapılır: ana sahnedeki yüzlerce nesne her seferinde yeniden hesaplanmaz.
    """
    at = bpy.data.scenes.get("atolye") or bpy.data.scenes.new("atolye")
    for k in list(o.users_collection):
        k.objects.unlink(o)
    at.collection.objects.link(o)
    vl = at.view_layers[0]
    vl.update()
    dg = vl.depsgraph
    m = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
    m.transform(o.matrix_basis)
    ad = o.name
    yeni = bpy.data.objects.new(ad + "_p", m)
    bpy.context.scene.collection.objects.link(yeni)
    bpy.data.objects.remove(o)
    if mat is not None:
        m.materials.clear()
        m.materials.append(mat)
    t.duzgun(yeni)
    if renk is not None:
        boya_yaz(yeni, renk)
    return yeni


def birlestir(parcalar):
    V, F, C, k = [], [], [], 0
    for v, f, c in parcalar:
        V.append(v)
        F += [tuple(i + k for i in q) for q in f]
        C.append(c)
        k += len(v)
    return np.concatenate(V), F, np.concatenate(C)


def egri(us, deger, u):
    """Düğümlerden geçen yumuşak (Hermite) eğri."""
    us, d, u = np.asarray(us, float), np.asarray(deger, float), np.asarray(u, float)
    e = np.gradient(d, us, axis=0)
    i = np.clip(np.searchsorted(us, u, side="right") - 1, 0, len(us) - 2)
    w = us[i + 1] - us[i]
    s = (u - us[i]) / w
    if d.ndim > 1:
        s, w = s[:, None], w[:, None]
    return ((2 * s ** 3 - 3 * s ** 2 + 1) * d[i] + (s ** 3 - 2 * s ** 2 + s) * w * e[i]
            + (-2 * s ** 3 + 3 * s ** 2) * d[i + 1] + (s ** 3 - s ** 2) * w * e[i + 1])


def yuzey(ad, kesitler, mat, renk=None, kapak=True, kapali=True):
    """Kesit halkalarını (m x n x 3) birbirine bağlayan yüzey."""
    K = np.asarray(kesitler, float)
    m, n = K.shape[:2]
    V = K.reshape(-1, 3)
    F = []
    for i in range(m - 1):
        for j in range(n if kapali else n - 1):
            a, b = i * n + j, i * n + (j + 1) % n
            F.append((a, b, b + n, a + n))
    if kapak:
        V = np.concatenate([V, K[0].mean(0)[None], K[-1].mean(0)[None]])
        for j in range(n):
            F.append((m * n, (j + 1) % n, j))
            F.append((m * n + 1, (m - 1) * n + j, (m - 1) * n + (j + 1) % n))
    return orgu(ad, V, F, mat, renk)


def _kure_kalip(m=16, n=24):
    """Birim küre örgüsü (köşeler, yüzler)."""
    V = [(0, 0, 1.0)]
    for i in range(1, m):
        a = math.pi * i / m
        V += [(math.sin(a) * math.cos(2 * math.pi * j / n), math.sin(a) * math.sin(2 * math.pi * j / n), math.cos(a)) for j in range(n)]
    V.append((0, 0, -1.0))
    F = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)]
    for i in range(m - 2):
        F += [(1 + i * n + j, 1 + (i + 1) * n + j, 1 + (i + 1) * n + (j + 1) % n, 1 + i * n + (j + 1) % n) for j in range(n)]
    s = 1 + (m - 2) * n
    F += [(s + j, len(V) - 1, s + (j + 1) % n) for j in range(n)]
    return np.array(V), F


def kaynastir(ad, toplar, mat, renk=None, voksel=0.045, yumusat=14):
    """Topları (merkez, yarıçaplar[, dönüş]) tek yumuşak gövdede birleştirir."""
    from mathutils import Euler
    KV, KF = _kure_kalip(12, 18) if len(toplar) > 60 else _kure_kalip(24, 40)
    par = []
    for p in toplar:
        r = (p[1],) * 3 if isinstance(p[1], (int, float)) else p[1]
        D = np.array(Euler(p[2] if len(p) > 2 else (0, 0, 0)).to_matrix())
        par.append((KV * np.array(r) @ D.T + np.array(p[0], float), KF, np.zeros((len(KV), 3))))
    V, F, _ = birlestir(par)
    o = orgu(ad, V, F, None)
    r = o.modifiers.new("kaynat", "REMESH")
    r.mode = "VOXEL"
    r.voxel_size = voksel
    s = o.modifiers.new("yumusat", "SMOOTH")
    s.factor = 0.5
    s.iterations = yumusat
    return pisir(o, renk, mat)


def halat(ad, yol, r, renk="#dba35c", sik=2.6, kapali=False):
    """Üç bükümlü kalın halat. yol: sık noktalı çizgi (N x 3)."""
    P = np.asarray(yol, float)
    # Eşit aralıklı yeniden örnekle.
    ara = np.linalg.norm(np.diff(P, axis=0), axis=1)
    s = np.concatenate([[0], np.cumsum(ara)])
    say = max(8, int(s[-1] / (r * 0.45)))
    q = np.linspace(0, s[-1], say)
    P = np.stack([np.interp(q, s, P[:, i]) for i in range(3)], 1)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9
    ilk = np.array([0, 0, 1.0]) if abs(T[0][2]) < 0.9 else np.array([1.0, 0, 0])
    N = np.zeros_like(P)
    v = ilk - T[0] * ilk.dot(T[0])
    for i in range(say):
        v = v - T[i] * v.dot(T[i])
        v /= np.linalg.norm(v) + 1e-9
        N[i] = v
    B = np.cross(T, N)
    mat = boyali("halat", puruz=0.8, ao=0.95, ao_mes=0.10, kenar=0.2, leke=0.12, desen=9, golge="#5a2f2a", kabart=0.3)
    cikti = []
    c = bpy.data.curves.new(ad, "CURVE")
    c.dimensions = "3D"
    c.bevel_depth = r * 0.56
    c.bevel_resolution = 3
    c.use_fill_caps = True
    for k in range(3):
        f = q / r * (2 * math.pi / (2 * math.pi)) / sik * 2 + 2 * math.pi * k / 3
        X = P + (N * np.cos(f)[:, None] + B * np.sin(f)[:, None]) * r * 0.5
        sp = c.splines.new("POLY")
        sp.points.add(say - 1)
        sp.points.foreach_set("co", np.concatenate([X, np.ones((say, 1))], 1).astype(np.float32).ravel())
    o = bpy.data.objects.new(ad, c)
    bpy.context.scene.collection.objects.link(o)
    return pisir(o, h(renk), mat)


def tuylendir(ad, o, sayi, boy, akis, renk, kume=14, kume_r=0.06, kalin=0.011, kabar=0.55, topla=0.75, tohum=1,
              maske=None, nokta=6, sasirt=0.25, duz=0.0):
    """Yüzeyi kümelenen tüylerle kaplar.

    akis(P, N) -> yatma yönü; renk(P) -> N x 3; maske(P, N) -> 0..1 (0 tüy yok); kabar: yüzeyden kalkma payı;
    duz: ışıklanmada kameraya bakan yöne yaklaşma (0 = yüzeyin kendi yönü).
    """
    r = np.random.default_rng(tohum)
    m = o.data
    m.calc_loop_triangles()
    P = np.empty(len(m.vertices) * 3, np.float32)
    m.vertices.foreach_get("co", P)
    P = P.reshape(-1, 3).astype(float)
    N = np.empty(len(m.vertices) * 3, np.float32)
    m.vertices.foreach_get("normal", N)
    N = N.reshape(-1, 3).astype(float)
    U = np.empty(len(m.loop_triangles) * 3, np.int32)
    m.loop_triangles.foreach_get("vertices", U)
    U = U.reshape(-1, 3)
    alan = np.linalg.norm(np.cross(P[U[:, 1]] - P[U[:, 0]], P[U[:, 2]] - P[U[:, 0]]), axis=1)
    kn = sayi // kume
    sec = r.choice(len(U), kn, p=alan / alan.sum())
    a, b = r.random(kn), r.random(kn)
    ters = a + b > 1
    a[ters], b[ters] = 1 - a[ters], 1 - b[ters]
    A = np.stack([1 - a - b, a, b], 1)[..., None]
    kok = (P[U[sec]] * A).sum(1)
    nor = (N[U[sec]] * A).sum(1)
    nor /= np.linalg.norm(nor, axis=1)[:, None]
    olc = np.ones(kn)
    if maske is not None:
        olc = maske(kok, nor)
        tut = olc > 0.05
        kok, nor, olc = kok[tut], nor[tut], olc[tut]
        kn = len(kok)
    d = np.asarray(akis(kok, nor), float) + r.normal(0, sasirt, (kn, 3))
    d -= nor * (d * nor).sum(1)[:, None]
    d /= np.linalg.norm(d, axis=1)[:, None] + 1e-9
    yan = np.cross(nor, d)
    kr = renk(kok) * r.uniform(0.90, 1.05, (kn, 1))
    # Küme içindeki kıllar
    M = kn * kume
    al = np.repeat(np.arange(kn), kume)
    ra = kume_r * np.sqrt(r.random(M))
    fi = r.random(M) * 2 * math.pi
    of = d[al] * (ra * np.cos(fi))[:, None] + yan[al] * (ra * np.sin(fi))[:, None]
    uz = boy * olc[al] * r.uniform(0.72, 1.08, M) * np.repeat(r.uniform(0.8, 1.15, kn), kume)
    s = np.linspace(0, 1, nokta)[None, :, None]
    X = (kok[al] - nor[al] * 0.02)[:, None, :] + of[:, None, :] * (1 - topla * s ** 1.4) \
        + nor[al][:, None, :] * (uz[:, None, None] * kabar * (s - 0.45 * s ** 2)) \
        + d[al][:, None, :] * (uz[:, None, None] * s ** 1.25)
    c = bpy.data.hair_curves.new(ad)
    c.add_curves([nokta] * M)
    c.points.foreach_set("position", X.astype(np.float32).ravel())
    c.points.foreach_set("radius", np.tile(np.linspace(1.0, 0.25, nokta) * kalin, M).astype(np.float32))
    q = c.attributes.new("renk", "FLOAT_COLOR", "CURVE")
    kr2 = kr[al] * r.uniform(0.95, 1.04, (M, 1))
    q.data.foreach_set("color", np.concatenate([kr2, np.ones((M, 1))], 1).astype(np.float32).ravel())
    yn = nor * (1 - duz) + np.array([-0.35, -1.0, 0.45]) * duz
    yn = yn[al] + d[al] * 0.12
    yn /= np.linalg.norm(yn, axis=1)[:, None]
    q = c.attributes.new("yonu", "FLOAT_VECTOR", "CURVE")
    q.data.foreach_set("vector", yn.astype(np.float32).ravel())
    n = bpy.data.objects.new(ad, c)
    bpy.context.scene.collection.objects.link(n)
    c.materials.append(TUY())
    return n


def yaprak(taban, yon, normal, L, W, renk, kivrim=0.0, sark=0.0, kase=0.22, dip=0.35, omuz=0.70, r=None, nu=30, nv=13,
           cizgi=0.10, dis=0.05):
    """Tek bir büyük tüy (kanat, kuyruk, tepelik): (köşeler, yüzler, renkler). renk(u, v) -> renk."""
    r = r or np.random.default_rng(0)
    d = np.asarray(yon, float) / np.linalg.norm(yon)
    n = np.asarray(normal, float)
    n = n - d * n.dot(d)
    n /= np.linalg.norm(n)
    c = np.cross(d, n)
    u = np.linspace(0, 1, nu)
    v = np.linspace(-1, 1, nv)
    p = np.where(u < omuz, dip + (1 - dip) * yumusak(u, 0, omuz * 0.85), np.sqrt(np.clip(1 - ((u - omuz) / (1 - omuz)) ** 2, 0.0004, 1)))
    a1, a2 = np.cumsum(np.full(nu, kivrim / nu)), np.cumsum(np.full(nu, sark / nu))
    adim = L / (nu - 1)
    yol = np.cumsum((d[None] * (np.cos(a1) * np.cos(a2))[:, None] + c[None] * np.sin(a1)[:, None] - n[None] * np.sin(a2)[:, None]) * adim, 0)
    yan = c[None] * np.cos(a1)[:, None] - d[None] * np.sin(a1)[:, None]
    faz = r.uniform(0, 6)
    U, Vv = np.meshgrid(u, v, indexing="ij")
    kil = U * L * 34 + np.abs(Vv) * -W * 14 + faz
    tirtik = 1 + dis * np.sin(kil * 0.33) * (U > 0.25)
    X = np.asarray(taban)[None, None] + yol[:, None] + yan[:, None] * (Vv * p[:, None] * W / 2 * tirtik)[..., None] \
        + n[None, None] * (-kase * W * Vv ** 2 * p[:, None] + 0.035 * W * np.exp(-(Vv / 0.10) ** 2) + 0.012 * W * np.sin(kil))[..., None]
    C = renk(U.ravel(), Vv.ravel()) * (1 - cizgi * (0.5 + 0.5 * np.sin(kil.ravel())))[:, None]
    C = karis(C, C * 1.12 + 0.03, np.exp(-(Vv.ravel() / 0.09) ** 2) * (1 - U.ravel()))
    F = []
    for i in range(nu - 1):
        for j in range(nv - 1):
            k = i * nv + j
            F.append((k, k + 1, k + nv + 1, k + nv))
    return X.reshape(-1, 3), F, C


def YAPRAK(): return boyali("yaprak", puruz=0.65, sss=0.12, ao=0.75, ao_mes=0.16, kenar=0.0, leke=0.03, golge="#7d6a9c")
def GAGA(): return boyali("gaga", puruz=0.32, kaplama=0.55, sss=0.25, ao=0.55, ao_mes=0.22, kenar=0.12, leke=0.07, desen=3.5, golge="#a03a2c")
def DERI(): return boyali("deri", puruz=0.42, kaplama=0.25, sss=0.35, ao=0.6, ao_mes=0.2, kenar=0.1, leke=0.06, desen=4, golge="#a8452f")


# ---------------------------------------------------------------- pelikan
KREM, GOLGELI = "#fff6e6", "#e9e2f0"


def beyaz_tuy(P):
    """Beyaz-krem tüy: göğüs sıcak, karın altı morumsu."""
    k = yumusak(P[:, 2], 2.4, 4.3)
    return karis(h("#cfc3e2"), h("#f8e9d4"), k)


def govde():
    renk = lambda P: karis(beyaz_tuy(P), h("#ffe2a8"), 0.75 * np.exp(-((P[:, 0] - 3.0) ** 2 / 0.35 + (P[:, 2] - 4.05) ** 2 / 0.55)))
    et = kaynastir("govde_et", [
        ((4.08, 0.05, 3.62), (1.28, 1.02, 1.12)), ((3.45, 0, 3.55), (0.98, 0.92, 1.0)), ((3.32, 0, 4.35), (0.62, 0.62, 0.62)),
        ((3.36, 0, 4.72), (0.50, 0.50, 0.46)), ((4.66, 0.05, 3.72), (0.74, 0.66, 0.62), (0, -0.35, 0))], None, renk, yumusat=22)
    et.data.materials.append(boyali("tuy_alti", puruz=0.9, ao=0.3, kenar=0, leke=0.02))
    akis = lambda P, N: np.stack([0.35 + 0.5 * yumusak(P[:, 0], 3.2, 4.6), np.zeros(len(P)), -0.9 + 0.5 * yumusak(P[:, 0], 3.6, 5.0)], 1)
    kil = tuylendir("govde_tuy", et, 90000, 0.27, akis, renk, kume=16, kume_r=0.075, kabar=0.42, tohum=3,
                    maske=lambda P, N: np.where(N[:, 1] > 0.55, 0, 1.0) * (0.75 + 0.35 * yumusak(P[:, 2], 4.4, 3.2)))
    # Kısa, yelpaze kuyruk
    r = np.random.default_rng(4)
    par = []
    for i, a in enumerate([70, 52, 34, 16, -4]):
        aci = math.radians(a)
        ucu = lambda u, v: karis(gecis(u, [(0, "#d9cbe0"), (0.4, "#fff2e2"), (0.65, "#cfcbea"), (0.85, "#8084c4"), (1, "#5d60a8")]), h("#f4f0ff"),
                                 0.7 * yumusak(np.maximum(np.abs(v), yumusak(u, 0.88, 1)), 0.75, 1.0))
        par.append(yaprak((4.64 + 0.02 * i, -0.05 - 0.07 * i, 4.02 - 0.08 * i), (math.cos(aci), -0.10, math.sin(aci)), (0.15, -1, 0.25),
                          0.80 - 0.05 * abs(i - 2), 0.42, ucu, kivrim=-0.45 + 0.12 * i, r=r, kase=0.32))
    kuyruk = orgu("kuyruk", *birlestir(par)[:2], YAPRAK(), birlestir(par)[2])
    # Kısa bacaklar ve perdeli, sarı-turuncu ayaklar
    parca = [et, kil, kuyruk]
    for no, (x, y, d) in enumerate([(3.72, -0.30, -0.70), (4.40, -0.36, -0.60)]):
        bacak = t.silindir(f"bacak{no}", 0.15, 0.55, (x, y + 0.12, 2.56), None, ust=0.18, pah=0.03)
        parca.append(pisir(bacak, h("#f79a22"), DERI()))
        parca += ayak(f"ayak{no}", (x, y, 2.37), d)
    return parca


def ayak(ad, yer, don):
    """Kazığın tepesine yayılmış, kenarından sarkan perdeli ayak: üç tombul parmak, aralarında ince perde."""
    x0, y0, z0 = yer
    n, m = 73, 30
    a = np.linspace(-1.0, 1.0, n)
    yer_ = np.array([-0.80, 0.0, 0.80])
    parmak = np.exp(-(np.abs(a[:, None] - yer_) / 0.27) ** 2.6).max(1)
    uz = 0.38 + 0.26 * parmak * (1 - 0.10 * np.abs(a))
    yon = a * 0.80 + don

    def kenar(X, Y):
        """Kazığın kenarını aşan yer aşağı kıvrılır."""
        d = np.hypot(X - 4.0, Y - 0.05) - 0.76
        return -0.80 * np.clip(d, 0, None) ** 1.15 - 0.25 * np.clip(d, 0, 0.05)
    ust, alt = [], []
    S_ = np.linspace(0, 1, m)
    for s_ in S_:
        X, Y = x0 + np.sin(yon) * uz * s_, y0 - np.cos(yon) * uz * s_
        k = kenar(X, Y)
        yuv = np.sqrt(np.clip(1 - np.clip((s_ - 0.72) / 0.28, 0, 1) ** 2.2, 0, 1))
        kal = (0.030 + 0.150 * parmak * (0.70 + 0.45 * np.exp(-((s_ - 0.80) / 0.17) ** 2))) * yuv
        ust.append(np.stack([X, Y, z0 + k + kal + 0.10 * (1 - s_) ** 3], 1))
        alt.append(np.stack([X, Y, z0 + k - 0.045 * yuv], 1))
    ust, alt = np.array(ust), np.array(alt)
    halka = np.concatenate([ust, alt[:, ::-1]], 1)
    S = np.repeat(S_, 2 * n)
    A = np.tile(np.concatenate([parmak, parmak[::-1]]), m)
    renk = karis(h("#ea6c18"), h("#ffa526"), A)
    renk = karis(renk, h("#e8641f"), yumusak(S, 0.86, 1.0) * 0.55 * (1 - A))
    renk = np.concatenate([renk, renk[:1], renk[-1:]])
    o = yuzey(ad, halka, DERI(), renk)
    b = o.modifiers.new("bol", "SUBSURF")
    b.levels = b.render_levels = 1
    return [o]


def kanat():
    """Kapalı kanat: omuzdan (3.75, 4.5) sağ alta inen üst üste sıralar; dıştaki uçuş tüyleri mor-lacivert."""
    r = np.random.default_rng(8)
    par = []

    def sira(d, kenar, guc=0.8):
        return lambda u, v: karis(gecis(u, d), h(kenar), guc * yumusak(np.maximum(np.abs(v), yumusak(u, 0.86, 1.0)), 0.72, 1.0))
    ucus = sira([(0, "#b9b8de"), (0.35, "#8f92cc"), (0.7, "#6468ae"), (1, "#4a4d92")], "#a9adea", 0.7)
    orta = sira([(0, "#cbc4e4"), (0.5, "#d9d5f0"), (0.85, "#bdbbe6"), (1, "#a9a8dc")], "#f3efff")
    ust = sira([(0, "#d2c4de"), (0.45, "#f2e6ea"), (0.8, "#fff4e2"), (1, "#fff8ec")], "#fffdf6")
    nor = np.array([-0.20, -1.0, 0.25])
    for i in range(6):
        k = i / 5
        aci = math.radians(-52 + 34 * k)
        par.append(yaprak((4.05 + 0.10 * k, -0.95 - 0.04 * i, 3.62 + 0.52 * k), (math.cos(aci), 0.06, math.sin(aci)), nor,
                          1.10 + 0.34 * k, 0.44, ucus, kivrim=0.30, sark=0.35, kase=0.30, r=r))
    for i in range(6):
        k = i / 5
        aci = math.radians(-62 + 40 * k)
        par.append(yaprak((3.84 + 0.18 * k, -1.22 - 0.04 * i, 3.72 + 0.62 * k), (math.cos(aci), 0.04, math.sin(aci)), nor,
                          0.92 + 0.30 * k, 0.46, orta, kivrim=0.24, sark=0.45, kase=0.32, r=r))
    for s, (L, W, ny) in enumerate([(0.66, 0.46, 5), (0.52, 0.42, 4), (0.38, 0.38, 3)]):
        for i in range(ny):
            k = i / (ny - 1)
            aci = math.radians(-76 + 54 * k)
            par.append(yaprak((3.72 + 0.02 * s + (0.36 - 0.10 * s) * k, -1.48 - 0.14 * s - 0.035 * i, 3.80 + 0.14 * s + (0.72 - 0.17 * s) * k),
                              (math.cos(aci), 0.02, math.sin(aci)), nor, L * (0.9 + 0.3 * k), W, ust, kivrim=0.18, sark=0.6, kase=0.36, r=r))
    V, F, C = birlestir(par)
    # Derinliği yassılt: katmanlar arası gölge kalır, uzaklık farkı büyümez.
    V[:, 1] = -0.95 + (V[:, 1] + 0.95) * 0.75
    yap = orgu("kanat_yaprak", V, F, YAPRAK(), C)
    omuz = kaynastir("kanat_omuz", [((3.90, -1.30, 4.46), (0.30, 0.18, 0.24)), ((3.78, -1.32, 4.16), (0.20, 0.15, 0.32))], None,
                     lambda P: np.tile(h("#f8e9d4"), (len(P), 1)), voksel=0.03, yumusat=8)
    omuz.data.materials.append(boyali("tuy_alti", puruz=0.9, ao=0.3, kenar=0, leke=0.02))
    kil = tuylendir("kanat_tuy", omuz, 18000, 0.26, lambda P, N: np.tile([0.7, 0, -0.6], (len(P), 1)), lambda P: np.tile(h("#f8ead6"), (len(P), 1)),
                    kume=16, kume_r=0.06, kabar=0.45, tohum=9)
    return [yap, omuz, kil]


def boyun():
    """Boynun bir dilimi: yumuşak kenarlı tüy topu. Dizilince tırtıl gibi durmasın diye ışığı düzleştirilir."""
    m = (3.30, 0, 4.70)
    renk = lambda P: karis(h("#efe4ee"), h("#f8ead6"), yumusak(P[:, 2], 4.2, 5.0))
    et = pisir(t.kure("boyun_et", 0.50, m, None), renk, boyali("tuy_alti", puruz=0.9, ao=0.3, kenar=0, leke=0.02))
    kil = tuylendir("boyun_tuy", et, 60000, 0.24, lambda P, N: np.tile([0.25, 0, -1.0], (len(P), 1)), renk, kume=9, kume_r=0.05,
                    kabar=0.75, tohum=5, duz=0.5, sasirt=0.55, topla=0.55, kalin=0.012)
    return [et, kil]


# Üst gaganın düğümleri: x, üst z, alt z, yarı en
GAGA_U = [0, 0.12, 0.30, 0.55, 0.78, 0.90, 0.965, 1.0]
GAGA_X = [3.50, 3.08, 2.48, 1.68, 0.98, 0.66, 0.50, 0.44]
GAGA_UST = [6.70, 6.54, 6.32, 6.12, 6.07, 6.05, 5.94, 5.70]
GAGA_ALT = [6.08, 5.92, 5.80, 5.74, 5.70, 5.60, 5.46, 5.42]
GAGA_EN = [0.56, 0.52, 0.45, 0.39, 0.39, 0.34, 0.24, 0.07]


def kafa():
    et = kaynastir("kafa_et", [((3.78, 0.02, 6.16), (0.84, 0.76, 0.80)), ((3.62, -0.10, 5.98), (0.72, 0.72, 0.60)),
                               ((3.98, 0, 5.72), (0.55, 0.55, 0.52)), ((3.30, -0.05, 6.35), (0.52, 0.55, 0.42)),
                               ((3.36, -0.52, 6.02), (0.23, 0.20, 0.21))], None, None, yumusat=10)
    # Gaganın dibindeki çıplak turuncu yüz derisi
    def cip(P):
        return yumusak(3.42 + 0.16 * np.sin(P[:, 2] * 9 + 1) - P[:, 0], -0.05, 0.10) * yumusak(P[:, 2], 5.62, 5.8)
    def renk(P):
        c = karis(karis(h("#e6dcec"), h("#f8ead6"), yumusak(P[:, 2], 5.3, 6.1)), h("#ffb648"), cip(P))
        return karis(c, h("#ff7d55"), 0.7 * cip(P) * np.exp(-((P[:, 0] - 3.36) ** 2 + (P[:, 2] - 6.02) ** 2) / 0.030))
    boya_yaz(et, renk)
    et.data.materials.append(DERI())
    akis = lambda P, N: np.stack([np.ones(len(P)) * 0.9, np.zeros(len(P)), -0.25 - 0.8 * yumusak(P[:, 2], 6.2, 5.6)], 1)
    kil = tuylendir("kafa_tuy", et, 56000, 0.21, akis, lambda P: karis(h("#eadfee"), h("#f8ead6"), yumusak(P[:, 2], 5.3, 6.1)),
                    kume=15, kume_r=0.055, kabar=0.5, tohum=12, maske=lambda P, N: (1 - yumusak(cip(P), 0.2, 0.5)) * np.where(N[:, 1] > 0.6, 0, 1))
    # Üst gaga
    m, n = 90, 56
    u = np.linspace(0, 1, m) ** 0.92
    X, Zu, Za, W = (egri(GAGA_U, d, u) for d in (GAGA_X, GAGA_UST, GAGA_ALT, GAGA_EN))
    f = np.linspace(0, 2 * math.pi, n, endpoint=False)
    ce, se = np.cos(f), np.sin(f)
    K, C = [], []
    for i in range(m):
        orta = Za[i] + (Zu[i] - Za[i]) * 0.30
        y = W[i] * np.sign(ce) * np.abs(ce) ** 0.80
        z = np.where(se > 0, orta + (Zu[i] - orta) * np.abs(se) ** 0.95, orta - (orta - Za[i]) * np.abs(se) ** 0.55)
        sirt = np.exp(-(y / (W[i] * 0.22)) ** 2) * (se > 0)
        oluk = np.exp(-((se - 0.42) / 0.10) ** 2) * (1 - yumusak(u[i], 0.80, 0.95))
        z = z + 0.045 * sirt * (1 - u[i] * 0.4)
        y = y * (1 - 0.10 * oluk)
        K.append(np.stack([np.full(n, X[i]), y, z], 1))
        c = gecis(np.full(n, u[i]), [(0, "#ffc63e"), (0.25, "#ffa928"), (0.6, "#ff8a26"), (0.82, "#fb6a2a"), (0.93, "#ea4a30"), (1, "#d63a34")])
        c = karis(c, h("#ffd968"), sirt * 0.75 * (1 - yumusak(u[i], 0.75, 0.92)))
        c = karis(c, h("#e06a1c"), oluk * 0.55)
        c = karis(c, h("#ffc65a"), 0.55 * np.exp(-((se + 0.55) / 0.22) ** 2) * (1 - yumusak(u[i], 0.8, 0.95)))
        C.append(c)
    K, C = np.array(K), np.array(C).reshape(-1, 3)
    C = np.concatenate([C, C[:1], C[-1:]])
    gaga = yuzey("ust_gaga", K, GAGA(), C)
    # Burun deliği: gömük, damla biçimli
    delik = t.kure("burun", 0.085, (2.78, -0.375, 6.17), None, olcek=(1.5, 0.35, 0.55), don=(0.35, 0.22, 0))
    delik = pisir(delik, h("#8f2f1c"), DERI())
    # Göz çukuru halkaları ve boş beyaz göz akları (bebeği oyun çizer)
    akm = boyali("goz_aki", puruz=0.18, kaplama=0.6, sss=0.1, ao=0.35, ao_mes=0.15, kenar=0, leke=0.0, golge="#8f8fc0")
    goz = []
    for no, (x, y, z, g) in enumerate([(3.40, -0.60, 6.66, 0.37), (2.80, -0.30, 6.68, 0.31)]):
        cukur = t.kure(f"cukur{no}", g * 1.17, (x + 0.05, y + 0.14, z - 0.02), None, olcek=(1, 0.85, 1))
        goz.append(pisir(cukur, lambda P, x=x, z=z, g=g: karis(h("#ff9a34"), h("#ffc65c"), yumusak(P[:, 2], z - g, z + g)), DERI()))
        goz.append(pisir(t.kure(f"ak{no}", g, (x, y, z), None), h("#fbfbff"), akm))
    # Dağınık tepelik: başın arkasından her yana fırlayan ince tüyler
    r = np.random.default_rng(21)
    par = []
    ucu = lambda u, v: karis(gecis(u, [(0, "#e9dcea"), (0.4, "#fff6e4"), (0.8, "#ffe9b4"), (1, "#ffd578")]), h("#d9cbe6"), 0.35 * np.abs(v) ** 4)
    for i, (x, z, a, L, W, kv) in enumerate([
            (4.10, 6.72, 118, 0.62, 0.17, -1.0), (4.02, 6.78, 96, 0.74, 0.19, 1.1), (4.10, 6.74, 80, 0.60, 0.17, -1.2), (4.14, 6.70, 66, 0.86, 0.20, 0.9),
            (4.20, 6.64, 52, 0.64, 0.18, -1.0), (4.26, 6.56, 40, 0.86, 0.20, -0.9), (4.30, 6.50, 26, 0.62, 0.17, 1.0), (4.36, 6.38, 14, 0.80, 0.20, -0.8),
            (4.40, 6.26, 0, 0.56, 0.17, 0.9), (4.42, 6.14, -14, 0.62, 0.18, -0.9)]):
        a = math.radians(a)
        par.append(yaprak((x + 0.04 * math.cos(a), 0.05 - 0.13 * (i % 3), z + 0.04 * math.sin(a)), (math.cos(a), -0.12 + 0.12 * (i % 2), math.sin(a)),
                          (0.1, -1, 0.2), L, W, ucu, kivrim=kv, r=r, dip=0.45, omuz=0.55, kase=0.35))
    tepe = orgu("tepelik", *birlestir(par)[:2], YAPRAK(), birlestir(par)[2])
    # Ağız köşesi: yanağa kıvrılan obur gülümseme
    gul = pisir(t.boru("gulus", [(2.96, -0.60, 5.86), (3.12, -0.69, 5.87), (3.26, -0.75, 5.93), (3.40, -0.76, 6.06), (3.44, -0.74, 6.16)], 0.026, None,
                       yaricaplar=[0.5, 1, 1.2, 1, 0.3]), h("#b4461c"), DERI())
    return [et, kil, gaga, delik, tepe, gul] + goz


# Alt gaganın (çene) yakın kenarı; uzak kenar yukarıda kalır ki ağız açılınca içi görünsün
CENE_U = [0, 0.15, 0.45, 0.75, 0.92, 1.0]
CENE_X = [3.66, 3.15, 2.20, 1.25, 0.76, 0.60]
CENE_Z = [5.88, 5.78, 5.67, 5.61, 5.60, 5.62]
CENE_ACIK = [0.20, 0.30, 0.31, 0.22, 0.12, 0.0]
CENE_Y = [0.44, 0.42, 0.36, 0.29, 0.20, 0.0]


def alt_gaga():
    m = 60
    u = np.linspace(0, 1, m)
    X, Z, A, Y = (egri(CENE_U, d, u) for d in (CENE_X, CENE_Z, CENE_ACIK, CENE_Y))
    yakin = np.stack([X, -Y, Z], 1)
    uzak = np.stack([X, Y, Z + A], 1)
    # Ağız içi: iki kenar arasında sarkan zar
    v = np.linspace(0, 1, 25)
    ic, icr = [], []
    for i in range(m):
        S = yakin[i][None] * (1 - v)[:, None] + uzak[i][None] * v[:, None]
        S[:, 2] -= 0.55 * A[i] * np.sin(math.pi * v) ** 0.8
        ic.append(S)
        c = gecis(v, [(0, "#8e2440"), (0.35, "#b23350"), (0.75, "#e0566a"), (1, "#f58a80")])
        icr.append(karis(c, h("#6b1a38"), 0.75 * (1 - yumusak(u[i], 0.0, 0.30))))
    zar = yuzey("agiz_ici", ic, boyali("agiz", puruz=0.35, kaplama=0.4, sss=0.2, ao=0.35, kenar=0, leke=0.05, golge="#5a1535"),
                np.concatenate(icr), kapak=False, kapali=False)
    # Tombul dil
    w = np.linspace(0, 1, 40)
    f = np.linspace(0, 2 * math.pi, 28, endpoint=False)
    dilk = []
    for k in w:
        g = math.sqrt(max(0.0, 1 - (max(0, k - 0.6) / 0.4) ** 2)) * (0.7 + 0.3 * k) + 0.01
        cx, cz, ca = (np.interp(0.10 + 0.50 * k, u, q) for q in (X, Z, A))
        dilk.append(np.stack([np.full(28, cx), -0.05 + 0.20 * g * np.cos(f), cz + ca * 0.36 + 0.085 * g * np.sin(f) - 0.03 * g * np.exp(-(np.cos(f) / 0.25) ** 2) * (np.sin(f) > 0)], 1))
    dil = yuzey("dil", dilk, boyali("dil", puruz=0.3, kaplama=0.6, sss=0.35, ao=0.5, kenar=0, golge="#8a1f45"), h("#ff7f92"))
    # Kenar: tek parça U biçimli kalın dudak
    yol = np.concatenate([yakin, uzak[::-1][1:]])
    ka = np.concatenate([np.linspace(0.125, 0.085, m), np.linspace(0.085, 0.10, m)[1:]])
    T = np.gradient(yol, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9
    N = np.cross(T, [0, 0, 1.0])
    N /= np.linalg.norm(N, axis=1)[:, None] + 1e-9
    B = np.cross(N, T)
    f = np.linspace(0, 2 * math.pi, 24, endpoint=False)
    K = yol[:, None] + (N[:, None] * np.cos(f)[None, :, None] * 0.75 + B[:, None] * np.sin(f)[None, :, None] * 1.15) * ka[:, None, None]
    uu = np.concatenate([u, u[::-1][1:]])
    C = gecis(np.repeat(uu, 24), [(0, "#ffb634"), (0.35, "#ff9a28"), (0.7, "#ff7d28"), (0.92, "#ee5430"), (1, "#dc4034")])
    C = np.concatenate([C, C[:1], C[-1:]])
    dudak = yuzey("cene", K, GAGA(), C)
    # Eklem yuvarlağı: kafanın yanağının altında kalır, ağız açılınca boşluk göstermez
    eklem = pisir(t.kure("eklem", 0.26, (3.62, -0.30, 5.92), None, olcek=(1.05, 0.7, 0.95)), h("#ffb23a"), GAGA())
    return [zar, dil, dudak, eklem]


def kese():
    """Sarkık boğaz kesesi: üstü çeneye bağlı, altı torba gibi; üst kenarından büyür."""
    m, n = 100, 64
    u = np.linspace(0, 1, m)
    X = 3.86 - 2.98 * u
    ust = np.interp(X, CENE_X[::-1], CENE_Z[::-1]) + 0.04
    derin = egri([0, 0.08, 0.26, 0.48, 0.72, 0.9, 1.0], [0.42, 1.05, 1.50, 1.36, 0.80, 0.30, 0.05], u)
    en = egri([0, 0.08, 0.3, 0.6, 0.9, 1.0], [0.16, 0.42, 0.58, 0.46, 0.22, 0.05], u)
    f = np.linspace(0, 2 * math.pi, n, endpoint=False)
    ce, se = np.cos(f), np.sin(f)
    K, C = [], []
    for i in range(m):
        yuk = (1 - se) / 2                      # 0 üstte, 1 altta
        sis = np.sin(math.pi * np.clip(yuk, 0, 1) ** 0.62) ** 0.75 * 0.92 + 0.10
        # Üst kenardan inen esneme kırışıkları, altta kaybolur
        kir = sum(-g_ * np.exp(-((u[i] - k_ - e_ * yuk) / w_) ** 2) * yumusak(yuk, 0.0, 0.10) * yumusak(yuk, b_, b_ - 0.45)
                  for k_, e_, w_, g_, b_ in [(0.13, -0.05, 0.020, 0.030, 0.75), (0.24, -0.03, 0.026, 0.024, 0.95), (0.40, 0.02, 0.022, 0.028, 0.70), (0.53, 0.05, 0.028, 0.018, 0.90),
                                             (0.70, 0.08, 0.020, 0.020, 0.80)])
        bogum = 0.02 * np.sin(yuk * 20 + u[i] * 5) * yumusak(yuk, 0.6, 0.95)
        y = en[i] * np.sign(ce) * np.abs(ce) ** 0.6 * sis * (1 + kir * 2.2)
        z = ust[i] - derin[i] * yuk ** 0.92
        # Sola bakan yumuşak sarkma
        K.append(np.stack([X[i] + 0.10 * np.sin(math.pi * yuk) * (0.5 - u[i]) + bogum, y - kir * np.sign(-ce), z], 1))
        c = gecis(yuk, [(0, "#f2842a"), (0.25, "#ff9f3c"), (0.6, "#ffb455"), (0.85, "#ff9a4a"), (1, "#ee7440")])
        c = karis(c, h("#f0703a"), np.clip(-kir / 0.03, 0, 1) * 0.35)
        c = karis(c, h("#ff8a5e"), 0.35 * yumusak(u[i], 0.45, 0.0))
        C.append(c)
    C = np.concatenate(C)
    C = np.concatenate([C, C[:1], C[-1:]])
    return [yuzey("kese", K, boyali("kese", puruz=0.34, kaplama=0.45, sss=0.45, ao=0.35, kenar=0.08, leke=0.05, desen=2.5, golge="#b8482e"), C)]


def goz_kapagi():
    """Kapalı göz kapağı: yakın gözü tam örter; oyun üst kenarından aşağı açıp kapatır."""
    x, y, z, g = 3.40, -0.60, 6.66, 0.37
    o = t.kure("kapak", g * 1.06, (x, y - 0.03, z), None, dilim=72)

    def renk(P):
        d, e = (P[:, 0] - x) / g, (P[:, 2] - z) / g
        c = gecis(e, [(-1, "#f58a30"), (-0.5, "#ffa23e"), (0.3, "#ffb84e"), (1, "#ffcb6a")])
        c = karis(c, h("#e2672a"), 0.55 * np.exp(-((e - 0.52 + 0.30 * d ** 2) / 0.05) ** 2) * (np.abs(d) < 0.75))     # kat çizgisi
        return karis(c, h("#9a3d1e"), yumusak(np.hypot(d, e), 0.93, 1.0) * yumusak(e, -0.30, -0.55))                   # kirpik çizgisi
    return [pisir(o, renk, DERI())]


# ---------------------------------------------------------------- ahşap, altın, uzak manzara araçları
def AHSAP(eksen):
    """Boyalı ahşap; damar yönü eksen (0 x, 1 y, 2 z). Rengi "renk" özniteliğinden gelir."""
    ad = f"ahsap_boya{eksen}"
    m = bpy.data.materials.get(ad)
    if m:
        return m
    d = [9.0, 9.0, 9.0]
    d[eksen] = 0.55
    m = boyali(ad, puruz=0.62, kaplama=0.08, ao=0.85, ao_mes=0.22, kenar=0.45, leke=0.30, desen=0.9, golge="#4a2a3a", kabart=0.55, damar=d)
    return m


def ALTIN():
    return boyali("altin_boya", puruz=0.26, metal=0.35, kaplama=0.6, ao=0.7, ao_mes=0.15, kenar=0.5, leke=0.05, golge="#8a3d1a", isima=0.10)


def ISIMALI():
    """Uzak manzara: ışığı renklere pişirilmiş, kendinden parlak boya."""
    m = bpy.data.materials.get("isimali")
    if m:
        return m
    m = bpy.data.materials.new("isimali")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    c, e, a = n.new("ShaderNodeOutputMaterial"), n.new("ShaderNodeEmission"), n.new("ShaderNodeAttribute")
    a.attribute_name = "renk"
    l.new(a.outputs["Color"], e.inputs[0])
    l.new(e.outputs[0], c.inputs[0])
    return m


GUNES = np.array([-0.55, -0.62, 0.56])


def uzakta(o):
    """Uzak parça: ne gölge verir ne çevreyi boyar."""
    o.visible_diffuse = o.visible_shadow = False
    return o


def ek(x, z, y):
    """Ekran konumu (birim) -> y derinliğindeki dünya konumu."""
    k = (t.UZAKLIK + y) / t.UZAKLIK
    return np.stack(np.broadcast_arrays(np.asarray(x, float) * k, float(y), GOZ + (np.asarray(z, float) - GOZ) * k), -1)


def pisik_isik(o, acik, koyu, sis=0.0, sis_rengi="#bfe3ee", ust=None, kontrast=1.0):
    """Güneşi ve uzaklık sisini köşe renklerine işler."""
    m = o.data
    N = np.empty(len(m.vertices) * 3, np.float32)
    m.vertices.foreach_get("normal", N)
    k = N.reshape(-1, 3) @ GUNES
    r = lambda P: karis(karis(h(koyu) if isinstance(koyu, str) else koyu, h(acik) if isinstance(acik, str) else acik,
                              yumusak(k * kontrast, -0.45, 0.80)), h(sis_rengi), sis if ust is None else ust(P))
    boya_yaz(o, r)
    m.materials.clear()
    m.materials.append(ISIMALI())
    return uzakta(o)


def dondur(ad, profil, yer, mat, renk, n=64, bozukluk=None):
    """Tornada çevrilmiş biçim: profil [(yarıçap, z), ...] alttan üste. bozukluk(açı, z) -> yarıçap çarpanı."""
    f = np.linspace(0, 2 * math.pi, n, endpoint=False)
    K = []
    for r, z in profil:
        rr = r * (bozukluk(f, z) if bozukluk else 1.0)
        K.append(np.stack([yer[0] + rr * np.cos(f), yer[1] + rr * np.sin(f), np.full(n, yer[2] + z)], 1))
    return yuzey(ad, K, mat, renk)


def direk(ad, x, y, z0, z1, r, acik="#c98a4f", koyu="#8a5230", tohum=1, tepe=True):
    """Kalın iskele kazığı: dikey yarıklı ahşap, pahlı tepe, tepede yıl halkaları."""
    g = np.random.default_rng(tohum)
    fr = np.array([5, 9, 14, 23])
    fa = g.uniform(0, 6.28, 4)
    ge = np.array([0.022, 0.016, 0.012, 0.010])

    def yarik(f, z):
        q = f + 0.05 * np.sin(z * 2.2 + fa[0])
        return 1 + (np.sin(q[:, None] * fr + fa) * ge).sum(1) - 0.045 * np.clip(np.sin(q * 11 + fa[1]) - 0.75, 0, 1) * 4 * 0.5
    b = z1 - z0
    pr = [(r * 1.05, 0)] + [(r * (1.05 - 0.07 * k), b * k) for k in np.linspace(0.04, 0.93, 26)]
    if tepe:
        pr += [(r * 0.97, b - 0.10), (r * 0.945, b - 0.045), (r * 0.89, b - 0.008), (r * 0.84, b)] + [(r * q, b + 0.012 * (1 - q)) for q in np.linspace(0.8, 0.05, 16)]
    else:
        pr += [(r * 0.98, b)]

    def renk(P):
        d = np.hypot(P[:, 0] - x, P[:, 1] - y) / r
        yan = karis(h(koyu), h(acik), yumusak(d, 0.93, 1.05) * (0.55 + 0.45 * yumusak(P[:, 2], z0, z1)))
        halka = karis(h("#e2b276"), h("#b97a45"), 0.5 + 0.5 * np.sin(d * 42))
        halka = karis(halka, h("#a5683a"), yumusak(d, 0.74, 0.86))
        c = np.where((P[:, 2] > z1 - 0.02)[:, None], halka, yan)
        return karis(c, h("#4d6b52"), 0.55 * yumusak(P[:, 2], z0 + 0.35, z0) )
    return dondur(ad, pr, (x, y, z0), AHSAP(2), renk, n=110, bozukluk=yarik)


def tahta(ad, boy, yer, renk, eksen, tohum=0, pah=0.05, don=(0, 0, 0), bozuk=0.016):
    o = t.kutu(ad, boy, yer, None, pah=pah, bozuk=bozuk, tohum=tohum, don=don)
    g = np.random.default_rng(int(tohum * 1e6) % 2 ** 31 if isinstance(tohum, float) else tohum)
    o.data.materials.append(AHSAP(eksen))
    boya_yaz(o, h(renk) * g.uniform(0.80, 1.14) * np.array([1, g.uniform(0.95, 1.04), g.uniform(0.9, 1.05)]))
    return o


def altin_pati(ad, boy, yer, don=(0, 0, 0), renk="#ffbe32", kalinlik=0.05):
    return [pisir(p, h(renk), ALTIN()) for p in t.pati(ad, boy, yer, None, kalinlik, don)]


def yastik_pati(ad, boy, yer, renk="#ffbe32", mat=None, don=(0, 0, 0), kabar=0.28):
    """Tombul pati kabartması: beş yuvarlak yastık."""
    from mathutils import Euler
    D = Euler(don).to_matrix()
    par = []
    for i, (x, z, a, b, d) in enumerate([(0, -0.15, 0.30, 0.235, 0), (-0.335, 0.10, 0.115, 0.155, -0.35), (-0.125, 0.29, 0.12, 0.165, -0.1), (0.125, 0.29, 0.12, 0.165, 0.1), (0.335, 0.10, 0.115, 0.155, 0.35)]):
        o = t.kure(f"{ad}{i}", 1.0, tuple(Vector(yer) + D @ Vector((x * boy, 0, z * boy))), None, olcek=(a * boy, kabar * boy * (0.6 + a), b * boy), don=(don[0], don[1] + d, don[2]), dilim=36)
        par.append(pisir(o, h(renk), mat or ALTIN()))
    return par


# ---------------------------------------------------------------- arka
def gokyuzu():
    m, n = 90, 120
    Z, X = np.meshgrid(np.linspace(5.2, 12.6, m), np.linspace(-8, 8, n), indexing="ij")
    P = ek(X.ravel(), Z.ravel(), 420.0)
    z, x = Z.ravel(), X.ravel()
    c = gecis(z, [(5.2, "#bfe9ee"), (6.3, "#b9e6f0"), (6.9, "#8fd4f0"), (8.0, "#5cb6ea"), (9.6, "#3a95dc"), (12.6, "#2a74c4")])
    # Sol üstten gelen güneşin sıcak parıltısı
    par = np.exp(-(((x + 6.2) / 3.4) ** 2 + ((z - 12.0) / 3.2) ** 2))
    c = karis(c, h("#bfe8f2"), 0.95 * par ** 0.8)
    c = karis(c, h("#fff0bf"), 0.95 * par ** 2.2)
    aci = np.arctan2(z - 12.4, x + 6.6)
    isin = np.clip(np.sin(aci * 21) * 0.5 + np.sin(aci * 13 + 1) * 0.5, 0, 1) * yumusak(np.hypot(x + 6.6, z - 12.4), 10, 1.5)
    c = 1 - (1 - c) * (1 - h("#ffe9b0") * (0.16 * isin)[:, None])
    F = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(m - 1) for j in range(n - 1)]
    return uzakta(orgu("gok", P, F, ISIMALI(), c))


def bulut(ad, x, z, en, tohum, y=260.0, sis=0.0):
    """Tombul yaz bulutu; altı düz, üstü kabarık."""
    r = np.random.default_rng(tohum)
    k = (t.UZAKLIK + y) / t.UZAKLIK
    top = []
    say = 11
    for i in range(say):
        q = i / (say - 1) * 2 - 1
        b = en * (0.10 + 0.17 * (1 - q * q) ** 0.7) * r.uniform(0.8, 1.2)
        top.append(((q * en * 0.42, r.uniform(-0.1, 0.1) * en, b * 0.55), (b, b * 0.9, b * 0.86)))
    for i in range(30):
        q = r.uniform(-0.95, 0.95)
        b = en * r.uniform(0.045, 0.095) * (1.15 - 0.5 * abs(q))
        yk = en * (0.10 + 0.27 * (1 - q * q) ** 0.8) * r.uniform(0.35, 1.0)
        top.append(((q * en * 0.45, -en * r.uniform(0.08, 0.20), yk), (b, b, b)))
    o = kaynastir(ad, top, None, None, voksel=en / 110, yumusat=4)
    m = o.data
    P = np.empty(len(m.vertices) * 3, np.float32)
    m.vertices.foreach_get("co", P)
    P = P.reshape(-1, 3)
    alt = P[:, 2] < 0
    P[alt, 2] *= 0.25
    yuk = (P[:, 2] - P[:, 2].min()) / (P[:, 2].max() - P[:, 2].min())
    m.vertices.foreach_set("co", (P * k + ek(x, z, y)).astype(np.float32).ravel())
    m.update()
    N = np.empty(len(m.vertices) * 3, np.float32)
    m.vertices.foreach_get("normal", N)
    isi = N.reshape(-1, 3) @ GUNES
    c = gecis(isi * 0.8 + yuk * 0.45, [(-0.3, "#86addd"), (0.20, "#abc9ec"), (0.55, "#d5e4f6"), (0.85, "#f4f3f3"), (1.15, "#fff4e0")])
    c = karis(c, h("#a9dcf0"), np.clip(0.55 * (1 - yuk) ** 2 + sis, 0, 1))
    m.materials.append(ISIMALI())
    boya_yaz(o, c)
    return uzakta(o)


def deniz():
    m, n = 260, 200
    Z = GOZ - 0.02 - (GOZ - 0.02 - 1.2) * np.linspace(0, 1, m) ** 1.25
    d = 30 * (GOZ + 0.6) / (GOZ - Z) - 30          # z = -0.6 düzleminde o ekran yüksekliğine düşen derinlik
    X = np.linspace(-8.2, 8.2, n)
    V = np.stack([(X[None] * (30 + d[:, None]) / 30).ravel(), np.repeat(d, n), np.full(m * n, -0.6)], 1)
    z = np.repeat(Z, n)
    x = np.tile(X, m)
    c = gecis(z, [(1.6, "#23b9bf"), (2.6, "#129aae"), (3.8, "#0f83a4"), (5.0, "#1b86b4"), (5.8, "#48a9cb"), (6.2, "#9adbe6")])
    c = karis(c, h("#0c6c92"), 0.30 * np.exp(-((x + 2.1) / 2.6) ** 2) * yumusak(z, 5.9, 4.8))      # kralın arkası sakin ve koyu
    F = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(m - 1) for j in range(n - 1)]
    mat = bpy.data.materials.new("deniz")
    mat.use_nodes = True
    N, l = mat.node_tree.nodes, mat.node_tree.links
    N.clear()
    cik, b = N.new("ShaderNodeOutputMaterial"), N.new("ShaderNodeBsdfPrincipled")
    l.new(b.outputs[0], cik.inputs[0])
    oz = N.new("ShaderNodeAttribute")
    oz.attribute_name = "renk"
    ko = N.new("ShaderNodeTexCoord")
    ha = N.new("ShaderNodeMapping")
    ha.inputs["Scale"].default_value = (0.30, 0.62, 1)
    l.new(ko.outputs["Object"], ha.inputs[0])
    dal = N.new("ShaderNodeTexNoise")
    dal.inputs["Scale"].default_value, dal.inputs["Detail"].default_value, dal.inputs["Distortion"].default_value = 1.0, 3.0, 0.8
    l.new(ha.outputs[0], dal.inputs["Vector"])
    # Dalga sırtları açık, çukurlar koyu: iki yumuşak eşik
    def esik(a, bb):
        q = N.new("ShaderNodeMapRange")
        q.interpolation_type = "SMOOTHSTEP"
        q.inputs["From Min"].default_value, q.inputs["From Max"].default_value = a, bb
        l.new(dal.outputs[0], q.inputs[0])
        return q
    def kar(tur, k, a, renk):
        q = N.new("ShaderNodeMix")
        q.data_type, q.blend_type = "RGBA", tur
        carp = N.new("ShaderNodeMath")
        carp.operation = "MULTIPLY"
        carp.inputs[1].default_value = k
        l.new(a, carp.inputs[0])
        l.new(carp.outputs[0], q.inputs[0])
        q.inputs[7].default_value = (*h(renk), 1)
        return q
    s1 = kar("SCREEN", 0.42, esik(0.55, 0.66).outputs[0], "#58d6d8")
    l.new(oz.outputs["Color"], s1.inputs[6])
    s2 = kar("MULTIPLY", 0.40, esik(0.46, 0.34).outputs[0], "#3f7fb4")
    l.new(s1.outputs[2], s2.inputs[6])
    s3 = kar("SCREEN", 0.55, esik(0.675, 0.70).outputs[0], "#e6fffb")
    l.new(s2.outputs[2], s3.inputs[6])
    l.new(s3.outputs[2], b.inputs["Base Color"])
    l.new(s3.outputs[2], b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = 0.35
    b.inputs["Roughness"].default_value = 0.45
    b.inputs["Specular IOR Level"].default_value = 0.25
    return uzakta(orgu("deniz", V, F, mat, c))


def tepe(ad, x0, x1, taban, yuks, y, acik, koyu, sis, tohum):
    """Uzak kıyı: tombul ağaç öbekleriyle kaplı yumuşak tepe. yuks(x) -> ekran yüksekliği."""
    r = np.random.default_rng(tohum)
    k = (30 + y) / 30
    top = []
    for x in np.arange(x0, x1, 0.16):
        hh = yuks(x)
        if hh <= 0.02:
            continue
        for q in np.arange(0, hh, 0.13):
            b = r.uniform(0.10, 0.21)
            p = ek(x + r.uniform(-0.08, 0.08), taban + max(0, hh - q - b * 0.6), y - (q * 2.0) * k)
            top.append((tuple(p), b * k))
    o = kaynastir(ad, top, None, None, voksel=0.028 * k, yumusat=3)
    pisik_isik(o, acik, koyu, sis)
    P0 = GOZ + (taban - GOZ) * k
    return o


def fener_kulesi():
    """Ufukta, kayalık adacıkta kedi kulaklı deniz feneri."""
    y, x, z0 = 150.0, 0.42, 6.12
    k = (30 + y) / 30 * 0.86
    par = []
    S = lambda X, Z, dy=0: tuple(ek(x + X * 0.86, z0 + Z * 0.86, y + dy))
    kaya = kaynastir("kaya", [(S(-0.22, -0.02), (0.26 * k, 0.2 * k, 0.10 * k)), (S(0.20, -0.02), (0.30 * k, 0.2 * k, 0.09 * k)), (S(0.0, 0.03), (0.22 * k, 0.2 * k, 0.12 * k))],
                      None, None, voksel=0.02 * k, yumusat=2)
    par.append(pisik_isik(kaya, "#c7ab94", "#6f7f9c", 0.22))
    taban = ek(x, z0 + 0.06, y)
    n = 5
    for i in range(n):
        a0, a1 = i / n, (i + 1) / n
        r0, r1 = 0.155 - 0.055 * a0, 0.155 - 0.055 * a1
        o = dondur(f"kule{i}", [(r0 * k, a0 * 0.92 * k), (r1 * k, a1 * 0.92 * k)], taban, None, None, n=40)
        par.append(pisik_isik(o, "#fff3e0" if i % 2 else "#f4685a", "#a9b7d6" if i % 2 else "#a8506e", 0.20))
    for ad, pr, a, kk in [("balkon", [(0.05, 0.90), (0.15, 0.93), (0.15, 0.965), (0.05, 0.97)], "#fff0cf", "#9aa6cf"),
                          ("lamba", [(0.082, 0.96), (0.082, 1.13)], "#fff2a8", "#ffd45e"),
                          ("dam", [(0.02, 1.12), (0.135, 1.12), (0.125, 1.15), (0.06, 1.24), (0.005, 1.29)], "#8d5bd0", "#4c3a94")]:
        o = dondur(ad, [(r * k, z * k) for r, z in pr], taban, None, None, n=40)
        par.append(pisik_isik(o, a, kk, 0.12))
    for s in (-1, 1):
        o = dondur(f"kulak{s}", [(0.052 * k, 0), (0.03 * k, 0.07 * k), (0.004 * k, 0.12 * k)], ek(x + s * 0.082 * 0.86, z0 + 1.20 * 0.86, y - 1), None, None, n=16)
        par.append(pisik_isik(o, "#8d5bd0", "#4c3a94", 0.12))
    return par


def yelkenli(ad, x, z, b, y, yelken, golge, sis, pati=None):
    """Uzak yelkenli: tombul tekne, iki kabarık yelken."""
    k = (30 + y) / 30 * b
    M = ek(x, z, y)
    u = np.linspace(-1, 1, 25)
    f = np.linspace(0, math.pi, 14)
    K = []
    for q in u:
        g = max(0.02, (1 - abs(q) ** 2.6)) * 0.16
        ust = 0.02 + 0.10 * q ** 2
        K.append(np.stack([np.full(14, q * 0.46), -g * np.cos(f), ust - (0.05 + 0.17 * (1 - q * q) ** 0.5) * np.sin(f) ** 0.6], 1) * k + M)
    par = [pisik_isik(yuzey(ad + "_tekne", K, None, None, kapak=False), "#b8663c", "#5d3a5c", sis)]
    for no, (ux, uz, gx) in enumerate([(-0.02, 0.98, -0.40), (0.03, 0.74, 0.36)]):
        a, c = np.meshgrid(np.linspace(0, 1, 16), np.linspace(0, 1, 16), indexing="ij")
        X = ux + (gx * (1 - a)) * c
        Zz = 0.10 + a * uz + 0.05 * c * (1 - a)
        Y = -0.18 * np.sin(math.pi * c * 0.8) * np.sin(math.pi * (0.15 + 0.85 * a))
        V = np.stack([X.ravel(), Y.ravel(), Zz.ravel()], 1) * k + M
        F = [(i * 16 + j, i * 16 + j + 1, (i + 1) * 16 + j + 1, (i + 1) * 16 + j) for i in range(15) for j in range(15)]
        cc = karis(h(yelken), h(golge), yumusak(c.ravel(), 0.55, 0.0) * 0.7 + 0.25 * (1 - a.ravel()))
        par.append(uzakta(orgu(f"{ad}_y{no}", V, F, ISIMALI(), karis(cc, h("#bfe3ee"), sis))))
    dir_ = t.silindir(ad + "_direk", 0.018 * k, 1.05 * k, tuple(M + np.array([0, 0.01, 0.55]) * k), None, pah=0)
    par.append(pisik_isik(pisir(dir_), "#a8683f", "#5d3a5c", sis))
    return par


def saray():
    """Sağdaki tepede uzak kedi sarayı ve liman evleri."""
    y = 128.0
    k = (30 + y) / 30
    par = []

    def kule(ad, x, z, r, b, ay="#fff1da", ky="#8c7fb8", dam="#9a62e0", damk="#5a4cae", sis=0.24, kulak=True):
        yer = ek(x, z, y)
        ky = "#8c7fb8"
        par.append(pisik_isik(dondur(ad, [(r * k, 0), (r * k, b * k), (r * 1.18 * k, (b + 0.02) * k), (r * 1.18 * k, (b + 0.07) * k)], yer, None, None, n=32), ay, ky, sis))
        par.append(pisik_isik(dondur(ad + "d", [(r * 1.32 * k, (b + 0.06) * k), (r * 1.2 * k, (b + 0.11) * k), (r * 0.5 * k, (b + 0.10 + r * 1.5) * k), (0.004 * k, (b + 0.12 + r * 2.3) * k)],
                                        yer, None, None, n=32), dam, damk, sis))
        if kulak:
            for s in (-1, 1):
                par.append(pisik_isik(dondur(f"{ad}k{s}", [(r * 0.42 * k, 0), (r * 0.2 * k, r * 0.6 * k), (0.003 * k, r * 0.95 * k)], ek(x + s * r * 0.86, z + b + 0.10, y - r * k), None, None, n=14), dam, damk, sis))
        for j in range(max(1, int(b / 0.55))):
            o = t.kure(f"{ad}p{j}", r * 0.20 * k, tuple(ek(x - r * 0.10, z + b * 0.80 - j * 0.36, y - r * k)), None, olcek=(1, 0.3, 1.7), dilim=16)
            par.append(pisik_isik(pisir(o), "#ffcf6a", "#e09a52", 0))
        par.append(pisik_isik(pisir(t.kure(ad + "t", r * 0.20 * k, tuple(ek(x, z + b + 0.13 + r * 2.3, y)), None, dilim=16)), "#ffe08a", "#d9893a", 0))
    kule("s1", 4.72, 6.72, 0.17, 0.78)
    kule("s2", 5.18, 6.82, 0.22, 1.12)
    kule("s3", 5.66, 6.76, 0.17, 0.66)
    kule("s4", 4.95, 6.70, 0.25, 0.36, kulak=False)
    kule("s5", 5.44, 6.72, 0.24, 0.34, kulak=False)
    for i, (x, z, w, bb, d) in enumerate([(6.10, 6.62, 0.20, 0.20, "#f0785c"), (6.45, 6.78, 0.17, 0.26, "#e88a4c"), (6.85, 6.60, 0.21, 0.19, "#d9607a"), (5.72, 6.40, 0.16, 0.20, "#f0785c"),
                                          (3.92, 6.32, 0.18, 0.17, "#e88a4c"), (2.55, 6.24, 0.15, 0.14, "#d9607a")]):
        M = ek(x, z, y - 14)
        kk = (30 + y - 14) / 30
        o = pisir(t.kutu(f"ev{i}", (w * 1.5 * kk, w * kk, bb * kk), tuple(M + [0, 0, bb * kk / 2]), None, pah=0.01 * kk))
        par.append(pisik_isik(o, "#fff0d8", "#b3a3c6", 0.14, kontrast=1.3))
        c = t.cokgen(f"cati{i}", [(-w * 0.92 * kk, 0), (w * 0.92 * kk, 0), (0, w * 0.75 * kk)], w * 1.2 * kk, tuple(M + [0, 0, bb * kk * 0.96]), None, pah=0.015 * kk)
        par.append(pisik_isik(pisir(c), d, "#8a4a78", 0.12, kontrast=1.3))
        p = t.kure(f"cam{i}", w * 0.20 * kk, tuple(M + [0, -w * 0.5 * kk, bb * kk * 0.5]), None, olcek=(1, 0.3, 1.3), dilim=12)
        par.append(pisik_isik(pisir(p), "#ffd978", "#ffb84e", 0))
    return par


def iskele():
    """Ahşap iskele döşemesi: derinliğe uzanan kalın tahtalar, altın çiviler, uzak kenarda kiriş."""
    g = np.random.default_rng(17)
    par, civi = [], []
    x, no = -9.0, 0
    while x < 9.0:
        w = g.uniform(0.78, 1.02)
        kes = [-7.5, g.uniform(-3.8, -1.4), g.uniform(1.0, 2.8), 4.75]
        for a, b in zip(kes[:-1], kes[1:]):
            par.append(tahta(f"dos{no}", (w - 0.055, b - a - 0.05, 0.36), (x + w / 2, (a + b) / 2, DOSEME - 0.18 + g.uniform(-0.018, 0.018)),
                             ["#b97a48", "#a86a3e", "#c4875a", "#ad7550"][g.integers(4)], 1, tohum=float(g.random()), pah=0.06, bozuk=0.014))
            civi += [(x + w / 2 + s * w, yy) for s in (0.24, -0.24) for yy in (a + 0.22, b - 0.22)]
            no += 1
        x += w
    # Çivi başları: tek örgü
    f, q = np.linspace(0, 2 * math.pi, 14, endpoint=False), np.linspace(0, 1, 6)
    kub = np.stack([np.outer(np.cos(q * 1.5), np.cos(f)), np.outer(np.cos(q * 1.5), np.sin(f)), np.outer(np.sin(q * 1.5) * 0.5, np.ones(14))], -1).reshape(-1, 3) * 0.05
    kf = [(i * 14 + j, i * 14 + (j + 1) % 14, (i + 1) * 14 + (j + 1) % 14, (i + 1) * 14 + j) for i in range(5) for j in range(14)]
    V, F, C = birlestir([(kub + [a, b, DOSEME + 0.005], kf, np.tile(h("#8a5a40"), (len(kub), 1))) for a, b in civi])
    par.append(orgu("civiler", V, F, boyali("civi", puruz=0.6, ao=0, kenar=0.2), C))
    # Tahta aralarından deniz görünmesin: altta koyu düzlem
    par.append(orgu("alti", np.array([(-9.5, -8, 0.95), (9.5, -8, 0.95), (9.5, 4.8, 0.95), (-9.5, 4.8, 0.95), (-9.5, 4.86, 0.2), (9.5, 4.86, 0.2)]),
                    [(0, 1, 2, 3), (3, 2, 5, 4)], boyali("koyu", puruz=1, ao=0, kenar=0), h("#2c1a22")))
    par.append(tahta("kiris_arka", (19, 0.10, 0.80), (0, 4.93, DOSEME - 0.19), "#6d4026", 0, tohum=299, pah=0.02))
    # Uzak kenarda kalın kiriş
    for i in range(4):
        par.append(tahta(f"kiris{i}", (4.6, 0.34, 0.30), (-6.9 + i * 4.62, 4.72, DOSEME + 0.10), "#a06538", 0, tohum=300 + i, pah=0.08))
    return par


def kulube():
    """Solda balıkçı kulübesinin köşesi: kiremit kırmızısı tahta duvar, mor-krem çizgili tente, balık tabelası, fener."""
    par = []
    x1, y0, y1 = -5.42, 1.7, 4.55
    # Ön yüz ve sağ yan yüz: yatay tahtalar
    z, no = DOSEME, 0
    while z < 9.2:
        b = 0.52
        par.append(tahta(f"kon{no}", (4.6, 0.16, b - 0.035), (x1 - 2.3, y0, z + b / 2), ["#b8503a", "#a9452f", "#c25a42"][no % 3], 0, tohum=400 + no, pah=0.05))
        par.append(tahta(f"kyan{no}", (0.16, y1 - y0, b - 0.035), (x1, (y0 + y1) / 2, z + b / 2), ["#a9452f", "#b8503a", "#9f4030"][no % 3], 1, tohum=440 + no, pah=0.05))
        z += b
        no += 1
    par.append(orgu("kdolgu", np.array([(-9.5, y0 + 0.04, 1), (x1 - 0.04, y0 + 0.04, 1), (x1 - 0.04, y1, 1), (-9.5, y0 + 0.04, 9.4), (x1 - 0.04, y0 + 0.04, 9.4), (x1 - 0.04, y1, 9.4)]),
                    [(0, 1, 4, 3), (1, 2, 5, 4)], boyali("koyu", puruz=1, ao=0, kenar=0), h("#4a1d24")))
    for (xx, yy) in [(x1 + 0.02, y0 - 0.02), (x1 + 0.02, y1)]:
        par.append(tahta(f"kdirek{yy}", (0.30, 0.30, 8.0), (xx, yy, DOSEME + 4.0), "#f3dcb4", 2, tohum=470 + int(yy), pah=0.06))
    # Pencere: sıcak ışık, krem çerçeve, çiçekli saksılık
    u, v = np.meshgrid(np.linspace(-0.75, 0.75, 20), np.linspace(-0.9, 0.9, 20), indexing="ij")
    V = np.stack([-6.95 + u.ravel(), np.full(400, y0 - 0.11), 4.55 + v.ravel()], 1)
    par.append(orgu("kcam", V, [(i * 20 + j, (i + 1) * 20 + j, (i + 1) * 20 + j + 1, i * 20 + j + 1) for i in range(19) for j in range(19)], ISIMALI(),
                    gecis(np.hypot(u.ravel() - 0.2, v.ravel() + 0.3), [(0, "#ffe9a0"), (0.6, "#ffc558"), (1.2, "#e8823a")])))
    # Camdan bakan kedi: siluet
    par.append(pisir(t.cokgen("ksil", t.elips(0.34, 0.30, 0, 0.0), 0.02, (-6.72, y0 - 0.13, 3.98), None, pah=0.01), h("#5a3478"), boyali("koyu", puruz=1, ao=0, kenar=0)))
    for q in (-1, 1):
        par.append(pisir(t.cokgen(f"ksk{q}", [(-0.13, 0), (0.13, 0), (0.05 * q, 0.26)], 0.02, (-6.72 + q * 0.19, y0 - 0.13, 4.18), None, pah=0.01), h("#5a3478"), boyali("koyu", puruz=1, ao=0, kenar=0)))
        par.append(pisir(t.kure(f"ksg{q}", 0.045, (-6.72 + q * 0.13, y0 - 0.16, 4.03), None, dilim=12), h("#fff0a8"), ISIMALI()))
    # Pencere önü çiçeklik
    par.append(tahta("ciceklik", (1.9, 0.42, 0.34), (-6.95, y0 - 0.42, 3.22), "#f3dcb4", 0, tohum=481, pah=0.06))
    gg = np.random.default_rng(6)
    yp, cc = [], []
    for i in range(46):
        q = np.array([-6.95 + gg.uniform(-0.85, 0.85), y0 - 0.42 + gg.uniform(-0.25, 0.15), 3.38])
        yp.append(yaprak(q, (gg.uniform(-0.8, 0.8), gg.uniform(-0.9, 0.1), 0.9), (0, -1, 0.5), gg.uniform(0.22, 0.40), 0.15, lambda u, v: gecis(u, [(0, "#2f7a3a"), (1, "#8ccf4a")]), nu=10, nv=7, sark=0.9, r=gg))
    V, F, C = birlestir(yp)
    par.append(orgu("cicek_yap", V, F, YAPRAK(), C))
    for i in range(12):
        q = (-6.95 + -0.85 + 1.7 * i / 11, y0 - 0.60 + gg.uniform(-0.1, 0.1), 3.58 + gg.uniform(-0.12, 0.12))
        renk = ["#ff6f8d", "#ffd04a", "#c98af0"][i % 3]
        for j in range(5):
            a = 2 * math.pi * j / 5 + i
            par.append(pisir(t.kure(f"cic{i}{j}", 0.065, (q[0] + 0.07 * math.cos(a), q[1], q[2] + 0.07 * math.sin(a)), None, olcek=(1, 0.5, 1), dilim=12), h(renk), DERI()))
        par.append(pisir(t.kure(f"cicg{i}", 0.05, (q[0], q[1] - 0.04, q[2]), None, dilim=12), h("#fff0b0"), DERI()))
    for (bx, bz, dx, dz, e) in [(1.95, 0.24, 0, 0.98, 0), (1.95, 0.24, 0, -0.98, 0), (0.24, 2.1, -0.86, 0, 2), (0.24, 2.1, 0.86, 0, 2), (0.12, 1.8, 0, 0, 2), (1.6, 0.12, 0, 0.1, 0)]:
        par.append(tahta(f"cer{dx}{dz}", (bx, 0.18, bz), (-6.95 + dx, y0 - 0.20, 4.55 + dz), "#f6e2bd", e, tohum=480, pah=0.05))
    # Çizgili tente
    m, n = 26, 170
    u, v = np.meshgrid(np.linspace(0, 1, m), np.linspace(0, 1, n), indexing="ij")
    X = -9.0 + v * 4.10
    yer = 0.10 * np.abs(np.sin(v * math.pi * 11)) * yumusak(u, 0.80, 1.0)
    Y = y0 - 0.10 - 1.35 * u ** 0.9
    Z = 7.45 - 0.95 * u ** 1.25 - 0.30 * yumusak(u, 0.86, 1.0) - yer * 0 - 0.10 * np.abs(np.sin(v * math.pi * 11)) * yumusak(u, 0.9, 1.0)
    serit = (np.floor(v * 11).astype(int) % 2)
    C = np.where(serit[..., None] == 0, h("#6d35b4"), h("#fff0d2"))
    C = karis(C, h("#ffbd3a"), yumusak(u, 0.945, 0.95))
    V = np.stack([X, Y, Z], -1).reshape(-1, 3)
    F = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(m - 1) for j in range(n - 1)]
    te = orgu("tente", V, F, boyali("kumas", puruz=0.85, ao=0.5, ao_mes=0.4, kenar=0.1, leke=0.10, desen=2.5, golge="#5a2f86"), C.reshape(-1, 3))
    s = te.modifiers.new("kal", "SOLIDIFY")
    s.thickness = 0.05
    par.append(te)
    # Dam: sağa taşan saçak, üst üste binen mor-mavi kiremitler, krem alınlık
    g = np.random.default_rng(77)
    egim = math.radians(40)
    kir = boyali("kiremit", puruz=0.5, kaplama=0.25, ao=0.85, ao_mes=0.25, kenar=0.35, leke=0.12, golge="#2f2768")
    for i in range(11):
        for j in range(10):
            sx = -4.30 - 0.46 * i * math.cos(egim)
            o = t.kutu(f"kir{i}_{j}", (0.64, 0.45, 0.13), (sx - 0.16, y0 - 0.95 + (j + 0.5 * (i % 2)) * 0.46, 8.32 + 0.46 * i * math.sin(egim) + 0.34), None, pah=0.06, don=(0, egim + 0.10, 0))
            o.data.materials.append(kir)
            boya_yaz(o, h(["#6a4fc0", "#7a5cd0", "#5b46b0"][g.integers(3)]) * g.uniform(0.85, 1.15))
            par.append(o)
    al_ = (-4.30 - 5.0 * math.cos(egim) / 2, 8.32 + 5.0 * math.sin(egim) / 2)
    par.append(tahta("sacak", (5.1, 0.24, 0.46), (al_[0], y0 - 1.42, al_[1] - 0.02), "#f6dfb8", 0, tohum=491, don=(0, egim, 0), pah=0.10))
    ucgen = orgu("alinlik", np.array([(-9.5, y0 - 0.06, 9.1), (x1, y0 - 0.06, 9.1), (-9.5, y0 - 0.06, 12.6)]), [(0, 1, 2)], AHSAP(0), h("#8e3a2c"))
    par.append(ucgen)
    # Saçaktan sarkan kol, balık tabelası ve fener
    par.append(tahta("kol", (1.9, 0.16, 0.20), (-4.70, y0 - 0.25, 7.62), "#8a5230", 0, tohum=492, pah=0.05))
    for sx in (-4.42, -4.02):
        par += [pisir(z_, h("#ffbe32"), ALTIN()) for z_ in t.zincir(f"tz{sx}", (sx, y0 - 0.25, 7.55), (sx, y0 - 0.25, 7.18), 0.11, 0.018, None)]
    par += balik_tabela((-4.20, y0 - 0.25, 6.90))
    return par


def balik_tabela(yer):
    x, y, z = yer
    u = np.linspace(0, 1, 40)
    ust = [(-0.44 + 0.62 * q, 0.24 * math.sin(math.pi * min(1, q * 1.0)) ** 0.7) for q in u]
    alt = [(a, -b) for a, b in ust[::-1]]
    gov = ust[:-3] + [(0.25, 0.05), (0.46, 0.22), (0.40, 0.0), (0.46, -0.22), (0.25, -0.05)] + alt[3:]
    par = [pisir(t.cokgen("tabela", gov, 0.10, (x, y, z), None, pah=0.035), h("#ffb92e"), ALTIN())]
    par.append(pisir(t.kure("tgoz", 0.045, (x - 0.27, y - 0.09, z + 0.05), None, dilim=16), h("#5a2f6a"), DERI()))
    for i in range(3):
        a = np.linspace(-1.0, 1.0, 7)
        par.append(pisir(t.boru(f"tpul{i}", [(x - 0.10 + 0.13 * i + 0.05 * math.cos(q), y - 0.09, z + 0.13 * math.sin(q)) for q in a], 0.014, None), h("#c9761c"), ALTIN()))
    return par


def sag_direk():
    """Sağ kenarda (tablette görünür) mor flamalı iskele direği, asılı fener ve kısa babalar."""
    par = [direk("sd", 7.05, 2.2, 1.1, 8.6, 0.30, "#b97d48", "#7a4a2e", 71), direk("sd2", 5.95, 4.2, 1.0, 2.35, 0.26, "#b97d48", "#7a4a2e", 72)]
    a = np.linspace(0, 2 * math.pi * 4, 200)
    par.append(halat("sd_ip", np.stack([7.05 + 0.37 * np.cos(a), 2.2 + 0.37 * np.sin(a), 4.7 + 0.5 * a / a[-1]], 1), 0.075))
    par.append(tahta("sd_kol", (1.5, 0.18, 0.20), (6.45, 2.0, 7.2), "#8a5230", 0, tohum=73, pah=0.06))
    par.append(pisir(t.kure("sd_top", 0.27, (7.05, 2.2, 8.75), None), h("#ffbe32"), ALTIN()))
    # Fener
    fx, fy, fz = 6.08, 2.0, 6.25
    par += [pisir(z_, h("#ffbe32"), ALTIN()) for z_ in t.zincir("sf", (fx, fy, 7.1), (fx, fy, 6.75), 0.12, 0.02, None)]
    par.append(dondur("sf_dam", [(0.03, 0.55), (0.10, 0.50), (0.16, 0.42), (0.30, 0.32), (0.33, 0.27), (0.02, 0.27)][::-1], (fx, fy, fz), ALTIN(), h("#ffb92e")))
    par.append(dondur("sf_alt", [(0.02, -0.36), (0.26, -0.36), (0.30, -0.31), (0.26, -0.25), (0.02, -0.25)], (fx, fy, fz), ALTIN(), h("#ffb92e")))
    par.append(orgu("sf_cam", *(lambda k: (k[0] * [0.21, 0.21, 0.29] + [fx, fy, fz], k[1]))(_kure_kalip(16, 24)), ISIMALI(), h("#ffe08a")))
    for i in range(5):
        q = 2 * math.pi * (i + 0.3) / 5
        par.append(pisir(t.silindir(f"sf_t{i}", 0.022, 0.58, (fx + 0.25 * math.cos(q), fy + 0.25 * math.sin(q), fz), None, pah=0), h("#ffb92e"), ALTIN()))
    return par


def flamalar():
    """Uzun telefonda görünen üst boşluğa mor-altın üçgen bayraklar (y 800'ün üstü)."""
    par = []
    P0, P1, P2 = np.array([-4.62, 0.1, 8.62]), np.array([0.8, 0.8, 7.75]), np.array([7.9, 1.2, 11.6])
    s = np.linspace(0, 1, 120)[:, None]
    Y = (1 - s) ** 2 * P0 + 2 * s * (1 - s) * P1 + s * s * P2
    par.append(halat("flama_ip", Y, 0.050, "#e2b06a"))
    renkler = ["#7a3cc4", "#ffbf3c", "#e8504a", "#fff0d2", "#2fa9b8"]
    for i, q in enumerate(np.linspace(0.05, 0.95, 13)):
        M = (1 - q) ** 2 * P0 + 2 * q * (1 - q) * P1 + q * q * P2
        T = 2 * (1 - q) * (P1 - P0) + 2 * q * (P2 - P1)
        aci = math.atan2(T[2], T[0]) * 0.6
        a, b = np.meshgrid(np.linspace(0, 1, 18), np.linspace(-1, 1, 16), indexing="ij")
        w = 0.36 * (1 - a) + 0.015
        X = b * w
        Z = -a * 0.78 - 0.05
        Yy = -0.10 * np.sin(a * 2.6 + i) * (0.4 + a) - 0.05 * np.sin(b * 2 + i * 2)
        V = np.stack([M[0] + X * math.cos(aci) - Z * math.sin(aci) * 0.4, M[1] + Yy, M[2] + X * math.sin(aci) + Z], -1).reshape(-1, 3)
        F = [(r * 16 + c, r * 16 + c + 1, (r + 1) * 16 + c + 1, (r + 1) * 16 + c) for r in range(17) for c in range(15)]
        kenar = np.maximum(np.abs(b), yumusak(a, 0.80, 0.95))
        C = karis(np.tile(h(renkler[i % 5]), (V.shape[0], 1)), h("#ffd05a" if i % 5 != 1 else "#7a3cc4"), yumusak(kenar.ravel(), 0.74, 0.80))
        o = orgu(f"flama{i}", V, F, boyali("kumas", puruz=0.85, ao=0.5, ao_mes=0.4, kenar=0.1, leke=0.10, desen=2.5, golge="#5a2f86"), C)
        k = o.modifiers.new("kal", "SOLIDIFY")
        k.thickness = 0.03
        par.append(o)
        if i % 5 in (0, 2):
            par += altin_pati(f"fpat{i}", 0.30, (M[0] + 0.10 * math.sin(aci), M[1] - 0.17, M[2] - 0.32), renk="#ffcf52", kalinlik=0.02)
    return par


def samandira(ad, x, z, b, renk, egik):
    """Denizde yan yatmış tombul şamandıra: kuşaklı top gövde, tepesinde altın halka."""
    y = 30 * (GOZ + 0.6) / (GOZ - z) - 30
    k = (30 + y) / 30 * b
    M = ek(x, z, y)
    q = np.linspace(-0.9, math.pi / 2, 22)
    pr = [(0.34 * math.cos(a) * k + 1e-3, (0.30 * math.sin(a) + 0.12) * k) for a in q[:-2]] + [(0.075 * k, 0.44 * k), (0.065 * k, 0.60 * k), (0.02 * k, 0.62 * k)]
    o = dondur(ad, pr, (0, 0, 0), None, None, n=48)
    boya_yaz(o, lambda P: np.where((np.abs(P[:, 2] / k - 0.15) < 0.06)[:, None], h("#fff2da"), np.where((P[:, 2] / k > 0.425)[:, None], h("#ffc03a"), h(renk))))
    o.data.materials.append(GAGA())
    o.rotation_euler = (0.1, egik, 0)
    o.location = M
    hl = t.halka(ad + "_h", 0.075 * k, 0.022 * k, (0, 0, 0), None, don=(math.radians(90), 0, 0))
    hl.location = M + np.array([math.sin(egik) * 0.68, 0, math.cos(egik) * 0.68]) * k
    return [pisir(o), pisir(hl, h("#ffc03a"), ALTIN())]


def arka():
    par = [gokyuzu(), deniz()]
    bas = [time.time()]

    def sure(ad):
        print(f"  {ad} {time.time() - bas[0]:.1f}", flush=True)
        bas[0] = time.time()
    par += [bulut("b1", 3.4, 8.55, 3.4, 3), bulut("b2", -3.2, 9.6, 3.0, 5), bulut("b3", 6.0, 10.6, 3.6, 8), bulut("b4", -2.6, 7.25, 1.9, 12, y=330, sis=0.25),
            bulut("b5", 1.6, 6.85, 1.5, 14, y=340, sis=0.35), bulut("b6", 0.6, 11.2, 2.2, 17), bulut("b7", -5.4, 6.95, 1.6, 19, y=330, sis=0.25)]
    par.append(tepe("tepe_uzak", -7.6, 1.6, 6.14, lambda x: 0.34 * np.exp(-((x + 5.0) / 1.7) ** 2) + 0.17 * np.exp(-((x + 1.6) / 1.3) ** 2), 240.0, "#8fc7b8", "#5f97b4", 0.40, 5))
    par.append(tepe("tepe_yakin", 1.7, 8.2, 6.08, lambda x: 0.98 * yumusak(x, 2.0, 7.2) + 0.12 * np.sin(x * 2.6) * yumusak(x, 2.2, 3.4) + 0.10, 150.0, "#9fca74", "#3c8a92", 0.24, 6))
    sure("bulut-tepe")
    par += saray() + fener_kulesi()
    sure("saray")
    par += yelkenli("ye1", -0.62, 6.02, 0.70, 120.0, "#fff4e0", "#c9b6dc", 0.08)
    par += yelkenli("ye2", 1.70, 6.05, 0.44, 150.0, "#ffb0a0", "#c9708e", 0.15)
    par += yelkenli("ye3", -3.55, 6.12, 0.34, 180.0, "#fff4e0", "#b6b6dc", 0.28)
    par += samandira("sam1", 1.55, 2.95, 0.72, "#ee4b3c", 0.22) + samandira("sam2", 0.55, 4.35, 0.50, "#ffb52e", -0.18)
    par += iskele()
    sure("iskele")
    par += kulube()
    sure("kulube")
    par += flamalar() + sag_direk()
    sure("flama")
    return par


# ---------------------------------------------------------------- baba, simit, kazık
def baba():
    """Kralın yanındaki iskele babası: halat sarılı kalın kazık, kedi kulaklı altın kapak."""
    x, y = -4.22, 0.0
    par = [direk("baba", x, y, 1.18, 3.02, 0.40, tohum=31)]
    kapak = dondur("baba_kapak", [(0.40, -0.02), (0.47, 0.0), (0.49, 0.06), (0.48, 0.13), (0.42, 0.19), (0.30, 0.235), (0.14, 0.26), (0.02, 0.265)], (x, y, 2.90), ALTIN(), h("#ffbe32"))
    s = kapak.modifiers.new("bol", "SUBSURF")
    s.levels = s.render_levels = 2
    par.append(kapak)
    for q in (-1, 1):
        k = t.cokgen(f"bkulak{q}", [(-0.13, 0), (0.13, 0), (0.07 * -q * 0 + 0.0, 0.20)], 0.07, (x + q * 0.24, y - 0.10, 3.06), None, pah=0.035, don=(0, q * 0.35, 0))
        par.append(pisir(k, h("#ffbe32"), ALTIN()))
    par.append(pisir(t.halka("bbilezik", 0.41, 0.045, (x, y, 1.62), None), h("#ffb52a"), ALTIN()))
    # Beş sarım halat, düğümü ve can simidine giden ucu
    f = np.linspace(0, 2 * math.pi * 4.6, 260)
    sar = np.stack([x + 0.455 * np.cos(f), y + 0.455 * np.sin(f), 1.98 + 0.60 * f / f[-1] + 0.03 * np.sin(f)], 1)
    par.append(halat("bsarim", sar, 0.085))
    dug = np.array([(x + 0.10, y - 0.50, 2.62), (x + 0.28, y - 0.60, 2.50), (x + 0.42, y - 0.52, 2.30), (x + 0.40, y - 0.58, 2.12), (x + 0.22, y - 0.62, 2.14), (x + 0.18, y - 0.60, 2.34),
                    (x + 0.34, y - 0.52, 2.46), (x + 0.62, y - 0.36, 2.36), (x + 0.98, y - 0.2, 2.22), (x + 1.35, y - 0.1, 2.30)])
    par.append(halat("bdugum", egri(np.linspace(0, 1, len(dug)), dug, np.linspace(0, 1, 160)), 0.075))
    uc = np.array([(x - 0.10, y - 0.52, 2.02), (x - 0.18, y - 0.60, 1.78), (x - 0.10, y - 0.62, 1.50), (x - 0.24, y - 0.72, 1.30), (x - 0.02, y - 0.95, 1.27), (x + 0.30, y - 0.92, 1.27)])
    par.append(halat("buc", egri(np.linspace(0, 1, len(uc)), uc, np.linspace(0, 1, 120)), 0.075))
    return par


SIM = (-2.10, 0.0, 2.46)
SIM_R, SIM_K, SIM_EGIM = 1.55, 0.43, math.radians(-7)


def _simit_parca(on):
    """Can simidi. on True ise yalnız öne bakan yarısı; arka katman bütün halkadır, dikiş yeri görünmez."""
    def yerlestir(P):
        c, s = math.cos(SIM_EGIM), math.sin(SIM_EGIM)
        return np.stack([P[:, 0] + SIM[0], P[:, 1] * c + P[:, 2] * s + SIM[1], -P[:, 1] * s + P[:, 2] * c + SIM[2]], 1)
    n = 300 if on else 600
    A = np.linspace(-math.pi, 0, n) if on else np.linspace(0, 2 * math.pi, n, endpoint=False)
    f = np.linspace(0, 2 * math.pi, 56, endpoint=False)
    K, C = [], []
    for a in A:
        # Sekiz dilim; dikişlerde hafif boğum
        q = (a / (math.pi / 4) + 0.5) % 2
        dik = min(q % 1, 1 - q % 1)
        r = SIM_K * (1 - 0.035 * math.exp(-(dik / 0.035) ** 2))
        d = SIM_R + r * np.cos(f)
        K.append(yerlestir(np.stack([d * math.cos(a), d * math.sin(a), r * 0.98 * np.sin(f)], 1)))
        kir = q < 1
        c = np.tile(h("#e6362f") if not kir else h("#f3e3cb"), (56, 1))
        C.append(karis(c, h("#ffb52e"), 1.0 if dik < 0.028 else 0.0))
    if on:
        C = C + [C[0][:1], C[-1][:1]]
        g = yuzey("simit_o", K, None, np.concatenate(C))
    else:
        K.append(K[0])
        C.append(C[0])
        g = yuzey("simit_a", K, None, np.concatenate(C), kapak=False)
    g.data.materials.append(boyali("vinil", puruz=0.28, kaplama=0.7, sss=0.12, ao=0.55, ao_mes=0.3, kenar=0.05, leke=0.04, desen=2, golge="#7a3560"))
    par = [g]
    # Çevresindeki tutamak halatı: altın kelepçeler arasında sarkar
    kel = [k * math.pi / 2 + math.pi / 4 for k in range(-2, 2)]
    P = []
    aa = np.linspace(-math.pi, 0, 200) if on else np.linspace(0, 2 * math.pi, 400)
    for a in aa:
        w = (a - math.pi / 4) / (math.pi / 2) % 1
        sark = math.sin(math.pi * w)
        fi = -0.12 - 0.62 * sark
        d = SIM_R + (SIM_K + 0.055) * math.cos(fi)
        P.append((d * math.cos(a), d * math.sin(a), (SIM_K + 0.055) * math.sin(fi) * 0.98))
    par.append(halat("simit_ip" + ("o" if on else "a"), yerlestir(np.array(P)), 0.052, "#e6b36a"))
    for a in kel:
        if on and math.sin(a) > 0:
            continue
        q = np.linspace(0, 2 * math.pi, 48, endpoint=False)
        KK = []
        for da, kk in [(-0.075, 0.012), (-0.07, 0.035), (-0.045, 0.045), (0.045, 0.045), (0.07, 0.035), (0.075, 0.012)]:
            d = SIM_R + (SIM_K + kk) * np.cos(q)
            KK.append(yerlestir(np.stack([d * math.cos(a + da), d * math.sin(a + da), (SIM_K + kk) * 0.98 * np.sin(q)], 1)))
        o = yuzey(f"kelepce{a:.1f}{on}", KK, ALTIN(), h("#ffbe32"), kapak=False)
        par.append(o)
    # Önde altın pati
    par += yastik_pati("simit_pati" + ("o" if on else "a"), 0.58, (SIM[0], -(SIM_R + SIM_K) + 0.03, 2.27), don=(SIM_EGIM * 0.6, 0, 0))
    return par


def simit_arka(): return _simit_parca(False)
def simit_on(): return _simit_parca(True)


def kazik():
    """Pelikanın durduğu kazık öbeği: ortada kalın kazık, iki yanda kısalar, hepsini saran halat ve altın kuşak."""
    par = [direk("kazik_a", 4.62, 0.30, 1.18, 2.02, 0.42, "#b97d48", "#7a4a2e", 42), direk("kazik_o", 4.0, 0.05, 1.18, 2.36, 0.80, tohum=41),
           direk("kazik_b", 3.14, -0.10, 1.18, 1.92, 0.36, "#c08450", "#7e4c2e", 43), direk("kazik_c", 4.80, -0.28, 1.18, 1.74, 0.34, "#c08450", "#7e4c2e", 44)]
    # Halat: üç kazığın dışından dolanır
    def dis(a, pay):
        en = 0
        d = np.array([math.cos(a), math.sin(a)])
        for (cx, cy, r) in [(4.62, 0.30, 0.42), (4.0, 0.05, 0.80), (3.14, -0.10, 0.36), (4.80, -0.28, 0.34)]:
            m = np.array([cx - 3.95, cy])
            b = m.dot(d)
            q = b * b - m.dot(m) + (r + pay) ** 2
            if q > 0:
                en = max(en, b + math.sqrt(q))
        return en
    f = np.linspace(0, 2 * math.pi * 3, 420)
    R = np.array([dis(a, 0.07) for a in f])
    R = np.convolve(np.concatenate([R[-20:], R, R[:20]]), np.ones(21) / 21, "same")[20:-20] + 0.02
    par.append(halat("kazik_ip", np.stack([3.95 + R * np.cos(f), R * np.sin(f), 1.44 + 0.30 * f / f[-1] + 0.02 * np.sin(3 * f)], 1), 0.075))
    par.append(pisir(t.halka("kazik_kusak", 0.795, 0.05, (4.0, 0.05, 2.12), None, olcek=(1, 1, 1.5)), h("#ffb52a"), ALTIN()))
    # Halatın üstünde mor mineli altın pati madalyonu
    mx, my, mz = 3.90, -1.02, 1.60
    par.append(pisir(t.kure("mad_mine", 0.215, (mx, my, mz), None, olcek=(1, 0.22, 1)), h("#7b35c9"), GAGA()))
    par.append(pisir(t.halka("mad_cerceve", 0.215, 0.042, (mx, my, mz), None, don=(math.radians(90), 0, 0)), h("#ffbe32"), ALTIN()))
    par += yastik_pati("mad_pati", 0.27, (mx, my - 0.045, mz - 0.01), renk="#ffcb45")
    return par


# ---------------------------------------------------------------- ön plan
def balik3b(ad, yer, boy, don, acik, koyu, karin):
    """Tahtadaki mavi balığın tombul kardeşi."""
    from mathutils import Euler, Matrix
    M = np.array((Matrix.Translation(yer) @ Euler(don).to_matrix().to_4x4() @ Matrix.Scale(boy, 4)))
    ko = lambda P: P @ M[:3, :3].T + M[:3, 3]
    m, n = 44, 36
    u = np.linspace(0, 1, m)
    f = np.linspace(0, 2 * math.pi, n, endpoint=False)
    B = 0.27 * np.sin(math.pi * np.clip(u * 0.93 + 0.035, 0, 1)) ** 0.62 * (1 - 0.35 * u) + 0.01
    K, C = [], []
    for i in range(m):
        K.append(ko(np.stack([np.full(n, -0.5 + 0.80 * u[i]), 0.62 * B[i] * np.cos(f), B[i] * np.sin(f)], 1)))
        c = karis(karis(h(koyu), h(acik), yumusak(-np.sin(f), -1.1, 0.0)), h(karin), yumusak(-np.sin(f), 0.40, 0.95))
        pul = 0.5 + 0.5 * np.sin(u[i] * 40 + (np.round(f * 4) % 2) * math.pi)
        C.append(c * (1 - 0.10 * pul * yumusak(u[i], 0.25, 0.4))[:, None] if np.ndim(pul) else c)
    C = np.concatenate(C)
    par = [yuzey(ad, K, GAGA(), np.concatenate([C, C[:1], C[-1:]]))]
    ylp = []
    for a, L, W, x0, z0 in [(0.65, 0.34, 0.24, 0.24, 0.03), (-0.65, 0.34, 0.24, 0.24, -0.03), (1.2, 0.26, 0.34, -0.12, 0.20), (0.9, 0.24, 0.26, 0.06, 0.16)]:
        v, F, c = yaprak((x0, 0, z0), (math.cos(a), 0, math.sin(a)), (0, -1, 0.05), L, W, lambda q, w: karis(h(koyu), h(acik), 0.5 + 0.5 * np.cos(w * 9)), kase=0.1, dip=0.5, nu=14, nv=11)
        ylp.append((ko(v), F, c))
    V, F, c = birlestir(ylp)
    par.append(orgu(ad + "_yuzgec", V, F, YAPRAK(), c))
    for s in (-1, 1):
        for r, dy, renk in [(0.072, 0, "#fdfdff"), (0.040, 0.045, "#2a1c40"), (0.013, 0.078, "#ffffff")]:
            q = ko(np.array([[-0.33 - (0.012 if r < 0.05 else 0) - (0.012 if r < 0.02 else 0), s * (0.115 + dy), 0.065 + (0.02 if r < 0.02 else 0)]]))[0]
            par.append(pisir(t.kure(f"{ad}g{s}{r}", r * boy, tuple(q), None, dilim=20), h(renk), boyali("goz_aki", puruz=0.18, kaplama=0.6, sss=0.1, ao=0.35, ao_mes=0.15, kenar=0, leke=0.0, golge="#8f8fc0")))
    return par


def sepet(yer, r0, r1, b):
    """Örgü sepet: üst üste halkalar bir içeri bir dışarı dolanır."""
    x, y, z = yer
    par = []
    sira = 11
    mat = boyali("hasir", puruz=0.6, kaplama=0.15, ao=0.9, ao_mes=0.12, kenar=0.35, leke=0.16, desen=7, golge="#5a2a2a")
    f = np.linspace(0, 2 * math.pi, 200, endpoint=False)
    for i in range(sira):
        k = i / (sira - 1)
        r = r0 + (r1 - r0) * math.sin(k * math.pi / 2)
        R = r + 0.035 * np.sin(f * 14 + math.pi * i)
        g = np.linspace(0, 2 * math.pi, 14, endpoint=False)
        K = [np.stack([x + (R + 0.036 * math.cos(q)) * np.cos(f), y + (R + 0.036 * math.cos(q)) * np.sin(f), np.full(200, z + 0.05 + k * b + 0.062 * math.sin(q))], 1) for q in g]
        K = np.array(K + K[:1])
        o = yuzey(f"hasir{i}", K, mat, h("#d99a4e") * (0.88 + 0.2 * (i % 2)), kapak=False)
        par.append(o)
    for i in range(28):
        a = 2 * math.pi * (i + 0.25) / 28
        yol = [(x + (r0 + (r1 - r0) * math.sin(k * math.pi / 2)) * math.cos(a), y + (r0 + (r1 - r0) * math.sin(k * math.pi / 2)) * math.sin(a), z + k * b) for k in np.linspace(0, 1.05, 7)]
        par.append(pisir(t.boru(f"cubuk{i}", yol, 0.032, None), h("#b8763a"), mat))
    a = np.linspace(0, 2 * math.pi, 160)
    par.append(halat("sepet_agiz", np.stack([x + (r1 + 0.02) * np.cos(a), y + (r1 + 0.02) * np.sin(a), np.full(160, z + b + 0.10)], 1), 0.085, "#e0a458"))
    return par


def on():
    par = []
    y = -5.0                        # ekranda 1,2 kat büyük görünür; döşeme burada y = 20'ye düşer
    bx = -4.40
    par += sepet((bx, y, DOSEME), 0.44, 0.60, 0.72)
    ic = pisir(t.silindir("sepet_ic", 0.52, 0.06, (bx, y, DOSEME + 0.60), None), h("#6a3a2a"), AHSAP(0))
    par.append(ic)
    mavi, tur, pem = ("#4fc0f5", "#1667b8", "#d8f4ff"), ("#ffa23c", "#d8541e", "#ffe3a8"), ("#ff8f8f", "#c8456a", "#ffe0d8")
    par += balik3b("bal3", (bx + 0.02, y + 0.26, DOSEME + 1.02), 0.98, (0, math.radians(88), math.radians(10)), *pem)
    par += balik3b("bal1", (bx + 0.24, y - 0.12, DOSEME + 0.92), 1.00, (0, math.radians(112), math.radians(-12)), *mavi)
    par += balik3b("bal2", (bx - 0.24, y - 0.06, DOSEME + 0.90), 0.94, (0, math.radians(66), math.radians(12)), *tur)
    # Sağ köşe: halat kangalı, ağ, mantarlar, cam şamandıra
    kx, ky = 4.50, -4.9
    f = np.linspace(0, 2 * math.pi * 7.5, 900)
    R = 0.74 - 0.05 * np.floor(f / (2 * math.pi) / 3) + 0.03 * np.sin(f * 0.37)
    par.append(halat("kangal", np.stack([kx + R * np.cos(f), ky + R * 0.92 * np.sin(f), DOSEME + 0.09 + 0.62 * (f / f[-1]) ** 1.0 * 1.0 + 0.012 * np.sin(f * 3)], 1), 0.092, "#d79c54"))
    return par + ag(kx, ky)


def ag(kx, ky):
    """Kangalın üstünden sarkan balık ağı, mantar yüzgeçler ve halatla örülü cam top."""
    par = []
    mat = boyali("ag_ipi", puruz=0.8, ao=0.6, ao_mes=0.08, kenar=0.1, leke=0.1, golge="#3f2f5a")

    def yuz(u, v):
        x = kx + 0.02 + 2.6 * u
        yy = ky - 0.95 + 1.5 * v
        tepe_ = 0.86 * np.exp(-(((x - kx - 0.45) / 0.85) ** 2 + ((yy - ky - 0.1) / 0.75) ** 2) * 0.9)
        z = DOSEME + 0.05 + tepe_ + 0.04 * np.sin(u * 13 + v * 5) + 0.03 * np.sin(v * 17)
        return x + 0.08 * np.sin(v * 6), yy, z
    c = bpy.data.curves.new("ag", "CURVE")
    c.dimensions, c.bevel_depth, c.bevel_resolution = "3D", 0.018, 2
    s = np.linspace(0, 1, 90)
    for i in range(-12, 24):
        for yon in (1, -1):
            u = i / 12 + s * 0.62 if yon == 1 else i / 12 + 0.62 - s * 0.62
            v = s
            k = (u >= 0) & (u <= 1)
            if k.sum() < 3:
                continue
            X, Y, Z = yuz(u[k], v[k])
            sp = c.splines.new("POLY")
            sp.points.add(int(k.sum()) - 1)
            sp.points.foreach_set("co", np.stack([X, Y, Z, np.ones(k.sum())], 1).astype(np.float32).ravel())
    o = bpy.data.objects.new("ag", c)
    bpy.context.scene.collection.objects.link(o)
    par.append(pisir(o, h("#e9d2a2"), mat))
    u = np.linspace(0, 1, 200)
    X, Y, Z = yuz(u, np.zeros(200))
    par.append(halat("ag_kenar", np.stack([X, Y, Z + 0.02], 1), 0.045, "#c98d4c"))
    for i, q in enumerate(np.linspace(0.04, 0.95, 7)):
        X, Y, Z = yuz(np.array([q, q + 0.02]), np.zeros(2))
        aci = math.atan2(Z[1] - Z[0], X[1] - X[0])
        m = t.kure(f"mantar{i}", 0.125, (X[0], Y[0] - 0.03, Z[0] + 0.05), None, olcek=(1.05, 0.9, 0.9), don=(0, -aci, 0), dilim=32)
        par.append(pisir(m, h("#ee4b3c" if i % 2 == 0 else "#fff0d8"), GAGA()))
    # Cam top
    cx, cy, cz, r = kx - 0.16, ky - 0.05, DOSEME + 0.92, 0.38
    cam = pisir(t.kure("camtop", r, (cx, cy, cz), None), lambda P: gecis((P[:, 2] - cz) / r, [(-1, "#0f7f86"), (-0.2, "#1fb3ab"), (0.6, "#6ee6cf"), (1, "#c4ffe8")]),
                boyali("cam", puruz=0.08, kaplama=1.0, sss=0.3, ao=0.2, kenar=0, leke=0.05, golge="#0c5a70", isima=0.10))
    par.append(cam)
    a = np.linspace(0, 2 * math.pi, 80)
    for i, (rx, rz) in enumerate([(0.3, 0.2), (-0.5, 0.9), (0.9, -0.7), (1.45, 0.3)]):
        from mathutils import Euler
        E = np.array(Euler((rx, rz, 0)).to_matrix())
        H = np.stack([np.cos(a), np.sin(a), np.zeros(80)], 1) @ E.T * (r + 0.015) + [cx, cy, cz]
        par.append(halat(f"camip{i}", H, 0.024, "#e8c382"))
    return par


# ---------------------------------------------------------------- uçan küçük parçalar
def mama_balik():
    """Kavanozdaki turuncu balık kurabiye."""
    x, z = 0.0, 6.0
    u = np.linspace(0, 1, 40)
    ust = [(-0.30 + 0.42 * q, 0.165 * math.sin(math.pi * q) ** 0.62) for q in u[:-4]]
    gov = ust + [(0.115, 0.045), (0.20, 0.125), (0.275, 0.135), (0.262, 0.05), (0.245, 0.0), (0.262, -0.05), (0.275, -0.135), (0.20, -0.125), (0.115, -0.045)] + [(a, -b) for a, b in ust[::-1]]
    kb = boyali("kurabiye", puruz=0.45, kaplama=0.30, sss=0.3, ao=0.8, ao_mes=0.05, kenar=0.35, leke=0.12, desen=9, golge="#a8401c", kabart=0.12)
    par = [pisir(t.cokgen("mb", gov, 0.10, (x, 0, z), None, pah=0.045, dilim=6), lambda P: karis(h("#fb8a2a"), h("#cf4f14"), yumusak(np.hypot((P[:, 0] - x + 0.05) / 0.32, (P[:, 2] - z) / 0.17), 0.75, 1.15)), kb)]
    yy = -0.098
    cizgi = lambda ad, nok, r=0.017: par.append(pisir(t.boru(ad, nok, r, None), h("#ffe2a6"), kb))
    a = np.linspace(-1.05, 1.05, 7)
    cizgi("mb_sol", [(x - 0.185 + 0.045 * math.cos(q), yy, z + 0.105 * math.sin(q)) for q in a], 0.018)
    for i, (dx, b) in enumerate([(-0.085, 0.095), (0.0, 0.075)]):
        cizgi(f"mb_pul{i}", [(x + dx + 0.04 * math.cos(q), yy, z + b * math.sin(q)) for q in a])
    for s in (-1, 0, 1):
        cizgi(f"mb_kuy{s}", [(x + 0.165, yy, z + 0.03 * s), (x + 0.235, yy, z + 0.075 * s)], 0.014)
    par.append(pisir(t.kure("mb_goz", 0.034, (x - 0.235, yy - 0.005, z + 0.035), None, olcek=(1, 0.6, 1), dilim=24), h("#7a2f1a"), kb))
    return par


def mama_pati():
    """Kavanozdaki pembe pati kurabiye."""
    x, z = 0.0, 6.0
    kb = boyali("kurabiye_p", puruz=0.42, kaplama=0.35, sss=0.35, ao=0.8, ao_mes=0.05, kenar=0.3, leke=0.08, desen=9, golge="#b03a5a", kabart=0.10)
    top = [((x, 0, z - 0.07), (0.205, 0.085, 0.165)), ((x - 0.19, 0, z + 0.065), (0.082, 0.075, 0.098), (0, -0.35, 0)), ((x - 0.072, 0, z + 0.165), (0.085, 0.075, 0.105), (0, -0.1, 0)),
           ((x + 0.072, 0, z + 0.165), (0.085, 0.075, 0.105), (0, 0.1, 0)), ((x + 0.19, 0, z + 0.065), (0.082, 0.075, 0.098), (0, 0.35, 0)), ((x, 0, z + 0.03), (0.15, 0.07, 0.12))]
    par = [kaynastir("mp", top, kb, lambda P: karis(h("#ffb3a6"), h("#f07a80"), yumusak(np.abs(P[:, 1]), 0.055, 0.01)), voksel=0.008, yumusat=5)]
    for i, (dx, dz, a, b, d) in enumerate([(0, -0.085, 0.120, 0.090, 0), (-0.192, 0.068, 0.043, 0.056, -0.35), (-0.072, 0.17, 0.046, 0.062, -0.1), (0.072, 0.17, 0.046, 0.062, 0.1), (0.192, 0.068, 0.043, 0.056, 0.35)]):
        par.append(pisir(t.kure(f"mp{i}", 1.0, (x + dx, -0.066, z + dz), None, olcek=(a, 0.030, b), don=(0, d, 0), dilim=32), h("#e8506e"), kb))
    return par


def tuy():
    """Kopan beyaz pelikan tüyü: dibi hav gibi kabarık, ucu mor gölgeli."""
    r = np.random.default_rng(5)
    renk = lambda u, v: karis(gecis(u, [(0, "#f6e8da"), (0.55, "#fbf0e2"), (0.80, "#d6d0f0"), (1, "#a5a2dc")]), h("#c4bce6"), 0.45 * yumusak(np.abs(v), 0.6, 1.0))
    v, F, c = yaprak((-0.30, 0, 5.80), (0.93, 0, 0.30), (0.10, -1, 0.30), 0.80, 0.30, renk, kivrim=-0.65, sark=0.3, kase=0.30, dip=0.30, omuz=0.55, r=r, nu=60, nv=21, dis=0.09)
    par = [orgu("tuy_y", v, F, YAPRAK(), c)]
    s = par[0].modifiers.new("kal", "SOLIDIFY")
    s.thickness = 0.012
    hav = []
    for i in range(16):
        k = i / 15
        a = 0.30 + (1 if i % 2 else -1) * r.uniform(0.6, 1.25)
        hav.append(yaprak((-0.31 + 0.15 * k, 0.01 - 0.002 * i, 5.795 + 0.045 * k), (math.cos(a), 0, math.sin(a)), (0, -1, 0.2), r.uniform(0.10, 0.17), 0.045,
                          lambda u, v: gecis(u, [(0, "#e9dce8"), (1, "#fdf3e6")]), kivrim=r.uniform(-1, 1), nu=12, nv=7, r=r))
    V, F, C = birlestir(hav)
    par.append(orgu("tuy_hav", V, F, YAPRAK(), C))
    orta = v.reshape(60, 21, 3)[:, 10]
    q = [orta[0] - (orta[4] - orta[0]) * 2.0] + [orta[i] + [0, -0.012, 0.004] for i in (0, 10, 22, 36, 50)]
    par.append(pisir(t.boru("tuy_sap", [tuple(a) for a in q], 0.017, None, yaricaplar=[0.9, 1.1, 1, 0.8, 0.5, 0.2]), h("#ffd99a"), DERI()))
    return par


def isiklar():
    t.ortam((0.56, 0.70, 1.0), 0.70)
    v = bpy.data.lights.new("gunes", "SUN")
    v.color, v.energy, v.angle = (1.0, 0.89, 0.72), 3.9, 0.22
    o = bpy.data.objects.new("gunes", v)
    o.rotation_euler = (Vector((0, 0, 0)) - Vector((-7.5, -9.5, 11))).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)
    v = bpy.data.lights.new("arka_isik", "SUN")
    v.color, v.energy, v.angle = (0.62, 0.86, 1.0), 1.5, 0.3
    o = bpy.data.objects.new("arka_isik", v)
    o.rotation_euler = (Vector((0, 0, 0)) - Vector((8, 7, 4.5))).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)


# ---------------------------------------------------------------- katmanlar
KATMANLAR = {
    # ad: (kurucu, ölçek)
    "govde": (govde, 1.0), "kanat": (kanat, 1.0), "boyun": (boyun, 1.0), "kafa": (kafa, 1.5), "alt_gaga": (alt_gaga, 1.5),
    "kese": (kese, 1.0), "goz_kapagi": (goz_kapagi, 1.5), "arka": (arka, 1.0), "baba": (baba, 1.0), "simit_arka": (simit_arka, 1.0),
    "simit_on": (simit_on, 1.0), "kazik": (kazik, 1.0), "mama_balik": (mama_balik, 1.5), "mama_pati": (mama_pati, 1.5), "tuy": (tuy, 1.5), "on": (on, 1.0),
}


def main():
    ham, kisa, secili = t.secenekler()
    t.temizle()
    isiklar()
    t.kamera(YUKARI).data.clip_end = 3000
    for ad, (kur, olcek) in KATMANLAR.items():
        if secili and ad not in secili:
            continue
        bas = time.time()
        nesneler = kur()
        print(f"KURULDU {ad} {time.time() - bas:.1f} sn", flush=True)
        ciz_katman(ham, ad, nesneler, olcek, kisa)


def ciz_katman(ham, ad, nesneler, olcek, kisa, ornek=88):
    """Katmanı tek başına çizer. takim.ciz tüy eğrilerini (CURVES) tanımadığı için onları burada açıp kapatırız."""
    kendi = set(o.name for o in nesneler)
    gizli = [o for o in bpy.context.scene.objects if o.type in ("MESH", "CURVE", "CURVES") and o.name not in kendi]
    for o in bpy.context.scene.objects:
        if o.type == "CURVES":
            o.hide_render = o.name not in kendi
    t.katman(ham, ad, nesneler, gizli=[o for o in gizli if o.type != "CURVES"], olcek=olcek, ornek=ornek, kisa=kisa)


if __name__ == "__main__":
    main()
