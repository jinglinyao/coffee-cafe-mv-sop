r"""Full-song (0.00 - 202.00 s @ 60 fps) natural standing-mic performance & human facial acting track for 3D Lin (v5.1 Rev 3):
- Strictly bans uncanny VRoid shapes (Fcl_EYE_Fun, Fcl_EYE_Close_L, Fcl_BRW_Joy, Fcl_BRW_Fun, high Fcl_MTH_Joy)
  that previously squashed eyelashes into black blobs or distorted eyebrows/mouths.
- Uses ONLY verified, clean, mutually-compatible lin.vrm blendshapes (A/I/U/E/O lip-sync + gentle Fcl_MTH_Fun/Up
  closed smile when silent + clean Fcl_BRW_Sorrow/Surprised + strictly non-overlapping Fcl_EYE_Sorrow/Spread/Close),
  enforcing make_face.py's openness guard so eyelid shapes NEVER collide with blinks or lidRest.
- Replaces stiff splayed mannequin gestures (SHRUG_PARIS, floating THINK_CHIN/CHEEK_SIGH, flat paddle HEART_SOFT)
  with soft, fluid French chanson singer hand poses (cascading curled fingers, tucked natural elbows, slower 1.05-1.35s
  overlapping musical arcs & restored human-scale A.life breathing).
Outputs:
  <PROJECT_ROOT>\work\v5\full\key_v5.bin
  <PROJECT_ROOT>\work\v5\full\face_v5.json
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, math, os, sys
import numpy as np

sys.path.insert(0, str(LINSING_DIR / 'pipeline\\lin_sing'))
from keyanim import Anim, mirror, unit

RIG_PATH = str(PROJECT_ROOT / 'work' / 'full_v4' / 'rig_sheet_v4.json') if (PROJECT_ROOT / 'work' / 'full_v4' / 'rig_sheet_v4.json').exists() else str(PROJECT_ROOT / 'docs' / 'data' / 'rig_sheet_default.json')
STRUCT_PATH = str(PROJECT_ROOT / 'work' / 'audio' / 'structure.json') if (PROJECT_ROOT / 'work' / 'audio' / 'structure.json').exists() else str(PROJECT_ROOT / 'docs' / 'data' / 'structure.json')
LYRICS_PATH = next((str(PROJECT_ROOT / 'work' / 'audio' / fn) for fn in ('lyrics_aligned_v3_mms.json', 'lyrics_aligned_v2.json', 'lyrics_input.json') if (PROJECT_ROOT / 'work' / 'audio' / fn).exists()), str(PROJECT_ROOT / 'docs' / 'data' / 'lyrics_input.example.json'))
FACE_SRC = str(PROJECT_ROOT / os.path.join('work', 'full_v4', 'face_v4.json'))
OUT_DIR = str(PROJECT_ROOT / os.path.join('work', 'v5', 'full'))
OUT_BIN = os.path.join(OUT_DIR, "key_v5.bin")
OUT_FACE = os.path.join(OUT_DIR, "face_v5.json")

V = lambda *a: np.array(a, float)

# Strictly verified, mutually-compatible lin.vrm blendshapes (ZERO Fcl_EYE_Fun, ZERO Fcl_EYE_Close_L, ZERO Fcl_BRW_Joy/Fun, ZERO Fcl_MTH_Joy!)
ALL_FACE_NAMES = [
    "Fcl_MTH_A", "Fcl_MTH_Close", "Fcl_MTH_E", "Fcl_MTH_I", "Fcl_MTH_O", "Fcl_MTH_U",
    "Fcl_BRW_Sorrow", "Fcl_BRW_Surprised",
    "Fcl_EYE_Close", "Fcl_EYE_Joy", "Fcl_EYE_Sorrow", "Fcl_EYE_Spread",
    "Fcl_MTH_Fun", "Fcl_MTH_Up", "Fcl_MTH_Sorrow",
]


def patch_face_v5():
    """Upgrade face_v4.json -> natural, human, zero-uncanny face_v5.json."""
    data = json.load(open(FACE_SRC, encoding="utf-8"))
    fps = float(data["fps"])
    n = int(data["count"])
    t0 = float(data.get("t0", 0.0))
    old_names = data["names"]
    m_old = len(old_names)
    w_old = np.asarray(data["w"], dtype=np.float32).reshape(n, m_old)
    open_arr = np.asarray(data.get("open", [0.0] * n), dtype=np.float32)

    m_new = len(ALL_FACE_NAMES)
    idx = {nm: k for k, nm in enumerate(ALL_FACE_NAMES)}
    W = np.zeros((n, m_new), dtype=np.float32)

    # Copy original lip-sync vowels & baseline channels cleanly
    for k_old, nm in enumerate(old_names):
        if nm in idx:
            W[:, idx[nm]] = w_old[:, k_old]

    # Remove automatic blinks during S59-S60 warm open-eyed outro smile (195.8..201.5s)
    blinks = [b for b in list(data["blinks"]) if not (195.8 <= float(b) <= 201.5)]

    def smooth(a, b, x):
        if x <= a:
            return 0.0
        if x >= b:
            return 1.0
        u = (x - a) / (b - a)
        return u * u * (3.0 - 2.0 * u)

    def env(t, a, b, c, d):
        return smooth(a, b, t) * (1.0 - smooth(c, d, t))

    def vowel_activity(i):
        # Measure real vowel opening from baked lip-sync so mouth emotion shapes NEVER distort sung vowels!
        return float(max(
            W[i, idx["Fcl_MTH_A"]], W[i, idx["Fcl_MTH_E"]], W[i, idx["Fcl_MTH_I"]],
            W[i, idx["Fcl_MTH_O"]], W[i, idx["Fcl_MTH_U"]],
            float(open_arr[i]) if i < len(open_arr) else 0.0,
        ))

    def add_ch(i, name, val, is_mouth_emo=False):
        k = idx[name]
        if is_mouth_emo:
            va = vowel_activity(i)
            # Soft subtle smile corner lift while singing; full gentle closed smile during pauses!
            val *= max(0.08, 1.0 - 1.10 * va)
        W[i, k] = max(W[i, k], min(0.95, float(val)))

    # Sculpt subtle, organic, human French chanson expressions (remember SingDriver emoGain=1.35 on BRW_* & EYE_Sorrow!)
    for i in range(n):
        t = t0 + i / fps
        # Keep baseline v4 brow sorrow soft & eye_joy very modest so eyes NEVER squash with lidRest=0.14!
        W[i, idx["Fcl_BRW_Sorrow"]] = min(float(W[i, idx["Fcl_BRW_Sorrow"]]), 0.16)
        W[i, idx["Fcl_EYE_Joy"]] = min(float(W[i, idx["Fcl_EYE_Joy"]]), 0.08)

        # ---- S02 (2.32-5.48s): Calm shy start -> warm welcoming gaze ----
        if 2.0 <= t <= 5.6:
            e_shy = env(t, 2.0, 2.5, 3.8, 4.5)
            e_warm = env(t, 4.2, 4.7, 5.2, 5.6)
            add_ch(i, "Fcl_EYE_Close", 0.20 * e_shy)
            add_ch(i, "Fcl_BRW_Sorrow", 0.14 * e_shy)
            add_ch(i, "Fcl_EYE_Spread", 0.12 * e_warm)
            add_ch(i, "Fcl_MTH_Fun", 0.24 * e_warm, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.22 * e_warm, is_mouth_emo=True)

        # ---- S03 (5.48-8.20s, bg): Warm welcoming smile ----
        if 5.5 <= t <= 8.2:
            e = env(t, 5.5, 6.0, 7.6, 8.2)
            add_ch(i, "Fcl_EYE_Spread", 0.10 * e)
            add_ch(i, "Fcl_MTH_Fun", 0.26 * e, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.20 * e, is_mouth_emo=True)

        # ---- S04 (8.20-13.10s, Verse 1 ST1): Dreamy pondering -> gentle warm smile ----
        if 8.1 <= t <= 13.2:
            e_think = env(t, 8.2, 8.8, 10.6, 11.2)
            e_delight = env(t, 10.9, 11.5, 12.6, 13.15)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.65 * max(e_think, e_delight))
            add_ch(i, "Fcl_BRW_Surprised", 0.14 * e_think + 0.12 * e_delight)
            add_ch(i, "Fcl_EYE_Spread", 0.14 * max(e_think, e_delight))
            add_ch(i, "Fcl_MTH_Fun", 0.26 * e_think + 0.30 * e_delight, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.22 * e_delight, is_mouth_emo=True)

        # ---- S09 (26.46-30.56s, Chorus 1 ST2): Playful Parisian charm & bright eyes (ZERO forced wink!) ----
        if 26.3 <= t <= 30.7:
            e_play = env(t, 26.5, 27.2, 29.9, 30.6)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.80 * e_play)
            add_ch(i, "Fcl_BRW_Surprised", 0.18 * e_play)
            add_ch(i, "Fcl_EYE_Spread", 0.18 * e_play)
            add_ch(i, "Fcl_MTH_Fun", 0.30 * e_play, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.24 * e_play, is_mouth_emo=True)

        # ---- S10 (30.56-35.08s, Chorus 1 ST3): Thoughtful weighing -> soft rueful sigh ----
        if 30.5 <= t <= 35.4:
            e_weigh = env(t, 30.7, 31.2, 32.8, 33.4)
            e_sigh = env(t, 33.3, 33.9, 34.9, 35.4)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.65 * e_weigh)
            add_ch(i, "Fcl_BRW_Surprised", 0.16 * e_weigh)
            add_ch(i, "Fcl_EYE_Spread", 0.12 * e_weigh)
            add_ch(i, "Fcl_MTH_Fun", 0.22 * e_weigh, is_mouth_emo=True)
            add_ch(i, "Fcl_BRW_Sorrow", 0.26 * e_sigh)
            add_ch(i, "Fcl_EYE_Sorrow", 0.24 * e_sigh)

        # ---- S13 (41.80-46.40s, Chorus 1 ST4 candlelit): Tender weary sigh + 0.55s peaceful eye close ----
        if 41.7 <= t <= 46.5:
            e_trb = env(t, 41.8, 42.3, 43.9, 44.5)
            e_cl = env(t, 44.52, 44.78, 45.30, 45.58)
            e_peace = env(t, 44.3, 44.8, 45.8, 46.4)
            add_ch(i, "Fcl_BRW_Sorrow", 0.32 * e_trb + 0.16 * e_peace)
            add_ch(i, "Fcl_EYE_Sorrow", 0.28 * e_trb)
            add_ch(i, "Fcl_MTH_Sorrow", 0.20 * e_trb, is_mouth_emo=True)
            add_ch(i, "Fcl_EYE_Close", 0.90 * e_cl)
            add_ch(i, "Fcl_MTH_Up", 0.16 * e_peace, is_mouth_emo=True)

        # ---- S19-S20 (59.5-67.1s, Chorus 2 Peak ST9): Bright joyful French chanson peak! ----
        if 59.5 <= t <= 67.1:
            e_pk = env(t, 62.4, 63.1, 66.0, 67.0)
            e_bg = env(t, 59.5, 60.2, 62.2, 62.8)
            e_all = max(e_pk, 0.7 * e_bg)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.85 * e_all)
            add_ch(i, "Fcl_BRW_Surprised", 0.16 * e_all)
            add_ch(i, "Fcl_EYE_Spread", 0.16 * e_all)
            add_ch(i, "Fcl_EYE_Joy", 0.12 * e_pk)
            add_ch(i, "Fcl_MTH_Fun", 0.32 * e_all, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.24 * e_all, is_mouth_emo=True)

        # ---- S24 (78.0-81.7s, Chorus 2 ST6): Warm wistful drowsy half-lids ----
        if 78.0 <= t <= 81.7:
            e_wist = env(t, 78.1, 78.6, 80.6, 81.6)
            e_half = env(t, 79.45, 79.95, 81.35, 81.65)
            add_ch(i, "Fcl_BRW_Sorrow", 0.24 * e_wist)
            add_ch(i, "Fcl_EYE_Sorrow", 0.20 * e_wist)
            add_ch(i, "Fcl_EYE_Close", 0.44 * e_half)
            add_ch(i, "Fcl_MTH_Up", 0.18 * e_wist, is_mouth_emo=True)

        # ---- S31 (98.9-103.0s, Chorus 3 ST1): Lively witty choice-weighing ----
        if 98.9 <= t <= 103.0:
            e = env(t, 99.1, 99.6, 102.4, 102.95)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.80 * e)
            add_ch(i, "Fcl_BRW_Surprised", 0.18 * e)
            add_ch(i, "Fcl_EYE_Spread", 0.16 * e)
            add_ch(i, "Fcl_MTH_Fun", 0.28 * e, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.22 * e, is_mouth_emo=True)

        # ---- S32 (102.95-105.2s, Chorus 3 ST7 arch bulbs): Bright clear amused eyes + charming Parisian smile (ZERO creepy wink!) ----
        if 102.9 <= t <= 105.25:
            e = env(t, 103.0, 103.5, 104.7, 105.2)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.85 * e)
            W[i, idx["Fcl_EYE_Joy"]] = min(float(W[i, idx["Fcl_EYE_Joy"]]), 0.06)
            add_ch(i, "Fcl_BRW_Surprised", 0.16 * e)
            add_ch(i, "Fcl_EYE_Spread", 0.18 * e)
            add_ch(i, "Fcl_MTH_Fun", 0.30 * e, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.24 * e, is_mouth_emo=True)

        # ---- S33 (105.16-109.35s, Chorus 3 ST5 low angle): Candid warm grin ----
        if 105.1 <= t <= 109.4:
            e = env(t, 105.2, 105.8, 108.8, 109.35)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.80 * e)
            add_ch(i, "Fcl_BRW_Surprised", 0.15 * e)
            add_ch(i, "Fcl_EYE_Spread", 0.14 * e)
            add_ch(i, "Fcl_EYE_Joy", 0.10 * e)
            add_ch(i, "Fcl_MTH_Fun", 0.30 * e, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.22 * e, is_mouth_emo=True)

        # ---- S46 (149.9-154.7s, Chorus 4 ST4 candlelit): Tender vulnerable gaze ----
        if 149.9 <= t <= 154.7:
            e_bow = env(t, 149.95, 150.4, 151.3, 151.9)
            e_ten = env(t, 151.5, 152.2, 154.0, 154.65)
            add_ch(i, "Fcl_BRW_Sorrow", 0.30 * e_bow + 0.24 * e_ten)
            add_ch(i, "Fcl_EYE_Sorrow", 0.24 * e_bow + 0.20 * e_ten)
            add_ch(i, "Fcl_EYE_Close", 0.24 * e_bow)
            add_ch(i, "Fcl_MTH_Up", 0.16 * e_ten, is_mouth_emo=True)

        # ---- S48 (157.0-162.0s, Chorus 4 ST2): Gentle rueful thought -> soft warm smile + clear vowel boost ----
        if 157.0 <= t <= 162.0:
            for vch in ("Fcl_MTH_A", "Fcl_MTH_E", "Fcl_MTH_I", "Fcl_MTH_O", "Fcl_MTH_U"):
                W[i, idx[vch]] = min(0.92, float(W[i, idx[vch]]) * 1.38)
            e_rue = env(t, 157.1, 157.6, 159.1, 159.7)
            e_sm = env(t, 159.4, 160.0, 161.5, 161.95)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.80 * e_sm)
            add_ch(i, "Fcl_BRW_Sorrow", 0.22 * e_rue)
            add_ch(i, "Fcl_EYE_Spread", 0.14 * e_sm)
            add_ch(i, "Fcl_MTH_Fun", 0.30 * e_sm, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.24 * e_sm, is_mouth_emo=True)

        # ---- S50 (164.5-168.8s, Chorus 4 ST7): 2-beat facial arc (wistful confiding -> warm blooming smile) + gentle vowel boost ----
        if 164.5 <= t <= 168.8:
            for vch in ("Fcl_MTH_A", "Fcl_MTH_E", "Fcl_MTH_I", "Fcl_MTH_O", "Fcl_MTH_U"):
                W[i, idx[vch]] = min(0.90, float(W[i, idx[vch]]) * 1.24)
            e_wist = env(t, 164.6, 165.1, 166.3, 166.9)
            e_bloom = env(t, 166.5, 167.1, 168.2, 168.75)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.78 * e_bloom)
            add_ch(i, "Fcl_BRW_Sorrow", 0.22 * e_wist)
            add_ch(i, "Fcl_EYE_Sorrow", 0.16 * e_wist)
            add_ch(i, "Fcl_BRW_Surprised", 0.14 * e_bloom)
            add_ch(i, "Fcl_EYE_Spread", 0.16 * e_bloom)
            add_ch(i, "Fcl_MTH_Fun", 0.30 * e_bloom, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.26 * e_bloom, is_mouth_emo=True)

        # ---- S52 (170.8-174.4s, Chorus 5 Warmest Finale ST3): Radiant heartfelt warmth ----
        if 170.8 <= t <= 174.4:
            e = env(t, 170.9, 171.5, 173.7, 174.35)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.85 * e)
            add_ch(i, "Fcl_BRW_Surprised", 0.14 * e)
            add_ch(i, "Fcl_EYE_Spread", 0.16 * e)
            add_ch(i, "Fcl_EYE_Joy", 0.12 * e)
            add_ch(i, "Fcl_MTH_Fun", 0.32 * e, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.26 * e, is_mouth_emo=True)

        # ---- S55 (181.0-185.4s, Chorus 5 ST6 Gaze -> SE Booth): Tender fond smile ----
        if 181.0 <= t <= 185.4:
            e = env(t, 181.1, 181.6, 184.8, 185.35)
            W[i, idx["Fcl_BRW_Sorrow"]] *= (1.0 - 0.80 * e)
            add_ch(i, "Fcl_EYE_Spread", 0.12 * e)
            add_ch(i, "Fcl_MTH_Fun", 0.28 * e, is_mouth_emo=True)
            add_ch(i, "Fcl_MTH_Up", 0.24 * e, is_mouth_emo=True)

        # ---- S59-S60 (195.8-201.5s, Outro ST8 CU & Wide Finale): ----
        # 100% CLEAN, LUMINOUS, NATURAL HUMAN CLOSED-LIP SMILE!
        # ZERO Fcl_EYE_Joy (eliminates lidRest+EYE_Joy black-lash squash!), ZERO Fcl_MTH_Joy/I (eliminates open plastic grin!),
        # ZERO Fcl_BRW_Joy (eliminates detached high forehead brows!).
        if 195.8 <= t <= 201.5:
            e = smooth(196.0, 196.65, t)
            # Silence any stray post-song vowel weights so her outro smile is a pure gentle closed-lip smile!
            for vch in ("Fcl_MTH_A", "Fcl_MTH_E", "Fcl_MTH_I", "Fcl_MTH_O", "Fcl_MTH_U", "Fcl_MTH_Close", "Fcl_MTH_Sorrow"):
                W[i, idx[vch]] = 0.0
            W[i, idx["Fcl_EYE_Close"]] = 0.0
            W[i, idx["Fcl_EYE_Joy"]] = 0.0
            W[i, idx["Fcl_EYE_Sorrow"]] = 0.0
            W[i, idx["Fcl_BRW_Sorrow"]] = round(0.06 * e, 4)     # tiny touch of tender warmth in inner brow
            W[i, idx["Fcl_BRW_Surprised"]] = round(0.08 * e, 4)  # gentle soft lift
            W[i, idx["Fcl_EYE_Spread"]] = round(0.14 * e, 4)     # bright, clear, crystal-open irises!
            W[i, idx["Fcl_MTH_Fun"]] = round(0.32 * e, 4)        # natural gentle curved closed smile!
            W[i, idx["Fcl_MTH_Up"]] = round(0.28 * e, 4)         # soft upward mouth corners!

        # ---- UNIVERSAL OPENNESS GUARD (from make_face.py L206): NEVER stack eye-shape morphs onto closed lids! ----
        lid_now = float(W[i, idx["Fcl_EYE_Close"]])
        openness = max(0.0, 1.0 - lid_now * 1.35)
        W[i, idx["Fcl_EYE_Joy"]] *= openness
        W[i, idx["Fcl_EYE_Sorrow"]] *= openness
        W[i, idx["Fcl_EYE_Spread"]] *= openness

    data["names"] = ALL_FACE_NAMES
    data["w"] = [round(float(x), 4) for x in W.reshape(-1)]
    data["blinks"] = blinks
    with open(OUT_FACE, "w", encoding="utf-8") as fp:
        json.dump(data, fp)
    print(f"FACE_V5_REV3_OK: {OUT_FACE} | frames={n} @ {fps}fps | clean_channels={m_new} ({', '.join(ALL_FACE_NAMES[6:])})")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    patch_face_v5()

    rig_txt = "\n".join(l.split("//")[0] for l in open(RIG_PATH, encoding="utf-8").read().splitlines())
    rig = json.loads(rig_txt)
    GW, GF, GP = np.array(rig["gripR_wrist"]), np.array(rig["gripR_finger"]), np.array(rig["gripR_palm"])
    PW, PF, PP = np.array(rig["poleL_wrist"]), np.array(rig["poleL_finger"]), np.array(rig["poleL_palm"])

    bars = json.load(open(STRUCT_PATH, encoding="utf-8"))["bars"]
    lyrics = json.load(open(LYRICS_PATH, encoding="utf-8"))["lines"]

    T0, T1 = 0.0, 202.0
    A = Anim(T0, T1, fps=60)
    # Silky, human-paced transitions & natural breathing (restored human-scale A.life -> zero chaotic wobble or snappy pops!)
    A.style = dict(speed=0.76, over=0.035, spring_hz=1.42, spring_tau=0.28, bias=0.45, antic=0.025)
    A.life = dict(
        amount=1.0,
        hips=(0.0075, 0.0, 0.0035),
        torso=(0.75, 1.30, 0.65),
        head=(0.95, 1.15, 0.72),
        breath_torso=1.20,
        breath_shoulder=1.75,
        breath_hips=0.0024,
        hand=(0.0068, 0.0075, 0.0048),
        elbow=0.045,
        shoulder=0.95,
        fingers=0.032,
        hand_turn=0.042,
        react_yaw=2.4,
        react_pitch=1.5,
        react_lift=1.2,
    )

    # =========================================================================
    # Natural, Graceful French Chanson Singer Poses
    # (Soft cascading finger curls, naturally tucked elbows, ZERO stiff splayed paddles/claws!)
    # =========================================================================
    SOFT_CURL   = V(0.18, 0.26, 0.36, 0.45, 0.54)   # natural relaxed human singer hand curve
    GENTLE_OPEN = V(0.14, 0.20, 0.28, 0.36, 0.44)   # soft expressive open hand (never dead-flat!)
    HEART_CURL  = V(0.18, 0.24, 0.33, 0.42, 0.49)   # tender curved fingers near collarbone

    IDLE = dict(
        pos=V(0.178, 1.052, 0.218),
        fin=unit(V(-0.24, -0.74, 0.63)),
        palm=unit(V(-0.88, -0.06, -0.47)),
        pole=unit(V(0.50, -0.82, -0.28)),
        curl=SOFT_CURL, spread=0.02, chest=1,
    )
    REST_WAIST = dict(
        pos=V(0.202, 1.046, 0.162),
        fin=unit(V(0.06, -0.92, 0.38)),
        palm=unit(V(-0.92, -0.14, -0.36)),
        pole=unit(V(0.42, -0.86, -0.28)),
        curl=SOFT_CURL, spread=0.02, chest=1,
    )
    # v5.3.1 Wrist-Safe, Zero-Cuff-Gap & Zero-Chest/Cable-Clip Singer Hand Poses:
    # - Keep hand axis cleanly colinear with forearm (<=20deg wrist bend) so lin.vrm's open lace cuff NEVER exposes dark cavity or triangular gaps!
    CHEST = dict(
        pos=V(0.198, 1.242, 0.250),
        fin=unit(V(-0.54, 0.32, 0.78)),
        palm=unit(V(-0.78, -0.10, -0.62)),
        pole=unit(V(0.46, -0.84, -0.28)),
        curl=HEART_CURL, spread=0.03, chest=1,
    )
    HEART_GENTLE = dict(
        pos=V(0.194, 1.258, 0.248),
        fin=unit(V(-0.56, 0.34, 0.75)),
        palm=unit(V(-0.78, -0.12, -0.61)),
        pole=unit(V(0.46, -0.84, -0.28)),
        curl=HEART_CURL, spread=0.03, chest=1,
    )
    GESTURE_STORY = dict(
        pos=V(0.194, 1.186, 0.292),
        fin=unit(V(-0.08, 0.14, 0.98)),
        palm=unit(V(-0.76, 0.50, -0.41)),
        pole=unit(V(0.52, -0.82, -0.22)),
        curl=GENTLE_OPEN, spread=0.04, chest=1,
    )
    GESTURE_OPEN = dict(
        pos=V(0.224, 1.158, 0.302),
        fin=unit(V(0.20, 0.06, 0.98)),
        palm=unit(V(-0.72, 0.56, -0.40)),
        pole=unit(V(0.54, -0.80, -0.22)),
        curl=GENTLE_OPEN, spread=0.05, chest=1,
    )
    OFFER_LOW = dict(
        pos=V(0.196, 1.112, 0.282),
        fin=unit(V(0.08, -0.10, 0.99)),
        palm=unit(V(-0.76, 0.48, -0.43)),
        pole=unit(V(0.52, -0.82, -0.22)),
        curl=SOFT_CURL, spread=0.03, chest=1,
    )
    WEIGH_HIGH = dict(
        pos=V(0.228, 1.202, 0.296),
        fin=unit(V(0.20, 0.12, 0.97)),
        palm=unit(V(-0.70, 0.60, -0.38)),
        pole=unit(V(0.56, -0.78, -0.24)),
        curl=GENTLE_OPEN, spread=0.05, chest=1,
    )
    WEIGH_LOW = dict(
        pos=V(0.214, 1.124, 0.282),
        fin=unit(V(0.16, -0.06, 0.98)),
        palm=unit(V(-0.72, 0.56, -0.40)),
        pole=unit(V(0.54, -0.80, -0.24)),
        curl=SOFT_CURL, spread=0.04, chest=1,
    )
    SWAY_REACH = dict(
        pos=V(0.232, 1.224, 0.336),
        fin=unit(V(0.22, 0.20, 0.95)),
        palm=unit(V(-0.72, 0.54, -0.43)),
        pole=unit(V(0.56, -0.78, -0.26)),
        curl=GENTLE_OPEN, spread=0.06, chest=1,
    )
    GESTURE_TENDER = dict(
        pos=V(0.200, 1.254, 0.256),
        fin=unit(V(-0.48, 0.36, 0.80)),
        palm=unit(V(-0.78, 0.08, -0.62)),
        pole=unit(V(0.46, -0.84, -0.28)),
        curl=HEART_CURL, spread=0.03, chest=1,
    )

    OPENHAND = V(-0.13, 0.10, 0.10, 0.10, 0.10)
    MIC = dict(pos=GW, fin=GF, palm=GP, pole=unit(V(0.84, -0.90, 0.0)), curl=OPENHAND, spread=0.08, chest=0)
    MICVIA = dict(MIC, pos=GW + unit(V(0.92, -0.08, 0.38)) * 0.115)
    POLE = dict(
        pos=PW * V(-1, 1, 1) + V(0.005, 0.0, 0.002),
        fin=PF * V(-1, 1, 1),
        palm=PP * V(-1, 1, 1),
        pole=unit(V(0.42, -0.88, -0.22)),   # natural dropped elbow aligns forearm cleanly into wrist -> ZERO lace-cuff dark cavity!
        curl=V(0.32, 0.62, 0.68, 0.70, 0.68), spread=0.03, chest=0,
    )
    POLE_HIGH = dict(POLE, pos=POLE["pos"] + V(0.0, 0.085, 0.010))
    POLEVIA = dict(POLE, pos=POLE["pos"] + V(0.115, -0.01, 0.04))

    M = mirror

    def shifted(pose, d, **over):
        q = dict(pose)
        q["pos"] = np.array(pose["pos"]) + V(*d)
        q.update(over)
        return q

    def E(t, pose, name="", **opt):
        return dict(t=t, pose=pose, name=name, **opt)

    R_events = [E(T0, IDLE, "init_R")]
    L_events = [E(T0, M(IDLE), "init_L")]
    r_on_mic = False
    l_on_pole = False
    r_grip_spans = []
    l_grip_spans = []
    last_t_R = T0
    last_t_L = T0

    def push_R(t, pose, name, dur=1.05, to_mic=False, from_mic=False):
        nonlocal last_t_R, r_on_mic
        t = max(t, last_t_R + 0.62)
        dur = min(max(0.88, dur), max(0.58, t - last_t_R - 0.05))
        opt = dict(dur=dur)
        if to_mic:
            opt.update(via=MICVIA["pos"], over=0.0, antic=0.012, turn_in=0.72, fingers=-0.08)
            r_grip_spans.append([t, None])
            r_on_mic = True
        elif from_mic:
            t_hold = max(last_t_R + 0.08, t - dur - 0.06)
            if t_hold > last_t_R + 0.14:
                R_events.append(E(t_hold, MIC, f"{name}_hold", dur=0.26, over=0.0, antic=0.0))
            if r_grip_spans and r_grip_spans[-1][1] is None:
                r_grip_spans[-1][1] = t_hold
            opt.update(via=MICVIA["pos"], over=0.022, antic=0.0, turn_lag=0.18, fingers=-0.14)
            r_on_mic = False
        R_events.append(E(t, pose, name, **opt))
        last_t_R = t

    def push_L(t, pose, name, dur=1.08, to_pole=False, from_pole=False):
        nonlocal last_t_L, l_on_pole
        t = max(t, last_t_L + 0.62)
        dur = min(max(0.88, dur), max(0.58, t - last_t_L - 0.05))
        opt = dict(dur=dur)
        if to_pole:
            opt.update(via=M(POLEVIA)["pos"], over=0.0, antic=0.012, turn_in=0.72, fingers=-0.08)
            l_grip_spans.append([t, None])
            l_on_pole = True
        elif from_pole:
            t_hold = max(last_t_L + 0.08, t - dur - 0.06)
            if t_hold > last_t_L + 0.14:
                L_events.append(E(t_hold, M(POLE), f"{name}_hold", dur=0.26, over=0.0, antic=0.0))
            if l_grip_spans and l_grip_spans[-1][1] is None:
                l_grip_spans[-1][1] = t_hold
            opt.update(via=M(POLEVIA)["pos"], over=0.022, antic=0.0, turn_lag=0.18, fingers=-0.14)
            l_on_pole = False
        L_events.append(E(t, pose, name, **opt))
        last_t_L = t

    torso_keys = [(0.0, V(2.0, 0.0, 0.0))]
    head_keys = [(0.0, V(13.0, 0.0, 0.0))]
    shrugR_keys = [(0.0, 0.0)]
    shrugL_keys = [(0.0, 0.0)]

    # =========================================================================
    # ACT 1 (0.00 - 46.40 s): Fluid Continuous Phrase-Linked Chanson Acting
    # =========================================================================
    # S02 (2.32-5.48s): Gentle shy opening -> soft hands rise onto stand & mic
    push_L(4.25, M(POLE), "S02_pole", dur=1.18, to_pole=True)
    push_R(4.95, MIC, "S02_mic", dur=1.12, to_mic=True)
    torso_keys += [(3.20, V(2.2, 0.0, 0.5)), (4.80, V(0.5, 2.0, -0.7))]
    head_keys += [(3.70, V(12.5, -1.0, 1.0)), (4.75, V(4.2, 2.2, -1.5)), (5.45, V(5.0, 1.8, 1.2))]

    # S03 (5.48-8.20s, wide interior bg): Graceful welcoming sweep
    push_R(6.30, GESTURE_OPEN, "S03_bg_open", dur=1.00, from_mic=True)
    push_L(6.40, M(OFFER_LOW), "S03_bg_offer_L", dur=1.05, from_pole=True)
    push_R(7.35, HEART_GENTLE, "S03_bg_heart", dur=0.98)
    push_L(7.65, M(POLE), "S03_bg_back_pole", dur=1.05, to_pole=True)
    push_R(8.35, MIC, "S03_back_mic", dur=0.98, to_mic=True)
    torso_keys += [(6.20, V(-1.8, -6.5, 3.0)), (7.35, V(2.0, 5.8, -2.5))]
    head_keys += [(6.20, V(2.8, -8.0, 3.5)), (7.35, V(7.0, 6.8, -2.8))]

    # S04 (8.20-13.10s, ST1, L01): Conversational GESTURE_STORY -> smooth flowing WEIGH_HIGH -> MIC
    push_R(9.55, GESTURE_STORY, "S04_story", dur=1.08, from_mic=True)
    push_R(10.55, shifted(GESTURE_STORY, (0.014, 0.018, 0.012)), "S04_story_flow", dur=0.95)
    push_R(11.45, WEIGH_HIGH, "S04_weigh_delight", dur=0.95)
    push_R(12.50, MIC, "S04_back_mic", dur=1.05, to_mic=True)
    torso_keys += [(9.50, V(0.6, 1.8, 1.2)), (11.35, V(-1.2, -2.4, -1.4)), (12.55, V(1.4, 1.0, 0.5))]
    head_keys += [(9.50, V(3.8, 4.5, 3.2)), (11.35, V(2.5, -4.2, -2.8)), (12.55, V(6.8, 1.4, 0.8))]
    shrugR_keys += [(9.55, 1.2), (11.40, 1.8), (12.50, 0.6)]

    # S05-S08 (13.10-26.46s, Boy table interior bg): Smooth singing continuity
    push_R(15.60, OFFER_LOW, "S06_bg_offer", dur=1.08, from_mic=True)
    push_R(18.60, MIC, "S07_bg_mic", dur=1.10, to_mic=True)
    push_R(22.60, HEART_GENTLE, "S08_bg_heart", dur=1.08, from_mic=True)
    push_R(25.25, MIC, "S08_end_mic", dur=1.10, to_mic=True)

    # S09 (26.46-30.56s, ST2, L05): Graceful fluid both-hand GESTURE_OPEN -> gentle musical float -> MIC + POLE (ZERO stiff shrug!)
    push_R(27.55, GESTURE_OPEN, "S09_open_R", dur=1.05, from_mic=True)
    push_L(27.68, M(OFFER_LOW), "S09_open_L", dur=1.08, from_pole=True)
    push_R(28.55, shifted(GESTURE_STORY, (0.016, 0.012, 0.010)), "S09_story_R", dur=0.98)
    push_L(28.65, M(shifted(OFFER_LOW, (0.015, 0.018, 0.010))), "S09_flow_L", dur=0.98)
    push_R(29.65, MIC, "S09_back_mic", dur=1.08, to_mic=True)
    push_L(29.78, M(POLE), "S09_back_pole", dur=1.10, to_pole=True)
    torso_keys += [(27.60, V(-1.4, 3.2, 1.8)), (28.60, V(-0.5, -2.4, -1.4)), (29.70, V(1.6, 1.0, 0.6))]
    head_keys += [(27.60, V(3.0, 4.2, 3.6)), (28.65, V(4.4, -3.2, -2.6)), (29.70, V(6.8, 1.8, 1.4))]
    shrugR_keys += [(27.60, 2.2), (28.60, 1.8), (29.70, 0.8)]
    shrugL_keys += [(27.68, 2.0), (28.65, 1.6), (29.78, 0.8)]

    # S10 (30.56-35.08s, ST3, L06-L07): Smooth musical WEIGH_HIGH -> WEIGH_LOW -> CHEST match-dissolve into S11!
    push_R(31.85, WEIGH_HIGH, "S10_weigh_R", dur=1.02, from_mic=True)
    push_R(32.90, WEIGH_LOW, "S10_weigh_down", dur=1.00)
    push_R(34.55, CHEST, "S10_chest_match", dur=1.08)
    push_R(35.45, shifted(CHEST, (0.004, -0.006, 0.004)), "S10_chest_hold", dur=0.90)
    torso_keys += [(31.85, V(-0.6, 3.6, -1.5)), (32.90, V(1.4, -2.8, 1.2)), (34.60, V(1.6, 0.8, 0.6))]
    head_keys += [(31.85, V(4.2, 4.8, -2.8)), (32.90, V(6.8, -3.6, 2.2)), (34.60, V(9.5, 1.0, 1.2))]

    # S11-S12 -> return smoothly to MIC before S13!
    push_R(39.90, MIC, "S12_back_mic", dur=1.12, to_mic=True)

    # S13 (41.80-46.40s, ST4 candlelit, L11-L12): Soft GESTURE_TENDER -> HEART_GENTLE + 0.55s peaceful eye close!
    push_R(42.90, GESTURE_TENDER, "S13_tender", dur=1.08, from_mic=True)
    push_R(43.88, shifted(GESTURE_TENDER, (0.008, -0.014, 0.008)), "S13_tender_flow", dur=0.95)
    push_R(44.85, HEART_GENTLE, "S13_heart_sleep", dur=1.00)
    push_R(45.95, MIC, "S13_back_mic", dur=1.08, to_mic=True)
    torso_keys += [(42.85, V(1.5, -2.0, 1.0)), (43.85, V(1.8, 1.8, -1.0)), (44.95, V(-1.2, 0.0, -0.5)), (46.10, V(1.2, 0.6, 0.4))]
    head_keys += [
        (42.10, V(6.8, 0.0, 0.6)),
        (42.85, V(6.8, -5.8, 1.8)),
        (43.65, V(6.8, +5.6, -1.6)),
        (44.25, V(5.8, 0.0, 0.6)),
        (45.02, V(-3.0, 0.0, 1.8)),
        (46.00, V(5.5, 1.0, -0.6)),
    ]

    # =========================================================================
    # ACT 2 (46.40 - 81.62 s): S14-S19(bg), S20(ST9 peak), S22(bg), S24(ST6)
    # =========================================================================
    push_R(50.30, OFFER_LOW, "S15_bg_offer", dur=1.08, from_mic=True)
    push_R(53.60, MIC, "S16_bg_mic", dur=1.10, to_mic=True)
    push_R(58.55, WEIGH_HIGH, "S18_bg_weigh", dur=1.05, from_mic=True)
    push_R(60.55, HEART_GENTLE, "S19_bg_heart", dur=1.05)
    push_R(62.00, GESTURE_OPEN, "S19_bg_open_end", dur=1.05)
    torso_keys += [(59.50, V(0.4, 3.2, 1.4)), (61.20, V(-0.8, -3.0, -1.4)), (62.30, V(1.0, 2.5, 1.2))]
    head_keys += [(59.50, V(5.0, 4.0, 2.0)), (61.20, V(3.6, -4.4, -2.2)), (62.30, V(5.8, 3.2, 1.8))]

    # S20 (62.57-66.97s, ST9 Chorus 2 Peak): Graceful sweeping BOTH-ARM SWAY_REACH -> flowing drift -> MIC + POLE
    push_R(63.70, SWAY_REACH, "S20_peak_reach_R", dur=1.05)
    push_L(63.82, M(SWAY_REACH), "S20_peak_reach_L", dur=1.08, from_pole=True)
    push_R(64.78, shifted(SWAY_REACH, (0.016, 0.014, 0.010)), "S20_peak_flow_R", dur=0.98)
    push_L(64.88, M(shifted(SWAY_REACH, (0.016, 0.014, 0.010))), "S20_peak_flow_L", dur=0.98)
    push_R(65.90, MIC, "S20_peak_mic", dur=1.08, to_mic=True)
    push_L(66.05, M(POLE), "S20_peak_pole", dur=1.10, to_pole=True)
    torso_keys += [(63.75, V(-2.0, 3.2, 1.8)), (64.80, V(-1.4, -2.8, -1.6)), (65.95, V(1.4, -1.2, -0.6))]
    head_keys += [(63.75, V(2.0, 3.6, 2.8)), (64.80, V(2.6, -3.2, -2.4)), (65.95, V(6.8, -1.5, -1.2))]
    shrugR_keys += [(63.80, 2.2), (65.90, 0.8)]
    shrugL_keys += [(63.88, 2.0), (66.00, 0.8)]

    # S21-S23 (S22 wide ensemble bg)
    push_R(71.85, SWAY_REACH, "S22_bg_reach_R", dur=1.08, from_mic=True)
    push_L(72.15, M(WEIGH_LOW), "S22_bg_weigh_L", dur=1.08, from_pole=True)
    push_R(73.65, HEART_GENTLE, "S22_bg_heart_R", dur=1.05)
    push_R(75.05, GESTURE_OPEN, "S22_bg_open2_R", dur=1.05)
    push_L(75.55, M(POLE), "S22_bg_back_pole", dur=1.10, to_pole=True)
    push_R(77.25, MIC, "S23_bg_mic", dur=1.10, to_mic=True)
    torso_keys += [(72.40, V(-1.0, 4.2, 1.8)), (74.20, V(1.2, -3.8, -1.6))]
    head_keys += [(72.40, V(3.6, 4.8, 2.4)), (74.20, V(6.5, -4.4, -2.2))]

    # S24 (78.10-81.62s, ST6): Tender dreamy settle
    push_R(79.15, GESTURE_TENDER, "S24_tender", dur=1.08, from_mic=True)
    push_R(80.25, HEART_GENTLE, "S24_heart_soft", dur=1.05)
    push_R(81.30, shifted(HEART_GENTLE, (0.008, -0.016, 0.006)), "S24_heart_settle", dur=0.98)
    torso_keys += [(78.40, V(1.4, 9.5, 1.0)), (79.60, V(2.0, 13.0, 1.4)), (81.25, V(2.2, 11.0, -0.8))]
    head_keys += [(78.40, V(6.4, 14.5, 1.8)), (79.85, V(8.6, 16.0, 2.5)), (81.25, V(10.0, 14.0, -1.2))]

    # =========================================================================
    # ACT 3 (81.62 - 131.10 s): S31(ST1), S32(ST7), S33(ST5 low angle)
    # =========================================================================
    push_R(95.00, MIC, "S30_prep_mic", dur=1.15, to_mic=True)

    # S31 (99.00-102.95s, ST1): Smooth rhythmic alternating WEIGH_HIGH / WEIGH_LOW scale gesture -> MIC + POLE
    push_R(100.00, WEIGH_HIGH, "S31_weigh_R_hi", dur=1.02, from_mic=True)
    push_L(100.12, M(WEIGH_LOW), "S31_weigh_L_lo", dur=1.05, from_pole=True)
    push_R(101.05, WEIGH_LOW, "S31_weigh_R_lo", dur=0.98)
    push_L(101.15, M(WEIGH_HIGH), "S31_weigh_L_hi", dur=0.98)
    push_R(102.15, MIC, "S31_back_mic", dur=1.05, to_mic=True)
    push_L(102.28, M(POLE), "S31_back_pole", dur=1.08, to_pole=True)
    torso_keys += [(100.00, V(-0.5, 3.4, 2.0)), (101.08, V(0.7, -3.6, -2.0)), (102.20, V(1.4, 1.0, 0.5))]
    head_keys += [(100.00, V(4.0, 4.4, 3.0)), (101.08, V(5.0, -4.2, -2.8)), (102.20, V(6.8, 1.2, 1.0))]

    # S32 (102.95-105.16s, ST7 arch bulbs): Fluid conversational GESTURE_STORY -> warm HEART_GENTLE (ZERO floating claw hand!)
    push_R(103.88, GESTURE_STORY, "S32_story_flow", dur=1.05, from_mic=True)
    push_R(104.88, HEART_GENTLE, "S32_heart_warm", dur=0.98)
    torso_keys += [(103.85, V(1.0, -2.2, 1.4)), (104.85, V(1.2, 2.0, -1.0))]
    head_keys += [(103.30, V(6.4, 0.0, 0.8)), (104.08, V(5.2, -5.6, 2.6)), (104.90, V(5.6, +5.2, -2.2))]

    # S33 (105.16-109.30s, ST5 low angle): Flowing GESTURE_OPEN -> candid HEART_GENTLE (no stiff shrug!)
    push_R(106.20, GESTURE_OPEN, "S33_open_R", dur=1.05)
    push_L(106.32, M(WEIGH_LOW), "S33_weigh_L", dur=1.08, from_pole=True)
    push_R(107.75, HEART_GENTLE, "S33_heart_R", dur=1.05)
    push_L(108.00, M(POLE), "S33_back_pole", dur=1.08, to_pole=True)
    push_R(108.95, shifted(HEART_GENTLE, (0.008, -0.012, 0.008)), "S33_heart_flow", dur=0.98)
    torso_keys += [(106.25, V(-1.4, -3.0, -1.6)), (107.90, V(0.7, 2.8, 1.4)), (109.00, V(1.0, 1.0, 0.6))]
    head_keys += [(106.25, V(3.6, -3.8, -2.6)), (107.90, V(4.2, 3.4, 2.2)), (109.00, V(5.5, 1.2, 1.0))]
    shrugR_keys += [(106.20, 2.0), (107.80, 0.8)]
    shrugL_keys += [(106.32, 1.8), (108.00, 0.8)]

    # S34-S45 -> release smoothly into IDLE before quiet S46!
    push_R(113.00, MIC, "S35_bg_mic", dur=1.15, to_mic=True)
    push_R(147.60, IDLE, "S45_prep_idle_R", dur=1.20, from_mic=True)
    push_L(147.85, M(IDLE), "S45_prep_idle_L", dur=1.20, from_pole=True)

    # =========================================================================
    # ACT 4 (149.95 - 200.95 s): Intimate, Silky, Emotional Finale
    # =========================================================================
    # S46 (149.95-154.60s, ST4 candlelit): Intimate bowed quiet start -> rises tenderly onto POLE_HIGH & MIC
    push_L(152.35, M(POLE_HIGH), "S46_pole_high", dur=1.22, to_pole=True)
    push_R(152.80, MIC, "S46_mic", dur=1.22, to_mic=True)
    torso_keys += [(150.55, V(2.8, 0.0, 0.5)), (152.10, V(1.5, -1.8, -0.7)), (153.85, V(0.7, 1.6, 0.7))]
    head_keys += [(150.55, V(13.5, 0.0, 1.0)), (151.35, V(12.0, 0.0, 0.8)), (152.85, V(5.0, -2.2, -1.6)), (154.10, V(5.6, 1.8, 1.4))]

    # S48 (157.10-161.90s, ST2): Smooth conversational GESTURE_STORY -> warm HEART_GENTLE smile!
    push_R(158.20, GESTURE_STORY, "S48_story", dur=1.08, from_mic=True)
    push_R(159.25, shifted(GESTURE_STORY, (0.012, -0.012, 0.010)), "S48_story_flow", dur=0.98)
    push_R(160.45, HEART_GENTLE, "S48_heart_smile", dur=1.05)
    push_R(161.50, shifted(HEART_GENTLE, (0.010, -0.008, 0.010)), "S48_heart_warm", dur=0.98)
    torso_keys += [(158.20, V(0.5, 2.8, 1.4)), (160.50, V(0.7, -2.4, -1.4)), (161.60, V(0.8, 1.5, 1.0))]
    head_keys += [(158.20, V(4.4, 3.6, 2.6)), (160.50, V(4.8, -2.8, 2.8)), (161.60, V(4.4, 1.6, -1.4))]

    # S49 (OTS bg)
    push_R(162.85, GESTURE_OPEN, "S49_bg_open", dur=1.05)
    push_R(164.35, MIC, "S49_to_mic", dur=1.08, to_mic=True)
    torso_keys += [(163.00, V(-0.5, -3.8, 1.5))]
    head_keys += [(163.00, V(4.2, -5.5, 1.8))]

    # S50 (164.60-168.70s, ST7 arch bulbs): Soft intimate HEART_GENTLE -> gentle OFFER_LOW
    push_R(166.60, HEART_GENTLE, "S50_heart", dur=1.08, from_mic=True)
    push_R(167.90, OFFER_LOW, "S50_offer_soft", dur=1.05)
    torso_keys += [(165.40, V(1.4, 1.6, -0.7)), (166.90, V(0.7, -2.0, 1.2)), (168.20, V(-0.3, 1.8, -0.8))]
    head_keys += [(165.40, V(6.4, 1.8, -1.4)), (166.90, V(4.6, -2.5, 2.0)), (168.20, V(4.4, 2.2, -1.4))]

    # S52 (170.90-174.30s, ST3 warm finale): Radiant BOTH-ARM SWAY_REACH -> smooth return MIC + POLE
    push_R(171.65, SWAY_REACH, "S52_reach_R", dur=1.05)
    push_L(171.78, M(SWAY_REACH), "S52_reach_L", dur=1.08, from_pole=True)
    push_R(172.60, shifted(SWAY_REACH, (0.014, 0.012, 0.010)), "S52_reach_flow_R", dur=0.95)
    push_L(172.70, M(shifted(SWAY_REACH, (0.014, 0.012, 0.010))), "S52_reach_flow_L", dur=0.95)
    push_R(173.60, MIC, "S52_mic", dur=1.05, to_mic=True)
    push_L(173.72, M(POLE), "S52_pole", dur=1.08, to_pole=True)
    torso_keys += [(171.75, V(-1.6, 3.0, 1.6)), (172.65, V(-1.0, -2.4, -1.4)), (173.65, V(1.4, -1.2, -0.6))]
    head_keys += [(171.75, V(2.2, 3.4, 2.4)), (172.65, V(3.0, -2.8, -2.0)), (173.65, V(6.2, -1.5, -1.2))]
    shrugR_keys += [(171.75, 1.8), (173.60, 0.8)]
    shrugL_keys += [(171.85, 1.6), (173.70, 0.8)]

    # S53 (Chorus 5 wide ensemble bg)
    push_R(175.45, SWAY_REACH, "S53_bg_reach", dur=1.08, from_mic=True)
    push_R(177.25, HEART_GENTLE, "S53_bg_heart", dur=1.08)
    push_R(179.45, IDLE, "S54_bg_idle", dur=1.12)
    torso_keys += [(175.80, V(-0.6, -3.2, 1.4)), (177.60, V(1.0, 2.8, -1.4))]
    head_keys += [(175.80, V(3.6, -4.0, 2.0)), (177.60, V(6.0, 3.6, -1.8))]

    # S55 (181.10-185.30s, ST6): Warm HEART_GENTLE -> fond gaze turn toward SE Booth (release L smoothly!)
    push_R(181.70, HEART_GENTLE, "S55_heart_open", dur=1.05)
    push_R(183.05, OFFER_LOW, "S55_fond_reach", dur=1.10)
    push_L(183.40, M(REST_WAIST), "S55_release_pole_L", dur=1.12, from_pole=True)
    push_R(184.45, shifted(OFFER_LOW, (0.020, 0.016, 0.012)), "S55_fond_hold", dur=1.05)
    torso_keys += [(181.20, V(0.7, 8.0, 1.2)), (182.30, V(0.4, 6.0, 0.7)), (183.50, V(-0.3, -4.5, -1.0)), (184.85, V(0.7, -5.5, -0.8))]
    head_keys += [(181.20, V(4.4, 12.0, 1.6)), (182.30, V(4.4, 10.0, 1.2)), (183.50, V(3.6, -12.0, 2.0)), (184.85, V(4.6, -14.0, 1.6))]

    # S59 (196.40-198.60s, ST8 CU Outro Smile!) & S60 (198.60-200.95s, Wide Finale):
    # KEEP LEFT HAND RELAXED AT REST_WAIST (NEVER grabbed awkwardly onto pole -> ZERO chicken-wing elbow!)
    # Right hand glides softly from tender HEART_GENTLE -> graceful OFFER_LOW with natural curved fingers!
    push_R(194.80, OFFER_LOW, "S58_prep_offer_R", dur=1.20)
    push_L(194.90, M(REST_WAIST), "S58_rest_L", dur=1.20)
    push_R(196.85, HEART_GENTLE, "S59_warm_heart", dur=1.25)
    push_R(198.15, shifted(GESTURE_STORY, (-0.012, 0.010, -0.018)), "S59_warm_release", dur=1.15)
    push_L(198.25, M(shifted(REST_WAIST, (0.012, 0.022, 0.018))), "S59_soft_breath_L", dur=1.15)
    push_R(199.45, GESTURE_OPEN, "S60_warm_open_R", dur=1.15)
    push_L(199.55, M(OFFER_LOW), "S60_warm_open_L", dur=1.15)
    push_R(200.75, OFFER_LOW, "S60_warm_close", dur=1.10)
    torso_keys += [(196.45, V(0.4, -4.5, 0.8)), (197.60, V(0.2, -5.8, -0.6)), (198.55, V(0.6, -4.0, 0.5)), (199.50, V(-1.4, 2.2, 2.4)), (200.40, V(1.4, -8.0, -2.0))]
    head_keys += [(196.45, V(3.2, -8.5, 2.2)), (197.60, V(2.4, -10.5, 3.0)), (198.55, V(3.0, -9.0, 1.8)), (199.50, V(2.0, -3.0, 3.0)), (200.40, V(5.5, -14.0, -2.2))]

    # Close spans cleanly at T1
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
        push_L(T1 - 0.2, M(REST_WAIST), "end_L", dur=1.2)

    A.seq("R", R_events)
    A.seq("L", L_events)

    # Grip & finger close channels
    A.key("R.grip", T0, 0); A.key("R.close", T0, 0)
    for a, b in r_grip_spans:
        A.key("R.grip", max(T0 + 0.02, a - 0.42), 0)
        A.key("R.grip", a + 0.03, 1)
        A.key("R.close", max(T0 + 0.02, a - 0.05), 0)
        A.key("R.close", a + 0.24, 1)
        if b is not None and b < T1 - 0.1:
            A.key("R.close", max(a + 0.30, b - 0.24), 1)
            A.key("R.close", b + 0.08, 0)
            A.key("R.grip", b + 0.02, 1)
            A.key("R.grip", b + 0.44, 0)
    A.key("R.grip", T1, 1 if r_on_mic else 0); A.key("R.close", T1, 1 if r_on_mic else 0)

    A.key("L.grip", T0, 0); A.key("L.close", T0, 0)
    for a, b in l_grip_spans:
        A.key("L.grip", max(T0 + 0.02, a - 0.42), 0)
        A.key("L.grip", a + 0.03, 1)
        A.key("L.close", max(T0 + 0.02, a - 0.05), 0)
        A.key("L.close", a + 0.24, 1)
        if b is not None and b < T1 - 0.1:
            A.key("L.close", max(a + 0.30, b - 0.24), 1)
            A.key("L.close", b + 0.08, 0)
            A.key("L.grip", b + 0.02, 1)
            A.key("L.grip", b + 0.44, 0)
    A.key("L.grip", T1, 1 if l_on_pole else 0); A.key("L.close", T1, 1 if l_on_pole else 0)

    # Musical 3/4 waltz sway across ALL 119 bars (smooth, organic, never robotic!)
    for b in bars:
        t_bar = float(b["t"])
        bdur = float(b["dur"])
        sec = b.get("section", "")
        bi = int(b["bar"])
        if "Outro" in sec or t_bar > 193.5:
            amp_x, dip_y = 0.010, 0.004
        elif "Verse 4" in sec or "Chorus 4" in sec:
            amp_x, dip_y = 0.015, 0.007
        elif "Chorus 2" in sec or "Chorus 5" in sec:
            amp_x, dip_y = 0.024, 0.012
        else:
            amp_x, dip_y = 0.020, 0.009
        accent = 1.0 + 0.14 * math.sin(bi * 1.15)
        sx = (amp_x * accent) if (bi % 2 == 0) else -(amp_x * accent)
        A.key("hips", t_bar + 0.14, V(sx, 0, 0.003 * math.cos(bi * 0.8)))
        A.key("hipsrot", t_bar + 0.14, V(0, 24 * sx, 60 * sx))
        A.key("torso+weight", t_bar + 0.14, V(0, -32 * sx, -48 * sx))
        A.key("hips+pulse", t_bar, V(0, -dip_y, 0))
        A.key("hips+pulse", t_bar + bdur * 0.42, V(0, dip_y * 0.16, 0))
        A.key("hips+pulse", t_bar + bdur * 0.85, V(0, -dip_y * 0.22, 0))

    # Mouth-to-mic weight from actual sung blocks
    sing_spans = [(float(ln["t_start"]), float(ln["t_end"])) for ln in lyrics]
    mouth_keys = [(T0, 0.25)]
    blocks = []
    for a, b in sing_spans:
        if blocks and a - blocks[-1][1] < 2.2:
            blocks[-1][1] = max(blocks[-1][1], b)
        else:
            blocks.append([a, b])
    for a, b in blocks:
        mouth_keys.append((max(0.1, a - 0.75), 0.30))
        mouth_keys.append((max(0.2, a - 0.15), 0.74))
        mouth_keys.append((b + 0.15, 0.74))
        mouth_keys.append((b + 0.95, 0.28))
    mouth_keys.append((T1, 0.18))

    # Pre-phrase breaths
    last_br = -10.0
    for ln in lyrics:
        t_ln = float(ln["t_start"])
        if t_ln - last_br < 1.80:
            continue
        last_br = t_ln
        A.key("torso+breath", max(0.05, t_ln - 0.46), V(0, 0, 0))
        A.key("torso+breath", max(0.10, t_ln - 0.08), V(-1.4, 0, 0))
        A.key("torso+breath", t_ln + 0.48, V(0.30, 0, 0))
        for sh_ch in ("shrugR+breath", "shrugL+breath"):
            A.key(sh_ch, max(0.05, t_ln - 0.46), 0.0)
            A.key(sh_ch, max(0.10, t_ln - 0.08), 1.3)
            A.key(sh_ch, t_ln + 0.48, 0.0)

    for t, v in torso_keys:
        A.key("torso", t, v)
    for t, v in head_keys:
        A.key("head", t, v)
    for t, v in shrugR_keys:
        A.key("shrugR", t, v)
    for t, v in shrugL_keys:
        A.key("shrugL", t, v)
    for t, v in mouth_keys:
        A.key("mouth", t, v)

    tt, out = A.write(OUT_BIN)
    print(f"KEY_V5_REV3_OK: {OUT_BIN} | frames={len(tt)} (0-{T1:.1f}s @ 60fps) | R_ev={len(R_events)} L_ev={len(L_events)}")
    for ln in A.log:
        if "SQUEEZED" in ln:
            print("WARN:", ln)


if __name__ == "__main__":
    main()
