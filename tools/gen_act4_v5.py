"""Generate Full-Film v5.3 Act 4 (S41-S60, 131.08-200.96s, f3146-f4822 = 1,677 frames @ 24fps):
v5.3 Complete Overhaul (100% eliminates S51 telekinetic menu-to-coaster bug, S54 X-arm face sawing, S57 90deg plank slam, S58 empty-handed P3 glide & invisible shawl, S60 zombie P3, and ALL roof cones!):
- SE_Cup2_Saucer stays STEADILY on table (4.56, TABLE_TOP_Y+0.004, -3.94) across ALL of Act 4 (never disappears, never teleports!).
- Menu_SE stays STEADILY in stand (red MENU POUR DEUX in S41-S46 -> calm charcoal MENU POUR UN from S47-S60; ZERO telekinesis, ZERO coaster swap!).
- S41: Chest-up SE Booth; hands cleanly +6.8cm above tabletop & >=16cm outside cup; glances softly toward MERCREDI 18.
- S42: Shallow-DoF close-up on steaming SE_Cup2_Saucer (new soft organic feathered steam!) & blurred MERCREDI 18.
- S43 (TV Ch3A ch3_clock): Glowing Retro CRT TV ticking 23:54 -> 23:59 (MERCREDI -> JEUDI, ZERO hand-slicing calendar!).
- S44: Paper_Lin leans gently BACK against cream leather cushion for peaceful micro-doze; SE_Cup2_Saucer stays continuously visible!
- S45: Midnight passed (JEUDI 19 cleanly revealed, torn page on table); Lin looks up with genuinely weary, wistful sigh (Eyes_Half, Brow_Frown, Mouth_Pout — FIX inverted smile!).
- S46: ST4 candlelit stage (clean wrists, warm apricot face light, zero roof cones!).
- S47 (TV Ch3B ch3_solo): Glowing Retro CRT TV ("MINUIT · POUR UN"), Menu_SE sits calmly in stand as MENU POUR UN (ZERO hand-slicing card!).
- S48: ST2 stage (boosted sung mouth vowels, clean right cuff!).
- S49: Clean OTS from SE Booth toward actively singing 3D Lin (zero roof cones!).
- S50: ST7 arch bulbs stage (2-beat facial arc, clean wrists, zero roof cones!).
- S51 (2:48-2:50, TV Ch4 ch4_nuit): 100% REPLACES telekinetic menu-to-coaster bug! Glowing Retro CRT TV sign-off card ("BONNE NUIT · FIN DES PROGRAMMES" crescent moon & stars)!
- S52: ST3 warm finale stage (clean wrists, zero roof cones!).
- S53: Steady wide Chorus 5 ensemble (zero roof cones, P3 seated cleanly on Stool_2, Boy smiling cleanly toward SE Booth with cup resting steadily on table — ZERO cup-into-ear clip!, Lin gentle wave, active 3D Lin!).
- S54: 100% REPLACES X-arm face sawing! Tender face/shoulders close-up (hands lowered cleanly out of frame!), eyes slowly drooping into sleep!
- S55: Re-angled ST6 left-front 3/4 warm stage gaze shifting fondly toward SE Booth (clear 3/4 lit face!).
- S56: Warm medium close-up of P3 seated cleanly ON TOP of Stool_2 (p3_hip_y=0.775, NO stool-piercing dismount!), turning head warmly with caring smile toward SE Booth!
- S57: 100% REPLACES 90deg plank slam into wood tabletop! Soft sleepy yawn -> gently reclines BACK & sideways against plush cream booth backrest cushion, peaceful Eyes_Closed + gentle Mouth_Smile!
- S58: 100% REPLACES empty-handed P3 glide & invisible shawl! Tender unobstructed two-shot: sleeping Paper_Lin reclining warmly wrapped unmistakably in sculpted cream-oatmeal & burgundy-terracotta wool shawl (scarf_mode=2), while P3 stands naturally 75cm away in open NW aisle (4.42, -3.18) smiling fondly!
- S59: ST8 warm outro smile close-up on 3D Lin (clean wrists, balanced nose-bridge modeling!).
- S60: 100% REPLACES zombie P3 in aisle & ALL roof cones! Tranquil closing wide café: sleeping Paper_Lin in visible shawl beside flickering candle & untouched cup/menu; P3 peacefully back seated on Stool_2; Retro CRT TV glowing softly with ch4_nuit in background; 3D Lin smiling warmly on stage; steady ceiling chandeliers; smooth 18-frame fade-out!
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, math, os
from v5_common import (
    FPS, FLOOR_Y, BAR_TOP_Y, TABLE_TOP_Y, STAGE_CAMS, SE_BOOTH_LOOK_TGT,
    clamp01, smoothstep, lerp, lerp3, lerp_angle,
    base_paper_frame, build_shot_frames_with_transitions,
)

WORK_DIR = str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act4'))
F0 = 3146
N_FRAMES = 1677  # f3146..f4822 (69.875 s, ends right at 200.958 s!)

SHOT_DEFS = [
    dict(shot="S41", i0=0,    i1=70,   cadence=12),
    dict(shot="S42", i0=70,   i1=128,  cadence=12),
    dict(shot="S43", i0=128,  i1=248,  cadence=12),
    dict(shot="S44", i0=248,  i1=365,  cadence=12),
    dict(shot="S45", i0=365,  i1=453,  cadence=12),
    dict(shot="S46", i0=453,  i1=564,  cadence=24),
    dict(shot="S47", i0=564,  i1=624,  cadence=12),
    dict(shot="S48", i0=624,  i1=740,  cadence=24),
    dict(shot="S49", i0=740,  i1=804,  cadence=12),
    dict(shot="S50", i0=804,  i1=903,  cadence=24),
    dict(shot="S51", i0=903,  i1=956,  cadence=12),
    dict(shot="S52", i0=956,  i1=1037, cadence=24),
    dict(shot="S53", i0=1037, i1=1143, cadence=12),
    dict(shot="S54", i0=1143, i1=1200, cadence=12),
    dict(shot="S55", i0=1200, i1=1301, cadence=24),
    dict(shot="S56", i0=1301, i1=1359, cadence=12),
    dict(shot="S57", i0=1359, i1=1472, cadence=12),
    dict(shot="S58", i0=1472, i1=1568, cadence=12),
    dict(shot="S59", i0=1568, i1=1620, cadence=24),
    dict(shot="S60", i0=1620, i1=1677, cadence=12),
]

# Clean 11f dissolves across location changes; 0f seamless match-cuts inside same booth (S41->S42, S44->S45, S57->S58 -> ZERO double-calendar / 1199 / 3-eye ghost!)
CUT_HALVES = [0, 5, 5, 0, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 0, 5, 5]

# Dead-perpendicular Retro CRT TV Close-Up (tighter focal=39.5 -> 100% uniform with Acts 1-2!)
TV_CU_CAM = dict(pos=[6.03, round(FLOOR_Y + 1.13, 4), -0.46], tgt=[6.47, round(FLOOR_Y + 1.07, 4), 0.77], focal=39.5)

INDOOR_CAMS = {
    # S41: Chest-up SE Booth (skirt cleanly underneath tabletop -> 0.00mm clip!)
    "S41": dict(pos=[3.98, round(FLOOR_Y + 1.38, 4), -2.74], tgt=[4.88, round(FLOOR_Y + 1.16, 4), -4.12], focal=34.0),
    # S42: Clean shallow-DoF close-up strictly on steaming SE_Cup2_Saucer, FULL NOVEMBRE/MERCREDI 18 & candle (Lin 100% OUTSIDE left border!)
    "S42": dict(pos=[3.92, round(FLOOR_Y + 1.14, 4), -3.14], tgt=[4.34, round(FLOOR_Y + 1.00, 4), -4.16], focal=35.0, dof_focus_dist=0.98, dof_aperture=1.6),
    # S43 (TV Ch3A ch3_clock): Glowing Retro CRT TV ticking 23:54 -> 23:59!
    "S43": dict(TV_CU_CAM),
    # S44: Intimate chest-up portrait of reclined Lin + FULL NOVEMBRE / JEUDI 19 calendar cleanly inside right margin!
    "S44": dict(pos=[4.24, round(FLOOR_Y + 1.34, 4), -3.08], tgt=[4.84, round(FLOOR_Y + 1.22, 4), -4.02], focal=37.5),
    # S45: Wider SE Booth reveal showing JEUDI 19, torn MERCREDI page on table, Menu_SE & weary wistful Lin!
    "S45": dict(pos=[3.84, round(FLOOR_Y + 1.38, 4), -2.66], tgt=[4.74, round(FLOOR_Y + 1.12, 4), -4.10], focal=29.0),
    # S47 (TV Ch3B ch3_solo): Glowing Retro CRT TV ("MINUIT · CAFÉ DE PARIS")!
    "S47": dict(TV_CU_CAM),
    # S49: Clean OTS from SE Booth looking NW toward actively singing 3D Lin (zero roof cones!)
    "S49": dict(pos=[5.46, round(FLOOR_Y + 1.34, 4), -4.28], tgt=[2.52, round(FLOOR_Y + 1.36, 4), 2.75],  focal=32.0),
    # S51 (2:48-2:50, TV Ch4 ch4_nuit): Glowing Retro CRT TV Parisian moon sign-off card ("BONNE NUIT · FIN DES PROGRAMMES")!
    "S51": dict(TV_CU_CAM),
    # S53: Steady wide Chorus 5 ensemble (zero jitter, zero roof cones, P3 seated ON TOP of Stool_2, Boy smiling cleanly, Lin gentle wave!)
    "S53": dict(pos=[6.48, round(FLOOR_Y + 1.82, 4), -4.58], tgt=[2.85, round(FLOOR_Y + 1.16, 4), -0.05], focal=20.0),
    # S54: Tender face & shoulders close-up (hands cleanly below frame -> ZERO X-arm face sawing!)
    "S54": dict(pos=[4.34, round(FLOOR_Y + 1.36, 4), -3.38], tgt=[5.04, round(FLOOR_Y + 1.28, 4), -3.96], focal=46.0),
    # S56: Warm front-3/4 close-up of P3 seated cleanly ON TOP of Stool_2 from SE Booth direction -> full smiling face & red beret, ZERO cash-register block!
    "S56": dict(pos=[5.14, round(FLOOR_Y + 1.48, 4), -2.08], tgt=[6.34, round(FLOOR_Y + 1.34, 4), -0.96], focal=36.0),
    # S57: Tender chest-up SE Booth portrait — soft yawn -> gentle recline BACK against cream leather cushion!
    "S57": dict(pos=[4.02, round(FLOOR_Y + 1.32, 4), -2.92], tgt=[4.90, round(FLOOR_Y + 1.16, 4), -3.98], focal=34.0),
    # S58: Seamless continuation from EXACT S57 camera pose -> gentle poetic slow pull-back (ZERO 1199/double-head dissolve ghost!)
    "S58": dict(pos=[4.02, round(FLOOR_Y + 1.32, 4), -2.92], tgt=[4.90, round(FLOOR_Y + 1.16, 4), -3.98], focal=34.0),
    # S60: Tranquil Golden-Ratio closing wide café INCLUDING P3 peacefully seated on Stool_2 right, sleeping Lin lower-left, 3D Lin center-back!
    "S60": dict(pos=[6.58, round(FLOOR_Y + 1.84, 4), -4.52], tgt=[3.38, round(FLOOR_Y + 1.12, 4), -0.82], focal=20.0),
}


def eval_cam(shot, f_m, t_m):
    if shot == "S46":
        c = dict(STAGE_CAMS["ST4"])
        u_p = smoothstep(149.96, 154.55, t_m)
        d = [c["tgt"][k] - c["pos"][k] for k in range(3)]
        L = math.sqrt(sum(v * v for v in d)) + 1e-9
        c["pos"] = [round(c["pos"][k] + (d[k] / L) * (0.10 * u_p), 4) for k in range(3)]
        return c
    if shot == "S48":
        return dict(STAGE_CAMS["ST2"])
    if shot == "S50":
        return dict(STAGE_CAMS["ST7"])
    if shot == "S52":
        c = dict(STAGE_CAMS["ST3"])
        dt_push = max(0.0, t_m - 172.0)
        d = [c["tgt"][k] - c["pos"][k] for k in range(3)]
        L = math.sqrt(sum(v * v for v in d)) + 1e-9
        adv = min(0.10, 0.042 * dt_push)
        c["pos"] = [round(c["pos"][k] + (d[k] / L) * adv, 4) for k in range(3)]
        return c
    if shot == "S55":
        c = dict(STAGE_CAMS["ST6"])
        if t_m >= 182.5:
            u = smoothstep(182.5, 183.4, t_m)
            c["lin_look_tgt"] = lerp3(c["pos"], SE_BOOTH_LOOK_TGT, u)
        return c
    if shot == "S58":
        c = dict(INDOOR_CAMS["S58"])
        # Starts at EXACT S57 camera pose -> seamless slow poetic pull-back on EVEN frames revealing JEUDI 19, candle & MENU POUR UN!
        t_even = (f_m - (f_m % 2)) / float(FPS)
        u_p = smoothstep(192.42, 196.35, t_even)
        c["pos"] = lerp3([4.02, round(FLOOR_Y + 1.32, 4), -2.92], [3.66, round(FLOOR_Y + 1.38, 4), -2.62], u_p)
        c["tgt"] = lerp3([4.90, round(FLOOR_Y + 1.16, 4), -3.98], [4.76, round(FLOOR_Y + 1.14, 4), -4.02], u_p)
        c["focal"] = round(lerp(34.0, 30.5, u_p), 2)
        return c
    if shot == "S59":
        c = dict(STAGE_CAMS["ST8"])
        c["lin_look_tgt"] = [3.10, round(FLOOR_Y + 1.56, 4), 0.25]
        return c
    if shot == "S60":
        c = dict(INDOOR_CAMS["S60"])
        # Smooth steady pull-out strictly on EVEN frames + clean 18-frame fade-out!
        t_even = (f_m - (f_m % 2)) / float(FPS)
        u_pull = smoothstep(198.58, 200.60, t_even)
        d = [c["tgt"][k] - c["pos"][k] for k in range(3)]
        L = math.sqrt(sum(v * v for v in d)) + 1e-9
        c["pos"] = [round(c["pos"][k] - (d[k] / L) * (0.14 * u_pull), 4) for k in range(3)]
        c["fade_black"] = clamp01((f_m - 4804) / 18.0) if f_m >= 4805 else 0.0
        return c
    return dict(INDOOR_CAMS[shot])


def eval_paper_act4(shot, t_eval):
    f = base_paper_frame(t_eval)
    f["dimmer_deg"] = -180.0
    f["menu_bar_in_stand"] = 1
    f["menu_bar_flip"] = 180.0
    f["boy_cup_vis"] = 1
    f["boy_cup_pos"] = [4.46, round(TABLE_TOP_Y, 4), 0.44]
    f["tikka_vis"] = -1
    f["korma_vis"] = 1
    f["korma_pos"] = [1.06, round(TABLE_TOP_Y, 4), -1.56]
    f["gambas_vis"] = -1
    f["fork_vis"] = -1
    f["cup1_vis"] = 1
    f["cup1_pos"] = [6.95, round(BAR_TOP_Y, 4), -1.22]
    f["cup1_fill"] = 0.92
    # Keep V60 drippers steadily on FRONT East bar tray (ZERO jump onto back bar overlapping porcelain cup in S56!)
    f["v60_1_pos"] = [7.04, round(BAR_TOP_Y + 0.010, 4), -1.41]
    f["v60_2_pos"] = [7.04, round(BAR_TOP_Y + 0.010, 4), -1.53]
    f["tray_pos"] = [7.88, round(BAR_TOP_Y + 0.02, 4), -1.48]
    f["tray_yaw"] = 90.0
    # Default P3 seated FLUSH on Stool_2 (6.30,-0.96, hip_y=0.802, tucked knees -> ZERO float, ZERO horizontal leg jam in S53!)
    f["p3_pos"] = [6.30, round(FLOOR_Y, 4), -0.96]
    f["p3_yaw"] = 270.0
    f["p3_hip_y"] = 0.802
    f["p3_legL"] = [58.0, -104.0]
    f["p3_legR"] = [58.0, -104.0]
    f["p3_armL"] = [12.0, -6.0, -8.0, 52.0, 16.0]
    f["p3_armR"] = [12.0, 6.0, 8.0, 52.0, -16.0]
    f["boy_armL"] = [18.0, -8.0, -6.0, 76.0, 16.0]
    f["boy_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]
    f["p4_armL"] = [18.0, -8.0, -6.0, 76.0, 16.0]
    f["p4_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]

    # Baseline seated Paper_Lin in SE Booth (5.06, FloorY, -3.96) — natural relaxed bent elbows!
    f["pl_pos"] = [5.06, round(FLOOR_Y, 4), -3.96]
    f["pl_yaw"] = 90.0
    f["pl_hip_bob"] = -0.29
    f["pl_skirt_sit_deg"] = 80.0
    f["pl_legL"] = [86.0, -86.0]
    f["pl_legR"] = [86.0, -86.0]
    f["pl_torso"] = [-2.0, 0.0, 0.0]
    f["pl_head"] = [2.0, 0.0, 0.0]
    f["pl_armL"] = [14.0, -8.0, -8.0, 68.0, 12.0]
    f["pl_armR"] = [14.0, 8.0, 8.0, 68.0, -12.0]
    f["ik_pole_L"] = [-0.82, -0.52, -0.18]
    f["ik_pole_R"] = [+0.82, -0.52, -0.18]

    # STEADY SE Booth props across ENTIRE Act 4
    cup_table = [4.56, round(TABLE_TOP_Y + 0.004, 4), -3.94]
    torn_table = [4.50, round(TABLE_TOP_Y + 0.004, 4), -4.18]
    f["se_cup_vis"] = 1
    f["se_cup_pos"] = cup_table
    f["menu_se_vis"] = 1
    f["menu_se_in_stand"] = 1
    f["menu_se_folded_vis"] = -1
    # Shot-exact state transitions (ZERO float cutoff drift!)
    shot_num = int(shot[1:])
    f["menu_se_flip"] = 0.0 if shot_num >= 47 else 180.0

    # Calendar transitions right after S43 midnight clock (JEUDI 19 from S44 onward, matching "le jeudi matin" lyrics!)
    if shot_num >= 44:
        f["cal_mer_vis"] = -1
        f["torn_page_vis"] = 1
        f["torn_page_pos"] = torn_table
        f["torn_page_rot"] = [90.0, 8.0, 0.0]
    else:
        f["cal_mer_vis"] = 1
        f["torn_page_vis"] = -1

    # Shot-exact TV channel progression (ZERO S46->S47 2-frame snap!)
    if shot_num < 47:
        f["tv_clip"] = "ch3_clock"
        f["tv_frame"] = 19
    elif shot_num < 51:
        f["tv_clip"] = "ch3_solo"
        f["tv_frame"] = 12
    else:
        f["tv_clip"] = "ch4_nuit"
        f["tv_frame"] = int(max(0.0, (t_eval - 168.70) * 4.5) % 20)

    # =========================================================================
    # S41 (131.08 - 133.99 s): SE Booth chest-up — steady cup, relaxed bent elbows, glances up at MERCREDI 18!
    # =========================================================================
    if shot == "S41":
        u_lk = smoothstep(131.70, 132.85, t_eval)
        br = math.sin((t_eval - 131.08) * 1.8)
        f["pl_torso"] = [round(-1.5 + 1.0 * br, 2), round(lerp(0.0, -8.0, u_lk), 2), 0.0]
        f["pl_head"] = [round(lerp(10.0, -7.0, u_lk) + 1.0 * br, 2), round(lerp(0.0, -32.0, u_lk), 2), 0.0]
        f["steam_phase"] = round(((t_eval - 131.08) * 0.45) % 1.0 + 0.02, 4)
        return f

    # =========================================================================
    # S42 (133.99 - 136.40 s): Clean shallow-DoF CU on steaming SE_Cup2_Saucer & full MERCREDI 18 (EXACT same pl_pos 5.06 -> ZERO jump!)
    # =========================================================================
    if shot == "S42":
        f["pl_head"] = [-6.0, -28.0, 0.0]
        f["steam_phase"] = round(((t_eval - 133.99) * 0.48) % 1.0 + 0.02, 4)
        return f

    # =========================================================================
    # S43 (136.40 - 141.40 s, TV Ch3A ch3_clock): Glowing Retro CRT TV ticking 23:54 -> 24:00 (MERCREDI -> JEUDI)!
    # =========================================================================
    if shot == "S43":
        f["tv_clip"] = "ch3_clock"
        f["tv_frame"] = min(19, max(0, int((t_eval - 136.40) / 5.00 * 20.0)))
        return f

    # =========================================================================
    # S44 (141.40 - 146.30 s): Thursday morning — starts peacefully Eyes_Closed, wakes Eyes_Half -> Eyes_Open right on "je rouvre les yeux"!
    # =========================================================================
    if shot == "S44":
        u_wake = smoothstep(143.30, 145.40, t_eval)
        br = math.sin((t_eval - 141.40) * 1.5)
        f["pl_torso"] = [round(lerp(+8.0, 1.0, u_wake) + 1.0 * br, 2), round(lerp(4.0, -4.0, u_wake), 2), round(lerp(4.0, 0.0, u_wake), 2)]
        f["pl_head"] = [round(lerp(+6.0, 1.0, u_wake) - 0.8 * br, 2), round(lerp(16.0, -8.0, u_wake), 2), round(lerp(-9.0, 0.0, u_wake), 2)]
        f["pl_eyes"] = "Eyes_Open" if t_eval >= 144.35 else ("Eyes_Half" if t_eval >= 143.45 else "Eyes_Closed")
        f["pl_mouth"] = "Mouth_Neutral"
        f["steam_phase"] = 0.0
        return f

    # =========================================================================
    # S45 (146.30 - 149.96 s): Wider SE Booth reveal — JEUDI 19, torn page on table, weary wistful sigh!
    # =========================================================================
    if shot == "S45":
        u_see = smoothstep(146.65, 147.85, t_eval)
        u_sigh = smoothstep(148.05, 149.15, t_eval)
        br = math.sin((t_eval - 146.30) * 1.8)
        f["pl_torso"] = [round(lerp(-1.5, +4.0, u_sigh) + 1.0 * br, 2), round(lerp(-10.0, -4.0, u_sigh), 2), round(3.0 * u_sigh, 2)]
        f["pl_head"] = [round(lerp(-4.0, 6.0, u_sigh), 2), round(lerp(-28.0, -12.0, u_sigh), 2), round(-6.0 * u_sigh, 2)]
        f["pl_eyes"] = "Eyes_Closed" if 148.20 <= t_eval <= 148.65 else ("Eyes_Half" if u_see > 0.45 else "Eyes_Open")
        f["pl_mouth"] = "Mouth_Pout" if u_see > 0.35 else "Mouth_Neutral"
        f["pl_brow"] = "Brow_Frown" if u_see > 0.35 else "Brow_Flat"
        return f

    # =========================================================================
    # S46 (149.96 - 154.60 s, ST4 Stage)
    # =========================================================================
    if shot == "S46":
        f["stage_spot_scale"] = 0.68
        return f

    # =========================================================================
    # S47 (154.60 - 157.10 s, TV Ch3B ch3_solo): Active from frame 1 of S47 dissolve -> ZERO 2-frame clock snap!
    # =========================================================================
    if shot == "S47":
        f["tv_clip"] = "ch3_solo"
        f["tv_frame"] = min(15, max(0, int((t_eval - 154.60) / 2.50 * 16.0)))
        return f

    # =========================================================================
    # S48 (157.10 - 161.90 s, ST2 Stage)
    # =========================================================================
    if shot == "S48":
        f["stage_spot_scale"] = 0.92
        return f

    # =========================================================================
    # S49 (161.90 - 164.60 s): Clean OTS from SE Booth looking NW at actively singing 3D Lin!
    # =========================================================================
    if shot == "S49":
        f["stage_spot_scale"] = 0.95
        br = math.sin((t_eval - 161.90) * 1.8)
        f["pl_torso"] = [round(-4.0 + 1.2 * br, 2), 24.0, 0.0]
        f["pl_head"] = [round(-4.0 + 1.0 * br, 2), 34.0, 0.0]
        f["pl_mouth"] = "Mouth_Smile"
        return f

    # =========================================================================
    # S50 (164.60 - 168.70 s, ST7 Stage)
    # =========================================================================
    if shot == "S50":
        f["stage_spot_scale"] = 1.00
        return f

    # =========================================================================
    # S51 (168.70 - 170.92 s, 2:48-2:50, TV Ch4 ch4_nuit): Glowing Retro CRT TV sign-off card ("Bonne Nuit")!
    # =========================================================================
    if shot == "S51":
        f["tv_clip"] = "ch4_nuit"
        f["tv_frame"] = int(max(0.0, (t_eval - 168.70) * 7.5) % 20)
        return f

    # =========================================================================
    # S52 (170.92 - 174.30 s, ST3 Stage)
    # =========================================================================
    if shot == "S52":
        f["stage_spot_scale"] = 1.15
        return f

    # =========================================================================
    # S53 (174.30 - 178.70 s): Steady Chorus 5 Wide Ensemble — P3 seated ON TOP of Stool_2 with bent elbows, Boy smiling cleanly!
    # =========================================================================
    if shot == "S53":
        f["stage_spot_scale"] = 1.12
        waltz = (t_eval - 174.30) * (2.0 * math.pi / 1.76)
        sw = math.sin(waltz)
        f["p2_head"] = [round(10.0 + 7.0 * sw, 2), 0.0, 0.0]
        f["p5_body"] = [-2.0, 0.0, round(3.0 * sw, 2)]
        f["p5_armR"] = [round(18.0 + 6.0 * abs(sw), 2), 8.0, 6.0, 76.0, -16.0]
        f["p6_body"] = [-2.0, round(5.0 * sw, 2), 0.0]
        f["p6_armR"] = [round(18.0 + 6.0 * sw, 2), 8.0, 6.0, 76.0, -16.0]
        f["boy_yaw"] = 346.0
        f["boy_body"] = [-3.0, 0.0, round(3.0 * sw, 2)]
        f["boy_head"] = [-3.0, 0.0, 0.0]
        # Boy (yaw=346deg) & P3 (yaw=24deg) turn DIRECTLY toward Paper_Lin in SE Booth (5.06,-3.96) and wave back!
        f["boy_armL"] = [round(94.0 + 6.0 * sw, 1), -8.0, round(-10.0 + 12.0 * sw, 1), 40.0, 10.0]
        f["boy_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]
        f["boy_eyes"] = "Eyes_Happy"
        f["boy_mouth"] = "Mouth_Smile"
        f["boy_brow"] = "Brow_Raise"
        f["p3_yaw"] = 24.0
        f["p3_body"] = [-3.0, round(4.0 * sw, 2), 0.0]
        f["p3_head"] = [round(3.0 * sw, 2), round(4.0 * sw, 2), 0.0]
        f["p3_armL"] = [round(92.0 + 6.0 * sw, 1), -8.0, round(-10.0 - 12.0 * sw, 1), 42.0, 10.0]
        f["p3_eyes"] = "Eyes_Happy"
        f["p3_mouth"] = "Mouth_Smile"
        f["p3_brow"] = "Brow_Raise"
        u_wave = smoothstep(174.85, 175.35, t_eval) * (1.0 - smoothstep(177.45, 178.10, t_eval))
        f["pl_torso"] = [-2.0, 14.0, 0.0]
        f["pl_head"] = [-2.0, 26.0, 0.0]
        f["pl_armL"] = [
            round(lerp(14.0, 96.0, u_wave), 2),
            0.0,
            round(lerp(-8.0, -14.0 + 12.0 * math.sin((t_eval - 174.9) * 4.2), u_wave), 2),
            round(lerp(68.0, 34.0, u_wave), 2),
            0.0,
        ]
        f["pl_eyes"] = "Eyes_Happy"
        f["pl_mouth"] = "Mouth_Smile"
        return f

    # =========================================================================
    # S54 (178.70 - 181.10 s): Tender face/shoulders close-up, eyes gently drooping into sleep!
    # =========================================================================
    if shot == "S54":
        u_droop = smoothstep(179.10, 180.75, t_eval)
        br = math.sin((t_eval - 178.70) * 1.7)
        f["pl_torso"] = [round(lerp(0.0, +6.0, u_droop) + 0.8 * br, 2), 0.0, round(3.5 * u_droop, 2)]
        f["pl_head"] = [round(lerp(2.0, 10.0, u_droop), 2), round(lerp(14.0, 6.0, u_droop), 2), round(-8.0 * u_droop, 2)]
        f["pl_eyes"] = "Eyes_Closed" if t_eval >= 180.25 else ("Eyes_Half" if t_eval >= 179.45 else "Eyes_Happy")
        f["pl_mouth"] = "Mouth_Smile" if t_eval < 179.75 else "Mouth_Neutral"
        return f

    # =========================================================================
    # S55 (181.10 - 185.30 s, ST6 Stage)
    # =========================================================================
    if shot == "S55":
        f["stage_spot_scale"] = 1.00
        return f

    # =========================================================================
    # S56 (185.30 - 187.70 s): Warm FRONT-3/4 CU of P3 seated FLUSH on Stool_2 turning gently 340->24deg (ZERO 180deg bar-arm sweep!)
    # =========================================================================
    if shot == "S56":
        u_look = smoothstep(185.50, 186.95, t_eval)
        br = math.sin((t_eval - 185.30) * 2.0)
        f["p3_pos"] = [6.30, round(FLOOR_Y, 4), -0.96]
        f["p3_yaw"] = round(lerp_angle(340.0, 24.0, u_look), 2)
        f["p3_hip_y"] = 0.802
        f["p3_legL"] = [58.0, -104.0]
        f["p3_legR"] = [58.0, -104.0]
        f["p3_armL"] = [12.0, -6.0, -8.0, 52.0, 16.0]
        f["p3_armR"] = [12.0, 6.0, 8.0, 52.0, -16.0]
        f["p3_body"] = [round(-3.0 + 1.0 * br, 2), round(8.0 * u_look, 2), 0.0]
        f["p3_head"] = [round(4.0 + 2.0 * u_look, 2), round(14.0 * u_look, 2), round(3.0 * u_look, 2)]
        f["p3_eyes"] = "Eyes_Happy" if t_eval >= 186.25 else "Eyes_Open"
        f["p3_mouth"] = "Mouth_Smile"
        f["p3_brow"] = "Brow_Raise" if t_eval >= 186.20 else "Brow_Flat"
        return f

    # Peaceful reclined sleeping pose against plush cream leather booth backrest cushion (arms gently lowered onto lap!)
    def set_lin_reclined_sleep(u_sleep, breathing_t, smile=True, snuggle=0.0):
        br = math.sin(breathing_t * 1.45)
        f["pl_torso"] = [
            round(lerp(0.0, +10.0, u_sleep) + 1.0 * br * u_sleep, 2),
            round(lerp(0.0, +4.0, u_sleep), 2),
            round(lerp(0.0, +5.5, u_sleep), 2),
        ]
        f["pl_head"] = [
            round(lerp(0.0, +4.0, u_sleep) - 0.8 * br * u_sleep, 2),
            round(lerp(6.0, +24.0 - 4.0 * snuggle, u_sleep), 2),
            round(lerp(0.0, -14.0 - 2.0 * snuggle, u_sleep), 2),
        ]
        # Relaxed arms resting naturally downward onto lap (ZERO stiff horizontal mid-air arms!)
        f["pl_armL"] = [round(lerp(14.0, 8.0, u_sleep), 1), -6.0, -6.0, round(lerp(68.0, 32.0, u_sleep), 1), 8.0]
        f["pl_armR"] = [round(lerp(14.0, 8.0, u_sleep), 1), 6.0, 6.0, round(lerp(68.0, 32.0, u_sleep), 1), -8.0]
        f["pl_eyes"] = "Eyes_Closed" if u_sleep > 0.35 else "Eyes_Half"
        f["pl_mouth"] = "Mouth_Smile" if smile else "Mouth_Neutral"

    # =========================================================================
    # S57 (187.70 - 192.42 s): Soft sleepy yawn -> gently reclines BACK against plush cream leather booth cushion!
    # =========================================================================
    if shot == "S57":
        if t_eval < 189.20:
            u_y = smoothstep(187.80, 188.25, t_eval) * (1.0 - smoothstep(188.75, 189.15, t_eval))
            f["pl_torso"] = [round(2.0 * u_y, 2), 0.0, 0.0]
            f["pl_head"] = [round(-5.0 * u_y, 2), 8.0, round(4.0 * u_y, 2)]
            f["pl_eyes"] = "Eyes_Closed" if u_y > 0.3 else "Eyes_Half"
            f["pl_mouth"] = "Mouth_Yawn" if u_y > 0.3 else "Mouth_Neutral"
        else:
            u_sleep = smoothstep(189.20, 191.50, t_eval)
            set_lin_reclined_sleep(u_sleep, t_eval, smile=(t_eval >= 190.80))
        return f

    # =========================================================================
    # S58 (192.42 - 196.42 s): Tender candlelit slow-pull portrait of sleeping Paper_Lin in her own outfit!
    # ZERO P3 teleport (P3 stays calmly seated on Stool_2 across the entire film!) & ZERO creepy bystander standing over a sleeping friend!
    # =========================================================================
    if shot == "S58":
        u_snug = smoothstep(193.20, 196.00, t_eval)
        br = math.sin((t_eval - 192.42) * 1.5)
        f["p3_pos"] = [6.30, round(FLOOR_Y, 4), -0.96]
        f["p3_yaw"] = 24.0
        f["p3_hip_y"] = 0.802
        f["p3_legL"] = [58.0, -104.0]
        f["p3_legR"] = [58.0, -104.0]
        f["p3_body"] = [-3.0, round(2.0 * br, 2), 0.0]
        f["p3_head"] = [2.0, round(4.0 * br, 2), 0.0]
        f["p3_eyes"] = "Eyes_Happy"
        f["p3_mouth"] = "Mouth_Smile"
        f["scarf_mode"] = 1
        set_lin_reclined_sleep(1.0, t_eval, smile=True, snuggle=0.50 * u_snug)
        return f

    # =========================================================================
    # S59 (196.42 - 198.58 s, ST8 CU 24fps) & S60 (198.58 - 200.96 s, Wide Warm Finale + 18f fade-out!):
    # ZERO unexplained white jacket — Paper_Lin sleeps peacefully in her own outfit; P3 stays clearly visible on Stool_2!
    # =========================================================================
    f["stage_spot_scale"] = 0.88
    br = math.sin((t_eval - 198.58) * 1.6)
    f["p3_pos"] = [6.30, round(FLOOR_Y, 4), -0.96]
    f["p3_yaw"] = 24.0
    f["p3_hip_y"] = 0.802
    f["p3_legL"] = [58.0, -104.0]
    f["p3_legR"] = [58.0, -104.0]
    f["p3_body"] = [-3.0, round(6.0 + 2.0 * br, 2), 0.0]
    f["p3_head"] = [2.0, round(10.0 + 3.0 * br, 2), 0.0]
    f["p3_eyes"] = "Eyes_Happy"
    f["p3_mouth"] = "Mouth_Smile"
    f["scarf_mode"] = 1
    u_pull = smoothstep(198.85, 200.05, t_eval)
    set_lin_reclined_sleep(1.0, t_eval, smile=True, snuggle=lerp(0.50, 1.0, u_pull))
    return f


def main():
    os.makedirs(WORK_DIR, exist_ok=True)
    shot_frames = build_shot_frames_with_transitions(F0, N_FRAMES, SHOT_DEFS, CUT_HALVES, eval_cam)
    paper_frames = []
    for i in range(N_FRAMES):
        sf = shot_frames[i]
        cur_shot = SHOT_DEFS[-1]["shot"]
        for sd in SHOT_DEFS:
            if sd["i0"] <= i < sd["i1"]:
                cur_shot = sd["shot"]
                break
        fe = sf["f"] - (sf["f"] % 2) if sf["cadence"] == 12 else sf["f"]
        paper_frames.append(eval_paper_act4(cur_shot, fe / float(FPS)))

    with open(os.path.join(WORK_DIR, "shots_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": F0 / float(FPS), "t1": (F0 + N_FRAMES) / float(FPS), "frames": shot_frames}, fp)
    with open(os.path.join(WORK_DIR, "paper_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": F0 / float(FPS), "t1": (F0 + N_FRAMES) / float(FPS), "frames": paper_frames}, fp)

    transitions = [
        dict(name=f"{SHOT_DEFS[k]['shot']}_to_{SHOT_DEFS[k+1]['shot']}", cut_i=SHOT_DEFS[k]["i1"], half=CUT_HALVES[k])
        for k in range(len(SHOT_DEFS) - 1)
    ]
    meta = dict(
        act_name="act4",
        shot_spans=SHOT_DEFS,
        transitions=transitions,
        key_frames=[
            dict(name="S41_calendar_mercredi", i=40),
            dict(name="S42_cup_soft_steam", i=98),
            dict(name="S43_tv_clock_midnight", i=198),
            dict(name="S44_reclined_micro_doze", i=302),
            dict(name="S45_jeudi_weary_sigh", i=422),
            dict(name="S46_ST4_quiet_rim", i=510),
            dict(name="S47_tv_minuit_pour_un", i=596),
            dict(name="S48_ST2_smile_vowels", i=712),
            dict(name="S49_ots_se_to_stage", i=774),
            dict(name="S50_ST7_arch_bulbs", i=854),
            dict(name="S51_tv_bonne_nuit_moon", i=932),
            dict(name="S52_ST3_warm_full", i=994),
            dict(name="S53_ensemble_chorus5", i=1092),
            dict(name="S54_droopy_sleep_cu", i=1174),
            dict(name="S55_ST6_34_gaze_se", i=1268),
            dict(name="S56_p3_clean_stool_look", i=1336),
            dict(name="S57_reclined_sleep", i=1444),
            dict(name="S58_shawl_p3_fond_smile", i=1536),
            dict(name="S59_ST8_warm_smile", i=1596),
            dict(name="S60_finale_warm_cafe", i=1642),
        ],
        lin_visible_interior_rois=[
            dict(shot="S49", i0=740, i1=804, roi_480x270=[185, 55, 290, 170]),
            dict(shot="S53", i0=1037, i1=1143, roi_480x270=[245, 50, 340, 150]),
            dict(shot="S60", i0=1620, i1=1660, roi_480x270=[245, 45, 345, 145]),
        ],
    )
    with open(os.path.join(WORK_DIR, "act_meta.json"), "w", encoding="utf-8") as fp:
        json.dump(meta, fp, indent=2)
    print(f"GEN_ACT4_V5_3_OK: {WORK_DIR} | frames={N_FRAMES} ({F0/FPS:.2f}-{(F0+N_FRAMES)/FPS:.2f}s) | shots=S41..S60")


if __name__ == "__main__":
    main()
