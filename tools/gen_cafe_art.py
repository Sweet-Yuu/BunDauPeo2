#!/usr/bin/env python3
"""Sinh hình tạm (_PH) cho quán mới + farm (spec Quán 2026-12-24, bảng L của ảnh mô phỏng).

Chạy:  python tools/gen_cafe_art.py            (cần Pillow)
Xuất:  Assets/_Project/Art/new/Cafe/*.png  (96 px = 1 đơn vị thế giới = 1 ô) và Assets/_Project/Art/new/Items/*.png (icon Item).
File đã có thì GIỮ NGUYÊN (user có thể đã thay tranh); muốn vẽ lại thì thêm tên file (không đuôi) sau lệnh.

Lưới thoi 2:1 khớp CafeGrid: ô (x, y) cao z → ((x − y)·48, (x + y)·24 − z·48) px, y hướng xuống.
Quy ước đặt hình (CafeBuilder đọc theo): giữa ảnh theo chiều ngang = giữa dấu chân, đáy ảnh = góc trước của dấu chân. Pivot luôn là giữa ảnh.
"""
import math
import os
import sys

from PIL import Image, ImageDraw

SS = 4
HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "Assets", "_Project", "Art", "new")
CAFE, ITEMS = os.path.join(ART, "Cafe"), os.path.join(ART, "Items")
INK = (92, 62, 44, 255)
ONLY = set(sys.argv[1:])


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c[:3]) + (255,)


class Pic:
    """Canvas px thật; (ox, oy) là chỗ của ô (0, 0, 0)."""

    def __init__(self, w, h, ox=0, oy=0):
        self.w, self.h, self.ox, self.oy = w, h, ox, oy
        self.img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img, "RGBA")

    def p(self, x, y, z=0.0):
        return (self.ox + (x - y) * 48, self.oy + (x + y) * 24 - z * 48)

    def poly(self, pts, fill, ink=INK, width=2):
        s = [(a * SS, b * SS) for a, b in pts]
        if fill:
            self.d.polygon(s, fill=fill)
        if ink:
            self.d.line(s + [s[0], s[1]], fill=ink, width=int(width * SS), joint="curve")

    def line(self, pts, fill=INK, width=2):
        self.d.line([(a * SS, b * SS) for a, b in pts], fill=fill, width=int(width * SS), joint="curve")

    def oval(self, cx, cy, rx, ry, fill, ink=INK, width=2):
        self.d.ellipse([(cx - rx) * SS, (cy - ry) * SS, (cx + rx) * SS, (cy + ry) * SS], fill=fill, outline=ink, width=int(width * SS) if ink else 0)

    def rrect(self, x0, y0, x1, y1, r, fill, ink=INK, width=2):
        self.d.rounded_rectangle([x0 * SS, y0 * SS, x1 * SS, y1 * SS], radius=r * SS, fill=fill, outline=ink, width=int(width * SS) if ink else 0)

    def flat(self, x0, y0, x1, y1, fill, z=0.0, ink=INK, width=2):
        self.poly([self.p(x0, y0, z), self.p(x1, y0, z), self.p(x1, y1, z), self.p(x0, y1, z)], fill, ink, width)

    def box(self, x0, y0, x1, y1, z0, z1, c, top=None, width=2):
        self.poly([self.p(x0, y1, z0), self.p(x1, y1, z0), self.p(x1, y1, z1), self.p(x0, y1, z1)], shade(c, .78), width=width)
        self.poly([self.p(x1, y0, z0), self.p(x1, y1, z0), self.p(x1, y1, z1), self.p(x1, y0, z1)], shade(c, .9), width=width)
        self.flat(x0, y0, x1, y1, shade(top or c, 1.0), z1, width=width)

    def roof(self, x0, y0, x1, y1, z0, z1, c):
        """Mái chóp bốn mặt; chỉ thấy hai mặt trước."""
        a = self.p((x0 + x1) / 2, (y0 + y1) / 2, z1)
        self.poly([self.p(x0, y0, z0), self.p(x1, y0, z0), a], shade(c, 1.12))
        self.poly([self.p(x0, y0, z0), self.p(x0, y1, z0), a], shade(c, 1.05))
        self.poly([self.p(x0, y1, z0), self.p(x1, y1, z0), a], shade(c, .82))
        self.poly([self.p(x1, y0, z0), self.p(x1, y1, z0), a], shade(c, .95))

    def left(self, x0, x1, y, z0, z1, c, ink=INK):
        """Ô chữ nhật trên mặt trái (y cố định)."""
        self.poly([self.p(x0, y, z0), self.p(x1, y, z0), self.p(x1, y, z1), self.p(x0, y, z1)], c, ink)

    def right(self, x, y0, y1, z0, z1, c, ink=INK):
        self.poly([self.p(x, y0, z0), self.p(x, y1, z0), self.p(x, y1, z1), self.p(x, y0, z1)], c, ink)

    def save(self, name, folder=CAFE):
        file = f"{name}_PH_{self.w}x{self.h}"
        path = os.path.join(folder, file + ".png")
        if os.path.exists(path) and file not in ONLY:
            return
        os.makedirs(folder, exist_ok=True)
        self.img.resize((self.w, self.h), Image.LANCZOS).save(path, optimize=True)
        print("wrote", file)


WOOD, WOOD2 = (226, 170, 107), (216, 158, 94)
WALL_R, WALL_L = (243, 228, 200, 255), (227, 207, 169, 255)
SKY = (191, 230, 247, 255)


def footprint(w, h, cells_x, cells_y):
    """Ảnh w×h có góc trước của dấu chân ở giữa đáy."""
    pic = Pic(w, h)
    front = (cells_x + cells_y) * 24
    pic.ox = w / 2 - (cells_x - cells_y) * 24
    pic.oy = h - 2 - front
    return pic


# ---------- nền, sân ----------
def ground():
    g = Pic(96, 48, 48, 0)
    base = (156, 197, 117)
    g.d.rectangle([0, 0, 96 * SS, 48 * SS], fill=base + (255,))
    for cx, cy in ((48, 24), (0, 0), (96, 0), (0, 48), (96, 48)):
        s = [(cx, cy - 24), (cx + 48, cy), (cx, cy + 24), (cx - 48, cy)]
        g.poly(s, None, shade(base, .965), 1)
    for x, y in ((30, 20), (64, 30), (14, 34), (80, 12)):
        g.line([(x - 2, y - 4), (x, y), (x + 2, y - 4)], shade(base, .87), 1.2)
    g.save("GrassGround")
    # Ruột thanh tiến độ: trắng đặc tới mép.
    b = Pic(8, 8); b.d.rectangle([0, 0, 8 * SS, 8 * SS], fill=(255, 255, 255, 255)); b.save("BarFill")
    yard = Pic(1024, 512)
    yard.poly([(512, 2), (1022, 256), (512, 510), (2, 256)], (200, 232, 150, 120), (110, 150, 80, 200), 2)
    yard.save("YardArea")
    lane = Pic(480, 240, 96, 0)
    lane.flat(0, 0, 8, 2, (226, 206, 160, 255), ink=(196, 172, 122, 255))
    for i in range(1, 8):
        lane.line([lane.p(i, 0), lane.p(i, 2)], (210, 188, 140, 255), 1.5)
    lane.save("GuestLane")


# ---------- bộ nền ----------
def skin():
    f = Pic(1536, 768, 768, 0)
    for x in range(16):
        for y in range(16):
            f.flat(x, y, x + 1, y + 1, (WOOD if (x + y) % 2 else WOOD2) + (255,), ink=(201, 143, 82, 130), width=1)
    f.poly([(768, 1), (1535, 384), (768, 767), (1, 384)], None, INK, 3)
    f.save("FloorSkin")
    # Tường cao 3 ô (144 px); 48 px trên cùng để trống cho nẹp trang trí của tranh thật.
    r = Pic(768, 576, 0, 192)
    r.poly([(1, 48), (767, 431), (767, 575), (1, 192)], WALL_R, INK, 3)
    r.poly([(1, 176), (767, 559), (767, 575), (1, 192)], (201, 143, 82, 255))
    r.save("WallRightSkin")
    l = Pic(768, 576, 768, 192)
    l.poly([(767, 48), (1, 431), (1, 575), (767, 192)], WALL_L, INK, 3)
    l.poly([(767, 176), (1, 559), (1, 575), (767, 192)], (188, 132, 74, 255))
    l.save("WallLeftSkin")
    # Cửa sổ trên tường phải: rộng 2 ô, cao 1,3 ô.
    w = Pic(96, 112)
    q = [(2, 2), (94, 48), (94, 110), (2, 64)]
    w.poly(q, SKY, INK, 4)
    w.line([(48, 25), (48, 87)], INK, 3)
    w.line([(2, 33), (94, 79)], INK, 3)
    w.save("WindowSkin")


# ---------- đồ cố định của quán ----------
def furniture():
    # Mỗi bậc thang một ảnh để thứ tự đè đúng theo từng hàng.
    for i, z in enumerate((2.4, 1.6, .8)):
        s = footprint(192, 98 + int(z * 48) + 2, 3, 1)
        s.box(0, 0, 3, 1, 0, z, (138, 90, 58), (170, 116, 76))
        s.save(f"Stairs{i + 1}")
    c = footprint(96, 104, 1, 1)
    c.box(0, 0, 1, 1, 0, 1, (224, 75, 54), (255, 214, 170))
    c.save("Counter")
    # Ba mảnh của bộ bàn 1×2 cùng khổ, đặt chồng đúng một chỗ.
    for name in ("ChairBack", "Table", "ChairFront"):
        t = footprint(144, 116, 2, 1)
        if name == "ChairBack":
            t.box(.05, .2, .1, .8, .4, .95, (240, 169, 92))
            t.box(.05, .2, .45, .8, 0, .4, (240, 169, 92))
        elif name == "Table":
            t.box(.88, .4, 1.12, .6, 0, .7, (110, 63, 32))
            t.box(.5, .08, 1.5, .92, .66, .78, (150, 92, 54), (176, 112, 68))
        else:
            t.box(1.55, .2, 1.95, .8, 0, .4, (240, 169, 92))
        t.save(name)
    m = footprint(144, 74, 1, 2)
    m.flat(.08, .08, .92, 1.92, (192, 57, 43, 255), ink=(241, 196, 15, 255), width=3)
    m.save("DoorMat")


# ---------- công trình ----------
def buildings():
    k = footprint(512, 512, 4, 4)
    k.flat(0, 0, 4, 4, (201, 180, 138, 255))
    k.box(.35, .35, 3.65, 3.65, 0, 2, (250, 222, 190))
    k.right(3.65, 1.5, 2.6, 0, 1.35, (138, 90, 58, 255))
    k.left(.9, 1.9, 3.65, .7, 1.4, SKY)
    k.left(2.2, 3.2, 3.65, .7, 1.4, SKY)
    k.box(2.6, .7, 3.1, 1.2, 2, 4.4, (200, 120, 90))
    k.roof(.1, .1, 3.9, 3.9, 2, 3.9, (217, 107, 74))
    k.save("BuildingKitchen")
    a = footprint(512, 384, 4, 4)
    a.box(0, 0, 4, 4, 0, .3, (201, 180, 138))
    a.flat(.4, .4, 3.6, 3.6, (90, 169, 214, 255), .3)
    cx, cy = a.p(2, 2, .3)
    for dx, dy, r in ((-60, -6, 26), (54, 14, 20), (10, -32, 16)):
        a.oval(cx + dx, cy + dy, r, r * .45, None, (220, 242, 252, 255), 2)
    for dx, dy in ((-96, 4), (90, -8), (14, 46)):
        a.oval(cx + dx, cy + dy, 20, 10, (111, 174, 92, 255))
    fish_shape(a, cx - 6, cy + 4, 74, (255, 154, 90))
    a.box(3.2, .2, 3.5, .5, .3, 1.8, (138, 90, 58))
    a.save("BuildingFishPond")
    s = footprint(512, 512, 4, 4)
    s.flat(0, 0, 4, 4, (201, 180, 138, 255))
    s.box(.35, .35, 3.65, 3.65, 0, 1.8, (242, 240, 230))
    s.right(3.65, 1.2, 2.8, 0, 1.4, (192, 80, 70, 255))
    s.line([s.p(3.65, 1.2, 0), s.p(3.65, 2.8, 1.4)], (242, 240, 230, 255), 4)
    s.line([s.p(3.65, 2.8, 0), s.p(3.65, 1.2, 1.4)], (242, 240, 230, 255), 4)
    for x, z, r in ((1.0, .8, 18), (1.9, 1.2, 13), (2.8, .7, 16)):
        px, py = s.p(x, 3.65, z)
        s.oval(px, py, r, r * .8, (70, 66, 72, 255), None)
    s.roof(.1, .1, 3.9, 3.9, 1.8, 3.6, (192, 80, 70))
    s.save("BuildingMilkFarm")
    t = footprint(512, 384, 4, 4)
    t.box(0, 0, 4, 4, 0, .25, (150, 108, 72))
    for row in range(4):
        for col in range(5):
            px, py = t.p(.55 + col * .74, .55 + row * .97, .25)
            t.oval(px, py - 14, 26, 21, shade((111, 174, 92), .92 + .04 * ((row + col) % 3)))
            t.oval(px - 7, py - 21, 6, 4, (170, 214, 140, 255), None)
    t.save("BuildingTeaGarden")
    g = footprint(512, 512, 4, 4)
    pole = (190, 130, 66, 255)
    for x, y in ((0, 4), (4, 4), (4, 0)):
        g.line([g.p(x, y, 0), g.p(x, y, 3)], pole, 9)
    for z in (1, 2, 3):
        g.line([g.p(0, 4, z), g.p(4, 4, z), g.p(4, 0, z)], pole, 7)
    g.line([g.p(0, 4, 0), g.p(4, 4, 3)], pole, 6)
    g.line([g.p(4, 4, 3), g.p(4, 0, 0)], pole, 6)
    g.save("Scaffold")


# ---------- icon ----------
def fish_shape(a, cx, cy, w, c, eye=True):
    k = w / 100
    tail = [(24, 0), (52, -20), (46, 0), (52, 20)]
    a.poly([(cx + x * k, cy + y * k) for x, y in tail], shade(c, .88), width=max(1.5, 3 * k))
    body = []
    for i in range(41):
        ang = math.pi * i / 40
        body.append((cx - math.cos(ang) * 40 * k - 10 * k, cy - math.sin(ang) ** .9 * 24 * k))
    for i in range(41):
        ang = math.pi * i / 40
        body.append((cx + math.cos(ang) * 40 * k - 10 * k, cy + math.sin(ang) ** .9 * 24 * k))
    a.poly(body, tuple(c) + (255,), width=max(1.5, 3 * k))
    if eye:
        a.oval(cx - 30 * k, cy - 5 * k, 4 * k, 4 * k, (30, 26, 30, 255), None)


def items():
    f = Pic(128, 128)
    fish_shape(f, 64, 64, 108, (120, 176, 214))
    f.save("Fish", ITEMS)
    m = Pic(128, 128)
    m.poly([(44, 44), (84, 44), (92, 62), (92, 116), (36, 116), (36, 62)], (250, 250, 246, 255), width=4)
    m.rrect(48, 18, 80, 44, 6, (104, 160, 216, 255), width=4)
    m.rrect(36, 74, 92, 98, 0, (104, 160, 216, 255), width=3)
    m.save("Milk", ITEMS)
    t = Pic(128, 128)
    for ang, c in ((-55, (96, 160, 80)), (55, (126, 186, 100)), (0, (111, 174, 92))):
        a = math.radians(ang)
        tip = (64 + math.sin(a) * 60, 100 - math.cos(a) * 84)
        side = (math.cos(a) * 20, math.sin(a) * 20)
        mid = ((64 + tip[0]) / 2, (100 + tip[1]) / 2)
        t.poly([(64, 100), (mid[0] - side[0], mid[1] - side[1]), tip, (mid[0] + side[0], mid[1] + side[1])], c + (255,), width=4)
        t.line([(64, 100), tip], shade(c, .75), 2)
    t.line([(64, 100), (64, 122)], INK, 5)
    t.save("Tea", ITEMS)
    for level, c in ((2, (86, 140, 210)), (3, (150, 104, 206))):
        b = Pic(128, 128)
        b.rrect(18, 26, 110, 102, 8, c + (255,), width=4)
        for i in range(1, 5):
            b.line([(18 + i * 18, 30), (18 + i * 18, 98)], shade(c, 1.18), 1.5)
        for i in range(1, 4):
            b.line([(22, 26 + i * 19), (106, 26 + i * 19)], shade(c, 1.18), 1.5)
        b.poly([(40, 88), (40, 62), (64, 42), (88, 62), (88, 88)], None, (255, 255, 255, 255), 5)
        for i in range(level):
            b.oval(64 + (i - (level - 1) / 2) * 16, 112, 6, 6, (255, 210, 60, 255), width=2)
        b.save(f"Blueprint{level}", ITEMS)
    mt = Pic(128, 128)
    mt.oval(64, 78, 46, 34, (238, 230, 214, 255), width=4)
    mt.oval(64, 64, 42, 20, (132, 182, 84, 255), width=4)
    mt.oval(54, 60, 12, 5, (176, 214, 128, 255), None)
    mt.save("RareMatcha", ITEMS)
    cv = Pic(128, 128)
    cv.oval(64, 84, 50, 28, (210, 214, 224, 255), width=4)
    for i, (x, y) in enumerate(((36, 70), (52, 64), (70, 63), (88, 69), (44, 56), (62, 50), (80, 55), (56, 76), (74, 76))):
        cv.oval(x, y, 11, 11, shade((240, 120, 60), .9 + .05 * (i % 3)), width=2.5)
        cv.oval(x - 3, y - 4, 3, 3, (255, 226, 200, 255), None)
    cv.save("RareCaviar", ITEMS)
    for name, c in (("FishSilver", (207, 216, 224)), ("FishPerch", (159, 176, 122)), ("FishKoi", (255, 154, 90)), ("FishGold", (255, 210, 60))):
        a = Pic(256, 256)
        fish_shape(a, 128, 128, 220, c)
        if name == "FishKoi":
            a.oval(96, 112, 22, 14, (250, 250, 246, 255), None)
            a.oval(140, 136, 16, 11, (250, 250, 246, 255), None)
        if name == "FishPerch":
            for x in (90, 114, 138):
                a.line([(x, 92), (x - 4, 150)], shade(c, .72), 5)
        if name == "FishGold":
            for x, y in ((56, 48), (210, 62), (196, 204), (40, 196)):
                a.poly([(x, y - 14), (x + 4, y - 4), (x + 14, y), (x + 4, y + 4), (x, y + 14), (x - 4, y + 4), (x - 14, y), (x - 4, y - 4)], (255, 236, 140, 255), width=2)
        a.save(name, ITEMS)
    p = Pic(256, 256)
    for i in range(14):
        ang = math.tau * i / 14
        p.poly([(118 + math.cos(ang - .1) * 72, 128 + math.sin(ang - .1) * 72), (118 + math.cos(ang) * 96, 128 + math.sin(ang) * 96), (118 + math.cos(ang + .1) * 72, 128 + math.sin(ang + .1) * 72)], (143, 199, 232, 255))
    p.poly([(186, 128), (240, 96), (228, 128), (240, 160)], (120, 176, 214, 255), width=4)
    p.oval(118, 128, 76, 76, (143, 199, 232, 255), width=5)
    p.oval(114, 158, 50, 36, (246, 246, 240, 255), None)
    p.oval(78, 112, 9, 9, (30, 26, 30, 255), None)
    p.oval(126, 108, 9, 9, (30, 26, 30, 255), None)
    p.oval(98, 136, 8, 6, (230, 120, 110, 255), width=3)
    p.save("FishPuffer", ITEMS)
    # Lọ EXP ba cỡ và đá thăng cấp II, III (spec hành trình 5.2, 5.3).
    for name, c, r in (("ExpSmall", (120, 204, 128), 26), ("ExpMedium", (96, 164, 236), 34), ("ExpLarge", (244, 156, 72), 38)):
        e = Pic(128, 128)
        cy = 116 - r
        e.rrect(64 - r * .36, cy - r * 1.55, 64 + r * .36, cy - r * .7, 4, (232, 244, 250, 255), width=4)
        e.oval(64, cy, r, r, (232, 244, 250, 255), width=4)
        e.d.chord([(64 - r + 5) * SS, (cy - r + 5) * SS, (64 + r - 5) * SS, (cy + r - 5) * SS], -12, 192, fill=c + (255,))
        e.oval(64 - r * .4, cy + r * .1, r * .16, r * .24, shade(c, 1.3), None)
        e.rrect(64 - r * .5, cy - r * 1.85, 64 + r * .5, cy - r * 1.45, 4, (176, 122, 78, 255), width=4)
        e.save(name, ITEMS)
    for name, c in (("AscensionStone2", (72, 190, 176)), ("AscensionStone3", (244, 120, 110))):
        s = Pic(128, 128)
        s.poly([(64, 10), (106, 48), (64, 122), (22, 48)], c + (255,), width=4)
        s.poly([(64, 10), (84, 48), (64, 122), (44, 48)], shade(c, 1.3), None)
        s.line([(22, 48), (106, 48)], INK, 4)
        s.save(name, ITEMS)


# ---------- món (400×260, bảng L) và mèo khách ----------
def dishes():
    def plate(a, c=(252, 250, 244)):
        a.oval(200, 196, 150, 44, shade(c, .9), width=4)
        a.oval(200, 188, 150, 44, c + (255,), width=4)

    def cup(a, drink, lid, dots=None):
        a.poly([(146, 74), (254, 74), (236, 224), (164, 224)], drink + (255,), width=5)
        if dots:
            for x, y in ((176, 206), (200, 210), (222, 204), (186, 188), (212, 188)):
                a.oval(x, y, 9, 9, dots + (255,), width=2)
        a.rrect(136, 58, 264, 80, 10, lid + (255,), width=5)
        a.line([(216, 58), (232, 14)], (232, 90, 80, 255), 12)

    def ears(a, c):
        a.poly([(150, 60), (158, 26), (184, 54)], c + (255,), width=4)
        a.poly([(216, 54), (242, 26), (250, 60)], c + (255,), width=4)

    a = Pic(400, 260); cup(a, (222, 176, 128), (255, 246, 230), (74, 50, 40)); ears(a, (255, 246, 230)); a.save("DishMilkTea")
    a = Pic(400, 260); cup(a, (150, 196, 100), (250, 250, 242)); a.poly([(150, 104), (250, 104), (247, 130), (153, 130)], (246, 246, 236, 255), None); a.save("DishMatchaLatte")
    a = Pic(400, 260)
    a.oval(200, 150, 128, 34, (250, 226, 186, 255), width=5)
    a.poly([(72, 150), (328, 150), (280, 226), (120, 226)], (232, 110, 84, 255), width=5)
    a.oval(200, 150, 128, 34, (250, 226, 186, 255), width=5)
    fish_shape(a, 206, 140, 120, (255, 176, 120)); a.save("DishFishSoup")
    a = Pic(400, 260); plate(a)
    a.poly([(70, 190), (200, 150), (330, 186), (200, 214)], (111, 174, 92, 255), width=4)
    fish_shape(a, 206, 168, 210, (206, 140, 84))
    for x in (150, 180, 210): a.line([(x, 146), (x + 16, 186)], (140, 86, 50, 255), 6)
    a.save("DishTeaFish")
    a = Pic(400, 260); plate(a)
    for x in (120, 200, 280):
        a.rrect(x - 34, 128, x + 34, 190, 12, (52, 62, 56, 255), width=4)
        a.oval(x, 128, 34, 14, (252, 250, 244, 255), width=4)
        for dx, dy in ((-14, -8), (0, -12), (14, -8), (-7, -2), (8, -2)):
            a.oval(x + dx, 124 + dy, 8, 8, (240, 120, 60, 255), width=2)
    a.save("DishCaviarSushi")
    a = Pic(400, 260)
    a.poly([(120, 130), (280, 130), (246, 210), (154, 210)], (240, 232, 214, 255), width=5)
    a.rrect(150, 208, 250, 226, 8, (226, 214, 190, 255), width=4)
    for y, r in ((122, 74), (92, 54), (64, 34)): a.oval(200, y, r, r * .5, shade((160, 200, 112), 1 + (122 - y) / 500), width=5)
    a.oval(200, 40, 10, 10, (232, 90, 80, 255), width=3)
    a.save("DishMatchaCream")
    g = Pic(480, 680)
    c = (255, 208, 220)
    g.poly([(110, 250), (124, 110), (214, 190)], c + (255,), width=8)
    g.poly([(266, 190), (356, 110), (370, 250)], c + (255,), width=8)
    g.oval(240, 520, 130, 150, c + (255,), width=8)
    g.oval(240, 280, 150, 125, c + (255,), width=8)
    g.oval(190, 270, 12, 15, (30, 26, 30, 255), None)
    g.oval(290, 270, 12, 15, (30, 26, 30, 255), None)
    g.line([(222, 304), (240, 316), (258, 304)], INK, 6)
    g.oval(150, 308, 20, 11, (250, 150, 170, 255), None)
    g.oval(330, 308, 20, 11, (250, 150, 170, 255), None)
    g.rrect(180, 396, 300, 424, 12, (217, 115, 26, 255), width=6)
    g.save("GuestPortrait")


# ---------- chế độ Xây, bong bóng, câu cá, truyện (Task 8-11) ----------
def build_mode():
    g = Pic(96, 48, 48, 0)
    g.flat(0, 0, 1, 1, None, ink=(255, 255, 255, 120), width=1.2)
    g.save("GridCell")
    c = Pic(96, 48, 48, 0)
    c.flat(.04, .04, .96, .96, (255, 255, 255, 255), ink=None)
    c.save("CellTint")
    r = Pic(96, 48, 48, 0)
    r.flat(.03, .03, .97, .97, None, ink=(255, 214, 60, 255), width=3)
    r.save("SelectRing")
    # Vùng cấm quanh quán: 22×22 ô, khoét sàn 16×16 ở giữa; nửa cỡ thật, CafeBuilder phóng 2 lần.
    k = Pic(1056, 528)
    k.poly([(528, 0), (1056, 264), (528, 528), (0, 264)], (224, 56, 48, 110), None)
    k.d.polygon([(528 * SS, 72 * SS), (912 * SS, 264 * SS), (528 * SS, 456 * SS), (144 * SS, 264 * SS)], fill=(0, 0, 0, 0))
    k.save("KeepOutRing")
    # Ba ô chân cầu thang ở tầng 2: sọc đỏ, không đặt đồ được.
    y = Pic(64, 64); y.line([(14, 34), (27, 48), (51, 17)], (46, 125, 50, 255), 9); y.save("CheckIcon")
    n = Pic(64, 64); n.line([(16, 16), (48, 48)], (198, 40, 40, 255), 9); n.line([(48, 16), (16, 48)], (198, 40, 40, 255), 9); n.save("CrossIcon")
    s = footprint(192, 98, 3, 1)
    for i in range(12):
        s.flat(i / 4, 0, i / 4 + .125, 1, (224, 56, 48, 150), ink=None)
    s.flat(0, 0, 3, 1, None, ink=(224, 56, 48, 220), width=2)
    s.save("StairsFoot")


def bubbles():
    def bubble(name, w, h, c):
        b = Pic(w, h)
        b.poly([(w / 2 - 9, h - 16), (w / 2 + 9, h - 16), (w / 2, h - 2)], c, INK, 3)
        b.rrect(2, 2, w - 2, h - 13, 14, c, INK, 3)
        b.poly([(w / 2 - 7, h - 18), (w / 2 + 7, h - 18), (w / 2, h - 7)], c, None)
        return b, name
    white, yellow = (255, 255, 255, 255), (255, 233, 168, 255)
    b, n = bubble("BubbleDish", 88, 72, white); b.save(n)
    b, n = bubble("BubbleNoDish", 72, 64, white)
    for x in (20, 36, 52): b.oval(x, 26, 5, 5, INK, None)
    b.save(n)
    b, n = bubble("BubbleLost", 72, 64, yellow)
    b.line([(27, 20), (29, 13), (36, 10), (44, 13), (45, 21), (37, 27), (36, 33)], INK, 6); b.oval(36, 42, 4, 4, INK, None)
    b.save(n)
    b, n = bubble("BubbleMark", 72, 64, (255, 225, 74, 255))
    b.rrect(32, 9, 40, 32, 4, INK, None); b.oval(36, 41, 4.5, 4.5, INK, None)
    b.save(n)


def fishing():
    p = Pic(960, 540)
    for i in range(54):
        p.d.rectangle([0, i * 10 * SS, 960 * SS, (i * 10 + 10) * SS], fill=(176 - i // 2, 224 - i, 236 - i // 2, 255) if i < 20 else (92 - i // 2, 168 - i, 196 - i // 2, 255))
    p.d.rectangle([0, 190 * SS, 960 * SS, 206 * SS], fill=(130, 178, 96, 255))
    for x, y in ((120, 260), (420, 330), (610, 250), (250, 430), (700, 460)):
        p.oval(x, y, 60, 8, (112, 170, 194, 255), None)  # màu đục: vẽ màu trong suốt sẽ khoét thủng nền
    p.oval(560, 440, 46, 16, (92, 160, 84, 255), (60, 116, 60, 255), 2)
    p.oval(90, 380, 38, 13, (92, 160, 84, 255), (60, 116, 60, 255), 2)
    p.save("PondBackground")
    c = Pic(640, 560)
    fur = (255, 226, 190)
    c.oval(180, 420, 110, 120, fur + (255,), width=6)
    c.poly([(90, 214), (100, 110), (170, 168)], fur + (255,), width=6)
    c.poly([(190, 168), (260, 110), (270, 214)], fur + (255,), width=6)
    c.oval(180, 250, 116, 96, fur + (255,), width=6)
    c.oval(150, 246, 9, 12, (30, 26, 30, 255), None); c.oval(222, 246, 9, 12, (30, 26, 30, 255), None)
    c.line([(172, 276), (186, 284), (200, 276)], INK, 5)
    c.line([(250, 420), (560, 90)], (138, 90, 58, 255), 9)
    c.line([(560, 90), (600, 470)], (255, 255, 255, 200), 2)
    c.oval(600, 482, 14, 14, (226, 60, 50, 255), width=4)
    c.save("FishingCat")
    f = Pic(128, 72)
    f.oval(56, 36, 44, 24, (18, 40, 56, 235), None); f.poly([(90, 36), (124, 12), (124, 60)], (18, 40, 56, 235), None)
    f.save("FishShadow")


def story():
    s = Pic(960, 540)
    for i in range(54):
        s.d.rectangle([0, i * 10 * SS, 960 * SS, (i * 10 + 10) * SS], fill=(255 - i, 226 - i, 200 + i // 2, 255))
    s.d.rectangle([0, 400 * SS, 960 * SS, 540 * SS], fill=(206, 152, 100, 255))
    for x in (120, 420, 720):
        s.rrect(x, 90, x + 150, 250, 10, SKY, INK, 4); s.line([(x + 75, 90), (x + 75, 250)], INK, 3)
    s.save("StoryBackground")


# (id, số ô ngang, cao, màu, kiểu)
DECOR = [
    ("yard_flower", 1, .5, (120, 176, 92), "flower"), ("yard_bench", 1, .4, (178, 178, 184), "seat"), ("yard_tree", 1, 1.0, (112, 170, 88), "tree"),
    ("yard_lamp", 1, 1.7, (240, 204, 102), "pole"), ("plant", 1, .4, (190, 110, 70), "tree"), ("gift_flower_pot", 1, .4, (208, 128, 88), "flower"),
    ("alarm_bell", 1, .9, (212, 72, 64), "box"), ("broom", 1, 1.1, (206, 170, 90), "pole"), ("camera", 1, 1.2, (96, 104, 116), "pole"),
    ("gift_helmet", 1, .5, (240, 190, 70), "box"), ("gift_word_board", 1, 1.0, (92, 140, 110), "board"), ("robot_vacuum", 1, .2, (210, 214, 220), "box"),
    ("towel_tray", 1, .6, (240, 236, 226), "box"), ("tv_speaker", 1, 1.1, (70, 74, 84), "board"), ("umbrella_stand", 1, .8, (110, 130, 180), "pole"),
    ("water_cooler", 1, 1.2, (150, 206, 232), "box"), ("cold_bar", 2, .9, (150, 200, 220), "box"), ("karaoke", 2, 1.1, (150, 96, 180), "board"),
    ("shelf", 2, 1.3, (176, 122, 76), "shelf"), ("toilet", 2, 1.4, (236, 238, 242), "box"), ("waiting_chairs", 2, .45, (232, 150, 90), "seat"),
]


def decor():
    for name, w, z, c, kind in DECOR:
        d = footprint(96 + (w - 1) * 48, int((w + 1) * 24 + (z + {"tree": 1.1, "flower": 1.1, "seat": .4}.get(kind, .1)) * 48) + 4, w, 1)
        if kind == "pole":
            d.box(.32, .32, .68, .68, 0, .12, shade(c, .7)[:3]); d.box(.45, .45, .55, .55, .12, z - .3, shade(c, .6)[:3]); d.box(.3, .3, .7, .7, z - .3, z, c)
        elif kind == "tree":
            d.box(.36, .36, .64, .64, 0, z * .6, (150, 100, 62) if name == "yard_tree" else c)
            x, y = d.p(.5, .5, z * .6 + .5); d.oval(x, y, 30, 30, (112, 170, 88, 255), width=2); d.oval(x - 9, y - 8, 9, 8, (150, 202, 120, 255), None)
        elif kind == "flower":
            d.box(.22, .22, .78, .78, 0, z, c)
            for i, (dx, dy) in enumerate(((-15, 0), (0, -14), (15, 0), (0, 4))):
                x, y = d.p(.5, .5, z + .25); d.oval(x + dx, y + dy, 9, 9, ((245, 160, 196, 255), (255, 214, 90, 255))[i % 2], width=1.5)
        elif kind == "seat":
            d.box(.1, .12, w - .1, .3, 0, z + .35, c); d.box(.1, .3, w - .1, .88, 0, z, c)
        elif kind == "board":
            d.box(.12, .3, w - .12, .7, 0, z, c); d.left(.26, w - .26, .7, z * .3, z * .86, (226, 240, 236, 255))
        elif kind == "shelf":
            d.box(.08, .25, w - .08, .8, 0, z, c)
            for i in range(3): d.left(.2, w - .2, .8, .12 + i * .4, .4 + i * .4, (240, 222, 190, 255))
        else:
            d.box(.14, .14, w - .14, .86, 0, z, c)
        d.save("Decor_" + name)


if __name__ == "__main__":
    ground(); skin(); furniture(); buildings(); items(); dishes(); build_mode(); bubbles(); fishing(); story(); decor()
