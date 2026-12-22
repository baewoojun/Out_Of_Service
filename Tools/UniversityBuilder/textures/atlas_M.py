# 로비·복도에서 더 쓰는 안내 그림
import os, shutil
from PIL import Image, ImageDraw
import tex
F = tex.F
def save(im, n):
    p = tex.O + n; im.save(p, quality=88, subsampling=0, optimize=True); q = p.replace('/g/Assets', '/r/Assets'); shutil.copy(p, q); print(n, im.size, os.path.getsize(p))
def nogoE():
    W, H = 900, 640; im = Image.new('RGB', (W, H), (249, 248, 243)); d = ImageDraw.Draw(im); d.rectangle([0, 0, W, 150], fill=(196, 33, 31))
    def T(y, s, sz, w, c): d.text((W / 2, y), s, font=F(sz, w), fill=c, anchor='mm')
    T(76, '통행 금지', 104, 800, (255, 255, 255)); T(262, '동쪽 계단 폐쇄', 98, 760, (30, 31, 33)); T(392, '이전 물품 적치 중', 60, 420, (60, 60, 64)); T(480, '서쪽 계단을 이용하세요', 62, 720, (196, 33, 31)); T(580, '시설관리본부', 38, 420, (110, 110, 112)); save(im.resize((720, 512), Image.LANCZOS), 'nogoE_c.jpg')
def gate():
    W, H = 1200, 800; im = Image.new('RGB', (W, H), (247, 246, 240)); d = ImageDraw.Draw(im); d.rectangle([0, 0, W, 176], fill=(20, 44, 92)); d.rectangle([0, 176, W, 188], fill=(206, 164, 74))
    def T(y, s, sz, w, c, x=W / 2, a='mm'): d.text((x, y), s, font=F(sz, w), fill=c, anchor=a)
    T(90, '정문 방화셔터', 104, 800, (255, 255, 255)); T(300, '정전 시 자동으로 닫힙니다', 74, 700, (34, 36, 40)); T(418, '전원이 복구되면 열립니다', 74, 800, (190, 34, 30)); d.line([(130, 500), (W - 130, 500)], fill=(200, 198, 190), width=4)
    T(570, '퓨즈 · 차단기   B1층 전기실 (B107)', 52, 520, (52, 54, 60)); T(648, '문의   1층 시설관리본부 (117)', 52, 520, (52, 54, 60)); T(738, '한울대학교 시설관리본부', 38, 420, (120, 120, 122)); save(im.resize((768, 512), Image.LANCZOS), 'gate_c.jpg')
nogoE(); gate()
a = Image.open(tex.O + 'nogoE_c.jpg').resize((720, 512)); b = Image.open(tex.O + 'gate_c.jpg'); o = Image.new('RGB', (1500, 520), (60, 60, 60)); o.paste(a, (4, 4)); o.paste(b, (728, 4)); o.save(tex.S + '/shots/_m.png')
