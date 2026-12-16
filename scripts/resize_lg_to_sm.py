"""Resize cards-art-h/lg/*.png to sm/ at 300x225 (sm_ prefix)."""
from __future__ import annotations

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
LG = ROOT / "angular-app" / "public" / "cards-art-h" / "lg"
SM = ROOT / "angular-app" / "public" / "cards-art-h" / "sm"
TARGET = (300, 225)


def main() -> None:
    if not LG.is_dir():
        raise SystemExit(f"Missing: {LG}")
    SM.mkdir(parents=True, exist_ok=True)

    paths = sorted(LG.glob("*.png"))
    if not paths:
        raise SystemExit(f"No PNG in {LG}")

    for src in paths:
        stem = src.stem
        if stem.startswith("lg_"):
            stem = stem[3:]
        out = SM / f"sm_{stem}.png"
        im = Image.open(src).convert("RGBA")
        if im.size != TARGET:
            im = im.resize(TARGET, Image.Resampling.LANCZOS)
        im.save(out, "PNG", optimize=True)

    print(f"Wrote {len(paths)} files to {SM.relative_to(ROOT)} ({TARGET[0]}x{TARGET[1]})")


if __name__ == "__main__":
    main()