import os
from config_paths import PROJECT_ROOT, LINSING_DIR
# -*- coding: utf-8 -*-
"""Phase 2 Step 1: Fetch 12 Poly Haven CC0 models + 3 PBR textures + copy 3 CC0 paper sets,
convert Poly Haven ARM / Rough maps to Unity URP _metgloss_2k.png & _ao_2k.jpg,
mirror into Unity Assets/CoffeeMV/PolyHaven & Textures/Paper, and write manifest.json.
Strict read-only toward ikiteita/lin-sing/original Unity scenes; zero API cost.
"""
import json
import os
import shutil
import urllib.request
import concurrent.futures
import numpy as np
from PIL import Image

ROOT = str(PROJECT_ROOT)
PH_OUT = os.path.join(ROOT, "assets", "polyhaven")
UNITY_PH = os.path.join(ROOT, "unity", "Assets", "CoffeeMV", "PolyHaven")
UNITY_PAPER = os.path.join(ROOT, "unity", "Assets", "CoffeeMV", "Textures", "Paper")
IKITEITA_TEX = os.environ.get("PAPER_TEX_DIR", str(PROJECT_ROOT / "assets" / "paper_textures"))

MODELS = [
    "vintage_cabinet_01",
    "bar_chair_round_01",
    "standing_chalkboard_01",
    "CashRegister_01",
    "vintage_electric_kettle",
    "metal_jug",
    "tea_set_01",
    "wooden_spoon",
    "croissant",
    "carrot_cake",
    "strawberry_chocolate_cake",
    "carved_wooden_plate",
]

ARCH_TEXTURES = [
    "rosewood_veneer1",
    "wood_table_001",
    "marble_01",
]

PAPER_SETS = ["paper001", "paper006", "cardboard004"]
PAPER_FILES = {
    "paper001": ["Paper001_2K-JPG_Color.jpg", "Paper001_2K-JPG_NormalGL.jpg", "Paper001_2K-JPG_Roughness.jpg"],
    "paper006": ["Paper006_2K-JPG_Color.jpg", "Paper006_2K-JPG_NormalGL.jpg", "Paper006_2K-JPG_Roughness.jpg"],
    "cardboard004": ["Cardboard004_2K-JPG_Color.jpg", "Cardboard004_2K-JPG_NormalGL.jpg", "Cardboard004_2K-JPG_Roughness.jpg"],
}

UA = "coffee-mv-phase2-fetcher/1.0"
PROXY_URL = os.environ.get("HTTPS_PROXY") or os.environ.get("HTTP_PROXY", "")


def make_opener(use_proxy: bool):
    handlers = []
    if use_proxy and PROXY_URL:
        handlers.append(urllib.request.ProxyHandler({"http": PROXY_URL, "https": PROXY_URL}))
    return urllib.request.build_opener(*handlers)


def detect_proxy() -> bool:
    modes = (False, True) if PROXY_URL else (False,)
    for use_proxy in modes:
        try:
            op = make_opener(use_proxy)
            req = urllib.request.Request("https://api.polyhaven.com/files/bar_chair_round_01", headers={"User-Agent": UA})
            with op.open(req, timeout=12) as resp:
                if resp.status == 200:
                    return use_proxy
        except Exception:
            continue
    raise RuntimeError("Could not reach api.polyhaven.com (set HTTPS_PROXY env var if behind a proxy)")


def fetch_json(url: str, opener) -> dict:
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    with opener.open(req, timeout=20) as resp:
        return json.loads(resp.read().decode("utf-8"))


def download_file(url: str, dst: str, opener, expected_size: int = 0):
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    if os.path.exists(dst) and os.path.getsize(dst) > 0:
        if expected_size <= 0 or os.path.getsize(dst) == expected_size:
            return os.path.getsize(dst)
    for attempt in range(3):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with opener.open(req, timeout=45) as resp:
                data = resp.read()
            tmp = dst + ".tmp"
            with open(tmp, "wb") as f:
                f.write(data)
            os.replace(tmp, dst)
            return len(data)
        except Exception as e:
            if attempt == 2:
                raise RuntimeError(f"Download failed {url} -> {dst}: {e}")
    return 0


def convert_urp_maps(tex_dir: str):
    """Create *_metgloss_2k.png and *_ao_2k.jpg from *_arm_2k.*, plus *_metgloss_2k.png from *_rough_2k.* when no *_arm exists."""
    created = []
    if not os.path.isdir(tex_dir):
        return created
    files = sorted(os.listdir(tex_dir))
    arm_prefixes = set()
    for fn in files:
        if "_arm_2k." in fn.lower():
            prefix = fn.split("_arm_2k.")[0]
            arm_prefixes.add(prefix)
            src = os.path.join(tex_dir, fn)
            mg_dst = os.path.join(tex_dir, f"{prefix}_metgloss_2k.png")
            ao_dst = os.path.join(tex_dir, f"{prefix}_ao_2k.jpg")
            if not (os.path.exists(mg_dst) and os.path.getsize(mg_dst) > 0 and os.path.exists(ao_dst) and os.path.getsize(ao_dst) > 0):
                arr = np.array(Image.open(src).convert("RGB"), dtype=np.uint8)
                ao = arr[:, :, 0]
                rough = arr[:, :, 1]
                metal = arr[:, :, 2]
                mg = np.zeros((arr.shape[0], arr.shape[1], 4), dtype=np.uint8)
                mg[:, :, 0] = metal
                mg[:, :, 3] = 255 - rough
                Image.fromarray(mg, mode="RGBA").save(mg_dst, format="PNG")
                Image.fromarray(ao, mode="L").save(ao_dst, format="JPEG", quality=92)
            created.extend([os.path.basename(mg_dst), os.path.basename(ao_dst)])

    for fn in files:
        if "_rough_2k." in fn.lower():
            prefix = fn.split("_rough_2k.")[0]
            if prefix in arm_prefixes:
                continue
            src = os.path.join(tex_dir, fn)
            mg_dst = os.path.join(tex_dir, f"{prefix}_metgloss_2k.png")
            if not (os.path.exists(mg_dst) and os.path.getsize(mg_dst) > 0):
                rough_im = Image.open(src).convert("L")
                rough = np.array(rough_im, dtype=np.uint8)
                mg = np.zeros((rough.shape[0], rough.shape[1], 4), dtype=np.uint8)
                mg[:, :, 3] = 255 - rough
                Image.fromarray(mg, mode="RGBA").save(mg_dst, format="PNG")
            created.append(os.path.basename(mg_dst))
    return created


def process_model(aid: str, use_proxy: bool):
    op = make_opener(use_proxy)
    meta = fetch_json(f"https://api.polyhaven.com/files/{aid}", op)
    mdir = os.path.join(PH_OUT, "models", aid)
    tdir = os.path.join(mdir, "textures")
    os.makedirs(tdir, exist_ok=True)

    fbx_blk = meta["fbx"]["2k"]["fbx"]
    fbx_path = os.path.join(mdir, f"{aid}_2k.fbx")
    fbx_sz = download_file(fbx_blk["url"], fbx_path, op, fbx_blk.get("size", 0))

    inc = meta["gltf"]["2k"]["gltf"].get("include", {})
    tex_downloads = {}
    for k, info in inc.items():
        if k.lower().endswith(".bin"):
            continue
        bn = os.path.basename(k)
        dst = os.path.join(tdir, bn)
        sz = download_file(info["url"], dst, op, info.get("size", 0))
        tex_downloads[bn] = sz

    converted = convert_urp_maps(tdir)

    # Verify every _diff prefix has _nor_gl and _metgloss_2k.png
    all_tex = set(os.listdir(tdir))
    diff_prefixes = [fn.split("_diff_2k.")[0] for fn in all_tex if "_diff_2k." in fn]
    assert diff_prefixes, f"{aid}: no _diff_2k texture found in {all_tex}"
    for pref in diff_prefixes:
        has_nor = any(fn.startswith(pref + "_nor_gl_2k.") for fn in all_tex)
        has_mg = (pref + "_metgloss_2k.png") in all_tex
        assert has_nor, f"{aid} prefix {pref}: missing nor_gl in {all_tex}"
        assert has_mg, f"{aid} prefix {pref}: missing metgloss_2k.png in {all_tex}"

    # Mirror to Unity Assets/CoffeeMV/PolyHaven/Models/<aid>/
    udir = os.path.join(UNITY_PH, "Models", aid)
    utdir = os.path.join(udir, "textures")
    os.makedirs(utdir, exist_ok=True)
    shutil.copy2(fbx_path, os.path.join(udir, f"{aid}_2k.fbx"))
    for fn in sorted(all_tex):
        shutil.copy2(os.path.join(tdir, fn), os.path.join(utdir, fn))

    return {
        "id": aid,
        "fbx_bytes": fbx_sz,
        "textures": sorted(all_tex),
        "prefixes": sorted(diff_prefixes),
        "converted": sorted(converted),
    }


def process_arch_texture(tid: str, use_proxy: bool):
    op = make_opener(use_proxy)
    meta = fetch_json(f"https://api.polyhaven.com/files/{tid}", op)
    tdir = os.path.join(PH_OUT, "textures", tid)
    os.makedirs(tdir, exist_ok=True)

    downloaded = {}
    for ch in ("Diffuse", "nor_gl", "arm"):
        entry = meta[ch]["2k"]["jpg"]
        bn = os.path.basename(entry["url"])
        dst = os.path.join(tdir, bn)
        downloaded[bn] = download_file(entry["url"], dst, op, entry.get("size", 0))

    converted = convert_urp_maps(tdir)
    all_tex = sorted(os.listdir(tdir))
    assert any("_diff_2k." in f for f in all_tex)
    assert any("_nor_gl_2k." in f for f in all_tex)
    assert any("_metgloss_2k.png" in f for f in all_tex)

    utdir = os.path.join(UNITY_PH, "Textures", tid)
    os.makedirs(utdir, exist_ok=True)
    for fn in all_tex:
        shutil.copy2(os.path.join(tdir, fn), os.path.join(utdir, fn))

    return {"id": tid, "files": all_tex, "converted": sorted(converted)}


def copy_paper_textures():
    copied = {}
    for pset in PAPER_SETS:
        src_dir = os.path.join(IKITEITA_TEX, pset)
        dst_dir = os.path.join(UNITY_PAPER, pset)
        os.makedirs(dst_dir, exist_ok=True)
        copied[pset] = []
        for fn in PAPER_FILES[pset]:
            s = os.path.join(src_dir, fn)
            d = os.path.join(dst_dir, fn)
            assert os.path.exists(s) and os.path.getsize(s) > 0, f"Missing ikiteita paper tex {s}"
            shutil.copy2(s, d)
            copied[pset].append({"file": fn, "bytes": os.path.getsize(d)})
    return copied


def main():
    os.makedirs(PH_OUT, exist_ok=True)
    os.makedirs(UNITY_PH, exist_ok=True)
    os.makedirs(UNITY_PAPER, exist_ok=True)

    use_proxy = detect_proxy()
    print(f"Poly Haven connection ok (use_proxy={use_proxy})")

    model_results = []
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as ex:
        futs = {ex.submit(process_model, aid, use_proxy): aid for aid in MODELS}
        for fut in concurrent.futures.as_completed(futs):
            res = fut.result()
            model_results.append(res)
            print(f"  MODEL OK {res['id']:26s} | fbx={res['fbx_bytes']//1024:4d}KB | prefixes={res['prefixes']} | tex={len(res['textures'])}")

    tex_results = []
    for tid in ARCH_TEXTURES:
        res = process_arch_texture(tid, use_proxy)
        tex_results.append(res)
        print(f"  ARCH TEX OK {res['id']:22s} | files={res['files']}")

    paper_res = copy_paper_textures()
    print(f"  PAPER TEX COPIED: {list(paper_res.keys())}")

    manifest = {
        "models": sorted(model_results, key=lambda x: MODELS.index(x["id"])),
        "arch_textures": tex_results,
        "paper_textures": paper_res,
    }
    mpath = os.path.join(PH_OUT, "manifest.json")
    with open(mpath, "w", encoding="utf-8") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=2)
    print(f"WROTE {mpath} | PHASE2_ASSETS_ALL_OK")


if __name__ == "__main__":
    main()
