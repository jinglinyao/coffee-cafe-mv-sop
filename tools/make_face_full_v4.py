"""Build full-song French singing face track (work/full_v4/face_v4.json) for SingDriver.
Uses vocals.wav + calibrated lyrics_aligned_v2.json (all 56 lines, 0.00 - 200.95 s @ 60 fps):
- Stock VRoid blendshapes calibrated to lin.vrm (no tooth-grimace 'i', clear 'e'/'o'/'u', strict lip closure during rests)
- Natural expressive blinks across all 201s + gentle dreamy half-closed eyelids on all 5 'Laissez-moi dormir' lines (L12, L24, L36, L48, L56)
- Soft chanson brow/eye warmth modulated by real vocal phrase envelope & song structure.
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, os, re
import numpy as np
import soundfile as sf

VOCALS_WAV = str(PROJECT_ROOT / os.path.join('audio', 'sep', 'htdemucs', 'song', 'vocals.wav'))
LYRICS_JSON = next((str(PROJECT_ROOT / 'work' / 'audio' / fn) for fn in ('lyrics_aligned_v3_mms.json', 'lyrics_aligned_v2.json', 'lyrics_input.json') if (PROJECT_ROOT / 'work' / 'audio' / fn).exists()), str(PROJECT_ROOT / 'docs' / 'data' / 'lyrics_input.example.json'))
OUT_JSON = str(PROJECT_ROOT / os.path.join('work', 'full_v4', 'face_v4.json'))

FPS = 60

VOWEL = {
    "a": {"Fcl_MTH_A": 0.92},
    "i": {"Fcl_MTH_I": 0.46, "Fcl_MTH_A": 0.14},
    "u": {"Fcl_MTH_U": 0.88},
    "e": {"Fcl_MTH_E": 0.44, "Fcl_MTH_A": 0.42},
    "o": {"Fcl_MTH_O": 0.88},
}
CONS = {
    "PP": {},
    "FF": {"Fcl_MTH_U": 0.22, "Fcl_MTH_Close": 0.14},
    "WW": {"Fcl_MTH_U": 0.78},
    "SH": {"Fcl_MTH_U": 0.30, "Fcl_MTH_I": 0.28},
    "SS": {"Fcl_MTH_I": 0.42},
    "TT": {"Fcl_MTH_I": 0.22},
}
CGAIN = {"PP": 1.0, "FF": 0.85, "WW": 0.9, "SH": 0.85, "SS": 0.75, "TT": 0.35}
MOUTH = sorted({n for d in list(VOWEL.values()) + list(CONS.values()) for n in d})


def french_word_to_syllables(word: str):
    w = re.sub(r"[^a-zàâäéèêëîïôöùûüçœæ]", "", word.lower())
    if not w:
        return [(None, "a")]
    if len(w) > 2 and w.endswith(("es", "ent")):
        w = w[:-2] if w.endswith("es") else w[:-3]
    elif len(w) > 2 and w.endswith(("e", "s", "t", "d", "x", "z")) and not w.endswith(("é", "è", "ê")):
        w = w[:-1]

    i = 0
    out = []
    VSET = set("aàâäeéèêëiîïoôöuùûüyœæ")
    while i < len(w):
        c_start = i
        while i < len(w) and w[i] not in VSET:
            i += 1
        c_str = w[c_start:i]
        v_start = i
        while i < len(w) and w[i] in VSET:
            i += 1
        v_str = w[v_start:i]
        if not v_str:
            continue

        cls = None
        if any(ch in c_str for ch in "mbp"):
            cls = "PP"
        elif "ch" in c_str or "j" in c_str:
            cls = "SH"
        elif any(ch in c_str for ch in "fv"):
            cls = "FF"
        elif any(ch in c_str for ch in "szç"):
            cls = "SS"
        elif c_str:
            cls = "TT"

        if "oi" in v_str:
            out.append(("WW" if cls is None else cls, "a"))
            continue
        elif "ou" in v_str:
            v = "u"
        elif "eau" in v_str or "au" in v_str or any(ch in v_str for ch in "oôö"):
            v = "o"
        elif "eu" in v_str or "œ" in v_str:
            v = "o"
        elif "ai" in v_str or "ei" in v_str or any(ch in v_str for ch in "eéèêë"):
            v = "e"
        elif any(ch in v_str for ch in "uùûü"):
            v = "u"
        elif any(ch in v_str for ch in "iîïy"):
            v = "i"
        else:
            v = "a"
        out.append((cls, v))

    return out if out else [(None, "a")]


def gauss(a, sigma):
    r = int(3 * sigma * FPS) + 1
    k = np.arange(-r, r + 1)
    w = np.exp(-0.5 * (k / (sigma * FPS)) ** 2)
    w /= w.sum()
    return np.convolve(np.pad(a, r, mode="edge"), w, "valid")


def main():
    os.makedirs(os.path.dirname(OUT_JSON), exist_ok=True)
    x, sr = sf.read(VOCALS_WAV)
    if x.ndim > 1:
        x = x.mean(1)
    n = int(np.ceil(len(x) / sr * FPS)) + 60
    T = np.arange(n) / FPS
    hop = sr / FPS
    win = int(sr * 0.035)
    env = np.array([
        np.sqrt(np.mean(x[max(0, int(i * hop) - win // 2): min(len(x), int(i * hop) + win // 2 + 1)] ** 2))
        if int(i * hop) < len(x) else 0.0
        for i in range(n)
    ])
    db = 20 * np.log10(env + 1e-7)
    top = np.percentile(db[:int(len(x) / sr * FPS)], 97)
    level = np.clip((db - (top - 26)) / 22, 0, 1)
    presence = gauss(np.clip((db - (top - 40)) / 8, 0, 1), 0.03)
    level_s = gauss(level, 0.05)

    lyrics = json.load(open(LYRICS_JSON, encoding="utf-8"))["lines"]
    morae = []
    dormir_windows = []
    for ln in lyrics:
        fr_lo = ln.get("fr", "").lower()
        if "dormir" in fr_lo and ln["id"] in (12, 24, 36, 48, 56):
            # Soft dreamy eyelid dip over the word "dormir" at the tail of each chorus
            dormir_windows.append((max(0.0, float(ln["t_end"]) - 1.05), float(ln["t_end"]) + 0.15))
        for wd in ln.get("words", []):
            t0 = max(0.0, float(wd["t0"]) - 0.04)
            t1 = max(t0 + 0.04, float(wd["t1"]) - 0.02)
            syls = french_word_to_syllables(wd["w"])
            dur = (t1 - t0) / len(syls)
            for idx, (cls, v) in enumerate(syls):
                s0 = t0 + idx * dur
                s1 = t0 + (idx + 1) * dur
                sv = s0 + min(0.045, dur * 0.25) if cls else s0
                morae.append((cls, v, s0, sv, s1))

    V = np.zeros((n, 5))
    C = {k: np.zeros(n) for k in CONS}
    sounding = np.zeros(n)
    for i, (cls, v, t_on, t_v, t_end) in enumerate(morae):
        nxt = morae[i + 1][2] if i + 1 < len(morae) else 1e9
        hold_to = nxt if nxt - t_end < 0.14 else t_end
        i_on, i_v, i_e = int(round(t_on * FPS)), int(round(t_v * FPS)), int(round(hold_to * FPS))
        i_v = max(i_v, i_on)
        i_e = min(n, max(i_e, i_v + 2))
        if v:
            V[i_v:i_e, "aiueo".index(v)] = 1.0
        sounding[max(0, i_on):min(n, int(round(t_end * FPS)) + 1)] = 1.0
        if cls:
            a = max(0, min(i_on, i_v - 2) - (2 if cls == "PP" else 0))
            C[cls][a:max(i_v, a + 3)] = 1.0
            if v:
                V[a:i_v, "aiueo".index(v)] = np.maximum(V[a:i_v, "aiueo".index(v)], 0.55)

    Vs = np.stack([gauss(V[:, k], 0.032) for k in range(5)], 1)
    tot = Vs.sum(1, keepdims=True)
    Vn = Vs / np.maximum(tot, 1e-6)
    Cs = {k: gauss(C[k], 0.018) for k in C}
    gate = np.clip(gauss(sounding, 0.042) * 1.25, 0, 1) * np.clip(presence * 1.6, 0, 1)
    mid = gauss(np.clip((db - (top - 34)) / 12, 0, 1), 0.05)
    amp = gate * (0.28 + 0.26 * mid + 0.46 * level_s)
    squeeze = np.clip(sum(CGAIN[k] * Cs[k] for k in Cs), 0, 1)

    W = np.zeros((n, len(MOUTH)))
    for vi, v in enumerate("aiueo"):
        for name, g in VOWEL[v].items():
            W[:, MOUTH.index(name)] += Vn[:, vi] * np.minimum(tot[:, 0], 1) * amp * g * (1 - 0.92 * squeeze)
    for k, d in CONS.items():
        for name, g in d.items():
            W[:, MOUTH.index(name)] += Cs[k] * g * np.clip(gate * 2, 0, 1)
    W = np.clip(W, 0, 1)

    # Organic French chanson expression across full 201s
    rng = np.random.default_rng(42)
    phrase = gauss(level, 0.85)
    phrase = phrase / max(phrase.max(), 1e-6)
    open_slow = gauss(level, 0.45)
    drift = gauss(rng.standard_normal(n), 1.4)
    drift = drift / (np.abs(drift).max() + 1e-9)

    brw_sorrow = np.clip(0.14 + 0.20 * phrase + 0.04 * drift, 0, 1)
    eye_joy = np.clip(0.07 + 0.12 * (1.0 - phrase) + 0.03 * np.sin(T * 0.65), 0, 1)
    # Extra warm smile in Chorus 2 (62.5..81.6s) and Chorus 5 reunion (170.8..190.0s)
    for w0, w1, bonus in [(62.5, 81.6, 0.09), (170.8, 190.0, 0.11)]:
        m = (T >= w0) & (T <= w1)
        u = np.clip((T[m] - w0) / 1.0, 0, 1) * np.clip((w1 - T[m]) / 1.0, 0, 1)
        eye_joy[m] = np.clip(eye_joy[m] + bonus * u, 0, 1)

    gy = gauss(rng.standard_normal(n), 1.1) * 0.8
    gp = 0.6 + gauss(rng.standard_normal(n), 1.2) * 0.6

    # Well-spaced organic blinks (2.8..3.7s jitter, avoiding mid-dormir closure; preserves Pilot v4.3 calibrated beats)
    blinks = []
    tb = 1.65
    while tb < 200.2:
        if not (109.0 <= tb <= 125.0):
            blinks.append(round(float(tb), 2))
        tb += float(rng.uniform(2.75, 3.65))
    blinks = sorted(set(blinks + [111.35, 113.62, 115.88, 118.42, 121.45, 124.10, 151.45, 193.20, 197.40]))

    lid = np.full(n, 0.06)
    # Soft dreamy eyelid closure on all 5 "Laissez-moi dormir" lines + peaceful closing blink in Outro (195..201s)
    for d0, d1 in dormir_windows:
        m = (T >= d0) & (T <= d1)
        u_d = np.clip((T[m] - d0) / 0.25, 0, 1) * np.clip((d1 - T[m]) / 0.25, 0, 1)
        lid[m] = np.maximum(lid[m], 0.52 * (u_d * u_d * (3 - 2 * u_d)))
    # Gentle restful half-close during Outro fade (196.8..200.95s)
    m_out = T >= 196.8
    u_out = np.clip((T[m_out] - 196.8) / 2.2, 0, 1)
    lid[m_out] = np.maximum(lid[m_out], 0.34 * (u_out * u_out * (3 - 2 * u_out)))

    for bt in blinks:
        d = T - bt
        m = (d >= 0) & (d <= 0.23)
        v = np.where(d < 0.065, d / 0.065, np.where(d < 0.095, 1.0, 1.0 - (np.clip(d - 0.095, 0, None) / 0.135) ** 0.8))
        lid[m] = np.maximum(lid[m], np.clip(v[m], 0, 1))

    names = MOUTH + ["Fcl_BRW_Sorrow", "Fcl_EYE_Joy", "Fcl_EYE_Close"]
    all_w = np.concatenate([W, brw_sorrow[:, None], eye_joy[:, None], lid[:, None]], axis=1)
    gaze = np.stack([gy, gp], 1)
    gaze_slow = np.stack([gauss(gy, 0.6), gauss(gp, 0.6)], 1)
    open_ch = W.sum(1)

    out = {
        "fps": FPS,
        "count": n,
        "t0": 0.0,
        "names": names,
        "w": np.round(all_w.reshape(-1), 4).tolist(),
        "open": np.round(open_ch, 4).tolist(),
        "openSlow": np.round(open_slow, 4).tolist(),
        "breath": np.zeros(n).tolist(),
        "gaze": np.round(gaze.reshape(-1), 3).tolist(),
        "gazeSlow": np.round(gaze_slow.reshape(-1), 3).tolist(),
        "blinks": blinks,
    }
    with open(OUT_JSON, "w", encoding="utf-8") as f:
        json.dump(out, f)

    m_intro = (T >= 0.0) & (T <= 7.8)
    m_outro = (T >= 194.2) & (T <= 200.9)
    print(f"FACE_FULL_V4_OK: {OUT_JSON} | frames={n} ({n/FPS:.2f}s) | morae={len(morae)} | dormir_wins={len(dormir_windows)} | intro_open_max={open_ch[m_intro].max():.4f} | outro_open_max={open_ch[m_outro].max():.4f}")


if __name__ == "__main__":
    main()
