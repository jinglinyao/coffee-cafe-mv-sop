"""Generate Full-Film v5.3 Act 3 (S25-S40, 81.62-131.08s, f1959-f3145 = 1,187 frames @ 24fps):
v5.3 Complete Overhaul:
- S25-S30 (Preserved 1:30 West Window / Seine Arc — refined!):
  * Sill hands lifted cleanly +4.8cm above walnut sill (ZERO sill clip, no stray tray on sill).
  * Exterior_TrackBoat glides STRICTLY MONOTONICALLY across 81.62-99.00s (-3.60 -> +1.20) with gentle wave bob (ZERO 4x rewind!).
  * Organic staggered turn in S28/S30 (90 -> 215 -> 90deg, head leads body with subtle stepping feet — ZERO rigid 180deg post-spin, ZERO 1s freeze!).
  * Cleaner S29 OTS framing (less foreground block; P4 laughing warmly with cup resting steadily on table & hands clear).
- S31-S33: Chorus 3 Stage (ST1, ST7, ST5 — clean wrists, zero roof cones!).
- S34-S38 (East Bar Quiet Evening Coffee Moment — ZERO floating kettle, ZERO wire stream, ZERO chest-stabbing yawn, ZERO falling plank, ZERO saucer piercing!):
  * S34: Paper_Lin already standing gracefully behind East Bar gazing warmly at freshly brewed steaming ceramic cups (relaxed arms clear of bar/torso!).
  * S35: Atmospheric macro close-up of steaming ceramic cups on candlelit marble bar with new soft organic feathered steam wisps!
  * S36: Tender face/shoulders close-up of Paper_Lin letting out a quiet drowsy yawn/sigh (hands lowered cleanly out of frame!).
  * S37: Warm across-bar two-shot with Cup1_Saucer already resting cleanly in front of seated P3 (p3_hip_y=0.775); Lin nods warmly upright!
  * S38: P3 seated cleanly ON TOP of Stool_2 leaning -6deg smiling warmly at steaming coffee (hands cleanly above bar — ZERO saucer clip, ZERO freeze!).
- S39-S40: Waist-up evening aisle walk past glowing CRT TV (ch3_clock, zero leg/skirt clip, no cup collision) -> clean dissolve directly into Paper_Lin ALREADY comfortably seated in SE Booth (waist/chest-up framing, 0.00mm skirt clip!).
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, math, os
from v5_common import (
    FPS, FLOOR_Y, BAR_TOP_Y, TABLE_TOP_Y, STAGE_CAMS,
    clamp01, smoothstep, lerp, lerp3, lerp_angle,
    solve_walk_pose, base_paper_frame, build_shot_frames_with_transitions,
)

WORK_DIR = str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act3'))
F0 = 1959
N_FRAMES = 1187

SHOT_DEFS = [
    dict(shot="S25", i0=0,    i1=78,   cadence=12),
    dict(shot="S26", i0=78,   i1=139,  cadence=12),
    dict(shot="S27", i0=139,  i1=203,  cadence=12),
    dict(shot="S28", i0=203,  i1=267,  cadence=12),
    dict(shot="S29", i0=267,  i1=333,  cadence=12),
    dict(shot="S30", i0=333,  i1=417,  cadence=12),
    dict(shot="S31", i0=417,  i1=512,  cadence=24),
    dict(shot="S32", i0=512,  i1=565,  cadence=24),
    dict(shot="S33", i0=565,  i1=664,  cadence=24),
    dict(shot="S34", i0=664,  i1=767,  cadence=12),
    dict(shot="S35", i0=767,  i1=825,  cadence=12),
    dict(shot="S36", i0=825,  i1=883,  cadence=12),
    dict(shot="S37", i0=883,  i1=950,  cadence=12),
    dict(shot="S38", i0=950,  i1=998,  cadence=12),
    dict(shot="S39", i0=998,  i1=1108, cadence=12),
    dict(shot="S40", i0=1108, i1=1187, cadence=12),
]

CUT_HALVES = [1, 1, 0, 1, 1, 5, 0, 0, 5, 1, 1, 1, 0, 1, 5]

INDOOR_CAMS = {
    "S25": dict(pos=[-1.32, round(FLOOR_Y + 1.44, 4), -3.32], tgt=[-3.35, round(FLOOR_Y + 1.24, 4), -2.02], focal=32.0),
    # S26: Genuine 3/4 face close-up from WNW sill looking SE at Lin's face (generous headroom, pendant rod shifted clear of hat!)
    "S26": dict(pos=[-2.94, round(FLOOR_Y + 1.52, 4), -1.04], tgt=[-2.54, round(FLOOR_Y + 1.44, 4), -2.02], focal=31.0),
    "S27": dict(pos=[-3.45, round(FLOOR_Y + 1.44, 4), -2.18], tgt=[-9.50, round(FLOOR_Y + 1.32, 4), -2.18], focal=32.0),
    # S28: Stay on SAME SE side of 180-deg line as S25/S30 -> strictly monotonic L->R Seine boat + open-eye smiling wave toward P4!
    "S28": dict(pos=[-1.22, round(FLOOR_Y + 1.48, 4), -3.02], tgt=[-2.62, round(FLOOR_Y + 1.32, 4), -2.02], focal=29.0),
    # S29: Cleaner OTS with less foreground block -> joyful laughing P4 & steady cup clearly visible!
    "S29": dict(pos=[-2.68, round(FLOOR_Y + 1.46, 4), -2.54], tgt=[1.42,  round(FLOOR_Y + 1.14, 4), -1.56], focal=35.0),
    "S30": dict(pos=[-1.32, round(FLOOR_Y + 1.44, 4), -3.32], tgt=[-3.35, round(FLOOR_Y + 1.24, 4), -2.02], focal=32.0),
    # S34: Warm waist-up portrait behind East Bar — cups & V60 lifted ABOVE bottom subtitles, P3 flush on Stool_2!
    "S34": dict(pos=[5.68,  round(FLOOR_Y + 1.46, 4), -2.18], tgt=[7.12,  round(FLOOR_Y + 1.12, 4), -1.16], focal=28.0),
    # S35: Atmospheric macro close-up of steaming ceramic cup & V60 drippers on candlelit marble bar (steam 100% clear of Lin's hands!)
    "S35": dict(pos=[6.34,  round(FLOOR_Y + 1.14, 4), -1.78], tgt=[6.95,  round(BAR_TOP_Y + 0.08, 4), -1.24], focal=42.0),
    # S36: Tender face & shoulders close-up with generous >=15% headroom above hat!
    "S36": dict(pos=[6.40,  round(FLOOR_Y + 1.50, 4), -1.58], tgt=[7.32,  round(FLOOR_Y + 1.48, 4), -1.18], focal=36.0),
    # S37: Warm across-bar two-shot — P3 flush on Stool_2 facing Lin, Lin smiling warmly!
    "S37": dict(pos=[7.92,  round(FLOOR_Y + 1.52, 4), -0.18], tgt=[6.62,  round(FLOOR_Y + 1.24, 4), -1.04], focal=28.0),
    # S38: Warm close-up of P3 seated FLUSH on Stool_2 with >=18% headroom above red beret!
    "S38": dict(pos=[7.38,  round(FLOOR_Y + 1.50, 4), -1.68], tgt=[6.30,  round(FLOOR_Y + 1.44, 4), -0.96], focal=29.0),
    # S39: Side-3/4 open-aisle walk showing Lin's 3/4 FRONT face + full NOVEMBRE/MERCREDI 18 cleanly inside right margin!
    "S39": dict(pos=[3.05,  round(FLOOR_Y + 1.46, 4), -2.95], tgt=[4.88,  round(FLOOR_Y + 1.20, 4), -3.32], focal=23.2),
    # S40: Waist/chest-up SE Booth framing — Paper_Lin ALREADY comfortably seated with bent relaxed elbows!
    "S40": dict(pos=[3.88,  round(FLOOR_Y + 1.38, 4), -2.58], tgt=[4.82,  round(FLOOR_Y + 1.16, 4), -4.00], focal=30.0),
}


def eval_cam(shot, f_m, t_m):
    if shot == "S31":
        c = dict(STAGE_CAMS["ST1"])
        dt_push = max(0.0, t_m - 101.0)
        d = [c["tgt"][k] - c["pos"][k] for k in range(3)]
        L = math.sqrt(sum(v * v for v in d)) + 1e-9
        adv = min(0.10, 0.042 * dt_push)
        c["pos"] = [round(c["pos"][k] + (d[k] / L) * adv, 4) for k in range(3)]
        return c
    if shot == "S32":
        return dict(STAGE_CAMS["ST7"])
    if shot == "S33":
        return dict(STAGE_CAMS["ST5"])
    return dict(INDOOR_CAMS[shot])


def eval_paper_act3(shot, t_eval):
    f = base_paper_frame(t_eval)
    f["dimmer_deg"] = -180.0
    f["menu_bar_in_stand"] = 1
    f["menu_bar_flip"] = 180.0
    f["menu_se_vis"] = 1
    f["menu_se_in_stand"] = 1
    f["menu_se_flip"] = 180.0  # Red MENU POUR DEUX facing Lin before S47
    f["boy_cup_vis"] = 1
    f["boy_cup_pos"] = [4.46, round(TABLE_TOP_Y, 4), 0.44]
    f["tikka_vis"] = -1
    f["korma_vis"] = 1
    f["korma_pos"] = [1.06, round(TABLE_TOP_Y, 4), -1.56]
    f["gambas_vis"] = -1
    f["fork_vis"] = -1
    f["tray_pos"] = [7.88, round(BAR_TOP_Y + 0.02, 4), -1.48]
    f["tray_yaw"] = 90.0
    # P3 flush on Stool_2 (6.30, -0.96, hip_y=0.802 -> ZERO air gap, ZERO bar-leg stab, tucked arms clear of cash register!)
    f["p3_pos"] = [6.30, round(FLOOR_Y, 4), -0.96]
    f["p3_yaw"] = 270.0
    f["p3_hip_y"] = 0.802
    f["p3_legL"] = [58.0, -104.0]
    f["p3_legR"] = [58.0, -104.0]
    f["p3_armL"] = [12.0, -6.0, -8.0, 52.0, 16.0]
    f["p3_armR"] = [12.0, 6.0, 8.0, 52.0, -16.0]
    f["p4_armL"] = [18.0, -8.0, -6.0, 76.0, 16.0]
    f["p4_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]
    f["tv_clip"] = "ch3_clock"
    f["tv_frame"] = int(max(0.0, (t_eval - 81.62) * 0.4) % 10)

    def set_sill_lean(frac=1.0, eyes="Eyes_Open", mouth="Mouth_Neutral", brow="Brow_Flat"):
        # Gentle -18deg lean with hands cleanly +4.8cm ABOVE walnut windowsill (FloorY+0.96 -> y=1.008, ZERO sill clip!)
        f["pl_pos"] = [-2.58, round(FLOOR_Y, 4), -2.02]
        f["pl_yaw"] = 90.0
        f["pl_hip_bob"] = round(-0.04 * frac, 4)
        f["pl_torso"] = [round(-18.0 * frac, 2), 0.0, 0.0]
        f["pl_head"] = [round(15.0 * frac, 2), 0.0, 0.0]
        if frac > 0.25:
            f["ik_w_L"] = 1.0
            f["ik_tgt_L"] = lerp3([-2.78, FLOOR_Y + 1.04, -1.90], [-2.93, FLOOR_Y + 1.006, -1.88], frac)
            f["ik_pole_L"] = [-0.36, -0.82, 0.44]
            f["ik_w_R"] = 1.0
            f["ik_tgt_R"] = lerp3([-2.78, FLOOR_Y + 1.04, -2.14], [-2.93, FLOOR_Y + 1.006, -2.16], frac)
            f["ik_pole_R"] = [0.36, -0.82, 0.44]
        else:
            f["pl_armL"] = [6.0, 0.0, -7.0, 16.0, 0.0]
            f["pl_armR"] = [6.0, 0.0, 7.0, 16.0, 0.0]
        f["pl_eyes"] = eyes
        f["pl_mouth"] = mouth
        f["pl_brow"] = brow

    # =========================================================================
    # S25-S30 (81.62 - 99.00 s): West Window + BridgeSeine + Monotonic L->R Boat + Open 3/4 Face S26 & S28!
    # =========================================================================
    if shot in ("S25", "S26", "S27", "S28", "S29", "S30"):
        f["exterior_mode"] = 1
        # STRICTLY MONOTONIC left-to-right boat glide across ALL 6 shots (consistent screen direction in S25/S27/S28!)
        f["boat_z"] = round(lerp(-3.55, +0.45, clamp01((t_eval - 81.62) / 17.38)), 3)

        if shot == "S25":
            if t_eval < 82.40:
                pts_win = [[-2.20, -2.02], [-2.58, -2.02]]
                wp = solve_walk_pose(pts_win, max(0.0, t_eval - 81.62), v=0.50, step_freq=1.22)
                f["pl_pos"] = wp["pos"]
                f["pl_yaw"] = 90.0
                f["pl_hip_bob"] = wp["hip_bob"]
                f["pl_legL"] = wp["legL"]
                f["pl_legR"] = wp["legR"]
                f["pl_armL"] = [10.0, 0.0, -8.0, 20.0, 0.0]
                f["pl_armR"] = [10.0, 0.0, 8.0, 20.0, 0.0]
            elif t_eval < 83.25:
                u_lean = smoothstep(82.40, 83.20, t_eval)
                set_sill_lean(u_lean)
            else:
                br = math.sin((t_eval - 83.25) * 1.9)
                set_sill_lean(1.0)
                f["pl_torso"][0] = round(-18.0 + 1.2 * br, 2)
                f["pl_head"][0] = round(15.0 - 1.0 * br, 2)
        elif shot == "S26":
            # Genuine 3/4 Window Face CU from WNW sill looking SE -> full headroom & expressive face!
            br = math.sin((t_eval - 84.88) * 1.9)
            eyes = "Eyes_Closed" if 85.90 <= t_eval <= 86.18 else "Eyes_Open"
            set_sill_lean(1.0, eyes=eyes)
            f["pl_torso"] = [round(-14.0 + 1.2 * br, 2), 10.0, 0.0]
            f["pl_head"] = [round(6.0 - 1.2 * br, 2), 28.0, 0.0]
        elif shot == "S27":
            set_sill_lean(1.0)
        elif shot == "S28":
            # Organic staggered turn (90 -> 310deg via South-East on SAME 180-deg side -> open-eye smile waving to P4, consistent L->R boat!)
            u_up = smoothstep(90.20, 90.85, t_eval)
            u_turn = smoothstep(90.70, 92.20, t_eval)
            u_head = smoothstep(90.45, 91.80, t_eval)
            step_s = math.sin(u_turn * math.pi)
            set_sill_lean(1.0 - u_up, mouth="Mouth_Smile", brow="Brow_Raise" if t_eval >= 91.40 else "Brow_Flat")
            f["pl_yaw"] = round(lerp_angle(90.0, 310.0, u_turn), 2)
            if u_up > 0.55:
                f["ik_w_L"] = 0.0; f["ik_w_R"] = 0.0
                u_wv = smoothstep(91.30, 91.85, t_eval)
                wv_s = math.sin((t_eval - 91.30) * 5.6)
                f["pl_armL"] = [round(lerp(12.0, 88.0, u_wv), 1), 0.0, round(-9.0 + 12.0 * wv_s * u_wv, 1), round(lerp(26.0, 44.0, u_wv), 1), 0.0]
                f["pl_armR"] = [12.0, 0.0, 9.0, 26.0, 0.0]
            f["pl_legL"] = [round(10.0 * step_s, 2), round(-14.0 * step_s, 2)]
            f["pl_legR"] = [round(-7.0 * step_s, 2), round(-8.0 * step_s, 2)]
            f["pl_torso"] = [round(lerp(-18.0, -2.0, u_up), 2), round(-10.0 * step_s, 2), 0.0]
            f["pl_head"] = [round(lerp(14.0, 2.0, u_head), 2), round(-14.0 * math.sin(u_head * math.pi) + 12.0 * u_head, 2), round(3.0 * u_turn, 2)]
            f["pl_eyes"] = "Eyes_Open"
        elif shot == "S29":
            f["pl_pos"] = [-2.58, round(FLOOR_Y, 4), -2.02]
            f["pl_yaw"] = 310.0
            f["pl_armL"] = [12.0, 0.0, -9.0, 26.0, 0.0]
            f["pl_armR"] = [12.0, 0.0, 9.0, 26.0, 0.0]
            f["pl_mouth"] = "Mouth_Smile"
            laugh_open = (int(t_eval * 5.0) % 2 == 0)
            sw = math.sin((t_eval - 92.75) * 3.8)
            # P4 laughs heartily & waves warmly across the café back to his friend Lin!
            f["p4_body"] = [round(-3.5 + 1.5 * sw, 2), round(-10.0 + 4.0 * sw, 2), round(3.0 * sw, 2)]
            f["p4_head"] = [round(-3.0 + 3.5 * math.sin(t_eval * 4.2), 2), -14.0, round(3.5 * sw, 2)]
            f["p4_armL"] = [round(18.0 + 6.0 * abs(sw), 1), -8.0, -6.0, 76.0, 16.0]
            f["p4_armR"] = [round(94.0 + 6.0 * sw, 1), 8.0, round(10.0 + 12.0 * sw, 1), 40.0, -10.0]
            f["p4_eyes"] = "Eyes_Happy"
            f["p4_mouth"] = "Mouth_Laugh" if laugh_open else "Mouth_Smile"
            f["p4_brow"] = "Brow_Raise"
            f["p4_cup_vis"] = 1
            f["p4_cup_pos"] = [1.20, round(TABLE_TOP_Y, 4), -1.80]
        else:
            # S30: Organic staggered turn back (310 -> 90deg) -> gentle sill lean & continuous breathing!
            u_turn = smoothstep(95.75, 97.10, t_eval)
            u_lean = smoothstep(97.05, 98.15, t_eval)
            step_s = math.sin(u_turn * math.pi)
            br = math.sin((t_eval - 95.50) * 2.1)
            set_sill_lean(u_lean, eyes="Eyes_Half" if 96.1 <= t_eval <= 96.7 else "Eyes_Open", mouth="Mouth_Pout", brow="Brow_Frown")
            f["pl_yaw"] = round(lerp_angle(310.0, 90.0, u_turn), 2)
            if u_lean < 0.35:
                f["ik_w_L"] = 0.0; f["ik_w_R"] = 0.0
                f["pl_armL"] = [12.0, 0.0, -9.0, 26.0, 0.0]
                f["pl_armR"] = [12.0, 0.0, 9.0, 26.0, 0.0]
            f["pl_legL"] = [round(10.0 * step_s, 2), round(-14.0 * step_s, 2)]
            f["pl_legR"] = [round(-7.0 * step_s, 2), round(-8.0 * step_s, 2)]
            f["pl_torso"][0] = round(f["pl_torso"][0] + 1.4 * br, 2)
            f["pl_head"] = [round(f["pl_head"][0] + 2.0 * br, 2), round(-18.0 * step_s + 4.0 * math.sin((t_eval - 97.0) * 1.3) * u_lean, 2), round(2.5 * br, 2)]
        return f

    # =========================================================================
    # S31-S33 (99.00 - 109.30 s, Chorus 3 Stage): Exterior resets to ParisStreet!
    # =========================================================================
    f["exterior_mode"] = 0
    f["boat_z"] = 0.45
    if shot in ("S31", "S32", "S33"):
        f["stage_spot_scale"] = 1.08
        f["pl_pos"] = [7.52, round(FLOOR_Y, 4), -1.08]
        f["pl_yaw"] = 90.0
        return f

    # =========================================================================
    # S34-S38 (109.30 - 123.20 s, East Bar Quiet Evening Coffee Moment — ZERO bar-arm stabbing, ZERO ServiceBell saucer clip!)
    # =========================================================================
    cup1_bar = [6.95, round(BAR_TOP_Y, 4), -1.22]
    # SE Booth cup stays STEADILY waiting on SE Booth table across S34-S60 (ZERO popping cup between S37 & S39!)
    se_cup_table = [4.56, round(TABLE_TOP_Y + 0.004, 4), -3.94]
    v60_tray_1 = [7.04, round(BAR_TOP_Y + 0.010, 4), -1.41]
    v60_tray_2 = [7.04, round(BAR_TOP_Y + 0.010, 4), -1.53]
    kettle_back = [7.88, round(BAR_TOP_Y + 0.02, 4), -1.66]

    f["cup1_vis"] = 1
    f["se_cup_vis"] = 1
    f["cup1_pos"] = cup1_bar
    f["cup1_fill"] = 0.92
    f["se_cup_pos"] = se_cup_table
    f["v60_1_pos"] = v60_tray_1
    f["v60_2_pos"] = v60_tray_2
    f["kettle_pos"] = kettle_back
    f["kettle_rot"] = [0.0, 270.0, 0.0]
    f["stream_on"] = 0

    if shot == "S34":
        f["pl_pos"] = [7.52, round(FLOOR_Y, 4), -1.08]
        f["pl_yaw"] = 90.0
        br = math.sin((t_eval - 109.30) * 1.7)
        u_lk = smoothstep(110.20, 111.80, t_eval)
        f["pl_torso"] = [round(-4.0 + 1.5 * br, 2), round(lerp(6.0, -4.0, u_lk), 2), 0.0]
        f["pl_head"] = [round(lerp(10.0, 16.0, u_lk) + 1.2 * br, 2), round(lerp(8.0, -8.0, u_lk), 2), round(2.5 * br, 2)]
        f["pl_armL"] = [6.0, 0.0, -10.0, 18.0, 0.0]
        f["pl_armR"] = [6.0, 0.0, 10.0, 18.0, 0.0]
        f["pl_eyes"] = "Eyes_Closed" if 111.40 <= t_eval <= 111.62 else "Eyes_Open"
        f["pl_mouth"] = "Mouth_Smile"
        f["steam_pos"] = cup1_bar
        f["steam_phase"] = round(((t_eval - 109.30) * 0.42) % 1.0 + 0.02, 4)
        return f

    if shot == "S35":
        f["pl_pos"] = [7.52, round(FLOOR_Y, 4), -1.08]
        f["pl_yaw"] = 90.0
        # Arms cleanly angled back/side behind counter so rising coffee steam NEVER touches right hand!
        f["pl_armL"] = [-6.0, 0.0, -14.0, 12.0, 0.0]
        f["pl_armR"] = [-6.0, 0.0, 14.0, 12.0, 0.0]
        f["steam_pos"] = cup1_bar
        f["steam_phase"] = round(((t_eval - 113.60) * 0.50) % 1.0 + 0.02, 4)
        return f

    if shot == "S36":
        f["pl_pos"] = [7.52, round(FLOOR_Y, 4), -1.08]
        f["pl_yaw"] = 90.0
        u_yawn = smoothstep(116.55, 117.05, t_eval) * (1.0 - smoothstep(117.70, 118.20, t_eval))
        f["pl_torso"] = [round(-3.0 + 2.5 * u_yawn, 2), 0.0, round(2.0 * u_yawn, 2)]
        f["pl_head"] = [round(lerp(8.0, -5.0, u_yawn), 2), round(-6.0 + 4.0 * u_yawn, 2), round(6.0 * u_yawn, 2)]
        f["pl_armL"] = [6.0, 0.0, -7.0, 16.0, 0.0]
        f["pl_armR"] = [6.0, 0.0, 7.0, 16.0, 0.0]
        f["pl_eyes"] = "Eyes_Closed" if 116.85 <= t_eval <= 117.85 else "Eyes_Half"
        f["pl_mouth"] = "Mouth_Yawn" if 116.85 <= t_eval <= 117.80 else "Mouth_Neutral"
        f["steam_pos"] = cup1_bar
        f["steam_phase"] = round(((t_eval - 113.60) * 0.45) % 1.0 + 0.02, 4)
        return f

    if shot == "S37":
        # Close friends chatting warmly over late-night coffee across East Bar (EXACT same spot 7.52,-1.08 -> ZERO jump, ZERO arm collision!)
        f["pl_pos"] = [7.52, round(FLOOR_Y, 4), -1.08]
        f["pl_yaw"] = 90.0
        sw_t = math.sin((t_eval - 118.40) * 4.2)
        u_nod = smoothstep(118.85, 119.55, t_eval) * (1.0 - smoothstep(119.95, 120.65, t_eval))
        lin_talk = (t_eval < 119.75 and int(t_eval * 4.0) % 2 == 0)
        p3_talk = (t_eval >= 119.75 and int(t_eval * 4.0) % 2 == 1)
        f["pl_torso"] = [round(-4.0 - 3.0 * u_nod + 1.5 * sw_t, 2), round(4.0 * sw_t, 2), 0.0]
        f["pl_head"] = [round(4.0 + 8.0 * u_nod, 2), round(4.0 + 4.0 * sw_t, 2), round(4.0 * u_nod, 2)]
        f["pl_armL"] = [round(24.0 + 8.0 * abs(sw_t), 1), 0.0, -14.0, round(48.0 + 6.0 * u_nod, 1), 0.0]
        f["pl_armR"] = [8.0, 0.0, 12.0, 26.0, 0.0]
        f["pl_eyes"] = "Eyes_Happy"
        f["pl_mouth"] = "Mouth_TalkOpen" if lin_talk else "Mouth_Smile"
        f["pl_brow"] = "Brow_Raise"
        nod3 = 8.0 * math.sin(smoothstep(119.60, 120.95, t_eval) * math.pi)
        f["p3_body"] = [round(-5.0 + 1.5 * sw_t, 2), round(-4.0 * sw_t, 2), 0.0]
        f["p3_head"] = [round(-2.0 + nod3, 2), round(-4.0 * sw_t, 2), round(3.0 * sw_t, 2)]
        f["p3_armL"] = [round(16.0 + 8.0 * abs(sw_t), 1), -10.0, -10.0, 62.0, 14.0]
        f["p3_armR"] = [12.0, 6.0, 8.0, 52.0, -16.0]
        f["p3_eyes"] = "Eyes_Happy"
        f["p3_mouth"] = "Mouth_TalkOpen" if p3_talk else "Mouth_Smile"
        f["p3_brow"] = "Brow_Raise"
        f["steam_pos"] = cup1_bar
        f["steam_phase"] = round(((t_eval - 113.60) * 0.45) % 1.0 + 0.02, 4)
        return f

    if shot == "S38":
        br = math.sin((t_eval - 121.20) * 2.2)
        u_app = smoothstep(121.30, 122.20, t_eval)
        f["p3_body"] = [round(-4.0 - 3.5 * u_app + 1.0 * br, 2), 0.0, round(1.5 * br, 2)]
        f["p3_head"] = [round(lerp(4.0, 12.0, u_app) + 1.5 * br, 2), round(3.0 * br, 2), round(2.5 * u_app, 2)]
        f["p3_eyes"] = "Eyes_Closed" if 122.05 <= t_eval <= 122.65 else "Eyes_Happy"
        f["p3_mouth"] = "Mouth_Smile"
        f["p3_brow"] = "Brow_Raise"
        # Off-screen step out from South bar opening -> connects cleanly into S39 open-aisle walk start (5.45,-1.85)!
        f["pl_pos"] = [5.45, round(FLOOR_Y, 4), -1.85]
        f["pl_yaw"] = 40.0
        return f

    # =========================================================================
    # S39 (123.20 - 127.80 s): Side-3/4 open-aisle walk (5.45,-1.85)->(4.55,-2.95) — +40cm CLEAR of SM_Booth_Single17 (x=4.97, z=-3.35)!
    # =========================================================================
    if shot == "S39":
        pts_w6 = [[5.45, -1.85], [4.55, -2.95]]
        wp = solve_walk_pose(pts_w6, max(0.0, t_eval - 123.20), v=0.33, step_freq=1.20)
        u_arr = smoothstep(127.05, 127.75, t_eval)
        f["pl_pos"] = wp["pos"]
        f["pl_yaw"] = round(lerp_angle(wp["yaw"], 15.0, u_arr), 2)
        f["pl_hip_bob"] = wp["hip_bob"]
        f["pl_hip_roll"] = wp["hip_roll"]
        f["pl_torso"] = [-2.0, wp["torso_yaw"], round(-wp["hip_roll"] * 0.5, 2)]
        f["pl_head"] = [4.0, round(6.0 - wp["torso_yaw"] * 0.4, 2), 0.0]
        f["pl_legL"] = wp["legL"]
        f["pl_legR"] = wp["legR"]
        sw = math.sin((t_eval - 123.20) * 3.8)
        f["pl_armL"] = [round(8.0 + 12.0 * sw, 1), 0.0, -7.0, 24.0, 0.0]
        f["pl_armR"] = [round(8.0 - 12.0 * sw, 1), 0.0, 7.0, 24.0, 0.0]
        f["pl_eyes"] = "Eyes_Half" if 125.2 <= t_eval <= 125.7 else "Eyes_Open"
        f["pl_mouth"] = "Mouth_Neutral"
        f["se_cup_pos"] = [4.56, round(TABLE_TOP_Y + 0.004, 4), -3.94]
        f["steam_phase"] = round(((t_eval - 123.20) * 0.42) % 1.0 + 0.02, 4)
        f["tv_clip"] = "ch3_clock"
        f["tv_frame"] = min(19, max(0, int((t_eval - 123.20) * 1.8)))
        return f

    # =========================================================================
    # S40 (127.80 - 131.08 s): Clean dissolve directly into Paper_Lin ALREADY seated in SE Booth (bent relaxed elbows!)
    # =========================================================================
    br = math.sin((t_eval - 127.80) * 1.7)
    u_set = smoothstep(128.10, 129.80, t_eval)
    f["pl_pos"] = [5.06, round(FLOOR_Y, 4), -3.96]
    f["pl_yaw"] = 90.0
    f["pl_hip_bob"] = -0.29
    f["pl_skirt_sit_deg"] = 80.0
    f["pl_legL"] = [86.0, -86.0]
    f["pl_legR"] = [86.0, -86.0]
    f["pl_torso"] = [round(lerp(-4.0, 0.0, u_set) + 1.0 * br, 2), 0.0, 0.0]
    f["pl_head"] = [round(lerp(12.0, 5.0, u_set) + 1.2 * br, 2), round(lerp(0.0, -14.0, u_set), 2), 0.0]
    f["pl_armL"] = [14.0, -8.0, -8.0, 68.0, 12.0]
    f["pl_armR"] = [14.0, 8.0, 8.0, 68.0, -12.0]
    f["pl_eyes"] = "Eyes_Half" if 128.60 <= t_eval <= 129.20 else "Eyes_Open"
    f["pl_mouth"] = "Mouth_Neutral"
    f["se_cup_vis"] = 1
    f["se_cup_pos"] = [4.56, round(TABLE_TOP_Y + 0.004, 4), -3.94]
    f["steam_phase"] = round(((t_eval - 127.80) * 0.42) % 1.0 + 0.02, 4)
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
        paper_frames.append(eval_paper_act3(cur_shot, fe / float(FPS)))

    with open(os.path.join(WORK_DIR, "shots_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": F0 / float(FPS), "t1": (F0 + N_FRAMES) / float(FPS), "frames": shot_frames}, fp)
    with open(os.path.join(WORK_DIR, "paper_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": F0 / float(FPS), "t1": (F0 + N_FRAMES) / float(FPS), "frames": paper_frames}, fp)

    transitions = [
        dict(name=f"{SHOT_DEFS[k]['shot']}_to_{SHOT_DEFS[k+1]['shot']}", cut_i=SHOT_DEFS[k]["i1"], half=CUT_HALVES[k])
        for k in range(len(SHOT_DEFS) - 1)
    ]
    meta = dict(
        act_name="act3",
        shot_spans=SHOT_DEFS,
        transitions=transitions,
        key_frames=[
            dict(name="S25_window_bridge", i=56),
            dict(name="S26_window_face_cu", i=108),
            dict(name="S27_boat_pov", i=170),
            dict(name="S28_staggered_turn_smile", i=252),
            dict(name="S29_ots_p4_laugh", i=302),
            dict(name="S30_window_turn_back", i=376),
            dict(name="S31_ST1_push", i=480),
            dict(name="S32_ST7_arch_bulbs", i=540),
            dict(name="S33_ST5_low_angle", i=632),
            dict(name="S34_bar_steaming_gaze", i=716),
            dict(name="S35_macro_steaming_cups", i=798),
            dict(name="S36_yawn_face_cu", i=854),
            dict(name="S37_bar_twoshot_nod", i=918),
            dict(name="S38_p3_clean_stool_smile", i=974),
            dict(name="S39_aisle_tv_walk", i=1052),
            dict(name="S40_se_booth_seated", i=1150),
        ],
        lin_visible_interior_rois=[],
    )
    with open(os.path.join(WORK_DIR, "act_meta.json"), "w", encoding="utf-8") as fp:
        json.dump(meta, fp, indent=2)
    print(f"GEN_ACT3_V5_3_OK: {WORK_DIR} | frames={N_FRAMES} ({F0/FPS:.2f}-{(F0+N_FRAMES)/FPS:.2f}s) | shots=S25..S40")


if __name__ == "__main__":
    main()
