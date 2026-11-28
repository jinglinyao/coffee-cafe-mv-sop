r"""Sync required SingDriver / MvSetup / MicStand scripts from jinglinyao/lin-sing-agent into unity/Assets/MV/.

Usage:
    # Option A: if you already cloned https://github.com/jinglinyao/lin-sing-agent locally:
    python -X utf8 tools/setup_linsing_bridge.py --linsing-dir /path/to/lin-sing-agent

    # Option B: auto-clone from GitHub into ../lin-sing and sync:
    python -X utf8 tools/setup_linsing_bridge.py --clone
"""
import argparse, os, shutil, subprocess, sys
from pathlib import Path
from config_paths import PROJECT_ROOT, LINSING_DIR


def sync_from(src_root: Path):
    mv_src = src_root / "unity" / "Assets" / "MV"
    if not mv_src.is_dir():
        raise FileNotFoundError(f"Cannot find unity/Assets/MV inside {src_root}")

    mv_dst = PROJECT_ROOT / "unity" / "Assets" / "MV"
    copied = 0
    for sub in ("Scripts", "Editor", "Props"):
        s = mv_src / sub
        if not s.exists():
            continue
        d = mv_dst / sub
        shutil.copytree(s, d, dirs_exist_ok=True)
        cnt = sum(1 for _ in d.rglob("*") if _.is_file())
        print(f"SYNCED unity/Assets/MV/{sub} ({cnt} files)")
        copied += cnt
    print(f"LINSING_BRIDGE_OK: {copied} files synced into {mv_dst}")
    print(f"Also set LINSING_ROOT={src_root} before running tools/key_lin_full_v5.py")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--linsing-dir", type=str, default=str(LINSING_DIR))
    ap.add_argument("--clone", action="store_true", help="Clone jinglinyao/lin-sing-agent if missing")
    args = ap.parse_args()

    src = Path(args.linsing_dir).resolve()
    if not src.exists():
        if args.clone:
            print(f"Cloning jinglinyao/lin-sing-agent -> {src} ...")
            subprocess.run(["git", "clone", "--depth", "1", "https://github.com/jinglinyao/lin-sing-agent.git", str(src)], check=True)
        else:
            print(f"ERROR: lin-sing-agent not found at {src}. Pass --clone or --linsing-dir <path>.")
            sys.exit(1)
    sync_from(src)


if __name__ == "__main__":
    main()
