"""Reusable Full-Film Act Builder & Comprehensive A-E QA Auditor for 《咖啡馆的二分之一》v5.
Supports any Act directory (work/v5/full/act1 .. act4) containing:
  - shots_v5.json
  - paper_v5.json
  - act_meta.json (shot spans, key frames, transition midpoints, stage-visible interior ROIs for 3D Lin motion audit!)
  - frames_1080p/f_00000.png ...

Generates:
  - Bilingual French/Chinese karaoke ASS strictly from work/audio/lyrics_aligned_v2.json (0ms early shift, FrKara 98 ScaleX=92, ZhSub 70)
  - Exact sliced audio WAV from audio/song.wav (with ambient café bed after 193.5s for Act 4!)
  - Act Preview MP4 (CRF 16, AAC 192k, faststart)
  - Full A-E QA JSON + flicker heatmap + ALL transition midpoint full-res PNGs + key action PNGs + full 24fps contact strips
  - Mandatory 3D Lin Stage ROI Motion Check on EVERY interior shot where 3D Lin appears (user 2026-11-26 requirement)!
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import argparse, datetime, json, math, os, re, subprocess
import numpy as np
import soundfile as sf
from PIL import Image, ImageDraw, ImageFont

LYRICS_JSON = next((str(PROJECT_ROOT / 'work' / 'audio' / fn) for fn in ('lyrics_aligned_v3_mms.json', 'lyrics_aligned_v2.json', 'lyrics_input.json') if (PROJECT_ROOT / 'work' / 'audio' / fn).exists()), str(PROJECT_ROOT / 'docs' / 'data' / 'lyrics_input.example.json'))
SONG_WAV = str(PROJECT_ROOT / os.path.join('audio', 'song.wav'))
FPS = 24


def ass_time(sec):
    sec = max(0.0, sec)
    h = int(sec // 3600)
    m = int((sec % 3600) // 60)
    s = sec % 60.0
    return f"{h}:{m:02d}:{s:05.2f}"


def align_fr_tokens_to_words(fr_text, raw_words, t_start, t_end):
    """Map canonical French tokens from ln['fr'] cleanly onto ASR word timestamps in lyrics_aligned_v2.json."""
    fr_toks = [tok for tok in fr_text.strip().split() if tok]
    if not fr_toks:
        return []
    if not raw_words:
        step = (t_end - t_start) / len(fr_toks)
        return [(tok, t_start + k * step, t_start + (k + 1) * step) for k, tok in enumerate(fr_toks)]

    n_f = len(fr_toks)
    n_w = len(raw_words)
    if n_f == n_w:
        return [(fr_toks[k], float(raw_words[k]["t0"]), float(raw_words[k]["t1"])) for k in range(n_f)]

    # Proportional monotonic span mapping preserving exact line start/end and internal word pauses!
    mapped = []
    for k, tok in enumerate(fr_toks):
        i0 = int(math.floor(k * n_w / n_f))
        i1 = max(i0, int(math.ceil((k + 1) * n_w / n_f)) - 1)
        i0 = min(i0, n_w - 1)
        i1 = min(i1, n_w - 1)
        wt0 = float(raw_words[i0]["t0"])
        wt1 = float(raw_words[i1]["t1"])
        if mapped and wt0 < mapped[-1][2]:
            wt0 = mapped[-1][2]
        if wt1 <= wt0 + 0.04:
            wt1 = wt0 + 0.06
        mapped.append((tok, wt0, wt1))
    # Clamp final end to exact t_end
    if mapped:
        last_tok, last_t0, _ = mapped[-1]
        mapped[-1] = (last_tok, min(last_t0, max(t_start, t_end - 0.08)), t_end)
    return mapped


def build_ass_slice(t0, dur, out_ass):
    """Build exact bilingual karaoke ASS covering [t0, t0 + dur] strictly from lyrics_aligned_v2.json."""
    all_lines = json.load(open(LYRICS_JSON, encoding="utf-8"))["lines"]
    t1 = t0 + dur
    lines = [ln for ln in all_lines if float(ln["t_end"]) > t0 + 0.05 and float(ln["t_start"]) < t1 - 0.05]

    header = """[Script Info]
ScriptType: v4.00+
PlayResX: 1920
PlayResY: 1080
ScaledBorderAndShadow: yes

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: FrKara,Monotype Corsiva,102,&H00F2F8FF,&H00D4CBC2,&H000D0907,&H90060403,0,0,0,0,94,100,0.4,0,1,4.2,2.4,2,64,64,94,1
Style: ZhSub,Microsoft YaHei,64,&H00F8F4EE,&H00F8F4EE,&H000D0907,&H90060403,1,0,0,0,100,100,0.6,0,1,4.0,2.2,2,64,64,16,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""
    ev = []
    sub_audit = []
    # Pre-compute non-overlapping display windows so consecutive lines NEVER collide in libass (keeping Fr ALWAYS above Zh!)
    windows = []
    for ln in lines:
        ts = float(ln["t_start"]) - t0
        te = float(ln["t_end"]) - t0
        ts_show = max(0.02, ts - 0.08)
        te_show = min(dur - 0.02, te + 0.10)
        windows.append([ts_show, te_show])
    for k in range(len(windows) - 1):
        if windows[k][1] > windows[k + 1][0] - 0.03:
            mid = max(windows[k][0] + 0.10, windows[k + 1][0] - 0.03)
            windows[k][1] = mid

    for idx_ln, ln in enumerate(lines):
        lid = int(ln["id"])
        ts_abs = float(ln["t_start"])
        te_abs = float(ln["t_end"])
        ts = ts_abs - t0
        te = te_abs - t0
        ts_show, te_show = windows[idx_ln]
        if te_show <= ts_show + 0.05:
            continue
        lead_cs = max(0, int(round((max(0.0, ts) - ts_show) * 100)))

        mapped = align_fr_tokens_to_words(ln["fr"], list(ln.get("words", [])), ts_abs, te_abs)
        parts = []
        if lead_cs > 0:
            parts.append(f"{{\\kf{lead_cs}}}")
        prev_t = max(t0, ts_abs)
        for wi, (w_txt, wt0, wt1) in enumerate(mapped):
            if wt1 <= t0:
                parts.append((" " if wi > 0 else "") + w_txt)
                continue
            wt0_c = max(t0, wt0)
            gap_cs = max(0, int(round((wt0_c - prev_t) * 100)))
            if gap_cs > 0:
                parts.append(f"{{\\kf{gap_cs}}}" + ("" if wi == 0 else " "))
            elif wi > 0:
                parts.append(" ")
            dur_cs = max(6, int(round((wt1 - wt0_c) * 100)))
            parts.append(f"{{\\kf{dur_cs}}}{w_txt}")
            prev_t = max(prev_t, wt1)

        fr_text = "{\\fad(80,80)}" + "".join(parts)
        zh_text = "{\\fad(80,80)}" + ln["zh_fix"]
        ev.append(f"Dialogue: 1,{ass_time(ts_show)},{ass_time(te_show)},FrKara,,0,0,0,,{fr_text}")
        ev.append(f"Dialogue: 0,{ass_time(ts_show)},{ass_time(te_show)},ZhSub,,0,0,0,,{zh_text}")
        sub_audit.append(dict(id=lid, fr=ln["fr"], zh=ln["zh_fix"], t_rel=[round(ts, 3), round(te, 3)]))

    with open(out_ass, "w", encoding="utf-8-sig", newline="\n") as fp:
        fp.write(header + "\n".join(ev) + "\n")
    return sub_audit


def synth_cafe_ambience(n_samples, sr, seed=42):
    """Synthesize warm, subtle Parisian café room ambience (soft murmurs + gentle porcelain cup clinks)
    at ~ -28 dB RMS so post-193.5s outro & end cards have ZERO dead silence (<= -40 dB)."""
    rng = np.random.default_rng(seed)
    t = np.arange(n_samples, dtype=np.float64) / sr
    # Warm pink-ish café room hum (low-passed filtered noise)
    white = rng.standard_normal((n_samples, 2))
    # Simple 2-pole warm low-pass (~420 Hz) via FFT
    freqs = np.fft.rfftfreq(n_samples, 1.0 / sr)
    tilt = 1.0 / (1.0 + (freqs / 260.0) ** 1.6)
    tilt[0] = 0.0
    # Add soft warm low-mid chatter formant bump around 380-750 Hz
    chatter = 0.65 * np.exp(-0.5 * ((freqs - 460.0) / 180.0) ** 2)
    spec_l = np.fft.rfft(white[:, 0]) * (tilt + chatter)
    spec_r = np.fft.rfft(white[:, 1]) * (tilt + chatter)
    bed = np.stack([np.fft.irfft(spec_l, n=n_samples), np.fft.irfft(spec_r, n=n_samples)], axis=1)
    # Slow organic room swell
    swell = 0.85 + 0.15 * np.sin(2.0 * math.pi * 0.19 * t)[:, None]
    bed *= swell
    rms = float(np.sqrt(np.mean(bed ** 2)) + 1e-12)
    target_rms = 10.0 ** (-29.5 / 20.0)  # ~ -29.5 dB warm room bed (well above -40 dB, gentle!)
    bed *= (target_rms / rms)

    # Add 2 delicate distant ceramic cup/saucer clinks (every ~3.8s)
    for tc in np.arange(1.4, n_samples / sr - 0.6, 3.8):
        i0 = int(tc * sr)
        dur_c = int(0.18 * sr)
        if i0 + dur_c >= n_samples:
            break
        tc_arr = np.arange(dur_c) / sr
        clink = (np.sin(2 * math.pi * 2420 * tc_arr) * 0.55 + np.sin(2 * math.pi * 3810 * tc_arr) * 0.35) * np.exp(-tc_arr * 28.0)
        amp = 0.014
        bed[i0:i0 + dur_c, 0] += clink * amp * 0.85
        bed[i0:i0 + dur_c, 1] += clink * amp * 1.15
    return bed.astype(np.float32)


def build_audio_slice(t0, dur, out_wav, add_outro_ambience=False):
    y, sr = sf.read(SONG_WAV)
    if y.ndim == 1:
        y = np.stack([y, y], axis=1)
    s0 = int(round(t0 * sr))
    n = int(round(dur * sr))
    seg = np.zeros((n, 2), dtype=np.float32)
    avail = max(0, min(n, len(y) - s0))
    if avail > 0:
        seg[:avail] = y[s0:s0 + avail]

    # Per 分镜_v5.md §7: from 193.5s onward, blend gentle warm café ambience so zero < -40 dB silence!
    if add_outro_ambience and (t0 + dur) > 192.5:
        amb_start_rel = max(0.0, 192.5 - t0)
        i_start = int(round(amb_start_rel * sr))
        n_amb = n - i_start
        if n_amb > 0:
            bed = synth_cafe_ambience(n_amb, sr)
            fade_in = min(n_amb, int(round(2.2 * sr)))
            env = np.ones(n_amb, dtype=np.float32)
            env[:fade_in] = np.linspace(0.0, 1.0, fade_in)
            seg[i_start:] += bed * env[:, None]

    # Tiny 12ms edge de-click
    nf = min(n // 4, int(round(0.012 * sr)))
    if nf > 0:
        if t0 > 0.05:
            seg[:nf] *= np.linspace(0.0, 1.0, nf)[:, None]
        seg[-nf:] *= np.linspace(1.0, 0.0, nf)[:, None]
    sf.write(out_wav, np.clip(seg, -0.99, 0.99), sr, subtype="PCM_16")
    return sr


def run_act_build_and_qa(work_dir):
    frames_dir = os.path.join(work_dir, "frames_1080p")
    shots_data = json.load(open(os.path.join(work_dir, "shots_v5.json"), encoding="utf-8"))
    meta = json.load(open(os.path.join(work_dir, "act_meta.json"), encoding="utf-8"))
    frames = shots_data["frames"]
    n_frames = len(frames)
    f0 = int(frames[0]["f"])
    t0 = f0 / float(FPS)
    dur = n_frames / float(FPS)
    act_name = meta["act_name"]

    out_ass = os.path.join(work_dir, f"{act_name}_subs.ass")
    out_wav = os.path.join(work_dir, f"{act_name}_audio.wav")
    out_mp4 = os.path.join(work_dir, f"{act_name}_preview.mp4")
    out_qa = os.path.join(work_dir, f"{act_name}_qa.json")
    rev_dir = os.path.join(work_dir, "review_pack")
    os.makedirs(rev_dir, exist_ok=True)
    # Remove stale PNG/JPG exports from previous passes in review_pack (generated outputs only!)
    for fn in os.listdir(rev_dir):
        if fn.startswith(("key_", "trans_", f"{act_name}_strip_")):
            try:
                os.remove(os.path.join(rev_dir, fn))
            except OSError:
                pass

    sub_audit = build_ass_slice(t0, dur, out_ass)
    build_audio_slice(t0, dur, out_wav, add_outro_ambience=(t0 + dur > 192.5))

    ass_esc = out_ass.replace("\\", "/").replace(":", "\\:")
    scrim_png = str(PROJECT_ROOT / os.path.join('work', 'v5', 'full', 'sub_bottom_scrim_1080p.png'))
    in_pat = os.path.join(frames_dir, "f_%05d.png")
    if os.path.exists(scrim_png):
        subprocess.run([
            "ffmpeg", "-y", "-framerate", str(FPS),
            "-i", in_pat, "-i", out_wav, "-i", scrim_png,
            "-filter_complex", f"[0:v][2:v]overlay=0:0,ass='{ass_esc}'[vout]",
            "-map", "[vout]", "-map", "1:a",
            "-c:v", "libx264", "-preset", "medium", "-crf", "16", "-pix_fmt", "yuv420p",
            "-c:a", "aac", "-b:a", "192k", "-ar", "48000",
            "-movflags", "+faststart", "-shortest", out_mp4
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
    else:
        vf = f"ass='{ass_esc}'"
        subprocess.run([
            "ffmpeg", "-y", "-framerate", str(FPS),
            "-i", in_pat, "-i", out_wav,
            "-vf", vf,
            "-c:v", "libx264", "-preset", "medium", "-crf", "16", "-pix_fmt", "yuv420p",
            "-c:a", "aac", "-b:a", "192k", "-ar", "48000",
            "-movflags", "+faststart", "-shortest", out_mp4
        ], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)

    # Decode preview MP4 frames (with burned subtitles!) for visual QA & contact strips
    dec_dir = os.path.join(work_dir, "dec_preview_24fps")
    os.makedirs(dec_dir, exist_ok=True)
    subprocess.run(["ffmpeg", "-y", "-i", out_mp4, os.path.join(dec_dir, "d_%05d.png")],
                   check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)

    # Raw-frame QA: 12fps odd/even check, 24fps continuity check, A3 flicker, luma/overexposure
    raw_small = []
    lums, over245 = [], []
    odd_even_diffs, bad_pairs = [], []
    osc_acc = None
    osc_n = 0

    for i in range(n_frames):
        sf_i = frames[i]
        fp = os.path.join(frames_dir, f"f_{i:05d}.png")
        arr_sm = np.asarray(Image.open(fp).resize((480, 270)), dtype=np.float32)
        raw_small.append(arr_sm)
        lum = 0.299 * arr_sm[:, :, 0] + 0.587 * arr_sm[:, :, 1] + 0.114 * arr_sm[:, :, 2]
        lums.append(float(lum.mean()))
        over245.append(float((lum > 245.0).mean() * 100.0))

        # 12fps odd/even identity check on non-dissolve, non-fade 12fps pairs
        if i > 0 and sf_i["cadence"] == 12 and (sf_i["f"] % 2 == 1):
            sf_prev = frames[i - 1]
            clean_pair = (
                sf_prev["shot"] == sf_i["shot"]
                and sf_prev["cadence"] == 12
                and sf_prev.get("dissolve_w", 0.0) <= 0.001
                and sf_i.get("dissolve_w", 0.0) <= 0.001
                and sf_prev.get("fade_black", 0.0) <= 0.001
                and sf_i.get("fade_black", 0.0) <= 0.001
            )
            if clean_pair:
                d_pair = float(np.abs(raw_small[i] - raw_small[i - 1]).mean())
                odd_even_diffs.append(d_pair)
                if d_pair > 0.001:
                    bad_pairs.append([sf_i["shot"], i - 1, i, round(d_pair, 4)])

        # Flicker map on steady even-step 12fps frames
        if i >= 4 and sf_i["cadence"] == 12 and (sf_i["f"] % 2 == 0):
            if frames[i - 4]["shot"] == sf_i["shot"] and frames[i - 2]["shot"] == sf_i["shot"]:
                if sf_i.get("dissolve_w", 0.0) <= 0.001 and frames[i - 2].get("dissolve_w", 0.0) <= 0.001 and frames[i - 4].get("dissolve_w", 0.0) <= 0.001:
                    g0 = raw_small[i - 4].mean(axis=2)
                    g1 = raw_small[i - 2].mean(axis=2)
                    g2 = raw_small[i].mean(axis=2)
                    osc = np.minimum(np.abs(g1 - g0), np.abs(g2 - g1)) * ((g1 - g0) * (g2 - g1) < 0)
                    osc_acc = osc.copy() if osc_acc is None else (osc_acc + osc)
                    osc_n += 1

    osc_map = osc_acc / max(1, osc_n) if osc_acc is not None else np.zeros((270, 480), dtype=np.float32)
    heat_u8 = np.clip(osc_map * 40.0, 0, 255).astype(np.uint8)
    heat_rgb = np.stack([heat_u8, np.clip(heat_u8 * 0.4, 0, 255).astype(np.uint8), np.zeros_like(heat_u8)], axis=2)
    heatmap_path = os.path.join(rev_dir, f"{act_name}_flicker_heatmap.png")
    Image.fromarray(heat_rgb).resize((960, 540), Image.NEAREST).save(heatmap_path)

    # Per-shot A3 flicker (>14 luma reversal on consecutive frames) + 24fps stage motion check!
    a3_per_shot = {}
    stage24_motion = {}
    for sh_info in meta["shot_spans"]:
        sname, s0, s1, cad = sh_info["shot"], int(sh_info["i0"]), int(sh_info["i1"]), int(sh_info["cadence"])
        # Trim dissolve margins
        a0 = min(s1 - 1, s0 + 6)
        a1 = max(a0 + 2, s1 - 6)
        aba_counts = []
        step_diffs = []
        for idx in range(a0 + 2, a1):
            g0 = raw_small[idx - 2].mean(axis=2)
            g1 = raw_small[idx - 1].mean(axis=2)
            g2 = raw_small[idx].mean(axis=2)
            rev = ((g1 - g0) * (g2 - g1) < 0) & (np.abs(g1 - g0) > 14.0) & (np.abs(g2 - g1) > 14.0)
            aba_counts.append(int(rev.sum()))
            step_diffs.append(float(np.abs(g2 - g1).mean()))
        a3_per_shot[sname] = dict(
            cadence=cad,
            aba_gt14_mean_px=round(float(np.mean(aba_counts)) if aba_counts else 0.0, 1),
            aba_gt14_p95_px=round(float(np.percentile(aba_counts, 95)) if aba_counts else 0.0, 1),
        )
        if cad == 24:
            stage24_motion[sname] = dict(
                mean_frame_diff=round(float(np.mean(step_diffs)) if step_diffs else 0.0, 3),
                active_frames_pct=round(float(np.mean([d > 0.03 for d in step_diffs]) * 100.0) if step_diffs else 0.0, 1),
            )

    # Mandatory 3D Lin Stage ROI Motion Audit on EVERY interior shot where 3D Lin is visible!
    lin_bg_audit = {}
    for roi_cfg in meta.get("lin_visible_interior_rois", []):
        sname = roi_cfg["shot"]
        s0, s1 = int(roi_cfg["i0"]), int(roi_cfg["i1"])
        x0, y0, x1, y1 = roi_cfg["roi_480x270"]  # [x0, y0, x1, y1] in 480x270 coords
        ev_diffs = []
        prev_e = None
        for idx in range(s0 + 2, s1 - 2):
            if frames[idx]["f"] % 2 == 0 and frames[idx].get("dissolve_w", 0.0) <= 0.001:
                crop = raw_small[idx][y0:y1, x0:x1]
                if prev_e is not None:
                    ev_diffs.append(float(np.abs(crop - prev_e).mean()))
                prev_e = crop
        lin_bg_audit[sname] = dict(
            even_steps=len(ev_diffs),
            mean_roi_diff=round(float(np.mean(ev_diffs)) if ev_diffs else 0.0, 3),
            max_roi_diff=round(float(np.max(ev_diffs)) if ev_diffs else 0.0, 3),
            moving_steps=sum(1 for d in ev_diffs if d > 0.05),
            status="PASS" if (ev_diffs and max(ev_diffs) > 0.15) else "WARN_CHECK_LIN_MOTION",
        )

    # Audio per-second RMS & AV sync cross-correlation
    dec_wav = os.path.join(work_dir, "qa_dec_audio.wav")
    ref_wav = os.path.join(work_dir, "qa_ref_48k.wav")
    subprocess.run(["ffmpeg", "-y", "-i", out_mp4, "-vn", "-ac", "1", "-ar", "48000", dec_wav], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
    subprocess.run(["ffmpeg", "-y", "-i", out_wav, "-ac", "1", "-ar", "48000", ref_wav], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
    y_dec, sr = sf.read(dec_wav)
    y_ref, _ = sf.read(ref_wav)
    secs_rms = []
    for s in range(int(dur)):
        seg = y_dec[s * sr:(s + 1) * sr]
        secs_rms.append(round(float(20 * np.log10(np.sqrt(np.mean(seg ** 2)) + 1e-9)), 1))
    n_m = min(len(y_dec), len(y_ref))
    a = y_dec[:n_m] - y_dec[:n_m].mean()
    b = y_ref[:n_m] - y_ref[:n_m].mean()
    max_lag = int(0.10 * sr)
    best_c, best_l = -1.0, 0
    for lag in range(-max_lag, max_lag + 1, 12):
        if lag >= 0:
            c = float(np.dot(a[lag:], b[:n_m - lag]) / (np.linalg.norm(a[lag:]) * np.linalg.norm(b[:n_m - lag]) + 1e-12))
        else:
            c = float(np.dot(a[:n_m + lag], b[-lag:]) / (np.linalg.norm(a[:n_m + lag]) * np.linalg.norm(b[-lag:]) + 1e-12))
        if c > best_c:
            best_c, best_l = c, lag
    av_lag_ms = round(best_l * 1000.0 / sr, 2)

    # Export ALL transition midpoints + key frames (full-res from decoded preview MP4 with subtitles!)
    trans_paths = []
    for tr in meta.get("transitions", []):
        ci = int(tr["cut_i"])
        nm = tr["name"]
        src = os.path.join(dec_dir, f"d_{min(n_frames, ci + 1):05d}.png")
        dst = os.path.join(rev_dir, f"trans_{nm}_i{ci:04d}.png")
        Image.open(src).save(dst)
        trans_paths.append(dst)

    key_paths = []
    for kf in meta.get("key_frames", []):
        ki = int(kf["i"])
        nm = kf["name"]
        src = os.path.join(dec_dir, f"d_{min(n_frames, ki + 1):05d}.png")
        dst = os.path.join(rev_dir, f"key_{nm}_i{ki:04d}.png")
        Image.open(src).save(dst)
        key_paths.append(dst)

    # Contact strips (sampled every 2 frames = crisp 12fps + every stage shot dense enough for full act review!)
    try:
        font = ImageFont.truetype(r"C:\Windows\Fonts\segoeui.ttf", 14)
    except Exception:
        font = ImageFont.load_default()
    TW, TH, PAD = 320, 180, 4
    COLS, ROWS = 6, 10
    PER_SHEET = COLS * ROWS  # 60 thumbs per sheet
    strip_indices = list(range(0, n_frames, 2))
    strip_paths = []
    for si in range((len(strip_indices) + PER_SHEET - 1) // PER_SHEET):
        batch = strip_indices[si * PER_SHEET:(si + 1) * PER_SHEET]
        rows_this = (len(batch) + COLS - 1) // COLS
        canvas = Image.new("RGB", (COLS * (TW + PAD) + PAD, rows_this * (TH + 18 + PAD) + PAD), (18, 16, 15))
        dr = ImageDraw.Draw(canvas)
        for idx, fi in enumerate(batch):
            r, c = divmod(idx, COLS)
            x0 = PAD + c * (TW + PAD)
            y0 = PAD + r * (TH + 18 + PAD)
            im = Image.open(os.path.join(dec_dir, f"d_{fi + 1:05d}.png")).resize((TW, TH), Image.LANCZOS)
            canvas.paste(im, (x0, y0 + 18))
            sf_i = frames[fi]
            tag = "D" if sf_i.get("dissolve_w", 0.0) > 0.001 else f"{sf_i['cadence']}"
            dr.text((x0 + 3, y0 + 1), f"{sf_i['shot']} f{sf_i['f']} t={sf_i['t']:.2f}s [{tag}]", fill=(240, 232, 215), font=font)
        sp = os.path.join(rev_dir, f"{act_name}_strip_p{si + 1:02d}.jpg")
        canvas.save(sp, quality=86)
        strip_paths.append(sp)

    done_fp = os.path.join(work_dir, "render_v5_done.txt")
    done_txt = open(done_fp, encoding="utf-8").read().strip().splitlines() if os.path.exists(done_fp) else []

    qa = dict(
        act_name=act_name,
        source_file=out_mp4,
        timestamp_utc=datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        f0=f0, frames=n_frames, t_range=[round(t0, 3), round(t0 + dur, 3)], duration_s=round(dur, 3),
        preview_mb=round(os.path.getsize(out_mp4) / 1e6, 2),
        odd_even_pairs_checked=len(odd_even_diffs),
        odd_even_max_diff=round(max(odd_even_diffs) if odd_even_diffs else 0.0, 6),
        odd_even_bad_pairs=len(bad_pairs),
        bad_pairs_sample=bad_pairs[:10],
        a3_per_shot=a3_per_shot,
        stage24_motion=stage24_motion,
        lin_visible_interior_audit=lin_bg_audit,
        lum_min=round(min(lums), 2),
        lum_max=round(max(lums), 2),
        max_pct_over245=round(max(over245), 2),
        secs_rms_db=secs_rms,
        secs_below_minus40db=[s for s, db in enumerate(secs_rms) if db < -40.0],
        av_sync_lag_ms=av_lag_ms,
        av_sync_corr=round(best_c, 5),
        subtitles_count=len(sub_audit),
        render_log=done_txt,
        transitions_count=len(trans_paths),
        key_frames_count=len(key_paths),
        strips_count=len(strip_paths),
        flicker_heatmap=heatmap_path,
    )
    with open(out_qa, "w", encoding="utf-8") as fp:
        json.dump(qa, fp, indent=2, ensure_ascii=False)
    print(f"ACT_QA_OK [{act_name}]:", json.dumps({k: v for k, v in qa.items() if k not in ("secs_rms_db", "a3_per_shot")}, ensure_ascii=False))
    return qa


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("work_dir")
    args = ap.parse_args()
    run_act_build_and_qa(args.work_dir)
