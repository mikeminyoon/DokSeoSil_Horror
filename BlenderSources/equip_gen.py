# equip_gen.py — 전기실 큰 장비 생성기 (Blender 안에서 실행)
#   제어 캐비닛 / 정션 박스(+배관) / 계기판 패널 / 브레이커 패널(장식) / 점검구
#
# 좌표 약속 (주름관과 같음): 벽 = y=0 평면, 장비 앞면은 -Y(방 안쪽), 위 = +Z, 실제 크기(1 = 1m)
#   바닥에 서는 것(캐비닛): 원점 = 바닥, 뒷면 가운데
#   벽에 거는 것(나머지):   원점 = 뒷면 한가운데 → Unity에서 높이(Y)만 정하면 됨
#   Unity 가져오기 크기 배율 0.85 (FBX .meta globalScale) → Scale 1로 놓으면 실제 크기의 0.85배
#
# 스티커는 아틀라스 한 장(ElecDecals.png, 1024x1024) — 칸 위치는 make_decals.py와 같아야 함
import bpy, bmesh, math
from mathutils import Vector, Matrix

METAL, DARK, BLACK, DECAL, LAMP_G, LAMP_R, DISPLAY, PANEL_BODY, PANEL_LAMP, DIFFUSER = range(10)
MAT_NAMES = ["Elec_Metal", "Elec_MetalDark", "Elec_Black", "Elec_Decal", "Elec_LampGreen", "Elec_LampRed", "Elec_Display",
             "Panel_Body", "Panel_Lamp", "Light_Diffuser"]   # 모델엔 실제로 쓴 재질만 들어감 (to_object가 정리)
ATLAS_PX = 1024
ATLAS = {   # 픽셀 사각형 (x0, y0, x1, y1), 왼쪽 위 기준
    "tri": (0, 0, 512, 444),
    "danger": (512, 0, 1024, 256),
    "steel": (512, 256, 1024, 512),
    "dial1": (0, 512, 256, 768), "dial2": (256, 512, 512, 768), "dial3": (0, 768, 256, 1024),
    "display": (256, 768, 512, 896),
    "lbl_mcc": (512, 512, 1024, 640), "lbl_jb": (512, 640, 1024, 768),
    "lbl_lp": (512, 768, 1024, 896), "lbl_access": (512, 896, 1024, 1024),
    "lbl_cp": (256, 896, 512, 960),
    "lbl_mdp": (0, 448, 256, 512),
}
ATLAS_FILE = None   # build 스크립트가 경로를 넣음


def _uvpx(px, py):
    return (px / ATLAS_PX, 1.0 - py / ATLAS_PX)


# ───────── 재질 (Blender 미리보기용 — Unity엔 같은 이름의 머티리얼이 따로 있음) ─────────
def materials():
    img = None
    if ATLAS_FILE:
        img = bpy.data.images.get("ElecDecals.png") or bpy.data.images.load(ATLAS_FILE)
    spec = {
        "Elec_Metal": dict(base=(0.26, 0.28, 0.31), metal=0.6, rough=0.5),
        "Elec_MetalDark": dict(base=(0.03, 0.035, 0.04), metal=0.3, rough=0.7),
        "Elec_Black": dict(base=(0.015, 0.015, 0.017), metal=0.0, rough=0.45),
        "Elec_Decal": dict(base=(1, 1, 1), metal=0.0, rough=0.6, tex=True),
        "Elec_LampGreen": dict(base=(0.05, 0.6, 0.15), metal=0.0, rough=0.3, emit=(0.1, 1.0, 0.25), es=3.0),
        "Elec_LampRed": dict(base=(0.7, 0.05, 0.04), metal=0.0, rough=0.3, emit=(1.0, 0.08, 0.05), es=3.0),
        "Elec_Display": dict(base=(1, 1, 1), metal=0.0, rough=0.4, tex=True, emit_tex=True, es=1.5),
        "Panel_Body": dict(base=(0.05, 0.012, 0.012), metal=0.5, rough=0.45),          # 검붉은 도장 금속
        "Panel_Lamp": dict(base=(0.8, 0.05, 0.04), metal=0.0, rough=0.25, emit=(1.0, 0.06, 0.04), es=4.0),
        "Light_Diffuser": dict(base=(0.3, 0.34, 0.4), metal=0.0, rough=0.15),        # 꺼진 등 확산판 (반사만)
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
        if "emit" in s:
            b.inputs["Emission Color"].default_value = (*s["emit"], 1)
            b.inputs["Emission Strength"].default_value = s["es"]
        if s.get("tex") and img is not None:
            tn = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None) or nt.nodes.new("ShaderNodeTexImage")
            tn.image = img
            nt.links.new(tn.outputs["Color"], b.inputs["Base Color"])
            if s.get("emit_tex"):
                nt.links.new(tn.outputs["Color"], b.inputs["Emission Color"])
                b.inputs["Emission Strength"].default_value = s["es"]
        m.diffuse_color = (*s["base"], 1)
        out.append(m)
    return out


# ───────── 조립 도구 ─────────
class EB:
    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.decal = set()   # 아틀라스 UV를 직접 넣은 면 (나중에 상자 투영 UV로 덮어쓰지 않게)

    def _set(self, verts, mat):
        fs = {f for v in verts for f in v.link_faces}
        for f in fs: f.material_index = mat
        return fs

    def box(self, x0, x1, y0, y1, z0, z1, mat, bevel=0.0):
        M = Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ \
            Matrix.Diagonal((abs(x1 - x0), abs(y1 - y0), abs(z1 - z0), 1))
        return self.box_m(M, mat, bevel)

    def box_m(self, M, mat, bevel=0.0):
        vs = bmesh.ops.create_cube(self.bm, size=1.0, matrix=M)["verts"]
        self._set(vs, mat)
        if bevel > 0:
            es = list({e for v in vs for e in v.link_edges})
            bmesh.ops.bevel(self.bm, geom=list(vs) + es, offset=bevel, segments=1,
                            affect="EDGES", profile=0.5, clamp_overlap=True)

    def cyl(self, center, axis, r, length, mat, segs=16):
        """axis: 'x' | 'z' | '-y'(벽에서 앞으로)"""
        rot = {"z": Matrix.Identity(4), "x": Matrix.Rotation(math.radians(90), 4, "Y"),
               "-y": Matrix.Rotation(math.radians(90), 4, "X")}[axis]
        M = Matrix.Translation(center) @ rot
        vs = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=segs,
                                   radius1=r, radius2=r, depth=length, matrix=M)["verts"]
        self._set(vs, mat)

    def ring(self, cx, cz, y_back, y_front, r_in, r_out, mat, segs=24):
        """앞을 보는 고리(계기 테두리) — 벽 쪽 y_back에서 앞 y_front까지"""
        bm = self.bm
        def circ(r, y):
            return [bm.verts.new((cx + r * math.cos(2 * math.pi * j / segs), y,
                                  cz + r * math.sin(2 * math.pi * j / segs))) for j in range(segs)]
        rows = [circ(r_out, y_back), circ(r_out, y_front), circ(r_in, y_front), circ(r_in, y_back)]
        new = []
        for i in range(4):
            a, b = rows[i], rows[(i + 1) % 4]
            for j in range(segs):
                j1 = (j + 1) % segs
                new.append(bm.faces.new((a[j], a[j1], b[j1], b[j])))
        bmesh.ops.recalc_face_normals(bm, faces=new)
        for f in new: f.material_index = mat

    # 앞(-Y)을 보는 스티커들 — y는 붙일 면보다 0.5mm 앞
    def decal_quad(self, cx, y, cz, w, h, key, mat=DECAL):
        x0, y0, x1, y1 = ATLAS[key]
        bm = self.bm
        vs = [bm.verts.new((cx - w / 2, y, cz - h / 2)), bm.verts.new((cx + w / 2, y, cz - h / 2)),
              bm.verts.new((cx + w / 2, y, cz + h / 2)), bm.verts.new((cx - w / 2, y, cz + h / 2))]
        f = bm.faces.new(vs); f.material_index = mat
        for loop, uv in zip(f.loops, (_uvpx(x0, y1), _uvpx(x1, y1), _uvpx(x1, y0), _uvpx(x0, y0))):
            loop[self.uv].uv = uv
        self.decal.add(f)

    def decal_tri(self, cx, y, cz, w, key="tri"):
        x0, y0, x1, y1 = ATLAS[key]
        h = w * (y1 - y0) / (x1 - x0)
        bm = self.bm
        vs = [bm.verts.new((cx - w / 2, y, cz - h / 3)), bm.verts.new((cx + w / 2, y, cz - h / 3)),
              bm.verts.new((cx, y, cz + 2 * h / 3))]
        f = bm.faces.new(vs); f.material_index = DECAL
        for loop, uv in zip(f.loops, (_uvpx(x0, y1), _uvpx(x1, y1), _uvpx((x0 + x1) / 2, y0))):
            loop[self.uv].uv = uv
        self.decal.add(f)

    def decal_disc(self, cx, y, cz, r, key, segs=24):
        x0, y0, x1, y1 = ATLAS[key]
        pcx, pcy, pr = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2 - 4
        bm = self.bm
        c = bm.verts.new((cx, y, cz))
        ring = [bm.verts.new((cx + r * math.cos(2 * math.pi * j / segs), y, cz + r * math.sin(2 * math.pi * j / segs)))
                for j in range(segs)]
        for j in range(segs):
            j1 = (j + 1) % segs
            f = bm.faces.new((c, ring[j], ring[j1])); f.material_index = DECAL
            uvs = [_uvpx(pcx, pcy)]
            for jj in (j, j1):
                a = 2 * math.pi * jj / segs
                uvs.append(_uvpx(pcx + pr * math.cos(a), pcy - pr * math.sin(a)))
            for loop, uv in zip(f.loops, uvs): loop[self.uv].uv = uv
            self.decal.add(f)

    def screw(self, x, y, z, r=0.006):
        self.cyl((x, y - 0.002, z), "-y", r, 0.004, METAL, segs=8)

    def louver(self, cx, y_face, cz, w, h, n):
        """문에 찍힌 환기 루버: 어두운 바탕 + 비스듬한 날개 n개"""
        self.box(cx - w / 2, cx + w / 2, y_face - 0.0008, y_face, cz - h / 2, cz + h / 2, DARK)
        step = h / n
        for i in range(n):
            z = cz - h / 2 + step * (i + 0.5)
            M = Matrix.Translation((cx, y_face - 0.007, z)) @ Matrix.Rotation(math.radians(-35), 4, "X") @ \
                Matrix.Diagonal((w - 0.01, 0.02, 0.0035, 1))
            self.box_m(M, METAL)

    def pipe_xz(self, pts, r, mat, y, segs=12, bend=0.08, arc_steps=6):
        """x-z 평면(y 고정)을 지나는 관. pts = [(x, z), ...] 꺾이는 곳은 반지름 bend로 둥글게"""
        P = [Vector((p[0], p[1])) for p in pts]
        path = [P[0]]
        for i in range(1, len(P) - 1):
            a, b, c = P[i - 1], P[i], P[i + 1]
            d0 = (b - a).normalized(); d1 = (c - b).normalized()
            k = min(bend, (b - a).length * 0.5, (c - b).length * 0.5)
            p0 = b - d0 * k; p1 = b + d1 * k
            for t in range(arc_steps + 1):   # 2차 베지어로 모서리 깎기
                u = t / arc_steps
                path.append(p0 * (1 - u) ** 2 + b * 2 * u * (1 - u) + p1 * u * u)
        path.append(P[-1])
        bm = self.bm; rows = []
        Y = Vector((0, 1, 0))
        for i, q in enumerate(path):
            if i == 0: T2 = path[1] - path[0]
            elif i == len(path) - 1: T2 = path[-1] - path[-2]
            else: T2 = path[i + 1] - path[i - 1]
            T = Vector((T2.x, 0, T2.y)).normalized()
            B = T.cross(Y)
            c = Vector((q.x, y, q.y))
            rows.append([bm.verts.new(c + (Y * math.cos(2 * math.pi * j / segs) + B * math.sin(2 * math.pi * j / segs)) * r)
                         for j in range(segs)])
        new = []
        for i in range(len(rows) - 1):
            a, b = rows[i], rows[i + 1]
            for j in range(segs):
                j1 = (j + 1) % segs
                new.append(bm.faces.new((a[j], a[j1], b[j1], b[j])))
        new.append(bm.faces.new(rows[0])); new.append(bm.faces.new(list(reversed(rows[-1]))))
        bmesh.ops.recalc_face_normals(bm, faces=new)
        for f in new: f.material_index = mat

    def wheel(self, cx, y, cz, R, r, mat, spokes=3, segs=24, tube_segs=8):
        """앞(-Y)을 보는 밸브 핸들 바퀴: 고리 + 살"""
        bm = self.bm; rows = []
        for i in range(segs):
            a = 2 * math.pi * i / segs
            ctr = Vector((cx + R * math.cos(a), y, cz + R * math.sin(a)))
            out = Vector((math.cos(a), 0, math.sin(a)))
            rows.append([bm.verts.new(ctr + (out * math.cos(2 * math.pi * j / tube_segs) +
                                             Vector((0, 1, 0)) * math.sin(2 * math.pi * j / tube_segs)) * r)
                         for j in range(tube_segs)])
        new = []
        for i in range(segs):
            a, b = rows[i], rows[(i + 1) % segs]
            for j in range(tube_segs):
                j1 = (j + 1) % tube_segs
                new.append(bm.faces.new((a[j], a[j1], b[j1], b[j])))
        bmesh.ops.recalc_face_normals(bm, faces=new)
        for f in new: f.material_index = mat
        for k in range(spokes):
            a = 2 * math.pi * k / spokes + math.pi / 2
            M = Matrix.Translation((cx + math.cos(a) * R / 2, y, cz + math.sin(a) * R / 2)) @ \
                Matrix.Rotation(-a, 4, "Y") @ Matrix.Diagonal((R, r * 1.4, r * 1.6, 1))
            self.box_m(M, mat)
        self.cyl((cx, y, cz), "-y", r * 2.2, r * 3, mat, 12)

    def to_object(self, name, collection="Equipment", sharp_angle=35.0):
        bm = self.bm
        bm.normal_update()
        # 스티커 말고는 상자 투영 UV (1 = 1m) — 나중에 금속 텍스처 붙일 때 쓰임
        for f in bm.faces:
            if f in self.decal: continue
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
        remap = {old_i: new_i for new_i, old_i in enumerate(used)}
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
        return ob
