# build_conduits.py — 전기실 주름관 세트 만들기 (conduit_gen.py를 먼저 불러온 뒤 실행)
#   A Hang(S자 늘어짐) / B Loop(U자 처짐) / C Wall(벽 직관 + 클램프) — 굵기 Thin·Mid·Thick
#   E Bundle(묶음 3·5가닥) / Curtain(폭 1.5m 관 커튼 덩어리 2종)
# 숫자(seed)를 바꾸면 모양이 달라짐. 다시 실행하면 같은 이름 오브젝트를 덮어씀.

def build_all(g):
    Builder, path_hang, path_loop, path_wall = g["Builder"], g["path_hang"], g["path_loop"], g["path_wall"]
    offset, bundle_xs, peak_r = g["offset"], g["bundle_xs"], g["peak_r"]
    made = []

    # 보기 좋게 나란히 놓을 자리 (내보낼 땐 원점으로 옮겨서 내보냄)
    def place(ob, col, row):
        ob.location = (col * 1.6, row * 2.2, 0)
        made.append(ob)

    sizes = ["Thin", "Mid", "Thick"]

    # A: S자 늘어짐
    for i, sz in enumerate(sizes):
        b = Builder(); b.conduit(path_hang(sz, seed=11 + i), sz)
        place(b.to_object(f"Conduit_Hang_{sz}"), i, 0)

    # B: U자 처짐 (굵을수록 덜 처짐)
    loops = {"Thin": (1.0, 1.35), "Mid": (1.4, 1.75), "Thick": (1.8, 2.15)}
    for i, sz in enumerate(sizes):
        span, low = loops[sz]
        b = Builder(); b.conduit(path_loop(sz, span, low, seed=21 + i), sz)
        place(b.to_object(f"Conduit_Loop_{sz}"), i + 3, 0)

    # C: 벽 따라 곧게 + 클램프 2개
    for i, sz in enumerate(sizes):
        b = Builder(); b.conduit(path_wall(sz, 0.0, "floor_out", seed=31 + i), sz)
        for z in (2.6, 1.4):
            b.wall_strap([(0.0, peak_r(sz))], z)
        place(b.to_object(f"Conduit_Wall_{sz}"), i, 1)

    # E: 묶음 (한 클램프로 같이 묶음)
    for k, (name, szs) in enumerate((("Conduit_Bundle_3", ["Mid", "Thick", "Thin"]),
                                     ("Conduit_Bundle_5", ["Thin", "Thick", "Mid", "Thin", "Mid"]))):
        xs, rs = bundle_xs(szs)
        b = Builder()
        for j, (sz, x) in enumerate(zip(szs, xs)):
            bottom = "into_floor" if j % 2 == 0 else "floor_out"
            b.conduit(path_wall(sz, x, bottom, seed=41 + j, side=0.0), sz)
        for z in (2.6, 1.4):
            b.wall_strap(list(zip(xs, rs)), z)
        place(b.to_object(name), 3 + k * 1.2, 1)

    # Curtain: 폭 1.5m, 벽(y=0)에서 방 안쪽으로 약 0.55m 두께 (줄끼리 안 겹치게 띄움)
    def curtain(name, seed):
        import random
        rnd = random.Random(seed)
        b = Builder()
        # 뒷줄: 벽에 붙은 직관 (각자 클램프)
        back = [("Thick", -0.62), ("Mid", -0.36), ("Thin", -0.18), ("Mid", 0.12), ("Thin", 0.34), ("Thick", 0.6)]
        rnd.shuffle(back)
        xs = sorted(x for _, x in back)
        for (sz, _), x in zip(back, xs):
            b.conduit(path_wall(sz, x, "into_floor", seed=rnd.randint(0, 999)), sz)
            for z in (rnd.uniform(2.3, 2.8), rnd.uniform(1.1, 1.6)):
                b.wall_strap([(x, peak_r(sz))], z)
        # 가운데 줄: S자 늘어짐 2가닥
        for sz, x in (("Mid", rnd.uniform(-0.45, -0.25)), ("Thin", rnd.uniform(0.2, 0.4))):
            b.conduit(offset(path_hang(sz, seed=rnd.randint(0, 999), dy_max=0.02), dx=x, dy=-0.24), sz)
        # 앞줄: U자 처짐 2가닥 (서로 다른 높이)
        b.conduit(offset(path_loop("Mid", 1.1, rnd.uniform(1.7, 2.0), seed=rnd.randint(0, 999)),
                         dx=rnd.uniform(-0.25, -0.15), dy=-0.44), "Mid")
        b.conduit(offset(path_loop("Thick", 0.9, rnd.uniform(2.05, 2.3), seed=rnd.randint(0, 999)),
                         dx=rnd.uniform(0.2, 0.3), dy=-0.50), "Thick")
        return b.to_object(name)

    place(curtain("Conduit_Curtain_01", 101), 6, 0.5)
    place(curtain("Conduit_Curtain_02", 202), 7.3, 0.5)
    return made
