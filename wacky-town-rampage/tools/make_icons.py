# Builds the Android launcher icons and splash screens from a rendered plush car (transparent PNG).
# python3 tools/make_icons.py car.png android/app/src/main/res
import sys, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

car_path, res = sys.argv[1], sys.argv[2]
car = Image.open(car_path).convert('RGBA')
car = car.crop(car.getbbox())

def felt(w, h, color, seed=1, grain=2):
    rng = np.random.default_rng(seed)
    base = np.array(Image.new('RGB', (1, 1), color).getpixel((0, 0)), dtype=np.float32)
    n = rng.random((h // grain + 1, w // grain + 1)).astype(np.float32)
    n = np.array(Image.fromarray((n * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC).filter(ImageFilter.GaussianBlur(1.2 if grain <= 2 else grain * 0.9)), dtype=np.float32) / 255
    f = 0.9 + n * 0.18
    img = np.clip(base[None, None, :] * f[:, :, None], 0, 255).astype(np.uint8)
    im = Image.fromarray(img, 'RGB').convert('RGBA')
    # a few light fibres
    d = ImageDraw.Draw(im, 'RGBA')
    r = random.Random(seed)
    for _ in range(int(w * h / 5000)):
        x, y = r.random() * w, r.random() * h
        a = r.random() * 6.28; l = 3 + r.random() * 8
        d.line([(x, y), (x + np.cos(a) * l, y + np.sin(a) * l)], fill=(255, 255, 255, 20), width=1)
    im.putalpha(255)
    return im

def dashed_round_rect(d, box, radius, color, width, dash, gap):
    # approximate a dashed rounded rectangle by walking its outline
    x0, y0, x1, y1 = box
    pts = []
    import math
    steps = 400
    def corner(cx, cy, a0):
        for k in range(steps // 4):
            a = a0 + (math.pi / 2) * k / (steps // 4)
            pts.append((cx + math.cos(a) * radius, cy + math.sin(a) * radius))
    corner(x1 - radius, y0 + radius, -math.pi / 2)
    corner(x1 - radius, y1 - radius, 0)
    corner(x0 + radius, y1 - radius, math.pi / 2)
    corner(x0 + radius, y0 + radius, math.pi)
    pts.append(pts[0])
    acc, on = 0.0, True
    for i in range(len(pts) - 1):
        (ax, ay), (bx, by) = pts[i], pts[i + 1]
        seg = ((bx - ax) ** 2 + (by - ay) ** 2) ** 0.5
        if on: d.line([(ax, ay), (bx, by)], fill=color, width=width)
        acc += seg
        if acc > (dash if on else gap): acc = 0; on = not on

def car_on(canvas_size, frac, yoff=0.0):
    W = canvas_size
    c = car.copy()
    s = (W * frac) / max(c.width, c.height)
    c = c.resize((max(1, int(c.width * s)), max(1, int(c.height * s))), Image.LANCZOS)
    layer = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    layer.alpha_composite(c, ((W - c.width) // 2, int((W - c.height) // 2 + yoff * W)))
    return layer

M = 1024
# legacy square icon
bg = felt(M, M, '#7fc8f0', 3)
mask = Image.new('L', (M, M), 0); ImageDraw.Draw(mask).rounded_rectangle([0, 0, M - 1, M - 1], radius=int(M * 0.22), fill=255)
sq = Image.new('RGBA', (M, M), (0, 0, 0, 0)); sq.paste(bg, (0, 0), mask)
d = ImageDraw.Draw(sq)
dashed_round_rect(d, (40, 40, M - 40, M - 40), int(M * 0.19), (255, 246, 224, 235), 10, 30, 22)
sq.alpha_composite(car_on(M, 0.8, 0.02))
# round icon
rmask = Image.new('L', (M, M), 0); ImageDraw.Draw(rmask).ellipse([0, 0, M - 1, M - 1], fill=255)
rd = Image.new('RGBA', (M, M), (0, 0, 0, 0)); rd.paste(bg, (0, 0), rmask)
dr = ImageDraw.Draw(rd)
import math
for k in range(48):
    if k % 2: continue
    a0 = k / 48 * 360; dr.arc([44, 44, M - 44, M - 44], a0, a0 + 360 / 48, fill=(255, 246, 224, 235), width=10)
rd.alpha_composite(car_on(M, 0.74, 0.02))
# adaptive foreground: keep the car inside the middle 62%
fg = car_on(M, 0.6, 0.01)
sizes = {'mdpi': 48, 'hdpi': 72, 'xhdpi': 96, 'xxhdpi': 144, 'xxxhdpi': 192}
for dpi, s in sizes.items():
    sq.resize((s, s), Image.LANCZOS).save(f'{res}/mipmap-{dpi}/ic_launcher.png')
    rd.resize((s, s), Image.LANCZOS).save(f'{res}/mipmap-{dpi}/ic_launcher_round.png')
    f = int(s * 108 / 48)
    fg.resize((f, f), Image.LANCZOS).save(f'{res}/mipmap-{dpi}/ic_launcher_foreground.png')

# splash screens: sky felt, the car and the name
def splash(w, h):
    im = felt(w, h, '#7fc8f0', 7, grain=max(3, w // 300))
    u = min(w, h)
    c = car.copy(); s = (u * 0.62) / max(c.width, c.height)
    c = c.resize((int(c.width * s), int(c.height * s)), Image.LANCZOS)
    im.alpha_composite(c, ((w - c.width) // 2, int(h * 0.42 - c.height / 2)))
    try:
        font = ImageFont.truetype(sys.argv[3], int(u * 0.11)) if len(sys.argv) > 3 else ImageFont.load_default()
    except Exception:
        font = ImageFont.load_default()
    d = ImageDraw.Draw(im)
    text = 'WACKY TOWN RAMPAGE'
    tw = d.textlength(text, font=font)
    x, y = (w - tw) / 2, h * 0.42 + c.height / 2 + u * 0.03
    d.text((x, y), text, font=font, fill=(242, 193, 78, 255), stroke_width=max(2, int(u * 0.012)), stroke_fill=(42, 45, 67, 255))
    return im.convert('RGB')
sp = {'land-mdpi': (480, 320), 'land-hdpi': (800, 480), 'land-xhdpi': (1280, 720), 'land-xxhdpi': (1600, 960), 'land-xxxhdpi': (1920, 1280),
      'port-mdpi': (320, 480), 'port-hdpi': (480, 800), 'port-xhdpi': (720, 1280), 'port-xxhdpi': (960, 1600), 'port-xxxhdpi': (1280, 1920)}
def save_small(im, path):
    im.quantize(colors=256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).save(path, optimize=True)
for k, (w, h) in sp.items():
    save_small(splash(w, h), f'{res}/drawable-{k}/splash.png')
save_small(splash(480, 320), f'{res}/drawable/splash.png')
sq.save(sys.argv[1].replace('.png', '_icon512.png'))
print('icons + splashes written')
