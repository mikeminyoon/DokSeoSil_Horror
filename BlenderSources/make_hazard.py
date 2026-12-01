# make_hazard.py — 노랑·검정 경고 줄무늬 (퓨즈 띠·전선 테이프용, 512x128, 가로로 반복)
# 실행: uv run --with pillow python3 make_hazard.py <출력.png>
import sys, random
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
W, H = 512, 128
img = Image.new("RGB", (W, H), (20, 20, 20))
d = ImageDraw.Draw(img)
YEL = (232, 182, 28)
step = 64                      # 줄 하나 + 틈 하나 (가로 반복이 끊기지 않게 W의 약수)
for k in range(-4, W // step + 4):
    x0 = k * step
    d.polygon([(x0, H), (x0 + step // 2, H), (x0 + step // 2 + H, 0), (x0 + H, 0)], fill=YEL)

rnd = random.Random(3)
ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
od = ImageDraw.Draw(ov)
for _ in range(1400):          # 때·긁힘
    x, y = rnd.randrange(W), rnd.randrange(H)
    r = rnd.choice((1, 1, 2, 2, 3))
    od.ellipse((x - r, y - r, x + r, y + r), fill=(25, 20, 15, rnd.randrange(30, 120)))
for _ in range(60):            # 벗겨진 자국 (금속 회색)
    x, y = rnd.randrange(W), rnd.randrange(H)
    w = rnd.randrange(3, 12)
    od.ellipse((x - w, y - 2, x + w, y + 2), fill=(120, 118, 112, rnd.randrange(80, 170)))
ov = ov.filter(ImageFilter.GaussianBlur(0.7))
img.paste(ov, (0, 0), ov)
img.save(OUT)
print("saved", OUT)
