r"""Generate 3 distinct Bilibili Publish Cover Sets (16:9 1920x1080 + 4:3 1440x1080 center-safe) for 《咖啡馆的二分之一》 v5.4:
- Uses ONLY clean, unsubtitled v5.4 GPU-graded 1080p hero frames (ZERO AI image generation, ¥0!)
- Strictly respects Bilibili 4:3 center crop (x=240..1680) AND avoids bottom-right duration badge (03:30) in BOTH 16:9 and 4:3!
- Exports:
  * <PROJECT_ROOT>\publish\cover_A_16x9.png & cover_A_4x3.png  (Scheme A: 情绪共鸣向 — 3D Lin 暖光大特写)
  * <PROJECT_ROOT>\publish\cover_B_16x9.png & cover_B_4x3.png  (Scheme B: 深夜故事治愈向 — 烛光卡座纸偶睡颜 + JEUDI 19)
  * <PROJECT_ROOT>\publish\cover_C_16x9.png & cover_C_4x3.png  (Scheme C: 双身制作向 — 3D舞台 × 折纸纸偶剧场分屏海报)
  * <PROJECT_ROOT>\publish\cover_options.png                   (Full side-by-side comparison with 4:3 & duration-badge preview)
  * <PROJECT_ROOT>\publish\cover_options_thumb.png             (Real mobile-feed 240px thumbnail legibility test)
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import os, sys, cv2, torch
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

sys.path.insert(0, str(PROJECT_ROOT / os.path.join('tools')))
from build_master_v5_4 import GpuFilmicGrader, shot_preset

PUB_DIR = str(PROJECT_ROOT / os.path.join('publish'))
os.makedirs(PUB_DIR, exist_ok=True)

# Fonts (with explicit variable-font weight axes per AGENTS.md §5!)
F_SERIF_VF = r"C:\Windows\Fonts\NotoSerifSC-VF.ttf"
F_SANS_VF  = r"C:\Windows\Fonts\NotoSansSC-VF.ttf"
F_STZHONG  = r"C:\Windows\Fonts\STZHONGS.TTF"
F_MSYHBD   = r"C:\Windows\Fonts\msyhbd.ttc"
F_GEORGIAI = r"C:\Windows\Fonts\georgiai.ttf"
F_GEORGIAB = r"C:\Windows\Fonts\georgiab.ttf"

def load_font(path, size, wght=None):
    f = ImageFont.truetype(path, size)
    if wght is not None:
        try:
            f.set_variation_by_axes([wght])
        except Exception:
            pass
    return f

def get_graded_pil(grader, frame_path, shot_name, extra_gain=1.0):
    im = cv2.imread(frame_path)
    p = shot_preset(shot_name).copy()
    p[0] *= extra_gain
    t_rgb = grader.grade_tensor(im, p)
    rgb = (t_rgb.squeeze(0).permute(1, 2, 0).clamp(0.0, 1.0) * 255.0).to(torch.uint8).cpu().numpy()
    return Image.fromarray(rgb, mode="RGB")

def draw_text_styled(img: Image.Image, pos, text, font, fill, stroke_fill=(14, 9, 7, 255), stroke_w=8, shadow_off=(0, 6), shadow_blur=10, shadow_alpha=195, anchor="la"):
    # Render crisp multi-layer soft drop shadow + hard editorial outline + pure fill
    w, h = img.size
    sh_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sh_dr = ImageDraw.Draw(sh_layer)
    sx, sy = pos[0] + shadow_off[0], pos[1] + shadow_off[1]
    sh_dr.text((sx, sy), text, font=font, fill=(8, 5, 4, shadow_alpha), stroke_width=stroke_w + 3, stroke_fill=(8, 5, 4, shadow_alpha), anchor=anchor)
    sh_layer = sh_layer.filter(ImageFilter.GaussianBlur(shadow_blur))

    fg_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    fg_dr = ImageDraw.Draw(fg_layer)
    fg_dr.text(pos, text, font=font, fill=fill, stroke_width=stroke_w, stroke_fill=stroke_fill, anchor=anchor)

    out = Image.alpha_composite(img.convert("RGBA"), sh_layer)
    out = Image.alpha_composite(out, fg_layer)
    return out.convert("RGB")

def apply_grad_scrim(img: Image.Image, side="left", strength=0.68, x_end=0.58):
    arr = np.asarray(img, dtype=np.float32)
    h, w, _ = arr.shape
    if side == "left":
        xs = np.linspace(0.0, 1.0, w, dtype=np.float32)
        mask = np.clip(1.0 - xs / x_end, 0.0, 1.0) ** 1.45
        arr *= (1.0 - strength * mask[None, :, None])
    elif side == "bottom":
        ys = np.linspace(0.0, 1.0, h, dtype=np.float32)
        mask = np.clip((ys - (1.0 - x_end)) / x_end, 0.0, 1.0) ** 1.5
        arr *= (1.0 - strength * mask[:, None, None])
    elif side == "top":
        ys = np.linspace(0.0, 1.0, h, dtype=np.float32)
        mask = np.clip(1.0 - ys / x_end, 0.0, 1.0) ** 1.5
        arr *= (1.0 - strength * mask[:, None, None])
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), mode="RGB")

def draw_pill_tag(img: Image.Image, x, y, text, font, bg=(148, 42, 36, 232), border=(240, 198, 128, 220), fg=(255, 246, 232, 255), pad_x=22, pad_y=10):
    rgba = img.convert("RGBA")
    ov = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    dr = ImageDraw.Draw(ov)
    bb = dr.textbbox((0, 0), text, font=font)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    rect = [x, y, x + tw + pad_x * 2, y + th + pad_y * 2 + 4]
    dr.rounded_rectangle(rect, radius=10, fill=bg, outline=border, width=2)
    dr.text((x + pad_x - bb[0], y + pad_y - bb[1]), text, font=font, fill=fg)
    return Image.alpha_composite(rgba, ov).convert("RGB"), rect

def save_pair(img_16x9: Image.Image, prefix: str):
    p16 = os.path.join(PUB_DIR, f"{prefix}_16x9.png")
    p43 = os.path.join(PUB_DIR, f"{prefix}_4x3.png")
    img_16x9.save(p16, optimize=True)
    # Exact 4:3 center crop (1440x1080) from 1920x1080 -> x in [240..1680]
    img_4x3 = img_16x9.crop((240, 0, 1680, 1080))
    img_4x3.save(p43, optimize=True)
    print(f"SAVED {prefix}: 16:9={img_16x9.size}, 4:3={img_4x3.size}")
    return img_16x9, img_4x3

def main():
    grader = GpuFilmicGrader("")

    # =========================================================================
    # COVER A (Scheme A · 共鸣情绪向 · 推荐主推):
    # Hero: S46 3D Lin candlelit close-up (lin cleanly on right half of 4:3 box x=900..1580; dark window on left x=275..920!)
    # Title: 选不出来 / 先睡吧 (huge bold high-contrast text on left of 4:3 safe zone -> ZERO face overlap, ZERO bottom-right badge overlap!)
    # =========================================================================
    base_a = get_graded_pil(grader, str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act4', 'frames_1080p', 'f_00500.png')), "S46", extra_gain=1.02)
    # Slight right shift (+85px) so Lin's face sits cleanly at x=1240 inside 4:3 [240..1680], giving generous left canvas x=280..920!
    arr_a = np.asarray(base_a)
    shifted_a = np.zeros_like(arr_a)
    shifted_a[:, 85:] = arr_a[:, :-85]
    shifted_a[:, :85] = arr_a[:, :1]  # seamless edge pad outside 4:3 left edge
    img_a = Image.fromarray(shifted_a)
    img_a = apply_grad_scrim(img_a, side="left", strength=0.64, x_end=0.56)

    f_pill   = load_font(F_SANS_VF, 36, wght=700)
    f_big_a1 = load_font(F_SERIF_VF, 134, wght=900)
    f_big_a2 = load_font(F_SERIF_VF, 154, wght=900)
    f_sub_a  = load_font(F_SANS_VF, 40, wght=700)
    f_fr_a   = load_font(F_GEORGIAI, 34)

    # Strictly inside 4:3 safe zone (x >= 295, y in 160..920)
    img_a, _ = draw_pill_tag(img_a, 295, 195, "选择困难症之歌 · 法式纸偶 MV", f_pill,
                             bg=(142, 42, 36, 236), border=(246, 206, 134, 230), pad_x=22, pad_y=11)
    img_a = draw_text_styled(img_a, (292, 305), "选不出来", f_big_a1,
                             fill=(255, 250, 240, 255), stroke_fill=(20, 12, 8, 255), stroke_w=10)
    img_a = draw_text_styled(img_a, (292, 472), "先睡吧", f_big_a2,
                             fill=(255, 212, 118, 255), stroke_fill=(32, 14, 8, 255), stroke_w=11)
    # Thin warm gold accent rule
    dr_a = ImageDraw.Draw(img_a)
    dr_a.rectangle([296, 668, 765, 673], fill=(240, 194, 112))
    img_a = draw_text_styled(img_a, (296, 700), "台上是她，台下也是她", f_sub_a,
                             fill=(246, 236, 222, 255), stroke_fill=(18, 12, 8, 255), stroke_w=6, shadow_blur=7)
    img_a = draw_text_styled(img_a, (298, 772), "Emily Loizeau — Je ne sais pas choisir", f_fr_a,
                             fill=(232, 198, 152, 255), stroke_fill=(18, 12, 8, 255), stroke_w=5, shadow_blur=6)
    a16, a43 = save_pair(img_a, "cover_A")

    # =========================================================================
    # COVER B (Scheme B · 深夜纸偶故事治愈向):
    # Hero: S58 cozy candlelit booth sleeping Paper_Lin + bright red JEUDI 19 calendar + warm candle!
    # Put clean bold magazine serif headline centered inside 4:3 [240..1680] & pure Latin subtitle (ZERO tofu glyphs!)
    # =========================================================================
    img_b = get_graded_pil(grader, str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act4', 'frames_1080p', 'f_01536.png')), "S58", extra_gain=1.00)
    img_b = apply_grad_scrim(img_b, side="top", strength=0.66, x_end=0.38)
    img_b = apply_grad_scrim(img_b, side="bottom", strength=0.38, x_end=0.22)

    f_pill_b = load_font(F_SANS_VF, 34, wght=700)
    f_big_b1 = load_font(F_SERIF_VF, 108, wght=900)
    f_title_b = load_font(F_SERIF_VF, 56, wght=900)
    f_fr_b   = load_font(F_GEORGIAI, 34)

    # Top editorial strip strictly centered inside 4:3 (x=295..1625) — leaves sleeping face & red JEUDI 19 100% unobstructed!
    img_b, _ = draw_pill_tag(img_b, 338, 62, "法式纸偶剧场 · 深夜治愈 MV", f_pill_b,
                             bg=(38, 26, 20, 224), border=(238, 194, 118, 235), fg=(252, 232, 194, 255), pad_x=20, pad_y=9)
    img_b = draw_text_styled(img_b, (960, 146), "选不出答案，就睡到周四", f_big_b1,
                             fill=(255, 248, 234, 255), stroke_fill=(24, 14, 10, 255), stroke_w=10, anchor="mt")
    # Warm gold title + pure Latin French song subtitle bottom-left (far away from bottom-right 03:30, ZERO tofu boxes!)
    img_b = draw_text_styled(img_b, (295, 922), "《咖啡馆的二分之一》", f_title_b,
                             fill=(255, 218, 132, 255), stroke_fill=(20, 12, 8, 255), stroke_w=8, shadow_blur=8)
    img_b = draw_text_styled(img_b, (302, 998), "Emily Loizeau — Je ne sais pas choisir", f_fr_b,
                             fill=(240, 226, 204, 255), stroke_fill=(18, 10, 8, 255), stroke_w=5, shadow_blur=6)
    b16, b43 = save_pair(img_b, "cover_B")

    # =========================================================================
    # COVER C (Scheme C · 双身制作向 · 瞄准 2.5万播“纸偶剧MV”赛道):
    # Crisp 50/50 Editorial Split Poster strictly balanced inside 4:3 [240..1680]:
    #   Left panel (x=0..960): 3D Stage Lin close-up (S59 warm smile, centered at x=600 -> dead-center of 4:3 left half [240..960]!)
    #   Right panel (x=960..1920): 12fps Origami Paper_Lin wide-eyed in booth (S41 f_00023, cropped x=380..1340 ->
    #       Paper_Lin lands at x=1120..1560 (head center x=1310 = dead-center of 4:3 right half [960..1680]!)
    #       AND full steaming cup + MERCREDI 18 calendar sit cleanly intact in 16:9 right wing x=1690..1890!)
    # =========================================================================
    left_src  = get_graded_pil(grader, str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act4', 'frames_1080p', 'f_01596.png')), "S59", extra_gain=1.02)
    right_src = get_graded_pil(grader, str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act4', 'frames_1080p', 'f_00023.png')), "S41", extra_gain=1.02)

    left_crop  = left_src.crop((180, 0, 1140, 1080))
    right_crop = right_src.crop((380, 0, 1340, 1080))

    img_c = Image.new("RGB", (1920, 1080), (16, 12, 10))
    img_c.paste(left_crop, (0, 0))
    img_c.paste(right_crop, (960, 0))
    img_c = apply_grad_scrim(img_c, side="bottom", strength=0.76, x_end=0.40)
    img_c = apply_grad_scrim(img_c, side="top", strength=0.42, x_end=0.18)

    # Crisp antique gold vertical divider line at x=960 + small dual role tags at top (inside 4:3 [240..1680]!)
    dr_c = ImageDraw.Draw(img_c)
    dr_c.rectangle([957, 0, 963, 1080], fill=(236, 192, 114))
    f_badge_c = load_font(F_SANS_VF, 32, wght=700)
    img_c, _ = draw_pill_tag(img_c, 280, 56, "24fps 3D 舞台驻唱", f_badge_c,
                             bg=(32, 22, 18, 220), border=(236, 192, 114, 220), fg=(255, 240, 212, 255), pad_x=18, pad_y=8)
    img_c, _ = draw_pill_tag(img_c, 1000, 56, "12fps 折纸纸偶剧场", f_badge_c,
                             bg=(142, 42, 36, 228), border=(246, 206, 134, 225), fg=(255, 244, 224, 255), pad_x=18, pad_y=8)

    # Bold centered editorial title strictly above bottom-right 03:30 badge (y=710..940, centered at x=960!)
    f_big_c1 = load_font(F_SERIF_VF, 108, wght=900)
    f_big_c2 = load_font(F_SANS_VF, 40, wght=800)
    img_c = draw_text_styled(img_c, (960, 796), "3D 少女 × 折纸偶剧场", f_big_c1,
                             fill=(255, 248, 232, 255), stroke_fill=(20, 12, 8, 255), stroke_w=11, anchor="mm")
    img_c = draw_text_styled(img_c, (960, 898), "零 AI 生图 · 手搓法式香颂 MV《咖啡馆的二分之一》", f_big_c2,
                             fill=(255, 216, 124, 255), stroke_fill=(18, 10, 6, 255), stroke_w=7, shadow_blur=7, anchor="mm")
    c16, c43 = save_pair(img_c, "cover_C")

    # =========================================================================
    # Build Comparison Sheet (cover_options.png) & Real Mobile Feed Test (cover_options_thumb.png)
    # =========================================================================
    # cover_options.png: 3 rows x 2 cols (Left = 16:9 960x540, Right = 4:3 720x540 with simulated Bilibili 03:30 duration pill!)
    f_hdr = load_font(F_SANS_VF, 24, wght=700)
    f_dur = load_font(F_SANS_VF, 22, wght=700)
    pad = 18
    row_h = 540 + 40
    comp = Image.new("RGB", (960 + 720 + pad * 3, row_h * 3 + pad * 4), (20, 18, 16))
    dr_cp = ImageDraw.Draw(comp)
    rows_data = [
        ("方案 A · 共鸣情绪向（推荐主推）", a16, a43),
        ("方案 B · 深夜纸偶故事治愈向", b16, b43),
        ("方案 C · 双身反差 / 手搓制作向", c16, c43),
    ]
    for ri, (label, im16, im43) in enumerate(rows_data):
        y0 = pad + ri * (row_h + pad)
        dr_cp.text((pad, y0 + 4), f"{label} — 16:9 主封面 (1920×1080)", fill=(255, 224, 150), font=f_hdr)
        dr_cp.text((pad * 2 + 960, y0 + 4), "4:3 手机/动态封面 (1440×1080 · 模拟时长标)", fill=(190, 225, 255), font=f_hdr)
        s16 = im16.resize((960, 540), Image.LANCZOS)
        s43 = im43.resize((720, 540), Image.LANCZOS)
        # Overlay realistic Bilibili bottom-right 03:30 badge on BOTH previews to verify ZERO collision!
        for sub_im in (s16, s43):
            sw, sh = sub_im.size
            ov = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
            odr = ImageDraw.Draw(ov)
            odr.rounded_rectangle([sw - 96, sh - 44, sw - 12, sh - 12], radius=6, fill=(0, 0, 0, 168))
            odr.text((sw - 54, sh - 28), "03:30", font=f_dur, fill=(255, 255, 255, 240), anchor="mm")
            sub_im.paste(Image.alpha_composite(sub_im.convert("RGBA"), ov).convert("RGB"))
        comp.paste(s16, (pad, y0 + 38))
        comp.paste(s43, (pad * 2 + 960, y0 + 38))
    comp.save(os.path.join(PUB_DIR, "cover_options.png"), optimize=True)

    # Mobile small-card legibility stress test (240x180 4:3 cards as seen in 96.8% mobile feed!)
    tw, th = 240, 180
    thumb = Image.new("RGB", (tw * 3 + 48, th + 54), (242, 243, 245))
    dr_t = ImageDraw.Draw(thumb)
    f_ts = load_font(F_SANS_VF, 15, wght=700)
    f_td = load_font(F_SANS_VF, 12, wght=700)
    for ci, (lbl, _, im43) in enumerate(rows_data):
        x0 = 12 + ci * (tw + 12)
        sm = im43.resize((tw, th), Image.LANCZOS)
        ov = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
        odr = ImageDraw.Draw(ov)
        odr.rounded_rectangle([tw - 46, th - 22, tw - 5, th - 5], radius=3, fill=(0, 0, 0, 175))
        odr.text((tw - 25, th - 13), "03:30", font=f_td, fill=(255, 255, 255, 245), anchor="mm")
        sm = Image.alpha_composite(sm.convert("RGBA"), ov).convert("RGB")
        thumb.paste(sm, (x0, 10))
        dr_t.text((x0 + 2, th + 18), lbl[:14], fill=(30, 30, 34), font=f_ts)
    thumb.save(os.path.join(PUB_DIR, "cover_options_thumb.png"), optimize=True)
    print("ALL_COVERS_OK ->", PUB_DIR)

if __name__ == "__main__":
    main()
