# build_props.py — 빨간 램프 패널 + 천장 등 (equip_gen.py, conduit_gen.py를 먼저 불러온 뒤)
#   Elec_LampPanel: 바닥에 섬(관들이 바닥까지), 원점 = 바닥·벽 가운데. 램프 재질 = Panel_Lamp (BreakerStatusLamps가 색을 바꿈)
#   Elec_CeilingLight_Long / _Short: 꺼진 천장 등. 원점 = 천장에 붙는 점(위), 아래로 매달림
import math
from mathutils import Matrix


def lamp_panel(g, cg):
    EB = g["EB"]
    M_, D, B, PB, PL = g["METAL"], g["DARK"], g["BLACK"], g["PANEL_BODY"], g["PANEL_LAMP"]
    e = EB()
    # 몸통 (검붉은 도장)
    e.box(-0.55, 0.55, -0.36, 0.0, 0.92, 1.52, PB, 0.012)
    e.box(-0.565, 0.565, -0.375, 0.0, 1.52, 1.555, PB, 0.006)          # 뚜껑
    e.box(-0.565, 0.565, -0.375, 0.0, 0.895, 0.92, PB, 0.005)          # 아래 테
    yf = -0.36
    for z in (1.495, 0.945):                                            # 볼트
        for x in (-0.52, -0.26, 0.0, 0.26, 0.52):
            e.cyl((x, yf - 0.004, z), "-y", 0.011, 0.008, D, 6)
    for x in (-0.525, 0.525):
        e.cyl((x, yf - 0.004, 1.22), "-y", 0.011, 0.008, D, 6)
    # 위: 퓨즈 창
    e.box(-0.44, 0.44, yf - 0.0008, yf, 1.33, 1.475, D)
    for (x0, x1, z0, z1) in ((-0.452, 0.452, 1.475, 1.487), (-0.452, 0.452, 1.318, 1.33),
                             (-0.452, -0.44, 1.33, 1.475), (0.44, 0.452, 1.33, 1.475)):
        e.box(x0, x1, yf - 0.012, yf, z0, z1, M_)
    for i in range(6):
        x = -0.36 + i * 0.144
        e.cyl((x, yf - 0.03, 1.4025), "x", 0.017, 0.085, B, 12)
        for s in (-1, 1):
            e.cyl((x + s * 0.05, yf - 0.03, 1.4025), "x", 0.02, 0.014, M_, 12)
            e.box(x + s * 0.05 - 0.005, x + s * 0.05 + 0.005, yf - 0.03, yf, 1.385, 1.395, M_)
    # 가운데: 빨간 램프 4개 + 아래 토글 스위치
    for cx in (-0.33, -0.11, 0.11, 0.33):
        cz = 1.20
        e.box(cx - 0.065, cx + 0.065, yf - 0.008, yf, cz - 0.065, cz + 0.065, D, 0.003)
        for sx in (-0.05, 0.05):
            for sz in (-0.05, 0.05):
                e.screw(cx + sx, yf - 0.008, cz + sz, 0.005)
        e.ring(cx, cz, yf - 0.008, yf - 0.026, 0.037, 0.047, M_)
        e.cyl((cx, yf - 0.017, cz), "-y", 0.037, 0.018, PL, 20)
        e.cyl((cx, yf - 0.030, cz), "-y", 0.028, 0.008, PL, 20)
        e.cyl((cx, yf - 0.036, cz), "-y", 0.017, 0.004, PL, 16)
        tz = 1.075
        e.box(cx - 0.018, cx + 0.018, yf - 0.004, yf, tz - 0.028, tz + 0.028, M_, 0.002)
        a = math.radians(35)
        dy, dz = -math.cos(a), -math.sin(a)
        c = (cx, yf - 0.004 + dy * 0.022, tz + dz * 0.022)
        e.box_m(Matrix.Translation(c) @ Matrix.Rotation(a, 4, "X") @ Matrix.Diagonal((0.012, 0.045, 0.012, 1)), B, 0.002)
    # 아래: 환기 그릴 2묶음 + 가운데 명판
    for gx0, gx1 in ((-0.48, -0.14), (0.14, 0.48)):
        e.box(gx0, gx1, yf - 0.0008, yf, 0.955, 1.025, D)
        for k in range(12):
            x = gx0 + (gx1 - gx0) * (k + 0.5) / 12
            e.box(x - 0.004, x + 0.004, yf - 0.01, yf, 0.958, 1.022, M_)
    e.box(-0.12, 0.12, yf - 0.004, yf, 0.96, 1.02, M_, 0.002)
    e.decal_quad(0.0, yf - 0.0045, 0.99, 0.20, 0.05, "lbl_mdp")
    # 오른쪽 옆: 차단 레버
    e.box(0.55, 0.585, -0.29, -0.10, 1.10, 1.40, D, 0.004)
    e.cyl((0.60, -0.195, 1.30), "x", 0.03, 0.03, B, 16)
    e.box(0.592, 0.612, -0.215, -0.175, 1.13, 1.30, B, 0.004)
    e.box(0.585, 0.62, -0.225, -0.165, 1.10, 1.14, PB, 0.006)
    # 아래로 바닥까지 관 5가닥
    xs = (-0.38, -0.24, -0.10, 0.18, 0.34); rs = (0.022, 0.022, 0.026, 0.022, 0.03); yp = -0.17
    for x, r in zip(xs, rs):
        e.cyl((x, yp, 0.4375), "z", r, 0.915, D, 12)
        e.cyl((x, yp, 0.887), "z", r + 0.012, 0.016, M_, 6)
        e.cyl((x, yp, 0.45), "z", r + 0.005, 0.04, M_, 12)
        e.cyl((x, yp, 0.005), "z", r + 0.02, 0.01, D, 12)
    for x in (-0.43, 0.40):                                              # 관 고정대
        e.box(x - 0.015, x + 0.015, -0.215, 0.0, 0.58, 0.62, M_)
    e.box(-0.45, 0.42, -0.215, -0.203, 0.585, 0.615, M_, 0.002)
    # 왼쪽: 밸브 달린 관 (옆으로 나와 꺾여 바닥으로)
    yv = -0.18
    e.pipe_xz([(-0.55, 1.30), (-0.80, 1.30), (-0.80, -0.02)], 0.028, D, yv, segs=12, bend=0.09)
    e.cyl((-0.56, yv, 1.30), "x", 0.042, 0.02, M_, 6)
    e.cyl((-0.80, yv, 0.85), "z", 0.05, 0.14, D, 12)                    # 밸브 몸통
    for z in (0.927, 0.773):
        e.cyl((-0.80, yv, z), "z", 0.056, 0.014, M_, 12)
    e.cyl((-0.80, yv - 0.08, 0.85), "-y", 0.009, 0.06, M_, 8)           # 축
    e.wheel(-0.80, yv - 0.11, 0.85, 0.075, 0.008, PB)                   # 핸들 바퀴
    e.cyl((-0.80, -0.228, 1.10), "-y", 0.01, 0.04, M_, 8)               # 압력계
    e.cyl((-0.80, -0.2605, 1.10), "-y", 0.045, 0.025, M_, 20)
    e.decal_disc(-0.80, -0.2735, 1.10, 0.038, "dial1")
    e.ring(-0.80, 1.10, -0.273, -0.279, 0.038, 0.045, M_)
    e.box(-0.815, -0.785, -0.15, 0.0, 0.38, 0.42, M_)                   # 관 고정대
    e.box(-0.84, -0.76, -0.215, -0.205, 0.385, 0.415, M_, 0.002)
    ob = e.to_object("Elec_LampPanel")

    # 뚜껑 위로 휘어진 케이블 2가닥 (주름관 생성기 재사용) → 한 오브젝트로 합침
    cb = cg["Builder"]()
    cb.conduit([(-0.42, -0.20, 1.535), (-0.42, -0.20, 1.62), (-0.34, -0.21, 1.73), (-0.20, -0.20, 1.745),
                (-0.10, -0.19, 1.64), (-0.10, -0.19, 1.535)], "Thin")
    cb.conduit([(0.08, -0.15, 1.535), (0.08, -0.15, 1.64), (0.18, -0.16, 1.78), (0.34, -0.17, 1.76),
                (0.44, -0.18, 1.63), (0.44, -0.18, 1.535)], "Thin")
    cab = cb.to_object("tmp_panel_cables", collection="Equipment")
    import bpy
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True); cab.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.join()
    return ob


def ceiling_light(g, L, name):
    EB = g["EB"]; M_, D, DF = g["METAL"], g["DARK"], g["DIFFUSER"]
    W = 0.32
    e = EB()
    e.box(-L / 2, L / 2, -W / 2, W / 2, -0.225, -0.155, M_, 0.008)       # 몸통
    e.box(-L * 0.3, L * 0.3, -0.06, 0.06, -0.155, -0.13, D, 0.004)      # 위 안정기 상자
    lip = 0.022
    for s in (-1, 1):                                                   # 아래 테두리
        e.box(-L / 2, L / 2, s * (W / 2 - lip), s * W / 2, -0.233, -0.225, M_)
        e.box(s * (L / 2 - lip), s * L / 2, -(W / 2 - lip), W / 2 - lip, -0.233, -0.225, M_)
        e.box(s * L / 2, s * (L / 2 + 0.015), -(W / 2 + 0.005), W / 2 + 0.005, -0.235, -0.15, M_, 0.004)  # 끝 캡
    e.box(-(L / 2 - lip), L / 2 - lip, -(W / 2 - lip), W / 2 - lip, -0.229, -0.226, DF)  # 확산판
    nbar = 3 if L > 1.0 else 1
    for k in range(nbar):                                               # 가로 살
        x = -L / 2 + L * (k + 1) / (nbar + 1)
        e.box(x - 0.006, x + 0.006, -(W / 2 - lip), W / 2 - lip, -0.233, -0.229, D)
    hx = L / 2 - 0.15 if L > 1.0 else 0.15
    for s in (-1, 1):                                                   # 매다는 봉 + 천장 받침
        e.cyl((s * hx, 0, -0.0825), "z", 0.006, 0.145, M_, 8)
        e.cyl((s * hx, 0, -0.006), "z", 0.045, 0.012, M_, 16)
        e.cyl((s * hx, 0, -0.149), "z", 0.015, 0.012, M_, 12)
    return e.to_object(name)


def build_all(g, cg):
    return [lamp_panel(g, cg), ceiling_light(g, 1.25, "Elec_CeilingLight_Long"),
            ceiling_light(g, 0.65, "Elec_CeilingLight_Short")]
