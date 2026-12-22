# 게임용 무늬: 시안 무늬를 줄이고(색=JPG, 굴곡=JPG 4:4:4, 매끄러움=PNG) 모자란 것을 새로 만든다
import os, sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter
S = os.path.dirname(os.path.abspath(__file__)); T = S + '/u/Assets/T2/'; O = S + '/g/Assets/Maps/University/Textures/'; os.makedirs(O, exist_ok=True)
rng = np.random.default_rng(11); random.seed(11)
def save(im, n, q=86):
    im = im.convert('RGB') if n.endswith('.jpg') else im
    im.save(O + n, quality=q, subsampling=0, optimize=True) if n.endswith('.jpg') else im.save(O + n, optimize=True)
def conv(n, c=1024, nn=1024, m=512, q=86, nq=88):
    im = Image.open(T + n + '_c.png'); save(im.resize((c, c), Image.LANCZOS), n + '_c.jpg', q)
    if nn and os.path.exists(T + n + '_n.png'): save(Image.open(T + n + '_n.png').convert('RGB').resize((nn, nn), Image.LANCZOS), n + '_n.jpg', nq)
    if m and os.path.exists(T + n + '_m.png'):
        a = Image.open(T + n + '_m.png').convert('RGBA'); b = np.asarray(a).reshape(-1, 4).astype(float).std(0)
        if b.max() < 3: m = 8
        save(Image.merge('RGBA', [x.resize((m, m), Image.LANCZOS) for x in a.split()]), n + '_m.png')
def pic(n, w, q=88, alpha=False):
    im = Image.open(T + n + '_c.png'); s = min(1, w / max(im.size)); im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS) if s < 1 else im
    save(im, n + ('_c.png' if alpha else '_c.jpg'), q)
NOTO = S + '/g/Assets/OutOfService/UI/Fonts/NotoSansKR.ttf'
def F(sz, b=True):
    f = ImageFont.truetype(NOTO, sz)
    try: f.set_variation_by_axes([700 if b is True else 400 if b is False else b])
    except Exception: pass
    return f
def blur(a, s): return gaussian_filter(a, s, mode='wrap')
def noise(n, *sc):          # 이음매 없는 여러 크기 잡음(평균 0, 표준편차 1)
    o = np.zeros((n, n))
    for s, w in sc: x = blur(rng.standard_normal((n, n)), s); o += w * x / (x.std() + 1e-9)
    return o / (o.std() + 1e-9)
def nrm(h, k):              # 높이 → 굴곡(유니티 방향)
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k; v = np.dstack([-dx, dy, np.ones_like(h)]); v /= np.linalg.norm(v, axis=2, keepdims=True); return Image.fromarray(((v * .5 + .5) * 255).round().astype(np.uint8))
def mask(sm, ao=None, me=None): z = np.zeros_like(sm); return Image.fromarray((np.clip(np.dstack([z if me is None else me, np.ones_like(sm) if ao is None else ao, z + .5, sm]), 0, 1) * 255).round().astype(np.uint8), 'RGBA')
def rgb(a): return Image.fromarray(np.clip(a, 0, 255).round().astype(np.uint8))
def col(c, l): return np.dstack([np.full_like(l, c[0]) * l, np.full_like(l, c[1]) * l, np.full_like(l, c[2]) * l])

def base():
    for n in ('gr_floor', 'gr_orange', 'gr_wall', 'gr_grey', 'gr_dark', 'gr_pink'): conv(n, 1024, 0, 512, 84)
    for n in ('plaster', 'oak', 'terrazzo'): conv(n, 1024, 1024, 512)
    for n in ('paint', 'leather', 'jersey', 'fleece', 'brushed', 'marbled', 'shutter', 'seatb', 'oldtile'): conv(n, 1024 if n in ('oldtile', 'seatb') else 512, 512, 256 if n not in ('oldtile', 'shutter') else 512)
    for n in ('carpet', 'textile', 'btile', 'brick', 'carpetg'): conv(n, 1024, 512, 512, 82)
    for n, w in dict(board=1536, directory=1500, donor=1024, notice=1100, posters=2048, papers=1024, nogo=900, firebox=640, exit=600, kiosk=900, burger=1600, goods=1600, banner=1200, tape=1024, sign_3d=1024, sign_burger=1024, sign_cvs=1024, sign_main=1024, sign_xr=1024, tv1=960, tv2=960, tv3=960, headrest=512).items(): pic(n, w)

def ctile():     # 천장 텍스 600x600, 4x4칸 = 2.4m
    n = 1024; y, x = np.mgrid[0:n, 0:n]; c = n // 4; u, v = x % c, y % c; e = np.minimum(np.minimum(u, c - 1 - u), np.minimum(v, c - 1 - v)).astype(float); bar = e < 3.1
    worm = noise(n, (1.1, 1), (2.2, .5)); pit = np.clip((worm - 1.75) * 2.0, 0, 1) * .75; pin = blur((rng.random((n, n)) > .990).astype(float), .62) * 4; pit = np.clip(pit + np.clip(pin, 0, 1) * .8, 0, 1) * (~bar)
    tone = np.zeros((n, n))
    for i in range(4):
        for j in range(4): tone[i * c:(i + 1) * c, j * c:(j + 1) * c] = rng.normal(0, .012)
    l = .93 + tone + noise(n, (60, 1), (14, .4)) * .010 - pit * .21; l = np.where(bar, .97 - (e > 2.2) * .10, l); sh = np.exp(-np.clip(e - 3, 0, 99) / 2.2) * (~bar) * .30; l -= sh
    a = col((238, 236, 229), l); st = np.clip(noise(n, (70, 1), (24, .35)) - 2.35, 0, 1) * (~bar); ring = np.exp(-((st - .22) / .10) ** 2) * (st > .02); a *= 1 - (st * .16 + ring * .16)[..., None] * np.array([.35, .7, 1.25]); save(rgb(a), 'ctile_c.jpg', 86)
    h = np.where(bar, 1.0, .0) - pit * .55 + worm * .02; save(nrm(blur(h, .7), 1.9), 'ctile_n.jpg', 90); save(mask(np.where(bar, .55, .12), 1 - sh * .9 - pit * .4).resize((512, 512), Image.LANCZOS), 'ctile_m.png')
def vinyl():     # 낡은 데코타일 450x450, 4x4칸 = 1.8m
    n = 1024; y, x = np.mgrid[0:n, 0:n]; c = n // 4; u, v = x % c, y % c; e = np.minimum(np.minimum(u, c - 1 - u), np.minimum(v, c - 1 - v)).astype(float); seam = np.exp(-(e / .9) ** 2); tone = np.zeros((n, n)); lift = np.zeros((n, n)); rot = np.zeros((n, n), int)
    for i in range(4):
        for j in range(4): q = (slice(i * c, (i + 1) * c), slice(j * c, (j + 1) * c)); tone[q] = rng.normal(0, .022); lift[q] = rng.normal(0, 1)
    f1 = noise(n, (1.6, 1), (4, .6)); f2 = noise(n, (2.2, 1), (6, .5)); fl = np.clip((f1 - .9) * 1.6, 0, 1); dk = np.clip((f2 - .95) * 1.6, 0, 1); vein = noise(n, (9, 1), (26, 1)); l = .93 + tone + vein * .016
    a = col((190, 180, 162), l); a = a * (1 - fl[..., None] * .55) + np.array([226, 219, 204]) * fl[..., None] * .55; a = a * (1 - dk[..., None] * .5) + np.array([128, 112, 94]) * dk[..., None] * .5; dirt = np.clip(noise(n, (90, 1), (30, .5)) * .5 + .3, 0, 1); a *= 1 - dirt[..., None] * np.array([.07, .085, .11]); a *= 1 - seam[..., None] * .52
    sc = np.zeros((n, n))
    im = Image.new('L', (n, n)); d = ImageDraw.Draw(im)
    for _ in range(90): x0, y0 = rng.random(2) * n; an = rng.random() * 6.28; L = rng.gamma(2, 22); d.line([(x0, y0), (x0 + math.cos(an) * L, y0 + math.sin(an) * L)], fill=int(60 + rng.random() * 130), width=1)
    sc = blur(np.asarray(im) / 255., .6); a *= 1 - sc[..., None] * .22; save(rgb(a), 'vinyl_c.jpg', 86)
    h = -seam * 1.1 + np.where(e < 5, e / 5 * .25, .25) + noise(n, (26, 1)) * .10 + noise(n, (1.2, 1)) * .010 - sc * .25; save(nrm(h, 1.1), 'vinyl_n.jpg', 90); save(mask(.66 + noise(n, (34, 1), (9, .5)) * .05 - dirt * .16 - seam * .4 - sc * .25 + tone, 1 - seam * .5).resize((512, 512), Image.LANCZOS), 'vinyl_m.png')
def tiles(nm, nx, ny, colr, gr, gap, sm, tv, bev=3, n=1024):   # 화장실 타일
    y, x = np.mgrid[0:n, 0:n].astype(float); cw, ch = n / nx, n / ny; u, v = x % cw, y % ch; e = np.minimum(np.minimum(u, cw - 1 - u), np.minimum(v, ch - 1 - v)); g = np.clip((gap - e) / 1.2 + .5, 0, 1); tone = np.zeros((n, n)); tx = np.zeros((n, n)); ty = np.zeros((n, n))
    for i in range(ny):
        for j in range(nx): q = (slice(round(i * ch), round((i + 1) * ch)), slice(round(j * cw), round((j + 1) * cw))); tone[q] = rng.normal(0, tv); tx[q] = rng.normal(0, 1); ty[q] = rng.normal(0, 1)
    d = np.clip(noise(n, (50, 1), (12, .5)) * .5 + .25, 0, 1); l = 1 + tone + noise(n, (6, 1), (30, 1)) * .007; a = col(colr, l) * (1 - d[..., None] * np.array([.03, .045, .075])); gc = np.array(gr) * (1 - d[..., None] * .38) * (1 + noise(n, (2, 1))[..., None] * .05); a = a * (1 - g[..., None]) + gc * g[..., None]; save(rgb(a), nm + '_c.jpg', 86)
    h = np.clip((e - gap) / bev, 0, 1) ** .5 * 1.3 + ((u / cw - .5) * tx + (v / ch - .5) * ty) * .35 + noise(n, (40, 1)) * .22; save(nrm(h, 1.0), nm + '_n.jpg', 90); save(mask((sm - d * .12) * (1 - g) + .15 * g, 1 - g * .45).resize((512, 512), Image.LANCZOS), nm + '_m.png')
def frost():     # 뿌연 창 너머로 번진 달빛 (밝기만, 색은 재질에서)
    n = 512; y, x = np.mgrid[0:n, 0:n] / n; l = .34 + .62 * np.exp(-((y - .30) / .34) ** 2) * (.72 + .28 * np.cos((x - .42) * 2 * math.pi)); im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im)
    def br(px, py, an, L, w):
        if L < 9: return
        qx, qy = px + math.cos(an) * L, py - math.sin(an) * L; d.line([(px, py), (qx, qy)], fill=255, width=max(1, int(w)))
        for s in (-1, 1): br(qx, qy, an + s * random.uniform(.25, .62), L * random.uniform(.66, .82), w * .68)
    br(150, 520, 1.62, 108, 17); br(395, 530, 1.45, 84, 12); t = gaussian_filter(np.asarray(im) / 255., 9); hill = 1 / (1 + np.exp(-(y - .80 - .03 * np.sin(x * 6.28 * 2)) * 26)); l = l * (1 - t * .62) * (1 - hill * .72); l = gaussian_filter(l, 5) + rng.standard_normal((n, n)) * .006; save(rgb(np.dstack([l * 255] * 3)), 'frost_c.jpg', 90)
def stains():    # 얼룩 4종(물 샌 자국 세로, 천장 물얼룩, 벽 때, 긁힘) — 투명도만 쓴다
    n = 512; o = Image.new('RGBA', (n * 2, n * 2)); y, x = np.mgrid[0:n, 0:n] / n; ed = np.clip(np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) * 7, 0, 1)
    c1 = np.zeros((n, n)); nn = gaussian_filter(rng.standard_normal((1, n)), (0, 5)); nn = nn / nn.std(); st = np.clip(nn + .2, 0, 2) / 2; ln = np.clip(gaussian_filter(rng.standard_normal((1, n)), (0, 14)), -9, 9); ln = .55 + .28 * ln / ln.std(); c1 = np.repeat(st, n, 0) * np.clip((np.repeat(np.clip(ln, .15, 1), n, 0) - y) * 4, 0, 1) * (.55 + .45 * np.exp(-y * 5)); c1 = gaussian_filter(c1, (6, 1.2)) * np.clip(np.minimum(x, 1 - x) * 8, 0, 1)
    r = np.hypot(x - .5, y - .5) * 2 + noise(n, (52, 1), (15, .4), (5, .14)) * .10; r2 = np.hypot(x - .56, y - .47) * 2.5 + noise(n, (38, 1), (11, .4)) * .11; brk = np.clip(.50 + noise(n, (60, 1)) * .42, .03, 1)
    def tide(q, e): return np.clip((e - q) / .045, 0, 1) ** 1.4 * (.05 + .26 * brk * np.exp(-np.clip(e - q, 0, 9) / .07) + np.clip(noise(n, (34, 1), (10, .4)) * .07 + .06, 0, .2))
    c2 = 1 - (1 - tide(r, .72)) * (1 - tide(r2, .60) * .8); c2 = gaussian_filter(c2, 1.4) * np.clip((1 - np.hypot(x - .5, y - .5) * 2) * 9, 0, 1)
    c3 = np.clip(noise(n, (46, 1), (16, .6), (4, .25)) * .28 + y * .75 - .18, 0, 1) * .75 * ed; im = Image.new('L', (n, n)); d = ImageDraw.Draw(im)
    for _ in range(46): x0, y0 = rng.random(2) * n; L = rng.gamma(2, 36); a = rng.normal(0, .16); d.line([(x0, y0), (x0 + math.cos(a) * L, y0 + math.sin(a) * L)], fill=int(90 + rng.random() * 165), width=1 + int(rng.random() * 2.4))
    c4 = gaussian_filter(np.asarray(im) / 255., .8) * ed
    for i, (c, rgbv) in enumerate(((c1, (30, 22, 13)), (c2, (92, 58, 22)), (c3, (24, 22, 19)), (c4, (14, 14, 15)))): a = np.dstack([np.full((n, n), v) for v in rgbv] + [np.clip(c, 0, 1) * 255]).round().astype(np.uint8); o.paste(Image.fromarray(a, 'RGBA'), ((i % 2) * n, (i // 2) * n))
    o = o.resize((768, 768), Image.LANCZOS); save(o, 'stain_c.png')
def books():     # 책등 4줄, 한 줄 = 폭 1.0m 높이 .25m
    W, H = 1024, 1024; im = Image.new('RGB', (W, H), (12, 11, 10)); d = ImageDraw.Draw(im); ht = np.zeros((H, W)); pal = [(122, 28, 30), (24, 52, 92), (28, 78, 58), (196, 186, 164), (54, 54, 58), (150, 108, 48), (90, 40, 84), (206, 204, 198), (34, 92, 124), (170, 70, 34), (88, 92, 96), (20, 26, 40)]; tt = ['경영학원론', '항공서비스론', '미분적분학', '일반물리학', '한국사 개론', '유기화학', '건축계획', '사회복지론', '컴퓨터구조', '영어회화', '통계학', '신학대전', '교육심리', '회계원리', '국제관계론', '디자인사', '간호학개론', '법학입문', '전자기학', '재료역학']
    for r in range(4):
        x = 2; yb = (r + 1) * 256 - 1
        while x < W - 12:
            w = int(rng.integers(16, 52)); w = min(w, W - 2 - x); h = int(rng.integers(176, 240)); c = np.array(pal[rng.integers(len(pal))]) * rng.uniform(.8, 1.12); d.rectangle([x, yb - h, x + w - 1, yb], fill=tuple(int(min(255, q)) for q in c)); lum = c.mean(); tc = (236, 228, 204) if lum < 120 else (40, 36, 34)
            for k in (0, 1): d.line([(x + (1 if k == 0 else w - 2), yb - h), (x + (1 if k == 0 else w - 2), yb)], fill=tuple(int(q * (.62 if k else 1.18)) if q * 1.18 < 255 else 255 for q in c))
            if rng.random() < .6: yy = yb - h + 16; d.rectangle([x + 2, yy, x + w - 3, yy + 3], fill=tc); d.rectangle([x + 2, yb - 40, x + w - 3, yb - 37], fill=tc)
            if w > 21:
                t = random.choice(tt); fs = min(w - 6, 24); tm = Image.new('RGBA', (170, fs + 8)); ImageDraw.Draw(tm).text((2, 0), t, font=F(fs - 2), fill=tc + (255,)); tm = tm.rotate(-90, expand=True); im.paste(tm, (x + (w - tm.width) // 2, yb - h + 26), tm)
            u = np.linspace(-1, 1, w); ht[yb - h:yb + 1, x:x + w] = (np.sqrt(np.clip(1 - u ** 2 * .9, 0, 1)) * 1.0 + .5)[None, :]; x += w + (1 if rng.random() < .85 else int(rng.integers(6, 30)))
    a = np.asarray(im).astype(float) * (1 + noise(H, (1.5, 1), (30, .8))[..., None] * .03); save(rgb(a), 'books_c.jpg', 88); save(nrm(gaussian_filter(ht, 1), 4).resize((512, 512), Image.LANCZOS), 'books_n.jpg', 88)
def chalk():     # 칠판 글씨 2판 (위: 수식·판서, 아래: 지운 자국과 마지막 인사)
    W, H = 2048, 1024; a = np.zeros((H, W, 3)); n1 = np.kron(noise(512, (60, 1), (14, .6)), np.ones((2, 4)))[:H, :W]; base_ = np.array([34, 62, 50]); a[:] = base_; sm = gaussian_filter(rng.standard_normal((H, W)), (6, 46)); sm = sm / sm.std(); a += (np.clip(sm * .5 + n1 * .5, -1, 2) * 5 + 8)[..., None] * np.array([.95, 1, .97]); ink = Image.new('L', (W, H)); d = ImageDraw.Draw(ink)
    def tx(x, y, s, t, f=235, an=0):
        q = Image.new('L', (int(len(t) * s * 1.1) + 60, int(s * 2.2))); px = 14
        for ch in t:
            fn = F(max(8, int(s * rng.uniform(.86, 1.06))), int(rng.integers(260, 420))); g = Image.new('L', (int(s * 1.7), int(s * 1.9))); ImageDraw.Draw(g).text((int(s * .3), int(s * .12)), ch, font=fn, fill=int(f * rng.uniform(.82, 1))); g = g.transform(g.size, Image.AFFINE, (1, rng.normal(.10, .07), -s * .1, rng.normal(0, .05), 1, 0), Image.BICUBIC).rotate(rng.normal(0, 5), resample=Image.BICUBIC); q.paste(255, (int(px - s * .3), int(rng.normal(0, s * .035) + s * .1)), g); px += fn.getlength(ch) * .92 + rng.normal(0, s * .02) + (s * .08 if ch == ' ' else 0)
        dx = gaussian_filter(rng.standard_normal((q.height, q.width)), 9); dy = gaussian_filter(rng.standard_normal((q.height, q.width)), 9); from scipy.ndimage import map_coordinates; Y, X = np.mgrid[0:q.height, 0:q.width]; w = map_coordinates(np.asarray(q).astype(float), [Y + dy / dy.std() * s * .022, X + dx / dx.std() * s * .022], order=1); q = Image.fromarray(np.clip(w * 1.15, 0, 255).astype(np.uint8)); q = q.rotate(an, expand=True, resample=Image.BICUBIC); ink.paste(255, (x, y), q)
    tx(70, 30, 58, '12/4 (금)  항공서비스 실무 - 기말 정리', 235, .6); tx(90, 130, 44, '1. 승객 탑승 절차', 225, .4); tx(130, 192, 38, '- 좌석 확인  - 수하물  - 비상구 안내', 215, .3); tx(90, 262, 44, '2. 비상 탈출', 225, .5); tx(130, 324, 38, '- 구명조끼 → 문 개방 → 슬라이드', 215, .4); tx(130, 382, 38, '* 전원이 나가면 손전등 사용!', 240, .2); tx(1180, 130, 46, 'F = ma      E = mc²', 215, -.6); tx(1180, 214, 46, '∫ f(x)dx = F(b) - F(a)', 215, .4); d.rectangle([1170, 300, 1830, 470], outline=200, width=4); tx(1200, 330, 52, '시험: 12/18 10시 대강의실', 240, 0)
    tx(120, 560, 92, '그동안 감사했습니다', 235, 1.2); tx(150, 690, 48, '한울대 본관에서의 마지막 수업   2026. 11. 30', 220, .8); tx(1330, 560, 54, '얘들아 안녕 ㅠㅠ', 205, -5); tx(1400, 800, 46, '다음 학기는 새 건물에서', 200, 3); tx(140, 860, 40, '불 끄고 나갈 것', 190, -1.5)
    g = np.asarray(ink) / 255.; g = g * np.clip(.80 + rng.standard_normal((H, W)) * .30, 0, 1.05); g = gaussian_filter(g, .7); er = gaussian_filter((np.asarray(ink) / 255.), (5, 26)); ms = np.zeros((H, W)); ms[:] = er * .5; a = a * (1 - np.clip(g + ms * .3, 0, 1)[..., None]) + np.array([226, 230, 222]) * np.clip(g + ms * .3, 0, 1)[..., None]; save(rgb(a), 'chalk_c.jpg', 86)
def perf():      # 구멍 뚫린 흡음판 32mm 간격, 8x8 = .256m
    n = 512; c = n // 8; y, x = np.mgrid[0:n, 0:n]; r = np.hypot(x % c - c / 2 + .5, y % c - c / 2 + .5); h = np.clip((r - 11.5) / 2, 0, 1); gr = gaussian_filter(rng.standard_normal((n, n)), (1.2, 26), mode='wrap'); gr /= gr.std(); a = col((206, 178, 138), 1 + gr * .035); a *= (.10 + .90 * h)[..., None]; save(rgb(a), 'perf_c.jpg', 88); save(nrm(h * 2 + gr * .02, .8), 'perf_n.jpg', 88); save(mask(.42 * h + .05 + gr * .02, .15 + .85 * h).resize((256, 256), Image.LANCZOS), 'perf_m.png')
def plan():
    s = open(S + '/g/AgentScripts/uni/02_Plan.cs', encoding='utf-8').read().split('const string RoomTable = @"')[1].split('";')[0]; return [l.split('|') for l in s.strip().split('\n')]
EN = dict(passage='UNDERGROUND', cvs='CAMPUS STORE', store='STORAGE', burger='HANUL BURGER', shop='VACANT', mech='MACHINE ROOM', elec='ELECTRICAL ROOM', supply='SUPPLY ROOM', print3d='3D PRINTING LAB', lounge='GLOBAL LOUNGE', step='LECTURE THEATER', groom='G-ROOM', success='STUDENT SUCCESS CENTER', study='STUDY ROOM', cafe='CAFE', cabin='AIRLINE SERVICE LAB', lecture='LECTURE ROOM', admin='ADMINISTRATION', mail='MAIL ROOM', facility='FACILITIES', biglect='LARGE LECTURE ROOM', army='RESERVE FORCES', counsel='COUNSELING CENTER', creative='CREATIVE SPACE', club='STUDENT CLUB', rest='LOUNGE', dept='DEPARTMENT OFFICE', ecube='E-CUBE STUDIO', sci='SCIENCE LAB', prof='PROFESSOR', computer='COMPUTER LAB', arch='ARCHITECTURE LAB', nurse='NURSING LAB', canteen='FACULTY CAFETERIA', kitchen='KITCHEN', meeting='MEETING ROOM', office='OFFICE', chaplain='CHAPLAIN', conf='INTERNATIONAL CONFERENCE HALL', waiting='GREEN ROOM', audit='AUDITORIUM', grad='GRADUATE LAB', archive='ARCHIVE', president="PRESIDENT'S OFFICE", vp='VICE PRESIDENT', secretary='SECRETARY', chapel='CHAPEL', theology='THEOLOGY')
def fit(d, t, w, sz, b=True):
    while sz > 8 and d.textlength(t, font=F(sz, b)) > w: sz -= 1
    return F(sz, b)
def plates():    # 방 이름표 8 x 16 칸 (칸 256x128)
    im = Image.new('RGB', (2048, 2048), (236, 238, 240)); d = ImageDraw.Draw(im); i = 0
    for r in plan():
        if not r[6]: continue
        x, y = i % 8 * 256, i // 8 * 128; d.rectangle([x, y, x + 255, y + 127], fill=(238, 240, 242)); d.rectangle([x, y, x + 91, y + 127], fill=(26, 62, 116)); f = fit(d, r[6], 80, 40); d.text((x + 46, y + 62), r[6], font=f, fill='white', anchor='mm'); f = fit(d, r[7], 148, 31); d.text((x + 174, y + 52), r[7], font=f, fill=(28, 34, 44), anchor='mm'); d.line([(x + 108, y + 80), (x + 240, y + 80)], fill=(150, 160, 172), width=2); e = EN.get(r[8], ''); d.text((x + 174, y + 97), e, font=fit(d, e, 146, 15, 500), fill=(104, 114, 128), anchor='mm'); i += 1
    a = np.asarray(im).astype(float) * (1 + noise(2048, (3, 1), (40, 1))[..., None] * .012); save(rgb(a), 'plates_c.jpg', 90); print('plates', i)
def signs():     # 안내 글자 8 x 16 칸 (칸 256x128)
    im = Image.new('RGB', (2048, 2048), (240, 240, 238)); d = ImageDraw.Draw(im); NV, RD, GR, YL, WH, BK = (24, 58, 112), (182, 32, 30), (20, 120, 74), (240, 188, 30), (244, 244, 242), (26, 28, 32)
    def cell(c, r, cs, rs, bg): b = (c * 256, r * 128, (c + cs) * 256 - 1, (r + rs) * 128 - 1); d.rectangle(b, fill=bg); return b
    for i in range(13): b = cell(i % 8, i // 8 * 2, 1, 2, NV); t = 'B1' if i == 0 else str(i); d.text((b[0] + 128, b[1] + 112), t, font=F(168 if len(t) < 2 else 138), fill=WH, anchor='mm'); d.text((b[0] + 128, b[1] + 222), '층' if i else '지하', font=F(34, 500), fill=(170, 190, 220), anchor='mm')
    b = cell(5, 2, 1, 2, WH); x, y = b[0], b[1]; d.ellipse([x + 46, y + 34, x + 82, y + 70], fill=(30, 80, 160)); d.rounded_rectangle([x + 38, y + 78, x + 90, y + 160], 14, fill=(30, 80, 160)); d.rectangle([x + 46, y + 150, x + 61, y + 220], fill=(30, 80, 160)); d.rectangle([x + 67, y + 150, x + 82, y + 220], fill=(30, 80, 160)); d.ellipse([x + 174, y + 34, x + 210, y + 70], fill=(200, 50, 70)); d.polygon([(x + 192, y + 72), (x + 154, y + 172), (x + 230, y + 172)], fill=(200, 50, 70)); d.rectangle([x + 176, y + 168, x + 189, y + 220], fill=(200, 50, 70)); d.rectangle([x + 195, y + 168, x + 208, y + 220], fill=(200, 50, 70)); d.line([(x + 128, y + 30), (x + 128, y + 226)], fill=(150, 150, 150), width=3)
    b = cell(6, 2, 1, 2, NV); x, y = b[0], b[1]; d.rectangle([x + 60, y + 60, x + 196, y + 220], outline=WH, width=8); d.line([(x + 128, y + 60), (x + 128, y + 220)], fill=WH, width=6); d.polygon([(x + 96, y + 20), (x + 74, y + 48), (x + 118, y + 48)], fill=WH); d.polygon([(x + 160, y + 48), (x + 138, y + 20), (x + 182, y + 20)], fill=WH)
    b = cell(7, 2, 1, 2, GR); x, y = b[0], b[1]; d.line([(x + 34, y + 210), (x + 84, y + 210), (x + 84, y + 166), (x + 130, y + 166), (x + 130, y + 122), (x + 176, y + 122), (x + 176, y + 78), (x + 224, y + 78)], fill=WH, width=13); d.ellipse([x + 92, y + 40, x + 120, y + 68], fill=WH); d.line([(x + 106, y + 72), (x + 106, y + 118)], fill=WH, width=14)
    def arrow(x, y, s, f): d.polygon([(x, y), (x + s * 34, y - 30), (x + s * 34, y - 12), (x + s * 80, y - 12), (x + s * 80, y + 12), (x + s * 34, y + 12), (x + s * 34, y + 30)], fill=f)
    def wide(c, r, t, bg, fg, arr=0, sub=None, cs=4, rs=1, sz=58):
        b = cell(c, r, cs, rs, bg); cx = (b[0] + b[2]) / 2; cy = (b[1] + b[3]) / 2; w = cs * 256 - 60 - (210 if arr else 0); ox = 55 * (1 if arr < 0 else -1 if arr > 0 else 0); d.text((cx + ox, cy - (26 if sub else 4)), t, font=fit(d, t, w, sz), fill=fg, anchor='mm')
        if sub: d.text((cx + ox, cy + (52 if rs > 1 else 34)), sub, font=fit(d, sub, w, sz * 5 // 9, 500), fill=fg, anchor='mm')
        if arr < 0: arrow(b[0] + 40, cy, 1, fg)
        if arr > 0: arrow(b[2] - 40, cy, -1, fg)
    wide(0, 4, '서쪽 계단', NV, WH, -1); wide(4, 4, '동쪽 계단', NV, WH, 1); wide(0, 5, '중앙 홀 · 엘리베이터', NV, WH, -1); wide(4, 5, '중앙 홀 · 엘리베이터', NV, WH, 1); wide(0, 6, '국제회의실', NV, WH, -1); wide(4, 6, '대강당', NV, WH, 1); wide(0, 7, '항공서비스 실습실 103', NV, WH, -1); wide(4, 7, '행정 사무실 · 시설관리본부', NV, WH, 1)
    wide(0, 8, '계단 폐쇄', RD, WH, 0, '이전 물품 적치 중 · 반대쪽 계단을 이용하세요', rs=2, sz=92); wide(4, 8, '엘리베이터 운행 중지', RD, WH, 0, '야간 전원 차단 · 시설관리본부', rs=2, sz=78); wide(0, 10, '관계자 외 출입금지', YL, BK, 0, 'AUTHORIZED PERSONNEL ONLY', rs=2, sz=84); wide(4, 10, '위험 · 고전압', YL, BK, 0, '전기실 · 퓨즈 교체 시 반드시 주 전원을 내릴 것', rs=2, sz=92)
    wide(0, 12, '이 사 완 료', GR, WH, 0, '신관 이전 · 2026. 11. 30', rs=2, sz=88); wide(4, 12, '문 여닫음 주의', WH, RD, 0, '방화문은 항상 닫아 두세요', rs=2, sz=80); wide(0, 14, '임대 문의', WH, BK, 0, '041-000-1170 시설관리본부', rs=2, sz=100); wide(4, 14, '정숙 · 예배 중', (70, 34, 26), (240, 222, 190), 0, 'QUIET PLEASE', rs=2, sz=84)
    a = np.asarray(im).astype(float) * (1 + noise(2048, (3, 1), (50, 1.4))[..., None] * .014); save(rgb(a), 'signs_c.jpg', 88)
def maps():      # 층마다 거는 피난 안내도 2 x 7 칸 (칸 1024x512)
    im = Image.new('RGB', (2048, 3584), 'white'); d = ImageDraw.Draw(im); rows = plan(); X0, X1 = -67.5, 67.5
    for f in range(13):
        ox, oy = f % 2 * 1024, f // 2 * 512; d.rectangle([ox, oy, ox + 1023, oy + 511], fill=(246, 246, 242)); d.rectangle([ox, oy, ox + 1023, oy + 61], fill=(24, 58, 112)); d.text((ox + 24, oy + 30), ('지하 1층' if f == 0 else f'{f}층') + '  피난 안내도', font=F(34), fill='white', anchor='lm'); d.text((ox + 1000, oy + 31), '한울대학교 본관', font=F(22, 500), fill=(190, 208, 232), anchor='rm')
        w = 135. if f <= 6 else 34.; cx = 0. if f <= 6 else 0.; s = 980 / w if f <= 6 else 11.4; s = min(s, 11.4); cy = oy + (330 if f <= 6 else 462); z0_ = 9.5 if f <= 6 else 0
        def X(x): return ox + 512 + (x - cx) * s
        def Z(z): return cy - (z - z0_) * s
        hall = [(-67.5, 67.5, 8.5, 11.5), (-67.5, -59.5, 11.5, 14.5), (59.5, 67.5, 11.5, 14.5), (-4.7, 4.7, 11.5, 28), (-13.5, 9.2, 18, 21), (4.7, 9.2, 18, 24.3)] if 1 <= f <= 5 else [(-13.5, 13.5, 8.5, 21), (-4.7, 4.7, 18, 28), (4.7, 9.2, 18, 24.3), (-67.5, -13.5, 12.1, 15.9), (13.5, 67.5, 12.1, 15.9), (-50, -46.5, 11.5, 22.5), (46.5, 50, 11.5, 22.5)] if f == 6 else [(-13.5, 13.5, 8.5, 11.5), (-4.7, 4.7, 11.5, 28), (-13.5, 9.2, 18, 21), (4.7, 9.2, 18, 24.3)] if f < 12 else [(-13.5, 12.1, 16, 20.4)]
        if f == 0: hall = [(-38.5, 13.5, 8.5, 11.5), (-4.7, 4.7, 11.5, 28), (-13.5, 9.2, 18, 21), (4.7, 9.2, 18, 24.3)]
        for a, b_, c, e in hall: d.rectangle([X(a), Z(e), X(b_), Z(c)], fill=(214, 236, 220))
        for r in rows:
            if int(r[1]) != f: continue
            a, b_, c, e = map(float, r[2:6]); d.rectangle([X(a), Z(e), X(b_), Z(c)], fill=(255, 255, 255), outline=(70, 78, 90), width=2); t = r[6] or r[7]; big = (b_ - a) * s; f1 = fit(d, t, big - 6, 17); d.text(((X(a) + X(b_)) / 2, (Z(c) + Z(e)) / 2 - (8 if r[6] and big > 58 else 0)), t, font=f1, fill=(30, 36, 46), anchor='mm')
            if r[6] and big > 58: d.text(((X(a) + X(b_)) / 2, (Z(c) + Z(e)) / 2 + 10), r[7], font=fit(d, r[7], big - 6, 13, 500), fill=(84, 92, 106), anchor='mm')
        st = ([(-67.5, -59.5, 14.5, 22.5), (59.5, 67.5, 14.5, 22.5)] if 1 <= f <= 6 else []) + ([(-9.2, -4.7, 21, 28)] if f < 12 else []) + ([(-13.5, -9.2, 21, 28)] if f > 0 else [])
        for a, b_, c, e in st:
            d.rectangle([X(a), Z(e), X(b_), Z(c)], fill=(60, 160, 100), outline=(20, 90, 50), width=2); n = 6
            for i in range(1, n): yy = Z(e) + (Z(c) - Z(e)) * i / n; d.line([(X(a), yy), (X(b_), yy)], fill=(224, 244, 230), width=1)
        ex = 9.2, (13.5 if f < 12 else 12.1), 18.5, 24; d.rectangle([X(ex[0]), Z(ex[3]), X(ex[1]), Z(ex[2])], fill=(150, 158, 170), outline=(70, 78, 90), width=2); d.line([(X(ex[0]), Z(ex[3])), (X(ex[1]), Z(ex[2]))], fill=(70, 78, 90), width=1); d.line([(X(ex[0]), Z(ex[2])), (X(ex[1]), Z(ex[3]))], fill=(70, 78, 90), width=1)
        d.rectangle([ox + 24, oy + 76, ox + 50, oy + 94], fill=(60, 160, 100)); d.text((ox + 58, oy + 85), '계단(피난로)', font=F(16, 500), fill=(40, 46, 56), anchor='lm'); d.rectangle([ox + 190, oy + 76, ox + 216, oy + 94], fill=(150, 158, 170)); d.text((ox + 224, oy + 85), '엘리베이터 - 화재 시 이용 금지', font=F(16, 500), fill=(40, 46, 56), anchor='lm'); d.rectangle([ox, oy, ox + 1023, oy + 511], outline=(120, 126, 136), width=3)
    save(im, 'maps_c.jpg', 88)
def all_():
    base(); ctile(); vinyl(); tiles('wtile', 6, 4, (232, 234, 231), (176, 172, 162), 1.7, .90, .010); tiles('ftile', 10, 10, (150, 154, 152), (92, 90, 84), 2.0, .55, .045); frost(); stains(); books(); chalk(); perf(); plates(); signs(); maps()
if __name__ == '__main__':
    for f in (sys.argv[1:] or ['all_']): globals()[f]()
    print(sum(os.path.getsize(O + f) for f in os.listdir(O) if not f.endswith('.meta')) / 1e6, 'MB', len([f for f in os.listdir(O) if not f.endswith('.meta')]))
