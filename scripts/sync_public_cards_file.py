"""Align cards-ai.json ai-notes.publicCardsFile with cards.json art_url."""
from __future__ import annotations

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CARDS = ROOT / "angular-app/src/app/core/data/cards.json"
AI = ROOT / "angular-app/src/app/core/data/cards-ai.json"


def main() -> None:
    art_by_id = {c["id"]: c["art_url"] for c in json.loads(CARDS.read_text(encoding="utf-8"))}
    doc = json.loads(AI.read_text(encoding="utf-8"))
    updated = 0
    for entry in doc["cards"]:
        cid = entry["id"]
        if cid not in art_by_id:
            raise SystemExit(f"cards.json missing id {cid}")
        want = art_by_id[cid]
        notes = entry.setdefault("ai-notes", {})
        if notes.get("publicCardsFile") != want:
            notes["publicCardsFile"] = want
            updated += 1
    AI.write_text(json.dumps(doc, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"publicCardsFile: {updated} updated, {len(doc['cards'])} total")


if __name__ == "__main__":
    main()