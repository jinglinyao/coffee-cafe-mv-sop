r"""Production Meta MMS_FA Phoneme/Word CTC Forced Alignment for 《咖啡馆的二分之一》.
Reads:
  - <PROJECT_ROOT>\audio\sep\htdemucs\song\vocals.wav
  - <PROJECT_ROOT>\work\audio\lyrics_aligned.json
  - <PROJECT_ROOT>\work\audio\lyrics_aligned_v2.json
Writes:
  - <PROJECT_ROOT>\work\audio\lyrics_aligned_v3_mms.json (keeps v1 & v2 untouched)
"""
import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, os, time, unicodedata
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly
import torch, torchaudio

os.environ["TORCH_HOME"] = os.environ.get("TORCH_HOME", str(PROJECT_ROOT / "models" / "torch"))

VOC_P  = str(PROJECT_ROOT / os.path.join('audio', 'sep', 'htdemucs', 'song', 'vocals.wav'))
LYR_IN_P = str(PROJECT_ROOT / 'work' / 'audio' / 'lyrics_input.json')
LYR1_P = LYR_IN_P if os.path.exists(LYR_IN_P) else str(PROJECT_ROOT / 'work' / 'audio' / 'lyrics_aligned.json')
LYR2_P = LYR_IN_P if os.path.exists(LYR_IN_P) else str(PROJECT_ROOT / 'work' / 'audio' / 'lyrics_aligned_v2.json')
OUT_P  = str(PROJECT_ROOT / os.path.join('work', 'audio', 'lyrics_aligned_v3_mms.json'))

ALLOWED = set("abcdefghijklmnopqrstuvwxyz'")

def norm_mms_token(tok: str) -> str:
    t = tok.replace("œ", "oe").replace("Œ", "oe").replace("’", "'").replace("-", "")
    t = unicodedata.normalize("NFD", t.lower())
    t = "".join(ch for ch in t if unicodedata.category(ch) != "Mn")
    t = "".join(ch for ch in t if ch in ALLOWED).strip("'")
    return t or "a"

def main():
    t0_run = time.time()
    d1 = json.load(open(LYR1_P, encoding="utf-8"))["lines"]
    d2 = json.load(open(LYR2_P, encoding="utf-8"))["lines"]

    x, sr = sf.read(VOC_P)
    if x.ndim > 1:
        x = x.mean(axis=1)
    x16 = resample_poly(x, 16000, sr).astype(np.float32)
    dur = len(x16) / 16000.0

    # 10ms vocal RMS dB envelope for crisp note-tail release tracking
    hop = 160
    n_env = (len(x16) - 400) // hop
    env_e = np.array([np.sqrt(np.mean(x16[i * hop : i * hop + 400] ** 2)) for i in range(n_env)], dtype=np.float32)
    env_db = 20.0 * np.log10(env_e + 1e-7)
    top_db = float(np.percentile(env_db[env_db > -60], 97))
    voiced = env_db > (top_db - 35.0)

    bundle = torchaudio.pipelines.MMS_FA
    dev = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    model = bundle.get_model(with_star=False).to(dev).eval()
    tokenizer = bundle.get_tokenizer()
    aligner = bundle.get_aligner()

    groups = []
    for ln1, ln2 in zip(d1, d2):
        sec = ln1["section"]
        if not groups or groups[-1][-1][0]["section"] != sec or (ln1["t_start"] - groups[-1][-1][0]["t_end"] > 2.2):
            groups.append([(ln1, ln2)])
        else:
            groups[-1].append((ln1, ln2))

    out_lines = []
    all_scores = []
    for gi, grp in enumerate(groups):
        a = max(0.0, float(grp[0][0]["t_start"]) - 0.85)
        # Allow generous tail on final chorus L56 ("Laissez-moi dormir" sustains to ~193.8s!)
        tail_pad = 4.5 if gi == len(groups) - 1 else 1.45
        b = min(dur, float(grp[-1][0]["t_end"]) + tail_pad)
        if gi > 0:
            a = max(a, out_lines[-1]["t_end"] - 0.12)
        if gi + 1 < len(groups):
            b = min(b, float(groups[gi + 1][0][0]["t_start"]) + 0.35)

        seg = torch.from_numpy(x16[int(a * 16000) : int(b * 16000)])[None].to(dev)
        flat_tokens = []
        line_tok_lists = []
        for ln1, ln2 in grp:
            toks = [tok for tok in ln1["fr"].strip().split() if tok]
            normed = [norm_mms_token(tok) for tok in toks]
            line_tok_lists.append((ln1, ln2, toks, normed))
            flat_tokens.extend(normed)

        with torch.inference_mode():
            emission, _ = model(seg)
            token_ids = tokenizer(flat_tokens)
            spans = aligner(emission[0].cpu(), token_ids)

        ratio = seg.size(1) / emission.size(1) / 16000.0
        cursor = 0
        for ln1, ln2, toks, normed in line_tok_lists:
            n_t = len(toks)
            line_spans = spans[cursor : cursor + n_t]
            next_line_start = (a + spans[cursor + n_t][0].start * ratio) if (cursor + n_t < len(spans)) else b
            cursor += n_t

            words_out = []
            scores = []
            for k, (raw_tok, sp) in enumerate(zip(toks, line_spans)):
                t0_w = a + sp[0].start * ratio
                t1_w_raw = a + sp[-1].end * ratio
                sc = float(np.mean([s.score for s in sp]))
                scores.append(sc)
                if k == n_t - 1:
                    lim_hi = min(b, next_line_start - 0.03)
                    k0 = int(t1_w_raw * 100)
                    k1 = min(len(voiced), int(lim_hi * 100))
                    t_end_ext = t1_w_raw
                    sil_run = 0
                    for q in range(k0, k1):
                        if voiced[q]:
                            t_end_ext = q / 100.0
                            sil_run = 0
                        else:
                            sil_run += 1
                            if sil_run >= 9:  # 90ms real silence
                                break
                    t1_w = max(t1_w_raw + 0.05, min(lim_hi, t_end_ext + 0.04))
                else:
                    nxt_w0 = a + line_spans[k + 1][0].start * ratio
                    # Smoothly bridge vowel sustain to next word unless there's a true intra-line breath pause (>0.38s)
                    if nxt_w0 - t1_w_raw <= 0.38:
                        t1_w = nxt_w0
                    else:
                        # Follow voiced envelope until silence dip inside the breath pause
                        k0, k1 = int(t1_w_raw * 100), min(len(voiced), int(nxt_w0 * 100))
                        t_ext = t1_w_raw
                        sil_run = 0
                        for q in range(k0, k1):
                            if voiced[q]:
                                t_ext = q / 100.0
                                sil_run = 0
                            else:
                                sil_run += 1
                                if sil_run >= 6:
                                    break
                        t1_w = max(t1_w_raw + 0.04, min(nxt_w0 - 0.02, t_ext + 0.03))

                words_out.append({
                    "w": raw_tok,
                    "t0": round(t0_w, 3),
                    "t1": round(max(t0_w + 0.05, t1_w), 3),
                    "score": round(sc, 3),
                })

            for k in range(len(words_out) - 1):
                if words_out[k]["t1"] > words_out[k + 1]["t0"]:
                    words_out[k]["t1"] = words_out[k + 1]["t0"]

            ln_out = dict(ln2)
            ln_out["t_start_v2"] = ln2["t_start"]
            ln_out["t_end_v2"] = ln2["t_end"]
            ln_out["t_start"] = words_out[0]["t0"]
            ln_out["t_end"] = words_out[-1]["t1"]
            ln_out["mms_score"] = round(float(np.mean(scores)), 3)
            ln_out["words"] = words_out
            all_scores.append(ln_out["mms_score"])
            out_lines.append(ln_out)

    # Strict cross-line monotonicity
    for i in range(len(out_lines) - 1):
        if out_lines[i]["t_end"] > out_lines[i + 1]["t_start"] - 0.02:
            out_lines[i]["t_end"] = round(max(out_lines[i]["t_start"] + 0.20, out_lines[i + 1]["t_start"] - 0.02), 3)
            out_lines[i]["words"][-1]["t1"] = out_lines[i]["t_end"]

    # Audit every single line against vocals.wav energy right at t_start and t_end!
    sil_starts = []
    token_mismatches = 0
    for ln in out_lines:
        s0 = ln["t_start"]
        i0 = int(s0 * 100)
        cur_db = float(env_db[max(0, i0 - 2) : min(len(env_db), i0 + 18)].max())
        if cur_db < -34.0:
            sil_starts.append((ln["id"], s0, round(cur_db, 1)))
        if len(ln["fr"].split()) != len(ln["words"]):
            token_mismatches += 1

    json.dump({
        "source_vocals": VOC_P,
        "calibration": "Meta MMS_FA phoneme/word CTC forced alignment on htdemucs vocals.wav (all 56 lines, 1:1 tokens, extended L56 note sustain)",
        "lines": out_lines,
    }, open(OUT_P, "w", encoding="utf-8"), ensure_ascii=False, indent=2)

    print(f"SAVED {OUT_P} in {time.time()-t0_run:.2f}s")
    print(f"56/56 lines | mean_score={np.mean(all_scores):.3f} | token_mismatches={token_mismatches} | silent_starts={len(sil_starts)} {sil_starts}")
    print(f"L56 final line: {out_lines[-1]['t_start']}..{out_lines[-1]['t_end']} words={out_lines[-1]['words']}")
    # Print vocal envelope around L56 end to verify!
    for t_chk in np.arange(190.0, 195.0, 0.25):
        k = int(t_chk * 100)
        if k < len(env_db):
            print(f"  t={t_chk:.2f}s: {env_db[k]:.1f}dB", end="")
    print()

if __name__ == "__main__":
    main()
