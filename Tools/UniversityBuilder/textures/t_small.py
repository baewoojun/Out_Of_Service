import sys
sys.argv = [sys.argv[0], sys.argv[1]]
from texlib import *
import os
rng = np.random.default_rng(11)

# 잔디 큰 얼룩(중간값 0.5 인 곱셈 무늬)
n = noise(1.35, 301, n=1024); m = np.clip(.5 + .085 * n, .15, .9)
Image.fromarray((np.dstack([np.clip(m * 1.05, 0, 1), m, np.clip(m * .86, 0, 1)]) * 255).astype(np.uint8)).save(O + 'macro_m.png')

# 위에서 본 숲(먼 산): 점마다 둥근 나무 한 그루
from scipy.spatial import cKDTree
N = 1024; P = rng.random((1500, 2)) * N; T = np.vstack([P + np.array([i, j]) * N for i in (-1, 0, 1) for j in (-1, 0, 1)]); ids = np.tile(np.arange(1500), 9)
yy, xx = np.mgrid[0:N, 0:N]; d, i = cKDTree(T).query(np.stack([yy.ravel(), xx.ravel()], 1), k=2); d1 = d[:, 0].reshape(N, N); gap = (d[:, 1] - d[:, 0]).reshape(N, N); who = ids[i[:, 0]].reshape(N, N)
h = np.clip(1 - (d1 / 21) ** 2, 0, 1); tone = rng.normal(0, .16, 1500)[who]; hue = rng.random(1500)[who]; nn = noise(1.0, 77, n=N) * .12
v = (.35 + .65 * h) * np.clip(.35 + gap / 9, 0, 1) * (1 + tone + nn); r = v * (52 + 34 * hue); g = v * (78 + 22 * hue); b = v * (30 + 8 * hue)
Image.fromarray(np.clip(np.dstack([r, g, b]), 0, 255).astype(np.uint8)).save(O + 'canopy_c.png')
H = h * 3.2; gx = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) * 1.1; gy = (np.roll(H, -1, 0) - np.roll(H, 1, 0)) * 1.1; L = np.sqrt(gx ** 2 + gy ** 2 + 1)
Image.fromarray((np.dstack([-gx / L, gy / L, 1 / L]) * 127.5 + 127.5).astype(np.uint8)).save(O + 'canopy_n.png')

# 불 켜진 창 안쪽(커튼, 천장 등, 가구 그림자)
W2 = 512; im = Image.new('RGB', (W2, W2)); px = np.zeros((W2, W2, 3)); y = np.linspace(0, 1, W2)[:, None]; x = np.linspace(0, 1, W2)[None, :]
base = .42 + .5 * np.exp(-((y - .18) / .22) ** 2) + .12 * np.exp(-((x - .5) / .3) ** 2); cur = .78 + .22 * np.sin(x * 150 + np.sin(x * 23) * 2); side = np.clip((np.abs(x - .5) - .27) / .03, 0, 1); val = base * (1 - side * .45 * cur); val = np.where((y > .74) & (np.abs(x - .42) < .16), val * .35, val); val = np.where((y > .60) & (np.abs(x - .42) < .05), val * .4, val); val = np.where(np.abs(y - .12) < .012, 1.0, val)
px = np.dstack([val, val * .93, val * .82]); from scipy.ndimage import gaussian_filter
px = np.dstack([gaussian_filter(px[..., c], 2.2) for c in range(3)]); Image.fromarray((np.clip(px, 0, 1) * 255).astype(np.uint8)).save(O + 'winlit_c.png')

# 현관 위 글자(투명 바탕)
f = next(p for p in ('C:/My project/Assets/OutOfService/UI/Fonts/NotoSansKR-Bold.otf', 'C:/Windows/Fonts/malgunbd.ttf') if os.path.exists(p))
S = 2; im = Image.new('RGBA', (1600 * S, 240 * S), (58, 46, 34, 0)); d = ImageDraw.Draw(im); ft = ImageFont.truetype(f, 168 * S); t = '한울대학교'; sp = 52 * S; w = sum(d.textlength(c, font=ft) for c in t) + sp * (len(t) - 1); x = (im.width - w) / 2
for c in t:
    d.text((x, im.height / 2), c, font=ft, fill=(58, 46, 34, 255), anchor='lm'); x += d.textlength(c, font=ft) + sp
im.resize((1600, 240), Image.LANCZOS).save(O + 'name_c.png'); print('ok', f)
