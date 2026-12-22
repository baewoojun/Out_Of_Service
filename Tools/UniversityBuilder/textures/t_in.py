import sys
sys.argv = [sys.argv[0], sys.argv[1]] + sys.argv[2:]
from texlib import *
only = sys.argv[2].split(',') if len(sys.argv) > 2 else None
def go(n): return only is None or n in only
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
FB = 'C:/Windows/Fonts/malgunbd.ttf'; FR = 'C:/Windows/Fonts/malgun.ttf'
def F(s, b=True): return ImageFont.truetype(FB if b else FR, s)
def mix(a, b, t): a = np.asarray(a, np.float32); b = np.asarray(b, np.float32); return a + (b - a) * t[..., None]

if go('seatb'):  # 객실 의자 천(세모 무늬)
    c = N / 8; row = np.floor(yy / c); u = ((xx + (row % 2) * c / 2) % c) / c; v = 1 - (yy % c) / c
    tri = np.clip((1 - np.abs(u - .5) * 2 - v) * 14, 0, 1) * (.25 + .75 * (1 - v)); w = .5 + .25 * np.sin(xx * np.pi / 3) + .25 * np.sin(yy * np.pi / 3); g = rng(5).normal(0, 1, (N, N)).astype(np.float32)
    rgb = mix((30, 52, 118), (50, 80, 156), tri * .62) * (.80 + .28 * w + .05 * g + .05 * noise(1.1, 6))[..., None]; save('seatb', rgb, w * 1.6 + blur(g, .7) * .5, 1.1, .20 + .10 * w, size=1024)
if go('carpetg'):  # 초록 줄무늬 카펫
    r = rng(8); cols = []; x = 0
    while x < N:
        wd = int(r.integers(9, 17)); cols.append((x, min(N, x + wd), r.random(), r.random() * 6.28)); x += wd
    base = np.zeros((N, N, 3), np.float32); h = np.zeros((N, N), np.float32)
    for a, b, t, p in cols:
        u = (np.arange(a, b) - a + .5) / (b - a); prof = np.sin(u * np.pi) ** .6; lo = .62 + .38 * np.abs(np.sin(yy[:, a:b] * np.pi / 17 + p)); col = np.array((92, 118, 36)) * (1 - t) + np.array((172, 190, 74)) * t; base[:, a:b] = col * (.45 + .55 * prof * lo)[..., None]; h[:, a:b] = prof * lo * 5
    g = blur(rng(9).normal(0, 1, (N, N)).astype(np.float32), .8); base *= (1 + .16 * g + .05 * noise(1.2, 10))[..., None]; save('carpetg', base, h + g * 1.2, .9, .12, size=1024)
if go('btile'):  # 얇고 긴 회색 벽타일
    bw, bh = N / 4, N / 20; row = np.floor(yy / bh).astype(int); off = rng(3).random(20)[row % 20] * bw; cx = np.floor((xx + off) / bw).astype(int) % 4; u = ((xx + off) % bw); v = yy % bh; d = np.minimum(np.minimum(u, bw - u), np.minimum(v, bh - v)); t = rng(4).normal(0, 1, (20, 4))[row % 20, cx]; t2 = rng(14).normal(0, 1, (20, 4))[row % 20, cx]
    face = sm(d, 2.0, 5.5); n1 = noise(1.0, 21); rgb = np.stack([176 + 8 * t + 3 * t2 + 5 * n1, 174 + 8 * t + 5 * n1, 166 + 8 * t - 3 * t2 + 5 * n1], -1) * (.52 + .48 * face)[..., None]; save('btile', rgb, face * 7 + n1 * .8 + t * 1.2 * face, .8, .42 * face + .08, ao=.55 + .45 * face, size=1024)
if go('marbled'):  # 짙은 갈색 대리석
    a = noise(1.15, 31); b = noise(1.3, 32); v1 = np.exp(-(np.abs(noise(1.25, 33, ax=1.2) + .35 * a) / .035)); v2 = np.exp(-(np.abs(noise(1.1, 34) + .3 * b) / .022)) * sm(b, -.2, 1.0); t = sm(a, -1.6, 1.8)
    rgb = mix((36, 32, 27), (92, 80, 60), t * .8); rgb = mix(rgb, (54, 62, 50), sm(b, .2, 1.6) * .5); rgb = mix(rgb, (196, 182, 150), np.clip(v1 * .55 * sm(noise(1.2, 35), -.3, 1.2) + v2 * .55, 0, 1)); save('marbled', rgb + rng(36).normal(0, 2.5, (N, N))[..., None], noise(.9, 37) * .12, .5, .93, size=1024)
if go('headrest'):
    W2, H2 = 1024, 900; n = noise(.6, 41, n=1024)[:H2]; w = np.sin(np.arange(1024) * 1.2)[None] * np.sin(np.arange(H2) * 1.2)[:, None]; im = Image.fromarray(np.clip(np.stack([232 + n * 3 + w * 4, 231 + n * 3 + w * 4, 226 + n * 3 + w * 4], -1), 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    d.text((512, 560), 'HANUL', font=F(120), fill=(34, 52, 96), anchor='mm'); d.text((512, 690), 'AIRLINES', font=F(104), fill=(34, 52, 96), anchor='mm'); im = im.filter(ImageFilter.GaussianBlur(1)); im.save(O + 'headrest_c.png'); print('headrest')
if go('cloudwin'):  # 객실 창에 붙은 하늘 그림
    n = noise(1.5, 51, n=1024, ax=.5); y = np.linspace(0, 1, 1024)[:, None]; s = mix((70, 130, 205), (190, 218, 240), np.broadcast_to(y, (1024, 1024)).copy()); c = sm(n + (y - .45) * 3.2, .1, 1.3); Image.fromarray(np.clip(mix(s, (248, 250, 252), c * .9), 0, 255).astype(np.uint8)).resize((512, 512), Image.LANCZOS).save(O + 'cloudwin_c.png'); print('cloudwin')
if go('banner'):
    im = Image.new('RGB', (2400, 480), (246, 247, 248)); d = ImageDraw.Draw(im); d.polygon([(0, 0), (300, 0), (90, 480), (0, 480)], fill=(28, 128, 148)); d.polygon([(0, 260), (210, 480), (0, 480)], fill=(204, 52, 62)); d.polygon([(2400, 480), (2070, 480), (2310, 0), (2400, 0)], fill=(28, 128, 148)); d.polygon([(2400, 180), (2220, 480), (2400, 480)], fill=(204, 52, 62)); d.rounded_rectangle((640, 44, 1760, 136), 46, fill=(28, 128, 148)); d.text((1200, 90), '2026 한울대학교 외국인 유학생 동문회', font=F(58), fill=(255, 255, 255), anchor='mm'); d.text((1200, 228), '본관 송별의 밤', font=F(132), fill=(24, 74, 112), anchor='mm'); d.text((1200, 378), '2026. 11. 27.(금) 18:00   |   본관 1층 글로벌라운지', font=F(52, False), fill=(70, 74, 80), anchor='mm'); im.resize((1600, 320), Image.LANCZOS).save(O + 'banner_c.png'); print('banner')
if go('plates'):  # 호실 표지판 2×4
    T = [('301', '강의실'), ('302', '강의실'), ('303', '세미나실'), ('304', '학과 사무실'), ('305', '교수 연구실'), ('306', '컴퓨터실'), ('307', '강의실'), ('308', '조교실')]; im = Image.new('RGB', (1024, 1024)); d = ImageDraw.Draw(im)
    for i, (a, b) in enumerate(T):
        x, y = (i % 2) * 512, (i // 2) * 256; d.rectangle((x, y, x + 511, y + 255), fill=(238, 239, 240)); d.rectangle((x, y, x + 150, y + 255), fill=(34, 78, 128)); d.text((x + 75, y + 128), a, font=F(66), fill=(255, 255, 255), anchor='mm'); d.text((x + 330, y + 118), b, font=F(52), fill=(40, 44, 50), anchor='mm'); d.rectangle((x + 190, y + 176, x + 470, y + 179), fill=(160, 166, 172)); d.text((x + 330, y + 206), 'HANUL UNIVERSITY', font=F(22, False), fill=(120, 126, 132), anchor='mm')
    im.save(O + 'plates_c.png'); print('plates')
if go('board'):  # 게시판
    r = rng(61); g = noise(.5, 62, n=1024); a = np.clip(np.stack([168 + g * 10, 122 + g * 9, 78 + g * 8], -1), 0, 255).astype(np.uint8); im = Image.fromarray(a).resize((2048, 1024)); ps = Image.open(O + 'posters_c.png').convert('RGB'); pp = Image.open(O + 'papers_c.png').convert('RGB'); pw, ph = ps.width // 4, ps.height // 2; qw, qh = pp.width // 2, pp.height // 2
    for i, (x, y, k, s) in enumerate([(60, 70, 1, 400), (330, 60, 4, 430), (1500, 60, 6, 420), (1770, 90, 3, 400), (640, 80, -1, 330), (900, 70, -2, 330), (1180, 90, -3, 330), (620, 560, -4, 330), (880, 540, 2, 420), (1200, 560, -1, 330), (80, 560, -2, 330), (350, 590, -3, 330), (1480, 570, -2, 330), (1760, 560, -4, 330)]):
        if k > 0: t = ps.crop(((k % 4) * pw, (k // 4) * ph, (k % 4 + 1) * pw, (k // 4 + 1) * ph)); w = int(s * .5)
        else: q = -k - 1; t = pp.crop(((q % 2) * qw, (q // 2) * qh, (q % 2 + 1) * qw, (q // 2 + 1) * qh)); w = int(s * .707)
        t = t.resize((w, s), Image.LANCZOS).convert('RGBA'); an = float(r.normal(0, 2.2)); sh = Image.new('RGBA', t.size, (20, 12, 6, 110)).rotate(an, expand=True, resample=Image.BICUBIC); t = t.rotate(an, expand=True, resample=Image.BICUBIC); im.paste(sh, (x + 5, y + 7), sh.filter(ImageFilter.GaussianBlur(3))); im.paste(t, (x, y), t); d = ImageDraw.Draw(im); c = [(206, 40, 40), (40, 96, 190), (240, 190, 40)][i % 3]; d.ellipse((x + w // 2 - 9, y + 8, x + w // 2 + 9, y + 26), fill=c)
    im.save(O + 'board_c.png'); print('board')
if go('nogo'):
    im = Image.new('RGB', (900, 640), (248, 247, 242)); d = ImageDraw.Draw(im); d.rectangle((0, 0, 900, 150), fill=(196, 34, 30)); d.text((450, 76), '통행 금지', font=F(104), fill=(255, 255, 255), anchor='mm'); d.text((450, 262), '서쪽 계단 폐쇄', font=F(92), fill=(30, 30, 32), anchor='mm'); d.text((450, 392), '이전 물품 적치 중', font=F(60, False), fill=(60, 60, 64), anchor='mm'); d.text((450, 478), '동쪽 계단을 이용하세요  →', font=F(58), fill=(196, 34, 30), anchor='mm'); d.text((450, 578), '시설관리팀', font=F(36, False), fill=(110, 110, 114), anchor='mm'); im.save(O + 'nogo_c.png'); print('nogo')
if go('burger'):  # 햄버거 가게 메뉴판 3칸
    im = Image.new('RGB', (2400, 640), (30, 16, 12)); d = ImageDraw.Draw(im); r = rng(71); items = [('한울버거', '4,900'), ('더블치즈버거', '6,800'), ('새우버거', '5,600'), ('치킨버거', '5,900'), ('불고기버거', '4,500'), ('감자튀김', '2,300')]
    for p in range(3):
        x0 = p * 800; d.rectangle((x0 + 8, 8, x0 + 792, 632), fill=[(172, 34, 24), (36, 22, 16), (226, 158, 34)][p])
        for q in range(2):
            cx, cy = x0 + 210 + q * 390, 250; s = 1.0
            def E(dy, w, h, c): d.ellipse((cx - w * s, cy + dy * s - h * s, cx + w * s, cy + dy * s + h * s), fill=c)
            d.rounded_rectangle((cx - 128, cy + 52, cx + 128, cy + 104), 26, fill=(206, 136, 62)); d.rounded_rectangle((cx - 138, cy + 18, cx + 138, cy + 58), 18, fill=(84, 42, 22)); d.polygon([(cx - 140, cy + 14), (cx + 140, cy + 14), (cx + 96, cy + 46), (cx + 40, cy + 18), (cx - 50, cy + 50)], fill=(248, 190, 52)); d.rounded_rectangle((cx - 144, cy - 8, cx + 144, cy + 16), 12, fill=(92, 158, 48)); d.rounded_rectangle((cx - 120, cy - 22, cx + 120, cy - 4), 8, fill=(206, 52, 38)); d.pieslice((cx - 134, cy - 128, cx + 134, cy + 88), 180, 360, fill=(222, 152, 72)); d.pieslice((cx - 110, cy - 118, cx + 60, cy + 40), 190, 300, fill=(238, 178, 102))
            for _ in range(16): a = r.uniform(-2.7, -.4); rr = r.uniform(.3, .85); d.ellipse((cx + np.cos(a) * 110 * rr - 5, cy - 22 + np.sin(a) * 92 * rr - 3, cx + np.cos(a) * 110 * rr + 5, cy - 22 + np.sin(a) * 92 * rr + 3), fill=(250, 232, 196))
            n, c = items[p * 2 + q]; d.text((cx, 430), n, font=F(48), fill=(255, 250, 240), anchor='mm'); d.text((cx, 506), c + '원', font=F(56), fill=(255, 226, 120) if p != 2 else (120, 24, 16), anchor='mm')
        d.text((x0 + 400, 62), ['오늘의 세트', '단품 메뉴', '사이드'][p], font=F(54), fill=(255, 255, 255), anchor='mm')
    im.filter(ImageFilter.GaussianBlur(.8)).save(O + 'burger_c.png'); print('burger')
if go('goods'):  # 매대 상품 줄(봉지·상자·병)
    r = rng(81); im = Image.new('RGB', (2048, 1024), (24, 25, 27)); d = ImageDraw.Draw(im); P2 = [(206, 44, 36), (238, 176, 36), (40, 112, 190), (62, 146, 70), (232, 232, 226), (150, 60, 140), (240, 120, 40), (30, 34, 60), (190, 220, 230), (110, 66, 40)]
    for row in range(4):
        x = 6; yb = (row + 1) * 256 - 10
        while x < 2040:
            w = int(r.integers(54, 118)); h = int(r.integers(130, 214)); c = P2[int(r.integers(len(P2)))]; c2 = P2[int(r.integers(len(P2)))]; n = int(r.integers(1, 4))
            for j in range(n):
                if x + w > 2046 or r.random() < .10: x += w; continue
                d.rounded_rectangle((x + 2, yb - h, x + w - 2, yb), 8, fill=c); d.rectangle((x + 8, yb - h * .62, x + w - 8, yb - h * .34), fill=c2); d.rectangle((x + 14, yb - h * .84, x + w - 14, yb - h * .74), fill=(245, 245, 240)); d.line((x + 6, yb - h + 8, x + 6, yb - 6), fill=tuple(min(255, int(q * 1.35)) for q in c), width=4); d.line((x + w - 5, yb - h + 8, x + w - 5, yb - 6), fill=tuple(int(q * .55) for q in c), width=5); x += w
            x += int(r.integers(2, 12))
    im.filter(ImageFilter.GaussianBlur(1.0)).save(O + 'goods_c.png'); print('goods')
