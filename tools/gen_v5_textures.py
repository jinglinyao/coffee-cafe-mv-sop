import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import math, random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = Path(str(PROJECT_ROOT / os.path.join('unity', 'Assets', 'CoffeeMV', 'Textures', 'V5')))
OUT.mkdir(parents=True, exist_ok=True)

def load_font(size, bold=False, serif=True):
    candidates = []
    if serif:
        candidates += [
            r"C:\Windows\Fonts\georgiab.ttf" if bold else r"C:\Windows\Fonts\georgia.ttf",
            r"C:\Windows\Fonts\timesbd.ttf" if bold else r"C:\Windows\Fonts\times.ttf",
            r"C:\Windows\Fonts\palab.ttf" if bold else r"C:\Windows\Fonts\pala.ttf",
        ]
    else:
        candidates += [
            r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
            r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
        ]
    for p in candidates:
        if Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()

def add_paper_grain(img, strength=10, seed=42):
    rng = random.Random(seed)
    px = img.load()
    w, h = img.size
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            d = rng.randint(-strength, strength)
            for dy in (0, 1):
                for dx in (0, 1):
                    if x + dx < w and y + dy < h:
                        r, g, b = px[x + dx, y + dy][:3]
                        px[x + dx, y + dy] = (
                            max(0, min(255, r + d)),
                            max(0, min(255, g + d)),
                            max(0, min(255, b + d)),
                        )
    return img

# 1. Chalkboard: PLATS DU JOUR + 4 items with chalk sketches
def make_chalkboard():
    W, H = 1024, 1024
    img = Image.new("RGB", (W, H), (30, 34, 38))
    dr = ImageDraw.Draw(img)
    # Soft chalk dust smudges
    rng = random.Random(7)
    for _ in range(180):
        x = rng.randint(40, W - 40)
        y = rng.randint(40, H - 40)
        r = rng.randint(15, 55)
        dr.ellipse((x - r, y - r, x + r, y + r), fill=(36, 40, 45))
    img = img.filter(ImageFilter.GaussianBlur(8))
    dr = ImageDraw.Draw(img)

    # Double chalk border
    chalk = (240, 236, 224)
    chalk_dim = (195, 190, 178)
    gold_chalk = (238, 206, 132)
    dr.rectangle((34, 34, W - 34, H - 34), outline=chalk, width=5)
    dr.rectangle((48, 48, W - 48, H - 48), outline=chalk_dim, width=2)

    f_title = load_font(78, bold=True, serif=True)
    f_item = load_font(50, bold=True, serif=True)
    f_sub = load_font(30, bold=False, serif=True)

    title = "PLATS DU JOUR"
    tb = dr.textbbox((0, 0), title, font=f_title)
    dr.text(((W - (tb[2] - tb[0])) // 2, 78), title, fill=gold_chalk, font=f_title)
    dr.line((110, 180, W - 110, 180), fill=chalk_dim, width=3)

    items = [
        ("POULET TIKKA", "épices douces & riz", "tikka"),
        ("AGNEAU KORMA", "sauce crémeuse", "korma"),
        ("GAMBAS AUX RAISINS", "poêlées au beurre", "gambas"),
        ("SALADE VÉGÉTARIENNE", "herbes fraîches", "salade"),
    ]
    y0 = 235
    step = 180
    for i, (name, sub, kind) in enumerate(items):
        cy = y0 + i * step
        # Chalk sketch on the left (x=100..215)
        cx, sk_y = 152, cy + 48
        if kind == "tikka":
            # Bowl + skewers
            dr.arc((cx - 48, sk_y - 10, cx + 48, sk_y + 42), 0, 180, fill=chalk, width=4)
            dr.line((cx - 48, sk_y + 16, cx + 48, sk_y + 16), fill=chalk, width=4)
            dr.line((cx - 42, sk_y - 26, cx + 44, sk_y + 10), fill=gold_chalk, width=4)
            for k in (-18, 0, 18):
                dr.ellipse((cx + k - 11, sk_y - 18 + k // 3, cx + k + 11, sk_y + 2 + k // 3), outline=chalk, width=3)
        elif kind == "korma":
            # Stew cocotte pot + steam curls
            dr.rounded_rectangle((cx - 42, sk_y - 6, cx + 42, sk_y + 38), radius=14, outline=chalk, width=4)
            dr.line((cx - 52, sk_y + 6, cx - 42, sk_y + 6), fill=chalk, width=4)
            dr.line((cx + 42, sk_y + 6, cx + 52, sk_y + 6), fill=chalk, width=4)
            for sx in (-16, 0, 16):
                dr.arc((cx + sx - 7, sk_y - 38, cx + sx + 7, sk_y - 12), 200, 360, fill=gold_chalk, width=3)
        elif kind == "gambas":
            # Curved shrimp + grape cluster
            dr.arc((cx - 44, sk_y - 24, cx + 18, sk_y + 30), 210, 60, fill=gold_chalk, width=5)
            dr.line((cx - 32, sk_y + 20, cx - 48, sk_y + 32), fill=gold_chalk, width=4)
            for gx, gy in [(20, -6), (34, -6), (27, 8), (13, 8), (20, 22)]:
                dr.ellipse((cx + gx - 7, sk_y + gy - 7, cx + gx + 7, sk_y + gy + 7), outline=chalk, width=3)
        else:
            # Leafy salad bowl
            dr.arc((cx - 46, sk_y - 6, cx + 46, sk_y + 42), 0, 180, fill=chalk, width=4)
            dr.line((cx - 46, sk_y + 18, cx + 46, sk_y + 18), fill=chalk, width=4)
            for lx, ly in [(-20, -14), (0, -24), (20, -14)]:
                dr.ellipse((cx + lx - 14, sk_y + ly - 10, cx + lx + 14, sk_y + ly + 18), outline=(170, 220, 155), width=3)

        dr.text((242, cy + 4), name, fill=chalk, font=f_item)
        dr.text((246, cy + 68), sub, fill=chalk_dim, font=f_sub)
        if i < len(items) - 1:
            dr.line((115, cy + 135, W - 115, cy + 135), fill=(72, 78, 84), width=2)

    add_paper_grain(img, 6, seed=11)
    img.save(OUT / "chalkboard_plats_v5.png")

# 2. Dual-sided Menu (Red: MENU POUR DEUX, Grey: MENU POUR UN)
def make_menu(filename, bg_rgb, accent_rgb, title_l1, title_l2, cups):
    W, H = 512, 768
    img = Image.new("RGB", (W, H), bg_rgb)
    dr = ImageDraw.Draw(img)
    cream = (244, 236, 220)
    # Ornate French bistro frame
    dr.rectangle((22, 22, W - 22, H - 22), outline=cream, width=6)
    dr.rectangle((36, 36, W - 36, H - 36), outline=accent_rgb, width=3)

    f_small = load_font(28, bold=False, serif=True)
    f_big = load_font(62, bold=True, serif=True)
    f_sub = load_font(30, bold=False, serif=True)

    hdr = "CAFÉ DE PARIS"
    hb = dr.textbbox((0, 0), hdr, font=f_small)
    dr.text(((W - (hb[2] - hb[0])) // 2, 74), hdr, fill=accent_rgb, font=f_small)
    dr.line((110, 125, W - 110, 125), fill=cream, width=2)

    b1 = dr.textbbox((0, 0), title_l1, font=f_big)
    dr.text(((W - (b1[2] - b1[0])) // 2, 185), title_l1, fill=cream, font=f_big)
    b2 = dr.textbbox((0, 0), title_l2, font=f_big)
    dr.text(((W - (b2[2] - b2[0])) // 2, 265), title_l2, fill=cream, font=f_big)

    # Graphic emblem: 1 cup or 2 cups
    cy = 445
    xs = [W // 2 - 58, W // 2 + 58] if cups == 2 else [W // 2]
    for cx in xs:
        dr.rounded_rectangle((cx - 32, cy - 28, cx + 32, cy + 28), radius=10, outline=cream, width=5)
        dr.arc((cx + 22, cy - 16, cx + 48, cy + 16), 270, 90, fill=cream, width=4)
        dr.line((cx - 44, cy + 36, cx + 44, cy + 36), fill=cream, width=5)
        dr.arc((cx - 10, cy - 58, cx + 4, cy - 34), 190, 350, fill=accent_rgb, width=3)

    dr.line((110, 560, W - 110, 560), fill=cream, width=2)
    foot = "Entrée · Plat · Café" if cups == 2 else "Plat du Jour · Café"
    fb = dr.textbbox((0, 0), foot, font=f_sub)
    dr.text(((W - (fb[2] - fb[0])) // 2, 600), foot, fill=cream, font=f_sub)

    add_paper_grain(img, 8, seed=21 + cups)
    img.save(OUT / filename)

# 3. Tear-off Wall Calendar (MERCREDI / JEUDI / Back)
def make_calendar(filename, day_str, num_str, is_back=False):
    W, H = 512, 640
    if is_back:
        img = Image.new("RGB", (W, H), (168, 144, 112))
        dr = ImageDraw.Draw(img)
        dr.rectangle((18, 18, W - 18, H - 18), outline=(120, 98, 72), width=4)
        dr.ellipse((W // 2 - 18, 36, W // 2 + 18, 72), fill=(52, 42, 32), outline=(210, 185, 130), width=4)
        f_b = load_font(34, bold=False, serif=True)
        txt = "IMPRIMERIE PARISIENNE"
        tb = dr.textbbox((0, 0), txt, font=f_b)
        dr.text(((W - (tb[2] - tb[0])) // 2, 300), txt, fill=(98, 80, 58), font=f_b)
        add_paper_grain(img, 12, seed=99)
        img.save(OUT / filename)
        return

    img = Image.new("RGB", (W, H), (246, 239, 224))
    dr = ImageDraw.Draw(img)
    # Top red French tear-strip header
    dr.rectangle((0, 0, W, 152), fill=(172, 42, 40))
    dr.ellipse((W // 2 - 18, 22, W // 2 + 18, 58), fill=(48, 38, 30), outline=(228, 198, 132), width=4)
    # Perforation tear line
    for px in range(16, W - 16, 20):
        dr.line((px, 154, px + 10, 154), fill=(140, 128, 112), width=3)

    f_mon = load_font(44, bold=True, serif=True)
    f_day = load_font(76, bold=True, serif=True)
    f_num = load_font(220, bold=True, serif=True)

    mon = "NOVEMBRE"
    mb = dr.textbbox((0, 0), mon, font=f_mon)
    dr.text(((W - (mb[2] - mb[0])) // 2, 82), mon, fill=(248, 242, 232), font=f_mon)

    db = dr.textbbox((0, 0), day_str, font=f_day)
    dr.text(((W - (db[2] - db[0])) // 2, 188), day_str, fill=(28, 24, 22), font=f_day)
    dr.line((54, 286, W - 54, 286), fill=(172, 42, 40), width=5)

    nb = dr.textbbox((0, 0), num_str, font=f_num)
    dr.text(((W - (nb[2] - nb[0])) // 2, 305), num_str, fill=(24, 22, 20), font=f_num)

    dr.rectangle((14, 14, W - 14, H - 14), outline=(186, 174, 156), width=3)
    add_paper_grain(img, 7, seed=31 + len(day_str))
    img.save(OUT / filename)

# 4. Dimmer Brass Plaque (SALLE / SCÈNE)
def make_dimmer_plaque():
    W, H = 512, 320
    img = Image.new("RGB", (W, H), (186, 148, 76))
    dr = ImageDraw.Draw(img)
    # Brushed brass horizontal streaks
    rng = random.Random(55)
    for y in range(0, H, 2):
        d = rng.randint(-10, 10)
        c = (max(0, min(255, 186 + d)), max(0, min(255, 148 + d)), max(0, min(255, 76 + d)))
        dr.line((0, y, W, y), fill=c, width=2)
    dark = (36, 26, 16)
    dr.rectangle((14, 14, W - 14, H - 14), outline=dark, width=5)
    # Corner screws
    for sx, sy in [(34, 34), (W - 34, 34), (34, H - 34), (W - 34, H - 34)]:
        dr.ellipse((sx - 10, sy - 10, sx + 10, sy + 10), fill=(130, 100, 48), outline=dark, width=3)
        dr.line((sx - 7, sy - 4, sx + 7, sy + 4), fill=dark, width=2)

    f_lbl = load_font(44, bold=True, serif=True)
    txt = "SALLE / SCÈNE"
    tb = dr.textbbox((0, 0), txt, font=f_lbl)
    dr.text(((W - (tb[2] - tb[0])) // 2, 36), txt, fill=dark, font=f_lbl)

    # Dial tick marks around knob center (W/2, 200)
    cx, cy = W // 2, 200
    for deg in range(-140, 145, 28):
        rad = math.radians(deg - 90)
        r0, r1 = 68, 86
        dr.line((cx + math.cos(rad) * r0, cy + math.sin(rad) * r0,
                 cx + math.cos(rad) * r1, cy + math.sin(rad) * r1), fill=dark, width=4)
    img.save(OUT / "dimmer_plaque_v5.png")

# 5. Order tickets
def make_ticket(filename, table_str, dish_str):
    W, H = 256, 256
    img = Image.new("RGB", (W, H), (245, 238, 220))
    dr = ImageDraw.Draw(img)
    dr.rectangle((8, 8, W - 8, H - 8), outline=(140, 128, 110), width=3)
    f1 = load_font(42, bold=True, serif=False)
    f2 = load_font(44, bold=True, serif=True)
    dr.text((28, 36), table_str, fill=(165, 42, 38), font=f1)
    dr.line((22, 98, W - 22, 98), fill=(120, 110, 96), width=3)
    dr.text((24, 130), dish_str, fill=(32, 28, 26), font=f2)
    add_paper_grain(img, 6, seed=len(dish_str) * 7)
    img.save(OUT / filename)

# 6. Dusk Paper-Cut Theatre Skies (2048x1024 smooth anti-aliased paper grain — ZERO mosaic blocks!)
def make_dusk_sky(filename, top_rgb, mid_rgb, hor_rgb, seed=71):
    W, H = 2048, 1024
    img = Image.new("RGB", (W, H))
    px = img.load()
    for y in range(H):
        v = y / (H - 1)  # 0=top, 1=bottom
        if v < 0.62:
            t = v / 0.62
            c = tuple(int(top_rgb[k] * (1 - t) + mid_rgb[k] * t) for k in range(3))
        else:
            t = (v - 0.62) / 0.38
            c = tuple(int(mid_rgb[k] * (1 - t) + hor_rgb[k] * t) for k in range(3))
        for x in range(W):
            px[x, y] = c
    # Ultra-fine 1-px soft paper grain (no 2x2 blocky mosaic!)
    import numpy as np
    rng_np = np.random.default_rng(seed)
    arr = np.asarray(img, dtype=np.int16)
    noise = rng_np.integers(-3, 4, size=(H, W, 1), dtype=np.int16)
    arr = np.clip(arr + noise, 0, 255).astype(np.uint8)
    img = Image.fromarray(arr).filter(ImageFilter.GaussianBlur(0.7))
    # Subtle cut-paper soft twinkling stars in upper half
    dr = ImageDraw.Draw(img)
    rng = random.Random(seed)
    for _ in range(75):
        sx = rng.randint(40, W - 40)
        sy = rng.randint(30, int(H * 0.46))
        r = rng.choice((1, 2, 2))
        b = rng.randint(140, 210)
        dr.ellipse((sx - r, sy - r, sx + r, sy + r), fill=(b, b - 4, b - 14))
    img.save(OUT / filename)

# 7. Vintage French Chanson Posters (warm cream/terracotta/burgundy/gold, zero modern English!)
def make_french_poster(filename, bg_rgb, accent_rgb, frame_rgb, title_top, title_mid, sub_bot, motif="mic", seed=101):
    W, H = 512, 768
    img = Image.new("RGB", (W, H), bg_rgb)
    dr = ImageDraw.Draw(img)
    # Soft aged parchment vignette
    for m in range(18):
        col = tuple(max(0, bg_rgb[k] - m) for k in range(3))
        dr.rectangle((m * 2, m * 2, W - 1 - m * 2, H - 1 - m * 2), outline=col, width=2)
    # Art Nouveau / Montmartre double frame
    dr.rectangle((26, 26, W - 26, H - 26), outline=frame_rgb, width=6)
    dr.rectangle((40, 40, W - 40, H - 40), outline=accent_rgb, width=3)
    for cx, cy in [(46, 46), (W - 46, 46), (46, H - 46), (W - 46, H - 46)]:
        dr.ellipse((cx - 10, cy - 10, cx + 10, cy + 10), fill=accent_rgb)

    f_top = load_font(34, bold=True, serif=True)
    f_mid = load_font(54, bold=True, serif=True)
    f_sub = load_font(28, bold=False, serif=True)

    tb = dr.textbbox((0, 0), title_top, font=f_top)
    dr.text(((W - (tb[2] - tb[0])) // 2, 68), title_top, fill=accent_rgb, font=f_top)
    dr.line((88, 122, W - 88, 122), fill=frame_rgb, width=2)

    # Central vintage poster graphic medallion
    cx, cy = W // 2, 345
    dr.ellipse((cx - 132, cy - 155, cx + 132, cy + 155), fill=frame_rgb, outline=accent_rgb, width=4)
    dr.ellipse((cx - 116, cy - 138, cx + 116, cy + 138), outline=bg_rgb, width=2)
    if motif == "mic":
        # Vintage ribbon microphone + warm music notes
        dr.rounded_rectangle((cx - 28, cy - 92, cx + 28, cy + 12), radius=24, fill=bg_rgb, outline=accent_rgb, width=4)
        for gy in range(cy - 68, cy - 4, 14):
            dr.line((cx - 22, gy, cx + 22, gy), fill=frame_rgb, width=3)
        dr.line((cx, cy + 12, cx, cy + 102), fill=bg_rgb, width=7)
        dr.arc((cx - 48, cy + 78, cx + 48, cy + 122), 180, 360, fill=bg_rgb, width=6)
        # Eighth notes
        for nx, ny in [(cx - 72, cy - 35), (cx + 68, cy - 55)]:
            dr.ellipse((nx - 11, ny - 8, nx + 11, ny + 8), fill=accent_rgb)
            dr.line((nx + 9, ny, nx + 9, ny - 44), fill=accent_rgb, width=4)
            dr.line((nx + 9, ny - 44, nx + 26, ny - 34), fill=accent_rgb, width=4)
    elif motif == "cup":
        # Steaming French café cup + crescent moon
        dr.chord((cx - 64, cy - 18, cx + 64, cy + 72), 0, 180, fill=bg_rgb, outline=accent_rgb, width=4)
        dr.rectangle((cx - 64, cy - 18, cx + 64, cy + 28), fill=bg_rgb)
        dr.arc((cx + 42, cy - 8, cx + 88, cy + 44), 270, 90, fill=bg_rgb, width=7)
        dr.line((cx - 82, cy + 78, cx + 82, cy + 78), fill=accent_rgb, width=6)
        for sx in (-26, 0, 26):
            dr.arc((cx + sx - 12, cy - 96, cx + sx + 12, cy - 28), 200, 350, fill=accent_rgb, width=4)
    elif motif == "wine":
        # French bistro bottle & stemmed glass
        dr.rectangle((cx - 46, cy - 30, cx - 8, cy + 92), fill=bg_rgb)
        dr.rectangle((cx - 35, cy - 92, cx - 19, cy - 26), fill=bg_rgb)
        dr.rectangle((cx - 42, cy + 4, cx - 12, cy + 52), fill=accent_rgb)
        # Stemmed glass
        dr.chord((cx + 12, cy - 28, cx + 70, cy + 36), 0, 180, fill=accent_rgb)
        dr.line((cx + 41, cy + 34, cx + 41, cy + 92), fill=bg_rgb, width=5)
        dr.line((cx + 18, cy + 92, cx + 64, cy + 92), fill=bg_rgb, width=5)
    else:
        # Paris bridge arch + golden moon over Seine
        dr.ellipse((cx - 32, cy - 102, cx + 32, cy - 38), fill=accent_rgb)
        dr.line((cx - 108, cy + 16, cx + 108, cy + 16), fill=bg_rgb, width=8)
        for ax in (-64, 0, 64):
            dr.arc((cx + ax - 30, cy + 16, cx + ax + 30, cy + 88), 180, 360, fill=bg_rgb, width=6)
        for wy in (cy + 88, cy + 106):
            dr.line((cx - 92, wy, cx + 92, wy), fill=accent_rgb, width=3)

    mb = dr.textbbox((0, 0), title_mid, font=f_mid)
    dr.text(((W - (mb[2] - mb[0])) // 2, 540), title_mid, fill=frame_rgb, font=f_mid)
    dr.line((96, 616, W - 96, 616), fill=accent_rgb, width=2)
    sb = dr.textbbox((0, 0), sub_bot, font=f_sub)
    dr.text(((W - (sb[2] - sb[0])) // 2, 638), sub_bot, fill=frame_rgb, font=f_sub)

    add_paper_grain(img, 9, seed=seed)
    img.save(OUT / filename)


# 8. Warm Ivory Plaster Ceiling Coffer Texture
def make_ceiling_plaster():
    W, H = 512, 512
    img = Image.new("RGB", (W, H), (226, 214, 194))
    dr = ImageDraw.Draw(img)
    # Subtle classical plaster border lines & warm corner shadow
    dr.rectangle((14, 14, W - 14, H - 14), outline=(196, 180, 156), width=5)
    dr.rectangle((30, 30, W - 30, H - 30), outline=(208, 194, 172), width=2)
    img = img.filter(ImageFilter.GaussianBlur(1.2))
    add_paper_grain(img, 5, seed=211)
    img.save(OUT / "ceiling_coffer_plaster.png")


# 9. French Bistro Woven Linen Runner Texture
def make_bistro_runner():
    W, H = 512, 512
    img = Image.new("RGB", (W, H), (118, 36, 38))
    dr = ImageDraw.Draw(img)
    gold = (206, 176, 122)
    cream = (232, 220, 198)
    # Classic French woven edge stripes along left & right margins
    dr.rectangle((28, 0, 42, H), fill=cream)
    dr.rectangle((50, 0, 56, H), fill=gold)
    dr.rectangle((W - 42, 0, W - 28, H), fill=cream)
    dr.rectangle((W - 56, 0, W - 50, H), fill=gold)
    # Subtle linen weave lines
    for y in range(0, H, 6):
        dr.line((0, y, W, y), fill=(108, 31, 33), width=1)
    add_paper_grain(img, 6, seed=223)
    img.save(OUT / "bistro_runner_fabric.png")


make_chalkboard()
make_menu("menu_pour_deux_v5.png", (158, 38, 38), (235, 198, 128), "MENU", "POUR DEUX", 2)
make_menu("menu_pour_un_v5.png", (78, 86, 98), (218, 212, 198), "MENU", "POUR UN", 1)
make_calendar("calendar_mercredi_v5.png", "MERCREDI", "18", False)
make_calendar("calendar_jeudi_v5.png", "JEUDI", "19", False)
make_calendar("calendar_back_v5.png", "", "", True)
make_dimmer_plaque()
make_ticket("order_ticket_tikka.png", "N° 3", "TIKKA")
make_ticket("order_ticket_korma.png", "N° 4", "KORMA")
make_ticket("order_ticket_gambas.png", "EMP.", "GAMBAS")
make_dusk_sky("dusk_sky_v5.png", (14, 16, 34), (28, 26, 52), (62, 40, 56), seed=71)
make_dusk_sky("seine_sky_v5.png", (12, 18, 38), (26, 34, 62), (76, 52, 60), seed=83)
make_french_poster("poster_chanson_1.png", (236, 224, 198), (192, 138, 62), (62, 34, 28), "MONTMARTRE · PARIS", "CHANSON", "SOIRÉE MUSICALE", "mic", 101)
make_french_poster("poster_chanson_2.png", (232, 220, 196), (168, 56, 46), (48, 38, 34), "CAFÉ DE PARIS", "BISTROT", "CAFÉ · VINS · DESSERTS", "cup", 102)
make_french_poster("poster_chanson_3.png", (228, 216, 192), (186, 140, 68), (94, 34, 34), "LE PETIT BISTROT", "VIN & CAFÉ", "OUVERT TOUS LES SOIRS", "wine", 103)
make_french_poster("poster_chanson_4.png", (226, 218, 200), (198, 152, 74), (44, 46, 56), "NUIT PARISIENNE", "LA SEINE", "PONT DU CARROUSEL", "bridge", 104)
make_ceiling_plaster()
make_bistro_runner()
print("Generated all v5 (+ v5.1 French chanson) textures in:", OUT)
