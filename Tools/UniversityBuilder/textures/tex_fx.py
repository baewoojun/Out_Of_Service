# 바닥 닳은 무늬와 창 유리 얼룩 (되풀이해도 이어지는 그림)
import sys, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
out = sys.argv[1]; N = 512; g = np.random.default_rng(31)
def fft(beta, lo, hi, ax=1.0, ay=1.0, seed=0):
    r = np.random.default_rng(seed); fy = np.fft.fftfreq(N)[:, None] * N * ay; fx = np.fft.fftfreq(N)[None, :] * N * ax; f = np.hypot(fx, fy); a = np.where((f >= lo) & (f <= hi), 1 / np.maximum(f, 1) ** beta, 0)
    z = np.fft.ifft2(a * np.exp(2j * np.pi * r.random((N, N)))).real; return (z - z.mean()) / z.std()
def norm(x): return (x - x.min()) / (x.max() - x.min())
def sm(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def strokes(n, lmin, lmax, wid, seed, ang=None, spread=np.pi):
    r = np.random.default_rng(seed); im = Image.new('L', (N * 3, N * 3), 0); d = ImageDraw.Draw(im)
    for _ in range(n):
        x, y = r.random(2) * N; a = (r.random() * spread if ang is None else ang + (r.random() - .5) * spread); L = r.uniform(lmin, lmax); c = r.uniform(-.5, .5) / max(L, 1); pts = []; t = np.linspace(0, L, 14); th = a + t * c
        px = x + np.cumsum(np.cos(th)) * L / 14; py = y + np.cumsum(np.sin(th)) * L / 14; v = int(r.uniform(60, 255)); w = int(r.integers(1, wid + 1))
        for ox in (0, N, 2 * N):
            for oy in (0, N, 2 * N): d.line([(p + ox, q + oy) for p, q in zip(px, py)], fill=v, width=w)
    return np.asarray(im, np.float32)[N:2 * N, N:2 * N] / 255
# 바닥: rg = 아주 완만한 기울기(닦은 바닥의 일렁임), b = 광택 (발자국 길은 무뎌지고 얼룩과 긁힘이 있다)
h = fft(2.2, 2, 13, seed=1); gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0); s = np.percentile(np.abs(np.stack([gx, gy])), 99); gx = np.clip(gx / s, -1, 1); gy = np.clip(gy / s, -1, 1)
blot = sm(fft(1.5, 2, 40, seed=3), .2, 1.5); haze = norm(fft(1.8, 1, 10, seed=4)); scr = nd.gaussian_filter(strokes(150, 20, 120, 1, 5), .6, mode='wrap'); mop = nd.gaussian_filter(strokes(60, 160, 380, 16, 6, ang=.5, spread=1.0), 5, mode='wrap'); drops = np.zeros((N, N), np.float32)
yy, xx = np.mgrid[0:N, 0:N]
for _ in range(46):
    cx, cy, r = g.random() * N, g.random() * N, g.uniform(3, 13); dx = (xx - cx + N / 2) % N - N / 2; dy = (yy - cy + N / 2) % N - N / 2; q = np.hypot(dx, dy) / r; drops = np.maximum(drops, np.exp(-((q - 1) / .16) ** 2) * g.uniform(.3, 1) + (q < 1) * .25)
b = .82 - .30 * blot - .20 * haze + .10 * norm(mop) - .35 * scr - .30 * drops + .05 * fft(0, 30, 200, seed=7) * .5
b = np.clip(b, .05, 1)
Image.fromarray((np.stack([gx * .5 + .5, gy * .5 + .5, b], -1) * 255).round().astype(np.uint8)).save(out + '/fx_wear.png')
# 유리: 알파 = 매끈한 정도. 마른 빗물 자국(세로), 걸레질 자국(활 모양), 손때
N = 1024
rain = nd.gaussian_filter(strokes(150, 120, 700, 2, 11, ang=np.pi / 2, spread=.06), 1.0, mode='wrap'); wipe = nd.gaussian_filter(strokes(40, 300, 900, 60, 12, ang=.35, spread=.7), 16, mode='wrap'); fine = nd.gaussian_filter(strokes(220, 200, 700, 1, 15, ang=.35, spread=.7), .8, mode='wrap'); film = norm(fft(1.6, 1, 20, seed=13)); grain = fft(.4, 30, 300, seed=14)
z = .785 - .025 * rain - .07 * norm(wipe) - .02 * fine - .09 * sm(film, .4, .95) + .005 * grain; z = np.clip(z, .56, .81)
Image.fromarray((np.stack([np.zeros_like(z), np.ones_like(z), np.full_like(z, .5), z], -1) * 255).round().astype(np.uint8)).save(out + '/fx_glass_m.png')
# 거울: 빨강 = 금속(먼지 낀 곳은 덜 비치고 뿌옇다), 알파 = 매끈한 정도
dust = np.clip(.55 * sm(film, .35, .95) + .30 * norm(wipe) + .10 * rain, 0, 1); mm = 1 - .34 * dust; ma = np.clip(.875 - .24 * dust - .03 * fine + .004 * grain, .56, .88)
Image.fromarray((np.stack([mm, np.ones_like(z), np.full_like(z, .5), ma], -1) * 255).round().astype(np.uint8)).resize((512, 512), Image.LANCZOS).save(out + '/fx_mirror_m.png')
print('광택 평균', b.mean().round(3), '유리', z.mean().round(3))
