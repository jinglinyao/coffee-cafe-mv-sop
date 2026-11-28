r"""End-to-End Automated Python Pipeline Smoke Test (Zero Copyrighted Assets Required).

Creates a fresh isolated temporary workspace (sets COFFEE_MV_ROOT), generates a synthetic
48 kHz test audio file + copies docs/data/lyrics_input.example.json, and exercises EVERY
core Python module in the repository:
  1. tools/measure_paths_v5.py       (W1-W7 obstacle-free pathing -> paths_v5.json)
  2. tools/gen_v5_textures.py        (French chalkboard, calendar, menus, exterior art)
  3. tools/gen_tv_frames_v5.py       (12fps Retro CRT TV 4 channels + steam + scrim)
  4. tools/make_face_full_v4.py      (60fps French vocal lip-sync -> face_v4.json)
  5. tools/gen_act1_v5.py .. act4    (60-shot 4,823-frame dual-cadence JSON bake)
  6. tools/build_master_v5_4.py      (ASS karaoke builder + GPU/CPU filmic grader + ambience)
  7. tools/key_lin_full_v5.py        (if LINSING_ROOT/pipeline/lin_sing is available)
  8. tools/security_and_lyric_audit.py (repo cleanliness gate)

Run:
    python -X utf8 tools/smoke_test_pipeline.py
"""
import json, os, shutil, subprocess, sys, tempfile, time
from pathlib import Path
import numpy as np
import soundfile as sf

REPO_ROOT = Path(__file__).resolve().parent.parent


def run_step(label: str, cmd: list, env: dict):
    t0 = time.time()
    p = subprocess.run(cmd, env=env, capture_output=True, text=True, encoding="utf-8", errors="replace")
    dt = time.time() - t0
    if p.returncode != 0:
        print(f"[FAIL] {label} ({dt:.2f}s)\nSTDOUT:\n{p.stdout[-800:]}\nSTDERR:\n{p.stderr[-800:]}")
        sys.exit(1)
    print(f"[PASS] {label} ({dt:.2f}s)")
    return p.stdout


def main():
    tmp_root = Path(tempfile.mkdtemp(prefix="coffee_mv_smoke_"))
    print(f"Smoke test isolated root: {tmp_root}")
    try:
        # Prepare minimal sandbox structure mirroring a fresh clone
        (tmp_root / "docs" / "data").mkdir(parents=True)
        (tmp_root / "audio" / "sep" / "htdemucs" / "song").mkdir(parents=True)
        (tmp_root / "work" / "audio").mkdir(parents=True)
        (tmp_root / "work" / "v5" / "full").mkdir(parents=True)
        (tmp_root / "work" / "full_v4").mkdir(parents=True)
        (tmp_root / "unity" / "Assets" / "CoffeeMV" / "Textures" / "V5").mkdir(parents=True)
        (tmp_root / "deliver").mkdir(parents=True)

        # Copy static repo data JSONs (ZERO copyrighted content)
        for fn in ("layout_spec_v2.json", "paths_v5.json", "structure.json",
                   "scene_v4_inspect.txt", "rig_sheet_default.json", "lyrics_input.example.json"):
            shutil.copy2(REPO_ROOT / "docs" / "data" / fn, tmp_root / "docs" / "data" / fn)

        # Place user-supplied example lyrics & synthetic 201s 48kHz stereo test tone
        shutil.copy2(tmp_root / "docs/data/lyrics_input.example.json", tmp_root / "work/audio/lyrics_input.json")
        shutil.copy2(tmp_root / "docs/data/lyrics_input.example.json", tmp_root / "work/audio/lyrics_aligned_v3_mms.json")
        shutil.copy2(tmp_root / "docs/data/structure.json", tmp_root / "work/audio/structure.json")
        shutil.copy2(tmp_root / "docs/data/scene_v4_inspect.txt", tmp_root / "work/v5/scene_v4_inspect.txt")

        sr = 48000
        dur = 201.0
        t = np.linspace(0, dur, int(sr * dur), endpoint=False, dtype=np.float32)
        # Gentle modulated sine waves mimicking voiced phrases + silence
        sig = 0.08 * np.sin(2 * np.pi * 220.0 * t) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.5 * t))
        stereo = np.stack([sig, sig], axis=1)
        sf.write(tmp_root / "audio" / "song.wav", stereo, sr)
        sf.write(tmp_root / "audio" / "sep" / "htdemucs" / "song" / "vocals.wav", stereo, sr)

        env = os.environ.copy()
        env["COFFEE_MV_ROOT"] = str(tmp_root)
        env["PYTHONUTF8"] = "1"
        env["PYTHONPATH"] = str(REPO_ROOT / "tools")
        py = sys.executable

        run_step("1. measure_paths_v5.py", [py, "-X", "utf8", str(REPO_ROOT / "tools/measure_paths_v5.py")], env)
        run_step("2. gen_v5_textures.py",  [py, "-X", "utf8", str(REPO_ROOT / "tools/gen_v5_textures.py")], env)
        run_step("3. gen_tv_frames_v5.py", [py, "-X", "utf8", str(REPO_ROOT / "tools/gen_tv_frames_v5.py")], env)
        run_step("4. make_face_full_v4.py",[py, "-X", "utf8", str(REPO_ROOT / "tools/make_face_full_v4.py")], env)
        run_step("5a. gen_act1_v5.py",     [py, "-X", "utf8", str(REPO_ROOT / "tools/gen_act1_v5.py")], env)
        run_step("5b. gen_act2_v5.py",     [py, "-X", "utf8", str(REPO_ROOT / "tools/gen_act2_v5.py")], env)
        run_step("5c. gen_act3_v5.py",     [py, "-X", "utf8", str(REPO_ROOT / "tools/gen_act3_v5.py")], env)
        run_step("5d. gen_act4_v5.py",     [py, "-X", "utf8", str(REPO_ROOT / "tools/gen_act4_v5.py")], env)

        # Verify 4,823 total baked frames across Act 1..4
        total_f = 0
        for act in ("act1", "act2", "act3", "act4"):
            d = json.load(open(tmp_root / "work/v5/full" / act / "shots_v5.json", encoding="utf-8"))
            total_f += len(d["frames"])
        assert total_f == 4823, f"Expected 4823 baked frames, got {total_f}"
        print(f"[PASS] Verified 4-Act dual-cadence JSON bake = {total_f} frames")

        # Test build_master_v5_4 ASS builder + GpuFilmicGrader + endcard synth (without needing 4823 Unity PNGs)
        test_code = (
            "import os, sys, numpy as np, torch; "
            f"sys.path.insert(0, {str(REPO_ROOT / 'tools')!r}); "
            "import build_master_v5_4 as M; "
            "sub = M.build_ass_mms_v3(M.OUT_ASS); "
            "assert len(sub) == 56, len(sub); "
            "g = M.GpuFilmicGrader(''); "
            "dummy = np.full((1080, 1920, 3), 90, dtype=np.uint8); "
            "out = g.grade_tensor(dummy, M.shot_preset('S46')); "
            "assert out.shape == (1, 3, 1080, 1920), out.shape; "
            "print('MASTER_MODULES_OK: ass_lines=', len(sub), 'graded_shape=', tuple(out.shape))"
        )
        run_step("6. build_master_v5_4 ASS + GPU Grader", [py, "-X", "utf8", "-c", test_code], env)

        # Optional: test key_lin_full_v5.py if lin-sing-agent is present on machine
        linsing_root = Path(env.get("LINSING_ROOT", REPO_ROOT.parent / "lin-sing"))
        if (linsing_root / "pipeline" / "lin_sing" / "keyanim.py").exists():
            env["LINSING_ROOT"] = str(linsing_root)
            run_step("7. key_lin_full_v5.py (with lin-sing-agent)", [py, "-X", "utf8", str(REPO_ROOT / "tools/key_lin_full_v5.py")], env)
        else:
            print("[SKIP] 7. key_lin_full_v5.py (set LINSING_ROOT to jinglinyao/lin-sing-agent to run)")

        run_step("8. security_and_lyric_audit.py", [py, "-X", "utf8", str(REPO_ROOT / "tools/security_and_lyric_audit.py")], env)
        print("\n=== ALL SMOKE TESTS PASSED ===")
    finally:
        shutil.rmtree(tmp_root, ignore_errors=True)


if __name__ == "__main__":
    main()
