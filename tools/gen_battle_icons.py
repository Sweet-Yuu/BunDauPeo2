"""Vẽ icon tạm (_PH) 128x128 cho màn trận cờ: hiệu ứng của chiêu, trạng thái trên quân, nút Nhập thành, Auto và ổ khoá.
Dùng lại bút vẽ của gen_battle_art.py.

Chạy:  python tools/gen_battle_icons.py <thư mục ra>    (cần Pillow)
"""
import os, sys
from gen_battle_art import Pen, up_arrow, shield, INK, WHITE, GOLD, ORANGE, RED, BLUE, GREEN, PURPLE, GREY

TEAL = (64, 190, 190, 255)


def right_arrow(p, x, y, r, col): p.poly([(x+r, y), (x, y-r), (x, y-r*.4), (x-r, y-r*.4), (x-r, y+r*.4), (x, y+r*.4), (x, y+r)], col, 5)
def left_arrow(p, x, y, r, col): p.poly([(x-r, y), (x, y-r), (x, y-r*.4), (x+r, y-r*.4), (x+r, y+r*.4), (x, y+r*.4), (x, y+r)], col, 5)


def damage(p): p.star(64, 64, 56, RED, 8, .55); p.star(64, 64, 24, GOLD, 8, .6, -90, 0)
def heal(p): p.cross(64, 64, 50, GREEN)
def attack_up(p):
    p.poly([(20, 92), (72, 24), (90, 12), (86, 34), (34, 104)], GREY, 5)
    p.line([(16, 74), (50, 104)], INK, 14); p.line([(26, 104), (14, 116)], INK, 12)
    up_arrow(p, 96, 88, 25, ORANGE)
def guard_up(p): shield(p, 64, 62, 46, BLUE); p.line([(42, 44), (42, 66)], WHITE, 8)
def curse(p):
    shield(p, 64, 62, 46, PURPLE)
    p.line([(70, 12), (54, 44), (76, 62), (56, 112)], INK, 10)
def crit_up(p):
    p.circ(64, 64, 44, WHITE, 6); p.circ(64, 64, 34, RED, 4); p.circ(64, 64, 18, WHITE, 4); p.circ(64, 64, 6, INK, 0)
    for a, b in (((64, 6), (64, 28)), ((64, 100), (64, 122)), ((6, 64), (28, 64)), ((100, 64), (122, 64))): p.line([a, b], INK, 8)
def stun(p):
    p.arc(64, 70, 44, 20, 340, WHITE, 7)
    p.star(64, 30, 26, GOLD); p.star(26, 84, 21, GOLD); p.star(102, 84, 21, GOLD)
def cooldown(p):
    p.circ(56, 60, 46, WHITE, 8); p.line([(56, 60), (56, 32)], INK, 8); p.line([(56, 60), (74, 68)], INK, 8)
    p.poly([(98, 122), (74, 94), (88, 94), (88, 70), (108, 70), (108, 94), (122, 94)], TEAL, 5)
def move(p): right_arrow(p, 66, 64, 50, BLUE)
def double_move(p): right_arrow(p, 42, 64, 36, BLUE); right_arrow(p, 84, 64, 36, BLUE)
def extra_move(p): right_arrow(p, 50, 72, 44, BLUE); p.cross(98, 30, 24, GOLD)
def castle(p):
    # Tháp ở giữa hai mũi tên đổi chỗ.
    p.poly([(40, 82), (44, 50), (36, 44), (36, 22), (50, 22), (50, 32), (58, 32), (58, 22), (70, 22), (70, 32), (78, 32), (78, 22), (92, 22), (92, 44), (84, 50), (88, 82)], GREY, 5)
    left_arrow(p, 32, 104, 19, ORANGE); right_arrow(p, 96, 104, 19, BLUE)
def auto(p):
    p.arc(64, 64, 42, 200, 340, WHITE, 11); p.arc(64, 64, 42, 20, 160, WHITE, 11)
    p.poly([(118, 40), (90, 62), (86, 30)], WHITE, 5); p.poly([(10, 88), (38, 66), (42, 98)], WHITE, 5)

def lock(p): p.arc(64, 50, 26, 180, 360, GREY, 11); p.poly([(24, 54), (104, 54), (104, 116), (24, 116)], GREY, 7); p.circ(64, 80, 8, INK, 0); p.line([(64, 82), (64, 98)], INK, 8)


ICONS = {'Damage': damage, 'Heal': heal, 'AttackUp': attack_up, 'GuardUp': guard_up, 'Curse': curse, 'CritUp': crit_up, 'Stun': stun,
         'Cooldown': cooldown, 'Move': move, 'DoubleMove': double_move, 'ExtraMove': extra_move, 'Castle': castle, 'Auto': auto, 'Lock': lock}

def dashed_frame():
    # Khung nét đứt màu trắng, viền 16 px: Image kiểu Tiled lặp phần giữa mỗi cạnh. Tô màu bằng Image.
    from PIL import Image, ImageDraw
    img = Image.new('RGBA', (64, 64), (255, 255, 255, 0)); d = ImageDraw.Draw(img)
    for a, b in ((0, 11), (20, 43), (52, 63)):
        for box in ((a, 0, b, 5), (a, 58, b, 63), (0, a, 5, b), (58, a, 63, b)): d.rectangle(box, fill=(255, 255, 255, 255))
    return img


if __name__ == '__main__':
    dst = sys.argv[1]; os.makedirs(dst, exist_ok=True)
    for name, draw in ICONS.items():
        p = Pen(128); draw(p); p.out().save(f'{dst}/Ico_{name}_PH_128x128.png', optimize=True)
    dashed_frame().save(f'{dst}/Frame_Dashed_PH_64x64.png', optimize=True)
    print(len(ICONS), 'icon')
