"""Vẽ ảnh tạm (_PH) cho Trận cờ: mèo 512x512 và hiệu ứng 256x256, tối đa 4 khung mỗi bộ, PNG rời.
Mèo lấy từ 4 khung đi bộ của user (ReferenceImages/character-cat-walk-0N.png), quay mặt sang phải.
Pivot khi import: mèo (0.5, 0.08) = dưới chân, hiệu ứng (0.5, 0.5).

Chạy:  python tools/gen_battle_art.py <thư mục ra>    (cần Pillow)
"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter

INK, WHITE = (20, 20, 24, 255), (255, 255, 255, 255)
GOLD, ORANGE, RED = (255, 212, 70, 255), (255, 138, 50, 255), (232, 66, 62, 255)
BLUE, GREEN, PURPLE, GREY = (104, 176, 255, 255), (92, 208, 120, 255), (160, 98, 214, 255), (206, 210, 218, 255)
S = 4  # vẽ to gấp 4 rồi thu nhỏ cho nét mịn


class Pen:
    def __init__(self, size):
        self.im = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0)); self.d = ImageDraw.Draw(self.im); self.size = size
    def line(self, pts, col=INK, w=6):
        p = [(x * S, y * S) for x, y in pts]; r = w * S / 2
        self.d.line(p, col, int(w * S), joint='curve')
        for x, y in (p[0], p[-1]): self.d.ellipse((x - r, y - r, x + r, y + r), col)
    def poly(self, pts, fill, w=6):
        self.d.polygon([(x * S, y * S) for x, y in pts], fill)
        if w: self.line(list(pts) + [pts[0], pts[1]], INK, w)
    def circ(self, x, y, r, fill=None, w=6, ink=INK):
        self.d.ellipse([v * S for v in (x - r, y - r, x + r, y + r)], fill, ink if w else None, int(w * S))
    def star(self, x, y, r, fill, n=5, inner=.45, rot=-90, w=6):
        self.poly([(x + math.cos(math.radians(rot + i * 180 / n)) * r * (inner if i % 2 else 1),
                    y + math.sin(math.radians(rot + i * 180 / n)) * r * (inner if i % 2 else 1)) for i in range(2 * n)], fill, w)
    def arc(self, x, y, r, a0, a1, col, w):
        pts = [(x + r * math.cos(math.radians(a0 + (a1 - a0) * i / 24)), y + r * math.sin(math.radians(a0 + (a1 - a0) * i / 24))) for i in range(25)]
        self.line(pts, INK, w + 9); self.line(pts, col, w)
    def slash(self, x0, y0, x1, y1, w, col):  # vệt chém: hình thoi dài
        dx, dy = x1 - x0, y1 - y0; n = math.hypot(dx, dy); nx, ny = -dy / n * w, dx / n * w; mx, my = (x0 + x1) / 2, (y0 + y1) / 2
        self.poly([(x0, y0), (mx + nx, my + ny), (x1, y1), (mx - nx, my - ny)], col, 5)
    def cross(self, x, y, r, col):
        a = r * .36
        self.poly([(x-a,y-r),(x+a,y-r),(x+a,y-a),(x+r,y-a),(x+r,y+a),(x+a,y+a),(x+a,y+r),(x-a,y+r),(x-a,y+a),(x-r,y+a),(x-r,y-a),(x-a,y-a)], col, 5)
    def out(self): return self.im.resize((self.size, self.size), Image.LANCZOS)


# ---------- hiệu ứng: hàm (Pen, khung 0..3) ----------
def up_arrow(p, x, y, r, col): p.poly([(x, y-r), (x+r, y), (x+r*.4, y), (x+r*.4, y+r), (x-r*.4, y+r), (x-r*.4, y), (x-r, y)], col, 5)
def shield(p, x, y, r, col): p.poly([(x-r, y-r*.8), (x, y-r*1.1), (x+r, y-r*.8), (x+r*.85, y+r*.35), (x, y+r*1.15), (x-r*.85, y+r*.35)], col, 7)
def ring(p, r, n, f):
    for i in range(n):
        a = math.radians(i * 360 / n - 90); f(128 + r * math.cos(a), 128 + r * math.sin(a), i)

def dust(p, t):
    for x, y, r in ((90, 190, 22), (128, 198, 28), (168, 190, 20)): p.circ(x + (x-128) * t * .35, y - t * 9, r * (1, 1.15, .85, .45)[t], WHITE, 5)
def hit(p, t):
    if t < 3: p.star(128, 128, (45, 95, 105)[t], (WHITE, GOLD, GOLD)[t], 8, .5, -90 + t * 12)
    if t == 2: p.star(128, 128, 48, WHITE, 8, .5, 0, 0)
    if t == 3: ring(p, 95, 8, lambda x, y, i: p.circ(x, y, 9, GOLD, 5))
def crit(p, t):
    if t < 3: p.star(128, 128, (60, 118, 112)[t], (GOLD, RED, ORANGE)[t], 10, .55, -90 + t * 9); p.star(128, 128, (25, 62, 50)[t], WHITE, 6, .5, 0, 0)
    else: ring(p, 98, 10, lambda x, y, i: p.star(x, y, 17, ORANGE, 4, .4, -90, 4))
def smoke(p, t):
    for x, y, r in ((85, 150, 38), (170, 150, 38), (128, 110, 46), (128, 165, 42)): p.circ(x + (x-128) * t * .25, y - t * 16, r * (.6, 1, .85, .4)[t], GREY, 6)
def buff_atk(p, t):
    for x, o in ((70, 0), (128, 1), (186, 2)):
        y = 200 - ((t + o) % 4) * 38; up_arrow(p, x, y, 26, ORANGE)
def fx_shield(p, t):
    shield(p, 128, 128, (45, 82, 88, 84)[t], BLUE[:3] + (120,))
    if t in (1, 2): p.line([(95, 95 + t * 8), (120, 70 + t * 8)], WHITE, 10)
    if t == 3: p.star(178, 72, 24, WHITE, 4, .35)
def dash(p, t):
    L = (60, 130, 110, 50)[t]; x = (40, 40, 100, 170)[t]
    for y, k in ((90, .8), (128, 1), (166, .7)): p.line([(x, y), (x + L * k, y)], INK, 17); p.line([(x, y), (x + L * k, y)], WHITE, 8)
def command(p, t):
    p.circ(128, 128, 70, WHITE, 8); a = math.radians(-90 - t * 90)
    p.line([(128, 128), (128 + 46 * math.cos(a), 128 + 46 * math.sin(a))], INK, 9); p.line([(128, 128), (128, 100)], RED, 9)
    ring(p, 100, 4, lambda x, y, i: p.star(x, y, 20 if i == t else 11, GOLD, 4, .4, -90, 4))
def pierce(p, t):
    x = (60, 150, 230, 235)[t]; w = (12, 22, 16, 5)[t]
    p.slash(18 if t < 3 else 120, 128, x, 128, w, WHITE if t < 3 else GREY)
    if t in (1, 2): p.star(x - 8, 128, 34, GOLD, 6, .45)
def sword_storm(p, t):
    p.arc(128, 128, 78, t * 80, t * 80 + 130, BLUE, 16); p.arc(128, 128, 78, t * 80 + 180, t * 80 + 310, WHITE, 16)
    if t in (1, 2): p.slash(70, 186, 186, 70, 13, WHITE)
def stun(p, t):
    for i in range(3):
        a = math.radians(t * 30 + i * 120); p.star(128 + 80 * math.cos(a), 128 + 30 * math.sin(a), 27, GOLD, 5, .48)
def sweep(p, t):
    x = (70, 140, 215, 236)[t]; p.slash(12 if t < 2 else 90 + t * 20, 150, x, 106, (14, 26, 22, 7)[t], (WHITE, ORANGE, ORANGE, GREY)[t])
def heal(p, t):
    for x, o, r in ((75, 0, 24), (132, 2, 32), (186, 1, 22)): p.cross(x, 200 - ((t + o) % 4) * 40, r, GREEN)
def curse(p, t):
    p.arc(128, 128, (90, 75, 60, 78)[t], t * 90, t * 90 + 270, PURPLE, 15); p.circ(128, 122, 32, WHITE, 6)
    for x in (117, 139): p.circ(x, 120, 7, INK, 1)
    p.line([(118, 141), (138, 141)], INK, 6)
def stomp(p, t):
    y, k = (70, 128, 134, 134)[t], (.8, 1.1, 1, .8)[t]
    if t > 0: p.star(128, 140, 80 + t * 12, (0, GOLD, GOLD, GREY)[t], 9, .72)
    p.circ(128, y + 16, 34 * k, ORANGE, 7)
    for dx, dy in ((-40, -14), (-15, -36), (15, -36), (40, -14)): p.circ(128 + dx * k, y + dy * k, 13 * k, ORANGE, 6)
def crit_up(p, t):
    r = (100, 80, 62, 66)[t]; p.arc(128, 128, r, 0, 360, RED, 9)
    for a in (0, 90, 180, 270):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); p.line([(128 + c * (r - 24), 128 + s * (r - 24)), (128 + c * (r + 20), 128 + s * (r + 20))], INK, 9)
    if t > 1: p.star(128, 128, 24, RED, 4, .4)
def claw(p, t):
    k = (.35, .75, 1, 1)[t]
    for o in (-48, 0, 48): p.slash(178 + o * .8, 36 + abs(o) * .3, 178 + o * .8 - 110 * k, 36 + abs(o) * .3 + 175 * k, (10, 13, 13, 5)[t], (WHITE, RED, RED, GREY)[t])
def holy(p, t):
    w = (18, 52, 66, 30)[t]; p.poly([(128 - w * .7, 8), (128 + w * .7, 8), (128 + w, 226), (128 - w, 226)], (255, 240, 160, 130), 6)
    for x, y in ((70, 120), (186, 90), (90, 60), (176, 170)): p.star(x, y - t * 9, (8, 18, 22, 12)[t], GOLD, 4, .35, -90, 4)
def promote(p, t):
    ring(p, (40, 75, 98, 104)[t], 8, lambda x, y, i: p.star(x, y, (12, 22, 20, 10)[t], GOLD, 4, .38, -90, 4))
    k = (.4, .9, 1.1, 1)[t]; f = lambda x, y: (128 + x * k, 128 + y * k)
    p.poly([f(-50, 34), f(-58, -28), f(-26, 2), f(0, -46), f(26, 2), f(58, -28), f(50, 34)], GOLD, 8)
def queen_blast(p, t):
    r = (50, 105, 118, 118)[t]
    for a in range(0, 180, 45):
        c, s = math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r; p.slash(128 - c, 128 - s, 128 + c, 128 + s, (12, 16, 11, 4)[t], (WHITE, GOLD, ORANGE, GREY)[t])
    if t < 3: p.circ(128, 128, (20, 34, 26)[t], WHITE, 6)

FX = dict(Dust=dust, Hit=hit, Crit=crit, Smoke=smoke, BuffAttack=buff_atk, Shield=fx_shield, Dash=dash, Command=command, Pierce=pierce,
          SwordStorm=sword_storm, Stun=stun, Sweep=sweep, Heal=heal, Curse=curse, Stomp=stomp, CritUp=crit_up, Claw=claw, HolyLight=holy,
          Promote=promote, QueenBlast=queen_blast)

# ---------- mèo ----------
BOX = (120, 420, 2425, 2443)           # vùng cắt trên ảnh gốc 2800x2800
EYES = ((957, 1170), (2027, 1086))     # tâm hai mắt trên ảnh gốc
FOOT, K, C = (1430, 2352), .18, 512    # điểm giữa hai chân, tỉ lệ thu nhỏ, cạnh khung

def load(i):
    """Ảnh gốc chỉ có nét, thân trong suốt: tô trắng phần trong nét."""
    m = Image.open(f'ReferenceImages/character-cat-walk-0{i}.png').convert('RGBA').crop(BOX); a = m.getchannel('A')
    f = a.resize((m.width // 4, m.height // 4), Image.BOX).point(lambda v: 255 if v > 90 else 0).filter(ImageFilter.MaxFilter(3))
    ImageDraw.floodfill(f, (1, 1), 128)  # tô ở ảnh nhỏ cho nhanh
    body = f.point(lambda v: 0 if v == 128 else 255).filter(ImageFilter.MinFilter(5)).resize(m.size, Image.BILINEAR)
    o = Image.new('RGBA', m.size, (0, 0, 0, 0)); o.paste(WHITE, (0, 0), body); o.paste(INK, (0, 0), a); return o

def eyes(cat, kind):
    m = cat.copy(); d = ImageDraw.Draw(m)
    for n, (x, y) in enumerate(EYES):
        x -= BOX[0]; y -= BOX[1]; d.ellipse((x - 85, y - 85, x + 85, y + 85), WHITE); r, w = 52, 42; s = 1 if n == 0 else -1
        for ln in {'x': [((-r, -r), (r, r)), ((-r, r), (r, -r))], 'happy': [((-r, r * .5), (0, -r * .5), (r, r * .5))], 'squint': [((-r * s, -r), (r * s, 0), (-r * s, r))]}[kind]:
            p = [(x + a, y + b) for a, b in ln]; d.line(p, INK, w, joint='curve')
            for a, b in (p[0], p[-1]): d.ellipse((a - w/2, b - w/2, a + w/2, b + w/2), INK)
    return m

def pose(cat, sx=1, sy=1, rot=0, dx=0, dy=0, alpha=1):
    """Co giãn, xoay (độ, dương = ngả ra sau) quanh chân rồi đặt vào khung 512."""
    big = 2; w, h = int(cat.width * K * sx * big), int(cat.height * K * sy * big); m = cat.resize((w, h), Image.LANCZOS)
    fx, fy = (FOOT[0] - BOX[0]) * K * sx * big, (FOOT[1] - BOX[1]) * K * sy * big
    t = Image.new('RGBA', (C * big * 2,) * 2, (0, 0, 0, 0)); c = C * big; t.paste(m, (int(c - fx), int(c - fy)))
    t = t.rotate(rot, Image.BICUBIC, center=(c, c)); ox, oy = c - int((256 + dx) * big), c - int((470 + dy) * big)
    t = t.crop((ox, oy, ox + C * big, oy + C * big)).resize((C, C), Image.LANCZOS)
    if alpha < 1: t.putalpha(t.getchannel('A').point(lambda v: int(v * alpha)))
    return t

def over(base, draw, behind=False):
    p = Pen(C); draw(p); l = p.out(); return Image.alpha_composite(l, base) if behind else Image.alpha_composite(base, l)

def cat_sets():
    w = [load(i) for i in (1, 2, 3, 4)]; c = w[0]; x, happy, sq = eyes(c, 'x'), eyes(c, 'happy'), eyes(c, 'squint')
    spark = lambda pts, r: lambda p: [p.star(a, b, r, GOLD, 4, .38, -90, 5) for a, b in pts]
    def crown(p): p.poly([(222, 132), (212, 78), (240, 102), (264, 62), (288, 102), (316, 78), (306, 132)], GOLD, 8)
    def glow(r, n): return lambda p: p.star(256, 300, r, (255, 236, 150, 255), n, .78, -90, 0)
    return dict(
        Idle=[pose(c), pose(c, 1.02, .97)],
        Walk=[pose(m) for m in w],
        Attack=[pose(c, 1, .97, 9, -18), over(pose(sq, 1.06, .97, -14, 28), lambda p: p.arc(345, 300, 140, -50, 30, WHITE, 14)),
                over(pose(sq, 1.03, .98, -9, 32), lambda p: p.arc(350, 310, 138, 5, 50, WHITE, 8)), pose(c, 1, 1, -2, 8)],
        Hurt=[pose(sq, .96, 1, 13, -8), pose(sq, 1.06, .9, 7, -6), pose(sq, 1, .98, 2)],
        Cast=[pose(happy, 1.07, .88), over(pose(happy, .96, 1.06, 0, 0, -22), spark([(80, 170), (440, 190)], 22)),
              over(pose(happy, .97, 1.05, 0, 0, -30), spark([(60, 120), (455, 130), (420, 360), (100, 60)], 30)), over(pose(happy, 1.04, .94), spark([(70, 100), (450, 90)], 16))],
        Down=[pose(x, 1, 1, -18, -20), pose(x, 1, 1, -52, -75, -70), pose(x, 1, .96, -88, -150, -124), pose(x, 1, .96, -88, -150, -124, .45)],
        Promote=[over(pose(happy, 1.07, .88), glow(150, 12), True), over(pose(happy, .95, 1.03, 0, 0, -8), glow(215, 14), True),
                 over(over(pose(happy, 1, 1), glow(245, 16), True), crown), over(pose(c), crown)])

def build():
    out = {f'Cat_{k}': v for k, v in cat_sets().items()}
    for k, f in FX.items():
        out[f'Fx_{k}'] = []
        for t in range(4): p = Pen(256); f(p, t); out[f'Fx_{k}'].append(p.out())
    return out

if __name__ == '__main__':
    dst = sys.argv[1]; os.makedirs(dst, exist_ok=True); n = 0
    for name, frames in build().items():
        assert len(frames) <= 4, name
        for i, im in enumerate(frames, 1):
            assert im.getbbox(), f'{name} khung {i} trống'
            im.save(f'{dst}/{name}_{i:02}_PH_{im.width}x{im.height}.png', optimize=True); n += 1
    print(n, 'PNG ->', dst)
