# 그룹 D 그림판 한 장 (1024x1024). 자리표는 24_0_D.cs 의 D_A 와 같아야 한다
import os, math, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
S = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); random.seed(5); rng = np.random.default_rng(5)
OUT = [S + '/g/Assets/Maps/University/Textures/atlas_D_c.jpg', S + '/r/Assets/Maps/University/Textures/atlas_D_c.jpg']
NOTO = S + '/g/Assets/OutOfService/UI/Fonts/NotoSansKR.ttf'
def F(sz, w=700):
    f = ImageFont.truetype(NOTO, int(sz))
    try: f.set_variation_by_axes([w])
    except Exception: pass
    return f
A = Image.new('RGB', (1024, 1024), (236, 236, 232)); K = 3
class R:            # 한 칸: K 배로 그려 줄인다. 좌표는 칸 안 px
    def __init__(s, x, y, w, h, bg=(246, 245, 240)): s.x, s.y, s.w, s.h = x, y, w, h; s.im = Image.new('RGB', (w * K, h * K), bg); s.d = ImageDraw.Draw(s.im)
    def q(s, p): return [tuple(c * K for c in a) for a in p]
    def line(s, p, c=(30, 34, 44), w=1.0, j=None): s.d.line(s.q(p), fill=c, width=max(1, round(w * K)), joint=j)
    def rect(s, x0, y0, x1, y1, f=None, o=None, w=1.0): s.d.rectangle([x0 * K, y0 * K, x1 * K, y1 * K], fill=f, outline=o, width=max(1, round(w * K)))
    def rr(s, x0, y0, x1, y1, r, f=None, o=None, w=1.0): s.d.rounded_rectangle([x0 * K, y0 * K, x1 * K, y1 * K], r * K, fill=f, outline=o, width=max(1, round(w * K)))
    def ell(s, x, y, rx, ry=None, f=None, o=None, w=1.0): ry = ry or rx; s.d.ellipse([(x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K], fill=f, outline=o, width=max(1, round(w * K)))
    def poly(s, p, f=None, o=None): s.d.polygon(s.q(p), fill=f, outline=o)
    def arc(s, x, y, r, a, b, c=(30, 34, 44), w=1.0): s.d.arc([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], a, b, fill=c, width=max(1, round(w * K)))
    def t(s, x, y, tx, sz, c=(30, 34, 44), an='mm', w=700): s.d.text((x * K, y * K), tx, font=F(sz * K, w), fill=c, anchor=an)
    def hand(s, x, y, tx, sz, c, an=0, w=420):     # 손글씨: 글자마다 조금씩 흔든다
        px = x
        for ch in tx:
            f = F(sz * K * random.uniform(.9, 1.06), w); g = Image.new('L', (int(sz * K * 1.8), int(sz * K * 1.9))); ImageDraw.Draw(g).text((int(sz * K * .35), int(sz * K * .1)), ch, font=f, fill=255); g = g.rotate(random.gauss(an, 4), resample=Image.BICUBIC); s.im.paste(c, (int(px * K - sz * K * .35), int((y + random.gauss(0, sz * .03) - (px - x) * math.tan(math.radians(an))) * K)), g); px += f.getlength(ch) / K * .94 + random.gauss(0, sz * .02)
        return px
    def end(s, blur=0):
        im = s.im.filter(ImageFilter.GaussianBlur(blur * K)) if blur else s.im; A.paste(im.resize((s.w, s.h), Image.LANCZOS), (s.x, s.y))
INK = (34, 38, 50); BL = (40, 78, 160); RD = (196, 44, 40); GN = (40, 130, 70)

def news():          # 뉴스 배경판 512x192
    r = R(0, 0, 512, 192, (10, 22, 58)); a = np.zeros((192 * K, 512 * K, 3)); y, x = np.mgrid[0:192 * K, 0:512 * K]; u = x / (512 * K); v = y / (192 * K); g = np.exp(-((u - .5) ** 2 * 5 + (v - .55) ** 2 * 5)); a[..., 0] = 8 + 26 * g; a[..., 1] = 24 + 74 * g; a[..., 2] = 62 + 120 * g
    for i in range(9): c = .08 + i * .13; b = np.clip(1 - np.abs(u + v * .22 - c) / (.006 + .012 * (i % 3)), 0, 1); a += b[..., None] * np.array([30, 80, 130]) * (.35 if i % 2 else .6)
    r.im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); r.d = ImageDraw.Draw(r.im)
    for j in range(17):     # 점으로 찍은 세계 지도 느낌
        for i in range(50):
            px, py = 20 + i * 9.6, 22 + j * 8.6; n = math.sin(i * .42 + 1.2) * math.cos(j * .55) + math.sin(i * .19 + j * .3)
            if n > .45: r.ell(px, py, 1.7, f=(62, 120, 178))
    r.poly([(0, 150), (512, 128), (512, 192), (0, 192)], (14, 40, 96)); r.poly([(0, 154), (512, 132), (512, 136), (0, 158)], (220, 170, 60)); r.t(256, 78, '한울뉴스', 58, (240, 244, 250), w=900); r.t(256, 118, 'HANUL  NEWS', 17, (150, 196, 236), w=600); r.t(492, 172, 'E-CUBE STUDIO', 12, (170, 196, 226), 'rm', 600); r.end()
def panels():
    r = R(512, 0, 256, 128, (44, 46, 50))        # 음향 믹서
    for i in range(24):
        x = 6 + i * 10.2; r.line([(x - 1, 2), (x - 1, 126)], (30, 31, 34), .7)
        for j in range(6): c = [(176, 60, 52), (60, 116, 176), (60, 116, 176), (206, 206, 200), (206, 206, 200), (206, 168, 60)][j]; r.ell(x + 4, 8 + j * 9.2, 2.9, f=(20, 20, 22)); r.ell(x + 4, 8 + j * 9.2, 2.1, f=c); r.line([(x + 4, 8 + j * 9.2), (x + 5.4, 6.4 + j * 9.2)], (240, 240, 236), .7)
        r.rect(x + 1.4, 63, x + 6.6, 66, (150, 46, 40) if i % 5 == 1 else (92, 94, 98)); r.rect(x + 1.4, 68, x + 6.6, 71, (60, 110, 70) if i % 4 == 2 else (92, 94, 98)); r.rect(x + 3.5, 76, x + 4.6, 122, (12, 12, 13))
        for j in range(8): r.line([(x + .8, 78 + j * 6), (x + 2.6, 78 + j * 6)], (140, 142, 146), .5)
    r.end(); r = R(768, 0, 256, 128, (36, 38, 42))  # 영상 전환기(네모 단추)
    for j in range(5):
        for i in range(16):
            x, y = 8 + i * 12.4, 10 + j * 13 + (4 if j > 2 else 0); c = (206, 204, 196)
            if j == 3 and i == 3: c = (176, 44, 36)
            if j == 4 and i == 5: c = (60, 130, 70)
            if j < 2: c = (120, 124, 130)
            r.rr(x, y, x + 10, y + 10, 1.6, (14, 14, 16)); r.rr(x + .8, y + .6, x + 9.2, y + 9, 1.2, c)
    for i in range(3): r.ell(222, 20 + i * 22, 8, f=(16, 16, 18)); r.ell(222, 20 + i * 22, 6, f=(66, 68, 74))
    r.rect(206, 78, 244, 122, (14, 14, 15)); r.rect(211, 92, 239, 99, (190, 190, 186)); r.rect(8, 88, 196, 120, (14, 16, 20))
    for i in range(6): r.rect(12 + i * 31, 92, 38 + i * 31, 110, (26, 40, 54))
    r.end()
def small():
    r = R(512, 128, 128, 48, (30, 10, 10)); r.rr(2, 2, 126, 46, 4, (74, 16, 14)); r.t(64, 24, 'ON AIR', 25, (232, 214, 206), w=900); r.end()
    r = R(640, 128, 96, 64, (24, 24, 26)); cs = [(115, 82, 68), (194, 150, 130), (98, 122, 157), (87, 108, 67), (133, 128, 177), (103, 189, 170), (214, 126, 44), (80, 91, 166), (193, 90, 99), (94, 60, 108), (157, 188, 64), (224, 163, 46), (56, 61, 150), (70, 148, 73), (175, 54, 60), (231, 199, 31), (187, 86, 149), (8, 133, 161), (243, 243, 242), (200, 200, 200), (160, 160, 160), (122, 122, 121), (85, 85, 85), (52, 52, 52)]
    for i, c in enumerate(cs): r.rect(4 + i % 6 * 15, 4 + i // 6 * 14.4, 17 + i % 6 * 15, 16.4 + i // 6 * 14.4, c)
    r.end(); r = R(736, 128, 80, 64, (28, 30, 34)); 
    for i in range(6): r.poly([(i * 16 - 4, 0), (i * 16 + 4, 0), (i * 16 - 4, 12), (i * 16 - 12, 12)], (238, 236, 230))
    for yy in (14, 30, 46): r.line([(0, yy), (80, yy)], (226, 224, 218), 1)
    r.line([(40, 30), (40, 64)], (226, 224, 218), 1); r.t(5, 22, '제목', 6, (200, 200, 196), 'lm', 500); r.hand(20, 15, '마지막 방송', 9.5, (240, 240, 236)); r.t(5, 38, '장면', 6, (200, 200, 196), 'lm', 500); r.hand(24, 31, '24', 10, (240, 240, 236)); r.t(44, 38, '테이크', 6, (200, 200, 196), 'lm', 500); r.hand(66, 31, '3', 10, (240, 240, 236)); r.hand(8, 47, '11/30', 10, (240, 240, 236)); r.end()
    r = R(816, 128, 112, 80, (244, 242, 234)); r.hand(8, 6, '마지막 방송!', 16, INK); r.hand(10, 30, '울지 말기 ㅠㅠ', 14, INK); r.hand(16, 54, '3 · 2 · 1 → 큐', 12.5, RD); r.end()
    r = R(928, 128, 96, 64, (238, 190, 40)); r.poly([(24, 10), (44, 46), (4, 46)], (28, 28, 28)); r.poly([(24, 16), (39, 43), (9, 43)], (238, 190, 40)); r.t(24, 34, '!', 18, (28, 28, 28), w=900); r.t(70, 22, '보안경', 13, (28, 28, 28)); r.t(70, 40, '착용', 13, (28, 28, 28)); r.end()
def plan_rooms():
    s = open(S + '/g/AgentScripts/uni/02_Plan.cs', encoding='utf-8').read().split('const string RoomTable = @"')[1].split('";')[0]; return [l.strip().split('|') for l in s.strip().split('\n')]
def sheet(x, y, title, no):     # 도면 한 장(256x180) 테두리와 표제란
    r = R(x, y, 256, 180, (244, 243, 236)); r.rect(5, 5, 251, 175, None, INK, 1.1); r.rect(204, 138, 251, 175, None, INK, .8)
    for yy in (147, 157, 166): r.line([(204, yy), (251, yy)], INK, .5)
    r.t(227, 142.6, '건축설계 V', 5.4, INK, w=600); r.t(227, 152, title, 6.6, INK); r.t(227, 161.6, '축척 1/400', 5, INK, w=500); r.t(227, 170.6, no, 5.6, INK); return r
def drawings():
    r = sheet(0, 192, '3층 평면도', 'A-103'); sc = 238 / 138.; ox, oy = 128, 108; X = lambda v: ox + v * sc; Y = lambda v: oy - v * sc
    r.rect(X(-59.5), Y(11.5), X(59.5), Y(8.5), (250, 249, 244), INK, .9); r.rect(X(-4.7), Y(28), X(4.7), Y(11.5), (250, 249, 244), INK, .9); [r.line([(X(-3.6 + i * .8), Y(23.5)), (X(-3.6 + i * .8), Y(19.5))], INK, .4) for i in range(10)]; r.rect(X(-3.6), Y(17.6), X(-.4), Y(14.4), None, INK, .6); r.rect(X(.4), Y(17.6), X(3.6), Y(14.4), None, INK, .6)
    for q in plan_rooms():
        if q[1] != '3': continue
        x0, x1, z0, z1 = map(float, q[2:6]); r.rect(X(x0), Y(z1), X(x1), Y(z0), (250, 249, 244), INK, .9); r.t((X(x0) + X(x1)) / 2, (Y(z0) + Y(z1)) / 2, q[6], 5.2, (90, 96, 110), w=500)
        zz = z1 if z1 <= 8.6 else z0; xd = x0 + 2.2; r.arc(X(xd), Y(zz), 1.9, 0 if zz == z0 else 180, 90 if zz == z0 else 270, INK, .5)
    for i, v in enumerate(range(-66, 67, 12)): r.line([(X(v), 17), (X(v), 150 if abs(v) < 60 else 120)], (150, 156, 168), .35); r.ell(X(v), 13.5, 3.4, o=INK, w=.6); r.t(X(v), 13.5, str(i + 1), 4.2, INK, w=500)
    r.line([(X(-67.5), 160), (X(13), 160)], INK, .6); [r.line([(X(v), 157.5), (X(v), 162.5)], INK, .8) for v in (-67.5, -46.5, -13.5, 13)]; r.t(X(-30), 155, '33,000', 4.6, INK, w=500); r.t(X(-57), 155, '21,000', 4.6, INK, w=500); r.end()
    def elev(r, gx, gy, s, c=INK):      # 앞모습: 날개 5층 + 탑 12층
        def b(x0, x1, y0, y1, f=(250, 249, 244), w=.9): r.rect(gx + x0 * s, gy - y1 * s, gx + x1 * s, gy - y0 * s, f, c, w)
        for sg in (-1, 1):
            b(*sorted((sg * 13.5, sg * 46.5)), 0, 22)
            for f in range(5):
                for i in range(9): x = sg * (16 + i * 3.4); b(x - 1.1, x + 1.1, 1.6 + f * 4.2, 4 + f * 4.2, (204, 214, 226), .35)
            b(*sorted((sg * 46.5, sg * 67.5)), 0, 23); b(*sorted((sg * 44.5, sg * 69.5)), 23, 25.6)
            b(sg * 57 - 4, sg * 57 + 4, 4, 20.5, (192, 204, 220), .5)
            for i in (-9, -6.5, 6.5, 9): b(sg * 57 + i - .7, sg * 57 + i + .7, 5, 20.5, (204, 214, 226), .35)
        b(-13.5, 13.5, 0, 49)
        for f in range(11):
            for i in (-11, -8.4, -5.8, 5.8, 8.4, 11): b(i - .9, i + .9, 6 + f * 3.9, 8.4 + f * 3.9, (204, 214, 226), .35)
        b(-3.4, 3.4, 5, 47, (188, 202, 220), .6); b(-17, 17, 49, 54.5); b(-14.5, 14.5, 0, 8)
        for i in (-9, 0, 9): b(i - 3, i + 3, 0, 5.6, (214, 218, 222), .6)
        r.line([(gx - 72 * s, gy), (gx + 72 * s, gy)], c, 1.4)
    r = sheet(256, 192, '정면도', 'A-201'); elev(r, 128, 124, 1.62); [r.line([(8, 124 - h * 1.62), (14, 124 - h * 1.62)], INK, .6) for h in (0, 8, 22, 49, 54.5)]
    for i in range(26): a = 20 + i * 8.6 + random.uniform(-2, 2); q = random.uniform(2.6, 5); r.ell(a, 124 - q - 1, q, f=None, o=(120, 140, 120), w=.5); r.line([(a, 124), (a, 124 - q)], (120, 140, 120), .5)
    r.t(14, 138, '정면도   1/400', 7, INK, 'lm'); r.end()
    r = sheet(0, 372, '종단면도', 'A-301'); g = 132; s = 1.9; gx = 96
    r.line([(8, g), (200, g)], INK, 1.6)
    for f in range(13): y = g - f * 3.9 * s * .98; r.line([(gx - 26, y), (gx + 28, y)], INK, 1.3 if f in (0, 12) else .9)
    for f in range(6): y = g - f * 3.9 * s; r.line([(gx - 78, y), (gx - 26, y)], INK, .9); r.line([(gx + 28, y), (gx + 84, y)], INK, .9)
    for x, h in ((gx - 78, 5), (gx - 52, 5), (gx - 26, 12), (gx + 4, 12), (gx + 28, 12), (gx + 56, 5), (gx + 84, 5)): r.line([(x, g), (x, g - h * 3.9 * s)], INK, 1.3)
    for f in range(12): y = g - f * 3.9 * s; r.line([(gx + 6, y), (gx + 16, y - 3.6), (gx + 26, y - 7.4)], INK, .5)
    r.poly([(gx - 31, g - 12 * 3.9 * s), (gx - 26, g - 12 * 3.9 * s - 9), (gx + 28, g - 12 * 3.9 * s - 9), (gx + 33, g - 12 * 3.9 * s)], (214, 216, 216), INK)
    for i in range(40): x = 8 + i * 4.8; r.line([(x, g + 1), (x - 4, g + 6)], (120, 124, 132), .4)
    r.t(14, 152, '종단면도   1/200', 7, INK, 'lm'); r.end()
    r = sheet(256, 372, '배치도', 'A-001'); rs = random.Random(3)       # 배치도: 등고선, 건물, 나무, 길
    for i in range(7): pts = [(6 + j * 8, 12 + i * 7 + math.sin(j * .35 + i * .5) * (6 - i * .6) + j * .25) for j in range(31)]; r.line(pts, (170, 160, 140), .5)
    r.poly([(60, 78), (100, 78), (100, 70), (156, 70), (156, 78), (196, 78), (196, 96), (164, 96), (164, 92), (148, 92), (148, 100), (108, 100), (108, 92), (92, 92), (92, 96), (60, 96)], (208, 206, 200), INK); r.rect(96, 108, 160, 134, None, INK, .7)
    for i in range(6): r.line([(96 + i * 12.8, 108), (96 + i * 12.8, 134)], (160, 160, 160), .4)
    r.line([(6, 148), (200, 144)], INK, .8); r.line([(6, 158), (200, 154)], INK, .8); r.line([(214, 60), (206, 100), (218, 134)], INK, .8); r.rect(18, 88, 40, 128, (222, 220, 214), INK, .8); r.rect(224, 84, 244, 124, (222, 220, 214), INK, .8)
    for i in range(80):
        x, y = rs.uniform(8, 246), rs.uniform(14, 136)
        if 54 < x < 202 and 64 < y < 138 or 14 < x < 44 and 84 < y < 132 or x > 204 and y > 78: continue
        q = rs.uniform(2, 4); r.ell(x, y, q, f=(226, 234, 220), o=(110, 136, 110), w=.5); r.ell(x, y, .5, f=(110, 136, 110))
    r.line([(236, 30), (236, 14)], INK, 1); r.poly([(236, 10), (232, 18), (240, 18)], INK); r.t(236, 36, 'N', 7, INK); r.end()
def boards():
    r = R(512, 208, 512, 224, (250, 250, 250)); D = INK       # 화이트보드: 아이디어 회의 자국 (곱하기로 얹는다)
    def blob(x, y, w, h, t, c, sz=13): r.rr(x - w / 2, y - h / 2, x + w / 2, y + h / 2, h * .42, None, c, 1.7); r.hand(x - w / 2 + 8, y - sz * .72, t, sz, c)
    def arrow(p, c, w=1.5): r.line(p, c, w); (x0, y0), (x1, y1) = p[-2], p[-1]; a = math.atan2(y1 - y0, x1 - x0); r.line([(x1 - 7 * math.cos(a - .5), y1 - 7 * math.sin(a - .5)), (x1, y1), (x1 - 7 * math.cos(a + .5), y1 - 7 * math.sin(a + .5))], c, w)
    r.ell(140, 92, 54, 25, o=BL, w=2); r.hand(103, 77, '축제 로봇', 19, BL); blob(52, 34, 78, 25, '팔 3축', D); blob(238, 34, 92, 25, '자율 주행', D); blob(52, 156, 84, 25, '예산 30만', RD); blob(234, 152, 86, 25, '겉모양?', GN)
    arrow([(100, 72), (74, 48)], D); arrow([(182, 74), (212, 48)], D); arrow([(102, 110), (76, 142)], D); arrow([(180, 108), (206, 138)], D); r.hand(22, 186, '→ 중고 모터 알아보기', 12, RD); r.hand(188, 172, '귀여운 걸로!!', 12, GN)
    r.rect(318, 30, 400, 78, None, D, 1.5); r.ell(336, 88, 9, o=D, w=1.5); r.ell(382, 88, 9, o=D, w=1.5); r.line([(360, 30), (370, 8), (398, 4)], D, 1.6); r.ell(402, 4, 4, o=D, w=1.4); r.ell(340, 48, 5, o=BL, w=1.5); r.ell(366, 48, 5, o=BL, w=1.5); r.arc(353, 56, 10, 20, 160, BL, 1.5); r.line([(318, 104), (400, 104)], RD, 1); r.hand(340, 106, '60cm', 10.5, RD)
    for i, t in enumerate(('할 일', '1. 도면', '2. 레이저 컷', '3. 조립', '4. 발표 11/27')): r.hand(424, 12 + i * 20, t, 13 if i else 15, D if i else RD)
    r.line([(422, 48), (436, 56)], GN, 2); [r.line([(474 + i * 0, 40 + i * 20), (480, 46 + i * 20), (492, 33 + i * 20)], GN, 2) for i in range(3)]
    pts = [(322 + i * 2.2, 190 - 46 * (1 - math.exp(-i / 22)) + math.sin(i * .5) * 2.4 * math.exp(-i / 30)) for i in range(62)]; r.line([(318, 140), (318, 194), (462, 194)], D, 1.5); r.line(pts, BL, 1.8); r.hand(404, 150, '만족도', 12, BL); r.hand(470, 184, 'ㅋㅋ', 12, D); r.hand(330, 200, '회의 → 치킨 → 회의', 12, D); r.end(.25)
    r = R(512, 432, 512, 144, (36, 66, 54)); W = (226, 230, 222); Y = (232, 214, 130)       # 시험 날 칠판
    n = np.asarray(r.im).astype(float); m = rng.standard_normal(n.shape[:2]); from scipy.ndimage import gaussian_filter; m = gaussian_filter(m, (5, 60)); m /= m.std(); n += m[..., None] * 4; r.im = Image.fromarray(np.clip(n, 0, 255).astype(np.uint8)); r.d = ImageDraw.Draw(r.im)
    r.hand(18, 8, '2026-2학기 기말고사', 25, W, .4); r.hand(20, 50, '과목  :  일반물리학', 18, W); r.hand(20, 78, '시간  :  10:00 ~ 11:30', 18, W); r.hand(20, 108, '30분 뒤부터 나갈 수 있음', 15, W)
    r.rr(330, 22, 494, 82, 2, None, W, 1.6); r.hand(342, 26, '남은 시간', 17, W); r.hand(424, 40, '25분', 27, Y); r.hand(342, 54, '30 40분', 13, (120, 140, 128)); r.line([(340, 64), (394, 62)], (150, 168, 156), 1.5); r.hand(318, 94, '휴대폰은 가방 안에', 16, W); r.hand(336, 118, '끝까지 힘내세요 :)', 14, Y); r.end(.35)
def body():
    SK = (232, 206, 180); MU = (196, 96, 84); BO = (238, 232, 214)
    for k, bx in enumerate((0, 128)):       # 인체 도표: 근육 / 뼈와 장기 (병원에서 보는 평범한 도표)
        r = R(bx, 552, 128, 232, (236, 242, 244)); r.rect(0, 0, 128, 19, (34, 96, 120)); r.t(64, 9.6, ['근육계', '골격계'][k], 11, (244, 248, 250)); cx = 64; f = MU if k == 0 else (214, 226, 232); o = (140, 60, 52) if k == 0 else (150, 170, 180)
        def limb(p, w): r.line(p, o, w + 1.4, 'curve'); r.line(p, f, w, 'curve'); [r.ell(x, y, w / 2, f=f) for x, y in p]
        for s in (-1, 1): limb([(cx + s * 15, 60), (cx + s * 24, 92), (cx + s * 29, 124)], 8.4); limb([(cx + s * 29, 124), (cx + s * 31, 133)], 6); limb([(cx + s * 8, 118), (cx + s * 11, 160), (cx + s * 10, 204)], 11.5); limb([(cx + s * 10, 206), (cx + s * 15, 215)], 6)
        r.poly([(cx - 19, 56), (cx + 19, 56), (cx + 14, 92), (cx + 14, 122), (cx - 14, 122), (cx - 14, 92)], f, o); r.rect(cx - 4, 44, cx + 4, 57, f); r.ell(cx, 36, 10.5, 13, f=SK if k == 0 else f, o=o)
        if k == 0:
            for s in (-1, 1): r.ell(cx + s * 8.6, 67, 8, 6, f=(214, 120, 104), o=o, w=.6); r.ell(cx + s * 20, 62, 5, 6.4, f=(214, 120, 104), o=o, w=.6); r.ell(cx + s * 11, 146, 4.6, 17, f=(214, 120, 104), o=o, w=.6); r.ell(cx + s * 10, 186, 4, 13, f=(206, 110, 96), o=o, w=.6)
            for i in range(4):
                for s in (-1, 1): r.rr(cx + s * 5 - 4, 78 + i * 9, cx + s * 5 + 4, 85 + i * 9, 2, (220, 130, 112), o, .6)
            r.line([(cx - 6, 34), (cx - 3, 34)], o, 1); r.line([(cx + 3, 34), (cx + 6, 34)], o, 1); r.line([(cx - 3, 42), (cx + 3, 42)], o, 1)
        else:
            r.ell(cx, 34, 8.4, 9.4, f=BO, o=o); r.ell(cx - 3.4, 34, 2.2, f=(96, 110, 118)); r.ell(cx + 3.4, 34, 2.2, f=(96, 110, 118)); r.rr(cx - 4.6, 41, cx + 4.6, 47, 2, BO, o, .7); r.line([(cx, 47), (cx, 116)], BO, 4.2)
            for i in range(14): r.line([(cx - 2.6, 50 + i * 4.8), (cx + 2.6, 50 + i * 4.8)], o, .6)
            for i in range(7): w = 12 + min(i, 4) * .8; r.arc(cx, 60 + i * 5.2, w, 200, 340, BO, 1.8); r.arc(cx, 48 + i * 5.2, w, 30, 150, BO, 1.8)
            r.ell(cx - 7, 116, 7, 6, f=BO, o=o); r.ell(cx + 7, 116, 7, 6, f=BO, o=o)
            for s in (-1, 1):
                for p in ([(cx + s * 15, 60), (cx + s * 24, 92)], [(cx + s * 24, 93), (cx + s * 29, 124)], [(cx + s * 8, 120), (cx + s * 11, 160)], [(cx + s * 11, 163), (cx + s * 10, 204)], [(cx + s * 3, 57), (cx + s * 15, 58)]): r.line(p, o, 4.2); r.line(p, BO, 3); [r.ell(x, y, 2.6, f=BO, o=o, w=.5) for x, y in p]
        for i in range(7):      # 이름표 줄 (글자는 줄로만)
            s = -1 if i % 2 else 1; y = 36 + i * 26; x0 = cx + s * (10 + (i % 3) * 3); r.line([(x0, y), (cx + s * 38, y - 5)], (90, 100, 108), .5); xx = cx + s * 40; r.rect(min(xx, xx + s * 18), y - 7, max(xx, xx + s * 18), y - 5.4, (90, 100, 108)); r.rect(min(xx, xx + s * 12), y - 3.6, max(xx, xx + s * 12), y - 2.2, (150, 160, 166))
        r.end()
def tables():
    r = R(256, 552, 256, 150, (246, 246, 242)); cw = 12.6; col = [(240, 190, 120), (236, 214, 130), (176, 206, 226), (190, 220, 180), (226, 180, 190), (204, 196, 226)]
    for p in range(7):
        for g in range(18):
            if p == 0 and 0 < g < 17 or p in (1, 2) and 1 < g < 12: continue
            x, y = 14 + g * cw, 22 + p * 12.6; c = col[0] if g == 0 else col[1] if g == 1 else col[2] if g < 12 else col[3] if g < 16 else col[4] if g == 16 else col[5]; r.rect(x, y, x + cw - 1, y + 11.6, c, (120, 120, 120), .4); r.rect(x + 2, y + 2.4, x + 4.4, y + 3.6, (110, 112, 116)); r.rect(x + 3.4, y + 5, x + 8.4, y + 8.6, (70, 74, 82))
    for p in range(2):
        for g in range(14): x, y = 14 + (g + 3) * cw, 116 + p * 12.6; r.rect(x, y, x + cw - 1, y + 11.6, col[p * 2], (120, 120, 120), .4); r.rect(x + 3.4, y + 5, x + 8.4, y + 8.6, (70, 74, 82))
    r.end()
    r = R(512, 576, 128, 256, (30, 31, 34)); y = 4; rs = random.Random(8)      # 장비 선반 앞면(1U 씩)
    while y < 250:
        u = rs.choice((1, 1, 1, 2, 2, 3)); h = min(u * 11.6, 252 - y); k = rs.randrange(5); bg = [(52, 54, 58), (38, 40, 44), (70, 72, 76), (24, 25, 28), (58, 60, 66)][k]; r.rect(6, y, 122, y + h - 1, bg); r.line([(6, y), (122, y)], tuple(c + 22 for c in bg), .8); [r.ell(a, y + h / 2, 1.2, f=(150, 152, 154)) for a in (9, 119)]
        if k == 0: [r.rect(16 + i * 8, y + 3, 22 + i * 8, y + h - 4, (16, 17, 19)) for i in range(12)]
        elif k == 1: [r.rect(14, y + 2 + j * 2.4, 114, y + 3 + j * 2.4, (14, 14, 16)) for j in range(int((h - 4) / 2.4))]
        elif k == 2: r.rect(16, y + 2.4, 52, y + h - 3.4, (18, 30, 36)); [r.ell(62 + i * 9, y + h / 2, 3, f=(26, 27, 30)) for i in range(6)]
        elif k == 3: [r.rect(14 + (i % 12) * 8.4, y + 2 + (i // 12) * 5, 20.6 + (i % 12) * 8.4, y + 5.6 + (i // 12) * 5, (74, 78, 84)) for i in range(12 * max(1, int((h - 3) / 5)))]
        else: r.rect(14, y + 2, 80, y + h - 3, (44, 46, 52)); r.rect(86, y + 3, 112, y + h - 4, (20, 22, 26))
        y += h
    r.end()
def papers():
    r = R(640, 576, 128, 180, (248, 248, 244)); r.t(64, 13, '2026-2 기말고사', 9.5, INK); r.line([(8, 22), (120, 22)], INK, 1); r.t(10, 28, '학번', 5, INK, 'lm', 500); r.t(66, 28, '이름', 5, INK, 'lm', 500); r.line([(8, 34), (120, 34)], INK, .6); rs = random.Random(4); r.line([(64, 38), (64, 174)], (170, 170, 170), .5)
    for c in range(2):
        y = 42
        while y < 168:
            x = 10 + c * 58; r.rect(x - 2, y - 1.4, x + .6, y + 1.4, INK); n = rs.randint(2, 3)
            for i in range(n): r.rect(x + 3, y - 1, x + rs.uniform(34, 50) * (1 if i < n - 1 else .6), y + .6, (96, 98, 104)); y += 4
            for i in range(5): r.ell(x + 5, y + .4, 1.1, o=(110, 112, 118), w=.4); r.rect(x + 8, y - .5, x + rs.uniform(18, 34), y + .7, (140, 142, 148)); y += 4
            y += 4
    r.hand(80, 23, '김', 8, BL); r.end()
    r = R(768, 576, 80, 180, (250, 246, 240)); r.rect(0, 0, 80, 14, (222, 120, 110)); r.t(40, 7, '답안지', 8, (255, 255, 255))      # OMR
    for j in range(25):
        for i in range(5): x, y = 18 + i * 12, 22 + j * 6.2; r.ell(x, y, 3.2, 2.2, o=(222, 120, 110), w=.5); 
        r.rect(4, 21.4 + j * 6.2, 9, 22.8 + j * 6.2, (222, 120, 110))
        if j < 17: r.ell(18 + (j * 7 % 5) * 12, 22 + j * 6.2, 3.1, 2.1, f=(30, 30, 34))
    r.end()
    r = R(848, 576, 112, 160, (248, 247, 240)); r.t(56, 12, '큐시트', 10, INK); rs = random.Random(6)
    for i in range(14): y = 22 + i * 9.6; r.line([(6, y), (106, y)], (130, 132, 138), .5); r.rect(9, y + 3.6, 17, y + 5.4, (100, 102, 108)); r.rect(26, y + 3.6, 26 + rs.uniform(20, 46), y + 5.4, (70, 72, 80)); r.rect(84, y + 3.6, 98, y + 5.4, (120, 122, 128))
    for x in (21, 80): r.line([(x, 22), (x, 152)], (130, 132, 138), .5)
    r.line([(24, 60), (76, 64)], RD, 1.2); r.hand(60, 136, '끝!', 12, RD); r.end()
    r = R(256, 702, 192, 128, (38, 104, 84))       # 재단 매트
    for i in range(20): r.line([(6 + i * 9.47, 6), (6 + i * 9.47, 122)], (150, 190, 160) if i % 5 == 0 else (80, 140, 116), .9 if i % 5 == 0 else .4)
    for i in range(13): r.line([(6, 6 + i * 9.66), (186, 6 + i * 9.66)], (150, 190, 160) if i % 5 == 0 else (80, 140, 116), .9 if i % 5 == 0 else .4)
    for _ in range(26): x, y, a, L = random.uniform(16, 176), random.uniform(12, 116), random.uniform(0, 3.14), random.uniform(8, 50); r.line([(x, y), (x + math.cos(a) * L, y + math.sin(a) * L)], (66, 128, 106), .5)
    r.end()
def notes():
    r = R(0, 784, 256, 240, (250, 250, 250)); c = [(250, 226, 110), (244, 168, 178), (168, 214, 236), (190, 226, 150)]      # 붙임쪽지 무리
    t = ['빛!', '소리', '종이', '왜?', '손잡이', '다시', '싸게', '더 크게', '바퀴', '색', '밤에', '친구']
    for i in range(12): x, y = 8 + i % 4 * 61, 8 + i // 4 * 77; im = Image.new('RGBA', (54 * K, 54 * K), c[(i * 3 + i // 4) % 4] + (255,)); tt = t[i]; ImageDraw.Draw(im).text((27 * K, 25 * K), tt, font=F(15 * K, 420), fill=INK, anchor='mm'); im = im.rotate(random.uniform(-7, 7), expand=True, resample=Image.BICUBIC); r.im.paste(im, (x * K, y * K), im)
    r.end()
    r = R(256, 830, 256, 194, (250, 250, 250)); D = INK         # 로봇 팔 도식
    r.line([(30, 168), (110, 168)], D, 2); r.rect(50, 146, 90, 168, None, D, 2); r.line([(70, 146), (58, 92)], D, 3); r.ell(58, 88, 7, o=D, w=2); r.line([(64, 84), (128, 52)], D, 3); r.ell(133, 49, 6, o=D, w=2); r.line([(138, 52), (162, 74)], D, 2.4); r.line([(162, 74), (158, 86)], D, 2); r.line([(162, 74), (174, 80)], D, 2); r.arc(70, 146, 34, 220, 300, RD, 1.6); r.hand(92, 112, 'θ1', 14, RD); r.arc(58, 88, 22, 320, 60, RD, 1.6); r.hand(82, 86, 'θ2', 14, RD); r.hand(146, 24, '집게', 14, BL); r.hand(18, 8, '로봇 팔 v2', 20, BL)
    r.hand(170, 108, 'L1 = 18', 13, D); r.hand(170, 128, 'L2 = 15', 13, D); r.hand(150, 158, '서보 3개 → 4개!', 13, RD); r.end(.25)
    r = R(512, 832, 128, 96, (250, 250, 248)); r.rect(2, 2, 126, 94, None, (190, 36, 32), 2.6); r.t(64, 22, '이전 물품', 15, (190, 36, 32)); r.t(64, 46, '본관 → 신관', 14, INK); r.line([(14, 62), (114, 62)], (120, 120, 120), .8); r.hand(18, 66, '깨짐 주의', 14, INK); r.end()       # 이삿짐 이름표
    r = R(640, 756, 96, 172, (248, 248, 246)); r.t(48, 10, '시력검사표', 7, INK)        # 시력검사표
    sz = [22, 17, 14, 11, 9, 7.5, 6, 5]; y = 24
    for i, s in enumerate(sz):
        n = 1 + min(i, 5)
        for j in range(n):
            x = 48 + (j - (n - 1) / 2) * (s + 7)
            if (i + j) % 2: r.t(x, y + s / 2, random.choice('가나다마바'), s, INK)
            else: r.ell(x, y + s / 2, s * .5, o=INK, w=max(1, s * .2)); a = random.choice(((1, 0), (-1, 0), (0, 1), (0, -1))); r.rect(x + a[0] * s * .5 - s * .16, y + s / 2 + a[1] * s * .5 - s * .16, x + a[0] * s * .5 + s * .16, y + s / 2 + a[1] * s * .5 + s * .16, (248, 248, 246))
        y += s + 7.6
    r.end()
    r = R(736, 756, 112, 80, (240, 246, 240)); r.rect(0, 0, 112, 20, (24, 120, 74)); r.t(56, 10, '비상 샤워', 12, (250, 250, 250)); r.line([(44, 30), (68, 30)], (24, 120, 74), 3); r.ell(56, 46, 5, f=(24, 120, 74)); [r.line([(48 + i * 4, 33), (47 + i * 4.4, 40)], (24, 120, 74), 1) for i in range(5)]; r.line([(56, 50), (56, 66)], (24, 120, 74), 5); r.line([(46, 56), (66, 56)], (24, 120, 74), 3); r.end()
    r = R(848, 736, 112, 100, (252, 252, 250)); r.ell(56, 42, 32, o=RD, w=5); r.rr(38, 32, 62, 56, 3, (60, 64, 72)); r.arc(64, 42, 7, 270, 90, (60, 64, 72), 3); r.line([(34, 20), (78, 64)], RD, 5); r.t(56, 88, '음식물 반입 금지', 11, INK); r.end()
    r = R(736, 836, 160, 92, (250, 250, 248)); r.rect(0, 0, 160, 16, (40, 84, 150)); r.t(80, 8, '손 씻기 6단계', 9, (250, 250, 250))
    for i in range(6): x, y = 28 + i % 3 * 52, 36 + i // 3 * 36; r.rr(x - 22, y - 15, x + 22, y + 15, 3, (226, 236, 244), (120, 150, 180), .7); r.ell(x - 6, y, 8, 5, f=(236, 200, 172), o=(170, 120, 90), w=.7); r.ell(x + 6, y + 1, 8, 5, f=(236, 200, 172), o=(170, 120, 90), w=.7); r.t(x - 18, y - 10, str(i + 1), 7, (40, 84, 150))
    r.end()
    r = R(896, 836, 128, 92, (252, 252, 250)); r.t(64, 10, '자리 배치', 8, INK)
    for j in range(5):
        for i in range(8): x, y = 14 + i * 12.6 + (6 if i > 3 else 0), 22 + j * 13; r.rr(x, y, x + 10, y + 8, 1.2, (214, 224, 236) if (i + j * 3) % 7 else (240, 170, 160), (90, 100, 120), .5)
    r.end()
def late():          # 나중에 더한 칸: 컴퓨터실 판서, 대학원 식, 할 일 목록, 반납표
    r = R(512, 928, 256, 96, (250, 250, 250)); r.hand(8, 5, '파이썬 기초 13주차', 13, BL); r.line([(8, 24), (130, 23)], BL, 1.2)
    for i, (a, c) in enumerate((('for i in range(12):', INK), ('    print("안녕", i)', INK), ('# 마지막 줄까지 실행!', GN))): r.hand(12, 29 + i * 14, a, 10, c)
    r.hand(150, 8, '과제 제출', 12, RD); r.hand(150, 25, '11/28 자정까지', 11, INK); r.rr(146, 45, 248, 88, 5, None, RD, 1.6); r.hand(153, 49, 'USB 챙기고', 11, RD); r.hand(153, 67, '로그아웃!!', 12, RD); r.hand(12, 75, '수고 많았습니다 :)', 11, BL); r.end(.2)
    r = R(768, 928, 256, 96, (250, 250, 250)); r.line([(14, 8), (14, 84), (104, 84)], INK, 1.5); P = [(14 + i * 2, 80 - 68 * math.exp(-i * .085) * (1 + .10 * math.sin(i * 1.7))) for i in range(44)]
    P = [(x, 10 + (80 - y) * 0 + y * .0 + 70 * (1 - math.exp(-i * .085)) * (1 + .05 * math.sin(i * 1.9)) * .97) for i, (x, y) in enumerate(P)]; r.line(P, BL, 1.6, 'curve'); r.line([(14, 24)] + [(14 + i * 9, 24 + 38 * (1 - math.exp(-i * .4)) - i * i * .22) for i in range(1, 11)], RD, 1.5, 'curve'); r.hand(64, 20, '왜 올라감??', 10, RD); r.hand(62, 66, 'train', 9, BL)
    r.hand(118, 6, 'L = Σ(y - f(x))² + λ|w|²', 10, INK); r.hand(118, 25, '∂L/∂w = 0  →  w* = ?', 10, INK); r.line([(118, 43), (244, 41)], INK, 1); r.hand(118, 47, 'n = 24 (부족!)', 11, RD); r.hand(118, 64, 'p < .05 나와라 제발', 11, GN); r.hand(176, 80, '→ 실험 5 다시', 9, INK); r.end(.2)
    r = R(960, 576, 64, 260, (250, 246, 226)); r.hand(8, 8, '할 일', 13, RD)
    for i, (a, d) in enumerate((('실험 3', 1), ('실험 4', 1), ('그림 5', 1), ('참고문헌', 1), ('교수님 답', 0), ('인쇄 6부', 1), ('제본', 0), ('심사', 0), ('짐 싸기', 0), ('졸업…', 0))):
        y = 34 + i * 21.5; r.rect(6, y + 3, 13, y + 10, None, INK, 1); r.hand(17, y, a, 9.5, INK)
        if d: r.line([(6, y + 6), (9, y + 10), (15, y)], RD, 1.5); r.line([(17, y + 8), (54, y + 7)], (120, 120, 130), .9)
    r.end(.2)
    r = R(448, 702, 64, 44, (248, 248, 246)); r.rect(0, 0, 64, 12, (30, 100, 166)); r.t(32, 6, '전산 자산', 7.5, (250, 250, 250)); r.t(32, 21, '한울대 2021-0417', 6, INK); [r.rect(8 + i * 3, 28, 8 + i * 3 + (i * 7 % 3 + 1) * .7, 40, INK) for i in range(16)]; r.end()
    r = R(448, 746, 64, 44, (250, 226, 110)); r.t(32, 14, '반납 완료', 12, (170, 30, 30)); r.line([(8, 25), (56, 25)], INK, .6); r.t(32, 34, '11/30  전산팀', 8, INK); r.end()
def plate():
    r = R(512, 176, 128, 32, (14, 14, 17)); r.rect(2, 2, 126, 30, None, (190, 150, 70), .8); r.t(64, 12.5, '부  총  장', 14, (222, 184, 98)); r.t(64, 25, 'VICE PRESIDENT', 5.5, (200, 164, 86)); r.end()
for f in (news, panels, small, drawings, boards, body, tables, papers, notes, late, plate): f()
q = 88
while True:
    for o in OUT: A.save(o, quality=q, subsampling=1, optimize=True)
    if os.path.getsize(OUT[0]) < 250000 or q < 50: break
    q -= 3
A.save(S + '/w_D/atlas_D_look.png'); print('quality', q, os.path.getsize(OUT[0]))
