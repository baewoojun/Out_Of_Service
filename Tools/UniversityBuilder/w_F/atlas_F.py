# 그룹 F 그림판 1024x1024: 카페 칠판, 식단표, 매점 안내, 공연 포스터, 낙서판, 사진 8장, 과자·컵면·캔, 주방 표지
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter
S = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
NOTO = S + '/g/Assets/OutOfService/UI/Fonts/NotoSansKR.ttf'
rng = np.random.default_rng(5); random.seed(5)
def F(sz, w=700):
    f = ImageFont.truetype(NOTO, int(sz))
    try: f.set_variation_by_axes([w])
    except Exception: pass
    return f
N = 1024; im = Image.new('RGB', (N, N), (30, 30, 32))
def cell(x, y, w, h, bg, ss=2): c = Image.new('RGB', (w * ss, h * ss), bg); return c, ImageDraw.Draw(c)
def put(c, x, y, w, h): im.paste(c.resize((w, h), Image.LANCZOS), (x, y))
def jit(c, x, y, t, sz, col, w=500, amp=1.0, anchor='l'):     # 손으로 쓴 것처럼 한 글자씩 흔들어 쓴다
    f = F(sz, w); W = sum(f.getlength(ch) for ch in t)
    if anchor == 'm': x -= W / 2
    for ch in t:
        L = f.getlength(ch); g = Image.new('L', (int(sz * 2), int(sz * 2)), 0); ImageDraw.Draw(g).text((sz * .4, sz * .2), ch, font=f, fill=255)
        g = g.rotate(random.uniform(-6, 6) * amp, resample=Image.BICUBIC); g = g.resize((g.width, int(g.height * random.uniform(.94, 1.06)))); c.paste(Image.new('RGB', g.size, col), (int(x - sz * .4), int(y - sz * .2 + random.uniform(-.05, .05) * sz * amp)), g); x += L * random.uniform(.96, 1.03)
def wob(d, pts, col, w, n=10, amp=2):                          # 떨리는 선
    o = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        for i in range(n): t = i / n; o.append((x0 + (x1 - x0) * t + random.uniform(-amp, amp), y0 + (y1 - y0) * t + random.uniform(-amp, amp)))
    o.append(pts[-1]); d.line(o, fill=col, width=w, joint='curve')
def ring(d, cx, cy, rx, ry, col, w, a0=0, a1=370, amp=2): wob(d, [(cx + math.cos(math.radians(a)) * rx, cy + math.sin(math.radians(a)) * ry) for a in range(a0, a1, 14)], col, w, 3, amp)

# ── 1. 카페 칠판 메뉴 512x256
c, d = cell(0, 0, 512, 256, (34, 36, 37)); WH = (236, 232, 220); YE = (240, 200, 120)
jit(c, 512, 22, '오늘의 커피', 62, YE, 700, .7, 'm'); wob(d, [(300, 112), (724, 110)], WH, 3)
for i, (a, b) in enumerate([('아메리카노', '2.0'), ('카페 라떼', '2.8'), ('바닐라 라떼', '3.2'), ('콜드브루', '3.0')]): jit(c, 70, 140 + i * 82, a, 50, WH, 400, .6); jit(c, 430, 140 + i * 82, b, 50, YE, 500, .6)
ring(d, 780, 300, 92, 26, WH, 5); wob(d, [(688, 300), (708, 420), (760, 448), (800, 448), (852, 420), (872, 300)], WH, 5); ring(d, 888, 350, 34, 40, WH, 5, -80, 100); ring(d, 780, 452, 130, 22, WH, 4, 0, 190)
for k in (-40, 0, 40): wob(d, [(780 + k, 250), (768 + k, 222), (792 + k, 196), (780 + k, 168)], WH, 4, 6, 3)
a = np.asarray(c).astype(float); sm = gaussian_filter(np.random.default_rng(2).standard_normal(a.shape[:2]), (6, 40)); sm = sm / sm.std(); a += (np.clip(sm, 0, 3) * 5)[..., None]; a *= (1 + rng.standard_normal(a.shape[:2]) * .06)[..., None]; c = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); put(c, 0, 0, 512, 256)

# ── 2. 주간 식단표 512x256
c, d = cell(0, 0, 512, 256, (247, 246, 240)); d.rectangle([0, 0, 1024, 92], fill=(34, 92, 74)); d.text((32, 46), '주간 식단표', font=F(54), fill='white', anchor='lm'); d.text((992, 48), '11. 23 ~ 11. 27', font=F(36, 500), fill=(206, 228, 214), anchor='rm')
men = [('월', ['쌀밥', '미역국', '제육볶음', '콩나물', '김치']), ('화', ['흑미밥', '된장찌개', '고등어구이', '시금치', '김치']), ('수', ['비빔밥', '콩나물국', '달걀말이', '도라지', '김치']), ('목', ['쌀밥', '육개장', '닭갈비', '어묵볶음', '김치']), ('금', ['잡곡밥', '소고기국', '불고기', '잡채'])]
for i, (g, l) in enumerate(men):
    x = 20 + i * 198; last = i == 4; d.rectangle([x, 110, x + 190, 492], fill=(255, 250, 226) if last else (255, 255, 253), outline=(168, 176, 168), width=3); d.rectangle([x, 110, x + 190, 170], fill=(206, 88, 44) if last else (216, 226, 218)); d.text((x + 95, 140), g, font=F(40), fill='white' if last else (40, 70, 58), anchor='mm')
    for j, t in enumerate(l): d.text((x + 95, 208 + j * 56), t, font=F(34, 500), fill=(54, 54, 52), anchor='mm')
jit(c, 907, 428, '마지막 점심', 34, (190, 40, 30), 700, 1.0, 'm'); put(c, 512, 0, 512, 256)

# ── 3. 매점 영업 종료 256x256, 4. 50% 256x256, 5. 공연 포스터 256x256, 6. 동아리 이사 안내 256x256
c, d = cell(0, 0, 256, 256, (250, 248, 240)); d.rectangle([14, 14, 498, 498], outline=(24, 108, 90), width=10); d.text((256, 92), '영업 종료', font=F(92), fill=(24, 108, 90), anchor='mm'); d.text((256, 186), '11월 30일까지', font=F(48), fill=(196, 44, 34), anchor='mm'); d.line([70, 236, 442, 236], fill=(170, 170, 160), width=3)
jit(c, 256, 268, '십팔 년 동안', 46, (40, 44, 60), 500, .9, 'm'); jit(c, 256, 338, '고마웠습니다', 54, (40, 44, 60), 600, .9, 'm'); d.text((256, 448), '학생매점', font=F(34, 500), fill=(90, 96, 92), anchor='mm'); put(c, 0, 256, 256, 256)
c, d = cell(0, 0, 256, 256, (214, 34, 28)); d.ellipse([22, 60, 490, 452], fill=(250, 208, 50)); d.text((256, 232), '50%', font=F(196, 900), fill=(206, 26, 22), anchor='mm'); d.text((256, 366), '전 품목', font=F(64), fill=(60, 20, 14), anchor='mm'); put(c, 256, 256, 256, 256)
g = np.linspace(0, 1, 512); bg = np.dstack([np.outer(30 + 120 * g, np.ones(512)), np.outer(16 + 20 * g, np.ones(512)), np.outer(60 + 30 * g, np.ones(512))]); yy, xx = np.mgrid[0:512, 0:512]
for sx in (110, 256, 402): bg += (np.clip(1 - np.abs((xx - sx) - (yy - 10) * (256 - sx) * .0022) / (16 + yy * .16), 0, 1) ** 1.4 * np.clip(1 - yy / 470, 0, 1) * 90)[..., None] * np.array([1, .72, .5])
c = Image.fromarray(np.clip(bg, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(c); d.text((256, 92), '한울밴드', font=F(92, 900), fill=(255, 238, 206), anchor='mm'); d.text((256, 166), '마지막 공연', font=F(52), fill=(255, 190, 90), anchor='mm')
for i, x in enumerate((96, 200, 318, 420)):
    h = 150 + (i % 2) * 14; d.ellipse([x - 20, 440 - h - 40, x + 20, 440 - h], fill=(14, 8, 18)); d.polygon([(x - 34, 440 - h + 8), (x + 34, 440 - h + 8), (x + 26, 446), (x - 26, 446)], fill=(14, 8, 18)); d.line([(x - 54, 440 - h + 92 - i % 2 * 30), (x + 62, 440 - h + 36)], fill=(14, 8, 18), width=13)
d.rectangle([0, 440, 512, 512], fill=(14, 8, 18)); d.text((256, 477), '11. 28 (토) 19:00 · 212호', font=F(34, 500), fill=(236, 210, 190), anchor='mm'); put(c, 512, 256, 256, 256)
c, d = cell(0, 0, 256, 256, (252, 244, 198)); d.polygon([(512, 430), (512, 512), (430, 512)], fill=(214, 204, 160)); jit(c, 46, 50, '짐 빼는 날', 72, (40, 46, 70), 700, 1.0)
for i, t in enumerate(['금요일 6시까지!', '드럼은 맨 나중에', '냉장고 비우기', '열쇠는 경비실로']): jit(c, 60, 168 + i * 74, t, 46, (52, 58, 82), 500, 1.0); wob(d, [(18, 186 + i * 74), (30, 206 + i * 74), (48, 172 + i * 74)], (196, 50, 40), 6, 4, 1) if i < 3 else None
put(c, 768, 256, 256, 256)

# ── 7. 낙서판 512x256
c, d = cell(0, 0, 512, 256, (238, 239, 236)); BL, RD, GR, BK = (36, 70, 170), (200, 44, 40), (30, 130, 72), (44, 44, 50)
ring(d, 140, 120, 74, 62, BK, 6); wob(d, [(78, 86), (70, 22), (118, 62)], BK, 6); wob(d, [(166, 62), (214, 24), (204, 88)], BK, 6)
for x in (112, 168): d.ellipse([x - 7, 104, x + 7, 124], fill=BK)
wob(d, [(140, 134), (126, 150), (140, 144), (156, 150)], BK, 4, 4, 1); [wob(d, [(140 + s * 36, 134 + k * 12), (140 + s * 100, 126 + k * 20)], BK, 3, 4, 1) for s in (-1, 1) for k in (0, 1)]
jit(c, 280, 40, '졸업 축하해!', 64, RD, 700, 1.4); jit(c, 300, 132, '또 만나자 212호', 46, BL, 500, 1.4); wob(d, [(290, 200), (700, 192)], BL, 4)
for i in range(4): wob(d, [(760 + i * 60, 40), (756 + i * 60, 210)], GR, 4) if 0 < i < 3 else None; wob(d, [(750, 40 + i * 56), (950, 38 + i * 56)], GR, 4) if 0 < i < 3 else None
for (x, y, o) in [(786, 68, 1), (846, 70, 0), (846, 124, 1), (906, 178, 1), (784, 180, 0), (906, 70, 0)]: ring(d, x, y, 17, 17, RD, 5) if o else (wob(d, [(x - 15, y - 15), (x + 15, y + 15)], BL, 5), wob(d, [(x + 15, y - 15), (x - 15, y + 15)], BL, 5))
p = [(150 + math.cos(math.radians(-90 + i * 144)) * 66, 400 + math.sin(math.radians(-90 + i * 144)) * 66) for i in range(6)]; wob(d, p, (222, 160, 20), 6)
jit(c, 250, 330, '공연 D-0', 58, BK, 700, 1.4); jit(c, 262, 420, '라면값 3,000원 누구?', 40, GR, 500, 1.4)
wob(d, [(800, 400), (760, 356), (790, 322), (822, 350), (852, 322), (884, 356), (840, 410), (822, 430), (800, 400)], RD, 6); jit(c, 690, 440, '만화 반납!!', 42, BL, 700, 1.4)
a = np.asarray(c).astype(float); sm = gaussian_filter(rng.standard_normal(a.shape[:2]), (10, 46)); sm /= sm.std(); a -= (np.clip(sm, 0, 3) * 5)[..., None] * np.array([1, .9, .6]); put(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), 0, 512, 512, 256)

# ── 8. 사진 8장 128x128 (오른쪽, 2줄x4)
def photo(k):
    s = 256; y, x = np.mgrid[0:s, 0:s] / s; a = np.zeros((s, s, 3))
    if k == 0:   # 노을 진 교정
        a = np.dstack([.95 - .5 * (1 - y) * .9, .55 - .35 * (1 - y), .35 + .25 * (1 - y)]); c = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(c); d.ellipse([150, 120, 190, 160], fill=(255, 236, 180)); d.rectangle([0, 190, 256, 256], fill=(30, 18, 22)); d.rectangle([24, 110, 96, 200], fill=(34, 20, 26)); [d.rectangle([32 + i * 16, 120 + j * 18, 40 + i * 16, 130 + j * 18], fill=(240, 180, 90)) for i in range(4) for j in range(4) if (i + j) % 3]; d.line([210, 200, 210, 120], fill=(24, 14, 18), width=8); d.ellipse([176, 70, 250, 146], fill=(24, 14, 18))
    elif k == 1: # 단체 사진 (얼굴 없이 윤곽)
        c = Image.new('RGB', (s, s), (176, 186, 190)); d = ImageDraw.Draw(c); d.rectangle([0, 150, 256, 256], fill=(120, 116, 96)); cols = [(60, 74, 110), (150, 60, 56), (230, 226, 214), (50, 52, 58), (90, 120, 92), (210, 170, 80)]
        for r in range(2):
            for i in range(6 - r): X = 28 + i * 40 + r * 20; Y = 96 + r * 44; d.rounded_rectangle([X - 18, Y + 12, X + 18, Y + 90], 10, fill=cols[(i * 2 + r) % 6]); d.ellipse([X - 12, Y - 14, X + 12, Y + 14], fill=(222, 184, 158)); d.pieslice([X - 14, Y - 18, X + 14, Y + 12], 180, 360, fill=(36, 28, 26))
    elif k == 2: # 흑백 고양이
        c = Image.new('RGB', (s, s), (168, 168, 168)); d = ImageDraw.Draw(c); d.rectangle([0, 180, 256, 256], fill=(110, 110, 110)); d.ellipse([70, 110, 190, 230], fill=(36, 36, 36)); d.ellipse([86, 50, 170, 130], fill=(36, 36, 36)); d.polygon([(90, 76), (92, 34), (120, 58)], fill=(36, 36, 36)); d.polygon([(166, 76), (164, 34), (138, 58)], fill=(36, 36, 36)); [d.ellipse([X - 8, 80, X + 8, 96], fill=(214, 214, 214)) for X in (112, 146)]; [d.ellipse([X - 3, 81, X + 3, 95], fill=(10, 10, 10)) for X in (112, 146)]
    elif k == 3: # 밤 복도 (흑백)
        a = np.full((s, s), .10); c = Image.fromarray((np.dstack([a] * 3) * 255).astype(np.uint8)); d = ImageDraw.Draw(c); d.polygon([(0, 0), (256, 0), (150, 106), (106, 106)], fill=(52, 52, 52)); d.polygon([(0, 256), (256, 256), (150, 150), (106, 150)], fill=(84, 84, 84)); d.polygon([(0, 0), (106, 106), (106, 150), (0, 256)], fill=(40, 40, 40)); d.polygon([(256, 0), (150, 106), (150, 150), (256, 256)], fill=(30, 30, 30)); d.rectangle([106, 106, 150, 150], fill=(196, 196, 196)); [d.polygon([(118 + i * 0, 10 + i * 34), (138, 10 + i * 34), (136, 24 + i * 34), (120, 24 + i * 34)], fill=(150, 150, 150)) for i in range(2)]
    elif k == 4: # 바다
        a = np.dstack([np.where(y < .48, .55 + y * .6, .10 + .1 * y), np.where(y < .48, .75 + y * .3, .36 - .1 * y), np.where(y < .48, .92, .52 - .1 * y)]) + (np.sin(y * 160 + np.sin(x * 9) * 2) > .8)[..., None] * (y > .5)[..., None] * .22; c = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(c); d.polygon([(150, 130), (206, 130), (196, 142), (160, 142)], fill=(230, 230, 224)); d.polygon([(178, 128), (178, 84), (206, 124)], fill=(240, 240, 236))
    elif k == 5: # 벚꽃길
        c = Image.new('RGB', (s, s), (196, 216, 232)); d = ImageDraw.Draw(c); d.polygon([(90, 256), (166, 256), (136, 140), (120, 140)], fill=(150, 146, 142)); d.polygon([(0, 256), (90, 256), (120, 140), (0, 150)], fill=(112, 142, 84)); d.polygon([(256, 256), (166, 256), (136, 140), (256, 150)], fill=(104, 134, 80)); [d.line([X, 220, X + dx, 110], fill=(70, 50, 44), width=10) for X, dx in ((30, 14), (226, -14))]
        for _ in range(420): X = random.gauss(random.choice((36, 220)), 40); Y = random.gauss(70, 36); r = random.uniform(5, 13); t = random.uniform(.86, 1); d.ellipse([X - r, Y - r, X + r, Y + r], fill=(int(250 * t), int(206 * t), int(216 * t)))
    elif k == 6: # 무대 위 기타
        a = np.exp(-((x - .5) ** 2 + (y - .2) ** 2) * 7)[..., None] * np.array([1, .55, .25]) + .03; c = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(c); d.ellipse([104, 60, 144, 106], fill=(12, 8, 10)); d.rounded_rectangle([92, 100, 158, 240], 18, fill=(14, 8, 12)); d.line([66, 196, 214, 112], fill=(120, 50, 24), width=10); d.ellipse([52, 160, 112, 220], fill=(150, 44, 24))
    else:        # 빈 의자 (흑백)
        a = .34 + .4 * np.exp(-((x - .5) ** 2 + (y - .42) ** 2) * 6); c = Image.fromarray((np.clip(np.dstack([a] * 3), 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(c); d.polygon([(0, 190), (256, 190), (256, 256), (0, 256)], fill=(70, 70, 70)); d.rectangle([98, 78, 104, 220], fill=(18, 18, 18)); d.rectangle([150, 78, 156, 220], fill=(18, 18, 18)); [d.rectangle([98, Y, 156, Y + 12], fill=(18, 18, 18)) for Y in (84, 108)]; d.rectangle([92, 150, 166, 162], fill=(18, 18, 18)); d.line([92, 160, 82, 232], fill=(18, 18, 18), width=6); d.line([166, 160, 176, 232], fill=(18, 18, 18), width=6)
    c = c.filter(ImageFilter.GaussianBlur(1.3)); a = np.asarray(c).astype(float); yy, xx = np.mgrid[-1:1:256j, -1:1:256j]; a *= (1 - .28 * (xx ** 2 + yy ** 2))[..., None]; a += rng.standard_normal((s, s))[..., None] * 5; o = Image.new('RGB', (s, s), (240, 238, 230)); o.paste(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize((232, 232)), (12, 12)); return o
for k in range(8): put(photo(k), 512 + (k % 4) * 128, 512 + (k // 4) * 128, 128, 128)

# ── 9. 과자 4 · 컵면 뚜껑 2 · 우유 · 빵 봉지 (128x128, 768줄)
def snack(bg, bg2, name, shape, tc=(255, 255, 255)):
    s = 256; y, x = np.mgrid[0:s, 0:s] / s; a = np.array(bg)[None, None] * (1 - y[..., None]) + np.array(bg2)[None, None] * y[..., None]; c = Image.fromarray(a.astype(np.uint8)); d = ImageDraw.Draw(c); rnd = random.Random(name)
    d.polygon([(0, 96), (256, 60), (256, 76), (0, 112)], fill=tuple(int(q * .8 + 50) for q in bg)); d.text((128, 46), name, font=F(56, 900), fill=tc, anchor='mm')
    for i in range(9):
        X, Y = rnd.uniform(50, 206), rnd.uniform(128, 206); r = rnd.uniform(20, 32)
        if shape == 'chip': d.ellipse([X - r, Y - r * .7, X + r, Y + r * .7], fill=(236, 184, 84), outline=(190, 128, 40), width=3)
        elif shape == 'stick': d.line([X - r, Y - r * .5, X + r, Y + r * .5], fill=(226, 120, 50), width=13); d.line([X - r, Y - r * .5 - 4, X + r, Y + r * .5 - 4], fill=(246, 168, 96), width=4)
        elif shape == 'cookie': d.ellipse([X - r, Y - r, X + r, Y + r], fill=(112, 66, 36), outline=(80, 44, 24), width=3); [d.ellipse([X + q - 4, Y + w - 4, X + q + 4, Y + w + 4], fill=(48, 26, 16)) for q, w in ((-9, -6), (8, 4), (0, 12))]
        else: d.ellipse([X - r * .8, Y - r * .8, X + r * .8, Y + r * .8], outline=(238, 206, 120), width=11)
    return c
put(snack((206, 40, 34), (150, 20, 20), '바삭칩', 'chip', (255, 236, 150)), 0, 768, 128, 128); put(snack((240, 176, 40), (214, 120, 24), '매콤콘', 'stick', (150, 24, 18)), 128, 768, 128, 128); put(snack((58, 40, 90), (34, 22, 56), '초코쿡', 'cookie'), 256, 768, 128, 128); put(snack((40, 132, 92), (20, 90, 62), '양파볼', 'ring'), 384, 768, 128, 128)
for k, (t, c0, c1) in enumerate([('얼큰면', (196, 30, 24), (250, 210, 60)), ('우동컵', (232, 224, 204), (30, 70, 130))]):
    c = Image.new('RGB', (256, 256), c0); d = ImageDraw.Draw(c); d.ellipse([10, 10, 246, 246], outline=c1, width=8); d.ellipse([60, 110, 196, 226], fill=(230, 226, 214)); d.ellipse([72, 120, 184, 216], fill=(206, 84, 30) if k == 0 else (206, 178, 120)); [ring(d, 128 + random.uniform(-30, 30), 168 + random.uniform(-22, 22), 18, 9, (246, 216, 130), 5) for _ in range(9)]; d.text((128, 64), t, font=F(58, 900), fill=c1, anchor='mm'); put(c, 512 + k * 128, 768, 128, 128)
c = Image.new('RGB', (256, 256), (244, 246, 246)); d = ImageDraw.Draw(c); d.rectangle([0, 150, 256, 256], fill=(54, 122, 196)); d.ellipse([-20, 120, 280, 190], fill=(244, 246, 246)); d.text((128, 84), '흰우유', font=F(62, 900), fill=(36, 90, 160), anchor='mm'); d.text((128, 222), '200 mL', font=F(34), fill='white', anchor='mm'); put(c, 768, 768, 128, 128)
c = Image.new('RGB', (256, 256), (246, 226, 178)); d = ImageDraw.Draw(c); d.ellipse([40, 90, 216, 226], fill=(206, 138, 66)); d.ellipse([60, 98, 196, 170], fill=(226, 166, 92)); d.text((128, 48), '단팥빵', font=F(56, 900), fill=(134, 50, 30), anchor='mm'); put(c, 896, 768, 128, 128)
# ── 10. 캔·병 띠 8 x (64x128) 896줄, 주방 표지 2 x (256x128)
for k, (t, a0, a1) in enumerate([('콜라', (170, 20, 24), (250, 246, 240)), ('사이다', (30, 130, 80), (240, 244, 240)), ('커피', (70, 44, 30), (214, 176, 120)), ('오렌지', (238, 138, 30), (255, 244, 214)), ('보리차', (150, 104, 48), (250, 238, 206)), ('이온', (50, 130, 200), (244, 248, 250)), ('포도', (92, 46, 120), (236, 224, 240)), ('식혜', (214, 190, 140), (150, 60, 40))]):
    c = Image.new('RGB', (128, 256), a0); d = ImageDraw.Draw(c); d.polygon([(0, 150), (128, 96), (128, 180), (0, 226)], fill=a1); g = Image.new('RGBA', (160, 80), (0, 0, 0, 0)); ImageDraw.Draw(g).text((80, 40), t, font=F(50 if len(t) < 3 else 38, 900), fill=a0 + (255,), anchor='mm'); g = g.rotate(20, expand=True, resample=Image.BICUBIC); c.paste(g, (64 - g.width // 2, 164 - g.height // 2), g); d.ellipse([40, 26, 88, 74], outline=a1, width=7); put(c, k * 64, 896, 64, 128)
c, d = cell(0, 0, 256, 128, (24, 96, 160)); d.ellipse([24, 40, 200, 216], fill='white'); d.rounded_rectangle([74, 118, 150, 184], 16, fill=(24, 96, 160)); [d.ellipse([66 + i * 26, 72 + i % 2 * 12, 84 + i * 26, 96 + i % 2 * 12], fill=(24, 96, 160)) for i in range(4)]; d.text((356, 96), '손 씻기', font=F(72), fill='white', anchor='mm'); d.text((356, 176), '30초 이상', font=F(44, 500), fill=(206, 228, 246), anchor='mm'); put(c, 512, 896, 256, 128)
c, d = cell(0, 0, 256, 128, (246, 200, 44)); d.polygon([(110, 44), (190, 204), (30, 204)], outline=(30, 28, 26), width=12); d.text((110, 152), '!', font=F(100, 900), fill=(30, 28, 26), anchor='mm'); d.text((352, 92), '가스 밸브', font=F(58), fill=(30, 28, 26), anchor='mm'); d.text((352, 168), '잠금 확인', font=F(58), fill=(190, 30, 24), anchor='mm'); put(c, 768, 896, 256, 128)
a = np.asarray(im).astype(float) * (1 + rng.standard_normal((N, N))[..., None] * .006); im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
for q in range(90, 60, -2):
    for pr in ('g', 'r'): im.save(S + f'/{pr}/Assets/Maps/University/Textures/atlas_F_c.jpg', quality=q, subsampling=0, optimize=True)
    sz = os.path.getsize(S + '/g/Assets/Maps/University/Textures/atlas_F_c.jpg')
    if sz < 248000: break
print(q, sz); im.save(S + '/w_F/_atlas.png')
