#!/usr/bin/env python3
"""Sinh hình tạm (_PH) cho thế giới quán: sàn, tường, lưới Build, nội thất, người, khu vườn.

Chạy:  python tools/gen_restaurant_art.py            (cần Pillow: pip install pillow)
Xuất:  Assets/_Project/Art/Restaurant/*.png  (192 px = 1 đơn vị thế giới)
Sau khi chạy, mở Unity để nhập ảnh (AssetPostprocessor RestaurantArtImporter đặt import settings), rồi Tools ▸ Rebuild Restaurant Scene.

Vẽ vector khử răng cưa (supersample 4×). Hình học khớp GridMath: ô rộng 1, cao 0,5, mỗi hàng dịch trái Shear = 0,25.
Quy ước đặt hình (FurnitureWorldView/RestaurantSceneBuilder đọc theo): sprite nội thất rộng đúng hộp bao dấu chân (fw + fh·Shear),
đáy sprite = đáy hộp bao dấu chân, phần cao hơn là chiều cao món. Pivot luôn là giữa ảnh.
"""
import math
import os
import sys

from PIL import Image, ImageDraw

PPU = 192          # px / đơn vị thế giới; camera mặc định ~164 px/đơn vị ở 1080p nên đủ nét
SS = 4             # supersample
CELL_W, CELL_H, SHEAR = 1.0, 0.5, 0.25
FLOOR_N = 10       # = FurnitureLayout.Size
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Art", "Restaurant")

OUTLINE_PX = 2.2   # viền mảnh (px thật)


def shade(c, f, a=None):
    return (int(c[0] * f), int(c[1] * f), int(c[2] * f), 255 if a is None else a)


def mix(a, b, t):
    return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(3))


def rgba(c, a=255):
    return (c[0], c[1], c[2], a)


class Art:
    """Canvas theo toạ độ thế giới (đơn vị, y hướng lên). bbox = (x0, y0, x1, y1) trong thế giới."""

    def __init__(self, bbox):
        self.x0, self.y0, self.x1, self.y1 = bbox
        self.w = max(1, round((self.x1 - self.x0) * PPU))
        self.h = max(1, round((self.y1 - self.y0) * PPU))
        self.img = Image.new("RGBA", (self.w * SS, self.h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img, "RGBA")

    def px(self, x, y):
        return ((x - self.x0) * PPU * SS, (self.y1 - y) * PPU * SS)

    def poly(self, pts, fill, outline=None, width=OUTLINE_PX):
        p = [self.px(*q) for q in pts]
        if fill is not None:
            self.d.polygon(p, fill=fill)
        if outline is not None:
            self.d.line(p + [p[0]], fill=outline, width=int(width * SS), joint="curve")

    def line(self, pts, color, width=OUTLINE_PX):
        self.d.line([self.px(*q) for q in pts], fill=color, width=int(width * SS), joint="curve")

    def ellipse(self, cx, cy, rx, ry, fill, outline=None, width=OUTLINE_PX):
        x, y = self.px(cx, cy)
        box = [x - rx * PPU * SS, y - ry * PPU * SS, x + rx * PPU * SS, y + ry * PPU * SS]
        self.d.ellipse(box, fill=fill, outline=outline, width=int(width * SS) if outline else 0)

    def rrect(self, x0, y0, x1, y1, r, fill, outline=None, width=OUTLINE_PX):
        a = self.px(x0, y1)
        b = self.px(x1, y0)
        self.d.rounded_rectangle([a[0], a[1], b[0], b[1]], radius=r * PPU * SS, fill=fill,
                                 outline=outline, width=int(width * SS) if outline else 0)

    def save(self, name):
        out = self.img.resize((self.w, self.h), Image.LANCZOS)
        os.makedirs(OUT, exist_ok=True)
        fname = f"{name}_PH_{self.w}x{self.h}.png"
        out.save(os.path.join(OUT, fname), optimize=True)
        return fname


# ---------- bảng màu pastel ----------
FLOOR_A = (236, 236, 212)
FLOOR_B = (228, 228, 202)
FLOOR_LINE = (206, 206, 178)
FLOOR_RIM = (150, 118, 86)
EDGE_FRONT = (170, 126, 86)
EDGE_LEFT = (196, 150, 104)
WALL = (190, 164, 132)
WALL_TRIM = (224, 202, 168)
WOOD = (190, 138, 90)
WOOD_DARK = (133, 88, 56)
OUT_BROWN = (110, 78, 56)
GREEN_DARK = (128, 168, 84)
GREEN_LIGHT = (170, 204, 100)
GLASS = (196, 228, 232)
SKIN = (255, 224, 190)
PINK, VIOLET, BLUE = (244, 160, 196), (196, 160, 236), (146, 170, 244)
OUTLINE_SOFT = lambda c: tuple(int(x * 0.5 + y * 0.5) for x, y in zip(shade(c, 0.7)[:3], (112, 80, 58))) + (255,)


def P(c, r, h=0.0):
    """Ô (c, r) ở độ cao h → toạ độ thế giới (khớp GridMath.CellToWorld)."""
    return (c * CELL_W - r * SHEAR, -r * CELL_H + h)


# ---------- sàn, mép, lưới, tường (vẽ lại theo Catmart, 2026-12-09) ----------
WALL_H = 1.05      # cao tường (cả sau lẫn trái)
WALL_T = 0.12      # dày tường (đơn vị ô); nắp tường nhìn thấy theo phép chiếu của lưới
EDGE_E = 0.10      # dày mép sàn (builder: RestaurantSceneBuilder.FloorEdge phải bằng số này)
FLOOR_CREAM = (224, 227, 197)
FLOOR_TILE_LINE = (205, 209, 176)
PLANK = (203, 184, 152)
PLANK_SEAM = (160, 141, 112)
CAP = (206, 196, 190)
OUT_WALL = (112, 88, 68)


def _shadow_band(a, p0, p1, along, depth, alpha, color=(70, 60, 40), steps=24):
    """Dải bóng mờ dần từ cạnh p0→p1 lùi theo `along` (độ dài depth). ImageDraw không trộn alpha trên ảnh RGBA nên vẽ mặt nạ L rồi alpha_composite."""
    mask = Image.new("L", a.img.size, 0)
    d = ImageDraw.Draw(mask)
    for i in range(steps):                     # đa giác lồng nhau, lớn trước nhỏ sau: giá trị tăng dần về phía tường
        k = depth * (steps - i) / steps
        q = [p0, p1, (p1[0] + along[0] * k, p1[1] + along[1] * k), (p0[0] + along[0] * k, p0[1] + along[1] * k)]
        d.polygon([a.px(*pt) for pt in q], fill=int(alpha * (i + 1) / steps))
    layer = Image.new("RGBA", a.img.size, color + (0,))
    layer.putalpha(mask)
    a.img.alpha_composite(layer)


def floor_surface(n=FLOOR_N):
    # bbox rộng n·(W+Shear): x từ −n·Shear đến n·W
    a = Art((-n * SHEAR, -n * CELL_H, n * CELL_W, 0))
    a.poly([P(0, 0), P(n, 0), P(n, n), P(0, n)], rgba(FLOOR_CREAM))
    for c in range(n):
        for r in range(n):
            # mỗi ô sáng/tối rất nhẹ, lệch theo vị trí để không thành bàn cờ
            k = ((c * 7 + r * 13) % 5) - 2
            tone = tuple(max(0, min(255, v + k + (2 if (c + r) % 2 else 0))) for v in FLOOR_CREAM)
            a.poly([P(c, r), P(c + 1, r), P(c + 1, r + 1), P(c, r + 1)], rgba(tone))
    for i in range(n + 1):
        a.line([P(i, 0), P(i, n)], rgba(FLOOR_TILE_LINE), 1.5)
        a.line([P(0, i), P(n, i)], rgba(FLOOR_TILE_LINE), 1.5)
    # bóng đổ của hai tường xuống sàn
    _shadow_band(a, P(0, 0), P(n, 0), (-0.25, -0.5), 0.9, 80)          # tường sau: dải theo +r
    _shadow_band(a, P(0, 0), P(0, n), (1.0, 0.0), 0.6, 70)             # tường trái: dải theo +c
    a.poly([P(0, 0), P(n, 0), P(n, n), P(0, n)], None, rgba(OUT_WALL), 2.4)
    return a.save("FloorSurface")


def floor_edge_front(n=FLOOR_N, e=EDGE_E):
    col = (212, 200, 168)
    a = Art((-n * SHEAR, -n * CELL_H - e, -n * SHEAR + n * CELL_W, -n * CELL_H))
    a.poly([(-n * SHEAR, -n * CELL_H), (-n * SHEAR + n * CELL_W, -n * CELL_H),
            (-n * SHEAR + n * CELL_W, -n * CELL_H - e), (-n * SHEAR, -n * CELL_H - e)], rgba(col), rgba(OUT_WALL), 2.2)
    return a.save("FloorEdgeFront")


def floor_edge_left(n=FLOOR_N, e=EDGE_E):
    col = (196, 184, 154)
    a = Art((-n * SHEAR, -n * CELL_H - e, 0, 0))
    a.poly([(0, 0), (-n * SHEAR, -n * CELL_H), (-n * SHEAR, -n * CELL_H - e), (0, -e)], rgba(col), rgba(OUT_WALL), 2.2)
    return a.save("FloorEdgeLeft")


def build_grid(n=FLOOR_N):
    a = Art((-n * SHEAR, -n * CELL_H, n * CELL_W, 0))
    inset = 0.03
    for c in range(n):
        for r in range(n):
            q = [P(c + inset, r + inset), P(c + 1 - inset, r + inset), P(c + 1 - inset, r + 1 - inset), P(c + inset, r + 1 - inset)]
            a.poly(q, (255, 255, 255, 70), (96, 64, 28, 150), 1.6)
    return a.save("BuildGrid")


def wall_back(n=FLOOR_N, hgt=WALL_H, t=WALL_T):
    """Tường sau: mặt trong ván đứng, nắp xám tím có độ dày (nhìn thấy mặt trên), đầu tường bên phải. bbox x 0..n+ox, y 0..hgt+oy."""
    ox, oy = t * SHEAR, t * CELL_H
    a = Art((0, 0, n + ox, hgt + oy))
    a.poly([(0, 0), (n, 0), (n, hgt), (0, hgt)], rgba(PLANK))
    pw = 0.5
    for i in range(int(n / pw)):                      # ván xen màu
        if i % 2:
            a.poly([(i * pw, 0), ((i + 1) * pw, 0), ((i + 1) * pw, hgt), (i * pw, hgt)], rgba(shade(PLANK, 0.965)))
    for i in range(1, int(n / pw)):
        a.line([(i * pw, 0.1), (i * pw, hgt)], rgba(PLANK_SEAM), 1.6)
    a.poly([(0, hgt - 0.1), (n, hgt - 0.1), (n, hgt), (0, hgt)], rgba(shade(PLANK, 0.93)))             # bóng dưới nắp
    a.poly([(0, 0), (n, 0), (n, 0.1), (0, 0.1)], rgba(shade(PLANK, 0.84)))                      # chân tường
    a.line([(0, 0.1), (n, 0.1)], rgba(PLANK_SEAM), 1.8)
    a.poly([(n, 0), (n + ox, oy), (n + ox, oy + hgt), (n, hgt)], rgba(shade(CAP, 0.9)), rgba(OUT_WALL), 2.0)   # đầu tường
    a.poly([(0, hgt), (n, hgt), (n + ox, hgt + oy), (ox, hgt + oy)], rgba(CAP), rgba(OUT_WALL), 2.0)             # nắp
    a.line([(0, hgt), (n, hgt)], rgba(OUT_WALL), 2.2)
    a.line([(0, 0), (n, 0)], rgba(OUT_WALL), 2.2)
    return a.save("WallBack")


def wall_left(n=FLOOR_N, hgt=WALL_H, t=WALL_T):
    """Tường trái: mặt trong (bình hành dọc cạnh trái), nắp, đầu tường phía trước và góc nối với tường sau.
    bbox x −n·Shear−t .. ox, y −n·CellH .. hgt+oy."""
    ox, oy = t * SHEAR, t * CELL_H
    a = Art((-n * SHEAR - t, -n * CELL_H, ox, hgt + oy))
    base = shade(PLANK, 0.97)
    a.poly([P(0, 0), P(0, n), P(0, n, hgt), P(0, 0, hgt)], rgba(base))
    pw = 0.5
    for i in range(int(n / pw)):
        if i % 2:
            r0, r1 = i * pw, (i + 1) * pw
            a.poly([P(0, r0), P(0, r1), P(0, r1, hgt), P(0, r0, hgt)], rgba(shade(base, 0.965)))
    for i in range(1, int(n / pw)):
        a.line([P(0, i * pw, 0.1), P(0, i * pw, hgt)], rgba(PLANK_SEAM), 1.6)
    a.poly([P(0, 0, hgt - 0.1), P(0, n, hgt - 0.1), P(0, n, hgt), P(0, 0, hgt)], rgba(shade(base, 0.93)))
    a.poly([P(0, 0), P(0, n), P(0, n, 0.1), P(0, 0, 0.1)], rgba(shade(base, 0.84)))
    a.line([P(0, 0, 0.1), P(0, n, 0.1)], rgba(PLANK_SEAM), 1.8)
    # đầu tường phía trước (r = n, hướng +r) và nắp trên (lùi t theo −c)
    a.poly([P(0, n), P(-t, n), P(-t, n, hgt), P(0, n, hgt)], rgba(shade(CAP, 0.9)), rgba(OUT_WALL), 2.0)
    a.poly([P(0, 0, hgt), P(-t, 0, hgt), P(-t, n, hgt), P(0, n, hgt)], rgba(shade(CAP, 0.97)), rgba(OUT_WALL), 2.0)
    a.line([P(0, 0), P(0, n)], rgba(OUT_WALL), 2.2)
    # góc nối: nắp tường sau kéo qua phần dày của tường trái
    a.poly([(-t, hgt), (0, hgt), (ox, hgt + oy), (-t + ox, hgt + oy)], rgba(CAP), rgba(OUT_WALL), 2.0)
    return a.save("WallLeft")


def door(r0=5.0, r1=6.5, hgt=0.7):
    x_lo = P(0, r1)[0]
    x_hi = P(0, r0)[0]
    a = Art((x_lo, P(0, r1)[1], x_hi, P(0, r0)[1] + hgt))
    quad = [P(0, r0), P(0, r1), P(0, r1, hgt), P(0, r0, hgt)]
    a.poly(quad, rgba(WOOD_DARK), rgba(shade(WOOD_DARK, 0.6)), 2.4)
    inner = [P(0, r0 + 0.15), P(0, r1 - 0.15), P(0, r1 - 0.15, hgt - 0.1), P(0, r0 + 0.15, hgt - 0.1)]
    a.poly(inner, rgba(shade(WOOD, 0.95)), rgba(shade(WOOD_DARK, 0.7)), 1.6)
    a.ellipse(P(0, r1 - 0.28, 0.34)[0], P(0, r1 - 0.28, 0.34)[1], 0.02, 0.025, rgba((240, 206, 110)), rgba(shade((240, 206, 110), 0.6)), 1.2)
    return a.save("Door")


def door_mat(c1=1.2, r0=5.0, r1=6.5):
    a = Art((P(0, r1)[0], P(0, r1)[1], P(c1, r0)[0], P(0, r0)[1]))
    red = (205, 98, 92)
    quad = [P(0, r0), P(c1, r0), P(c1, r1), P(0, r1)]
    a.poly(quad, rgba(red), rgba(shade(red, 0.6)), 2.2)
    a.poly([P(0.1, r0 + 0.12), P(c1 - 0.1, r0 + 0.12), P(c1 - 0.1, r1 - 0.12), P(0.1, r1 - 0.12)], None, rgba(mix(red, (255, 255, 255), 0.55)), 1.8)
    return a.save("DoorMat")


# ---------- nội thất ----------
class Obj:
    """Một món: dấu chân fw×fh ô, cao obj_h; rot 0 = trục dài theo c (mặt dài ở phía trước), rot 1 = trục dài theo r (mặt dài ở bên trái)."""

    def __init__(self, fw, fh, obj_h, rot):
        self.fw, self.fh, self.rot = fw, fh, rot
        # bbox: x từ −fh·Shear đến fw (rộng fw + fh·Shear); đáy = đáy dấu chân; đỉnh = đỉnh dấu chân + obj_h (ô (0,0) ở y = 0)
        self.a = Art((-fh * SHEAR, -fh * CELL_H, fw, obj_h))
        self.L = fw if rot == 0 else fh   # độ dài theo trục dài
        self.W = fh if rot == 0 else fw

    def cr(self, u, v):
        return (u, v) if self.rot == 0 else (v, u)

    def pt(self, u, v, h=0.0):
        c, r = self.cr(u, v)
        return P(c, r, h)

    def face_v(self, v0, v1):
        """v của mặt dài nhìn thấy: rot 0 → mặt trước (v1); rot 1 → mặt trái (v0)."""
        return v1 if self.rot == 0 else v0

    def long_pt(self, a, h, v0, v1):
        return self.pt(a, self.face_v(v0, v1), h)

    def shadow(self, pad=0.0):
        pts = [P(0 - pad, 0 - pad), P(self.fw + pad, 0 - pad), P(self.fw + pad, self.fh + pad), P(0 - pad, self.fh + pad)]
        # bóng bầu dục dưới món
        cx, cy = self.fw / 2, self.fh / 2
        e = []
        for i in range(48):
            t = i / 48 * 2 * math.pi
            e.append(P(cx + math.cos(t) * (self.fw / 2 - 0.03), cy + math.sin(t) * (self.fh / 2 - 0.03)))
        self.a.poly(e, (60, 40, 20, 55))

    def box(self, u0, v0, u1, v1, h0, h1, color, details=None):
        """Khối chữ nhật theo (u, v); vẽ mặt trái, mặt trước, mặt trên."""
        c0, r0 = self.cr(u0, v0)
        c1, r1 = self.cr(u1, v1)
        if c0 > c1:
            c0, c1 = c1, c0
        if r0 > r1:
            r0, r1 = r1, r0
        ol = rgba(OUTLINE_SOFT(color))
        self.a.poly([P(c0, r0, h0), P(c0, r1, h0), P(c0, r1, h1), P(c0, r0, h1)], rgba(shade(color, 0.7)), ol)
        self.a.poly([P(c0, r1, h0), P(c1, r1, h0), P(c1, r1, h1), P(c0, r1, h1)], rgba(shade(color, 0.86)), ol)
        self.a.poly([P(c0, r0, h1), P(c1, r0, h1), P(c1, r1, h1), P(c0, r1, h1)], rgba(color), ol)

    def disc(self, u, v, h, radius, fill, outline=True):
        """Hình tròn nằm ngang (bị xiên theo lưới) ở độ cao h."""
        pts = []
        for i in range(40):
            t = i / 40 * 2 * math.pi
            c, r = self.cr(u + math.cos(t) * radius, v + math.sin(t) * radius)
            pts.append(P(c, r, h))
        self.a.poly(pts, rgba(fill), rgba(OUTLINE_SOFT(fill)) if outline else None, 1.8)

    def save(self, name):
        return self.a.save(f"{name}_r{self.rot}")


def furniture_table(rot):
    o = Obj(*((2, 1) if rot == 0 else (1, 2)), 0.62, rot)
    o.shadow()
    wood = (205, 150, 98)
    leg = (150, 100, 64)
    top_h = 0.5
    L, W = o.L, o.W
    for u, v in ((0.12, 0.14), (L - 0.12 - 0.08, 0.14), (0.12, W - 0.14 - 0.08), (L - 0.12 - 0.08, W - 0.14 - 0.08)):
        o.box(u, v, u + 0.08, v + 0.08, 0, top_h - 0.06, leg)
    o.box(0.04, 0.06, L - 0.04, W - 0.06, top_h - 0.08, top_h, wood)
    # khăn trải nhỏ giữa bàn
    c = (252, 236, 214)
    o.box(0.5, 0.2, L - 0.5, W - 0.2, top_h, top_h + 0.012, c) if L > 1 else None
    return o.save("Furniture_table")


def furniture_kitchen(rot):
    o = Obj(*((3, 1) if rot == 0 else (1, 3)), 1.05, rot)
    o.shadow()
    steel = (200, 206, 216)
    L, W = o.L, o.W
    o.box(0, 0.0, L, 0.14, 0.5, 1.0, (160, 212, 200))           # tấm chắn lưng (gạch men)
    o.box(0, 0, L, W, 0, 0.5, steel)
    fv = o.face_v(0, W)
    # cửa tủ + núm trên mặt dài
    for i in range(3):
        a0, a1 = 0.1 + i * (L - 0.2) / 3, 0.1 + (i + 1) * (L - 0.2) / 3 - 0.06
        q = [o.pt(a0, fv, 0.08), o.pt(a1, fv, 0.08), o.pt(a1, fv, 0.4), o.pt(a0, fv, 0.4)]
        o.a.poly(q, rgba(shade(steel, 0.94)), rgba(shade(steel, 0.6)), 1.6)
        kx, ky = o.pt((a0 + a1) / 2, fv, 0.32)
        o.a.ellipse(kx, ky, 0.025, 0.025, rgba((120, 124, 140)), rgba((70, 72, 86)), 1.2)
    o.box(0.08, 0.2, L - 0.08, W - 0.08, 0.5, 0.54, (84, 88, 102))   # mặt bếp tối
    for i in range(3):
        u = (i + 0.5) * L / 3
        o.disc(u, 0.5 * W + 0.04, 0.545, 0.16, (60, 62, 74))
        o.disc(u, 0.5 * W + 0.04, 0.55, 0.09, (255, 140, 90), outline=False) if i == 1 else None
    # nồi trên bếp giữa
    ux = 1.5 * L / 3
    bx, by = o.pt(ux, 0.5 * W + 0.04, 0.55)
    o.a.rrect(bx - 0.13, by + 0.0, bx + 0.13, by + 0.17, 0.03, rgba((226, 140, 96)), rgba((140, 80, 50)), 1.8)
    o.a.rrect(bx - 0.15, by + 0.15, bx + 0.15, by + 0.19, 0.02, rgba((246, 176, 130)), rgba((140, 80, 50)), 1.6)
    return o.save("Furniture_kitchen")


def furniture_cashier(rot):
    o = Obj(*((2, 1) if rot == 0 else (1, 2)), 0.95, rot)
    o.shadow()
    gold = (228, 186, 92)
    L, W = o.L, o.W
    o.box(0, 0, L, W, 0, 0.46, gold)
    fv = o.face_v(0, W)
    q = [o.pt(0.1, fv, 0.08), o.pt(L - 0.1, fv, 0.08), o.pt(L - 0.1, fv, 0.38), o.pt(0.1, fv, 0.38)]
    o.a.poly(q, rgba(shade(gold, 0.92)), rgba(shade(gold, 0.58)), 1.6)
    reg = (246, 240, 226)
    o.box(0.35, 0.22, 1.0, 0.78 if o.W < 1.5 else 0.78, 0.46, 0.62, reg)
    o.box(0.42, 0.28, 0.92, 0.36, 0.62, 0.84, (78, 110, 120))       # màn hình dựng
    sx, sy = o.pt(0.67, 0.36, 0.76)
    o.a.rrect(sx - 0.09, sy - 0.05, sx + 0.09, sy + 0.05, 0.01, rgba((196, 240, 232)))
    cx, cy = o.pt(1.45 if L > 1.6 else 0.3, 0.5, 0.5)
    o.a.ellipse(cx, cy, 0.07, 0.04, rgba((255, 218, 110)), rgba((150, 110, 40)), 1.4)   # chuông / đĩa xu
    return o.save("Furniture_cashier")


def furniture_plant(rot):
    o = Obj(1, 1, 1.2, rot)
    o.shadow(-0.12)
    terra = (214, 132, 96)
    o.box(0.3, 0.3, 0.7, 0.7, 0, 0.3, terra)
    o.box(0.27, 0.27, 0.73, 0.73, 0.28, 0.35, (226, 150, 112))
    base = o.pt(0.5, 0.5, 0.36)
    leaves = [(-0.34, 0.50, 0.17, 0.30, GREEN_DARK), (0.34, 0.52, 0.17, 0.30, GREEN_DARK), (-0.18, 0.78, 0.17, 0.34, GREEN_LIGHT),
              (0.18, 0.80, 0.17, 0.34, GREEN_LIGHT), (0.0, 0.62, 0.20, 0.40, mix(GREEN_LIGHT, GREEN_DARK, 0.4))]
    for dx, dy, rx, ry, col in leaves:
        o.a.ellipse(base[0] + dx * 0.9, base[1] + dy * 0.55, rx, ry, rgba(col), rgba(OUTLINE_SOFT(col)), 1.8)
    return o.save("Furniture_plant")


def furniture_shelf(rot):
    o = Obj(*((2, 1) if rot == 0 else (1, 2)), 1.35, rot)
    o.shadow()
    wood = (198, 142, 104)
    L, W = o.L, o.W
    o.box(0, 0, L, W, 0, 1.3, wood)
    fv = o.face_v(0, W)
    jar_cols = [(244, 150, 160), (255, 214, 110), (150, 210, 160), (160, 190, 244), (222, 170, 232)]
    for t in range(3):
        h0, h1 = 0.1 + t * 0.4, 0.4 + t * 0.4
        q = [o.pt(0.08, fv, h0), o.pt(L - 0.08, fv, h0), o.pt(L - 0.08, fv, h1), o.pt(0.08, fv, h1)]
        o.a.poly(q, rgba(shade(wood, 0.56)), rgba(shade(wood, 0.4)), 1.6)
        n = int((L - 0.2) / 0.28)
        for i in range(n):
            a = 0.16 + i * 0.28
            col = jar_cols[(i + t) % len(jar_cols)]
            p0, p1 = o.pt(a, fv, h0 + 0.02), o.pt(a + 0.2, fv, h0 + 0.02 + 0.2)
            o.a.rrect(min(p0[0], p1[0]), min(p0[1], p1[1]), max(p0[0], p1[0]), max(p0[1], p1[1]), 0.04, rgba(col), rgba(OUTLINE_SOFT(col)), 1.6)
    return o.save("Furniture_shelf")


# ---------- người, bóng, đĩa, xu, bóng thoại ----------
def soft_shadow(w=0.5, h=0.17):
    a = Art((-w / 2, -h / 2, w / 2, h / 2))
    a.ellipse(0, 0, w / 2 - 0.005, h / 2 - 0.005, (40, 30, 20, 70))
    return a.save("Shadow")


def dish():
    w, h = 0.40, 0.24
    a = Art((-w / 2, -h / 2, w / 2, h / 2))
    a.ellipse(0, 0, w / 2 - 0.01, h / 2 - 0.01, rgba((250, 250, 248)), rgba((170, 170, 176)), 2.0)
    a.ellipse(0, 0.0, w / 2 - 0.06, h / 2 - 0.04, rgba((255, 243, 214)), rgba((226, 200, 150)), 1.4)
    for dx, col in ((-0.07, (242, 160, 100)), (0.02, (255, 255, 255)), (0.09, (118, 180, 120))):
        a.ellipse(dx, 0.0, 0.035, 0.03, rgba(col), rgba(OUTLINE_SOFT(col)), 1.2)
    return a.save("Dish")


def coin():
    d = 0.2
    a = Art((-d / 2, -d / 2, d / 2, d / 2))
    gold = (250, 200, 70)
    a.ellipse(0, 0, d / 2 - 0.005, d / 2 - 0.005, rgba(gold), rgba(shade(gold, 0.6)), 2.0)
    a.ellipse(0, 0, d / 2 - 0.04, d / 2 - 0.04, None, rgba(shade(gold, 0.8)), 1.6)
    return a.save("Coin")


def bubble():
    w, h = 0.5, 0.34
    tail = 0.07
    a = Art((-w / 2, -h / 2 - tail, w / 2, h / 2))
    a.rrect(-w / 2 + 0.01, -h / 2 + 0.01, w / 2 - 0.01, h / 2 - 0.01, 0.07, (255, 255, 255, 245), (120, 120, 140, 255), 2.0)
    a.poly([(-0.05, -h / 2 + 0.01), (0.05, -h / 2 + 0.01), (0, -h / 2 - tail + 0.005)], (255, 255, 255, 245))
    a.line([(-0.05, -h / 2 + 0.01), (0, -h / 2 - tail + 0.005), (0.05, -h / 2 + 0.01)], (120, 120, 140, 255), 2.0)
    a.line([(-0.045, -h / 2 + 0.012), (0.045, -h / 2 + 0.012)], (255, 255, 255, 255), 3.0)
    return a.save("StatusBubble")


# ---------- khu ngoài trời ----------
def tree(name, col, size=1.5):
    ph = size * 1.4
    a = Art((-size / 2, 0, size / 2, ph))
    a.ellipse(0.0, 0.09, size * 0.28, size * 0.06, (40, 70, 40, 60))                       # bóng
    tw = size * 0.14
    a.rrect(-tw / 2, 0.08, tw / 2, size * 0.5, 0.01, rgba(WOOD_DARK), rgba(shade(WOOD_DARK, 0.6)), 2.0)
    cy = size * 0.9
    blobs = ((-0.2, -0.08, 0.28), (0.2, -0.08, 0.28), (0.0, 0.14, 0.32))
    for dx, dy, r in blobs:
        a.ellipse(dx * size, cy + dy * size, r * size, r * size, rgba(col), rgba(OUTLINE_SOFT(col)), 2.2)
    for dx, dy, r in blobs:
        a.ellipse(dx * size, cy + dy * size, r * size * 0.97, r * size * 0.97, rgba(col))   # xoá viền chồng nhau
    a.ellipse(-0.1 * size, cy + 0.2 * size, 0.14 * size, 0.09 * size, rgba(mix(col, (255, 255, 255), 0.22)))
    return a.save("Tree" + name)


def blossom_bush(name, col, size, dense):
    a = Art((-size / 2, 0, size / 2, size * 0.9))
    a.ellipse(0, 0.06, size * 0.44, size * 0.05, (40, 70, 40, 60))
    leaf = GREEN_DARK
    a.ellipse(0, size * 0.36, size * 0.44, size * 0.28, rgba(leaf), rgba(OUTLINE_SOFT(leaf)), 2.0)
    n = 9 if dense else 4
    for i in range(n):
        t = i / n * 2 * math.pi + 0.4
        bx = math.cos(t) * size * 0.28 * (0.5 + 0.5 * ((i * 7) % 3) / 2)
        by = size * 0.42 + math.sin(t) * size * 0.2
        r = size * (0.12 if dense else 0.09)
        a.ellipse(bx, by, r, r, rgba(col), rgba(OUTLINE_SOFT(col)), 1.8)
        a.ellipse(bx, by, r * 0.35, r * 0.35, rgba(mix(col, (255, 255, 255), 0.6)))
    return a.save(name)


def garden_bed(w=2.4, h=0.6):
    a = Art((-w / 2, -h / 2, w / 2, h / 2))
    soil = (218, 160, 106)
    a.rrect(-w / 2 + 0.01, -h / 2 + 0.01, w / 2 - 0.01, h / 2 - 0.01, 0.0, rgba(soil), rgba(shade(soil, 0.62)), 2.2)
    for i in range(3):
        y = -h / 2 + 0.12 + i * 0.18
        a.line([(-w / 2 + 0.1, y), (w / 2 - 0.1, y)], rgba(shade(soil, 0.86)), 2.0)
    for i in range(6):
        x = -w / 2 + 0.25 + i * (w - 0.5) / 5
        for sx in (-1, 1):
            a.ellipse(x + sx * 0.05, 0.0, 0.05, 0.08, rgba(GREEN_LIGHT), rgba(OUTLINE_SOFT(GREEN_LIGHT)), 1.4)
    return a.save("GardenBed")


def sand_path(name, w, h):
    a = Art((-w / 2, -h / 2, w / 2, h / 2))
    sand = (240, 216, 150)
    a.poly([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], rgba(sand), rgba(shade(sand, 0.78)), 2.2)
    for i in range(10):
        x = -w / 2 + 0.1 + ((i * 37) % 100) / 100 * (w - 0.2)
        y = -h / 2 + 0.1 + ((i * 61) % 100) / 100 * (h - 0.2)
        a.ellipse(x, y, 0.022, 0.015, rgba(shade(sand, 0.86)))
    return a.save(name)


def fence(w=11.5, h=0.56, posts=8, first=0.15, step=1.6):
    a = Art((0, 0, w, h))
    white = (186, 140, 98)
    ol = rgba((112, 80, 58))
    for y in (0.18, 0.40):
        a.poly([(0, y), (w, y), (w, y + 0.09), (0, y + 0.09)], rgba(white), ol, 2.0)
    for i in range(posts):
        x = first + i * step
        a.poly([(x - 0.05, 0.0), (x + 0.05, 0.0), (x + 0.05, 0.5), (x, 0.56), (x - 0.05, 0.5)], rgba(white), ol, 2.0)
    return a.save("Fence")


def square():
    # Hình vuông trắng cho mặt phẳng tạm (bóng ô đặt nội thất, món chưa có hình riêng): viền trong suốt 1 px để mép khử răng cưa khi bị xiên.
    img = Image.new("RGBA", (64, 64), (255, 255, 255, 0))
    ImageDraw.Draw(img).rectangle([1, 1, 62, 62], fill=(255, 255, 255, 255))
    os.makedirs(OUT, exist_ok=True)
    fname = "Square_PH_64x64.png"
    img.save(os.path.join(OUT, fname), optimize=True)
    return fname


def main():
    # xoá ảnh cũ (tên có kích thước nên đổi cỡ sẽ đẻ file mới); .meta của file xoá do Unity dọn khi nhập
    for f in os.listdir(OUT) if os.path.isdir(OUT) else []:
        if f.endswith('.png') and '_PH_' in f and not f.startswith('Cat_'):   # Cat_* do tools/gen_cats.py sinh
            os.remove(os.path.join(OUT, f))
    made = [floor_surface(), floor_edge_front(), floor_edge_left(), build_grid(), wall_back(), wall_left(), door(), door_mat()]
    for rot in (0, 1):
        made += [furniture_table(rot), furniture_kitchen(rot), furniture_cashier(rot), furniture_plant(rot), furniture_shelf(rot)]
    made += [square(), soft_shadow(), dish(), coin(), bubble()]
    made += [tree("Dark", (136, 176, 84)), tree("Light", (186, 204, 104))]
    for nm, col in (("Pink", PINK), ("Violet", VIOLET), ("Blue", BLUE)):
        made += [blossom_bush("Flower" + nm, col, 0.62, False), blossom_bush("Bush" + nm, col, 0.95, True)]
    made += [garden_bed(), sand_path("Path", 1.3, 1.8), sand_path("DoorPath", 1.6, 0.7), fence()]
    total = 0
    for f in made:
        s = os.path.getsize(os.path.join(OUT, f))
        total += s
        print(f"{f}  {s // 1024} KB")
    print(f"{len(made)} files, {total // 1024} KB")


if __name__ == "__main__":
    sys.exit(main())
