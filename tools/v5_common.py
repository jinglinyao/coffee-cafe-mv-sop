"""Shared geometry, camera presets, zero-foot-slide walking solver, and frame/transition helpers
for the unified 60-shot full film 《咖啡馆的二分之一》v5 (<PROJECT_ROOT>).
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, math, os

FPS = 24
FLOOR_Y = -6.8168
BAR_TOP_Y = FLOOR_Y + 0.88      # -5.9368
TABLE_TOP_Y = FLOOR_Y + 0.793   # -6.0238

LIN_STAGE_POS = (1.68, FLOOR_Y + 0.16, 3.28)
LIN_STAGE_YAW = 158.0
SE_BOOTH_LOOK_TGT = [4.85, FLOOR_Y + 1.12, -4.00]

# Strictly Soft-Warm French Chanson Stage Palette (HSV sat <= 0.39, hue 29-42deg; ZERO red/green/blue/purple!)
WARM_IVORY     = (1.000, 0.968, 0.912)  # #FFF7E8 crisp ivory daylight-cream (~3900K)
WARM_CREAM     = (1.000, 0.925, 0.824)  # #FFECD2 soft cream linen (~3200K)
WARM_HONEY     = (1.000, 0.892, 0.700)  # #FFE3B3 soft pale honey gold (~2750K)
WARM_APRICOT   = (1.000, 0.865, 0.705)  # #FFDDB4 soft candle apricot (~2650K)
WARM_PEACHGOLD = (1.000, 0.858, 0.680)  # #FFDBAD mellow peach-amber (~2550K)
WARM_RIM_GOLD  = (1.000, 0.855, 0.625)  # #FFDA9F soft amber rim

_BARS_CACHE = None


def _get_bars():
    global _BARS_CACHE
    if _BARS_CACHE is None:
        p = str(PROJECT_ROOT / os.path.join('work', 'audio', 'structure.json'))
        _BARS_CACHE = json.load(open(p, encoding="utf-8"))["bars"] if os.path.exists(p) else []
    return _BARS_CACHE


def _rgb_lerp(c0, c1, u):
    return (c0[0] + (c1[0] - c0[0]) * u, c0[1] + (c1[1] - c0[1]) * u, c0[2] + (c1[2] - c0[2]) * u)


def _lk(col, intensity, spot_angle=None, aim=None):
    out = [round(col[0], 4), round(col[1], 4), round(col[2], 4), round(max(0.0, intensity), 3)]
    if spot_angle is not None:
        out.append(round(float(spot_angle), 2))
        if aim is not None:
            out.extend([round(float(aim[0]), 4), round(float(aim[1]), 4), round(float(aim[2]), 4)])
    return out


def _eval_cafe_sweeps_v5(shot_name, t_m, waltz_pulse, sway01, bar_phase_slow):
    """v5.3: CafeSweepSpot_A/B removed permanently so ceiling & hall lights remain 100% static and steady."""
    return None, None


def eval_stage_lights_v5(shot_name, t_m, cadence):
    """Return music-driven multi-angle STRICTLY soft-warm stage & café volumetric lighting dict for ShotCamFrameV5.
    - Every spotlight outputs 8-float [r, g, b, intensity, spotAngleDeg, aimX, aimY, aimZ] for slow musical
      push/pull (spotAngle zoom) + pan/tilt (aim sweep) synced to real 3/4 waltz bars!
    - 12fps interior shots receive even-frame t_m from caller so lights sweep smoothly ON TWOS (zero odd/even mismatch!).
    - ST4 shots (S13, S46) keep Right-Front soft candle apricot + top cream + foot-bounce ON so Lin's face is NEVER dark!
    """
    bars = _get_bars()
    bar_idx = 0
    bar_phase = 0.0
    for b in bars:
        tb = float(b["t"])
        dur = max(0.2, float(b["dur"]))
        if tb <= t_m < tb + dur:
            bar_idx = int(b["bar"])
            bar_phase = (t_m - tb) / dur
            break
    # Smooth 3/4 waltz downbeat breath (0..1), 2-bar cross-angle wave (-1..+1), and 4-bar slow pan/tilt phase
    waltz_pulse = 0.5 + 0.5 * math.cos(2.0 * math.pi * bar_phase)
    bar_sway = math.sin(math.pi * (bar_idx + bar_phase))
    sway01 = 0.5 + 0.5 * bar_sway
    bar_phase_slow = 0.5 * math.pi * (bar_idx + bar_phase)  # 1 full cycle per 4 waltz bars (~7.0s)

    lk_cafe_a, lk_cafe_b = _eval_cafe_sweeps_v5(shot_name, t_m, waltz_pulse, sway01, bar_phase_slow)

    # Slow musical stage aim pan/tilt around 3D Lin's face & torso (subtle ±0.14m sculptural sweep)
    aim_key = [1.68 + 0.11 * math.sin(bar_phase_slow), FLOOR_Y + 1.46 + 0.08 * math.cos(bar_phase_slow), 3.28]
    aim_L   = [1.66 + 0.16 * math.sin(bar_phase_slow), FLOOR_Y + 1.44 + 0.11 * math.cos(bar_phase_slow), 3.28]
    aim_R   = [1.68 - 0.16 * math.sin(bar_phase_slow), FLOOR_Y + 1.46 - 0.10 * math.cos(bar_phase_slow), 3.28]

    if cadence == 12:
        # Interior shots: gently breathing soft-warm stage visible in background + dynamic café volumetric sweep shafts!
        sc = 0.45 if shot_name == "S01" else (1.08 if shot_name in ("S22", "S53") else (0.90 if shot_name in ("S49", "S60") else 1.00))
        return dict(
            lk_key=_lk(WARM_IVORY, 4.4 * sc * (0.94 + 0.08 * waltz_pulse), 38.0 + 4.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, (1.65 + 0.55 * (1.0 - sway01)) * sc, 40.0 + 6.0 * (1.0 - sway01), aim_L),
            lk_right=_lk(WARM_APRICOT, (1.65 + 0.55 * sway01) * sc, 40.0 + 6.0 * sway01, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.8 * sc, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.80 * sc, 58.0),
            lk_cafe_a=lk_cafe_a,
            lk_cafe_b=lk_cafe_b,
            hall_mult=0.0,  # let PaperV5Frame.hall_dim_scale drive hall lights (e.g. S01 dimmer!)
        )

    # Section-specific multi-angle soft-warm sculptural stage lighting (v5.3: gentle foot bounce 0.28-0.38 restores nose-bridge modeling, ZERO flat glare!)
    if shot_name == "S02":
        u = smoothstep(2.33, 4.70, t_m)
        key_c = _rgb_lerp(WARM_CREAM, WARM_IVORY, u)
        return dict(
            lk_key=_lk(key_c, lerp(1.9, 3.4, u) * (0.94 + 0.08 * waltz_pulse), lerp(30.0, 42.0, u), aim_key),
            lk_left=_lk(WARM_HONEY, lerp(0.7, 1.9, u), lerp(34.0, 44.0, u), aim_L),
            lk_right=_lk(WARM_APRICOT, lerp(0.4, 1.1, u), lerp(34.0, 44.0, u), aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, lerp(1.5, 3.3, u), 46.0),
            lk_foot=_lk(WARM_CREAM, lerp(0.18, 0.32, u), 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.92,
        )
    if shot_name == "S04":
        return dict(
            lk_key=_lk(WARM_IVORY, 3.1 * (0.93 + 0.10 * waltz_pulse), 36.0 + 5.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 2.4 - 0.7 * sway01, 36.0 + 8.0 * (1.0 - sway01), aim_L),
            lk_right=_lk(WARM_APRICOT, 0.9 + 0.9 * sway01, 36.0 + 8.0 * sway01, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.4 + 0.4 * waltz_pulse, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.34, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.95,
        )
    if shot_name == "S09":
        return dict(
            lk_key=_lk(WARM_IVORY, 2.1 * (0.92 + 0.12 * waltz_pulse), 34.0 + 6.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 3.2 + 0.5 * waltz_pulse, 34.0 + 8.0 * sway01, aim_L),
            lk_right=_lk(WARM_CREAM, 0.40 + 0.25 * sway01, 42.0, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.6, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.32, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.84,
        )
    if shot_name == "S10":
        return dict(
            lk_key=_lk(WARM_CREAM, 2.0 * (0.92 + 0.12 * waltz_pulse), 34.0 + 6.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_CREAM, 0.40 + 0.25 * (1.0 - sway01), 42.0, aim_L),
            lk_right=_lk(WARM_APRICOT, 3.2 + 0.5 * waltz_pulse, 34.0 + 8.0 * (1.0 - sway01), aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.6, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.32, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.82,
        )
    if shot_name == "S13":
        return dict(
            lk_key=_lk(WARM_CREAM, 2.0 * (0.94 + 0.09 * waltz_pulse), 34.0 + 4.5 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 0.38, 42.0, aim_L),
            lk_right=_lk(WARM_APRICOT, 3.1 + 0.35 * waltz_pulse, 36.0 + 6.0 * sway01, [1.68, FLOOR_Y + 1.48, 3.28]),
            lk_rim=_lk(WARM_RIM_GOLD, 3.4, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.42, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.58,
        )
    if shot_name == "S20":
        key_c = _rgb_lerp(WARM_IVORY, WARM_PEACHGOLD, 0.45 * sway01)
        return dict(
            lk_key=_lk(key_c, 3.1 * (0.91 + 0.14 * waltz_pulse), 36.0 + 7.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 1.3 + 1.8 * (1.0 - sway01), 34.0 + 10.0 * (1.0 - sway01), aim_L),
            lk_right=_lk(WARM_PEACHGOLD, 1.1 + 1.8 * sway01, 34.0 + 10.0 * sway01, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.8 + 0.4 * waltz_pulse, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.36, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.88,
        )
    if shot_name == "S24":
        return dict(
            lk_key=_lk(WARM_CREAM, 2.2 * (0.94 + 0.08 * waltz_pulse), 35.0 + 5.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 3.2 + 0.4 * waltz_pulse, 36.0 + 7.0 * sway01, aim_L),
            lk_right=_lk(WARM_APRICOT, 0.55, 42.0, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.5, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.36, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.86,
        )
    if shot_name == "S31":
        return dict(
            lk_key=_lk(WARM_IVORY, 2.8 * (0.91 + 0.12 * waltz_pulse), 35.0 + 6.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 0.9 + 2.1 * (1.0 - sway01), 34.0 + 10.0 * (1.0 - sway01), aim_L),
            lk_right=_lk(WARM_APRICOT, 0.8 + 1.9 * sway01, 34.0 + 10.0 * sway01, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.6, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.32, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.88,
        )
    if shot_name == "S32":
        return dict(
            lk_key=_lk(WARM_CREAM, 2.3 * (0.93 + 0.10 * waltz_pulse), 35.0 + 5.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 0.55, 42.0, aim_L),
            lk_right=_lk(WARM_APRICOT, 3.3 + 0.4 * waltz_pulse, 35.0 + 7.0 * sway01, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.6, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.34, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.80,
        )
    if shot_name == "S33":
        return dict(
            lk_key=_lk(WARM_IVORY, 2.5 * (0.92 + 0.12 * waltz_pulse), 36.0 + 6.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 3.1 + 0.4 * waltz_pulse, 36.0 + 7.0 * (1.0 - sway01), aim_L),
            lk_right=_lk(WARM_APRICOT, 0.65, 42.0, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.6, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.48 + 0.08 * waltz_pulse, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.82,
        )
    if shot_name == "S46":
        return dict(
            lk_key=_lk(WARM_CREAM, 2.1 * (0.95 + 0.08 * waltz_pulse), 33.0 + 5.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 0.42, 42.0, aim_L),
            lk_right=_lk(WARM_APRICOT, 3.2 + 0.35 * waltz_pulse, 35.0 + 6.0 * sway01, [1.68, FLOOR_Y + 1.48, 3.28]),
            lk_rim=_lk(WARM_RIM_GOLD, 3.3, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.44, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.56,
        )
    if shot_name == "S48":
        return dict(
            lk_key=_lk(WARM_CREAM, 2.2 * (0.93 + 0.10 * waltz_pulse), 35.0 + 5.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 3.2 + 0.4 * waltz_pulse, 35.0 + 7.0 * sway01, aim_L),
            lk_right=_lk(WARM_APRICOT, 0.50, 42.0, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.5, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.34, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.76,
        )
    if shot_name == "S50":
        return dict(
            lk_key=_lk(WARM_IVORY, 2.4 * (0.93 + 0.10 * waltz_pulse), 35.0 + 5.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 1.2 + 0.9 * (1.0 - sway01), 35.0 + 7.0 * (1.0 - sway01), aim_L),
            lk_right=_lk(WARM_APRICOT, 1.8 + 0.9 * sway01, 35.0 + 7.0 * sway01, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.5, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.36, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.80,
        )
    if shot_name == "S52":
        return dict(
            lk_key=_lk(WARM_IVORY, 2.7 * (0.91 + 0.12 * waltz_pulse), 36.0 + 6.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 1.1 + 1.0 * (1.0 - sway01), 34.0 + 8.0 * (1.0 - sway01), aim_L),
            lk_right=_lk(WARM_PEACHGOLD, 2.2 + 1.0 * sway01, 34.0 + 8.0 * sway01, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.8 + 0.3 * waltz_pulse, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.32, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.88,
        )
    if shot_name == "S55":
        return dict(
            lk_key=_lk(WARM_CREAM, 2.7 * (0.94 + 0.08 * waltz_pulse), 36.0 + 5.0 * waltz_pulse, aim_key),
            lk_left=_lk(WARM_HONEY, 3.4 + 0.4 * waltz_pulse, 36.0 + 6.0 * sway01, aim_L),
            lk_right=_lk(WARM_PEACHGOLD, 2.30, 44.0, aim_R),
            lk_rim=_lk(WARM_RIM_GOLD, 3.6, 46.0),
            lk_foot=_lk(WARM_CREAM, 0.44, 54.0),
            lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
            hall_mult=0.82,
        )
    # S59 (ST8 outro warm smile) & default 24fps stage: soft 3D modeled warmth (ZERO flat blown nose!)
    return dict(
        lk_key=_lk(WARM_IVORY, 2.5 * (0.95 + 0.07 * waltz_pulse), 36.0 + 4.0 * waltz_pulse, aim_key),
        lk_left=_lk(WARM_HONEY, 1.25, 38.0 + 5.0 * (1.0 - sway01), aim_L),
        lk_right=_lk(WARM_PEACHGOLD, 2.35, 38.0 + 5.0 * sway01, aim_R),
        lk_rim=_lk(WARM_RIM_GOLD, 3.4, 46.0),
        lk_foot=_lk(WARM_CREAM, 0.34, 54.0),
        lk_cafe_a=lk_cafe_a, lk_cafe_b=lk_cafe_b,
        hall_mult=0.82,
    )


def clamp01(x):
    return 0.0 if x < 0.0 else (1.0 if x > 1.0 else x)


def smoothstep(a, b, x):
    if b <= a:
        return 1.0 if x >= b else 0.0
    u = clamp01((x - a) / (b - a))
    return u * u * (3.0 - 2.0 * u)


def lerp(a, b, u):
    return a + (b - a) * u


def lerp3(a, b, u):
    return [round(a[i] + (b[i] - a[i]) * u, 4) for i in range(3)]


def lerp_angle(a, b, u):
    d = ((b - a + 180.0) % 360.0) - 180.0
    return (a + d * u) % 360.0


def eval_piecewise(t, keys):
    if t <= keys[0][0]:
        v = keys[0][1]
        return list(v) if isinstance(v, (list, tuple)) else v
    for k in range(len(keys) - 1):
        t0, v0 = keys[k]
        t1, v1 = keys[k + 1]
        if t <= t1:
            u = smoothstep(t0, t1, t)
            if isinstance(v0, (list, tuple)):
                return [round(lerp(v0[j], v1[j], u), 4) for j in range(len(v0))]
            return lerp(v0, v1, u)
    v = keys[-1][1]
    return list(v) if isinstance(v, (list, tuple)) else v


def local_to_world(root, yaw_deg, local_right, local_up, local_fwd, front_is_neg_z=False):
    rad = math.radians(yaw_deg)
    fwd_x, fwd_z = math.sin(rad), math.cos(rad)
    rgt_x, rgt_z = math.cos(rad), -math.sin(rad)
    if front_is_neg_z:
        fwd_x, fwd_z = -fwd_x, -fwd_z
        rgt_x, rgt_z = -rgt_x, -rgt_z
    return [
        round(root[0] + rgt_x * local_right + fwd_x * local_fwd, 4),
        round(root[1] + local_up, 4),
        round(root[2] + rgt_z * local_right + fwd_z * local_fwd, 4),
    ]


def golden_tgt(cam_pos, subj_pos, focal, h_frac=0.382, v_frac=0.382):
    """Return exact Unity LH camera look-target placing `subj_pos` at Golden Ratio screen UV (h_frac, v_frac).
    Sensor: 36 mm x 20.25 mm (16:9). h_frac=0.382 -> left golden vertical; 0.618 -> right golden vertical;
    v_frac=0.382 -> upper golden horizontal (ideal eye-line!).
    """
    def _sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
    def _dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
    def _norm(a):
        l = math.sqrt(_dot(a, a)) + 1e-12
        return (a[0] / l, a[1] / l, a[2] / l)
    def _cross(a, b):
        return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])

    tgt = list(subj_pos)
    for _ in range(4):
        f = _norm(_sub(tgt, cam_pos))
        r = _norm(_cross((0.0, 1.0, 0.0), f))
        u = _norm(_cross(f, r))
        v = _sub(subj_pos, cam_pos)
        z = max(0.20, _dot(v, f))
        half_w = z * (18.0 / float(focal))
        half_h = z * (10.125 / float(focal))
        shift_r = (0.5 - h_frac) * 2.0 * half_w
        shift_u = (v_frac - 0.5) * 2.0 * half_h
        tgt = [
            subj_pos[0] + r[0] * shift_r + u[0] * shift_u,
            subj_pos[1] + r[1] * shift_r + u[1] * shift_u,
            subj_pos[2] + r[2] * shift_r + u[2] * shift_u,
        ]
    return [round(tgt[0], 4), round(tgt[1], 4), round(tgt[2], 4)]


_LIN_EYE_W = [1.68, round(FLOOR_Y + 1.56, 4), 3.28]

# Golden Ratio Stage Presets (ST1-ST9): alternating 38.2%/61.8% lead-room + eyes on 38.2% upper golden line + >=55deg angle cuts!
_ST1_POS = local_to_world(LIN_STAGE_POS, LIN_STAGE_YAW, 0.00, 1.40, 2.02, False)
_ST2_POS = [0.42, round(FLOOR_Y + 1.54, 4), 1.48]
_ST3_POS = local_to_world(LIN_STAGE_POS, LIN_STAGE_YAW, -1.32, 1.42, 1.58, False)
_ST4_POS = [3.26, round(FLOOR_Y + 1.50, 4), 2.52]
_ST5_POS = [0.72, round(FLOOR_Y + 0.72, 4), 1.85]
_ST6_POS = [-1.08, round(FLOOR_Y + 1.50, 4), 0.78]
_ST7_POS = [3.18, round(FLOOR_Y + 1.72, 4), 1.76]
_ST8_POS = local_to_world(LIN_STAGE_POS, LIN_STAGE_YAW, 0.00, 1.48, 1.58, False)
_ST9_POS = [1.68, round(FLOOR_Y + 1.48, 4), 0.32]

STAGE_CAMS = {
    # ST1: Left golden (38.2%) + upper golden eyes (38.2%) -> balanced stage breathing room on right!
    "ST1": dict(pos=_ST1_POS, tgt=golden_tgt(_ST1_POS, _LIN_EYE_W, 32.0, 0.382, 0.382), focal=32.0),
    # ST2 (Left-front 3/4, Lin faces screen-right): Left golden (38.2%) lead-room!
    "ST2": dict(pos=_ST2_POS, tgt=golden_tgt(_ST2_POS, _LIN_EYE_W, 35.0, 0.382, 0.382), focal=35.0),
    # ST3 (Right-front 3/4, ~82deg from ST2, Lin faces screen-left): Right golden (61.8%) lead-room! (Mirrored 1:1 on S11!)
    "ST3": dict(pos=_ST3_POS, tgt=golden_tgt(_ST3_POS, _LIN_EYE_W, 34.0, 0.618, 0.382), focal=34.0),
    # ST4 (Intimate right-side, Lin faces screen-left): Right golden (61.8%) lead-room + generous headroom!
    "ST4": dict(pos=_ST4_POS, tgt=golden_tgt(_ST4_POS, _LIN_EYE_W, 36.0, 0.618, 0.415), focal=36.0, st4_rim_mode=True),
    # ST5 (Heroic low angle left-front): Left golden (38.2%) + eyes at 37%!
    "ST5": dict(pos=_ST5_POS, tgt=golden_tgt(_ST5_POS, _LIN_EYE_W, 38.0, 0.382, 0.370), focal=38.0),
    # ST6 (Left-front 3/4 warm Bokeh, gaze turns right toward SE Booth in S55!): intimate 50mm 3/4 lit portrait!
    "ST6": dict(
        pos=_ST6_POS,
        tgt=golden_tgt(_ST6_POS, _LIN_EYE_W, 50.0, 0.382, 0.382),
        focal=50.0,
        dof_focus_dist=3.72,
        dof_aperture=2.4,
    ),
    # ST7 (High-right arch-bulbs Bokeh): Right golden (60.0%) framing warm Edison orbs into golden spiral!
    "ST7": dict(
        pos=_ST7_POS,
        tgt=golden_tgt(_ST7_POS, _LIN_EYE_W, 44.0, 0.600, 0.415),
        focal=44.0,
        dof_focus_dist=2.14,
        dof_aperture=1.4,
    ),
    # ST8 (Outro warm smile looking right toward SE Booth): Left golden (38.2%) tender lead-room + clean >=12% hair headroom!
    "ST8": dict(pos=_ST8_POS, tgt=golden_tgt(_ST8_POS, _LIN_EYE_W, 36.0, 0.382, 0.440), focal=36.0),
    # ST9 (Heroic symmetrical cabaret arch wide): Centered horizontally (50.0%) with eyes locked on upper golden line (38.2%)!
    "ST9": dict(pos=_ST9_POS, tgt=golden_tgt(_ST9_POS, _LIN_EYE_W, 24.0, 0.500, 0.382), focal=24.0),
}


def polyline_length(pts):
    return sum(math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]) for i in range(len(pts) - 1))


def sample_polyline_dist(pts, dist):
    """Sample (x, z, yaw_deg) at arc-length distance `dist` along 2D polyline `pts`.
    Paper puppet local -Z is front => forward = (-sin(yaw), -cos(yaw))."""
    tot = polyline_length(pts)
    if tot < 1e-6:
        return pts[0][0], pts[0][1], 90.0
    dist = max(0.0, min(tot, dist))
    acc = 0.0
    for i in range(len(pts) - 1):
        p0, p1 = pts[i], pts[i + 1]
        dx, dz = p1[0] - p0[0], p1[1] - p0[1]
        L = math.hypot(dx, dz)
        if L < 1e-6:
            continue
        if acc + L >= dist or i == len(pts) - 2:
            lu = clamp01((dist - acc) / L)
            x = lerp(p0[0], p1[0], lu)
            z = lerp(p0[1], p1[1], lu)
            yaw = math.degrees(math.atan2(-dx, -dz)) % 360.0
            return x, z, yaw
        acc += L
    return pts[-1][0], pts[-1][1], 90.0


def solve_leg_2bone_along_s(hip_s, hip_y, foot_s, foot_y, L1=0.43, L2=0.43):
    """Exact 2-bone sagittal leg IK along walking arc coordinate s (positive = forward)."""
    fwd = foot_s - hip_s
    down = hip_y - foot_y
    d = max(0.08, min((L1 + L2) * 0.996, math.hypot(fwd, down)))
    cos_knee = max(-1.0, min(1.0, (L1 * L1 + L2 * L2 - d * d) / (2.0 * L1 * L2)))
    knee_bend = math.pi - math.acos(cos_knee)
    ang_target = math.atan2(fwd, down)
    cos_alpha = max(-1.0, min(1.0, (L1 * L1 + d * d - L2 * L2) / (2.0 * L1 * d)))
    alpha = math.acos(cos_alpha)
    return round(math.degrees(ang_target + alpha), 2), round(-math.degrees(knee_bend), 2)


def foot_s_y(t_walk, v, stride, step_freq, phase_offset):
    """Exact stance-locked walking foot trajectory along arc-length s (ZERO foot slide, 16% double-support!)."""
    T_cyc = 2.0 / step_freq
    cyc_f = (t_walk / T_cyc) + phase_offset
    k = math.floor(cyc_f)
    u = cyc_f - k
    s_plant = v * ((k + 0.29 - phase_offset) * T_cyc)
    s_next = v * ((k + 1.0 + 0.29 - phase_offset) * T_cyc)
    stance_frac = 0.58
    if u < stance_frac:
        return s_plant, 0.0
    s = (u - stance_frac) / (1.0 - stance_frac)
    ease = s * s * s * (10.0 + s * (-15.0 + 6.0 * s))
    return s_plant + (s_next - s_plant) * ease, 0.062 * math.sin(math.pi * s)


def solve_walk_pose(pts, t_walk, v=0.60, step_freq=1.30, L1=0.43, L2=0.43, hip_h=0.90):
    """Return exact zero-foot-slide walking pose along polyline `pts` at elapsed time `t_walk`."""
    tot = polyline_length(pts)
    t_walk = max(0.0, t_walk)
    dist = min(tot, v * t_walk)
    x, z, yaw = sample_polyline_dist(pts, dist)
    # Smoothly stop gait if reached end of polyline
    if dist >= tot - 1e-4:
        return dict(
            pos=[round(x, 4), round(FLOOR_Y, 4), round(z, 4)],
            yaw=round(yaw, 2),
            hip_bob=0.0, hip_roll=0.0, torso_yaw=0.0,
            legL=[0.0, 0.0], legR=[0.0, 0.0],
        )
    stride = v / step_freq  # 0.4615 m >= 0.45 m
    phase = t_walk * step_freq * math.pi
    hip_bob = -0.022 + 0.014 * math.cos(2.0 * phase)
    hip_y_rel = hip_h + hip_bob - 0.02
    hip_roll = 1.6 * math.sin(phase)
    torso_yaw = -3.2 * math.sin(phase)

    fsL, fyL = foot_s_y(t_walk, v, stride, step_freq, 0.0)
    fsR, fyR = foot_s_y(t_walk, v, stride, step_freq, 0.5)
    # Ramp leg swing smoothly in over first 0.25s and out over last 0.25s
    fade = clamp01(t_walk / 0.25) * clamp01((tot - dist) / 0.18)
    thL, shL = solve_leg_2bone_along_s(dist, hip_y_rel, dist + (fsL - dist) * fade, fyL * fade, L1, L2)
    thR, shR = solve_leg_2bone_along_s(dist, hip_y_rel, dist + (fsR - dist) * fade, fyR * fade, L1, L2)
    return dict(
        pos=[round(x, 4), round(FLOOR_Y, 4), round(z, 4)],
        yaw=round(yaw, 2),
        hip_bob=round(hip_bob * fade, 4),
        hip_roll=round(hip_roll * fade, 2),
        torso_yaw=round(torso_yaw * fade, 2),
        legL=[thL, shL],
        legR=[thR, shR],
    )


def tray_carry_hands(pl_pos, pl_yaw, hip_bob=0.0):
    """Compute stomach-level tray world pos + horizontal-forearm L/R IK targets for Paper_Lin."""
    rad = math.radians(pl_yaw)
    fwd_x, fwd_z = -math.sin(rad), -math.cos(rad)
    rgt_x, rgt_z = -math.cos(rad), math.sin(rad)   # anat right = local -X
    tx = pl_pos[0] + fwd_x * 0.305
    ty = FLOOR_Y + 1.035 + hip_bob * 0.5
    tz = pl_pos[2] + fwd_z * 0.305
    ik_L = [round(tx + rgt_x * 0.165 - fwd_x * 0.01, 4), round(ty + 0.012, 4), round(tz + rgt_z * 0.165 - fwd_z * 0.01, 4)]
    ik_R = [round(tx - rgt_x * 0.165 - fwd_x * 0.01, 4), round(ty + 0.012, 4), round(tz - rgt_z * 0.165 - fwd_z * 0.01, 4)]
    return [round(tx, 4), round(ty, 4), round(tz, 4)], (pl_yaw + 90.0) % 360.0, ik_L, ik_R


def base_paper_frame(t):
    """Return a clean baseline PaperV5Frame dict with neutral non-destructive defaults."""
    return {
        "t": round(t, 5),
        "pl_pos": [7.38, round(FLOOR_Y, 4), -1.00],
        "pl_yaw": 90.0,
        "pl_hip_bob": 0.0,
        "pl_hip_roll": 0.0,
        "pl_torso_lift": 0.0,
        "pl_torso": [0.0, 0.0, 0.0],
        "pl_head": [0.0, 0.0, 0.0],
        "pl_skirt_roll": 0.0,
        "pl_skirt_sit_deg": 0.0,
        "pl_legL": [0.0, 0.0],
        "pl_legR": [0.0, 0.0],
        "pl_armL": [6.0, 0.0, -5.0, 12.0, 0.0],
        "pl_armR": [6.0, 0.0, 5.0, 12.0, 0.0],
        "ik_w_L": 0.0,
        "ik_tgt_L": None,
        "ik_pole_L": None,
        "ik_w_R": 0.0,
        "ik_tgt_R": None,
        "ik_pole_R": None,
        "pl_eyes": "Eyes_Open",
        "pl_mouth": "Mouth_Neutral",
        "pl_brow": "Brow_Flat",
        "tray_pos": [7.88, round(BAR_TOP_Y + 0.02, 4), -1.48],
        "tray_yaw": 90.0,
        "tray_rot": None,
        "tray_cup_vis": -1,
        "exterior_mode": 0,
        "boat_z": -2.18,
        "dimmer_deg": 0.0,
        "hall_dim_scale": 1.0,
        "stage_spot_scale": 1.0,
        "tikka_vis": -1,
        "korma_vis": -1,
        "gambas_vis": -1,
        "fork_vis": -1,
        "boy_cup_vis": -1,
        "cup1_vis": -1,
        "se_cup_vis": -1,
        "cal_flip_deg": 0.0,
        "cal_mer_vis": 1,
        "torn_page_vis": -1,
        "menu_se_vis": 1,
        "menu_se_in_stand": 1,
        "menu_se_flip": 0.0,
        "menu_se_folded_vis": -1,
        "menu_bar_in_stand": 1,
        "menu_bar_flip": 0.0,
        "scarf_mode": 1,
        "scarf_pos": [6.76, round(BAR_TOP_Y, 4), -0.80],
        "scarf_rot": [0.0, 10.0, 0.0],
        "p4_cup_vis": -1,
        "p3_pos": [6.30, round(FLOOR_Y, 4), -0.96],
        "p3_yaw": 270.0,
        "p3_hip_y": 0.802,
        "p3_legL": [58.0, -104.0],
        "p3_legR": [58.0, -104.0],
        "p3_body": [-3.0, 0.0, 0.0],
        "p3_head": [0.0, 0.0, 0.0],
        "p3_eyes": "Eyes_Open",
        "p3_mouth": "Mouth_Neutral",
        "p3_brow": "Brow_Flat",
        "p6_body": [-1.5, 0.0, -1.2],
        "p6_head": [-2.0, -6.0, 0.0],
        "p6_eyes": "Eyes_Open",
        "p6_mouth": "Mouth_Neutral",
        "p6_brow": "Brow_Flat",
        "boy_yaw": 270.0,
        "boy_body": [-3.0, 0.0, 0.0],
        "boy_head": [10.0, 0.0, 0.0],
        "boy_eyes": "Eyes_Open",
        "boy_mouth": "Mouth_Neutral",
        "boy_brow": "Brow_Flat",
        "p4_body": [-1.5, 0.0, 1.2],
        "p4_head": [-2.0, 0.0, 0.0],
        "p4_eyes": "Eyes_Open",
        "p4_mouth": "Mouth_Neutral",
        "p4_brow": "Brow_Flat",
        "tv_clip": "ch1_waltz",
        "tv_frame": 0,
    }


def build_shot_frames_with_transitions(f0, n_frames, shot_defs, cut_halves, eval_cam_fn):
    """Build ShotCamFrameV5 list for an Act:
    - shot_defs: list of dicts {shot, i0, i1, cadence, use_alt_b_in?}
    - cut_halves: list of len(shot_defs)-1 integers (5 = 11f dissolve, 1 = 3f soft-cut)
    - eval_cam_fn(shot_name, f_master, t_master) -> dict(pos, tgt, focal, st4_rim_mode?, dof_focus_dist?, dof_aperture?, lin_look_tgt?, fade_black?)
    """
    cuts = [shot_defs[k]["i1"] for k in range(len(shot_defs) - 1)]
    out = []
    for i in range(n_frames):
        f_m = f0 + i
        t_m = f_m / float(FPS)
        # Find active shot
        cur_k = len(shot_defs) - 1
        for k, sd in enumerate(shot_defs):
            if sd["i0"] <= i < sd["i1"]:
                cur_k = k
                break
        sd = shot_defs[cur_k]
        cam_a = eval_cam_fn(sd["shot"], f_m, t_m)

        # Check if inside any transition window [cut - half, cut + half]
        diss_w = 0.0
        cam_b = None
        cad_b = sd["cadence"]
        use_alt_b = False
        shot_a_name = sd["shot"]
        cad_a = sd["cadence"]
        paper_idx_a = i
        paper_idx_b = i

        shot_b_name = shot_a_name
        for ci, (cut_i, dh) in enumerate(zip(cuts, cut_halves)):
            if dh > 0 and (cut_i - dh) <= i <= (cut_i + dh):
                sd_prev = shot_defs[ci]
                sd_next = shot_defs[ci + 1]
                shot_a_name = sd_prev["shot"]
                shot_b_name = sd_next["shot"]
                cad_a = sd_prev["cadence"]
                cad_b = sd_next["cadence"]
                cam_a = eval_cam_fn(sd_prev["shot"], f_m, t_m)
                cam_b = eval_cam_fn(sd_next["shot"], f_m, t_m)
                diss_w = round((i - (cut_i - dh) + 1) / float(2 * dh + 2), 4)
                use_alt_b = bool(sd_next.get("use_alt_b_in", False))
                # Clamp Layer A strictly inside Shot A's range & Layer B strictly inside Shot B's range
                # so neither layer EVER teleports/vanishes across the cut midpoint!
                pa = max(sd_prev["i0"], min(sd_prev["i1"] - 1, i))
                pb = max(sd_next["i0"], min(sd_next["i1"] - 1, i))
                if cad_a == 12 and ((f0 + pa) % 2 == 1) and pa > sd_prev["i0"]:
                    pa -= 1
                if cad_b == 12 and ((f0 + pb) % 2 == 1) and pb + 1 < sd_next["i1"]:
                    pb += 1
                paper_idx_a = pa
                paper_idx_b = pb
                break

        t_l_a = ((f_m - (f_m % 2)) / float(FPS)) if cad_a == 12 else t_m
        t_l_b = ((f_m - (f_m % 2)) / float(FPS)) if cad_b == 12 else t_m
        l_a = eval_stage_lights_v5(shot_a_name, t_l_a, cad_a)
        l_b = eval_stage_lights_v5(shot_b_name, t_l_b, cad_b) if cam_b else l_a

        out.append({
            "f": f_m,
            "t": round(t_m, 5),
            "shot": shot_a_name,
            "cadence": cad_a,
            "cam_pos": cam_a["pos"],
            "cam_tgt": cam_a["tgt"],
            "cam_focal": cam_a["focal"],
            "dissolve_w": diss_w,
            "cadence_b": cad_b,
            "use_alt_b": use_alt_b,
            "paper_idx_a": paper_idx_a,
            "paper_idx_b": paper_idx_b,
            "cam2_pos": cam_b["pos"] if cam_b else None,
            "cam2_tgt": cam_b["tgt"] if cam_b else None,
            "cam2_focal": cam_b["focal"] if cam_b else cam_a["focal"],
            "fade_black": round(float(cam_a.get("fade_black", 0.0)), 4),
            "st4_rim_mode": bool(cam_a.get("st4_rim_mode", False)),
            "st4_rim_mode_b": bool(cam_b.get("st4_rim_mode", False)) if cam_b else False,
            "dof_focus_dist": float(cam_a.get("dof_focus_dist", 0.0)),
            "dof_aperture": float(cam_a.get("dof_aperture", 0.0)),
            "dof_focus_dist_b": float(cam_b.get("dof_focus_dist", 0.0)) if cam_b else 0.0,
            "dof_aperture_b": float(cam_b.get("dof_aperture", 0.0)) if cam_b else 0.0,
            "lin_look_tgt": cam_a.get("lin_look_tgt", None),
            "lk_key": l_a["lk_key"],
            "lk_left": l_a["lk_left"],
            "lk_right": l_a["lk_right"],
            "lk_rim": l_a["lk_rim"],
            "lk_foot": l_a["lk_foot"],
            "lk_cafe_a": l_a["lk_cafe_a"],
            "lk_cafe_b": l_a["lk_cafe_b"],
            "hall_mult": l_a["hall_mult"],
            "lk_key_b": l_b["lk_key"],
            "lk_left_b": l_b["lk_left"],
            "lk_right_b": l_b["lk_right"],
            "lk_rim_b": l_b["lk_rim"],
            "lk_foot_b": l_b["lk_foot"],
            "lk_cafe_a_b": l_b["lk_cafe_a"],
            "lk_cafe_b_b": l_b["lk_cafe_b"],
            "hall_mult_b": l_b["hall_mult"],
        })
    return out
