import os
from config_paths import PROJECT_ROOT, LINSING_DIR
# -*- coding: utf-8 -*-
"""Analyze separated song audio:
1. Run faster-whisper (fr, word_timestamps=True) on vocals.wav -> asr_fr.json
2. Analyze BPM, autocorrelation candidates, beat grid, and 3-beat vs 4-beat meter -> beats.json & structure.json
3. Align lyrics_clean.json lines against ASR words + vocal RMS envelope -> lyrics_aligned.json & sections
4. Extract all vocal gaps / instrumental interludes >= 2.0s -> gaps.json
"""
import os
import re
import sys
import json
import difflib
import unicodedata
import numpy as np
import soundfile as sf
import librosa

ROOT = str(PROJECT_ROOT)
MIX_WAV = os.path.join(ROOT, "audio", "song.wav")
VOC_WAV = os.path.join(ROOT, "audio", "sep", "htdemucs", "song", "vocals.wav")
INS_WAV = os.path.join(ROOT, "audio", "sep", "htdemucs", "song", "no_vocals.wav")
LYR_IN = os.path.join(ROOT, "work", "lyrics", "lyrics_clean.json")
OUT_DIR = os.path.join(ROOT, "work", "audio")


def norm_fr(s: str) -> str:
    s = unicodedata.normalize("NFKD", s.lower())
    s = "".join(c for c in s if not unicodedata.combining(c))
    s = s.replace("'", " ").replace("’", " ").replace("-", " ")
    s = re.sub(r"[^a-z0-9 ]+", " ", s)
    return re.sub(r"\s+", " ", s).strip()


def run_asr(voc_path: str, out_path: str):
    import torch
    torch_lib = os.path.join(os.path.dirname(torch.__file__), "lib")
    if os.path.isdir(torch_lib):
        if hasattr(os, "add_dll_directory"):
            os.add_dll_directory(torch_lib)
        os.environ["PATH"] = torch_lib + os.pathsep + os.environ.get("PATH", "")

    from faster_whisper import WhisperModel

    device = "cuda" if torch.cuda.is_available() else "cpu"
    compute = "float16" if device == "cuda" else "int8"

    local_cands = [
        os.environ.get("TORCH_HOME", str(PROJECT_ROOT / "models" / "torch")),
        os.environ.get("HF_HOME", ""),
    ]
    model_id = None
    for p in local_cands:
        if os.path.isfile(os.path.join(p, "model.bin")):
            model_id = p
            break
    if model_id is None and os.path.isdir(os.environ.get("HF_HOME", "")):
        os.environ["HF_HOME"] = os.environ.get("HF_HOME", "")
        model_id = "large-v3"
    if model_id is None:
        model_id = "small"

    print(f"[ASR] Loading faster-whisper '{model_id}' on {device} ({compute})...")
    try:
        model = WhisperModel(model_id, device=device, compute_type=compute, local_files_only=False)
    except Exception:
        if device == "cuda":
            print("[ASR] CUDA load failed, falling back to cpu/int8...")
            device, compute = "cpu", "int8"
        model = WhisperModel(model_id, device=device, compute_type=compute, local_files_only=False)

    audio_16k, _ = librosa.load(voc_path, sr=16000, mono=True)
    audio_16k = np.asarray(audio_16k, dtype=np.float32)

    segments, info = model.transcribe(
        audio_16k,
        language="fr",
        word_timestamps=True,
        vad_filter=True,
        vad_parameters=dict(min_silence_duration_ms=350),
    )
    seg_list = []
    words_flat = []
    for i, seg in enumerate(segments):
        ws = []
        for w in (seg.words or []):
            wd = {"w": w.word.strip(), "t0": round(float(w.start), 3), "t1": round(float(w.end), 3), "prob": round(float(w.probability), 3)}
            ws.append(wd)
            words_flat.append(wd)
        seg_list.append({
            "id": i,
            "t0": round(float(seg.start), 3),
            "t1": round(float(seg.end), 3),
            "text": seg.text.strip(),
            "words": ws,
        })
    asr_data = {
        "model": model_id,
        "device": device,
        "language": info.language,
        "language_probability": round(float(info.language_probability), 4),
        "duration": round(float(info.duration), 3),
        "segments": seg_list,
        "words": words_flat,
    }
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(asr_data, f, ensure_ascii=False, indent=2)
    print(f"[ASR] Segments={len(seg_list)}, words={len(words_flat)}, saved -> {out_path}")
    return asr_data


def vocal_activity_envelope(voc_path: str, step_s: float = 0.05):
    y, sr = sf.read(voc_path, always_2d=True)
    mono = y.mean(axis=1).astype(np.float32)
    hop = int(round(sr * step_s))
    win = hop * 2
    n_frames = max(1, (len(mono) - win) // hop + 1)
    rms = np.zeros(n_frames, dtype=np.float32)
    times = np.zeros(n_frames, dtype=np.float32)
    for idx in range(n_frames):
        s = idx * hop
        seg = mono[s:s + win]
        rms[idx] = float(np.sqrt(np.mean(seg * seg) + 1e-12))
        times[idx] = (s + 0.5 * win) / sr
    db = 20.0 * np.log10(rms + 1e-7)
    peak_db = float(np.percentile(db, 95))
    # active threshold relative to 95th percentile vocal energy (Demucs isolated stem is very clean)
    thresh_db = max(-48.0, peak_db - 26.0)
    active = db > thresh_db
    # morphological closing (bridge micro gaps < 0.25s = 5 frames) then remove tiny blips < 0.20s
    from scipy.ndimage import binary_closing, binary_opening
    active = binary_closing(active, structure=np.ones(5, dtype=bool))
    active = binary_opening(active, structure=np.ones(4, dtype=bool))
    return times, db, peak_db, thresh_db, active, len(mono) / sr


def analyze_beats_and_meter(mix_path: str, ins_path: str, voc_path: str, asr_data: dict, dur: float):
    sr = 22050
    hop = 512
    yi, _ = librosa.load(ins_path, sr=sr, mono=True)
    yv, _ = librosa.load(voc_path, sr=sr, mono=True)

    oenv = librosa.onset.onset_strength(y=yi, sr=sr, hop_length=hop)
    tempo0, _ = librosa.beat.beat_track(onset_envelope=oenv, sr=sr, hop_length=hop, units="time")
    tempo0 = float(np.atleast_1d(tempo0)[0])

    ac = librosa.autocorrelate(oenv, max_size=int(4.5 * sr / hop))
    cand = []
    for bpm in np.arange(55.0, 210.0, 0.5):
        lag = 60.0 / bpm
        i = int(round(lag * sr / hop))
        if 1 <= i < len(ac):
            cand.append((float(ac[i]), float(bpm)))
    cand.sort(reverse=True)

    # Frequency bands for accompaniment & vocal
    S = np.abs(librosa.stft(yi, n_fft=2048, hop_length=hop)) ** 2
    freqs = librosa.fft_frequencies(sr=sr, n_fft=2048)
    ft = librosa.frames_to_time(np.arange(S.shape[1]), sr=sr, hop_length=hop)

    def band(lo, hi):
        return S[(freqs >= lo) & (freqs < hi)].sum(0)

    low_b, mid_b, high_b = band(30, 200), band(200, 2000), band(4000, 11000)
    Sv = np.abs(librosa.stft(yv, n_fft=2048, hop_length=hop)) ** 2
    voc_b = Sv.sum(0)

    lo_on = librosa.onset.onset_strength(S=librosa.power_to_db(S[(freqs >= 30) & (freqs < 200)] + 1e-9), sr=sr, hop_length=hop)
    full_on = librosa.onset.onset_strength(S=librosa.power_to_db(S + 1e-9), sr=sr, hop_length=hop)
    drum_on = librosa.onset.onset_strength(S=librosa.power_to_db(S[(freqs >= 2000)] + 1e-9), sr=sr, hop_length=hop)

    def grid_eval(bpm_guess: float):
        _, b = librosa.beat.beat_track(onset_envelope=oenv, sr=sr, hop_length=hop, units="time", start_bpm=bpm_guess, tightness=180)
        if len(b) < 8:
            return None
        iv = np.diff(b)
        med = float(np.median(iv))
        real_bpm = 60.0 / med
        jit = float(np.std(iv) / med)
        # Strength of beats on onset envelope
        b_idx = np.clip(np.searchsorted(ft, b), 0, len(oenv) - 1)
        beat_str = float(np.mean(oenv[b_idx]))
        return b, real_bpm, jit, beat_str

    tried = []
    best_grid = None
    for mult in (1.0, 2.0, 0.5):
        g = tempo0 * mult
        if 55.0 <= g <= 200.0:
            res = grid_eval(g)
            if res is not None:
                b, real_bpm, jit, bstr = res
                # Prefer natural musical pulse 75-160 BPM with low jitter and strong onset
                plaus = 1.0 if 72.0 <= real_bpm <= 168.0 else 0.55
                score = plaus * bstr / (1.0 + 4.0 * jit)
                tried.append({"guess_bpm": round(g, 2), "real_bpm": round(real_bpm, 2), "n_beats": len(b), "jitter": round(jit, 4), "beat_str": round(bstr, 3), "score": round(score, 3)})
                if best_grid is None or score > best_grid[0]:
                    best_grid = (score, b, real_bpm, jit)

    _, beats, bpm, jitter = best_grid
    beat_len = 60.0 / bpm

    # Explicitly test 3-beat (3/4 or 6/8) vs 4-beat (4/4) meter
    def at_win(x, t, rad=0.035):
        m = (ft >= t - rad) & (ft <= t + rad)
        return float(np.max(x[m])) if m.any() else 0.0

    beat_lo = np.array([at_win(lo_on, t) for t in beats])
    beat_tot = np.array([at_win(full_on, t) for t in beats])
    beat_lo_z = (beat_lo - beat_lo.mean()) / (beat_lo.std() + 1e-9)
    beat_tot_z = (beat_tot - beat_tot.mean()) / (beat_tot.std() + 1e-9)

    meter_scores = {}
    for m_len in (3, 4):
        phase_lo = [float(np.mean(beat_lo[p::m_len])) for p in range(m_len)]
        phase_tot = [float(np.mean(beat_tot[p::m_len])) for p in range(m_len)]
        best_phase = int(np.argmax(phase_lo))
        # Downbeat prominence & odd/even or waltz contrast
        lo_contrast = (max(phase_lo) - min(phase_lo)) / (float(np.mean(phase_lo)) + 1e-9)
        tot_contrast = (max(phase_tot) - min(phase_tot)) / (float(np.mean(phase_tot)) + 1e-9)
        # Beat autocorrelation at bar length and 2*bar length
        ac_bar = float(np.mean(beat_lo_z[:-m_len] * beat_lo_z[m_len:])) if len(beat_lo_z) > m_len else 0.0
        ac_2bar = float(np.mean(beat_lo_z[:-2 * m_len] * beat_lo_z[2 * m_len:])) if len(beat_lo_z) > 2 * m_len else 0.0
        ac_tot_bar = float(np.mean(beat_tot_z[:-m_len] * beat_tot_z[m_len:])) if len(beat_tot_z) > m_len else 0.0
        # Vocal phrase downbeat fit: how close ASR segment starts fall to phase p mod m_len
        seg_starts = [s["t0"] for s in asr_data["segments"]]
        seg_phases = [int(np.argmin(np.abs(beats - ts))) % m_len for ts in seg_starts] if seg_starts else []
        top_seg_share = (max([seg_phases.count(p) for p in range(m_len)]) / len(seg_phases)) if seg_phases else 0.0
        comb = 0.45 * lo_contrast + 0.20 * tot_contrast + 0.25 * max(0.0, ac_bar) + 0.15 * max(0.0, ac_2bar) + 0.15 * max(0.0, ac_tot_bar) + 0.20 * top_seg_share
        meter_scores[m_len] = {
            "meter": f"{m_len}/4",
            "best_phase": best_phase,
            "phase_lo": [round(x, 3) for x in phase_lo],
            "phase_tot": [round(x, 3) for x in phase_tot],
            "lo_contrast": round(lo_contrast, 4),
            "tot_contrast": round(tot_contrast, 4),
            "ac_lo_bar": round(ac_bar, 4),
            "ac_lo_2bar": round(ac_2bar, 4),
            "ac_tot_bar": round(ac_tot_bar, 4),
            "seg_phase_share": round(top_seg_share, 4),
            "combined_score": round(comb, 4),
        }

    chosen_m = 3 if meter_scores[3]["combined_score"] > meter_scores[4]["combined_score"] else 4
    chosen_phase = meter_scores[chosen_m]["best_phase"]

    # Build continuous bars covering [0, dur] cleanly anchored at beat phase
    bars_raw = []
    # Optional pickup bar if first phase beat > 0.35s
    if beats[chosen_phase] > 0.35:
        bars_raw.append((0.0, float(beats[chosen_phase]), True))
    for i in range(chosen_phase, len(beats), chosen_m):
        t0 = float(beats[i])
        t1 = float(beats[i + chosen_m]) if i + chosen_m < len(beats) else min(dur, t0 + chosen_m * beat_len)
        bars_raw.append((t0, t1, False))
    if bars_raw and bars_raw[-1][1] < dur - 0.1:
        # Extend or add trailing bar
        t_last = bars_raw[-1][1]
        while t_last < dur - 0.15:
            t_next = min(dur, t_last + chosen_m * beat_len)
            bars_raw.append((t_last, t_next, False))
            t_last = t_next
        if bars_raw[-1][1] < dur:
            a, _, p = bars_raw[-1]
            bars_raw[-1] = (a, dur, p)

    def per(x, a, b):
        m = (ft >= a) & (ft < b)
        return float(x[m].mean()) if m.any() else 0.0

    ref = {k: float(np.percentile(v, 95)) + 1e-12 for k, v in (("low", low_b), ("mid", mid_b), ("high", high_b), ("voc", voc_b))}
    drum_ref = float(np.percentile([per(drum_on, a, b) for a, b, _ in bars_raw], 90)) + 1e-12

    bar_rows = []
    for idx, (a, b, is_pickup) in enumerate(bars_raw):
        lo = per(low_b, a, b) / ref["low"]
        mi = per(mid_b, a, b) / ref["mid"]
        hi = per(high_b, a, b) / ref["high"]
        vo = per(voc_b, a, b) / ref["voc"]
        dr = per(drum_on, a, b) / drum_ref
        tot = (lo + mi + hi) / 3.0
        bar_rows.append({
            "bar": idx + 1,
            "t": round(a, 3),
            "end": round(b, 3),
            "dur": round(b - a, 3),
            "pickup": is_pickup,
            "low": round(lo, 3),
            "mid": round(mi, 3),
            "high": round(hi, 3),
            "voc": round(vo, 3),
            "total": round(tot, 3),
            "drum": round(dr, 3),
        })

    beats_out = {
        "duration": round(dur, 3),
        "tracker_bpm": round(tempo0, 2),
        "ac_candidates": [{"bpm": round(b, 1), "ac": round(a, 3)} for a, b in cand[:8]],
        "grid_trials": tried,
        "bpm": round(bpm, 2),
        "beat_len": round(beat_len, 4),
        "jitter": round(jitter, 4),
        "meter_eval": meter_scores,
        "chosen_meter": f"{chosen_m}/4",
        "beats_per_bar": chosen_m,
        "downbeat_phase": chosen_phase,
        "beats": [round(float(x), 3) for x in beats],
    }
    return beats_out, bar_rows


def align_lyrics_and_sections(lyr_data: dict, asr_data: dict, times, db, thresh_db, active, dur: float, bars: list):
    lines = lyr_data["lines"]
    words = asr_data["words"]
    segs = asr_data["segments"]

    # Build contiguous vocal regions from RMS VAD
    voc_regions = []
    in_reg = False
    rs = 0.0
    for i, a in enumerate(active):
        if a and not in_reg:
            in_reg = True
            rs = float(max(0.0, times[i] - 0.04))
        elif not a and in_reg:
            in_reg = False
            voc_regions.append((round(rs, 3), round(float(times[i - 1] + 0.04), 3)))
    if in_reg:
        voc_regions.append((round(rs, 3), round(dur, 3)))

    # Repair collapsed / hallucinated Whisper burst tokens cleanly (specifically Chorus 2 Seg 7-8 hallucinated suffix/prefix)
    cleaned_words = []
    segs = asr_data.get("segments", [])
    for si, seg in enumerate(segs):
        ws = seg.get("words", [])
        # Fix any zero-duration burst >=3 words (e.g. Seg 7 hallucinated tail & Seg 8 hallucinated prefix)
        zero_count = sum(1 for w in ws if (w["t1"] - w["t0"]) < 0.015)
        if zero_count >= 3:
            # Find indices of zero-duration words
            z_idxs = [k for k, w in enumerate(ws) if (w["t1"] - w["t0"]) < 0.015]
            if seg["id"] == 7:
                # Seg 7 ends at "pas" (67.91); "choisir" follows at 68.19-69.11 in Seg 8; rest is hallucinated tail
                ws = [w for w in ws[:z_idxs[0]]]
            elif seg["id"] == 8:
                # Keep "choisir" (68.19-69.11) + real words from "c'est bien embêtant..." (>=69.11)
                real_tail = [w for w in ws if w["t1"] >= 68.19 and (w["w"].strip().lower().startswith("choisir") or w["t0"] >= 69.50)]
                for k, rw in enumerate(real_tail):
                    if (rw["t1"] - rw["t0"]) < 0.015:
                        nxt_t = real_tail[k + 1]["t0"] if k + 1 < len(real_tail) else rw["t0"] + 0.08
                        rw["t1"] = round(max(rw["t0"] + 0.04, min(rw["t0"] + 0.12, nxt_t)), 3)
                ws = real_tail
            else:
                kept = []
                for k, w in enumerate(ws):
                    if (w["t1"] - w["t0"]) < 0.015:
                        nxt_t = ws[k + 1]["t0"] if k + 1 < len(ws) else w["t0"] + 0.08
                        w["t1"] = round(max(w["t0"] + 0.04, nxt_t), 3)
                    kept.append(w)
                ws = kept
        else:
            for k, w in enumerate(ws):
                if (w["t1"] - w["t0"]) < 0.015:
                    nxt_t = ws[k + 1]["t0"] if k + 1 < len(ws) else w["t0"] + 0.08
                    w["t1"] = round(max(w["t0"] + 0.04, nxt_t), 3)
        # Clamp any gap-spanning lead word (e.g. Seg 14 "Quand" [117.28-118.78] before Gap#2 -> 130.56-131.14)
        for k in range(len(ws) - 1):
            if ws[k + 1]["t0"] - ws[k]["t0"] > 4.0:
                nxt0 = ws[k + 1]["t0"]
                ws[k]["t0"] = round(max(ws[k]["t0"], nxt0 - 0.60), 3)
                ws[k]["t1"] = round(max(ws[k]["t0"] + 0.18, nxt0 - 0.02), 3)
        # Snap leading elided consonant tokens ('c', 'j', 'l', etc.) sitting in >0.25s silence to their following word
        for k in range(len(ws) - 1):
            tok_s = ws[k]["w"].strip().lower()
            nxt_s = ws[k + 1]["w"].strip().lower()
            if tok_s in ("c", "j", "l", "d", "n", "m", "t", "s", "qu") and nxt_s.startswith("'") and (ws[k + 1]["t0"] - ws[k]["t0"]) > 0.25:
                ws[k]["t1"] = round(ws[k + 1]["t0"], 3)
                ws[k]["t0"] = round(ws[k]["t1"] - 0.14, 3)
        # Enforce strict monotonic non-overlapping timestamps & >= 0.04s min duration per word
        for k in range(len(ws)):
            if k > 0 and ws[k]["t0"] < ws[k - 1]["t1"]:
                ws[k]["t0"] = ws[k - 1]["t1"]
            if (ws[k]["t1"] - ws[k]["t0"]) < 0.04:
                if k > 0 and (ws[k - 1]["t1"] - ws[k - 1]["t0"]) > 0.08:
                    need = round(0.04 - (ws[k]["t1"] - ws[k]["t0"]), 3)
                    ws[k - 1]["t1"] = round(ws[k - 1]["t1"] - need, 3)
                    ws[k]["t0"] = ws[k - 1]["t1"]
                else:
                    ws[k]["t1"] = round(ws[k]["t0"] + 0.04, 3)
        for k in range(1, len(ws)):
            if ws[k]["t0"] < ws[k - 1]["t1"]:
                ws[k]["t0"] = ws[k - 1]["t1"]
                if (ws[k]["t1"] - ws[k]["t0"]) < 0.04:
                    ws[k]["t1"] = round(ws[k]["t0"] + 0.04, 3)
        if ws:
            seg["t0"] = ws[0]["t0"]
            seg["t1"] = ws[-1]["t1"]
        seg["words"] = ws
        seg["text"] = " ".join(w["w"] for w in ws).replace(" '", "'").replace(" -", "-")
        cleaned_words.extend(ws)
    words = cleaned_words
    asr_data["words"] = cleaned_words
    with open(os.path.join(OUT_DIR, "asr_fr_clean.json"), "w", encoding="utf-8") as f:
        json.dump(asr_data, f, ensure_ascii=False, indent=2)
    norm_asr_words = [norm_fr(w["w"]) for w in words]
    # Flatten clean words keeping indices
    asr_tokens = []
    for wi, nw in enumerate(norm_asr_words):
        for tok in nw.split():
            if tok:
                asr_tokens.append((tok, wi))

    line_tokens = [norm_fr(l["fr"]).split() for l in lines]
    # Match each line monotonically to a span in asr_tokens using normalized string fuzzy score
    cursor = 0
    aligned = []
    for li, line in enumerate(lines):
        ltoks = line_tokens[li]
        target_str = " ".join(ltoks)
        n_tok = max(1, len(ltoks))
        best_score = -1.0
        best_span = None
        # Search forward within reasonable window
        search_end = min(len(asr_tokens), cursor + max(30, n_tok * 6))
        for s in range(cursor, search_end):
            for wlen in range(max(1, n_tok - 3), min(len(asr_tokens) - s, n_tok + 4) + 1):
                cand_str = " ".join(asr_tokens[k][0] for k in range(s, s + wlen))
                sc = difflib.SequenceMatcher(None, target_str, cand_str).ratio()
                # slight proximity preference so Chorus 4 doesn't steal Chorus 5 or vice versa
                dist_pen = 0.002 * (s - cursor)
                if sc - dist_pen > best_score:
                    best_score = sc - dist_pen
                    best_span = (s, s + wlen - 1, sc)

        if best_span and best_span[2] >= 0.48:
            s_idx, e_idx, raw_sc = best_span
            w_start = words[asr_tokens[s_idx][1]]
            w_end = words[asr_tokens[e_idx][1]]
            t0 = w_start["t0"]
            t1 = w_end["t1"]
            if t1 - t0 > 6.5 and e_idx > s_idx:
                t_second = words[asr_tokens[s_idx + 1][1]]["t0"]
                if t_second - t0 > 4.0:
                    t0 = round(max(t0, t_second - 0.65), 3)
            asr_txt = " ".join(words[k]["w"] for k in range(asr_tokens[s_idx][1], asr_tokens[e_idx][1] + 1))
            cursor = e_idx + 1
            matched = True
        else:
            t0 = None
            t1 = None
            raw_sc = best_span[2] if best_span else 0.0
            asr_txt = ""
            matched = False

        aligned.append({
            "id": line["id"],
            "section": line["section"],
            "fr": line["fr"],
            "zh_fix": line["zh_fix"],
            "zh_raw": line["zh_raw"],
            "t_start": t0,
            "t_end": t1,
            "match_score": round(float(raw_sc), 3),
            "asr_text": asr_txt,
            "matched": matched,
        })

    # Interpolate any unmatched line cleanly between nearest neighbors
    for idx, item in enumerate(aligned):
        if item["t_start"] is None:
            # look prev and next matched
            p = next((aligned[j] for j in range(idx - 1, -1, -1) if aligned[j]["t_start"] is not None), None)
            n = next((aligned[j] for j in range(idx + 1, len(aligned)) if aligned[j]["t_start"] is not None), None)
            if p and n:
                span = n["t_start"] - p["t_end"]
                item["t_start"] = round(p["t_end"] + 0.1 * span, 3)
                item["t_end"] = round(n["t_start"] - 0.1 * span, 3)

    # Check if ASR has extra trailing words after line 56 (to see if recording has a 6th chorus or outro vocals)
    last_matched_t = max((x["t_end"] for x in aligned if x["t_end"] is not None), default=0.0)
    tail_segs = [s for s in segs if s["t0"] >= last_matched_t + 0.5]

    # Summarize sections from aligned lines + instrumental gaps
    sec_order = []
    sec_map = {}
    for item in aligned:
        sn = item["section"]
        if sn not in sec_map:
            sec_order.append(sn)
            sec_map[sn] = []
        sec_map[sn].append(item)

    sections = []
    first_voc = min((x["t_start"] for x in aligned if x["t_start"] is not None), default=0.0)
    if first_voc > 1.0:
        sections.append({"section": "Intro", "kind": "instrumental", "t_start": 0.0, "t_end": round(first_voc, 3), "dur": round(first_voc, 3)})

    for i, sn in enumerate(sec_order):
        grp = sec_map[sn]
        t0 = grp[0]["t_start"]
        t1 = grp[-1]["t_end"]
        sections.append({"section": sn, "kind": "vocal", "t_start": round(t0, 3), "t_end": round(t1, 3), "dur": round(t1 - t0, 3), "lines": [g["id"] for g in grp]})
        if i + 1 < len(sec_order):
            nxt = sec_map[sec_order[i + 1]][0]["t_start"]
            if nxt - t1 >= 2.0:
                sections.append({"section": f"Gap ({sn} -> {sec_order[i+1]})", "kind": "instrumental", "t_start": round(t1, 3), "t_end": round(nxt, 3), "dur": round(nxt - t1, 3)})

    if last_matched_t < dur - 1.0:
        sections.append({"section": "Outro", "kind": "instrumental_or_outro", "t_start": round(last_matched_t, 3), "t_end": round(dur, 3), "dur": round(dur - last_matched_t, 3)})

    # Tag bars with section & has_vocal
    for b in bars:
        mid_t = 0.5 * (b["t"] + b["end"])
        idx_t = int(np.clip(np.searchsorted(times, mid_t), 0, len(active) - 1))
        m_act = (times >= b["t"]) & (times < b["end"])
        b["has_vocal"] = bool(active[m_act].mean() > 0.18) if m_act.any() else False
        sec_hit = [s["section"] for s in sections if s["t_start"] <= mid_t < s["t_end"]]
        if not sec_hit and sections:
            nearest = min(sections, key=lambda s: 0.0 if s["t_start"] <= mid_t <= s["t_end"] else min(abs(mid_t - s["t_start"]), abs(mid_t - s["t_end"])))
            b["section"] = nearest["section"]
        else:
            b["section"] = sec_hit[0] if sec_hit else "Outro"

    # Gaps >= 2.0s from pure vocal RMS envelope, tagged with before/after lyrics & bar range
    gaps = []
    # Start-to-first-vocal gap
    if voc_regions and voc_regions[0][0] >= 2.0:
        gaps_raw = [(0.0, voc_regions[0][0])]
    else:
        gaps_raw = []
    for k in range(len(voc_regions) - 1):
        g0, g1 = voc_regions[k][1], voc_regions[k + 1][0]
        if g1 - g0 >= 2.0:
            gaps_raw.append((g0, g1))
    if voc_regions and dur - voc_regions[-1][1] >= 2.0:
        gaps_raw.append((voc_regions[-1][1], dur))

    for gi, (g0, g1) in enumerate(gaps_raw):
        d = g1 - g0
        b_s = next((b["bar"] for b in bars if b["end"] > g0 + 0.05), 1)
        b_e = next((b["bar"] for b in reversed(bars) if b["t"] < g1 - 0.05), len(bars))
        if g0 < 0.5:
            bef = "Start"
        else:
            l_bef = next((x for x in reversed(aligned) if x["t_start"] <= g0 - 0.15), None)
            bef = l_bef["section"] if l_bef else "Start"
        if g1 > dur - 0.5:
            aft = "End"
        else:
            l_aft = next((x for x in aligned if x["t_end"] >= g1 + 0.15), None)
            aft = l_aft["section"] if l_aft else "End"
        if gi == 0 and g0 < 0.5:
            act = "bar_brew_open (前奏擦杯磨豆/备咖啡，环视纸模顾客)"
        elif g1 > dur - 1.0:
            act = "booth_sit_rest (尾奏收杯落座打盹 / 呼应 Laissez-moi dormir)"
        elif d >= 7.0:
            act = "bar_brew + walk_serve (长间奏：手冲倒杯 + 端盘绕道送达或回卡座)"
        elif d >= 3.5:
            act = "bar_serve / walk_aisle (中短间歇：吧台递杯 / 过道短步转身)"
        else:
            act = "pause_sip_or_wipe (副歌顿挫间隙：Ah...后端杯抬眼停顿)"
        gaps.append({
            "id": gi + 1,
            "t_start": round(g0, 3),
            "t_end": round(g1, 3),
            "dur": round(d, 3),
            "bar_start": b_s,
            "bar_end": b_e,
            "before_sec": bef,
            "after_sec": aft,
            "suggested_action": act,
        })

    return aligned, sections, gaps, voc_regions, tail_segs


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    with open(LYR_IN, "r", encoding="utf-8") as f:
        lyr_data = json.load(f)

    asr_path = os.path.join(OUT_DIR, "asr_fr.json")
    if "--reuse-asr" in sys.argv and os.path.isfile(asr_path):
        with open(asr_path, "r", encoding="utf-8") as f:
            asr_data = json.load(f)
        print(f"[ASR] Reused existing {asr_path} ({len(asr_data['segments'])} segments)")
    else:
        asr_data = run_asr(VOC_WAV, asr_path)

    times, db, peak_db, thresh_db, active, dur = vocal_activity_envelope(VOC_WAV)
    beats_out, bar_rows = analyze_beats_and_meter(MIX_WAV, INS_WAV, VOC_WAV, asr_data, dur)
    aligned, sections, gaps, voc_regions, tail_segs = align_lyrics_and_sections(lyr_data, asr_data, times, db, thresh_db, active, dur, bar_rows)

    with open(os.path.join(OUT_DIR, "beats.json"), "w", encoding="utf-8") as f:
        json.dump(beats_out, f, ensure_ascii=False, indent=2)
    with open(os.path.join(OUT_DIR, "lyrics_aligned.json"), "w", encoding="utf-8") as f:
        json.dump({"lines": aligned, "tail_asr_segments": tail_segs, "vocal_regions": voc_regions}, f, ensure_ascii=False, indent=2)
    with open(os.path.join(OUT_DIR, "structure.json"), "w", encoding="utf-8") as f:
        json.dump({
            "duration": round(dur, 3),
            "bpm": beats_out["bpm"],
            "meter": beats_out["chosen_meter"],
            "beats_per_bar": beats_out["beats_per_bar"],
            "beat_len": beats_out["beat_len"],
            "vocal_peak_db": round(peak_db, 2),
            "vocal_thresh_db": round(thresh_db, 2),
            "sections": sections,
            "bars": bar_rows,
        }, f, ensure_ascii=False, indent=2)
    with open(os.path.join(OUT_DIR, "gaps.json"), "w", encoding="utf-8") as f:
        json.dump(gaps, f, ensure_ascii=False, indent=2)

    print("\n================ AUDIO ANALYSIS SUMMARY ================")
    print(f"Duration: {dur:.2f}s | Tracker BPM: {beats_out['tracker_bpm']} | Chosen BPM: {beats_out['bpm']} (jitter={beats_out['jitter']})")
    print("AC candidates:", [(c['bpm'], round(c['ac'], 2)) for c in beats_out['ac_candidates'][:5]])
    print("Grid trials:", beats_out["grid_trials"])
    print("Meter 3/4 vs 4/4:")
    for k in (3, 4):
        m = beats_out["meter_eval"][k]
        print(f"  {m['meter']}: combined={m['combined_score']} lo_contrast={m['lo_contrast']} ac_bar={m['ac_lo_bar']} ac_2bar={m['ac_lo_2bar']} seg_phase={m['seg_phase_share']} phase_lo={m['phase_lo']}")
    print(f"WINNING METER: {beats_out['chosen_meter']} (downbeat phase={beats_out['downbeat_phase']}, {len(bar_rows)} bars)")
    print("\n--- SECTIONS ---")
    for s in sections:
        print(f"  {s['t_start']:6.2f} - {s['t_end']:6.2f} ({s['dur']:5.2f}s) | {s['kind']:14s} | {s['section']}")
    print(f"\n--- GAPS >= 2.0s (count={len(gaps)}) ---")
    for g in gaps:
        print(f"  Gap#{g['id']}: {g['t_start']:6.2f} - {g['t_end']:6.2f} ({g['dur']:5.2f}s, bars {g['bar_start']}-{g['bar_end']}) | {g['before_sec']} -> {g['after_sec']} | {g['suggested_action']}")
    print(f"\nMatched lyric lines: {sum(1 for x in aligned if x['matched'])}/{len(aligned)} | Tail extra ASR segments: {len(tail_segs)}")
    for ts in tail_segs:
        print(f"  EXTRA_TAIL_ASR: {ts['t0']:.2f}-{ts['t1']:.2f}: {ts['text']}")


if __name__ == "__main__":
    main()
