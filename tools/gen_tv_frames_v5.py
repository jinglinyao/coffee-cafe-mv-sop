"""Generate charming 1950s Parisian ORTF Retro CRT Television Broadcast Frames (640x480 @ 12fps)
+ soft organic coffee steam wisp texture + subtle cinematic bottom subtitle gradient scrim
for 《咖啡馆的二分之一》v5.3 (API cost: ¥0, 100% local procedural art).

All 4 TV programs are strictly distinct from the 1:30 West-window Seine/Bridge exterior arc:
  1) ch1_waltz  (Act 1 S03/S06):   "CINÉ-SOIR · PARIS" — monochrome 1950s paper-cut waltzing couple & clinking cups ("POUR DEUX")
  2) ch1_solo   (Act 1 S07):       "POUR DEUX / OU TOUTE SEULE ?" — comedic pillow tug-of-war -> serene crescent moon & single cup
  3) ch1_scale  (Act 1 S11/S12):   "CHOISIR ?" — ornate brass metronome/scale swinging between UN & DEUX + "Je ne sais pas choisir..."
  4) ch2_tikka  (Act 2 S15):       "LA TABLE DU SOIR · POULET TIKKA" — vintage French culinary broadcast copper platter + rising steam
  5) ch2_korma  (Act 2 S16):       "LA TABLE DU SOIR · AGNEAU KORMA" — spiced golden bowl + rising steam
  6) ch2_gambas (Act 2 S17):       "LA TABLE DU SOIR · GAMBAS AUX RAISINS" — festive prawns & grapes platter + sparkles
  7) ch2_wheel  (Act 2 S18/S23):   "LA TABLE DU SOIR · VÉGÉTARIEN ?" — 4-dish culinary roulette wheel settling on green salad bowl
  8) ch3_clock  (Act 4 S43):       "NUIT DE PARIS · 23:55" — antique Parisian station clock ticking toward midnight ("MERCREDI -> JEUDI")
  9) ch3_solo   (Act 4 S47):       "MINUIT · POUR UN" — vintage late-night solitary teacup & drifting musical notes
 10) ch4_nuit   (Act 4 S51/S57-60):"BONNE NUIT · FIN DES PROGRAMMES" — classic 1950s French ORTF sleeping-moon sign-off test card
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

TV_DIR = str(PROJECT_ROOT / os.path.join('work', 'v5', 'tv_frames'))
STEAM_TEX_PATH = str(PROJECT_ROOT / os.path.join('unity', 'Assets', 'CoffeeMV', 'Textures', 'V5', 'coffee_steam_soft_v5.png'))
SCRIM_PATH = str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'sub_bottom_scrim_1080p.png'))

# Render at 2x (1280x960) and LANCZOS downsample to 640x480 for razor-crisp anti-aliased vintage typography & ink art!
SW, SH = 1280, 960
W, H = 640, 480

FONT_SERIF_B = r"C:\Windows\Fonts\georgiab.ttf"
FONT_SERIF_I = r"C:\Windows\Fonts\georgiai.ttf"
FONT_SERIF_R = r"C:\Windows\Fonts\georgia.ttf"
FONT_CURSIVE = r"C:\Windows\Fonts\MTCORSVA.TTF"
if not os.path.exists(FONT_CURSIVE):
    FONT_CURSIVE = FONT_SERIF_I

# Warm 1950s sepia-monochrome CRT phosphor palette (cohesive with warm Parisian café lighting!)
BG_DARK   = (30, 25, 21)
BG_MID    = (46, 39, 32)
BG_CARD   = (62, 53, 43)
INK_DARK  = (26, 21, 17)
CREAM_HI  = (245, 234, 210)
CREAM_MID = (212, 194, 162)
CREAM_DIM = (152, 134, 108)
GOLD_SOFT = (232, 192, 118)
RUST_SOFT = (188, 108, 76)
SAGE_SOFT = (146, 176, 126)


def fnt(path, size):
    try:
        return ImageFont.truetype(path, size)
    except Exception:
        return ImageFont.load_default()


def draw_centered(dr, text, cy, font, fill, cx=SW // 2):
    bb = dr.textbbox((0, 0), text, font=font)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    dr.text((cx - tw // 2 - bb[0], cy - th // 2 - bb[1]), text, font=font, fill=fill)


def make_vintage_canvas(warm_tint=0.0):
    """Create rich 1280x960 vintage 1950s French TV backdrop with subtle radial phosphor glow & Art Deco border."""
    yy, xx = np.mgrid[0:SH, 0:SW].astype(np.float32)
    dx = (xx - SW * 0.5) / (SW * 0.56)
    dy = (yy - SH * 0.5) / (SH * 0.56)
    rad = np.clip(1.0 - 0.52 * (dx * dx + dy * dy), 0.32, 1.0)
    r0 = 64.0 + 14.0 * warm_tint
    g0 = 55.0 + 8.0 * warm_tint
    b0 = 44.0 - 2.0 * warm_tint
    arr = np.zeros((SH, SW, 3), dtype=np.float32)
    arr[:, :, 0] = r0 * rad
    arr[:, :, 1] = g0 * rad
    arr[:, :, 2] = b0 * rad
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), mode="RGB")
    dr = ImageDraw.Draw(img)
    # Ornate double Parisian TV frame border
    dr.rounded_rectangle([42, 36, SW - 42, SH - 36], radius=44, outline=CREAM_DIM, width=5)
    dr.rounded_rectangle([58, 52, SW - 58, SH - 52], radius=34, outline=CREAM_MID, width=2)
    # Corner rosettes
    for cx, cy in [(86, 80), (SW - 86, 80), (86, SH - 80), (SW - 86, SH - 80)]:
        dr.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], outline=GOLD_SOFT, width=3)
        dr.ellipse([cx - 3, cy - 3, cx + 3, cy + 3], fill=GOLD_SOFT)
    return img, dr


def draw_star(dr, cx, cy, r, fill=CREAM_HI):
    pts = []
    for k in range(8):
        ang = k * math.pi / 4.0
        rr = r if k % 2 == 0 else r * 0.34
        pts.append((cx + math.cos(ang) * rr, cy + math.sin(ang) * rr))
    dr.polygon(pts, fill=fill)


def draw_teacup(dr, cx, cy, scale=1.0, steam_ph=0.0, accent=CREAM_HI):
    s = scale
    # Saucer
    dr.ellipse([cx - 95 * s, cy + 44 * s, cx + 95 * s, cy + 78 * s], fill=CREAM_DIM, outline=INK_DARK, width=3)
    dr.ellipse([cx - 72 * s, cy + 48 * s, cx + 72 * s, cy + 68 * s], fill=BG_MID)
    # Handle
    dr.arc([cx + 46 * s, cy - 26 * s, cx + 98 * s, cy + 32 * s], -80, 90, fill=accent, width=max(4, int(11 * s)))
    # Cup body
    dr.chord([cx - 64 * s, cy - 52 * s, cx + 64 * s, cy + 64 * s], 0, 180, fill=accent, outline=INK_DARK, width=3)
    dr.rectangle([cx - 64 * s, cy - 34 * s, cx + 64 * s, cy + 12 * s], fill=accent)
    dr.line([(cx - 64 * s, cy - 34 * s), (cx - 64 * s, cy + 12 * s)], fill=INK_DARK, width=3)
    dr.line([(cx + 64 * s, cy - 34 * s), (cx + 64 * s, cy + 12 * s)], fill=INK_DARK, width=3)
    # Rim & dark coffee ellipse
    dr.ellipse([cx - 64 * s, cy - 48 * s, cx + 64 * s, cy - 20 * s], fill=CREAM_HI, outline=INK_DARK, width=3)
    dr.ellipse([cx - 54 * s, cy - 44 * s, cx + 54 * s, cy - 24 * s], fill=(54, 34, 22))
    # Gentle animated curled steam wisps
    for wi, ox in enumerate([-26, 0, 26]):
        pts = []
        for k in range(12):
            u = k / 11.0
            y = cy - 54 * s - u * 86 * s
            x = cx + ox * s + math.sin(u * 4.5 + steam_ph * 2.0 * math.pi + wi * 1.6) * 14 * s
            pts.append((x, y))
        dr.line(pts, fill=CREAM_MID, width=max(2, int(5 * s)), joint="curve")


def draw_crescent_moon(dr, cx, cy, r, fill=GOLD_SOFT, bg=BG_MID):
    dr.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill)
    dr.ellipse([cx - r * 0.42, cy - r * 1.05, cx + r * 1.18, cy + r * 0.85], fill=bg)


def finish_crt_frame(img_hi, frame_idx, seed_offset=0):
    """Downsample 2x -> 640x480 and apply authentic soft 1950s CRT scanlines, phosphor bloom & gentle grain."""
    im = img_hi.resize((W, H), Image.LANCZOS)
    # Subtle phosphor bloom
    bloom = im.filter(ImageFilter.GaussianBlur(radius=3.5))
    arr = np.asarray(im, dtype=np.float32)
    b_arr = np.asarray(bloom, dtype=np.float32)
    arr = arr * 0.88 + b_arr * 0.20

    # Gentle horizontal CRT scanlines (subtle 10% modulation, never harsh moire!)
    yy = np.arange(H, dtype=np.float32)[:, None, None]
    scan = 0.94 + 0.06 * np.cos(yy * math.pi)
    arr *= scan

    # Rounded CRT glass corner shadow vignette
    y_grid, x_grid = np.mgrid[0:H, 0:W].astype(np.float32)
    nx = (x_grid - W * 0.5) / (W * 0.5)
    ny = (y_grid - H * 0.5) / (H * 0.5)
    r4 = nx ** 4 + ny ** 4
    tube_mask = np.clip(1.0 - 0.55 * np.maximum(0.0, r4 - 0.55), 0.18, 1.0)
    arr *= tube_mask[:, :, None]

    # Subtle diagonal glass sheen highlight in top-left corner
    sheen = np.exp(-((nx + 0.55) ** 2 / 0.18 + (ny + 0.55) ** 2 / 0.12)) * 16.0
    arr += sheen[:, :, None]

    # Fine deterministic 1950s film grain (small amplitude 3.0 so 12fps never flickers harshly!)
    rng = np.random.default_rng(7000 + seed_offset * 100 + frame_idx)
    grain = rng.normal(0.0, 2.8, (H, W, 1)).astype(np.float32)
    arr = np.clip(arr + grain, 0, 255).astype(np.uint8)
    return Image.fromarray(arr, mode="RGB")


def save_clip(name, n_frames, render_fn, seed_offset):
    out_sub = os.path.join(TV_DIR, name)
    os.makedirs(out_sub, exist_ok=True)
    for fi in range(n_frames):
        u = fi / float(max(1, n_frames - 1))
        im_hi = render_fn(fi, u)
        im_crt = finish_crt_frame(im_hi, fi, seed_offset)
        im_crt.save(os.path.join(out_sub, f"tv_{fi:03d}.png"))
    print(f"TV_CLIP_OK: {name} ({n_frames} frames @ 640x480)")


# ------------------------------------------------------------------ 1. ch1_waltz (Act 1 S03/S06)
def render_ch1_waltz(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.4)
    # Header banner
    draw_centered(dr, "CINÉ-SOIR  ·  PARIS", 112, fnt(FONT_SERIF_B, 46), GOLD_SOFT)
    dr.line([(240, 152), (SW - 240, 152)], fill=CREAM_DIM, width=3)

    # Moonlit Paris backdrop medallion
    mx, my = SW // 2, 465
    dr.ellipse([mx - 260, my - 210, mx + 260, my + 210], fill=(42, 36, 30), outline=CREAM_MID, width=5)
    # Stars twinkling gently
    for sx, sy, sr, ph in [(mx - 150, my - 115, 16, 0.0), (mx + 145, my - 125, 14, 0.4), (mx + 180, my - 55, 11, 0.7), (mx - 185, my - 45, 12, 0.2)]:
        sc = 0.8 + 0.25 * math.sin(u * 2.0 * math.pi + ph * 6.0)
        draw_star(dr, sx, sy, sr * sc, CREAM_HI)
    draw_crescent_moon(dr, mx + 85, my - 110, 44, GOLD_SOFT, (42, 36, 30))

    # Waltzing 1950s paper-cut couple silhouettes gently swaying in 3/4 time!
    sway = math.sin(u * 2.0 * math.pi * 2.0) * 26.0
    tilt = math.sin(u * 2.0 * math.pi * 2.0) * 8.0
    bob = abs(math.cos(u * 2.0 * math.pi * 2.0)) * 10.0

    # Boy silhouette (left of center, glasses gleam!)
    bx = mx - 58 + sway
    by = my + 30 - bob
    dr.ellipse([bx - 30, by - 120, bx + 30, by - 60], fill=CREAM_HI)
    dr.polygon([(bx - 42, by - 55), (bx + 42, by - 55), (bx + 54, by + 130), (bx - 48, by + 130)], fill=CREAM_MID)
    # Tiny round spectacle ring
    dr.ellipse([bx + 4, by - 98, bx + 26, by - 76], outline=INK_DARK, width=4)

    # Girl silhouette (right of center, flared Parisian skirt!)
    gx = mx + 52 + sway
    gy = my + 34 - bob
    dr.ellipse([gx - 28, gy - 114, gx + 28, gy - 58], fill=CREAM_HI)
    dr.polygon([(gx - 26, gy - 54), (gx + 26, gy - 54), (gx + 88 + tilt, gy + 130), (gx - 78 + tilt, gy + 130)], fill=CREAM_HI)
    # Joined hands bridge
    dr.line([(bx + 26, by - 26), (gx - 24, gy - 28)], fill=CREAM_HI, width=10)
    dr.line([(bx + 18, by + 6), (gx - 18, gy + 4)], fill=CREAM_MID, width=9)

    # Two small clinking cups below medallion + title
    draw_centered(dr, "« Menu pour Deux »", 748, fnt(FONT_CURSIVE, 84), CREAM_HI)
    draw_centered(dr, "PROGRAMME DU SOIR  ·  I", 844, fnt(FONT_SERIF_R, 30), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 2. ch1_solo (Act 1 S07)
def render_ch1_solo(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.25)
    draw_centered(dr, "CINÉ-SOIR  ·  COMÉDIE", 112, fnt(FONT_SERIF_B, 42), GOLD_SOFT)
    dr.line([(230, 148), (SW - 230, 148)], fill=CREAM_DIM, width=3)

    # Left panel: "À DEUX" (cramped comic pillow & lively chatter bubbles) vs Right panel: "TOUTE SEULE" (peaceful crescent moon & teacup)
    # Highlight shifts from left (u < 0.5) to right (u >= 0.5)!
    hi_right = u >= 0.48
    lx0, lx1 = 115, 610
    rx0, rx1 = 670, SW - 115
    py0, py1 = 205, 665

    dr.rounded_rectangle([lx0, py0, lx1, py1], radius=24, fill=(52, 44, 36) if not hi_right else (36, 31, 26),
                         outline=GOLD_SOFT if not hi_right else CREAM_DIM, width=5 if not hi_right else 2)
    dr.rounded_rectangle([rx0, py0, rx1, py1], radius=24, fill=(54, 46, 38) if hi_right else (36, 31, 26),
                         outline=GOLD_SOFT if hi_right else CREAM_DIM, width=5 if hi_right else 2)

    # Left: Comic overlapping chatter bubbles + tilted bed pillow
    lcx, lcy = (lx0 + lx1) // 2, (py0 + py1) // 2
    jig = math.sin(u * 6.0 * math.pi) * 10.0
    dr.rounded_rectangle([lcx - 160, lcy + 40, lcx + 160, lcy + 135], radius=24, fill=CREAM_MID, outline=INK_DARK, width=4)
    dr.rounded_rectangle([lcx - 140 + jig * 0.5, lcy + 10, lcx - 10 + jig * 0.5, lcy + 65], radius=18, fill=CREAM_HI, outline=INK_DARK, width=3)
    dr.rounded_rectangle([lcx + 10 - jig * 0.5, lcy + 10, lcx + 140 - jig * 0.5, lcy + 65], radius=18, fill=CREAM_HI, outline=INK_DARK, width=3)
    # Speech bubbles "Bla bla!"
    dr.ellipse([lcx - 135, lcy - 130 + jig * 0.4, lcx + 15, lcy - 30 + jig * 0.4], fill=CREAM_HI, outline=INK_DARK, width=3)
    draw_centered(dr, "Bla bla...", lcy - 80 + int(jig * 0.4), fnt(FONT_SERIF_I, 32), INK_DARK, lcx - 60)
    dr.ellipse([lcx + 5, lcy - 165 - jig * 0.4, lcx + 165, lcy - 75 - jig * 0.4], fill=GOLD_SOFT, outline=INK_DARK, width=3)
    draw_centered(dr, "Et puis !", lcy - 120 - int(jig * 0.4), fnt(FONT_SERIF_I, 30), INK_DARK, lcx + 85)
    draw_centered(dr, "À DEUX", py1 - 42, fnt(FONT_SERIF_B, 34), CREAM_HI, lcx)

    # Right: Peaceful crescent moon + twinkling stars + single steaming teacup
    rcx, rcy = (rx0 + rx1) // 2, (py0 + py1) // 2
    draw_crescent_moon(dr, rcx - 85, rcy - 105, 48, GOLD_SOFT, (54, 46, 38) if hi_right else (36, 31, 26))
    for sx, sy, sr in [(rcx + 80, rcy - 125, 16), (rcx + 125, rcy - 70, 12), (rcx + 25, rcy - 145, 11)]:
        draw_star(dr, sx, sy, sr * (0.85 + 0.2 * math.sin(u * 4.0 * math.pi)), CREAM_HI)
    draw_teacup(dr, rcx + 10, rcy + 42, scale=0.95, steam_ph=u * 1.5, accent=CREAM_HI)
    draw_centered(dr, "TOUTE SEULE", py1 - 42, fnt(FONT_SERIF_B, 34), GOLD_SOFT if hi_right else CREAM_DIM, rcx)

    # Bottom French intertitle
    title = "« Dormir toute seule, ce serait bon... »" if hi_right else "« Partager son lit avec un garçon... »"
    draw_centered(dr, title, 765, fnt(FONT_CURSIVE, 68), CREAM_HI)
    draw_centered(dr, "—  INTERTITRE  ·  1958  —", 850, fnt(FONT_SERIF_R, 28), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 3. ch1_scale (Act 1 S11/S12)
def render_ch1_scale(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.35)
    draw_centered(dr, "LA QUESTION DU SOIR", 112, fnt(FONT_SERIF_B, 42), GOLD_SOFT)
    dr.line([(250, 148), (SW - 250, 148)], fill=CREAM_DIM, width=3)

    # Vintage balance scale swinging rhythmically left & right between "UN" and "DEUX"
    cx, cy = SW // 2, 340
    ang = math.sin(u * 2.0 * math.pi * 1.5) * 0.28  # +-16 deg swing!
    # Brass central pillar & pedestal
    dr.polygon([(cx - 95, 625), (cx + 95, 625), (cx + 60, 585), (cx - 60, 585)], fill=GOLD_SOFT, outline=INK_DARK, width=3)
    dr.rectangle([cx - 14, cy - 30, cx + 14, 590], fill=GOLD_SOFT, outline=INK_DARK, width=3)
    dr.ellipse([cx - 28, cy - 28, cx + 28, cy + 28], fill=CREAM_HI, outline=INK_DARK, width=4)

    # Tilting crossbar
    arm_len = 275
    lx = cx - math.cos(ang) * arm_len
    ly = cy - math.sin(ang) * arm_len
    rx = cx + math.cos(ang) * arm_len
    ry = cy + math.sin(ang) * arm_len
    dr.line([(lx, ly), (rx, ry)], fill=GOLD_SOFT, width=12)

    # Left pan ("UN")
    dr.line([(lx, ly), (lx - 58, ly + 135)], fill=CREAM_MID, width=4)
    dr.line([(lx, ly), (lx + 58, ly + 135)], fill=CREAM_MID, width=4)
    dr.chord([lx - 86, ly + 108, lx + 86, ly + 178], 0, 180, fill=CREAM_HI, outline=INK_DARK, width=4)
    draw_centered(dr, "UN", int(ly + 92), fnt(FONT_SERIF_B, 56), CREAM_HI, int(lx))

    # Right pan ("DEUX")
    dr.line([(rx, ry), (rx - 58, ry + 135)], fill=CREAM_MID, width=4)
    dr.line([(rx, ry), (rx + 58, ry + 135)], fill=CREAM_MID, width=4)
    dr.chord([rx - 86, ry + 108, rx + 86, ry + 178], 0, 180, fill=RUST_SOFT, outline=INK_DARK, width=4)
    draw_centered(dr, "DEUX", int(ry + 92), fnt(FONT_SERIF_B, 56), GOLD_SOFT, int(rx))

    draw_centered(dr, "« Je ne sais pas choisir... »", 748, fnt(FONT_CURSIVE, 86), CREAM_HI)
    draw_centered(dr, "POUR UN   ·   OU   ·   POUR DEUX ?", 844, fnt(FONT_SERIF_R, 30), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 4. ch2_tikka (Act 2 S15)
def render_ch2_tikka(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.55)
    draw_centered(dr, "LA TABLE DU SOIR  ·  N° 1", 108, fnt(FONT_SERIF_B, 42), GOLD_SOFT)
    dr.line([(210, 144), (SW - 210, 144)], fill=CREAM_DIM, width=3)

    cx, cy = SW // 2, 470
    # Vintage illustrated oval copper platter
    dr.ellipse([cx - 320, cy - 115, cx + 320, cy + 165], fill=CREAM_MID, outline=INK_DARK, width=5)
    dr.ellipse([cx - 285, cy - 92, cx + 285, cy + 140], fill=CREAM_HI, outline=CREAM_DIM, width=3)
    # Rice dome on right
    dr.chord([cx + 15, cy - 95, cx + 245, cy + 115], 180, 360, fill=(248, 240, 224), outline=CREAM_DIM, width=4)
    # Spiced Tikka chunks on diagonal wooden skewer
    dr.line([(cx - 235, cy + 70), (cx + 110, cy - 75)], fill=INK_DARK, width=10)
    for px, py in [(cx - 175, cy + 44), (cx - 105, cy + 14), (cx - 35, cy - 15), (cx + 35, cy - 45)]:
        dr.rounded_rectangle([px - 42, py - 32, px + 42, py + 32], radius=16, fill=RUST_SOFT, outline=INK_DARK, width=4)
        dr.ellipse([px - 18, py - 14, px + 8, py + 4], fill=GOLD_SOFT)
    # Garnish herbs
    for hx, hy in [(cx - 120, cy + 72), (cx + 125, cy + 62), (cx - 10, cy + 82)]:
        dr.ellipse([hx - 24, hy - 12, hx + 24, hy + 12], fill=SAGE_SOFT, outline=INK_DARK, width=2)
    # Animated rising steam ribbons
    for wi, ox in enumerate([-120, 0, 115]):
        pts = []
        for k in range(14):
            v = k / 13.0
            y = cy - 118 - v * 135
            x = cx + ox + math.sin(v * 5.0 + u * 4.0 * math.pi + wi * 1.9) * 20
            pts.append((x, y))
        dr.line(pts, fill=CREAM_MID, width=7, joint="curve")

    draw_centered(dr, "« Poulet Tikka »", 748, fnt(FONT_CURSIVE, 92), CREAM_HI)
    draw_centered(dr, "CUISINE INDIENNE  ·  BROCHETTES ÉPICÉES", 846, fnt(FONT_SERIF_R, 28), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 5. ch2_korma (Act 2 S16)
def render_ch2_korma(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.6)
    draw_centered(dr, "LA TABLE DU SOIR  ·  N° 2", 108, fnt(FONT_SERIF_B, 42), GOLD_SOFT)
    dr.line([(210, 144), (SW - 210, 144)], fill=CREAM_DIM, width=3)

    cx, cy = SW // 2, 470
    # Ornate deep brass curry bowl
    dr.ellipse([cx - 280, cy + 75, cx + 280, cy + 165], fill=CREAM_DIM, outline=INK_DARK, width=4)
    dr.chord([cx - 245, cy - 75, cx + 245, cy + 148], 0, 180, fill=(84, 62, 46), outline=INK_DARK, width=5)
    dr.ellipse([cx - 245, cy - 118, cx + 245, cy + 16], fill=CREAM_HI, outline=INK_DARK, width=5)
    # Rich golden creamy Korma sauce + swirl + lamb cubes
    dr.ellipse([cx - 220, cy - 102, cx + 220, cy + 2], fill=GOLD_SOFT, outline=RUST_SOFT, width=3)
    dr.arc([cx - 140, cy - 82, cx + 140, cy - 16], 10, 290, fill=CREAM_HI, width=7)
    for lx, ly in [(cx - 90, cy - 55), (cx + 15, cy - 68), (cx + 95, cy - 38), (cx - 25, cy - 26)]:
        dr.rounded_rectangle([lx - 36, ly - 22, lx + 36, ly + 22], radius=12, fill=(138, 78, 46), outline=INK_DARK, width=4)
    for ax, ay in [(cx - 145, cy - 45), (cx + 145, cy - 58), (cx + 35, cy - 22)]:
        dr.ellipse([ax - 16, ay - 9, ax + 16, ay + 9], fill=SAGE_SOFT)
    # Steam wisps
    for wi, ox in enumerate([-100, 0, 100]):
        pts = []
        for k in range(14):
            v = k / 13.0
            y = cy - 122 - v * 130
            x = cx + ox + math.sin(v * 5.0 + u * 4.0 * math.pi + wi * 2.1) * 20
            pts.append((x, y))
        dr.line(pts, fill=CREAM_HI, width=7, joint="curve")

    draw_centered(dr, "« Agneau Korma »", 748, fnt(FONT_CURSIVE, 92), CREAM_HI)
    draw_centered(dr, "SAUCE DOUCE AU SAFRAN ET AUX AMANDES", 846, fnt(FONT_SERIF_R, 28), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 6. ch2_gambas (Act 2 S17)
def render_ch2_gambas(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.45)
    draw_centered(dr, "LA TABLE DU SOIR  ·  N° 3", 108, fnt(FONT_SERIF_B, 42), GOLD_SOFT)
    dr.line([(210, 144), (SW - 210, 144)], fill=CREAM_DIM, width=3)

    cx, cy = SW // 2, 470
    # Festive scalloped porcelain plate
    dr.ellipse([cx - 300, cy - 125, cx + 300, cy + 165], fill=CREAM_HI, outline=INK_DARK, width=5)
    dr.ellipse([cx - 255, cy - 95, cx + 255, cy + 135], outline=GOLD_SOFT, width=4)
    # 3 stylized curved golden-coral Gambas prawns
    for gx, gy in [(cx - 125, cy - 18), (cx - 10, cy + 36), (cx - 65, cy - 64)]:
        dr.arc([gx - 68, gy - 44, gx + 68, gy + 44], 200, 35, fill=RUST_SOFT, width=26)
        dr.arc([gx - 62, gy - 38, gx + 62, gy + 38], 210, 25, fill=GOLD_SOFT, width=8)
        dr.polygon([(gx + 54, gy - 8), (gx + 92, gy - 26), (gx + 86, gy + 12)], fill=RUST_SOFT)
    # Cluster of sweet green grapes on right
    grape_pts = [(cx + 95, cy - 35), (cx + 135, cy - 32), (cx + 172, cy - 22),
                 (cx + 108, cy + 4), (cx + 148, cy + 8), (cx + 125, cy + 42), (cx + 164, cy + 38), (cx + 142, cy + 72)]
    for px, py in grape_pts:
        dr.ellipse([px - 22, py - 22, px + 22, py + 22], fill=SAGE_SOFT, outline=INK_DARK, width=3)
        dr.ellipse([px - 10, py - 12, px - 2, py - 4], fill=CREAM_HI)
    # Playful sparkles
    for sx, sy, ph in [(cx - 230, cy - 155, 0.0), (cx + 225, cy - 150, 0.4), (cx + 255, cy + 110, 0.8)]:
        sc = 0.7 + 0.4 * abs(math.sin(u * 3.0 * math.pi + ph * 5.0))
        draw_star(dr, sx, sy, 22 * sc, GOLD_SOFT)

    draw_centered(dr, "« Gambas aux Raisins »", 748, fnt(FONT_CURSIVE, 88), CREAM_HI)
    draw_centered(dr, "SPÉCIALITÉ DE LA MAISON  ·  FLAMBÉES", 846, fnt(FONT_SERIF_R, 28), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 7. ch2_wheel (Act 2 S18/S23)
def render_ch2_wheel(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.35)
    draw_centered(dr, "LE MENU DU JOUR  ·  CHOIX ?", 106, fnt(FONT_SERIF_B, 40), GOLD_SOFT)
    dr.line([(210, 142), (SW - 210, 142)], fill=CREAM_DIM, width=3)

    # 4-Quadrant Vintage Culinary Choice Wheel!
    cx, cy, R = SW // 2, 460, 238
    labels = ["TIKKA", "KORMA", "GAMBAS", "VÉGÉTARIEN"]
    colors = [RUST_SOFT, GOLD_SOFT, (176, 134, 96), SAGE_SOFT]
    for q in range(4):
        a0 = q * 90 - 45
        dr.pieslice([cx - R, cy - R, cx + R, cy + R], a0, a0 + 90, fill=colors[q], outline=INK_DARK, width=5)
        mid_a = math.radians(a0 + 45)
        tx = cx + math.cos(mid_a) * (R * 0.56)
        ty = cy + math.sin(mid_a) * (R * 0.56)
        draw_centered(dr, labels[q], int(ty), fnt(FONT_SERIF_B, 28), INK_DARK, int(tx))
    dr.ellipse([cx - R - 10, cy - R - 10, cx + R + 10, cy + R + 10], outline=CREAM_HI, width=6)

    # Brass spinner needle rocking and landing on VÉGÉTARIEN (bottom-left / 225deg -> actually q=3 is 225..315 = TOP, wait: 0=right, 90=down, 180=left, 270=up!)
    # q=3 spans 225..315 deg -> center 270 deg (UP)!
    # Sweep needle from 0 deg (TIKKA) -> 90 (KORMA) -> 180 (GAMBAS) -> settles softly onto 270 deg (VÉGÉTARIEN)!
    ease = u * u * (3.0 - 2.0 * u)
    needle_deg = 20.0 + 250.0 * ease + math.sin(u * 8.0 * math.pi) * (1.0 - ease) * 18.0
    nr = math.radians(needle_deg)
    nx = cx + math.cos(nr) * (R * 0.72)
    ny = cy + math.sin(nr) * (R * 0.72)
    dr.line([(cx, cy), (nx, ny)], fill=CREAM_HI, width=14)
    dr.polygon([
        (nx + math.cos(nr) * 28, ny + math.sin(nr) * 28),
        (nx + math.cos(nr + 2.4) * 24, ny + math.sin(nr + 2.4) * 24),
        (nx + math.cos(nr - 2.4) * 24, ny + math.sin(nr - 2.4) * 24),
    ], fill=CREAM_HI, outline=INK_DARK)
    dr.ellipse([cx - 34, cy - 34, cx + 34, cy + 34], fill=BG_DARK, outline=GOLD_SOFT, width=5)

    draw_centered(dr, "« J'aurais dû prendre végétarien ! »", 756, fnt(FONT_CURSIVE, 74), CREAM_HI)
    draw_centered(dr, "BON APPÉTIT  ·  LA TABLE DU SOIR", 846, fnt(FONT_SERIF_R, 28), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 8. ch3_clock (Act 4 S43)
def render_ch3_clock(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.2)
    draw_centered(dr, "NUIT DE PARIS  ·  HORLOGE", 110, fnt(FONT_SERIF_B, 42), GOLD_SOFT)
    dr.line([(230, 146), (SW - 230, 146)], fill=CREAM_DIM, width=3)

    # Ornate Parisian station clock ticking 23:54 -> 23:59
    cx, cy, R = SW // 2, 455, 225
    dr.ellipse([cx - R - 18, cy - R - 18, cx + R + 18, cy + R + 18], fill=GOLD_SOFT, outline=INK_DARK, width=5)
    dr.ellipse([cx - R, cy - R, cx + R, cy + R], fill=CREAM_HI, outline=INK_DARK, width=5)
    dr.ellipse([cx - R + 22, cy - R + 22, cx + R - 22, cy + R - 22], outline=CREAM_DIM, width=2)
    # Roman numeral tick marks
    for h in range(12):
        a = math.radians(h * 30 - 90)
        r0 = R - 46 if h % 3 == 0 else R - 34
        dr.line([(cx + math.cos(a) * r0, cy + math.sin(a) * r0),
                 (cx + math.cos(a) * (R - 14), cy + math.sin(a) * (R - 14))], fill=INK_DARK, width=8 if h % 3 == 0 else 4)
    draw_centered(dr, "XII", cy - R + 68, fnt(FONT_SERIF_B, 34), INK_DARK, cx)
    draw_centered(dr, "VI", cy + R - 68, fnt(FONT_SERIF_B, 34), INK_DARK, cx)
    draw_centered(dr, "III", cy, fnt(FONT_SERIF_B, 34), INK_DARK, cx + R - 64)
    draw_centered(dr, "IX", cy, fnt(FONT_SERIF_B, 34), INK_DARK, cx - R + 64)

    # Hour hand near XII, Minute hand advancing smoothly 54 -> 59 min!
    m_val = 54.0 + 5.2 * u
    a_hr = math.radians(((11.0 + m_val / 60.0) / 12.0) * 360.0 - 90.0)
    a_mn = math.radians((m_val / 60.0) * 360.0 - 90.0)
    dr.line([(cx, cy), (cx + math.cos(a_hr) * 118, cy + math.sin(a_hr) * 118)], fill=INK_DARK, width=12)
    dr.line([(cx, cy), (cx + math.cos(a_mn) * 165, cy + math.sin(a_mn) * 165)], fill=INK_DARK, width=8)
    dr.ellipse([cx - 16, cy - 16, cx + 16, cy + 16], fill=RUST_SOFT, outline=INK_DARK, width=3)

    draw_centered(dr, "Mercredi  →  Jeudi Matin", 752, fnt(FONT_CURSIVE, 82), CREAM_HI)
    draw_centered(dr, "23 H 55  ·  DERNIÈRE ÉMISSION", 846, fnt(FONT_SERIF_R, 28), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 9. ch3_solo (Act 4 S47)
def render_ch3_solo(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.30)
    draw_centered(dr, "CHANSON DE MINUIT", 112, fnt(FONT_SERIF_B, 42), GOLD_SOFT)
    dr.line([(250, 148), (SW - 250, 148)], fill=CREAM_DIM, width=3)

    # Solitary candlelit teacup in vintage vignette with gently drifting music notes
    cx, cy = SW // 2, 470
    dr.ellipse([cx - 240, cy - 195, cx + 240, cy + 195], fill=(40, 34, 28), outline=CREAM_DIM, width=4)
    draw_teacup(dr, cx, cy + 36, scale=1.35, steam_ph=u * 1.4, accent=CREAM_HI)
    # Floating musical notes
    for ni, (nx0, ny0, ph) in enumerate([(cx - 155, cy - 65, 0.0), (cx + 150, cy - 85, 0.5), (cx + 110, cy - 140, 0.8)]):
        ny = ny0 - math.sin(u * 2.0 * math.pi + ph * 4.0) * 18.0
        dr.ellipse([nx0 - 15, ny - 10, nx0 + 15, ny + 10], fill=GOLD_SOFT)
        dr.line([(nx0 + 13, ny), (nx0 + 13, ny - 54)], fill=GOLD_SOFT, width=5)
        dr.line([(nx0 + 13, ny - 54), (nx0 + 34, ny - 42)], fill=GOLD_SOFT, width=6)

    draw_centered(dr, "« Menu pour Un »", 748, fnt(FONT_CURSIVE, 90), CREAM_HI)
    draw_centered(dr, "MINUIT  ·  CAFÉ DE PARIS", 846, fnt(FONT_SERIF_R, 28), CREAM_DIM)
    return img


# ------------------------------------------------------------------ 10. ch4_nuit (Act 4 S51 & S57-S60)
def render_ch4_nuit(fi, u):
    img, dr = make_vintage_canvas(warm_tint=0.45)
    # Classic 1950s ORTF Parisian TV Sign-Off Test Card ("FIN DES PROGRAMMES · BONNE NUIT")
    cx, cy = SW // 2, 435
    # Delicate concentric geometric test-card rings & radial rays
    for rr in [255, 225, 195]:
        dr.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], outline=CREAM_DIM, width=2)
    for k in range(12):
        a = math.radians(k * 30)
        dr.line([(cx + math.cos(a) * 195, cy + math.sin(a) * 195),
                 (cx + math.cos(a) * 255, cy + math.sin(a) * 255)], fill=CREAM_DIM, width=2)
    dr.ellipse([cx - 190, cy - 190, cx + 190, cy + 190], fill=(38, 32, 26), outline=GOLD_SOFT, width=5)

    # Gentle glowing sleeping crescent moon + twinkling stars
    pulse = 0.85 + 0.15 * math.sin(u * 2.0 * math.pi)
    draw_crescent_moon(dr, cx - 18, cy + 4, 108, GOLD_SOFT, (38, 32, 26))
    # Tiny closed sleeping eye arc on moon
    dr.arc([cx - 72, cy - 12, cx - 34, cy + 14], 15, 165, fill=INK_DARK, width=5)
    for sx, sy, sr, ph in [(cx + 76, cy - 84, 24, 0.0), (cx + 115, cy + 12, 16, 0.35), (cx + 62, cy + 88, 18, 0.7), (cx - 125, cy - 95, 14, 0.2)]:
        draw_star(dr, sx, sy, sr * (0.8 + 0.25 * math.sin(u * 2.0 * math.pi + ph * 6.0)), CREAM_HI)

    draw_centered(dr, "TÉLÉVISION FRANÇAISE  ·  PARIS", 106, fnt(FONT_SERIF_B, 38), CREAM_MID)
    draw_centered(dr, "« Bonne Nuit »", 745, fnt(FONT_CURSIVE, 104), (int(245 * pulse + 220 * (1 - pulse)), int(228 * pulse + 198 * (1 - pulse)), int(190 * pulse + 155 * (1 - pulse))))
    draw_centered(dr, "FIN DES PROGRAMMES  ·  À DEMAIN", 848, fnt(FONT_SERIF_R, 30), GOLD_SOFT)
    return img


def build_soft_steam_texture():
    """Create a soft, wispy organic coffee-steam alpha PNG (256x512) replacing blocky cubes in S35/S42!"""
    os.makedirs(os.path.dirname(STEAM_TEX_PATH), exist_ok=True)
    w, h = 256, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / float(w)
    v = 1.0 - yy / float(h)  # 0 at bottom (cup rim), 1 at top (faded out)

    # Sinuous rising plume centerline
    cx = 0.50 + 0.14 * np.sin(v * 5.2) + 0.06 * np.cos(v * 9.5)
    width = 0.08 + 0.16 * (v ** 0.85)
    dx = (u - cx) / width
    core = np.exp(-0.5 * dx * dx)
    # Soft vertical envelope (gentle start at rim, smooth fade out near top)
    env = np.clip(v / 0.16, 0.0, 1.0) * np.clip((1.0 - v) / 0.35, 0.0, 1.0)
    # Delicate curl variation
    curl = 0.72 + 0.28 * np.sin(v * 14.0 + dx * 2.2)
    alpha = np.clip(core * env * curl * 0.62, 0.0, 1.0)

    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, 0] = 248
    rgba[:, :, 1] = 242
    rgba[:, :, 2] = 228
    rgba[:, :, 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    im = Image.fromarray(rgba, mode="RGBA").filter(ImageFilter.GaussianBlur(radius=4.0))
    im.save(STEAM_TEX_PATH)
    print(f"STEAM_TEX_OK: {STEAM_TEX_PATH}")


def build_subtitle_scrim():
    """Ultra-subtle cinema bottom vignette scrim (0% alpha above y=855, smoothly ramping to 34% warm charcoal at y=1080)
    so bright candle/porcelain highlights NEVER swallow French/Chinese karaoke text, with ZERO hard box edge!"""
    os.makedirs(os.path.dirname(SCRIM_PATH), exist_ok=True)
    w, h = 1920, 1080
    yy = np.arange(h, dtype=np.float32)[:, None]
    u = np.clip((yy - 855.0) / (1080.0 - 855.0), 0.0, 1.0)
    smooth = u * u * (3.0 - 2.0 * u)
    alpha = np.clip(smooth * 0.36 * 255.0, 0, 255).astype(np.uint8)
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, 0] = 14
    rgba[:, :, 1] = 10
    rgba[:, :, 2] = 8
    rgba[:, :, 3] = alpha
    Image.fromarray(rgba, mode="RGBA").save(SCRIM_PATH)
    print(f"SCRIM_OK: {SCRIM_PATH}")


def main():
    os.makedirs(TV_DIR, exist_ok=True)
    save_clip("ch1_waltz",  24, render_ch1_waltz,  1)
    save_clip("ch1_solo",   24, render_ch1_solo,   2)
    save_clip("ch1_scale",  24, render_ch1_scale,  3)
    save_clip("ch2_tikka",  16, render_ch2_tikka,  4)
    save_clip("ch2_korma",  16, render_ch2_korma,  5)
    save_clip("ch2_gambas", 16, render_ch2_gambas, 6)
    save_clip("ch2_wheel",  20, render_ch2_wheel,  7)
    save_clip("ch3_clock",  20, render_ch3_clock,  8)
    save_clip("ch3_solo",   16, render_ch3_solo,   9)
    save_clip("ch4_nuit",   20, render_ch4_nuit,  10)
    build_soft_steam_texture()
    build_subtitle_scrim()

    # Build a quick 2x5 contact sheet of all 10 TV programs so we can visually inspect the art immediately!
    names = ["ch1_waltz", "ch1_solo", "ch1_scale", "ch2_tikka", "ch2_korma",
             "ch2_gambas", "ch2_wheel", "ch3_clock", "ch3_solo", "ch4_nuit"]
    sheet = Image.new("RGB", (5 * 320 + 24, 2 * 240 + 12), (18, 15, 13))
    for i, nm in enumerate(names):
        r, c = divmod(i, 5)
        im = Image.open(os.path.join(TV_DIR, nm, "tv_010.png")).resize((320, 240), Image.LANCZOS)
        sheet.paste(im, (4 + c * 324, 4 + r * 244))
    prev = os.path.join(TV_DIR, "tv_all_channels_preview.jpg")
    sheet.save(prev, quality=90)
    print(f"TV_PREVIEW_OK: {prev}")


if __name__ == "__main__":
    main()
