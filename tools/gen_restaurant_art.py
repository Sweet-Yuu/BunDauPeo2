#!/usr/bin/env python3
"""Sinh hình tạm (_PH) cho thế giới quán: sàn, tường, lưới Build, nội thất, người, khu vườn.

Chạy:  python tools/gen_restaurant_art.py            (cần Pillow: pip install pillow)
Xuất:  Assets/_Project/Art/new/Restaurant/*.png  (192 px = 1 đơn vị thế giới)
Sau khi chạy, mở Unity để nhập ảnh (AssetPostprocessor RestaurantArtImporter đặt import settings), rồi Tools ▸ Rebuild Restaurant Scene.

Vẽ vector khử răng cưa (supersample 4×). Hình học khớp GridMath (sàn chữ nhật nghiêng): CellToWorld(c, r) = (c − 0,26·r, −0,153·c − 0,585·r).
Quy ước đặt hình (FurnitureWorldView/RestaurantSceneBuilder đọc theo): sprite nội thất rộng đúng hộp bao dấu chân (fw + fh·0,26),
đáy sprite = đáy hộp bao dấu chân, phần cao hơn là chiều cao món. Pivot luôn là giữa ảnh.
"""
import math
import os
import sys

from PIL import Image, ImageDraw

PPU = 192          # px / đơn vị thế giới; camera mặc định ~164 px/đơn vị ở 1080p nên đủ nét
SS = 4             # supersample
CELL_W, TILT, SHEAR_X, DROP = 1.0, 0.153, 0.26, 0.585   # = GridMath.CellWidth/TiltY/RowShearX/RowDropY (user chốt 2026-12-09)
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
    return (c * CELL_W - r * SHEAR_X, -c * TILT - r * DROP + h)


# ---------- sàn, mép, lưới, tường, phòng bếp, cổng (sàn chữ nhật nghiêng, spec Thiết kế lại quán 5.6) ----------
WALL_H = 1.05      # cao tường ngoài (sau + trái)
LOW_H = 0.47       # tường ngăn phòng bếp ≈ 45% tường ngoài
WALL_T = 0.12      # dày tường (đơn vị ô); builder đọc cùng số này (RestaurantSceneBuilder.WallThickness)
EDGE_E = 0.10      # dày mép sàn (builder: RestaurantSceneBuilder.FloorEdge phải bằng số này)
GATE = (3, 5)      # cổng ở tường sau: c ∈ [3, 5)
KITCHEN = (3, 6)   # phòng bếp NGOÀI sàn, nhô ra trái: c ∈ [−3, 0), r ∈ [0, 6) (cột âm)
YARD_D = 2         # sân chữ L sâu D (= FurnitureLayout.YardDepth)
KDOOR = (2, 4)     # cửa bếp ở tường trái sàn chính (c = 0): r ∈ [2, 4)
SIDE_DOOR = (7, 9)  # cửa hông cảnh ở tường trái: r ∈ [7, 9), thủng tường, cao DOOR_H
DOOR_H = 0.8
LOBBY = ((3, 0), (4, 0), (3, 1), (4, 1), (0, 2), (0, 3))   # = RestaurantConfig.DoorLobby mặc định (chỉ để tô lưới Build)
FLOOR_CREAM = (224, 227, 197)
FLOOR_TILE_LINE = (205, 209, 176)
KITCHEN_FLOOR = (205, 226, 222)
KITCHEN_LINE = (170, 200, 196)
GRASS = (170, 204, 120)
GRASS_LINE = (146, 184, 98)
PLANK = (203, 184, 152)
PLANK_SEAM = (160, 141, 112)
CAP = (206, 196, 190)
OUT_WALL = (112, 88, 68)


def bounds(pts):
    xs = [q[0] for q in pts]
    ys = [q[1] for q in pts]
    return (min(xs), min(ys), max(xs), max(ys))


def region_floor(name, c0, r0, c1, r1, base, line, outline=None, n_tone=2):
    """Mặt sàn hình chữ nhật ô [c0,c1)×[r0,r1); bbox = hộp bao dấu chân (GridMath.FootprintBounds)."""
    a = Art(bounds([P(c0, r0), P(c1, r0), P(c1, r1), P(c0, r1)]))
    a.poly([P(c0, r0), P(c1, r0), P(c1, r1), P(c0, r1)], rgba(base))
    for c in range(c0, c1):
        for r in range(r0, r1):
            k = ((c * 7 + r * 13) % 5) - n_tone
            tone = tuple(max(0, min(255, v + k + (2 if (c + r) % 2 else 0))) for v in base)
            a.poly([P(c, r), P(c + 1, r), P(c + 1, r + 1), P(c, r + 1)], rgba(tone))
    for c in range(c0, c1 + 1):
        a.line([P(c, r0), P(c, r1)], rgba(line), 1.5)
    for r in range(r0, r1 + 1):
        a.line([P(c0, r), P(c1, r)], rgba(line), 1.5)
    if outline:
        a.poly([P(c0, r0), P(c1, r0), P(c1, r1), P(c0, r1)], None, rgba(outline), 2.4)
    return a.save(name)


def _shadow_band(a, p0, p1, along, depth, alpha, color=(70, 60, 40), steps=24):
    """Dải bóng mờ dần từ cạnh p0→p1 lùi theo `along` (độ dài depth). ImageDraw không trộn alpha trên ảnh RGBA nên vẽ mặt nạ L rồi alpha_composite."""
    mask = Image.new("L", a.img.size, 0)
    d = ImageDraw.Draw(mask)
    for i in range(steps):
        k = depth * (steps - i) / steps
        q = [p0, p1, (p1[0] + along[0] * k, p1[1] + along[1] * k), (p0[0] + along[0] * k, p0[1] + along[1] * k)]
        d.polygon([a.px(*pt) for pt in q], fill=int(alpha * (i + 1) / steps))
    layer = Image.new("RGBA", a.img.size, color + (0,))
    layer.putalpha(mask)
    a.img.alpha_composite(layer)


def floor_surface(n=FLOOR_N):
    a = Art((-n * SHEAR_X, -n * (TILT + DROP), n * CELL_W, 0))
    a.poly([P(0, 0), P(n, 0), P(n, n), P(0, n)], rgba(FLOOR_CREAM))
    for c in range(n):
        for r in range(n):
            k = ((c * 7 + r * 13) % 5) - 2
            tone = tuple(max(0, min(255, v + k + (2 if (c + r) % 2 else 0))) for v in FLOOR_CREAM)
            a.poly([P(c, r), P(c + 1, r), P(c + 1, r + 1), P(c, r + 1)], rgba(tone))
    for i in range(n + 1):
        a.line([P(i, 0), P(i, n)], rgba(FLOOR_TILE_LINE), 1.5)
        a.line([P(0, i), P(n, i)], rgba(FLOOR_TILE_LINE), 1.5)
    _shadow_band(a, P(0, 0), P(n, 0), (SHEAR_X * -1, -DROP), 0.9, 80)     # tường sau: dải theo +r (RAxis)
    _shadow_band(a, P(0, 0), P(0, n), (CELL_W, -TILT), 0.6, 70)           # tường trái: dải theo +c (CAxis)
    a.poly([P(0, 0), P(n, 0), P(n, n), P(0, n)], None, rgba(OUT_WALL), 2.4)
    return a.save("FloorSurface")


# ---------- ô lát (sàn lớn dần theo cấp người chơi, user chốt 2026-12-09): mỗi ô một ảnh, builder đặt đủ ô tới cỡ tối đa, RestaurantFloorView bật phần đã mở ----------
def _cell_poly(inflate):
    return [P(-inflate, -inflate), P(1 + inflate, -inflate), P(1 + inflate, 1 + inflate), P(-inflate, 1 + inflate)]


def floor_tile(name, base, line, shadow_back=False, shadow_left=False, k=0):
    """Một ô sàn (hộp bao = ô phình 0,03 mỗi phía để các ô liền nhau không hở đường nối); viền lưới ở cạnh ô, bóng tường ở hàng 0 / cột 0."""
    a = Art(bounds(_cell_poly(0.03)))
    tone = tuple(max(0, min(255, v + k)) for v in base)
    a.poly(_cell_poly(0.03), rgba(tone))
    a.line([P(0, 0), P(1, 0)], rgba(line), 1.5)
    a.line([P(0, 0), P(0, 1)], rgba(line), 1.5)
    if shadow_back:
        _shadow_band(a, P(0, 0), P(1, 0), (SHEAR_X * -1, -DROP), 0.9, 80)
    if shadow_left:
        _shadow_band(a, P(0, 0), P(0, 1), (CELL_W, -TILT), 0.6, 70)
    return a.save(name)


def grid_tile(name, color):
    a = Art(bounds(_cell_poly(0)))
    inset = 0.03
    q = [P(inset, inset), P(1 - inset, inset), P(1 - inset, 1 - inset), P(inset, 1 - inset)]
    a.poly(q, color, (96, 64, 28, 150), 1.6)
    return a.save(name)


def dirt():
    img = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([4, 4, 60, 28], fill=(110, 84, 54, 120))
    d.ellipse([16, 9, 46, 22], fill=(90, 66, 40, 150))
    os.makedirs(OUT, exist_ok=True)
    fname = "Dirt_PH_64x32.png"
    img.save(os.path.join(OUT, fname), optimize=True)
    return fname


def vacuum_robot():
    img = Image.new("RGBA", (48, 48), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([3, 3, 45, 45], fill=(205, 210, 220, 255), outline=(90, 96, 110, 255), width=3)
    d.ellipse([15, 15, 33, 33], fill=(120, 190, 150, 255), outline=(90, 96, 110, 255), width=2)
    os.makedirs(OUT, exist_ok=True)
    fname = "VacuumRobot_PH_48x48.png"
    img.save(os.path.join(OUT, fname), optimize=True)
    return fname


def zone_of(c, r, n=FLOOR_N, d=YARD_D):
    """Khớp FurnitureLayout.ZoneOf."""
    if (c, r) in LOBBY:
        return "entrance"
    if -KITCHEN[0] <= c < 0 and 0 <= r < KITCHEN[1]:
        return "kitchen"
    if 0 <= c < n and 0 <= r < n:
        return "main"
    if n <= r < n + d and 0 <= c < n + d:
        return "yard"
    if n <= c < n + d and 0 <= r < n:
        return "yard"
    return None


def kitchen_floor():
    return region_floor("KitchenFloor", -KITCHEN[0], 0, 0, KITCHEN[1], KITCHEN_FLOOR, KITCHEN_LINE, OUT_WALL)


def yard_left(n=FLOOR_N, d=YARD_D):
    """Mảng vườn ngoài tường trái, dưới phòng bếp, cạnh cửa hông: c ∈ [−3, 0), r ∈ [6, n + d) (ngoài lưới đặt đồ)."""
    return region_floor("YardLeft", -KITCHEN[0], KITCHEN[1], 0, n + d, GRASS, GRASS_LINE)


def side_path():
    """Lối cát từ cửa hông ra vườn trái, bám lưới: c ∈ [−2, 0), r ∈ [7, 9) (đúng bề rộng cửa)."""
    return region_floor("SidePath", -2, 7, 0, 9, (236, 214, 150), (216, 192, 128))


def yard(n=FLOOR_N, d=YARD_D):
    """Sân chữ L ngoài sàn: dải dưới và dải phải, hai ảnh cỏ."""
    return [region_floor("YardBottom", 0, n, n + d, n + d, GRASS, GRASS_LINE),
            region_floor("YardRight", n, 0, n + d, n, GRASS, GRASS_LINE)]


def restaurant_bounds(n=FLOOR_N, d=YARD_D):
    pts = [P(-KITCHEN[0], 0), P(-KITCHEN[0], KITCHEN[1]), P(0, KITCHEN[1]), P(0, 0), P(n + d, 0), P(0, n + d), P(n + d, n + d)]
    return bounds(pts)


def build_grid(n=FLOOR_N, d=YARD_D):
    """Lưới ô của chế độ Xây dựng theo vùng: bếp cam nhạt, sân xanh lục nhạt, lối vào đỏ nhạt, sàn chính trắng. Hộp bao = GridMath.RestaurantBoundsFor."""
    a = Art(restaurant_bounds(n, d))
    inset = 0.03
    tint = {"main": (255, 255, 255, 70), "kitchen": (255, 190, 110, 120), "yard": (150, 230, 130, 90), "entrance": (255, 110, 110, 120)}
    for c in range(-KITCHEN[0], n + d):
        for r in range(0, n + d):
            z = zone_of(c, r, n, d)
            if z is None:
                continue
            q = [P(c + inset, r + inset), P(c + 1 - inset, r + inset), P(c + 1 - inset, r + 1 - inset), P(c + inset, r + 1 - inset)]
            a.poly(q, tint[z], (96, 64, 28, 150), 1.6)
    return a.save("BuildGrid")


def wall(name, p0, p1, back, hgt, t, base, cap_end=True, cap_start=True):
    """Tường đứng dọc đoạn đáy p0→p1 (thế giới); `back` = vector đơn vị phía sau tường (lùi t theo đó là độ dày). Mặt trong ván đứng, nắp, đầu tường ở p1.
    bbox = hộp bao của mọi điểm (builder: WallBottomLeft tính cùng công thức: x nhỏ nhất, y đáy thấp nhất của p0/p1)."""
    off = (back[0] * t, back[1] * t)
    up = (0.0, hgt)
    pts = [p0, p1, (p0[0] + up[0], p0[1] + hgt), (p1[0], p1[1] + hgt)]
    pts += [(q[0] + off[0], q[1] + off[1]) for q in pts]
    box = bounds(pts)
    a = Art((box[0], min(p0[1], p1[1]), box[2], box[3]))
    top0, top1 = (p0[0], p0[1] + hgt), (p1[0], p1[1] + hgt)
    a.poly([p0, p1, top1, top0], rgba(base))
    length = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
    k = max(1, round(length / 0.5))
    for i in range(k):
        f0, f1 = i / k, (i + 1) / k
        q0 = (p0[0] + (p1[0] - p0[0]) * f0, p0[1] + (p1[1] - p0[1]) * f0)
        q1 = (p0[0] + (p1[0] - p0[0]) * f1, p0[1] + (p1[1] - p0[1]) * f1)
        if i % 2:
            a.poly([q0, q1, (q1[0], q1[1] + hgt), (q0[0], q0[1] + hgt)], rgba(shade(base, 0.965)))
        if i:
            a.line([(q0[0], q0[1] + 0.1), (q0[0], q0[1] + hgt)], rgba(PLANK_SEAM), 1.6)
    # bóng dưới nắp, chân tường
    a.poly([(p0[0], p0[1] + hgt - 0.1), (p1[0], p1[1] + hgt - 0.1), top1, top0], rgba(shade(base, 0.93)))
    a.poly([p0, p1, (p1[0], p1[1] + 0.1), (p0[0], p0[1] + 0.1)], rgba(shade(base, 0.84)))
    a.line([(p0[0], p0[1] + 0.1), (p1[0], p1[1] + 0.1)], rgba(PLANK_SEAM), 1.8)
    # đầu tường ở p1 (quay về phía người xem) và nắp
    if cap_end:   # góc nối với tường khác thì bỏ đầu tường (không lộ mặt cắt)
        a.poly([p1, (p1[0] + off[0], p1[1] + off[1]), (p1[0] + off[0], p1[1] + off[1] + hgt), top1], rgba(shade(CAP, 0.9)), rgba(OUT_WALL), 2.0)
    # nắp: tô không viền rồi kẻ hai cạnh dài; cạnh đầu chỉ kẻ ở đầu tường thật (đoạn nối tiếp nhau liền một dải nắp, không có vạch ngang)
    a.poly([top0, top1, (top1[0] + off[0], top1[1] + off[1]), (top0[0] + off[0], top0[1] + off[1])], rgba(CAP))
    a.line([(top0[0] + off[0], top0[1] + off[1]), (top1[0] + off[0], top1[1] + off[1])], rgba(OUT_WALL), 2.0)
    if cap_start:
        a.line([top0, (top0[0] + off[0], top0[1] + off[1])], rgba(OUT_WALL), 2.0)
    a.line([top0, top1], rgba(OUT_WALL), 2.2)
    a.line([p0, p1], rgba(OUT_WALL), 2.2)
    return a.save(name)


def wall_back_pieces(n=FLOOR_N):
    """Tường sau kéo qua phòng bếp, chia hai đoạn quanh cổng: c ∈ [−3, 3) và [5, n)."""
    back = (SHEAR_X, DROP)    # phía sau = −RAxis
    # Phần phải cổng là các đoạn một ô (WallBackSeg) + đầu tường (WallBackCap) do RestaurantFloorView bật theo N: tường phủ đúng chiều dài sàn đã mở.
    return [wall("WallBackLeft", P(-KITCHEN[0], 0), P(GATE[0], 0), back, WALL_H, WALL_T, PLANK),
            wall("WallBackSeg", P(0, 0), P(1, 0), back, WALL_H, WALL_T, PLANK, cap_end=False, cap_start=False),
            wall("WallBackCap", P(-0.06, 0), P(0, 0), back, WALL_H, WALL_T, PLANK, cap_end=True, cap_start=False)]


def wall_left(n=FLOOR_N):
    """Tường trái sàn chính dưới phòng bếp (c = 0): đoạn trên r ∈ [6, 7) (nối góc bếp), đoạn dưới r ∈ [9, n), thanh ngang trên cửa; giữa r ∈ [7, 9) là lỗ cửa hông."""
    behind = (-CELL_W, TILT)
    base = shade(PLANK, 0.97)
    r0, r1 = SIDE_DOOR
    # Đoạn r ∈ [6, 7) nối tiếp tường thấp của bếp (cùng độ cao, cùng dải nắp): tường cao ở đây sẽ nhô lên trên góc bếp như một mẩu lạ.
    # Đoạn dưới cửa là các đoạn một ô (WallLeftSeg) + đầu tường (WallLeftCap) bật theo N.
    return [wall("WallLeftSeg", P(0, 0), P(0, 1), behind, WALL_H, WALL_T, base, cap_end=False, cap_start=False),
            wall("WallLeftCap", P(0, -0.06), P(0, 0), behind, WALL_H, WALL_T, base, cap_end=True, cap_start=False),
            wall("WallLeftTop", P(0, KITCHEN[1]), P(0, r0), behind, LOW_H, WALL_T, (214, 205, 184), cap_end=False, cap_start=False),
            wall("WallLeftLintel", P(0, r0, DOOR_H), P(0, r1, DOOR_H), behind, WALL_H - DOOR_H, WALL_T, base, cap_end=False)]


def kitchen_wall_pieces():
    """Tường phòng bếp: trái cao (c = −3), dưới thấp (r = 6), tường trái sàn chính thấp c = 0 chia từng ô (thứ tự vẽ theo người đi qua) hở cửa r ∈ [2, 4). Mọi tường dày WALL_T."""
    kc, kr = KITCHEN
    base = (214, 205, 184)
    behind = (-CELL_W, TILT)
    out = [wall("WallKitchenLeft", P(-kc, 0), P(-kc, kr), behind, WALL_H, WALL_T, shade(PLANK, 0.97)),
           wall("WallKitchenBottom", P(-kc, kr), P(0, kr), (SHEAR_X, DROP), LOW_H, WALL_T, base)]
    for r in (0, 1, 4, 5):   # chỉ đoạn sát cửa (r = 1, 4) có đầu tường; đoạn nối góc/đoạn nối nhau không
        out.append(wall(f"WallKitchenRight{r}", P(0, r), P(0, r + 1), behind, LOW_H, WALL_T, base, cap_end=(r == 1), cap_start=(r in (0, 4))))
    return out


def post(a, c, r, w, h0, h1, color):
    """Trụ đứng vuông nhìn từ phía trước, đáy ở ô (c, r)."""
    x, y = P(c, r)
    a.poly([(x - w / 2, y + h0), (x + w / 2, y + h0), (x + w / 2, y + h1), (x - w / 2, y + h1)], rgba(color), rgba(OUTLINE_SOFT(color)), 2.0)


def gate():
    """Cổng gỗ ở tường sau: hai trụ + xà ngang trên c ∈ [3, 5), biển trống ở giữa (chỗ viết tên quán sau)."""
    c0, c1 = GATE
    hgt = 1.45
    box = bounds([P(c0 - 0.15, 0), P(c1 + 0.15, 0), P(c0 - 0.15, 0, hgt + 0.3), P(c1 + 0.15, 0, hgt + 0.3)])
    a = Art(box)
    wood, dark = WOOD, WOOD_DARK
    post(a, c0, 0, 0.16, 0.0, hgt, dark)
    post(a, c1, 0, 0.16, 0.0, hgt, dark)
    beam = [P(c0 - 0.1, 0, hgt - 0.16), P(c1 + 0.1, 0, hgt - 0.16), P(c1 + 0.1, 0, hgt), P(c0 - 0.1, 0, hgt)]
    a.poly(beam, rgba(wood), rgba(OUTLINE_SOFT(wood)), 2.0)
    sign = [P(c0 + 0.35, 0, hgt), P(c1 - 0.35, 0, hgt), P(c1 - 0.35, 0, hgt + 0.28), P(c0 + 0.35, 0, hgt + 0.28)]
    a.poly(sign, rgba((246, 226, 170)), rgba(OUTLINE_SOFT(wood)), 2.0)
    return a.save("Gate")


def kitchen_door():
    """Ngưỡng cửa bếp: tấm gỗ phẳng nằm trên sàn dọc c = 0, r ∈ [2, 4) (khung cửa là đầu hai đoạn tường kề)."""
    pts = [P(-0.05, KDOOR[0]), P(0.05, KDOOR[0]), P(0.05, KDOOR[1]), P(-0.05, KDOOR[1])]
    a = Art(bounds(pts))
    a.poly(pts, rgba(shade(WOOD, 1.08)), rgba(OUTLINE_SOFT(WOOD)), 1.4)
    return a.save("KitchenDoor")


def side_door():
    """Cửa hông cảnh: cánh gỗ + khung lấp kín lỗ cửa trên tường trái (c = 0), r ∈ [7, 9), cao DOOR_H; chuông."""
    r0, r1 = SIDE_DOOR
    hgt = DOOR_H
    box = bounds([P(0, r0), P(0, r1), P(0, r0, hgt), P(0, r1, hgt)])
    a = Art(box)
    a.poly([P(0, r0), P(0, r1), P(0, r1, hgt), P(0, r0, hgt)], rgba(WOOD_DARK), rgba(OUT_WALL), 2.2)   # khung
    a.poly([P(0, r0 + 0.1), P(0, r1 - 0.1), P(0, r1 - 0.1, hgt - 0.07), P(0, r0 + 0.1, hgt - 0.07)], rgba(shade(WOOD, 0.95)), rgba(shade(WOOD_DARK, 0.7)), 1.6)   # cánh
    for k in (0.33, 0.66):
        a.line([P(0, r0 + 0.1 + (r1 - r0 - 0.2) * k, 0.0), P(0, r0 + 0.1 + (r1 - r0 - 0.2) * k, hgt - 0.07)], rgba(shade(WOOD_DARK, 0.8)), 1.4)
    bx, by = P(0, r1 - 0.3, 0.36)
    a.ellipse(bx, by, 0.025, 0.03, rgba((240, 206, 110)), rgba(shade((240, 206, 110), 0.6)), 1.2)
    return a.save("SideDoor")


# ---------- nội thất ----------
class Obj:
    """Một món: dấu chân fw×fh ô, cao obj_h; rot 0 = trục dài theo c (mặt dài ở phía trước), rot 1 = trục dài theo r (mặt dài ở bên phải)."""

    def __init__(self, fw, fh, obj_h, rot):
        self.fw, self.fh, self.rot = fw, fh, rot
        # bbox = hộp bao dấu chân (GridMath.FootprintBounds): x từ −fh·0,26 đến fw; đáy = đáy dấu chân; đỉnh = đỉnh dấu chân (y = 0 ở ô (0,0)) + obj_h
        self.a = Art((-fh * SHEAR_X, -(fw * TILT + fh * DROP), fw, obj_h))
        self.L = fw if rot == 0 else fh   # độ dài theo trục dài
        self.W = fh if rot == 0 else fw

    def cr(self, u, v):
        return (u, v) if self.rot == 0 else (v, u)

    def pt(self, u, v, h=0.0):
        c, r = self.cr(u, v)
        return P(c, r, h)

    def face_v(self, v0, v1):
        """v của mặt dài nhìn thấy: rot 0 → mặt trước (+r, v1); rot 1 → mặt phải (+c, v1)."""
        return v1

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
        """Khối chữ nhật theo (u, v); vẽ mặt phải (+c), mặt trước (+r), mặt trên."""
        c0, r0 = self.cr(u0, v0)
        c1, r1 = self.cr(u1, v1)
        if c0 > c1:
            c0, c1 = c1, c0
        if r0 > r1:
            r0, r1 = r1, r0
        ol = rgba(OUTLINE_SOFT(color))
        self.a.poly([P(c1, r0, h0), P(c1, r1, h0), P(c1, r1, h1), P(c1, r0, h1)], rgba(shade(color, 0.7)), ol)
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


def fence(name, a_cell, b_cell, posts):
    """Hàng rào chỉ có trụ (user chốt 2026-12-09, bỏ thanh ngang) dọc đoạn từ ô a_cell tới b_cell (c, r); trụ cách đều, đáy theo đường nghiêng của lưới."""
    h, half = 0.56, 0.07
    p0, p1 = P(*a_cell), P(*b_cell)
    box = bounds([p0, p1])
    a = Art((box[0] - half, box[1], box[2] + half, box[3] + h))
    white = (186, 140, 98)
    ol = rgba((112, 80, 58))
    for i in range(posts):
        f = i / (posts - 1) if posts > 1 else 0
        x, y = p0[0] + (p1[0] - p0[0]) * f, p0[1] + (p1[1] - p0[1]) * f
        a.poly([(x - 0.05, y), (x + 0.05, y), (x + 0.05, y + 0.5), (x, y + h), (x - 0.05, y + 0.5)], rgba(white), ol, 2.0)
    return a.save(name)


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
    made = [kitchen_floor(), gate(), kitchen_door(), side_door(), side_path()]
    made += [floor_tile("FloorTile", FLOOR_CREAM, FLOOR_TILE_LINE), floor_tile("FloorTileBack", FLOOR_CREAM, FLOOR_TILE_LINE, shadow_back=True),
             floor_tile("FloorTileLeft", FLOOR_CREAM, FLOOR_TILE_LINE, shadow_left=True), floor_tile("FloorTileCorner", FLOOR_CREAM, FLOOR_TILE_LINE, True, True),
             floor_tile("GrassTile", GRASS, GRASS_LINE),
             grid_tile("GridMain", (255, 255, 255, 70)), grid_tile("GridKitchen", (255, 190, 110, 120)), grid_tile("GridYard", (150, 230, 130, 90)),
             grid_tile("GridEntrance", (255, 110, 110, 120)), dirt(), vacuum_robot()]
    made += wall_left() + wall_back_pieces() + kitchen_wall_pieces()
    for rot in (0, 1):
        made += [furniture_table(rot), furniture_kitchen(rot), furniture_cashier(rot), furniture_plant(rot), furniture_shelf(rot)]
    made += [square(), soft_shadow(), dish(), coin(), bubble()]
    made += [tree("Dark", (136, 176, 84)), tree("Light", (186, 204, 104))]
    for nm, col in (("Pink", PINK), ("Violet", VIOLET), ("Blue", BLUE)):
        made += [blossom_bush("Flower" + nm, col, 0.62, False), blossom_bush("Bush" + nm, col, 0.95, True)]
    made += [garden_bed(), sand_path("DoorPath", 1.6, 0.7),
             fence("FencePost", (0, 0), (0, 0), 1)]
    total = 0
    for f in made:
        s = os.path.getsize(os.path.join(OUT, f))
        total += s
        print(f"{f}  {s // 1024} KB")
    print(f"{len(made)} files, {total // 1024} KB")


if __name__ == "__main__":
    sys.exit(main())
