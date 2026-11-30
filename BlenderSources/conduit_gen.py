# conduit_gen.py — 전기실 주름관(전선관) 생성기 (Blender 안에서 실행)
#
# 쓰는 법 (Blender 스크립트 창 또는 MCP):
#   경로 점 몇 개 + 굵기 → 주름진 관 + 양끝 금속 커프(페룰 · 조임 밴드 · 나사 뭉치)
#   벽 고정 클램프(Ω 모양 띠 + 육각 나사) — 한 가닥 또는 여러 가닥 묶음
#
# 좌표 약속 (모든 모델 공통):
#   원점 = 바닥(z=0). 천장 높이 3.3m 기준(전기실 천장 ≈ 3.26m) → 관 윗끝 z=3.30 (천장 속으로 살짝)
#   벽에 붙는 모델: 벽 = y=0 평면, 관은 -Y(방 안쪽)로 나옴
#   → Unity로 내보내면 방 안쪽 = 모델의 +Z(파란 화살표), 벽 = -Z 쪽
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

M_RUBBER, M_METAL, M_INNER = 0, 1, 2
CEIL = 3.30

# 굵기 3단계: R = 관 반지름(주름 중간), A = 주름 높이, pitch = 주름 간격, segs = 둘레 칸 수
SIZES = {
    "Thin":  dict(R=0.0175, A=0.0028, pitch=0.018, segs=6),    # 지름 약 3.5cm (가늘어서 게임 화면에선 6각이 안 보임 → 가볍게)
    "Mid":   dict(R=0.035,  A=0.0045, pitch=0.024, segs=10),   # 지름 약 7cm
    "Thick": dict(R=0.055,  A=0.0060, pitch=0.034, segs=12),   # 지름 약 11cm
}


# ───────── 경로 ─────────
def _catmull(pts, n=48):
    P = [pts[0] * 2 - pts[1]] + list(pts) + [pts[-1] * 2 - pts[-2]]
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for k in range(n):
            t = k / n; t2 = t * t; t3 = t2 * t
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2
                              + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
    out.append(pts[-1].copy())
    return out


class _Path:
    def __init__(self, pts):
        self.p = _catmull([Vector(x) for x in pts])
        self.cum = [0.0]
        for a, b in zip(self.p, self.p[1:]):
            self.cum.append(self.cum[-1] + (b - a).length)
        self.L = self.cum[-1]
        # 평행 이동 프레임 표 (관이 비틀리지 않게)
        self.fs, self.fn = [], []
        n = max(2, int(self.L / 0.01))
        N = None; Tp = None
        for i in range(n + 1):
            s = self.L * i / n
            T = self.tan(s)
            if N is None:
                up = Vector((0, 0, 1)) if abs(T.z) < 0.9 else Vector((1, 0, 0))
                N = T.cross(up).normalized()
            else:
                N = Tp.rotation_difference(T) @ N
                N = (N - T * N.dot(T)).normalized()
            self.fs.append(s); self.fn.append(N.copy()); Tp = T

    def pos(self, s):
        s = max(0.0, min(self.L, s))
        lo, hi = 0, len(self.cum) - 1
        while hi - lo > 1:
            m = (lo + hi) // 2
            if self.cum[m] <= s: lo = m
            else: hi = m
        seg = self.cum[hi] - self.cum[lo]
        t = 0.0 if seg == 0 else (s - self.cum[lo]) / seg
        return self.p[lo].lerp(self.p[hi], t)

    def tan(self, s, h=0.02):
        d = self.pos(s + h) - self.pos(s - h)
        return d.normalized() if d.length > 1e-9 else Vector((0, 0, 1))

    def frame(self, s):
        T = self.tan(s)
        i = min(len(self.fs) - 1, max(0, int(round(s / self.L * (len(self.fs) - 1)))))
        N = self.fn[i]
        N = (N - T * N.dot(T)).normalized()
        return T, N, T.cross(N)


# ───────── 재질 ─────────
def _mat(name, base, metallic, rough):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*base, 1)
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*base, 1)
    return m


def materials():
    # 순서 = 재질 칸 번호 (M_RUBBER, M_METAL, M_INNER). Unity에선 같은 이름 재질로 연결됨
    return [_mat("Conduit_Rubber", (0.012, 0.013, 0.016), 0.0, 0.32),
            _mat("Conduit_Metal", (0.45, 0.46, 0.48), 1.0, 0.45),
            _mat("Conduit_Inner", (0.003, 0.003, 0.004), 0.0, 0.9)]


# ───────── 메쉬 묶음 (여러 관을 한 오브젝트로) ─────────
class Builder:
    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    # 주름관 한 가닥
    def conduit(self, points, size="Mid", ferrule=(True, True), screw_dir=(0.3, -1.0, 1.0)):
        cfg = SIZES[size] if isinstance(size, str) else size
        R, A, pitch, segs = cfg["R"], cfg["A"], cfg["pitch"], cfg["segs"]
        bm, uv = self.bm, self.uv
        path = _Path(points)
        L = path.L
        r_in = (R - A) * 0.8
        depth = min(0.6 * R + 0.01, L * 0.1)
        fer_len = 1.15 * R + 0.01
        gap = max(0.004, 0.2 * R)
        band_len = max(0.008, 0.4 * R)
        lip = max(0.003, 0.17 * R)
        r_fer = R + A + 0.09 * R
        r_lip = r_fer + 0.08 * R
        r_band = R + A + 0.1 * R
        band_s = fer_len + gap

        def end_rings(has_fer):
            # (끝에서 거리, 반지름) 목록 + 각 칸 다음 면의 재질
            # 페룰(금속 통) → 고무가 살짝 보이는 틈 → 조임 밴드 → 주름관
            if has_fer:
                rings = [(depth, r_in), (0, r_in), (0, r_lip), (lip, r_lip), (lip, r_fer),
                         (fer_len, r_fer), (fer_len, R + A), (band_s, R + A), (band_s, r_band),
                         (band_s + band_len, r_band)]
                mats = [M_INNER, M_METAL, M_METAL, M_METAL, M_METAL, M_METAL, M_RUBBER, M_METAL, M_METAL]
                return rings, mats, M_METAL, band_s + band_len
            return [(depth, r_in), (0, r_in)], [M_INNER], M_RUBBER, 0.0

        ra, ma, ta, a = end_rings(ferrule[0])
        rb, mb, tb, bd = end_rings(ferrule[1])
        b = L - bd

        # 주름: 봉우리(넓게) - 벽 - 골(좁게) - 벽
        n = max(1, round((b - a) / pitch)); p = (b - a) / n
        prof = [(0.0, +1), (0.4, +1), (0.55, -1), (0.85, -1)]
        hose = [(a + (k + f) * p, R + A * sg) for k in range(n) for f, sg in prof] + [(b, R + A)]

        rings = [(d, r) for d, r in ra] + hose + [(L - d, r) for d, r in reversed(rb)]
        segmat = ma + [ta] + [M_RUBBER] * (len(hose) - 1) + [tb] + list(reversed(mb))

        circ = 2 * math.pi * R
        rv = []
        for s, r in rings:
            c = path.pos(s); T, N, B = path.frame(s)
            rv.append(([bm.verts.new(c + (N * math.cos(2 * math.pi * j / segs) +
                                          B * math.sin(2 * math.pi * j / segs)) * r)
                        for j in range(segs)], s))

        for i in range(len(rv) - 1):
            r0, s0 = rv[i]; r1, s1 = rv[i + 1]
            for j in range(segs):
                j1 = (j + 1) % segs
                f = bm.faces.new((r0[j], r0[j1], r1[j1], r1[j]))
                f.material_index = segmat[i]
                u0, u1 = j / segs, (j + 1) / segs
                for loop, (u, v) in zip(f.loops, ((u0, s0), (u1, s0), (u1, s1), (u0, s1))):
                    loop[uv].uv = (u, v / circ)

        # 구멍 안쪽 막음 (들여다보면 깜깜)
        def cap(row, s, flip):
            c = bm.verts.new(path.pos(s))
            for j in range(segs):
                j1 = (j + 1) % segs
                tri = (c, row[j1], row[j]) if flip else (c, row[j], row[j1])
                bm.faces.new(tri).material_index = M_INNER
        cap(rv[0][0], rv[0][1], True)
        cap(rv[-1][0], rv[-1][1], False)

        # 조임 밴드 나사 뭉치 (위·앞쪽을 향하게 — 바닥·벽에 묻히지 않게)
        for has, sc in ((ferrule[0], band_s + band_len / 2), (ferrule[1], L - band_s - band_len / 2)):
            if not has: continue
            T, N, B = path.frame(sc)
            pref = Vector(screw_dir).normalized()
            radial = pref - T * pref.dot(T)
            radial = radial.normalized() if radial.length > 1e-4 else B
            side = T.cross(radial)
            sx, sy, sz = band_len * 0.9, 0.5 * R + 0.002, 0.3 * R + 0.001
            M = Matrix.Identity(4)
            M.col[0][:3] = T * sx; M.col[1][:3] = side * sy; M.col[2][:3] = radial * sz
            M.col[3][:3] = path.pos(sc) + radial * (r_band + sz / 2 - 0.001)
            self._metal_prim(bmesh.ops.create_cube(self.bm, size=1.0, matrix=M))
        return L

    def _metal_prim(self, res):
        for f in {f for v in res["verts"] for f in v.link_faces}:
            f.material_index = M_METAL

    # 벽 고정 클램프: Ω 띠 + 육각 나사. 벽 = y=0 평면, 관은 벽에 닿아 있음(중심 y = -반지름)
    #   pipes = [(x 중심, 봉우리 반지름), ...]  왼→오른 순서, z = 높이
    def wall_strap(self, pipes, z, width=0.022, thick=0.0025, tab=0.028, arc_seg=10):
        U = Vector((1, 0, 0)); W = Vector((0, -1, 0)); T = Vector((0, 0, 1))
        base = Vector((0, 0, z))
        pipes = sorted(pipes)
        pts = []
        x0 = pipes[0][0] - pipes[0][1] - 0.0008
        pts.append((x0 - tab, 0.0))
        for k, (xc, rp) in enumerate(pipes):
            rr = rp + 0.0008
            pts += [(xc - rr, 0.0), (xc - rr, rr)]
            for i in range(1, arc_seg):
                th = math.pi - math.pi * i / arc_seg
                pts.append((xc + rr * math.cos(th), rr + rr * math.sin(th)))
            pts += [(xc + rr, rr), (xc + rr, 0.0)]
        xl = pipes[-1][0] + pipes[-1][1] + 0.0008
        pts.append((xl + tab, 0.0))
        # 겹치는 점 제거
        clean = [pts[0]]
        for q in pts[1:]:
            if (Vector(q) - Vector(clean[-1])).length > 1e-5: clean.append(q)
        pts = [Vector(q) for q in clean]
        # 왼쪽 법선(진행 방향 기준) = 띠의 바깥쪽
        nrm = []
        for i in range(len(pts)):
            d0 = (pts[i] - pts[i - 1]) if i > 0 else (pts[1] - pts[0])
            d1 = (pts[i + 1] - pts[i]) if i < len(pts) - 1 else d0
            n0 = Vector((-d0.y, d0.x)).normalized(); n1 = Vector((-d1.y, d1.x)).normalized()
            nm = (n0 + n1)
            nm = nm.normalized() if nm.length > 1e-6 else n0
            cosv = max(0.5, nm.dot(n0))
            nrm.append(nm * (1.0 / cosv))
        bm = self.bm
        def P(q, h):
            return base + U * q.x + W * q.y + T * h
        rows = []
        for q, nm in zip(pts, nrm):
            o = q + nm * thick
            rows.append([bm.verts.new(P(q, -width / 2)), bm.verts.new(P(o, -width / 2)),
                         bm.verts.new(P(o, width / 2)), bm.verts.new(P(q, width / 2))])
        new = []
        for i in range(len(rows) - 1):
            a, b = rows[i], rows[i + 1]
            for j in range(4):
                j1 = (j + 1) % 4
                new.append(bm.faces.new((a[j], a[j1], b[j1], b[j])))
        new.append(bm.faces.new(rows[0]))
        new.append(bm.faces.new(list(reversed(rows[-1]))))
        bmesh.ops.recalc_face_normals(bm, faces=new)
        for f in new: f.material_index = M_METAL
        # 육각 나사: 양쪽 날개 + 관 사이 틈이 넓으면 거기도
        screws = [x0 - tab / 2, xl + tab / 2]
        for (xa, ra_), (xb, rb_) in zip(pipes, pipes[1:]):
            if (xb - rb_) - (xa + ra_) > 0.03: screws.append(((xa + ra_) + (xb - rb_)) / 2)
        for sx in screws:
            M = Matrix.Translation(base + U * sx + W * (thick + 0.002)) @ Matrix.Rotation(math.radians(90), 4, "X")
            self._metal_prim(bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6,
                                                   radius1=0.0055, radius2=0.0055, depth=0.004, matrix=M))

    def to_object(self, name, collection="Conduits", smooth_angle=75.0, location=(0, 0, 0)):
        bm = self.bm
        for f in bm.faces: f.smooth = True
        th = math.radians(smooth_angle)
        for e in bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0) > th:
                e.smooth = False
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me); bm.free()
        for m in materials(): me.materials.append(m)
        old = bpy.data.objects.get(name)
        if old:
            om = old.data
            bpy.data.objects.remove(old, do_unlink=True)
            if om and om.users == 0: bpy.data.meshes.remove(om)
        ob = bpy.data.objects.new(name, me)
        col = bpy.data.collections.get(collection)
        if col is None:
            col = bpy.data.collections.new(collection)
            bpy.context.scene.collection.children.link(col)
        col.objects.link(ob)
        ob.location = location
        return ob


# ───────── 모양 만들기 (경로 점) ─────────
def peak_r(size):
    c = SIZES[size]; return c["R"] + c["A"]


def path_hang(size, seed, dy_max=0.06):
    """A: 천장에서 바닥까지 S자로 늘어짐, 아랫끝은 바닥에 눕힘"""
    rnd = random.Random(seed)
    r = peak_r(size)
    amp = rnd.uniform(0.12, 0.24)
    ph = rnd.uniform(0, math.tau)
    dy = rnd.uniform(-dy_max, dy_max)
    pts = [(0, 0, CEIL), (0, 0, CEIL - 0.45)]
    for k, z in enumerate((2.3, 1.6, 0.95)):
        pts.append((amp * math.sin(ph + k * 2.0), dy * k, z))
    out = rnd.choice((-1, 1))
    xb = pts[-1][0]
    pts += [(xb + out * 0.05, dy * 3, 0.38), (xb + out * 0.22, dy * 3, r + 0.01), (xb + out * 0.55, dy * 3, r)]
    return pts


def path_loop(size, span, low, seed):
    """B: 양끝 다 천장, 가운데가 U자로 처짐"""
    rnd = random.Random(seed)
    h = span / 2
    w = rnd.uniform(0.03, 0.08)
    return [(-h, 0, CEIL), (-h, 0, CEIL - 0.3), (-h * 0.85, w * 0.5, low + 0.75),
            (-h * 0.35, w, low + 0.08), (h * 0.25, w, low + 0.05),
            (h * 0.85, w * 0.4, low + 0.8), (h, 0, CEIL - 0.3), (h, 0, CEIL)]


def path_wall(size, x, bottom="floor_out", seed=0, side=None):
    """C/E: 벽 따라 곧게 내려옴. bottom = 'floor_out'(바닥으로 눕혀 나옴) / 'into_floor'(바닥 속으로)"""
    rnd = random.Random(seed)
    r = peak_r(size)
    y = -r
    if bottom == "into_floor":
        return [(x, y, CEIL), (x, y, 2.0), (x, y, 0.8), (x, y, -0.02)]
    if side is None: side = rnd.uniform(-0.12, 0.12)
    return [(x, y, CEIL), (x, y, 2.0), (x, y, 0.75), (x, y, 0.42),
            (x + side * 0.3, y - 0.09, r + 0.08), (x + side, y - 0.32, r), (x + side * 1.4, y - 0.6, r)]


def offset(pts, dx=0.0, dy=0.0, dz=0.0):
    return [(p[0] + dx, p[1] + dy, p[2] + dz) for p in pts]


def bundle_xs(sizes, gap=0.006):
    """묶음: 관을 벽 따라 나란히 — 굵기 순서대로 x 중심 계산 (가운데 정렬)"""
    rs = [peak_r(s) for s in sizes]
    xs, x = [], 0.0
    for i, r in enumerate(rs):
        if i > 0: x += rs[i - 1] + gap + r
        xs.append(x)
    mid = (xs[0] - rs[0] + xs[-1] + rs[-1]) / 2
    return [v - mid for v in xs], rs
