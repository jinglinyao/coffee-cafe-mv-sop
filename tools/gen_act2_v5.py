"""Generate Full-Film v5.3 Act 2 (S14-S24, 46.42-81.62s, f1114-f1958 = 845 frames @ 24fps):
v5.3 Complete Overhaul (Rewrites S14-S19 directly — drops legacy pilot_s14_s19, introduces Culinary TV Arc & eliminates S23 4-arm clip!):
- S14: Crisp candlelit static close-up of PLATS DU JOUR tabletop chalkboard (NO floating/snapping arm!).
- S15 (TV Ch2A ch2_tikka): Golden-ratio two-shot of Paper_Lin watching vintage French ORTF cooking show "POULET TIKKA" on Retro CRT TV!
- S16 (TV Ch2B ch2_korma): Closer reaction view — TV wipes to "AGNEAU KORMA", Lin tilts head thoughtfully!
- S17 (TV Ch2C ch2_gambas): Warm CRT screen close-up showing "GAMBAS AUX RAISINS" — ZERO sliding plates, ZERO service-bell swallowing!
- S18 (TV Ch2D ch2_wheel): OTS shot watching the 4-dish culinary roulette wheel spin and land on "VÉGÉTARIEN", comical helpless sigh — ZERO forks!
- S19: Clean eye-level café shot of Paper_P6 beaming happily over her untouched salad bowl (hands cleanly above table, ZERO fork!), Paper_Boy & actively singing 3D Lin in background!
- S20: ST9 Chorus 2 Peak stage shot (clean wrists, zero roof cones!).
- S21: Dish_AgneauKorma already cleanly resting on P4's table; P4 taps right hand +6..+9cm ABOVE tabletop; Paper_Lin strolls cleanly down open center aisle (NO tray, >=85cm clear of booth/chairs!).
- S22: Wide Chorus 2 sway ensemble with active 3D Lin, ALL patron hands cleanly above tabletops & clear of cups, Paper_Lin walking gently without tray!
- S23: Replaces 4-arm catastrophe! Clean steady reaction two-shot: Korma & flickering PuppetCandle_P4 on table, P4 beams joyfully (hands clear above table), Paper_Lin stands waist-up in open aisle sharing a warm smile!
- S24: Re-angled ST6 left-front 3/4 warm bokeh stage shot (clear 3/4 lit face, zero dark silhouette, zero roof cones!).
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, math, os
from v5_common import (
    FPS, FLOOR_Y, BAR_TOP_Y, TABLE_TOP_Y, STAGE_CAMS,
    clamp01, smoothstep, lerp, lerp3, lerp_angle,
    solve_walk_pose, base_paper_frame,
    build_shot_frames_with_transitions,
)

WORK_DIR = str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act2'))
F0 = 1114
N_FRAMES = 845  # f1114..f1958 (35.208 s)

SHOT_DEFS = [
    dict(shot="S14", i0=0,   i1=60,  cadence=12),
    dict(shot="S15", i0=60,  i1=116, cadence=12),
    dict(shot="S16", i0=116, i1=210, cadence=12),
    dict(shot="S17", i0=210, i1=278, cadence=12),
    dict(shot="S18", i0=278, i1=334, cadence=12),
    dict(shot="S19", i0=334, i1=388, cadence=12),
    dict(shot="S20", i0=388, i1=493, cadence=24),
    dict(shot="S21", i0=493, i1=602, cadence=12),
    dict(shot="S22", i0=602, i1=703, cadence=12),
    dict(shot="S23", i0=703, i1=760, cadence=12),
    dict(shot="S24", i0=760, i1=845, cadence=24),
]

CUT_HALVES = [5, 0, 0, 0, 1, 5, 5, 1, 1, 5]

TV_LIN_POS = [5.58, round(FLOOR_Y, 4), 0.86]
TV_LIN_YAW = 315.0

INDOOR_CAMS = {
    # S14: Crisp candlelit close-up of PLATS DU JOUR chalkboard (shifted clean of moved PuppetCandle_P3!)
    "S14": dict(pos=[6.72, round(FLOOR_Y + 1.18, 4), -1.26], tgt=[6.88, round(BAR_TOP_Y + 0.21, 4), -2.00], focal=44.0),
    # S15 (TV Ch2A Tikka): Tighter focal=39.5 & tgt.x=+4cm -> ZERO left-edge arm sliver!
    "S15": dict(pos=[6.03, round(FLOOR_Y + 1.13, 4), -0.46], tgt=[6.47, round(FLOOR_Y + 1.07, 4), 0.77],  focal=39.5),
    # S16 (TV Ch2B Korma): Full-headroom two-shot — Lin reacting thoughtfully left, CRT TV ch2_korma glowing right!
    "S16": dict(pos=[5.86, round(FLOOR_Y + 1.38, 4), -1.04], tgt=[6.04, round(FLOOR_Y + 1.26, 4), 0.78],  focal=26.0),
    # S17 (TV Ch2C Gambas): Tighter focal=39.5 & tgt.x=+4cm -> ZERO left-edge arm sliver!
    "S17": dict(pos=[6.03, round(FLOOR_Y + 1.13, 4), -0.46], tgt=[6.47, round(FLOOR_Y + 1.07, 4), 0.77],  focal=39.5),
    # S18 (TV Ch2D Wheel): Shifted slightly right so wall sconce clears Lin's hat (ZERO lamp-on-head tangent!)
    "S18": dict(pos=[5.68, round(FLOOR_Y + 1.38, 4), -1.02], tgt=[6.06, round(FLOOR_Y + 1.26, 4), 0.78],  focal=26.0),
    # S19: Clean eye-level café shot — P6's salad bowl cleanly ABOVE Chinese subtitles & hanging bulb clear of 3D Lin's forehead!
    "S19": dict(pos=[5.32, round(FLOOR_Y + 1.42, 4), -2.28], tgt=[3.38, round(FLOOR_Y + 1.14, 4), 0.50],  focal=24.0),
    # S21: Clean WNW view — Korma plate & candle lifted ABOVE subtitle band, P4 tapping hand cleanly above tabletop & clear of dish!
    "S21": dict(pos=[-0.04, round(FLOOR_Y + 1.48, 4), -0.82], tgt=[1.62, round(FLOOR_Y + 0.96, 4), -1.94], focal=23.0),
    # S22: Golden-ratio Chorus 2 Wide Ensemble (3D Lin right golden, Paper_Lin & P4 candle left golden, steady ceiling!)
    "S22": dict(pos=[5.76, round(FLOOR_Y + 2.04, 4), -3.52], tgt=[0.95, round(FLOOR_Y + 1.18, 4), 0.35],  focal=20.5),
    # S23: Warm waist-up reaction two-shot — Korma & candle ABOVE subtitles, P4 hands cleanly above tabletop, Paper_Lin +24cm clear of P4's shoulder!
    "S23": dict(pos=[-0.10, round(FLOOR_Y + 1.52, 4), -0.58], tgt=[1.46, round(FLOOR_Y + 1.06, 4), -1.92], focal=23.5),
}


def eval_cam(shot, f_m, t_m):
    if shot == "S20":
        c = dict(STAGE_CAMS["ST9"])
        u_p = smoothstep(62.58, 66.90, t_m)
        d = [c["tgt"][k] - c["pos"][k] for k in range(3)]
        L = math.sqrt(sum(v * v for v in d)) + 1e-9
        c["pos"] = [round(c["pos"][k] + (d[k] / L) * (0.12 * u_p), 4) for k in range(3)]
        return c
    if shot == "S24":
        return dict(STAGE_CAMS["ST6"])
    return dict(INDOOR_CAMS[shot])


def eval_paper_act2(shot, t_eval):
    f = base_paper_frame(t_eval)
    f["dimmer_deg"] = -180.0
    f["menu_bar_in_stand"] = 1
    f["menu_bar_flip"] = 180.0
    f["boy_cup_vis"] = 1
    f["boy_cup_pos"] = [4.46, round(TABLE_TOP_Y, 4), 0.44]
    f["se_cup_vis"] = -1
    f["cup1_vis"] = -1
    f["torn_page_vis"] = -1
    f["tray_pos"] = [7.88, round(BAR_TOP_Y + 0.02, 4), -1.48]
    f["tray_yaw"] = 90.0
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
    # Hide loose counter plates/fork cleanly (story moves cleanly to CRT TV + P4's served Korma!)
    f["tikka_vis"] = -1
    f["gambas_vis"] = -1
    f["fork_vis"] = -1
    f["shrimp_mode"] = 2
    # Agneau Korma shifted 12cm West cleanly clear of P4's hands!
    f["korma_vis"] = 1
    f["korma_pos"] = [1.06, round(TABLE_TOP_Y, 4), -1.56]

    # ---- S14 (46.42 - 48.92 s): Candlelit PLATS DU JOUR chalkboard CU (Lin stays coherently at TV_LIN_POS!) ----
    if shot == "S14":
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        f["tv_clip"] = "ch2_tikka"
        f["tv_frame"] = 0
        return f

    # ---- S15 (48.92 - 51.25 s, TV Ch2A ch2_tikka): Crisp CRT TV close-up (Lin stays at TV_LIN_POS -> ZERO teleport!) ----
    if shot == "S15":
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        f["tv_clip"] = "ch2_tikka"
        f["tv_frame"] = int(max(0.0, (t_eval - 48.92) * 7.0) % 16)
        return f

    # ---- S16 (51.25 - 55.17 s, TV Ch2B ch2_korma): Full-headroom two-shot reaction as TV plays "Agneau Korma"! ----
    if shot == "S16":
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        u_tilt = smoothstep(52.10, 53.30, t_eval)
        br = math.sin((t_eval - 51.25) * 2.1)
        f["pl_torso"] = [round(-1.5 + 1.2 * br, 2), round(lerp(-6.0, -2.0, u_tilt), 2), round(-3.0 * u_tilt, 2)]
        f["pl_head"] = [round(3.0 + 3.0 * u_tilt, 2), round(lerp(-18.0, -10.0, u_tilt), 2), round(lerp(4.0, -8.0, u_tilt), 2)]
        f["pl_armL"] = [6.0, 0.0, -7.0, 16.0, 0.0]
        f["pl_armR"] = [6.0, 0.0, 7.0, 16.0, 0.0]
        f["pl_eyes"] = "Eyes_Closed" if 53.10 <= t_eval <= 53.30 else "Eyes_Open"
        f["pl_mouth"] = "Mouth_Pout" if t_eval >= 53.40 else "Mouth_Smile"
        f["pl_brow"] = "Brow_Raise" if t_eval < 53.20 else "Brow_Flat"
        f["tv_clip"] = "ch2_korma"
        f["tv_frame"] = int(max(0.0, (t_eval - 51.25) * 6.5) % 16)
        return f

    # ---- S17 (55.17 - 58.00 s, TV Ch2C ch2_gambas): Clean CRT screen CU (Lin stays at TV_LIN_POS -> ZERO teleport!) ----
    if shot == "S17":
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        f["tv_clip"] = "ch2_gambas"
        f["tv_frame"] = int(max(0.0, (t_eval - 55.17) * 6.5) % 16)
        return f

    # ---- S18 (58.00 - 60.33 s, TV Ch2D ch2_wheel): Same spot TV_LIN_POS -> sighs at wheel, then glances left hearing Boy & P6! ----
    if shot == "S18":
        f["pl_pos"] = list(TV_LIN_POS)
        u_sigh = smoothstep(59.00, 59.65, t_eval)
        u_turn = smoothstep(59.75, 60.30, t_eval)
        f["pl_yaw"] = round(lerp_angle(TV_LIN_YAW, 48.0, u_turn), 2)
        f["pl_torso"] = [round(-1.5 + 3.5 * u_sigh * (1.0 - u_turn), 2), round(-6.0 + 12.0 * u_turn, 2), round(-2.5 * u_sigh * (1.0 - u_turn), 2)]
        f["pl_head"] = [round(3.0 + 7.0 * u_sigh * (1.0 - u_turn), 2), round(-16.0 + 28.0 * u_turn, 2), round(-4.0 * u_sigh * (1.0 - u_turn), 2)]
        f["pl_armL"] = [6.0, 0.0, -7.0, 16.0, 0.0]
        f["pl_armR"] = [6.0, 0.0, 7.0, 16.0, 0.0]
        f["pl_eyes"] = "Eyes_Half" if (59.10 <= t_eval < 59.80) else "Eyes_Open"
        f["pl_mouth"] = "Mouth_Smile" if t_eval >= 59.85 else ("Mouth_Pout" if t_eval >= 59.10 else "Mouth_Neutral")
        f["pl_brow"] = "Brow_Raise" if t_eval >= 59.85 else ("Brow_Frown" if t_eval >= 59.10 else "Brow_Flat")
        f["tv_clip"] = "ch2_wheel"
        f["tv_frame"] = min(19, max(0, int((t_eval - 58.00) / 2.33 * 20.0)))
        return f

    # ---- S19 (60.33 - 62.58 s): Smooth continuous stroll from TV_LIN_POS (5.58,0.86) -> (4.95,0.98) showing 3/4 smiling face chatting with Boy & P6! ----
    if shot == "S19":
        sw = math.sin((t_eval - 60.33) * 3.6)
        talk_tick = (int(t_eval * 4.5) % 2 == 0)
        pts_s19 = [[5.58, 0.86], [4.95, 0.98]]
        wp = solve_walk_pose(pts_s19, max(0.0, t_eval - 60.33), v=0.38, step_freq=1.20)
        u_arr = smoothstep(61.05, 62.10, t_eval)
        f["pl_pos"] = wp["pos"]
        f["pl_yaw"] = round(lerp_angle(wp["yaw"], 42.0, u_arr), 2)
        f["pl_hip_bob"] = wp["hip_bob"]
        f["pl_hip_roll"] = wp["hip_roll"]
        f["pl_legL"] = wp["legL"]
        f["pl_legR"] = wp["legR"]
        f["pl_torso"] = [round(-3.0 + 1.5 * sw, 2), round(wp["torso_yaw"] + 10.0 * u_arr, 2), round(2.0 * sw, 2)]
        f["pl_head"] = [round(4.0 + 2.5 * sw, 2), round(14.0 + 4.0 * sw, 2), round(3.0 * sw, 2)]
        # Relaxed natural stroll arm swing (ZERO awkward empty-handed reaching over table!)
        f["pl_armL"] = [round(6.0 + 10.0 * sw, 1), 0.0, -7.0, 18.0, 0.0]
        f["pl_armR"] = [round(6.0 - 10.0 * sw, 1), 0.0, 7.0, 18.0, 0.0]
        f["pl_eyes"] = "Eyes_Happy"
        f["pl_mouth"] = "Mouth_TalkOpen" if talk_tick else "Mouth_Smile"
        f["pl_brow"] = "Brow_Raise"

        # Boy turns his body & head DIRECTLY toward Lin (yaw=235deg -> North-East) smiling & chatting back!
        f["boy_yaw"] = 235.0
        f["boy_body"] = [-3.0, round(-12.0 + 4.0 * sw, 2), round(2.5 * sw, 2)]
        f["boy_head"] = [-2.0, round(-18.0 + 5.0 * sw, 2), round(3.0 * sw, 2)]
        f["boy_armL"] = [round(32.0 + 10.0 * abs(sw), 1), -8.0, -6.0, 64.0, 14.0]
        f["boy_eyes"] = "Eyes_Happy"
        f["boy_mouth"] = "Mouth_Smile" if not talk_tick else "Mouth_Laugh"
        f["boy_brow"] = "Brow_Raise"

        # P6 smiles happily over her salad bowl looking warmly toward Boy & Lin!
        f["p6_body"] = [round(-4.0 + 2.0 * sw, 2), round(-10.0 + 4.0 * sw, 2), round(2.5 * sw, 2)]
        f["p6_head"] = [round(-2.0 + 3.0 * sw, 2), round(-14.0 + 4.0 * sw, 2), round(3.5 * sw, 2)]
        f["p6_armR"] = [round(26.0 + 8.0 * sw, 1), 8.0, 8.0, 68.0, -14.0]
        f["p6_eyes"] = "Eyes_Happy"
        f["p6_mouth"] = "Mouth_Smile" if talk_tick else "Mouth_Laugh"
        f["p6_brow"] = "Brow_Raise"
        f["tv_clip"] = "ch2_wheel"
        f["tv_frame"] = 19
        return f

    # ---- S20 (62.58 - 66.96 s, ST9 24fps): Off-screen walk SW from (4.62,0.96) -> S21 entry (3.35,-2.52)! ----
    if shot == "S20":
        f["stage_spot_scale"] = 1.15
        f["pl_pos"] = [3.35, round(FLOOR_Y, 4), -2.52]
        f["pl_yaw"] = 90.0
        f["tv_clip"] = "ch2_wheel"
        f["tv_frame"] = 19
        return f

    # ---- S21 (66.96 - 71.50 s, P4 Table MS): P4 spots friend Lin walking down aisle (3.35,-2.52)->(2.12,-2.60) & waves her over! ----
    if shot == "S21":
        f["stage_spot_scale"] = 1.12
        tap = abs(math.sin((t_eval - 66.96) * math.pi * 1.85))
        u_spot = smoothstep(69.85, 70.50, t_eval)
        wv4 = math.sin((t_eval - 69.85) * 6.0)
        f["p4_body"] = [round(-2.5 + 1.5 * tap * (1.0 - u_spot), 2), round(lerp(0.0, -20.0, u_spot), 2), round(1.0 + 2.0 * u_spot, 2)]
        f["p4_head"] = [round(lerp(8.0, -4.0, u_spot), 2), round(lerp(0.0, -28.0, u_spot), 2), round(4.0 * u_spot, 2)]
        f["p4_ik_w_R"] = 1.0
        f["p4_ik_tgt_R"] = [1.26, round(TABLE_TOP_Y + 0.058 + 0.032 * tap * (1.0 - u_spot), 4), -1.78]
        f["p4_armL"] = [round(lerp(18.0, 96.0, u_spot), 1), -8.0, round(-6.0 - 12.0 * wv4 * u_spot, 1), round(lerp(76.0, 42.0, u_spot), 1), 12.0]
        f["p4_eyes"] = "Eyes_Happy" if t_eval >= 70.10 else "Eyes_Open"
        f["p4_mouth"] = "Mouth_Laugh" if t_eval >= 70.35 else ("Mouth_Smile" if t_eval >= 70.05 else "Mouth_Neutral")
        f["p4_brow"] = "Brow_Raise" if t_eval >= 70.05 else "Brow_Flat"

        pts_w3 = [[3.35, -2.52], [2.12, -2.60]]
        t_walk = max(0.0, t_eval - 68.60)
        wp = solve_walk_pose(pts_w3, t_walk, v=0.46, step_freq=1.24)
        f["pl_pos"] = wp["pos"]
        f["pl_yaw"] = wp["yaw"]
        f["pl_hip_bob"] = wp["hip_bob"]
        f["pl_hip_roll"] = wp["hip_roll"]
        f["pl_torso"] = [-2.0, wp["torso_yaw"], round(-wp["hip_roll"] * 0.5, 2)]
        f["pl_head"] = [2.0, 12.0, 0.0]
        f["pl_legL"] = wp["legL"]
        f["pl_legR"] = wp["legR"]
        sw = math.sin(t_walk * 3.8)
        f["pl_armL"] = [round(6.0 + 10.0 * sw, 1), 0.0, -7.0, 16.0, 0.0]
        f["pl_armR"] = [round(6.0 - 10.0 * sw, 1), 0.0, 7.0, 16.0, 0.0]
        f["pl_mouth"] = "Mouth_Smile"
        return f

    # ---- S22 (71.50 - 75.71 s, Chorus 2 Wide Ensemble): Lin arrives & stands at EXACT S23 spot (2.12,-2.60), turning toward P4! ----
    if shot == "S22":
        f["stage_spot_scale"] = 1.12
        waltz = (t_eval - 71.50) * (2.0 * math.pi / 1.76)
        sw = math.sin(waltz)
        sw2 = math.cos(waltz)
        f["p5_body"] = [-2.0, round(6.0 * sw, 2), round(4.5 * sw, 2)]
        f["p5_head"] = [-4.0, round(10.0 + 4.0 * sw, 2), round(3.0 * sw, 2)]
        f["p5_armL"] = [round(20.0 + 8.0 * sw, 2), -8.0, -8.0, 76.0, 16.0]
        f["p6_body"] = [-2.0, 0.0, round(7.5 * sw2, 2)]
        f["p6_head"] = [round(4.0 * sw, 2), -6.0, round(5.5 * sw2, 2)]
        f["p2_body"] = [-3.0, 0.0, round(2.5 * sw, 2)]
        f["p2_head"] = [round(8.0 + 8.0 * abs(sw), 2), 0.0, 0.0]
        f["boy_body"] = [round(-2.5 + 2.0 * sw, 2), round(6.0 * sw2, 2), round(5.5 * sw, 2)]
        f["boy_head"] = [round(3.0 + 6.5 * abs(sw), 2), round(10.0 * sw2, 2), round(4.5 * sw, 2)]
        f["boy_armL"] = [round(18.0 + 6.0 * abs(sw), 2), -8.0, -6.0, 76.0, 16.0]
        f["boy_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]
        f["boy_eyes"] = "Eyes_Happy"
        f["boy_mouth"] = "Mouth_Smile"
        f["p4_body"] = [-2.5, -18.0, round(3.0 * sw, 2)]
        f["p4_head"] = [-2.0, -22.0, 0.0]
        f["p4_armL"] = [18.0, -8.0, -6.0, 76.0, 16.0]
        f["p4_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]
        f["p4_eyes"] = "Eyes_Happy"
        f["p4_mouth"] = "Mouth_Smile"

        pts_w3 = [[3.35, -2.52], [2.12, -2.60]]
        t_walk = max(0.0, t_eval - 68.60)
        wp = solve_walk_pose(pts_w3, t_walk, v=0.46, step_freq=1.24)
        f["pl_pos"] = wp["pos"]
        # Turn IMMEDIATELY toward P4 (71.50->72.25s) so S21->S22->S23 stays 100% locked face-to-face chatting & swaying together!
        f["pl_yaw"] = round(lerp_angle(wp["yaw"], 146.0, smoothstep(71.50, 72.25, t_eval)), 2)
        f["pl_hip_bob"] = wp["hip_bob"]
        f["pl_hip_roll"] = round(wp["hip_roll"] + 2.2 * sw, 2)
        f["pl_torso"] = [-3.0, round(6.0 * sw, 2), round(-2.0 * sw, 2)]
        f["pl_head"] = [2.0, round(8.0 + 4.0 * sw, 2), round(3.0 * sw, 2)]
        f["pl_legL"] = wp["legL"]
        f["pl_legR"] = wp["legR"]
        f["pl_armL"] = [round(16.0 + 9.0 * sw, 1), 0.0, -9.0, 42.0, 0.0]
        f["pl_armR"] = [round(14.0 - 7.0 * sw, 1), 0.0, 9.0, 38.0, 0.0]
        f["pl_eyes"] = "Eyes_Happy"
        f["pl_mouth"] = "Mouth_Smile"
        return f

    # ---- S23 (75.71 - 78.08 s): Close friends sharing a lively joke — P4 flared open laughing arms (ZERO self-clip!) & Lin clean hands! ----
    if shot == "S23":
        f["stage_spot_scale"] = 1.10
        f["pl_pos"] = [2.12, round(FLOOR_Y, 4), -2.60]
        f["pl_yaw"] = 146.0
        sw_c = math.sin((t_eval - 75.71) * 4.8)
        u_nod = smoothstep(75.85, 76.45, t_eval)
        talk_tick = (int(t_eval * 4.2) % 2 == 0)
        f["pl_torso"] = [round(-4.0 * u_nod + 1.5 * sw_c, 2), round(6.0 + 4.0 * sw_c, 2), round(3.0 * sw_c, 2)]
        f["pl_head"] = [round(3.0 + 5.0 * sw_c, 2), round(10.0 + 5.0 * sw_c, 2), round(5.0 * u_nod, 2)]
        # Expressive left-hand gesture + lowered right hand cleanly separated from P4's head!
        f["pl_armL"] = [round(22.0 + 9.0 * sw_c, 1), -6.0, -10.0, round(58.0 + 8.0 * sw_c, 1), 0.0]
        f["pl_armR"] = [round(12.0 - 6.0 * sw_c, 1), 6.0, 10.0, 36.0, 0.0]
        f["pl_eyes"] = "Eyes_Happy"
        f["pl_mouth"] = "Mouth_TalkOpen" if talk_tick else "Mouth_Smile"
        f["pl_brow"] = "Brow_Raise"

        u_joy = smoothstep(76.00, 76.80, t_eval)
        f["p4_body"] = [round(lerp(-3.5, -6.5, u_joy) + 2.0 * sw_c, 2), round(lerp(-14.0, -22.0, u_joy), 2), round(2.5 * sw_c, 2)]
        f["p4_head"] = [round(lerp(4.0, -6.0, u_joy) + 3.5 * abs(sw_c), 2), round(lerp(-14.0, -28.0, u_joy), 2), round(5.0 * u_joy, 2)]
        # P4 flares BOTH arms wide & lifted (+16cm cleanly above Korma dish, ZERO arm-to-arm or dish clip!)
        f["p4_armL"] = [round(62.0 + 8.0 * abs(sw_c), 1), -22.0, -24.0, 52.0, 6.0]
        f["p4_armR"] = [round(64.0 + 8.0 * abs(sw_c), 1), 22.0, 24.0, 52.0, -6.0]
        f["p4_eyes"] = "Eyes_Happy"
        f["p4_mouth"] = "Mouth_Laugh" if (not talk_tick or t_eval >= 76.65) else "Mouth_Smile"
        f["p4_brow"] = "Brow_Raise"
        return f

    # ---- S24 (78.08 - 81.62 s, ST6 24fps): Off-screen transition toward West window S25 start (-2.20,-2.02)! ----
    f["stage_spot_scale"] = 1.00
    f["pl_pos"] = [-2.20, round(FLOOR_Y, 4), -2.02]
    f["pl_yaw"] = 90.0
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
        paper_frames.append(eval_paper_act2(cur_shot, fe / float(FPS)))

    with open(os.path.join(WORK_DIR, "shots_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": F0 / float(FPS), "t1": (F0 + N_FRAMES) / float(FPS), "frames": shot_frames}, fp)
    with open(os.path.join(WORK_DIR, "paper_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": F0 / float(FPS), "t1": (F0 + N_FRAMES) / float(FPS), "frames": paper_frames}, fp)

    transitions = [
        dict(name=f"{SHOT_DEFS[k]['shot']}_to_{SHOT_DEFS[k+1]['shot']}", cut_i=SHOT_DEFS[k]["i1"], half=CUT_HALVES[k])
        for k in range(len(SHOT_DEFS) - 1)
    ]
    meta = dict(
        act_name="act2",
        shot_spans=SHOT_DEFS,
        transitions=transitions,
        key_frames=[
            dict(name="S14_chalkboard_cu", i=28),
            dict(name="S15_tv_tikka_twoshot", i=88),
            dict(name="S16_tv_korma_react", i=164),
            dict(name="S17_tv_gambas_cu", i=244),
            dict(name="S18_tv_wheel_ots", i=312),
            dict(name="S19_p6_salad_joy_lin", i=362),
            dict(name="S20_ST9_peak_offer", i=422),
            dict(name="S21_p4_tap_lin_enter", i=576),
            dict(name="S22_ensemble_chorus2", i=656),
            dict(name="S23_p4_korma_smile", i=734),
            dict(name="S24_ST6_34_lit", i=804),
        ],
        lin_visible_interior_rois=[
            dict(shot="S19", i0=334, i1=388, roi_480x270=[245, 55, 345, 165]),
            dict(shot="S22", i0=602, i1=703, roi_480x270=[340, 88, 405, 178]),
        ],
    )
    with open(os.path.join(WORK_DIR, "act_meta.json"), "w", encoding="utf-8") as fp:
        json.dump(meta, fp, indent=2)
    print(f"GEN_ACT2_V5_3_OK: {WORK_DIR} | frames={N_FRAMES} ({F0/FPS:.2f}-{(F0+N_FRAMES)/FPS:.2f}s) | shots=S14..S24")


if __name__ == "__main__":
    main()
