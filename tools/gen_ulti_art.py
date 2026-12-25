"""Hình tạm cho cutscene Ulti (vệt tốc độ, tia sáng, sao). Chạy: python tools/gen_ulti_art.py"""
import math, os, random
from PIL import Image, ImageDraw

DST = os.path.join(os.path.dirname(__file__), '..', 'Assets', '_Project', 'Art', 'new', 'Battle', 'Ulti')


def lines():
    # Nối liền hai mép trái phải để chạy vòng không thấy vết nối.
    w, h = 512, 512
    im = Image.new('L', (w, h), 0)
    rng = random.Random(7)
    for _ in range(70):
        y, x, n, t, a = rng.randrange(h), rng.randrange(w), rng.randrange(120, 420), rng.choice((1, 2, 2, 3, 5, 8)), rng.randrange(60, 230)
        layer = Image.new('L', (w, h), 0)
        d = ImageDraw.Draw(layer)
        for shift in (0, -w):
            d.polygon([(x + shift, y), (x + n + shift, y - t / 2), (x + n + shift, y + t / 2)], fill=a)
        im = Image.composite(Image.new('L', (w, h), 255), im, layer)
    return white(im)


def rays():
    s = 1024
    im = Image.new('L', (s, s), 0)
    d = ImageDraw.Draw(im)
    rng = random.Random(3)
    for i in range(22):
        a = (i + rng.uniform(-.25, .25)) * math.tau / 22
        half = rng.uniform(.03, .10)
        d.polygon([(s / 2, s / 2)] + [(s / 2 + math.cos(a + k) * s, s / 2 + math.sin(a + k) * s) for k in (-half, half)], fill=rng.randrange(120, 255))
    return white(im.resize((512, 512), Image.LANCZOS))


def star():
    s = 512
    im = Image.new('RGBA', (s, s), (255, 255, 255, 0))
    p = [(s / 2 + math.sin(i * math.pi / 5) * r, s / 2 - math.cos(i * math.pi / 5) * r) for i in range(10) for r in [(.44 if i % 2 == 0 else .21) * s]]
    d = ImageDraw.Draw(im)
    d.line(p + p[:2], fill=(43, 43, 43, 255), width=44, joint='curve')
    d.polygon(p, fill=(255, 255, 255, 255))
    return im.resize((128, 128), Image.LANCZOS)


def white(alpha):
    im = Image.new('RGBA', alpha.size, (255, 255, 255, 0))
    im.putalpha(alpha)
    return im


os.makedirs(DST, exist_ok=True)
for name, im in (('UltiLines', lines()), ('UltiRays', rays()), ('UltiStar', star())):
    im.save(f'{DST}/{name}_PH_{im.width}x{im.height}.png', optimize=True)
