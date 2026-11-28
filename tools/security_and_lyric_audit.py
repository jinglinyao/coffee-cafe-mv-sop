"""Automated Pre-Publish Security, Privacy, Copyright & File-Size Auditor.

Run before EVERY `git commit` / `git push` to verify the public repository contains:
  1. ZERO secrets, API keys, local user paths, or personal emails
  2. ZERO copyrighted media binaries (mp3/wav/mp4/vrm/fbx/ass/srt/lrc)
  3. ZERO full lyric verses
  4. ZERO oversized files (> 10 MB warning, > 50 MB hard fail)
"""
import os, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

FORBIDDEN_EXTS = {
    ".mp3", ".wav", ".flac", ".ogg", ".m4a",
    ".mp4", ".mkv", ".mov", ".avi",
    ".ass", ".srt", ".lrc",
    ".vrm", ".vroid", ".fbx", ".obj", ".unity", ".unitypackage",
}

SENSITIVE_PATTERNS = [
    ("Windows user path", re.compile(r'C:[\\/]+Users[\\/]+(?!<user>)[A-Za-z0-9._-]+', re.I)),
    ("Hardcoded E:\\sucai path", re.compile(r'E:[\\/]+sucai', re.I)),
    ("API key prefix", re.compile(r'\bsk-[A-Za-z0-9]{16,}\b')),
    ("Private email", re.compile(r'[A-Za-z0-9._%+-]+@(?!users\.noreply\.github\.com|example\.com)[A-Za-z0-9.-]+\.[A-Za-z]{2,}')),
    ("Local proxy/port secret", re.compile(r'127\.0\.0\.1:(?:49193|17899|17896|7898)')),
    ("Bilibili private cookie", re.compile(r'\bSESSDATA=|\bbili_jct=')),
    ("Mental health hotline residual", re.compile(r'\b12356\b')),
]

LYRIC_VERSE_PATTERNS = [
    re.compile(r"Quand je dors toute seule", re.I),
    re.compile(r"Je voudrais bien dormir avec un garçon", re.I),
    re.compile(r"Ah non mais vraiment je peux pas", re.I),
    re.compile(r"Mais j'ai fini par manger des gambas", re.I),
    re.compile(r"Quand je suis sur le pont du Carrousel", re.I),
    re.compile(r"On me dit que la vie est belle", re.I),
    re.compile(r"C'est un truc à remettre au jeudi", re.I),
    re.compile(r"Et le jeudi matin il est déjà trop tard", re.I),
    re.compile(r"一个人睡的时候.*想有个男孩", re.I),
    re.compile(r"到头来还是吃了葡萄大虾", re.I),
]

TEXT_EXTS = {".md", ".txt", ".py", ".cs", ".json", ".yaml", ".yml", ".asset", ".meta", ".gitignore", ".sh", ".cmd", ""}

def main():
    errors = []
    warnings = []
    total_files = 0
    total_bytes = 0

    for dirpath, dirnames, filenames in os.walk(ROOT):
        dirnames[:] = [d for d in dirnames if d not in {".git", "__pycache__"}]
        for fn in filenames:
            fp = Path(dirpath) / fn
            rel = fp.relative_to(ROOT).as_posix()
            total_files += 1
            sz = fp.stat().st_size
            total_bytes += sz

            ext = fp.suffix.lower()
            if ext in FORBIDDEN_EXTS:
                errors.append(f"[FORBIDDEN_BIN] {rel} ({sz} bytes)")
            if sz > 50 * 1024 * 1024:
                errors.append(f"[OVERSIZE >50MB] {rel} ({sz/1e6:.2f} MB)")
            elif sz > 10 * 1024 * 1024:
                warnings.append(f"[LARGE >10MB] {rel} ({sz/1e6:.2f} MB)")

            if ext in TEXT_EXTS and fp.name != "security_and_lyric_audit.py":
                try:
                    txt = fp.read_text(encoding="utf-8", errors="ignore")
                except Exception:
                    continue
                for label, pat in SENSITIVE_PATTERNS:
                    for m in pat.finditer(txt):
                        ln = txt.count("\n", 0, m.start()) + 1
                        errors.append(f"[SENSITIVE:{label}] {rel}:L{ln} -> {m.group(0)[:60]}")
                for pat in LYRIC_VERSE_PATTERNS:
                    for m in pat.finditer(txt):
                        ln = txt.count("\n", 0, m.start()) + 1
                        errors.append(f"[LYRIC_VERSE] {rel}:L{ln} -> {m.group(0)[:60]}")

    print(f"AUDIT SUMMARY: files={total_files}, total_size={total_bytes/1e6:.2f} MB, errors={len(errors)}, warnings={len(warnings)}")
    for w in warnings:
        print("  WARN:", w)
    for e in errors:
        print("  ERR: ", e)
    sys.exit(1 if errors else 0)

if __name__ == "__main__":
    main()
