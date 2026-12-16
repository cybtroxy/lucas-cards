"""Set cards.json art_url from cards-art-h/sm/sm_{id}-*.png (one file per id)."""
from __future__ import annotations

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CARDS = ROOT / "angular-app/src/app/core/data/cards.json"
SM = ROOT / "angular-app/public/cards-art-h/sm"


def main() -> None:
    by_id: dict[str, str] = {}
    for path in sorted(SM.glob("sm_*.png")):
        stem = path.stem  # sm_c1_01-aria
        if not stem.startswith("sm_"):
            continue
        rest = stem[3:]  # c1_01-aria
        card_id = rest.split("-", 1)[0]
        prev = by_id.get(card_id)
        if prev and prev != rest + ".png":
            raise SystemExit(f"Duplicate sm art for {card_id}: {prev} vs {rest}.png")
        by_id[card_id] = rest + ".png"

    cards = json.loads(CARDS.read_text(encoding="utf-8"))
    for c in cards:
        cid = c["id"]
        if cid not in by_id:
            raise SystemExit(f"No sm art for id {cid}")
        c["art_url"] = by_id[cid]

    CARDS.write_text(json.dumps(cards, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Updated art_url on {len(cards)} cards from {SM.relative_to(ROOT)}")


if __name__ == "__main__":
    main()