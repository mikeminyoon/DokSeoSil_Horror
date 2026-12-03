# office_gen.py — 관리실 소품 생성기 (Blender 안에서 실행 — conduit_gen.py를 같은 이름공간에 먼저 불러와야 함: _Path 사용)
#   퓨즈함(퓨즈 3개는 따로 뗀 자식 오브젝트) + 매끈한 전선(경로 점 → 원통 스윕) + 경고 줄무늬 띠·테이프 + 벽 클립
#
# 좌표 약속 (전기실 모델과 같음): 벽 = y=0 평면, 앞은 -Y(방 안쪽), 위 = +Z, 실제 크기(1 = 1m)
#   벽에 붙는 것: 원점 = 뒷면 기준점 / 천장에서 내려오는 것: 원점 = 천장(z=0), 아래로 매달림
#   Unity 가져오기 배율 0.85 (전기실 장비와 같음)
import bpy, bmesh, math
from mathutils import Vector, Matrix

STEEL, CERAMIC, HAZARD, RUBBER, DARK, COPPER, VOID = range(7)
BELL_BLACK, BELL_RED = 7, 8   # 비상 종 (12-03) — 검은 플라스틱 몸통 / 빨간 버튼
MAT_NAMES = ["Office_Steel", "Office_Ceramic", "Office_Hazard", "Conduit_Rubber", "Elec_MetalDark", "Office_Copper", "Office_Void",
             "Bell_BlackPlastic", "Bell_Red"]
HAZARD_FILE = None        # build 스크립트가 경로를 넣음
HAZARD_ASPECT = 4.0       # 줄무늬 그림 가로:세로 (512x128)


def materials():
    img = None
    if HAZARD_FILE:
        img = bpy.data.images.get("Office_Hazard.png") or bpy.data.images.load(HAZARD_FILE)
    spec = {
        "Office_Steel": dict(base=(0.09, 0.09, 0.095), metal=0.75, rough=0.45),
        "Office_Ceramic": dict(base=(0.55, 0.53, 0.49), metal=0.0, rough=0.5),
        "Office_Hazard": dict(base=(1, 1, 1), metal=0.0, rough=0.55, tex=True),
        "Conduit_Rubber": dict(base=(0.012, 0.013, 0.016), metal=0.0, rough=0.32),
        "Elec_MetalDark": dict(base=(0.03, 0.035, 0.04), metal=0.3, rough=0.7),
        "Office_Copper": dict(base=(0.55, 0.25, 0.12), metal=1.0, rough=0.35),
        "Office_Void": dict(base=(0.0, 0.0, 0.0), metal=0.0, rough=1.0),        # 완전 검정 (끝이 안 보이는 구멍)
        "Bell_BlackPlastic": dict(base=(0.018, 0.018, 0.02), metal=0.0, rough=0.42),
        "Bell_Red": dict(base=(0.62, 0.025, 0.02), metal=0.0, rough=0.22),       # 반짝이는 빨간 플라스틱
    }
    out = []
    for name in MAT_NAMES:
        s = spec[name]
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        nt = m.node_tree
        b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*s["base"], 1)
        b.inputs["Metallic"].default_value = s["metal"]
        b.inputs["Roughness"].default_value = s["rough"]
        if s.get("tex") and img is not None:
            tn = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None) or nt.nodes.new("ShaderNodeTexImage")
            tn.image = img
            nt.links.new(tn.outputs["Color"], b.inputs["Base Color"])
        m.diffuse_color = (*s["base"], 1)
        out.append(m)
    return out


class OB:
    def __init__(self, g):
        self.g = g                 # conduit_gen 이름공간 (_Path)
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.keep = set()          # UV를 직접 편 면 (상자 투영으로 덮어쓰지 않음)

    def _set(self, verts, mat):
        fs = {f for v in verts for f in v.link_faces}
        for f in fs: f.material_index = mat
        return fs

    def box(self, x0, x1, y0, y1, z0, z1, mat, bevel=0.0):
        M = Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ \
            Matrix.Diagonal((abs(x1 - x0), abs(y1 - y0), abs(z1 - z0), 1))
        vs = bmesh.ops.create_cube(self.bm, size=1.0, matrix=M)["verts"]
        self._set(vs, mat)
        if bevel > 0:
            es = list({e for v in vs for e in v.link_edges})
            bmesh.ops.bevel(self.bm, geom=list(vs) + es, offset=bevel, segments=1,
                            affect="EDGES", profile=0.5, clamp_overlap=True)

    def cyl(self, p0, p1, r, mat, segs=16, cap_mat=None, uv_repeat=None):
        """p0 → p1 원통 (어느 방향이든). uv_repeat를 주면 둘레 방향 UV를 직접 폄(줄무늬가 비스듬히 감김)"""
        p0, p1 = Vector(p0), Vector(p1)
        axis = p1 - p0
        L = axis.length
        T = axis.normalized()
        up = Vector((0, 0, 1)) if abs(T.z) < 0.9 else Vector((1, 0, 0))
        N = T.cross(up).normalized(); B = T.cross(N)
        bm = self.bm
        ring0 = [bm.verts.new(p0 + (N * math.cos(2 * math.pi * j / segs) + B * math.sin(2 * math.pi * j / segs)) * r) for j in range(segs)]
        ring1 = [v.co + axis for v in ring0]
        ring1 = [bm.verts.new(c) for c in ring1]
        if uv_repeat is None:
            uv_repeat = (2 * math.pi * r) / max(1e-4, L * HAZARD_ASPECT)
        for j in range(segs):
            j1 = (j + 1) % segs
            f = bm.faces.new((ring0[j], ring0[j1], ring1[j1], ring1[j]))
            f.material_index = mat
            u0, u1 = j / segs * uv_repeat, (j + 1) / segs * uv_repeat
            for loop, uvv in zip(f.loops, ((u0, 0), (u1, 0), (u1, 1), (u0, 1))):
                loop[self.uv].uv = uvv
            self.keep.add(f)
        # 뚜껑 (고리 순서가 T 기준 반시계 → ring1은 +T, 뒤집은 ring0은 -T를 봄 = 바깥쪽)
        cm = mat if cap_mat is None else cap_mat
        f0 = bm.faces.new(list(reversed(ring0))); f0.material_index = cm
        f1 = bm.faces.new(ring1); f1.material_index = cm

    def screw(self, x, y, z, r=0.011):
        """앞(-Y)을 보는 십자 나사"""
        self.cyl((x, y, z), (x, y - 0.004, z), r, STEEL, 12)
        a = r * 1.3
        self.box(x - a / 2, x + a / 2, y - 0.0052, y - 0.0038, z - 0.0012, z + 0.0012, DARK)
        self.box(x - 0.0012, x + 0.0012, y - 0.0052, y - 0.0038, z - a / 2, z + a / 2, DARK)

    def cable(self, points, r, mat=RUBBER, segs=8, step=0.02):
        """매끈한 전선 — 경로 점(Catmull) 따라 원통 스윕, 양끝 막음. 반환: 경로 (테이프 붙일 때 씀)"""
        path = self.g["_Path"](points)
        L = path.L
        n = max(2, int(L / step))
        bm = self.bm; rows = []
        for i in range(n + 1):
            s = L * i / n
            c = path.pos(s); T, N, B = path.frame(s)
            rows.append([bm.verts.new(c + (N * math.cos(2 * math.pi * j / segs) + B * math.sin(2 * math.pi * j / segs)) * r) for j in range(segs)])
        for i in range(n):
            a, b = rows[i], rows[i + 1]
            for j in range(segs):
                j1 = (j + 1) % segs
                bm.faces.new((a[j], a[j1], b[j1], b[j])).material_index = mat
        f0 = bm.faces.new(list(reversed(rows[0]))); f0.material_index = mat
        f1 = bm.faces.new(rows[-1]); f1.material_index = mat
        return path

    def tape(self, path, s, r, width=0.025):
        """전선 위 경고 줄무늬 테이프 (경로 위 s 위치)"""
        c = path.pos(s); T, N, B = path.frame(s)
        self.cyl(c - T * width / 2, c + T * width / 2, r + 0.0018, HAZARD, 12, cap_mat=RUBBER)

    def clip_vertical(self, xs, rs, z, wall_y=0.0):
        """세로로 달리는 전선들을 벽에 잡는 금속 띠 (전선 x들, 반지름들, 높이)"""
        x0 = min(x - r for x, r in zip(xs, rs)) - 0.014
        x1 = max(x + r for x, r in zip(xs, rs)) + 0.014
        front = -max(2 * r for r in rs) - 0.003
        self.box(x0, x1, front - 0.002, front, z - 0.007, z + 0.007, STEEL)
        for x in (x0 + 0.006, x1 - 0.006):
            self.box(x - 0.004, x + 0.004, front, wall_y, z - 0.007, z + 0.007, STEEL)

    def clip_horizontal(self, zs, rs, x, wall_y=0.0):
        z0 = min(z - r for z, r in zip(zs, rs)) - 0.014
        z1 = max(z + r for z, r in zip(zs, rs)) + 0.014
        front = -max(2 * r for r in rs) - 0.003
        self.box(x - 0.007, x + 0.007, front - 0.002, front, z0, z1, STEEL)
        for z in (z0 + 0.006, z1 - 0.006):
            self.box(x - 0.007, x + 0.007, front, wall_y, z - 0.004, z + 0.004, STEEL)

    def clip_ceiling_x(self, ys, rs, x):
        """천장(z=0)을 따라 x 방향으로 달리는 전선들을 잡는 띠 — 전선은 천장 아래"""
        y0 = min(y - r for y, r in zip(ys, rs)) - 0.014
        y1 = max(y + r for y, r in zip(ys, rs)) + 0.014
        low = -max(2 * r for r in rs) - 0.003
        self.box(x - 0.007, x + 0.007, y0, y1, low - 0.002, low, STEEL)
        for y in (y0 + 0.006, y1 - 0.006):
            self.box(x - 0.007, x + 0.007, y - 0.004, y + 0.004, low, 0.0, STEEL)

    def clip_ceiling_y(self, xs, rs, y):
        """천장(z=0)을 따라 y 방향으로 달리는 전선들을 잡는 띠"""
        x0 = min(x - r for x, r in zip(xs, rs)) - 0.014
        x1 = max(x + r for x, r in zip(xs, rs)) + 0.014
        low = -max(2 * r for r in rs) - 0.003
        self.box(x0, x1, y - 0.007, y + 0.007, low - 0.002, low, STEEL)
        for x in (x0 + 0.006, x1 - 0.006):
            self.box(x - 0.004, x + 0.004, y - 0.007, y + 0.007, low, 0.0, STEEL)

    def copper_end(self, path, strands=7):
        """끊어진 전선 끝 — 벌어진 구리 가닥"""
        end = path.pos(path.L); T, N, B = path.frame(path.L)
        for k in range(strands):
            a = 2 * math.pi * k / strands
            side = (N * math.cos(a) + B * math.sin(a))
            q0 = end - T * 0.004 + side * 0.004
            q1 = end + T * (0.022 + 0.008 * (k % 2)) + side * (0.012 + 0.004 * (k % 3))
            self.cyl(q0, q1, 0.0016, COPPER, 5)

    def hook(self, x, y):
        """천장 고리 (z=0 아래로)"""
        self.cyl((x, y, 0.0), (x, y, -0.008), 0.022, STEEL, 12)
        self.cyl((x, y, -0.008), (x, y, -0.035), 0.004, STEEL, 8)

    def to_object(self, name, collection="Office", sharp_angle=40.0, parent=None):
        bm = self.bm
        bm.normal_update()
        for f in bm.faces:              # 나머지는 상자 투영 UV (1 = 1m)
            if f in self.keep: continue
            n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for loop in f.loops:
                co = loop.vert.co
                loop[self.uv].uv = ((co.y, co.z) if ax == 0 else (co.x, co.z) if ax == 1 else (co.x, co.y))
        for f in bm.faces: f.smooth = True
        th = math.radians(sharp_angle)
        for e in bm.edges:
            if len(e.link_faces) != 2 or e.calc_face_angle(0) > th:
                e.smooth = False
        used = sorted({f.material_index for f in bm.faces})
        remap = {o: i for i, o in enumerate(used)}
        for f in bm.faces: f.material_index = remap[f.material_index]
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me); bm.free()
        allm = materials()
        for i in used: me.materials.append(allm[i])
        old = bpy.data.objects.get(name)
        if old:
            om = old.data; bpy.data.objects.remove(old, do_unlink=True)
            if om and om.users == 0: bpy.data.meshes.remove(om)
        ob = bpy.data.objects.new(name, me)
        col = bpy.data.collections.get(collection)
        if col is None:
            col = bpy.data.collections.new(collection)
            bpy.context.scene.collection.children.link(col)
        col.objects.link(ob)
        if parent is not None: ob.parent = parent
        return ob
