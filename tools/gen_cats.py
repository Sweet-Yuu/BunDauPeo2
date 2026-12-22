#!/usr/bin/env python3
"""Cắt mèo tạm (_PH) từ ảnh tham khảo Catmart (user cho phép riêng 2026-12-09).

Chạy:  python tools/gen_cats.py    (cần Pillow + scipy)
Đọc:   ReferenceImages/restaurant-layout-catmart-en.webp (1344×757)
Xuất:  Assets/_Project/Art/new/Restaurant/Cat_<Tên>_PH_<w>x<h>.png  (192 px = 1 đơn vị thế giới, cao CAT_H đơn vị)

Cách làm: phóng 4× → nét viền tối làm hàng rào → tô loang từ mép ảnh để ra nền → phần còn lại là mèo
→ mở hình (bỏ mảnh vật dính kèm) → xoá tay vài mảnh lẫn (CLIPS, toạ độ ảnh đã cắt) → thu về cỡ đích.
Ảnh nguồn chỉ ~70 px/mèo nên hơi mềm; đủ làm hình tạm.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as ndi

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
SRC = os.path.join(ROOT, "ReferenceImages", "restaurant-layout-catmart-en.webp")
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Restaurant")
PPU = 192
CAT_H = 0.78   # chiều cao mèo trong thế giới
K = 4          # phóng khi cắt

# tên: (hộp trong ảnh nguồn, số lần closing, ngưỡng tối, bán kính mở, [hình xoá: ("r", x0,y0,x1,y1) hoặc ("above", x0,y0,x1,y1 = đường chéo)])
CATS = {
    "Mush": ((744, 250, 836, 336), 4, 150, 10, [("r", 238, 10, 275, 42)]),
    "Bunny": ((386, 256, 452, 336), 9, 160, 10, [("above", 0, 135, 100, 0), ("r", 0, 0, 120, 28), ("p",), ("r", 0, 0, 30, 235), ("r", 195, 255, 260, 310)]),
    "Cow": ((648, 236, 728, 318), 4, 150, 5, [("g",), ("r", 0, 0, 40, 215), ("r", 0, 0, 56, 62)]),
    "Siamese": ((556, 350, 628, 420), 9, 160, 10, [("r", 0, 0, 40, 130), ("r", 0, 140, 32, 170), ("r", 125, 0, 235, 45), ("r", 95, 245, 140, 270)]),
}


def cut(src, box, it, thr, op, clips):
    c = src.crop(box)
    c = c.resize((c.width * K, c.height * K), Image.LANCZOS)
    lum = np.asarray(c).astype(float).mean(2)
    dark = ndi.binary_closing(lum < thr, structure=np.ones((3, 3)), iterations=it)
    lab, _ = ndi.label(~dark)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    fg = ndi.binary_fill_holes(~np.isin(lab, list(border)))
    core = ndi.binary_erosion(fg, iterations=op)
    l2, n2 = ndi.label(core)
    sz = ndi.sum(core, l2, range(1, n2 + 1))
    core = l2 == (1 + int(np.argmax(sz)))
    fg = ndi.binary_dilation(core, iterations=op + 1) & ndi.binary_dilation(fg, iterations=1)
    m = Image.fromarray((fg * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    m = m.point(lambda v: 0 if v < 90 else (255 if v > 170 else int((v - 90) / 80 * 255)))
    img = c.convert("RGBA")
    img.putalpha(m)
    img = img.crop(img.getchannel("A").getbbox())
    a = np.asarray(img).copy()
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    for cl in clips:
        if cl[0] == "g":  # bỏ pixel xanh lá (rau, dây leo dính kèm)
            r_, g_, b_ = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
            a[(g_ > r_ + 12) & (g_ > b_ + 25), 3] = 0
        elif cl[0] == "p":  # bỏ pixel tím (cà tím dính kèm)
            r_, g_, b_ = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
            a[(b_ > g_ + 28) & (r_ > g_ + 15), 3] = 0
        elif cl[0] == "r":
            a[(xx >= cl[1]) & (yy >= cl[2]) & (xx < cl[3]) & (yy < cl[4]), 3] = 0
        else:  # phía trên đường chéo từ (x0,y0) tới (x1,y1)
            _, x0, y0, x1, y1 = cl
            t = (xx - x0) / (x1 - x0)
            a[(t >= 0) & (t <= 1) & (yy < y0 + (y1 - y0) * t), 3] = 0
    # cắt dư rồi giữ mảnh lớn nhất
    keep = ndi.binary_dilation(a[..., 3] > 128, iterations=2)
    l3, n3 = ndi.label(keep)
    if n3 > 1:
        big = l3 == (1 + int(np.argmax(ndi.sum(keep, l3, range(1, n3 + 1)))))
        a[~ndi.binary_dilation(big, iterations=3), 3] = 0
    img = Image.fromarray(a)
    return img.crop(img.getchannel("A").getbbox())


def main():
    src = Image.open(SRC).convert("RGB")
    os.makedirs(OUT, exist_ok=True)
    for f in os.listdir(OUT):
        if f.startswith("Cat_") and f.endswith(".png"):
            os.remove(os.path.join(OUT, f))
    total = 0
    for name, (box, it, thr, op, clips) in CATS.items():
        img = cut(src, box, it, thr, op, clips)
        h = round(CAT_H * PPU)
        w = max(1, round(img.width * h / img.height))
        img = img.resize((w, h), Image.LANCZOS)
        # chừa 1 px trong suốt quanh ảnh cho mép khử răng cưa
        pad = Image.new("RGBA", (w + 2, h + 2), (0, 0, 0, 0))
        pad.paste(img, (1, 1))
        fname = f"Cat_{name}_PH_{pad.width}x{pad.height}.png"
        path = os.path.join(OUT, fname)
        pad.save(path, optimize=True)
        total += os.path.getsize(path)
        print(fname, os.path.getsize(path) // 1024, "KB")
    print("total", total // 1024, "KB")


if __name__ == "__main__":
    sys.exit(main())
