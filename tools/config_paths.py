"""Centralized path configuration for the 《咖啡馆的二分之一》 MV pipeline.

Resolves all paths relative to the repository root by default, or via the
`COFFEE_MV_ROOT` environment variable, so the pipeline runs on any machine
without editing hardcoded local paths.
"""
import os
from pathlib import Path

PROJECT_ROOT = Path(os.environ.get("COFFEE_MV_ROOT", Path(__file__).resolve().parent.parent)).resolve()

AUDIO_DIR   = PROJECT_ROOT / "audio"
ASSETS_DIR  = PROJECT_ROOT / "assets"
DOCS_DIR    = PROJECT_ROOT / "docs"
WORK_DIR    = PROJECT_ROOT / "work"
DELIVER_DIR = PROJECT_ROOT / "deliver"
PUBLISH_DIR = PROJECT_ROOT / "publish"
UNITY_DIR   = PROJECT_ROOT / "unity"

FULL_V5_DIR  = WORK_DIR / "v5" / "full"
AUDIO_WORK   = WORK_DIR / "audio"
TV_FRAMES    = WORK_DIR / "v5" / "tv_frames"
STILLS_DIR   = WORK_DIR / "v5" / "stills"
V5_TEX_DIR   = UNITY_DIR / "Assets" / "CoffeeMV" / "Textures" / "V5"

# Optional external lin-sing / torch cache overrides
LINSING_DIR  = Path(os.environ.get("LINSING_ROOT", PROJECT_ROOT.parent / "lin-sing")).resolve()
TORCH_HOME   = os.environ.get("TORCH_HOME", "")


def ensure_dirs():
    for d in (AUDIO_DIR, ASSETS_DIR, WORK_DIR, DELIVER_DIR, PUBLISH_DIR,
              FULL_V5_DIR, AUDIO_WORK, TV_FRAMES, STILLS_DIR):
        d.mkdir(parents=True, exist_ok=True)
