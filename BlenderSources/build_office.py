# build_office.py — 관리실 퓨즈함 + 전선 5종 (conduit_gen.py, office_gen.py를 먼저 불러온 뒤)
# 치수는 실제 크기(m). Unity 가져오기 배율 0.85.
import math


def fuse_panel(g):
    """퓨즈함 (벽) 0.36 x 0.44 — 원점 = 판 뒷면 한가운데. 퓨즈 3개 = 자식 Fuse_1~3 (현우 스택마다 하나씩 사라짐)"""
    OB = g["OB"]; S, C, H, D = g["STEEL"], g["CERAMIC"], g["HAZARD"], g["DARK"]
    base = OB(g)
    base.box(-0.18, 0.18, -0.012, 0.0, -0.22, 0.22, S, 0.004)              # 판
    for sx in (-1, 1):                                                       # 양옆 덧댄 띠 + 고정 구멍
        base.box(sx * 0.15, sx * 0.18, -0.017, -0.012, -0.22, 0.22, S, 0.002)
        for z in (-0.19, 0.19):
            base.cyl((sx * 0.165, -0.0168, z), (sx * 0.165, -0.0182, z), 0.0075, D, 12)
    xs = (-0.10, 0.0, 0.10)
    yc = -0.055                                                              # 퓨즈 중심선 (벽에서 5.5cm)
    for x in xs:
        base.box(x - 0.042, x + 0.042, yc + 0.02, -0.012, 0.115, 0.150, S, 0.003)    # 위 받침 (퓨즈 빠지면 빈 받침)
        base.box(x - 0.042, x + 0.042, yc + 0.02, -0.012, -0.090, -0.055, S, 0.003)  # 아래 받침
        base.box(x - 0.03, x + 0.03, -0.09, -0.012, 0.150, 0.200, S, 0.004)          # 위 집게
        base.screw(x, -0.09, 0.175)
        base.box(x - 0.03, x + 0.03, -0.09, -0.012, -0.165, -0.115, S, 0.004)        # 아래 집게
        base.screw(x, -0.09, -0.140)
        base.cyl((x, yc, 0.200), (x, yc, 0.226), 0.016, S, 16)                        # 커넥터
        base.cyl((x, yc, -0.165), (x, yc, -0.191), 0.016, S, 16)
        p = base.cable([(x, yc, 0.222), (x, yc, 0.27), (x, yc + 0.006, 0.31), (x, -0.02, 0.345), (x, 0.012, 0.36)], 0.012)
        base.tape(p, 0.035, 0.012)
        p = base.cable([(x, yc, -0.187), (x, yc, -0.24), (x, yc + 0.006, -0.285), (x, -0.02, -0.32), (x, 0.012, -0.335)], 0.012)
        base.tape(p, 0.035, 0.012)
    root = base.to_object("Office_FusePanel")
    for i, x in enumerate(xs):                                               # 퓨즈 (따로 뗀 자식)
        f = OB(g)
        f.cyl((x, yc, 0.115), (x, yc, 0.150), 0.034, H, 20, cap_mat=S)      # 위 줄무늬 띠
        f.cyl((x, yc, -0.055), (x, yc, 0.115), 0.026, C, 20)                 # 도자기 몸통
        f.cyl((x, yc, -0.090), (x, yc, -0.055), 0.033, S, 20)                # 아래 금속 고리
        f.cyl((x, yc, -0.115), (x, yc, -0.090), 0.031, H, 20, cap_mat=S)    # 아래 줄무늬 띠
        f.to_object(f"Fuse_{i + 1}", parent=root)
    return root


def wire_drop(g):
    """천장에서 벽 따라 내려오는 전선 2가닥 (원점 = 천장·벽, 아래로 1.6m) — 끝은 벽 속으로"""
    o = g["OB"](g)
    rs = (0.009, 0.012); xs = (-0.018, 0.016)
    for x, r in zip(xs, rs):
        p = o.cable([(x, -r, 0.03), (x, -r, -0.6), (x, -r, -1.2), (x, -r, -1.48), (x, -r * 0.5, -1.55), (x, 0.012, -1.59)], r)
        o.tape(p, 0.5 if r > 0.01 else 0.9, r)
    for z in (-0.35, -0.75, -1.15):
        o.clip_vertical(xs, rs, z)
    return o.to_object("Office_Wire_Drop")


def wire_run(g):
    """벽 따라 가로로 달리는 전선 2가닥 (원점 = 가운데·벽, 폭 2.1m) — 양끝은 벽 속으로"""
    o = g["OB"](g)
    rs = (0.010, 0.008); zs = (0.0, 0.026)
    for z, r in zip(zs, rs):
        p = o.cable([(-1.08, 0.012, z), (-1.03, -r * 0.6, z), (-0.97, -r, z), (-0.5, -r, z), (0.0, -r, z),
                     (0.5, -r, z), (0.97, -r, z), (1.03, -r * 0.6, z), (1.08, 0.012, z)], r)
        o.tape(p, 0.6 if r > 0.009 else 1.4, r)
    for x in (-0.75, -0.25, 0.25, 0.75):
        o.clip_horizontal(zs, rs, x)
    return o.to_object("Office_Wire_Run")


def wire_sag(g):
    """천장에 늘어진 전선 2가닥 (원점 = 천장 가운데) — 벽 없이 공중"""
    o = g["OB"](g)
    S = g["STEEL"]
    o.cable([(-0.7, 0, 0.02), (-0.68, 0, -0.08), (-0.35, -0.02, -0.30), (0.0, -0.03, -0.36),
             (0.35, -0.02, -0.30), (0.68, 0, -0.08), (0.7, 0, 0.02)], 0.012)
    p = o.cable([(-0.5, -0.06, 0.02), (-0.48, -0.06, -0.06), (-0.2, -0.07, -0.22), (0.1, -0.08, -0.26),
                 (0.42, -0.07, -0.18), (0.6, -0.06, -0.05), (0.62, -0.06, 0.02)], 0.008)
    o.tape(p, 0.35, 0.008)
    for x, y in ((-0.7, 0.0), (0.7, 0.0), (-0.5, -0.06), (0.62, -0.06)):    # 천장 고리
        o.cyl((x, y, 0.0), (x, y, -0.012), 0.02, S, 12)
    return o.to_object("Office_Wire_Sag")


def wire_bundle(g):
    """3가닥 묶음 (원점 = 천장·벽, 아래로 1.22m) — 아래에서 10cm 간격으로 벌어져 벽 속으로
       → 퓨즈함 위에 두면 퓨즈 3줄로 들어가는 것처럼 보임 (퓨즈 간격 10cm와 같음)"""
    o = g["OB"](g)
    r = 0.012
    xt = (-0.026, 0.0, 0.026); xb = (-0.10, 0.0, 0.10)
    for a, b in zip(xt, xb):
        p = o.cable([(a, -r, 0.03), (a, -r, -0.5), (a, -r, -0.9), ((a + b) / 2, -r - 0.004, -1.04),
                     (b, -r - 0.008, -1.14), (b, -r * 0.5, -1.19), (b, 0.012, -1.22)], r)
        for s in (0.18, 0.53, 0.88):                                        # 묶음 테이프 (같은 높이에 감김)
            o.tape(p, s, r, 0.03)
    o.clip_vertical(xt, (r, r, r), -0.35)
    o.clip_vertical(xt, (r, r, r), -0.72)
    return o.to_object("Office_Wire_Bundle")


def wire_dangle(g):
    """천장에서 끊어져 덜렁이는 전선 (원점 = 천장) — 끝에 구리선이 드러남 (분위기용)"""
    o = g["OB"](g)
    S, CU = g["STEEL"], g["COPPER"]
    r = 0.011
    pts = [(0, 0, 0.02), (0.01, 0, -0.2), (-0.02, 0.01, -0.5), (0.03, -0.01, -0.8), (0.05, 0.0, -0.95)]
    p = o.cable(pts, r)
    o.tape(p, 0.2, r)
    o.cyl((0, 0, 0.0), (0, 0, -0.012), 0.024, S, 12)                       # 천장 구멍 테두리
    end = p.pos(p.L); T, N, B = p.frame(p.L)
    for k in range(7):                                                       # 벌어진 구리 가닥
        a = 2 * math.pi * k / 7
        side = (N * math.cos(a) + B * math.sin(a))
        q0 = end - T * 0.004 + side * 0.004
        q1 = end + T * 0.028 + side * (0.012 + 0.004 * (k % 3))
        o.cyl(q0, q1, 0.0016, CU, 5)
    return o.to_object("Office_Wire_Dangle")


def build_all(g):
    return [fuse_panel(g), wire_drop(g), wire_run(g), wire_sag(g), wire_bundle(g), wire_dangle(g)]


# ===================== 12-01 추가 베리에이션 =====================
# 흔들리는 것(CableSway): Loop·DanglePair = 시계추(원점 = 매달린 점) / SagBundle = 양끝 고정(앞뒤로만)
# 고정된 것: CeilingRun·Corner·FloorCoil

def wire_loop(g):
    """천장 고리 하나에 고리처럼 늘어진 전선 (원점 = 고리, 아래로 약 0.8m) — 시계추로 흔들기 좋음"""
    o = g["OB"](g)
    r = 0.011
    o.hook(0.0, 0.0)
    p = o.cable([(-0.012, 0, -0.03), (-0.05, 0, -0.25), (-0.11, -0.01, -0.55), (-0.04, -0.02, -0.80),
                 (0.07, -0.01, -0.66), (0.08, 0, -0.35), (0.012, 0, -0.03)], r)
    o.tape(p, 0.5, r)
    o.cyl((0, 0, -0.02), (0, 0, -0.045), 0.016, g["STEEL"], 12)       # 고리에 감긴 매듭 자리
    return o.to_object("Office_Wire_Loop")


def wire_dangle_pair(g):
    """천장 구멍 하나에서 끊어져 늘어진 전선 2가닥 (원점 = 천장, 0.75m·1.15m) — 끝에 구리 가닥"""
    o = g["OB"](g)
    o.cyl((0, 0, 0.0), (0, 0, -0.012), 0.03, g["STEEL"], 12)          # 천장 구멍 테두리
    p = o.cable([(-0.008, 0, 0.02), (-0.01, 0, -0.2), (-0.03, 0.01, -0.45), (-0.02, -0.01, -0.75)], 0.010)
    o.copper_end(p)
    p = o.cable([(0.008, 0, 0.02), (0.015, 0, -0.3), (0.04, -0.01, -0.65), (0.02, 0.01, -0.95), (0.05, 0, -1.15)], 0.012)
    o.tape(p, 0.4, 0.012)
    o.copper_end(p)
    return o.to_object("Office_Wire_DanglePair")


def wire_sag_bundle(g):
    """천장 두 점 사이에 늘어진 3가닥 묶음 (원점 = 천장 가운데, 폭 1.6m) — 앞뒤로 흔들기 좋음"""
    o = g["OB"](g)
    S = g["STEEL"]
    rs = (0.012, 0.010, 0.011)
    for i, (r, dy, low) in enumerate(zip(rs, (-0.02, 0.0, 0.02), (0.48, 0.52, 0.45))):
        p = o.cable([(-0.8, dy, 0.02), (-0.78, dy, -0.08), (-0.42, dy * 1.5, -low * 0.8), (0.0, dy * 2, -low),
                     (0.42, dy * 1.5, -low * 0.8), (0.78, dy, -0.08), (0.8, dy, 0.02)], r)
        for s in (0.45, p.L * 0.5, p.L - 0.45):                       # 묶음 테이프 (같은 자리에 감김)
            o.tape(p, s, r, 0.03)
    for x in (-0.8, 0.8):                                              # 천장 고정판
        o.box(x - 0.04, x + 0.04, -0.04, 0.04, -0.006, 0.0, S, 0.002)
    return o.to_object("Office_Wire_SagBundle")


def wire_ceiling_run(g):
    """천장을 따라 달리는 전선 2가닥 (원점 = 천장 가운데, 길이 2.1m) — 양끝은 천장 속으로"""
    o = g["OB"](g)
    rs = (0.011, 0.009); ys = (-0.02, 0.018)
    for y, r in zip(ys, rs):
        p = o.cable([(-1.08, y, 0.012), (-1.03, y, -r * 0.6), (-0.97, y, -r), (-0.5, y, -r), (0.0, y, -r),
                     (0.5, y, -r), (0.97, y, -r), (1.03, y, -r * 0.6), (1.08, y, 0.012)], r)
        o.tape(p, 0.7 if r > 0.01 else 1.5, r)
    for x in (-0.75, -0.25, 0.25, 0.75):
        o.clip_ceiling_x(ys, rs, x)
    return o.to_object("Office_Wire_CeilingRun")


def wire_corner(g):
    """벽에서 올라와 천장으로 꺾이는 전선 2가닥 (원점 = 벽·천장 모서리) — 벽 아래쪽(1.45m 아래)에서 나와 천장 0.95m 안쪽으로 들어감"""
    o = g["OB"](g)
    rs = (0.011, 0.009); xs = (-0.018, 0.016)
    for x, r in zip(xs, rs):
        p = o.cable([(x, 0.012, -1.45), (x, -r * 0.6, -1.40), (x, -r, -1.30), (x, -r, -0.6), (x, -r, -0.14),
                     (x, -0.03, -r - 0.012), (x, -0.14, -r), (x, -0.5, -r), (x, -0.86, -r), (x, -0.92, -r * 0.6),
                     (x, -0.95, 0.012)], r)
        o.tape(p, 0.35 if r > 0.01 else 1.6, r)
    for z in (-1.05, -0.55):
        o.clip_vertical(xs, rs, z)
    for y in (-0.35, -0.72):
        o.clip_ceiling_y(xs, rs, y)
    return o.to_object("Office_Wire_Corner")


def wire_floor_coil(g):
    """벽에서 나와 바닥에 똬리 튼 전선 (원점 = 벽·바닥, 벽 0.5m 높이에서 나옴)"""
    o = g["OB"](g)
    r = 0.011
    pts = [(0.0, 0.012, 0.50), (0.0, -r * 0.6, 0.47), (0.0, -r, 0.40), (0.0, -r, 0.10), (0.02, -0.05, r + 0.002),
           (0.08, -0.16, r)]
    cx, cy = 0.26, -0.36
    turns = 2.2
    n = 22
    for i in range(n + 1):                                            # 바닥에 느슨한 똬리 (겹치는 곳은 살짝 들림)
        t = i / n
        a = math.pi * 1.1 + t * turns * 2 * math.pi
        rad = 0.19 - 0.07 * t
        z = r + (0.016 if (i % 7) in (3, 4) else 0.0)
        pts.append((cx + rad * math.cos(a), cy + rad * math.sin(a), z))
    pts.append((cx + 0.30, cy - 0.10, r))
    pts.append((cx + 0.42, cy - 0.06, r))
    p = o.cable(pts, r, step=0.025)
    o.tape(p, 0.3, r)
    return o.to_object("Office_Wire_FloorCoil")


def build_more(g):
    return [wire_loop(g), wire_dangle_pair(g), wire_sag_bundle(g), wire_ceiling_run(g), wire_corner(g), wire_floor_coil(g)]


# ===================== 12-01 창고런 환풍구 =====================
def storage_vent(g):
    """관리실 뒤 창고 통로 환풍구 (벽, 원점 = 벽·바닥 가운데) — 벽에서 방 안쪽으로 튀어나온 상자(깊이 0.45m)
       ⚠️ 구멍을 벽 속으로 파면 실제 벽 면이 앞을 막아서 안 보임 → 방 쪽으로 튀어나온 상자 + 깜깜한 안쪽
       덮개 = 자식 Vent_Cover (원점 = 아래쪽 경첩선) — StorageVentCover가 정전 중에 방 쪽으로 툭 떨어뜨려 엶"""
    OB = g["OB"]; S, D = g["STEEL"], g["DARK"]
    o = OB(g)
    W, H, DEP = 0.42, 0.74, 0.42          # 상자 반폭 / 높이 / 깊이
    t = 0.02
    o.box(-W, W, -DEP, 0.0, 0.0, t, S, 0.003)                  # 바닥판
    o.box(-W, W, -DEP, 0.0, H - t, H, S, 0.003)                # 윗판
    o.box(-W, -W + t, -DEP, 0.0, t, H - t, S)                  # 왼판
    o.box(W - t, W, -DEP, 0.0, t, H - t, S)                    # 오른판
    # 안쪽 = 깜깜 (안감 + 뒷면)
    e = 0.002
    o.box(-W + t, W - t, -DEP, -e, t, t + e, D)                # 바닥 안감
    o.box(-W + t, W - t, -DEP, -e, H - t - e, H - t, D)        # 윗판 안감
    o.box(-W + t, -W + t + e, -DEP, -e, t, H - t, D)           # 왼 안감
    o.box(W - t - e, W - t, -DEP, -e, t, H - t, D)             # 오른 안감
    o.box(-W + t, W - t, -0.02, -e, t, H - t, g["VOID"])       # 뒷면 = 완전 검정 (끝이 안 보이는 통로처럼)
    # 앞 테두리 (구멍 0.68 x 0.58, 바닥에서 8cm)
    ox, oz0, oz1 = 0.34, 0.08, 0.66
    fy0, fy1 = -DEP - 0.03, -DEP
    o.box(-0.44, 0.44, fy0, fy1, oz1, 0.76, S, 0.004)          # 위
    o.box(-0.44, 0.44, fy0, fy1, 0.0, oz0, S, 0.004)           # 아래
    o.box(-0.44, -ox, fy0, fy1, oz0, oz1, S, 0.004)            # 왼
    o.box(ox, 0.44, fy0, fy1, oz0, oz1, S, 0.004)              # 오른
    for x in (-0.39, 0.39):
        for z in (0.04, 0.71):
            o.screw(x, fy0, z, 0.01)
    for x in (-0.30, 0.30):                                    # 경첩 받이 (아래 테두리 위)
        o.cyl((x - 0.03, fy0 - 0.012, oz0 + 0.002), (x + 0.03, fy0 - 0.012, oz0 + 0.002), 0.011, S, 10)
    root = o.to_object("Office_StorageVent")

    # 덮개 (원점 = 아래 경첩선: 앞 테두리 바로 앞, 구멍 아래 끝 높이) — 경첩 기준 좌표로 만듦
    hy, hz = fy0 - 0.012, oz0 + 0.002
    c = OB(g)
    cw, ch, ct = 0.355, 0.60, 0.015                            # 반폭 / 높이 / 두께 (구멍보다 살짝 큼)
    c.box(-cw, cw, -ct / 2, ct / 2, 0.0, 0.035, S, 0.002)      # 테두리 아래
    c.box(-cw, cw, -ct / 2, ct / 2, ch - 0.035, ch, S, 0.002)  # 위
    c.box(-cw, -cw + 0.035, -ct / 2, ct / 2, 0.035, ch - 0.035, S, 0.002)   # 왼
    c.box(cw - 0.035, cw, -ct / 2, ct / 2, 0.035, ch - 0.035, S, 0.002)     # 오른
    c.box(-cw + 0.035, cw - 0.035, ct / 2 - 0.002, ct / 2, 0.035, ch - 0.035, D)   # 뒤 바탕 (틈으로 어둡게)
    n = 10
    for k in range(n):                                         # 비스듬한 날개 (루버)
        z = 0.035 + (ch - 0.07) * (k + 0.5) / n
        M = g["Matrix"].Translation((0.0, 0.0, z)) @ g["Matrix"].Rotation(math.radians(-35), 4, "X") @ \
            g["Matrix"].Diagonal(((cw - 0.035) * 2, 0.04, 0.004, 1))
        vs = g["bmesh"].ops.create_cube(c.bm, size=1.0, matrix=M)["verts"]
        c._set(vs, S)
    for x in (-0.30, 0.30):                                    # 경첩 고리
        c.cyl((x - 0.025, 0.0, 0.0), (x + 0.025, 0.0, 0.0), 0.012, S, 10)
    c.box(-0.04, 0.04, -ct / 2 - 0.012, -ct / 2, ch - 0.06, ch - 0.02, S, 0.003)   # 손잡이(위쪽 가운데)
    cov = c.to_object("Vent_Cover", parent=root)
    cov.location = (0.0, hy, hz)
    return root


def build_vent(g):
    return [storage_vent(g)]
