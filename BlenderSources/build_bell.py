# build_bell.py — 비상 종 (12-03 유저 레퍼런스: 덮개 달린 큰 빨간 버튼 상자 → 덮개만 뺌)
#   12-04 유저: "PS2 스타일로 좀 각진 느낌" → 로우폴리로 다시 만듦
#     - 원통 면 수 확 줄임 (버튼·고리 10각, 경첩 6각, 전선 5각) / 볼록한 버튼 윗면 = 2단 각진 돔
#     - 모서리 깎기(bevel) 없음 / 면마다 각지게 보이게 (스무딩 끔 = flat shading)
#     - 잔 디테일은 줄이고 큼직하게 (옆 빗살 6개, 앞 홈 2개)
#   conduit_gen.py, office_gen.py를 먼저 불러온 뒤 실행 (build_office.py와 같은 방식)
#   치수 = 실제 크기(m) — 몸통 12 x 16cm, 높이 약 5.5cm, 버튼 지름 5.5cm. Unity 가져오기 배율 0.85
#   원점 = 바닥 한가운데 (책상에 그대로 놓기 / 벽에 달려면 Unity에서 X -90)
#   앞(홈 2개 있는 경사면) = -Y (Unity +Z), 뒤 = 경첩 받침 + 전선, 위 = +Z
#   빨간 버튼 = 자식 Bell_Button (원점 = 버튼 아래 = 눌리는 축) — EmergencyBellModel이 눌림·빛남에 씀
#   ⚠️ 이름(Office_EmergencyBell / Bell_Button)·원점·버튼 위치는 바꾸지 말 것 — 씬에 놓은 모델·스크립트가 그대로 씀
import math

FLAT = 1.0          # to_object 각진 기준 각도 — 1도 = 거의 모든 모서리가 각짐 (PS2식 flat shading)
SEG_BIG = 10        # 버튼·버튼 고리
SEG_SMALL = 6       # 경첩·핀·전선 보호 고무
SEG_CABLE = 5       # 전선 단면


def _frustum(o, bot, top, mat):
    """바닥 사각형 → 윗면 사각형 기둥 (앞뒤 경사면용). bot/top = (x0, x1, y0, y1, z)"""
    bm = o.bm
    bx0, bx1, by0, by1, bz = bot
    tx0, tx1, ty0, ty1, tz = top
    b = [bm.verts.new(p) for p in ((bx0, by0, bz), (bx1, by0, bz), (bx1, by1, bz), (bx0, by1, bz))]
    t = [bm.verts.new(p) for p in ((tx0, ty0, tz), (tx1, ty0, tz), (tx1, ty1, tz), (tx0, ty1, tz))]
    faces = [bm.faces.new(list(reversed(b))), bm.faces.new(t)]
    for i in range(4):
        j = (i + 1) % 4
        faces.append(bm.faces.new((b[i], b[j], t[j], t[i])))
    for f in faces:
        f.material_index = mat


def _tilted_box(o, center, rot_x_deg, size, mat):
    """X축으로 기울인 상자 — 옆면 빗살·앞면 홈용. size = (x, y, z)"""
    M = o.g["Matrix"].Translation(center) @ o.g["Matrix"].Rotation(math.radians(rot_x_deg), 4, "X") @ \
        o.g["Matrix"].Diagonal((size[0], size[1], size[2], 1))
    vs = o.g["bmesh"].ops.create_cube(o.bm, size=1.0, matrix=M)["verts"]
    o._set(vs, mat)


def _dome(o, cx, cy, z0, a, h, mat, segs=SEG_BIG, rings=2):
    """볼록한 버튼 윗면 — 로우폴리: 고리 2단 + 꼭대기 한 점 (각진 돔)"""
    bm = o.bm
    R = (a * a + h * h) / (2 * h)
    zc = z0 + h - R
    tmax = math.asin(a / R)
    ringsv = []
    for i in range(rings):
        th = tmax * (1 - i / rings)
        r = R * math.sin(th); z = zc + R * math.cos(th)
        ringsv.append([bm.verts.new((cx + r * math.cos(2 * math.pi * j / segs),
                                     cy + r * math.sin(2 * math.pi * j / segs), z)) for j in range(segs)])
    top = bm.verts.new((cx, cy, z0 + h))
    for i in range(rings - 1):
        A, B = ringsv[i], ringsv[i + 1]
        for j in range(segs):
            j1 = (j + 1) % segs
            bm.faces.new((A[j], A[j1], B[j1], B[j])).material_index = mat
    L = ringsv[-1]
    for j in range(segs):
        bm.faces.new((L[j], L[(j + 1) % segs], top)).material_index = mat


def emergency_bell(g):
    OB = g["OB"]
    K, RED, S, C, V = g["BELL_BLACK"], g["BELL_RED"], g["STEEL"], g["CERAMIC"], g["VOID"]
    o = OB(g)

    # ── 몸통 ──
    o.box(-0.061, 0.061, -0.083, 0.081, 0.0, 0.006, K)                         # 바닥 받침 (살짝 넓음)
    W = 0.058
    _frustum(o, (-W, W, -0.080, 0.078, 0.006), (-W, W, -0.068, 0.072, 0.032), K)   # 앞뒤가 비스듬한 본체

    # 옆면 빗살 — 큼직하게 6개씩
    for sx in (-1, 1):
        n = 6
        for k in range(n):
            yc = -0.055 + 0.110 * k / (n - 1)
            _tilted_box(o, (sx * (W + 0.001), yc, 0.019), 40, (0.002, 0.007, 0.024), K)

    # 앞 경사면 홈 2개
    th = math.degrees(math.atan2(0.012, 0.026))                                 # 앞면 기울기
    nrm = (0.0, -math.cos(math.radians(th)), math.sin(math.radians(th)))         # 앞면 바깥 방향
    for x in (-0.020, 0.020):
        c = (x, -0.074 + nrm[1] * 0.0005, 0.019 + nrm[2] * 0.0005)
        _tilted_box(o, c, -th, (0.007, 0.0015, 0.022), V)

    # ── 윗면 ──
    o.box(-0.050, 0.050, -0.062, 0.050, 0.032, 0.038, K)                       # 올라온 윗판
    bx, by = 0.0, -0.018                                                       # 버튼 중심
    fo, fi = 0.039, 0.034                                                      # 버튼 둘레 사각 테 (바깥/안쪽 반폭)
    zt0, zt1 = 0.038, 0.042
    o.box(bx - fo, bx + fo, by - fo, by - fi, zt0, zt1, K)
    o.box(bx - fo, bx + fo, by + fi, by + fo, zt0, zt1, K)
    o.box(bx - fo, bx - fi, by - fi, by + fi, zt0, zt1, K)
    o.box(bx + fi, bx + fo, by - fi, by + fi, zt0, zt1, K)
    o.cyl((bx, by, 0.038), (bx, by, 0.046), 0.031, K, SEG_BIG)                 # 버튼 밑 검은 고리

    # ── 뒤: 경첩 받침 (덮개는 뺐지만 경첩 자리는 남김) ──
    o.box(-0.052, 0.052, 0.050, 0.074, 0.032, 0.051, K)
    for sx in (-1, 1):
        o.cyl((sx * 0.028, 0.054, 0.0525), (sx * 0.046, 0.054, 0.0525), 0.0045, K, SEG_SMALL)   # 경첩 고리
    o.cyl((0.052, 0.062, 0.042), (0.054, 0.062, 0.042), 0.003, S, SEG_SMALL)                   # 옆 핀 머리

    # ── 전선 (뒤로 나와서 바닥으로) — 마디 큼직하게 ──
    o.cyl((0.0, 0.074, 0.014), (0.0, 0.088, 0.014), 0.005, K, SEG_SMALL)       # 전선 보호 고무
    o.cable([(0.0, 0.080, 0.014), (0.0, 0.098, 0.013), (0.008, 0.125, 0.006),
             (0.025, 0.16, 0.0035), (0.03, 0.20, 0.0035)], 0.003, C, SEG_CABLE, 0.03)

    root = o.to_object("Office_EmergencyBell", sharp_angle=FLAT)

    # ── 빨간 버튼 (따로 뗀 자식, 원점 = 버튼 밑동 가운데) ──
    b = OB(g)
    b.cyl((0.0, 0.0, -0.002), (0.0, 0.0, 0.006), 0.0275, RED, SEG_BIG)        # 짧은 원통
    _dome(b, 0.0, 0.0, 0.006, 0.0275, 0.009, RED)                              # 각진 윗면
    btn = b.to_object("Bell_Button", sharp_angle=FLAT, parent=root)
    btn.location = (bx, by, 0.046)
    return root


def build_bell(g):
    return [emergency_bell(g)]
