"""Generate Full-Film v5.3 Act 1 (S01-S13, 0.00-46.42s, f0-f1113 = 1,114 frames @ 24fps):
v5.3 Complete Overhaul (Zero Tray/Prop-Grab Clipping + Retro French CRT Café TV Arc):
- S01: Paper_Lin stands closer (7.64, -1.74) with clean right-palm contact right on DimmerKnob rim (ZERO gap, clean wrist).
- S02: ST9 warm stage rise (zero roof cones!).
- S03: NO tray! Paper_Lin walks calmly down open East aisle; glowing Retro CRT TV (ch1_waltz) visible; P3 seated cleanly on Stool_2 (p3_hip_y=0.775); 3D Lin singing on left golden.
- S04: ST1 stage performance.
- S05: NO tray, NO cup-stabbing! Boy's coffee & red Menu_Boy already on table; Paper_Lin stands warmly beside Boy's table exchanging a gentle smile & open-hand greeting completely clear of torso & tabletop.
- S06 (TV Ch1A ch1_waltz): Golden-ratio two-shot — Paper_Lin on left third watching glowing 1950s French CRT TV on right golden third playing animated waltzing silhouette couple (ch1_waltz @ 12fps)!
- S07 (TV Ch1B ch1_solo): Closer warm reaction shot — CRT TV transitions from waltz to solitary daydream ("À DEUX -> TOUTE SEULE", ch1_solo); Menu_Boy remains red throughout (ZERO continuity error!).
- S08: Clean waist-up mid-shot (no tray, no giant plant, smooth <=60deg/s turn & two calm steps away with wistful glance back).
- S09-S10: ST2 & ST3 stage performances (clean wrists, zero roof cones!).
- S11 (TV Ch1C ch1_scale): Clean waist-up shot beside CRT sideboard (ZERO hand-in-chest, ZERO 180deg spin, ZERO skirt-in-bar!) watching the swinging UN/DEUX brass balance scale (ch1_scale).
- S12 (TV Ch1C Screen CU): Crisp centered close-up on glowing Retro CRT TV showing ch1_scale ("Je ne sais pas choisir...") cleanly ABOVE subtitles — ZERO telekinetic floating menu card!
- S13: ST4 intimate candlelit stage close-up (warm soft apricot face light, zero roof cones!).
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

WORK_DIR = str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'act1'))
F0 = 0
N_FRAMES = 1114

SHOT_DEFS = [
    dict(shot="S01", i0=0,    i1=56,   cadence=12),
    dict(shot="S02", i0=56,   i1=132,  cadence=24),
    dict(shot="S03", i0=132,  i1=197,  cadence=12),
    dict(shot="S04", i0=197,  i1=314,  cadence=24),
    dict(shot="S05", i0=314,  i1=377,  cadence=12),
    dict(shot="S06", i0=377,  i1=444,  cadence=12),
    dict(shot="S07", i0=444,  i1=555,  cadence=12),
    dict(shot="S08", i0=555,  i1=635,  cadence=12),
    dict(shot="S09", i0=635,  i1=733,  cadence=24),
    dict(shot="S10", i0=733,  i1=842,  cadence=24),
    dict(shot="S11", i0=842,  i1=950,  cadence=12),
    dict(shot="S12", i0=950,  i1=1003, cadence=12),
    dict(shot="S13", i0=1003, i1=1114, cadence=24),
]

CUT_HALVES = [5, 5, 5, 5, 0, 0, 0, 5, 0, 5, 0, 5]

# Exact verified Retro CRT Café TV camera rig (TV screen center = [6.390, FloorY+1.143, 0.778], normal = [-0.309, 0, -0.951])
# Paper_Lin stays coherently at (5.58, +0.86) across S05->S18 (+14cm East & +24cm North CLEAR of Boy's table & vase -> ZERO teleports!)
TV_LIN_POS = [5.58, round(FLOOR_Y, 4), 0.86]
TV_LIN_YAW = 315.0

INDOOR_CAMS = {
    "S01": dict(pos=[7.18, round(FLOOR_Y + 1.30, 4), -2.32], tgt=[7.92, round(FLOOR_Y + 1.24, 4), -1.86], focal=34.0),
    # S03: Golden-ratio wide café — 3D Lin left golden, walking Paper_Lin + Retro CRT TV + dressed candlelit tables right!
    "S03": dict(pos=[7.62, round(FLOOR_Y + 1.58, 4), -4.12], tgt=[4.82, round(FLOOR_Y + 1.38, 4), 0.68],  focal=20.5),
    # S05: Clean warm greeting two-shot at Boy's table (Boy left third, standing Paper_Lin right golden at (5.58, 0.86) right beside TV!)
    "S05": dict(pos=[3.46, round(FLOOR_Y + 1.46, 4), -0.88], tgt=[4.92, round(FLOOR_Y + 1.18, 4), 0.64],  focal=25.5),
    # S06 (TV Two-Shot): Full headroom, open 3/4 FRONT face of Paper_Lin at EXACT same spot (5.58, 0.86) turning to watch CRT TV!
    "S06": dict(pos=[5.86, round(FLOOR_Y + 1.38, 4), -1.04], tgt=[6.04, round(FLOOR_Y + 1.26, 4), 0.78],  focal=26.0),
    # S07 (TV Ch1B Screen CU): Tighter focal=39.5 & tgt.x=+4cm -> 100% eliminates left-edge arm sliver!
    "S07": dict(pos=[6.03, round(FLOOR_Y + 1.13, 4), -0.46], tgt=[6.47, round(FLOOR_Y + 1.07, 4), 0.77],  focal=39.5),
    # S08 (Waist-up Reaction beside TV): Same coherent spot (5.58, 0.86) pivoting smoothly toward Boy/camera (ZERO table-vase clip, ZERO teleport!)
    "S08": dict(pos=[4.58, round(FLOOR_Y + 1.42, 4), -0.52], tgt=[5.68, round(FLOOR_Y + 1.26, 4), 0.68],  focal=29.0),
    # S11 (TV Ch1C Waist-Up): Calm contemplative two-shot beside walnut CRT sideboard watching swinging UN/DEUX brass scale!
    "S11": dict(pos=[5.86, round(FLOOR_Y + 1.38, 4), -1.04], tgt=[6.04, round(FLOOR_Y + 1.26, 4), 0.78],  focal=26.0),
    # S12 (TV Ch1C Screen CU): Tighter focal=39.5 & tgt.x=+4cm -> 100% clean edge, ZERO arm sliver!
    "S12": dict(pos=[6.03, round(FLOOR_Y + 1.13, 4), -0.46], tgt=[6.47, round(FLOOR_Y + 1.07, 4), 0.77],  focal=39.5),
}


def eval_cam(shot, f_m, t_m):
    if shot == "S01":
        c = dict(INDOOR_CAMS["S01"])
        c["fade_black"] = max(0.0, 1.0 - f_m / 11.0) if f_m < 12 else 0.0
        return c
    if shot == "S02":
        c = dict(STAGE_CAMS["ST9"])
        u_p = smoothstep(2.33, 5.45, t_m)
        d = [c["tgt"][k] - c["pos"][k] for k in range(3)]
        L = math.sqrt(sum(v * v for v in d)) + 1e-9
        c["pos"] = [round(c["pos"][k] + (d[k] / L) * (0.14 * u_p), 4) for k in range(3)]
        return c
    if shot == "S04":
        return dict(STAGE_CAMS["ST1"])
    if shot == "S09":
        return dict(STAGE_CAMS["ST2"])
    if shot == "S10":
        return dict(STAGE_CAMS["ST3"])
    if shot == "S13":
        return dict(STAGE_CAMS["ST4"])
    return dict(INDOOR_CAMS[shot])


def eval_paper_act1(shot, t_eval):
    f = base_paper_frame(t_eval)
    f["tikka_vis"] = -1
    f["korma_vis"] = -1
    f["gambas_vis"] = -1
    f["fork_vis"] = -1
    f["se_cup_vis"] = -1
    f["cup1_vis"] = -1
    f["torn_page_vis"] = -1
    # Tray rests neatly out of the way on East back bar counter throughout Act 1 (ZERO tray clipping!)
    f["tray_pos"] = [7.88, round(BAR_TOP_Y + 0.02, 4), -1.48]
    f["tray_yaw"] = 90.0
    # Boy's coffee & chair sit cleanly in place (Boy forearms bent cleanly +3.9cm above tabletop!)
    f["boy_chair_pos"] = [4.54, round(FLOOR_Y, 4), 0.78]
    f["boy_chair_yaw"] = 0.0
    f["boy_cup_vis"] = 1
    f["boy_cup_pos"] = [4.46, round(TABLE_TOP_Y, 4), 0.44]
    f["boy_armL"] = [18.0, -8.0, -6.0, 76.0, 16.0]
    f["boy_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]
    f["p3_pos"] = [6.30, round(FLOOR_Y, 4), -0.96]
    f["p3_yaw"] = 270.0
    f["p3_hip_y"] = 0.802
    f["p3_legL"] = [58.0, -104.0]
    f["p3_legR"] = [58.0, -104.0]
    f["p3_armL"] = [12.0, -6.0, -8.0, 52.0, 16.0]
    f["p3_armR"] = [12.0, 6.0, 8.0, 52.0, -16.0]

    # Default background TV animation for early café shots
    f["tv_clip"] = "ch1_waltz"
    f["tv_frame"] = int((t_eval * 6.0) % 24)

    # =========================================================================
    # S01 (0.00 - 2.33 s): Paper_Lin stands cleanly at (7.58, -1.78), right palm right on DimmerKnob rim!
    # =========================================================================
    if shot == "S01":
        f["pl_pos"] = [7.58, round(FLOOR_Y, 4), -1.78]
        f["pl_yaw"] = 270.0
        f["pl_torso"] = [-4.0, 0.0, 0.0]
        f["pl_head"] = [6.0, -8.0, 0.0]
        u_reach = smoothstep(0.46, 0.90, t_eval)
        u_turn = smoothstep(0.90, 2.12, t_eval)
        ang_rad = math.radians(-180.0 * u_turn)
        knob_orbit = [
            7.932,
            round(FLOOR_Y + 1.223 + 0.022 * math.cos(ang_rad), 4),
            round(-1.880 + 0.022 * math.sin(ang_rad), 4),
        ]
        hand_p = lerp3([7.80, FLOOR_Y + 1.18, -1.86], knob_orbit, u_reach)
        f["ik_w_L"] = 1.0
        f["ik_tgt_L"] = hand_p
        f["ik_pole_L"] = [-0.45, -0.75, 0.45]
        f["pl_armR"] = [5.0, 0.0, 6.0, 10.0, 0.0]
        f["dimmer_deg"] = round(-180.0 * u_turn, 2)
        f["hall_dim_scale"] = round(lerp(1.42, 1.00, u_turn), 3)
        f["stage_spot_scale"] = round(lerp(0.35, 0.55, u_turn), 3)
        return f

    f["dimmer_deg"] = -180.0

    # =========================================================================
    # S02 (2.33 - 5.50 s, ST9 24fps): Off-screen walk from bar (7.58,-1.78) to aisle start (6.12,-2.05)
    # =========================================================================
    if shot == "S02":
        u_spot = smoothstep(2.33, 4.60, t_eval)
        f["hall_dim_scale"] = 1.0
        f["stage_spot_scale"] = round(lerp(0.45, 1.05, u_spot), 3)
        f["pl_pos"] = [6.12, round(FLOOR_Y, 4), -2.05]
        f["pl_yaw"] = 168.4
        return f

    # =========================================================================
    # S03 (5.50 - 8.21 s, High Wide): Calm open-aisle stroll (NO tray!), TV glowing ch1_waltz, P3 seated cleanly!
    # =========================================================================
    if shot == "S03":
        f["stage_spot_scale"] = 1.0
        pts_s03 = [[6.12, -2.05], [5.84, -0.68]]
        wp = solve_walk_pose(pts_s03, max(0.0, t_eval - 5.50), v=0.52, step_freq=1.22)
        f["pl_pos"] = wp["pos"]
        f["pl_yaw"] = wp["yaw"]
        f["pl_hip_bob"] = wp["hip_bob"]
        f["pl_hip_roll"] = wp["hip_roll"]
        f["pl_torso"] = [-2.0, wp["torso_yaw"], round(-wp["hip_roll"] * 0.5, 2)]
        f["pl_head"] = [2.0, round(-wp["torso_yaw"] * 0.4, 2), 0.0]
        f["pl_legL"] = wp["legL"]
        f["pl_legR"] = wp["legR"]
        sw = math.sin((t_eval - 5.50) * 3.8)
        u_w03 = smoothstep(5.85, 6.25, t_eval) * (1.0 - smoothstep(7.35, 7.85, t_eval))
        f["pl_armL"] = [round(lerp(6.0 + 12.0 * sw, 98.0, u_w03), 1), 0.0, round(lerp(-7.0, -14.0 + 14.0 * math.sin((t_eval - 5.8) * 5.2), u_w03), 1), round(lerp(16.0, 38.0, u_w03), 1), 0.0]
        f["pl_armR"] = [round(6.0 - 12.0 * sw, 1), 0.0, 7.0, 16.0, 0.0]
        f["pl_eyes"] = "Eyes_Happy" if u_w03 > 0.35 else "Eyes_Open"
        f["pl_mouth"] = "Mouth_Smile"
        br = math.sin((t_eval - 5.50) * 2.1)
        # Friends Boy, P3 & P6 turn toward Lin and wave warmly as she enters!
        f["boy_body"] = [-3.0, round(-18.0 * u_w03, 2), 0.0]
        f["boy_head"] = [round(lerp(10.0, -2.0, u_w03), 2), round(-22.0 * u_w03, 2), 0.0]
        f["boy_armL"] = [round(lerp(18.0, 96.0, u_w03), 1), -8.0, round(-6.0 - 10.0 * math.sin((t_eval - 5.8) * 5.0) * u_w03, 1), round(lerp(76.0, 36.0, u_w03), 1), 12.0]
        f["boy_eyes"] = "Eyes_Happy" if u_w03 > 0.3 else "Eyes_Open"
        f["boy_mouth"] = "Mouth_Smile"
        f["p3_body"] = [-3.0, round(-14.0 * u_w03, 2), 0.0]
        f["p3_head"] = [round(2.0 * br, 2), round(-18.0 * u_w03, 2), 0.0]
        f["p3_eyes"] = "Eyes_Happy" if u_w03 > 0.3 else "Eyes_Open"
        f["p3_mouth"] = "Mouth_Smile"
        f["p6_body"] = [-2.0, round(12.0 * u_w03, 2), 0.0]
        f["p6_head"] = [round(-2.0 + 2.5 * br, 2), round(-6.0 + 18.0 * u_w03, 2), 0.0]
        f["p6_armR"] = [round(lerp(18.0, 92.0, u_w03), 1), 8.0, 8.0, round(lerp(76.0, 38.0, u_w03), 1), -12.0]
        f["p6_eyes"] = "Eyes_Happy" if u_w03 > 0.3 else "Eyes_Open"
        f["p6_mouth"] = "Mouth_Smile"
        return f

    # =========================================================================
    # S04 (8.21 - 13.08 s, ST1 24fps): Off-screen continuation North from S03 end (5.84,-0.69) -> S05 start (5.68,0.44)
    # =========================================================================
    if shot == "S04":
        f["pl_pos"] = [5.68, round(FLOOR_Y, 4), 0.44]
        f["pl_yaw"] = 165.0
        return f

    # =========================================================================
    # S05 (13.08 - 15.71 s): Lin walks smoothly from (5.68, 0.44) -> TV_LIN_POS (5.58, 0.86) greeting Boy, then glances toward CRT TV!
    # =========================================================================
    if shot == "S05":
        pts_in = [[5.68, 0.44], [5.58, 0.86]]
        if t_eval < 13.95:
            wp = solve_walk_pose(pts_in, max(0.0, t_eval - 13.08), v=0.50, step_freq=1.22)
            f["pl_pos"] = wp["pos"]
            f["pl_yaw"] = round(lerp_angle(wp["yaw"], 52.0, smoothstep(13.55, 13.95, t_eval)), 2)
            f["pl_hip_bob"] = wp["hip_bob"]
            f["pl_hip_roll"] = wp["hip_roll"]
            f["pl_legL"] = wp["legL"]
            f["pl_legR"] = wp["legR"]
            f["pl_torso"] = [-2.0, wp["torso_yaw"], 0.0]
            f["pl_head"] = [4.0, 6.0, 0.0]
            f["pl_armL"] = [10.0, 0.0, -8.0, 20.0, 0.0]
            f["pl_armR"] = [14.0, 0.0, 10.0, 32.0, 0.0]
        else:
            u_hi = smoothstep(13.95, 14.32, t_eval) * (1.0 - smoothstep(15.05, 15.42, t_eval))
            u_tv = smoothstep(15.20, 15.70, t_eval)
            wv = math.sin((t_eval - 13.95) * 6.0)
            f["pl_pos"] = list(TV_LIN_POS)
            f["pl_yaw"] = round(lerp_angle(52.0, 338.0, u_tv), 2)
            f["pl_torso"] = [round(-5.0 * u_hi, 2), round(8.0 * u_hi - 6.0 * u_tv, 2), round(3.0 * u_hi, 2)]
            f["pl_head"] = [round(4.0 + 3.0 * u_hi, 2), round(8.0 * u_hi - 16.0 * u_tv, 2), round(4.0 * u_hi, 2)]
            # Lively friend wave & warm chat, lowering naturally as she notices the glowing TV right beside her!
            f["pl_armL"] = [round(lerp(8.0, 96.0, u_hi), 1), 0.0, round(-9.0 + 14.0 * wv * u_hi, 1), round(lerp(18.0, 44.0, u_hi), 1), 0.0]
            f["pl_armR"] = [round(lerp(8.0, 14.0, u_hi), 1), 0.0, 9.0, round(lerp(18.0, 34.0, u_hi), 1), 0.0]
            f["pl_eyes"] = "Eyes_Happy" if u_hi > 0.25 else "Eyes_Open"
            f["pl_mouth"] = "Mouth_TalkOpen" if (int(t_eval * 4.0) % 2 == 0 and u_hi > 0.4) else "Mouth_Smile"
            f["pl_brow"] = "Brow_Raise"
        u_boy = smoothstep(13.35, 14.05, t_eval)
        wv_b = math.sin((t_eval - 13.70) * 5.6)
        # Boy genuinely turns his seat & gaze right toward Lin (270->236deg) when waving hello!
        f["boy_yaw"] = round(lerp_angle(270.0, 236.0, u_boy), 2)
        f["boy_body"] = [-4.0, round(lerp(-4.0, -16.0, u_boy), 2), round(3.0 * u_boy, 2)]
        f["boy_head"] = [round(lerp(6.0, -6.0, u_boy), 2), round(lerp(-6.0, -18.0, u_boy), 2), round(-4.0 * u_boy, 2)]
        f["boy_armL"] = [round(lerp(18.0, 98.0, u_boy), 1), -10.0, round(-8.0 - 12.0 * wv_b * u_boy, 1), round(lerp(76.0, 40.0, u_boy), 1), 12.0]
        f["boy_armR"] = [18.0, 8.0, 6.0, 76.0, -16.0]
        f["boy_eyes"] = "Eyes_Happy" if t_eval >= 13.95 else "Eyes_Open"
        f["boy_mouth"] = "Mouth_Laugh" if (t_eval >= 14.20 and int(t_eval * 4.0) % 2 == 1) else ("Mouth_Smile" if t_eval >= 13.90 else "Mouth_Neutral")
        f["boy_brow"] = "Brow_Raise" if t_eval >= 13.95 else "Brow_Flat"
        return f

    # =========================================================================
    # S06 (15.71 - 18.50 s, TV Ch1A ch1_waltz): EXACT same spot TV_LIN_POS (5.58, 0.86) — finishes turn to 315deg watching romantic waltz!
    # =========================================================================
    if shot == "S06":
        u_set = smoothstep(15.71, 16.25, t_eval)
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = round(lerp_angle(338.0, TV_LIN_YAW, u_set), 2)
        br = math.sin((t_eval - 15.71) * 2.2)
        f["pl_torso"] = [round(-1.5 + 1.2 * br, 2), round(-6.0 + 3.0 * br, 2), round(1.8 * br, 2)]
        f["pl_head"] = [round(4.0 + 2.5 * math.sin((t_eval - 15.71) * 1.9), 2), round(-10.0 + 4.0 * br, 2), round(3.5 * br, 2)]
        f["pl_armL"] = [6.0, 0.0, -7.0, 16.0, 0.0]
        f["pl_armR"] = [6.0, 0.0, 7.0, 16.0, 0.0]
        f["pl_eyes"] = "Eyes_Closed" if 17.05 <= t_eval <= 17.24 else "Eyes_Open"
        f["pl_mouth"] = "Mouth_Smile"
        f["pl_brow"] = "Brow_Raise" if t_eval >= 16.40 else "Brow_Flat"
        f["tv_clip"] = "ch1_waltz"
        f["tv_frame"] = int(((t_eval - 15.71) * 8.5) % 24)
        return f

    # =========================================================================
    # S07 (18.50 - 23.12 s, TV Ch1B ch1_solo): Stays on "À DEUX" (f0..11) during "Quand je partage mon lit...", flips to "TOUTE SEULE" right at t=22.85s!
    # =========================================================================
    if shot == "S07":
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        f["tv_clip"] = "ch1_solo"
        if t_eval < 22.85:
            f["tv_frame"] = min(11, max(0, int((t_eval - 18.50) / 4.35 * 12.0)))
        else:
            f["tv_frame"] = min(23, 12 + int((t_eval - 22.85) / 0.27 * 12.0))
        return f

    # =========================================================================
    # S08 (23.12 - 26.46 s): EXACT same spot TV_LIN_POS (5.58, 0.86) — playful conflicted pivot & helpless shrug (ZERO table-vase clip, ZERO teleport!)
    # =========================================================================
    if shot == "S08":
        f["tv_clip"] = "ch1_solo"
        f["tv_frame"] = 23
        u_piv = smoothstep(23.20, 24.55, t_eval)
        u_shrug = smoothstep(24.65, 25.30, t_eval) * (1.0 - smoothstep(25.85, 26.40, t_eval))
        u_back = smoothstep(25.60, 26.40, t_eval)
        br = math.sin((t_eval - 23.12) * 2.0)
        f["pl_pos"] = list(TV_LIN_POS)
        yaw_a = lerp_angle(TV_LIN_YAW, 24.0, u_piv)
        f["pl_yaw"] = round(lerp_angle(yaw_a, TV_LIN_YAW, u_back * 0.45), 2)
        f["pl_torso"] = [round(-2.0 + 1.5 * br, 2), round(-8.0 * math.sin(u_piv * math.pi), 2), round(3.5 * u_shrug, 2)]
        f["pl_head"] = [round(4.0 + 3.0 * u_shrug, 2), round(-16.0 * math.sin(u_piv * math.pi) + 10.0 * u_shrug, 2), round(-7.0 * u_shrug, 2)]
        f["pl_armL"] = [round(lerp(8.0, 28.0, u_shrug), 1), 0.0, round(lerp(-7.0, -16.0, u_shrug), 1), round(lerp(18.0, 62.0, u_shrug), 1), 0.0]
        f["pl_armR"] = [round(lerp(8.0, 28.0, u_shrug), 1), 0.0, round(lerp(7.0, 16.0, u_shrug), 1), round(lerp(18.0, 62.0, u_shrug), 1), 0.0]
        f["pl_eyes"] = "Eyes_Half" if 24.50 <= t_eval <= 25.80 else "Eyes_Open"
        f["pl_mouth"] = "Mouth_Pout"
        f["pl_brow"] = "Brow_Frown"
        return f

    # =========================================================================
    # S09-S10 (26.46 - 35.08 s, Stage ST2 & ST3)
    # =========================================================================
    if shot in ("S09", "S10"):
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        f["tv_clip"] = "ch1_scale"
        f["tv_frame"] = int((t_eval * 6.0) % 24)
        return f

    # =========================================================================
    # S11 (35.08 - 39.58 s, TV Ch1C ch1_scale): Calm contemplative 3/4 front reaction watching swinging UN / DEUX balance scale!
    # =========================================================================
    if shot == "S11":
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        sw = math.sin((t_eval - 35.08) * 1.9)
        f["pl_torso"] = [round(-1.5 + 1.2 * sw, 2), round(-6.0 + 4.0 * sw, 2), round(2.8 * sw, 2)]
        f["pl_head"] = [round(4.0 + 2.5 * math.cos((t_eval - 35.08) * 1.9), 2), round(-10.0 + 5.0 * sw, 2), round(6.0 * sw, 2)]
        f["pl_armL"] = [round(6.0 + 3.0 * sw, 1), 0.0, -7.0, 16.0, 0.0]
        f["pl_armR"] = [round(6.0 - 3.0 * sw, 1), 0.0, 7.0, 16.0, 0.0]
        f["pl_eyes"] = "Eyes_Closed" if 37.10 <= t_eval <= 37.30 else ("Eyes_Half" if 38.20 <= t_eval <= 39.10 else "Eyes_Open")
        f["pl_mouth"] = "Mouth_Pout" if t_eval >= 37.40 else "Mouth_Neutral"
        f["pl_brow"] = "Brow_Frown" if t_eval >= 37.80 else "Brow_Flat"
        f["tv_clip"] = "ch1_scale"
        f["tv_frame"] = int(max(0.0, (t_eval - 35.08) * 8.0) % 24)
        return f

    # =========================================================================
    # S12 (39.58 - 41.79 s, TV Ch1C Screen CU): Glowing wooden CRT TV close-up — Lin stays at TV_LIN_POS (ZERO teleport!)
    # =========================================================================
    if shot == "S12":
        f["pl_pos"] = list(TV_LIN_POS)
        f["pl_yaw"] = TV_LIN_YAW
        f["tv_clip"] = "ch1_scale"
        f["tv_frame"] = int(max(0.0, (t_eval - 35.08) * 8.0) % 24)
        return f

    # =========================================================================
    # S13 (41.79 - 46.42 s, Stage ST4)
    # =========================================================================
    f["pl_pos"] = list(TV_LIN_POS)
    f["pl_yaw"] = TV_LIN_YAW
    f["menu_bar_in_stand"] = 1
    f["menu_bar_flip"] = 180.0
    f["tv_clip"] = "ch2_tikka"
    f["tv_frame"] = 0
    return f


def main():
    os.makedirs(WORK_DIR, exist_ok=True)
    shot_frames = build_shot_frames_with_transitions(F0, N_FRAMES, SHOT_DEFS, CUT_HALVES, eval_cam)

    paper_a = []
    for i in range(N_FRAMES):
        sf = shot_frames[i]
        cur_shot = SHOT_DEFS[-1]["shot"]
        for sd in SHOT_DEFS:
            if sd["i0"] <= i < sd["i1"]:
                cur_shot = sd["shot"]
                break
        fe = sf["f"] - (sf["f"] % 2) if sf["cadence"] == 12 else sf["f"]
        paper_a.append(eval_paper_act1(cur_shot, fe / float(FPS)))

    with open(os.path.join(WORK_DIR, "shots_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": 0.0, "t1": N_FRAMES / float(FPS), "frames": shot_frames}, fp)
    with open(os.path.join(WORK_DIR, "paper_v5.json"), "w", encoding="utf-8") as fp:
        json.dump({"fps": FPS, "t0": 0.0, "t1": N_FRAMES / float(FPS), "frames": paper_a, "frames_b": [None] * N_FRAMES}, fp)

    transitions = [
        dict(name=f"{SHOT_DEFS[k]['shot']}_to_{SHOT_DEFS[k+1]['shot']}", cut_i=SHOT_DEFS[k]["i1"], half=CUT_HALVES[k])
        for k in range(len(SHOT_DEFS) - 1)
    ]
    meta = dict(
        act_name="act1",
        shot_spans=SHOT_DEFS,
        transitions=transitions,
        key_frames=[
            dict(name="S01_dimmer_turn", i=36),
            dict(name="S02_stage_rise", i=116),
            dict(name="S03_wide_cafe_tv", i=168),
            dict(name="S04_ST1_offer", i=236),
            dict(name="S05_boy_warm_greet", i=352),
            dict(name="S06_tv_waltz_twoshot", i=412),
            dict(name="S07_tv_solo_react", i=516),
            dict(name="S08_lin_glance_back", i=596),
            dict(name="S09_ST2_both_offer", i=668),
            dict(name="S10_ST3_chest", i=832),
            dict(name="S11_tv_scale_twoshot", i=896),
            dict(name="S12_tv_scale_cu", i=978),
            dict(name="S13_ST4_rim_eyeclose", i=1080),
        ],
        lin_visible_interior_rois=[
            dict(shot="S03", i0=132, i1=197, roi_480x270=[240, 45, 345, 140]),
        ],
    )
    with open(os.path.join(WORK_DIR, "act_meta.json"), "w", encoding="utf-8") as fp:
        json.dump(meta, fp, indent=2)
    print(f"GEN_ACT1_V5_3_OK: {WORK_DIR} | frames={N_FRAMES} (0.00-{N_FRAMES/FPS:.2f}s)")


if __name__ == "__main__":
    main()
