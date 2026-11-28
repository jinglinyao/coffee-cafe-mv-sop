"""Full-song hand-keyed standing-mic performance dope sheet for 3D Lin (work/full_v4/key_v4.bin & look_v4.txt).
Covers 0.00 - 202.00 s @ 60 fps strictly aligned to docs/film_v4.json (49 shots, 119 bars, 56 calibrated lines):
- Reuses proven unity_mv / Pilot v4.3 KeyAnim pipeline (A.life=1.0, 3/4 waltz sway ±2.4cm, knee dip 1.2cm, mouth=0.74)
- Zero stiff splayed side-arm freezes (SHRUG / EXPLAIN_SOFT / WIDE strictly banned)
- Every shot follows its structured lin_pose_seq with beat re-strokes, organic shoulder/torso follow, and safe mic/pole approach arcs (MICVIA / POLEVIA)
- Special S39 (L41) 3-beat choreography: 150.0-151.1s sigh 'Ah' -> 151.1-152.8s quiet breath & eye lift -> 152.8s string-swell gentle offer!
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, math, os, sys
import numpy as np

sys.path.insert(0, str(LINSING_DIR / 'pipeline\\lin_sing'))
from keyanim import Anim, mirror, unit

RIG_PATH = str(PROJECT_ROOT / os.path.join('work', 'full_v4', 'rig_sheet_v4.json'))
STRUCT_PATH = str(PROJECT_ROOT / os.path.join('work', 'audio', 'structure.json'))
LYRICS_PATH = str(PROJECT_ROOT / os.path.join('work', 'audio', 'lyrics_aligned_v2.json'))
FILM_PATH = str(PROJECT_ROOT / os.path.join('docs', 'film_v4.json'))
OUT_BIN = str(PROJECT_ROOT / os.path.join('work', 'full_v4', 'key_v4.bin'))
OUT_LOOK = str(PROJECT_ROOT / os.path.join('work', 'full_v4', 'look_v4.txt'))

V = lambda *a: np.array(a, float)


def main():
    os.makedirs(os.path.dirname(OUT_BIN), exist_ok=True)
    rig_txt = "\n".join(l.split("//")[0] for l in open(RIG_PATH, encoding="utf-8").read().splitlines())
    rig = json.loads(rig_txt)
    GW, GF, GP = np.array(rig["gripR_wrist"]), np.array(rig["gripR_finger"]), np.array(rig["gripR_palm"])
    PW, PF, PP = np.array(rig["poleL_wrist"]), np.array(rig["poleL_finger"]), np.array(rig["poleL_palm"])

    bars = json.load(open(STRUCT_PATH, encoding="utf-8"))["bars"]
    lyrics = json.load(open(LYRICS_PATH, encoding="utf-8"))["lines"]
    film = json.load(open(FILM_PATH, encoding="utf-8"))
    shots = film["shots"]

    T0, T1 = 0.0, 202.0
    A = Anim(T0, T1, fps=60)

    # Proven Pilot v4.3 / unity_mv living chanson breathing & subtle bounce
    A.style = dict(speed=0.86, over=0.06, spring_hz=1.65, spring_tau=0.22)
    A.life = dict(
        amount=1.0,
        hips=(0.017, 0.0, 0.007),
        torso=(1.4, 2.8, 1.2),
        head=(1.7, 2.1, 1.2),
        breath_torso=2.3,
        breath_shoulder=3.8,
        breath_hips=0.004,
        hand=(0.013, 0.013, 0.009),
        elbow=0.07,
        shoulder=1.2,
        fingers=0.04,
        hand_turn=0.06,
        react_yaw=3.0,
        react_pitch=1.9,
        react_lift=1.5,
    )

    LOOSE = V(0.14, 0.24, 0.34, 0.42, 0.48)
    IDLE = dict(
        pos=V(0.168, 1.072, 0.236),
        fin=unit(V(-0.22, -0.70, 0.68)),
        palm=unit(V(-0.88, -0.05, -0.47)),
        pole=unit(V(0.56, -0.75, -0.34)),
        curl=LOOSE,
        spread=0.02,
        chest=1,
    )
    CHEST = dict(
        pos=V(0.168, 1.252, 0.246),
        fin=unit(V(-0.68, 0.28, -0.02)),
        palm=unit(V(-0.10, -0.14, -0.98)),
        pole=unit(V(0.58, -0.78, -0.20)),
        curl=V(0.12, 0.16, 0.20, 0.24, 0.28),
        spread=0.06,
        chest=1,
    )
    OFFER = dict(
        pos=V(0.185, 1.158, 0.315),
        fin=unit(V(0.18, 0.04, 0.98)),
        palm=unit(V(-0.16, 0.96, -0.14)),
        pole=unit(V(0.58, -0.78, -0.18)),
        curl=V(0.08, 0.14, 0.18, 0.22, 0.26),
        spread=0.10,
        chest=1,
    )
    OFFER_LOW = dict(
        pos=V(0.175, 1.115, 0.285),
        fin=unit(V(0.10, -0.12, 0.98)),
        palm=unit(V(-0.24, 0.92, -0.20)),
        pole=unit(V(0.58, -0.76, -0.22)),
        curl=V(0.10, 0.18, 0.24, 0.28, 0.34),
        spread=0.06,
        chest=1,
    )
    LOOKHAND = dict(
        pos=V(0.165, 1.205, 0.295),
        fin=unit(V(-0.25, 0.36, 0.90)),
        palm=unit(V(-0.48, 0.82, -0.30)),
        pole=unit(V(0.56, -0.80, -0.20)),
        curl=V(0.10, 0.16, 0.22, 0.26, 0.30),
        spread=0.08,
        chest=1,
    )
    OPENHAND = V(-0.13, 0.10, 0.10, 0.10, 0.10)
    MIC = dict(pos=GW, fin=GF, palm=GP, pole=unit(V(0.84, -0.90, 0.0)), curl=OPENHAND, spread=0.08, chest=0)
    MICVIA = dict(MIC, pos=GW + unit(V(0.92, -0.08, 0.38)) * 0.115)

    POLE = dict(
        pos=PW * V(-1, 1, 1),
        fin=PF * V(-1, 1, 1),
        palm=PP * V(-1, 1, 1),
        pole=unit(V(0.92, -0.40, 0.12)),
        curl=V(0.0, 0.10, 0.10, 0.10, 0.10),
        spread=0.08,
        chest=0,
    )
    POLEVIA = dict(POLE, pos=POLE["pos"] + V(0.115, -0.01, 0.04))

    def shifted(pose, d, **over):
        q = dict(pose)
        q["pos"] = np.array(pose["pos"]) + V(*d)
        q.update(over)
        return q

    def E(t, pose, name="", **opt):
        return dict(t=t, pose=pose, name=name, **opt)

    M = mirror

    # Helper to safely transition R hand to/from MIC and L hand to/from POLE with proper via arcs & grip/close keys
    R_events = [E(T0, IDLE, "init_R")]
    L_events = [E(T0, M(POLE), "init_L")]
    r_on_mic = False
    l_on_pole = True
    r_grip_spans = []
    l_grip_spans = [[T0, None]]  # starts holding pole
    last_t_R = T0
    last_t_L = T0
    last_pose_R = IDLE
    last_pose_L = M(POLE)

    def push_R(t, pose, name, dur=0.85, to_mic=False, from_mic=False):
        nonlocal last_t_R, last_pose_R, r_on_mic
        t = max(t, last_t_R + 0.45)
        dur = min(dur, max(0.38, t - last_t_R - 0.04))
        opt = dict(dur=dur)
        if to_mic:
            opt.update(via=MICVIA["pos"], over=0.0, antic=0.015, turn_in=0.72, fingers=-0.08)
            r_grip_spans.append([t, None])
            r_on_mic = True
        elif from_mic:
            # Hold mic cleanly until dur before leaving
            t_hold = max(last_t_R + 0.10, t - dur - 0.08)
            if t_hold > last_t_R + 0.15:
                R_events.append(E(t_hold, MIC, f"{name}_hold", dur=0.25, over=0.0, antic=0.0))
            if r_grip_spans and r_grip_spans[-1][1] is None:
                r_grip_spans[-1][1] = t_hold
            opt.update(via=MICVIA["pos"], over=0.03, antic=0.0, turn_lag=0.18, fingers=-0.16)
            r_on_mic = False
        R_events.append(E(t, pose, name, **opt))
        last_t_R = t
        last_pose_R = pose

    def push_L(t, pose, name, dur=0.90, to_pole=False, from_pole=False):
        nonlocal last_t_L, last_pose_L, l_on_pole
        t = max(t, last_t_L + 0.45)
        dur = min(dur, max(0.38, t - last_t_L - 0.04))
        opt = dict(dur=dur)
        if to_pole:
            opt.update(via=M(POLEVIA)["pos"], over=0.0, antic=0.015, turn_in=0.72, fingers=-0.08)
            l_grip_spans.append([t, None])
            l_on_pole = True
        elif from_pole:
            t_hold = max(last_t_L + 0.10, t - dur - 0.08)
            if t_hold > last_t_L + 0.15:
                L_events.append(E(t_hold, M(POLE), f"{name}_hold", dur=0.25, over=0.0, antic=0.0))
            if l_grip_spans and l_grip_spans[-1][1] is None:
                l_grip_spans[-1][1] = t_hold
            opt.update(via=M(POLEVIA)["pos"], over=0.03, antic=0.0, turn_lag=0.16, fingers=-0.16)
            l_on_pole = False
        L_events.append(E(t, pose, name, **opt))
        last_t_L = t
        last_pose_L = pose

    # Map every shot's structured lin_pose_seq into smooth, varied, non-repeating chanson phrasing
    # Special calibrated Pilot v4.3 window (S28..S32: 109.30..124.50s) reproduces the approved Pilot v4.3 choreography!
    torso_keys = [(T0, V(1.2, -1.5, 0.4))]
    head_keys = [(T0, V(8.5, -1.5, 0.8))]
    shrugR_keys = [(T0, 0.0)]
    shrugL_keys = [(T0, 0.0)]
    look_sched = [(T0, 0)]

    # Determine singing intervals for mouth-to-mic weight (0.74 singing, 0.35 instrumental rests)
    sing_spans = [(float(ln["t_start"]), float(ln["t_end"])) for ln in lyrics]
    mouth_keys = [(T0, 0.35)]
    # Group singing spans with gaps > 2.2s into continuous singing blocks
    blocks = []
    for a, b in sing_spans:
        if blocks and a - blocks[-1][1] < 2.2:
            blocks[-1][1] = max(blocks[-1][1], b)
        else:
            blocks.append([a, b])
    for a, b in blocks:
        mouth_keys.append((max(0.1, a - 0.75), 0.35))
        mouth_keys.append((max(0.2, a - 0.15), 0.74))
        mouth_keys.append((b + 0.15, 0.74))
        mouth_keys.append((b + 0.95, 0.35))
    mouth_keys.append((T1, 0.35))

    def pose_from_token_R(tok, idx_var):
        s_alt = 1.0 if (idx_var % 2 == 0) else -1.0
        if tok == "CHEST_R":
            return shifted(CHEST, (0.004 * s_alt, -0.008 * (idx_var % 3), 0.006))
        if tok == "OFFER_R":
            return shifted(OFFER, (0.008 * s_alt, 0.008 * s_alt, 0.008))
        if tok == "OFFER_LOW":
            return shifted(OFFER_LOW, (0.008 * s_alt, -0.010 * (idx_var % 2), 0.010))
        if tok == "LOOKHAND_R":
            return shifted(LOOKHAND, (0.006 * s_alt, 0.006, 0.005))
        if tok in ("IDLE", "IDLE_R", "IDLE_SOFT", "IDLE_REST", "IDLE_BREATHE"):
            return shifted(IDLE, (0.010 * s_alt, 0.014 * (idx_var % 2), 0.008))
        return None

    def pose_from_token_L(tok, idx_var):
        s_alt = 1.0 if (idx_var % 2 == 0) else -1.0
        if tok == "CHEST_L":
            return M(shifted(CHEST, (0.008, -0.020, 0.012)))
        if tok == "OFFER_L":
            return M(shifted(OFFER_LOW, (0.010 * s_alt, 0.014, 0.010)))
        if tok in ("IDLE_L", "IDLE_SOFT", "IDLE_REST"):
            return M(shifted(IDLE, (0.008 * s_alt, 0.012, 0.006)))
        return None

    for si, sh in enumerate(shots):
        sid = sh["id"]
        t0, t1 = float(sh["t_start"]), float(sh["t_end"])
        dur = t1 - t0
        seq = sh.get("lin_pose_seq", ["IDLE"])
        gaze_txt = sh.get("lin_gaze", "")
        sec = sh.get("section", "")

        # Gaze scheduling (0=mic, 1=lens, 2=audience-left toward East Bar / Paper_Lin)
        if "镜" in gaze_txt or "观众" in gaze_txt or "主镜" in gaze_txt:
            g_code = 1
        elif "吧台" in gaze_txt or "纸" in gaze_txt or "卡座" in gaze_txt or "右" in gaze_txt or "厅" in gaze_txt or "窗" in gaze_txt:
            g_code = 2
        else:
            g_code = 0
        look_sched.append((max(0.05, t0 + 0.15), g_code))

        # Special S39 (L41): 150.02-151.10s sigh "Ah" -> 151.10-152.80s quiet breath & eye lift -> 152.80s strings resume!
        if sid == "S39":
            if r_on_mic:
                push_R(150.10, IDLE, "S39_release", dur=0.95, from_mic=True)
            else:
                push_R(150.25, shifted(IDLE, (0.010, 0.012, 0.008)), "S39_ah_soft", dur=0.80)
            if not l_on_pole:
                push_L(150.55, M(POLE), "S39_pole", dur=0.95, to_pole=True)
            # Quiet inhale 151.10..152.80s -> soft offer when strings resume at 152.80s
            push_R(152.00, shifted(IDLE, (0.005, 0.022, 0.012)), "S39_inhale", dur=0.85)
            push_R(153.45, OFFER_LOW, "S39_strings_resume", dur=0.85)
            torso_keys.append((150.50, V(2.0, -1.5, -0.8)))
            torso_keys.append((151.90, V(-1.2, 0.5, 0.6)))
            torso_keys.append((153.40, V(0.8, 3.2, 1.2)))
            head_keys.append((150.50, V(13.5, -1.5, 2.2)))
            head_keys.append((151.95, V(2.5, 1.5, -1.4)))
            head_keys.append((153.45, V(5.5, 3.5, 2.0)))
            look_sched.append((151.35, 1))
            continue

        # Exact Pilot v4.3 choreography preserved for S28..S32 (109.30..124.50s)
        if sid == "S28":
            if r_on_mic:
                push_R(109.40, IDLE, "S28_leave_mic", dur=0.85, from_mic=True)
            if not l_on_pole:
                push_L(109.50, M(POLE), "S28_pole", dur=0.90, to_pole=True)
            push_R(109.95, OFFER_LOW, "L33_lift", dur=0.78)
            push_R(110.75, shifted(OFFER_LOW, (0.012, -0.022, 0.014)), "L33_beat", dur=0.45)
            push_R(111.78, CHEST, "L34_chest", dur=0.82)
            push_R(112.45, shifted(CHEST, (0.004, -0.010, 0.008)), "L34_chest_pulse", dur=0.42)
            push_R(113.28, OFFER, "L34_choisir_offer", dur=0.72)
            torso_keys += [(110.20, V(0.8, 2.5, 0.8)), (111.80, V(2.0, 1.2, -1.0)), (113.20, V(-0.8, 4.2, 1.4))]
            head_keys += [(110.15, V(8.0, 2.5, 2.2)), (111.75, V(6.5, -2.0, -2.6)), (112.95, V(2.0, 4.0, 3.2))]
            look_sched.append((111.45, 1))
            continue
        if sid == "S29":
            if l_on_pole:
                push_L(114.32, M(IDLE), "S29_leave_pole", dur=1.02, from_pole=True)
            push_R(114.55, MIC, "L35_to_mic", dur=0.95, to_mic=True)
            torso_keys.append((114.65, V(2.4, -0.8, -0.6)))
            head_keys += [(114.05, V(12.0, 0.0, -0.8)), (115.10, V(14.0, 1.5, -2.2))]
            continue
        if sid == "S30":
            push_L(116.45, M(shifted(CHEST, (0.010, -0.025, 0.015))), "L36_hand_heart", dur=1.05)
            push_L(118.45, M(IDLE), "gap2_left_relax", dur=1.20)
            torso_keys += [(116.40, V(2.8, -1.8, 0.9)), (118.20, V(1.2, -2.5, 0.6))]
            head_keys += [(116.45, V(13.0, -2.0, 2.4)), (117.85, V(15.5, -3.0, 3.2))]
            continue
        if sid == "S31":
            if r_on_mic:
                push_R(120.55, IDLE, "gap2_leave_mic", dur=1.08, from_mic=True)
            torso_keys.append((119.80, V(0.0, -5.8, 1.2)))
            head_keys.append((119.20, V(4.5, -11.5, 1.4)))
            continue
        if sid == "S32":
            push_R(122.40, shifted(IDLE, (0.012, 0.018, 0.010)), "gap2_breathe", dur=1.40)
            push_L(122.10, M(shifted(IDLE, (0.010, 0.016, 0.008))), "gap2_sway_L", dur=1.40)
            torso_keys.append((122.40, V(-0.6, -6.2, 0.8)))
            head_keys.append((122.00, V(3.8, -12.5, 0.8)))
            continue

        # General structured choreography for all other shots (S01..S27, S33..S38, S40..S49)
        want_mic = ("MIC_R" in seq)
        want_pole = ("POLE_L" in seq)

        # Right hand transitions
        if want_mic:
            if not r_on_mic:
                t_mic = t0 + min(1.32, dur * 0.42)
                push_R(t_mic, MIC, f"{sid}_to_mic", dur=1.18, to_mic=True)
        else:
            r_toks = [tk for tk in seq if tk in ("CHEST_R", "OFFER_R", "OFFER_LOW", "LOOKHAND_R", "IDLE", "IDLE_R", "IDLE_SOFT", "IDLE_REST", "IDLE_BREATHE")]
            if not r_toks:
                r_toks = ["IDLE_R"]
            if r_on_mic:
                p_out = pose_from_token_R(r_toks[0], si) or IDLE
                push_R(t0 + min(1.28, dur * 0.44), p_out, f"{sid}_leave_mic", dur=1.18, from_mic=True)
                rem = r_toks[1:]
                t_cursor = t0 + min(1.28, dur * 0.44)
            else:
                rem = r_toks
                t_cursor = t0
            for k, tk in enumerate(rem):
                frac = (k + 0.55) / max(1, len(rem))
                tk_t = max(t_cursor + 0.55, t0 + dur * frac)
                if tk_t < t1 - 0.15:
                    p_r = pose_from_token_R(tk, si + k) or IDLE
                    push_R(tk_t, p_r, f"{sid}_{tk}", dur=min(0.95, max(0.55, dur * 0.38)))
                    t_cursor = tk_t
                    # Organic beat re-stroke so no non-mic gesture ever freezes > 1.2s!
                    if ("BEAT_R" in seq or dur > 3.6) and tk_t + 0.85 < t1 - 0.25:
                        push_R(tk_t + 0.72, shifted(p_r, (0.010, -0.018, 0.010)), f"{sid}_{tk}_beat", dur=0.52)
                        t_cursor = tk_t + 0.72

        # Left hand transitions
        if want_pole:
            if not l_on_pole:
                push_L(t0 + min(1.05, dur * 0.38), M(POLE), f"{sid}_to_pole", dur=0.95, to_pole=True)
        else:
            l_toks = [tk for tk in seq if tk in ("CHEST_L", "OFFER_L", "IDLE_L", "IDLE_SOFT", "IDLE_REST")]
            if l_on_pole and l_toks:
                p_l = pose_from_token_L(l_toks[0], si) or M(IDLE)
                push_L(t0 + min(1.05, dur * 0.40), p_l, f"{sid}_leave_pole", dur=1.00, from_pole=True)
                if ("BEAT_L" in seq or dur > 3.8) and t0 + 2.1 < t1 - 0.25:
                    push_L(t0 + 2.05, shifted(p_l, (-0.010, -0.016, 0.010)), f"{sid}_L_beat", dur=0.55)
            elif (not l_on_pole) and l_toks:
                p_l = pose_from_token_L(l_toks[0], si) or M(IDLE)
                push_L(t0 + min(1.15, dur * 0.45), p_l, f"{sid}_{l_toks[0]}", dur=0.95)
            elif (not l_on_pole) and dur > 3.5:
                push_L(t0 + dur * 0.55, M(shifted(IDLE, (0.008 * (1 if si % 2 == 0 else -1), 0.014, 0.008))), f"{sid}_L_breathe", dur=1.10)

        # Expressive torso, head, and shoulders per shot
        t_mid = t0 + dur * 0.48
        sgn = 1.0 if (si % 2 == 0) else -1.0
        if "Chorus 2" in sec or "Chorus 5" in sec:
            t_pitch = 1.8 if want_mic else -0.4
            t_yaw = -4.5 if g_code == 2 else (3.6 * sgn)
            h_pitch = 11.5 if want_mic else 4.2
            h_yaw = -10.5 if g_code == 2 else (4.2 * sgn)
            h_roll = 2.6 * sgn
        elif "Verse 4" in sec or "Chorus 4" in sec or "Outro" in sec:
            t_pitch = 2.6 if want_mic else 1.0
            t_yaw = -4.8 if g_code == 2 else (1.8 * sgn)
            h_pitch = 13.5 if want_mic else 7.2
            h_yaw = -10.0 if g_code == 2 else (2.5 * sgn)
            h_roll = 2.2 * sgn
        else:
            t_pitch = 2.2 if want_mic else 0.8
            t_yaw = -5.2 if g_code == 2 else (2.6 * sgn)
            h_pitch = 12.2 if want_mic else 5.8
            h_yaw = -11.0 if g_code == 2 else (3.4 * sgn)
            h_roll = 2.4 * sgn

        if "HEAD_TILT" in seq:
            h_roll = 3.6 * sgn
            h_pitch -= 1.8
        if want_pole and t_yaw > 2.2:
            t_yaw = 2.2
        if sid == "S49":
            t_pitch, t_yaw, h_pitch, h_yaw, h_roll = 1.6, -5.5, 9.5, -10.0, 2.0

        torso_keys.append((t_mid, V(t_pitch, t_yaw, 0.9 * sgn)))
        head_keys.append((t_mid, V(h_pitch, h_yaw, h_roll)))
        shrugR_keys.append((t_mid, 2.2 if ("OFFER_R" in seq or "CHEST_R" in seq) else (1.4 if want_mic else 0.4)))
        shrugL_keys.append((t_mid, 2.0 if ("OFFER_L" in seq or "CHEST_L" in seq) else (1.2 if want_pole else 0.4)))

    # Close any open grip spans at T1
    if r_on_mic:
        R_events.append(E(T1 - 0.1, MIC, "end_mic", dur=0.5, over=0.0, antic=0.0))
        if r_grip_spans and r_grip_spans[-1][1] is None:
            r_grip_spans[-1][1] = T1
    else:
        push_R(T1 - 0.2, IDLE, "end_R", dur=1.2)
    if l_on_pole:
        L_events.append(E(T1 - 0.1, M(POLE), "end_pole", dur=0.5, over=0.0, antic=0.0))
        if l_grip_spans and l_grip_spans[-1][1] is None:
            l_grip_spans[-1][1] = T1
    else:
        push_L(T1 - 0.2, M(IDLE), "end_L", dur=1.2)

    A.seq("R", R_events)
    A.seq("L", L_events)

    # Write R.grip / R.close from r_grip_spans
    A.key("R.grip", T0, 0); A.key("R.close", T0, 0)
    for a, b in r_grip_spans:
        A.key("R.grip", max(T0 + 0.02, a - 0.40), 0)
        A.key("R.grip", a + 0.03, 1)
        A.key("R.close", max(T0 + 0.02, a - 0.05), 0)
        A.key("R.close", a + 0.23, 1)
        if b is not None and b < T1 - 0.1:
            A.key("R.close", max(a + 0.30, b - 0.22), 1)
            A.key("R.close", b + 0.08, 0)
            A.key("R.grip", b + 0.02, 1)
            A.key("R.grip", b + 0.42, 0)
    A.key("R.grip", T1, 1 if r_on_mic else 0); A.key("R.close", T1, 1 if r_on_mic else 0)

    # Write L.grip / L.close from l_grip_spans
    A.key("L.grip", T0, 1); A.key("L.close", T0, 1)
    for idx_s, (a, b) in enumerate(l_grip_spans):
        if idx_s > 0:
            A.key("L.grip", max(T0 + 0.02, a - 0.40), 0)
            A.key("L.grip", a + 0.03, 1)
            A.key("L.close", max(T0 + 0.02, a - 0.05), 0)
            A.key("L.close", a + 0.23, 1)
        if b is not None and b < T1 - 0.1:
            A.key("L.close", max(a + 0.30, b - 0.24), 1)
            A.key("L.close", b + 0.08, 0)
            A.key("L.grip", b + 0.02, 1)
            A.key("L.grip", b + 0.42, 0)
    A.key("L.grip", T1, 1 if l_on_pole else 0); A.key("L.close", T1, 1 if l_on_pole else 0)

    # ---- Authentic 3/4 waltz sway on ALL 119 bars (amplitude breathes with song energy!)
    for b in bars:
        t_bar = float(b["t"])
        bdur = float(b["dur"])
        sec = b.get("section", "")
        if "Outro" in sec or t_bar > 193.5:
            amp_x, dip_y = 0.010, 0.004
        elif "Verse 4" in sec or "Chorus 4" in sec:
            amp_x, dip_y = 0.016, 0.008
        elif "Chorus 2" in sec or "Chorus 5" in sec:
            amp_x, dip_y = 0.025, 0.013
        else:
            amp_x, dip_y = 0.022, 0.011
        sx = amp_x if (b["bar"] % 2 == 0) else -amp_x
        A.key("hips", t_bar + 0.14, V(sx, 0, 0))
        A.key("hipsrot", t_bar + 0.14, V(0, 0, 66 * sx))
        A.key("torso+weight", t_bar + 0.14, V(0, 0, -52 * sx))
        A.key("hips+pulse", t_bar, V(0, -dip_y, 0))
        A.key("hips+pulse", t_bar + bdur * 0.42, V(0, dip_y * 0.18, 0))
        A.key("hips+pulse", t_bar + bdur * 0.85, V(0, -dip_y * 0.25, 0))

    # ---- Pre-phrase breath before sung lines (spaced >= 1.8s so breaths never pile up)
    last_br = -10.0
    for ln in lyrics:
        t_ln = float(ln["t_start"])
        if t_ln - last_br < 1.80:
            continue
        last_br = t_ln
        A.key("torso+breath", max(0.05, t_ln - 0.46), V(0, 0, 0))
        A.key("torso+breath", max(0.10, t_ln - 0.08), V(-1.7, 0, 0))
        A.key("torso+breath", t_ln + 0.48, V(0.35, 0, 0))
        for sh_ch in ("shrugR+breath", "shrugL+breath"):
            A.key(sh_ch, max(0.05, t_ln - 0.46), 0.0)
            A.key(sh_ch, max(0.10, t_ln - 0.08), 1.6)
            A.key(sh_ch, t_ln + 0.48, 0.0)

    # ---- Write sorted torso, head, shoulders, mouth channels
    for t, val in sorted(torso_keys, key=lambda x: x[0]):
        A.key("torso", t, val)
    A.key("torso", T1, V(1.0, -4.0, 0.4))
    for t, val in sorted(head_keys, key=lambda x: x[0]):
        A.key("head", t, val)
    A.key("head", T1, V(8.0, -8.0, 1.0))
    for t, val in sorted(shrugR_keys, key=lambda x: x[0]):
        A.key("shrugR", t, val)
    A.key("shrugR", T1, 0.0)
    for t, val in sorted(shrugL_keys, key=lambda x: x[0]):
        A.key("shrugL", t, val)
    A.key("shrugL", T1, 0.0)
    for t, val in sorted(mouth_keys, key=lambda x: x[0]):
        A.key("mouth", t, val)

    A.shift(("torso", "head", "shrugR", "shrugL", "mouth"), -0.08)

    tt, data = A.write(OUT_BIN)
    for line in A.log[:20]:
        print(line)
    print(f"KEY_FULL_V4_OK: {OUT_BIN} | {T0:.2f}-{T1:.2f}s | {len(tt)} frames @ {A.fps}fps | R_ev={len(R_events)} L_ev={len(L_events)} | r_mic_spans={len(r_grip_spans)} l_pole_spans={len(l_grip_spans)}")

    # Write deduplicated look schedule
    look_sched.sort(key=lambda x: x[0])
    clean_look = []
    for t, k in look_sched:
        if not clean_look or (t - clean_look[-1][0] > 0.25 and k != clean_look[-1][1]):
            clean_look.append((t, k))
    with open(OUT_LOOK, "w", encoding="utf-8", newline="\n") as f:
        f.write("# Full-Film v4.1 gaze schedule: 0=mic, 1=lens, 2=audience-left (toward East Bar / Paper_Lin)\n")
        for t, k in clean_look:
            f.write(f"look {t:.3f} {k}\n")
    print(f"LOOK_FULL_V4_OK: {OUT_LOOK} | entries={len(clean_look)}")


if __name__ == "__main__":
    main()
