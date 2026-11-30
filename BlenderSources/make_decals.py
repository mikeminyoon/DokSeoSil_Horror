# make_decals.py — 전기 장비 스티커 아틀라스 (1024x1024) 만들기
# 실행: uv run --with pillow python3 make_decals.py <출력.png>
# 칸 배치(픽셀, 왼쪽 위 기준)는 equip_gen.py의 ATLAS와 같아야 함
import sys, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1]
FONT = "/System/Library/Fonts/AppleSDGothicNeo.ttc"
def F(size, bold=True): return ImageFont.truetype(FONT, size, index=6 if bold else 2)

S = 1024
img = Image.new("RGB", (S, S), (40, 40, 40))
d = ImageDraw.Draw(img)
rnd = random.Random(7)

YEL = (246, 214, 30); BLK = (20, 20, 20); RED = (200, 40, 38); WHITE = (238, 236, 228)

def text_c(cx, cy, s, font, fill):
    b = d.textbbox((0, 0), s, font=font)
    d.text((cx - (b[2] - b[0]) / 2 - b[0], cy - (b[3] - b[1]) / 2 - b[1]), s, font=font, fill=fill)

def grime(x0, y0, x1, y1, n=900, alpha=40):
    # 오래된 스티커 느낌: 점점이 때 + 가장자리 얼룩
    ov = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    for _ in range(n):
        x = rnd.randrange(0, x1 - x0); y = rnd.randrange(0, y1 - y0)
        r = rnd.choice((1, 1, 1, 2, 3))
        od.ellipse((x - r, y - r, x + r, y + r), fill=(30, 25, 20, rnd.randrange(alpha // 3, alpha)))
    ov = ov.filter(ImageFilter.GaussianBlur(0.6))
    img.paste(ov, (x0, y0), ov)

def bolt(cx, cy, h, fill):
    # 번개 (아래로 뾰족)
    w = h * 0.42
    pts = [(cx + 0.10 * w, cy - 0.50 * h), (cx - 0.38 * w, cy + 0.06 * h), (cx - 0.02 * w, cy + 0.04 * h),
           (cx - 0.22 * w, cy + 0.50 * h), (cx + 0.40 * w, cy - 0.10 * h), (cx + 0.04 * w, cy - 0.08 * h),
           (cx + 0.30 * w, cy - 0.50 * h)]
    d.polygon(pts, fill=fill)

def warn_tri(x0, y0, x1, y1, border):
    # 삼각형 꼭짓점 = 칸의 아래 양끝 + 위 가운데 (모델 삼각형 UV와 같음)
    pts = [(x0, y1), (x1, y1), ((x0 + x1) / 2, y0)]
    d.polygon(pts, fill=BLK)
    cx = (x0 + x1) / 2; cy = (y0 + 2 * y1) / 3
    k = 1 - border
    d.polygon([(cx + (px - cx) * k, cy + (py - cy) * k) for px, py in pts], fill=YEL)
    bolt(cx, cy + (y1 - y0) * 0.02, (y1 - y0) * 0.5, BLK)

# ① 경고 삼각형 (0,0)-(512,444) — 정삼각형 비율
warn_tri(0, 0, 512, 444, 0.16)
grime(0, 0, 512, 444, 500, 30)

# ② 위험 명판 (512,0)-(1024,256): 흰 판 + 빨간 띠 "위 험" + "고압전기"
x0, y0, x1, y1 = 512, 0, 1024, 256
d.rectangle((x0, y0, x1 - 1, y1 - 1), fill=WHITE)
d.rectangle((x0 + 8, y0 + 8, x1 - 9, y1 - 9), outline=BLK, width=4)
d.rectangle((x0 + 16, y0 + 16, x1 - 17, y0 + 96), fill=RED)
text_c((x0 + x1) / 2, y0 + 56, "위    험", F(60), WHITE)
text_c((x0 + x1) / 2, y0 + 152, "고압전기", F(74), BLK)
text_c((x0 + x1) / 2, y0 + 218, "관계자 외 출입금지", F(30, False), BLK)
grime(x0, y0, x1, y1, 900, 50)

# ③ 스테인리스 경고 명판 (512,256)-(1024,512): 은색 + 왼쪽 삼각형 + 오른쪽 "경 고" 띠
x0, y0, x1, y1 = 512, 256, 1024, 512
for y in range(y0, y1):
    g = 168 + int(18 * math.sin(y * 0.9) * 0.3) + rnd.randrange(-6, 6)
    d.line((x0, y, x1, y), fill=(g, g + 2, g + 6))
for _ in range(300):   # 헤어라인
    y = rnd.randrange(y0, y1); g = rnd.randrange(150, 200)
    d.line((x0, y, x1, y), fill=(g, g + 2, g + 6))
d.rectangle((x0 + 6, y0 + 6, x1 - 7, y1 - 7), outline=(90, 92, 96), width=3)
d.line((x0 + 200, y0 + 18, x0 + 200, y1 - 18), fill=(90, 92, 96), width=2)
warn_tri(x0 + 22, y0 + 52, x0 + 182, y0 + 191, 0.16)
d.rectangle((x0 + 212, y0 + 18, x1 - 18, y0 + 78), fill=RED)
text_c(x0 + 330, y0 + 40, "경   고", F(36), WHITE)
text_c(x0 + 330, y0 + 68, "WARNING", F(14), WHITE)
text_c(x0 + 362, y0 + 120, "고압전기 경고", F(40), BLK)
text_c(x0 + 362, y0 + 152, "High Voltage electric", F(15), BLK)
text_c(x0 + 362, y0 + 190, "접촉 시 전기적 충격과 화상 위험이", F(17, False), BLK)
text_c(x0 + 362, y0 + 212, "있으므로 허가된 자 이외에 접근 금지함", F(17, False), BLK)
grime(x0, y0, x1, y1, 600, 45)

# ④ 계기판 눈금 3종 (0,512)-(256,768) / (256,512)-(512,768) / (0,768)-(256,1024)
def dial(x0, y0, label, maxv, needle_t, red_from):
    cx, cy, R = x0 + 128, y0 + 128, 124
    d.rectangle((x0, y0, x0 + 255, y0 + 255), fill=(25, 25, 25))
    d.ellipse((cx - R, cy - R, cx + R, cy + R), fill=(226, 224, 214))
    a0, a1 = 225, -45   # 왼쪽 아래 → 오른쪽 아래 (도, 수학 각도)
    def P(t, r):
        a = math.radians(a0 + (a1 - a0) * t)
        return cx + r * math.cos(a), cy - r * math.sin(a)
    # 빨간 위험 구간
    for i in range(60):
        t = red_from + (1 - red_from) * i / 60; t2 = red_from + (1 - red_from) * (i + 1) / 60
        d.line((P(t, 96), P(t2, 96)), fill=RED, width=10)
    for i in range(51):
        t = i / 50; big = i % 5 == 0
        d.line((P(t, 106), P(t, 92 if big else 100)), fill=BLK, width=3 if big else 1)
    for i in range(6):
        t = i / 5
        x, y = P(t, 74); text_c(x, y, str(int(maxv * t)), F(20), BLK)
    text_c(cx, cy + 46, label, F(18, False), BLK)
    x, y = P(needle_t, 98)
    d.line((cx, cy, x, y), fill=BLK, width=5)
    d.ellipse((cx - 10, cy - 10, cx + 10, cy + 10), fill=BLK)
    grime(x0, y0, x0 + 256, y0 + 256, 250, 40)
dial(0, 512, "kgf/cm²", 10, 0.38, 0.8)
dial(256, 512, "V", 500, 0.76, 0.85)
dial(0, 768, "A", 100, 0.55, 0.8)

# ⑤ 디지털 표시창 (256,768)-(512,896)
x0, y0 = 256, 768
d.rectangle((x0, y0, x0 + 255, y0 + 127), fill=(6, 18, 10))
text_c(x0 + 112, y0 + 62, "380", F(78), (90, 255, 130))
text_c(x0 + 222, y0 + 84, "V", F(30), (90, 255, 130))

# ⑥ 이름표 (512 폭 x 128 높이) + 작은 것 하나
def label(x0, y0, w, h, main, sub):
    d.rectangle((x0, y0, x0 + w - 1, y0 + h - 1), fill=(222, 218, 200))
    d.rectangle((x0 + 5, y0 + 5, x0 + w - 6, y0 + h - 6), outline=BLK, width=3)
    for sx in (x0 + 16, x0 + w - 16):   # 리벳
        d.ellipse((sx - 6, y0 + h / 2 - 6, sx + 6, y0 + h / 2 + 6), fill=(120, 120, 120))
    if sub:
        text_c(x0 + w * 0.40, y0 + h / 2, main, F(int(h * 0.52)), BLK)
        text_c(x0 + w * 0.76, y0 + h / 2, sub, F(int(h * 0.36), False), BLK)
    else:
        text_c(x0 + w / 2, y0 + h / 2, main, F(int(h * 0.52)), BLK)
    grime(x0, y0, x0 + w, y0 + h, 300, 45)
label(512, 512, 512, 128, "제어반", "MCC-1")
label(512, 640, 512, 128, "단자함", "JB-03")
label(512, 768, 512, 128, "분전반", "LP-1")
label(512, 896, 512, 128, "점 검 구", None)
label(256, 896, 256, 64, "제어반 CP-2", None)
label(0, 448, 256, 64, "주배전반 MDP", None)

img.save(OUT)
print("saved", OUT)
