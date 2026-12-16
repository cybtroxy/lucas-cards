"""Migrate cartas-v9-60.json into cards.json + cards-ai.json (keep art_url hashes)."""
from __future__ import annotations

import json
import re
import unicodedata
from pathlib import Path

TYPE_EN = {
    "naturaleza": "nature",
    "agua": "water",
    "fuego": "fire",
    "rayo": "lightning",
    "luz": "light",
    "fisico": "physical",
}
RARITY = {1: "common", 2: "uncommon", 3: "rare", 4: "epic", 5: "legendary"}
DROP = {1: 0.6, 2: 0.5, 3: 0.4, 4: 0.3, 5: 0.2}


def slug(name: str) -> str:
    s = name.lower()
    s = "".join(c for c in unicodedata.normalize("NFD", s) if unicodedata.category(c) != "Mn")
    return re.sub(r"[^a-z0-9]+", "-", s).strip("-")


def main() -> None:
    root = Path(__file__).resolve().parents[1]
    v9 = json.loads((root / "sources/cartas-v9-60.json").read_text(encoding="utf-8"))
    old_path = root / "angular-app/src/app/core/data/cards.json"
    old_by = {c["id"]: c for c in json.loads(old_path.read_text(encoding="utf-8"))}
    sm_dir = root / "angular-app/public/cards-art-h/sm"

    def art_base_for_id(card_id: str) -> str:
        matches = sorted(sm_dir.glob(f"sm_{card_id}-*.png"))
        if len(matches) != 1:
            raise SystemExit(f"Expected one sm file for {card_id}, got {len(matches)}")
        return matches[0].stem[3:] + ".png"

    cards_out: list[dict] = []
    ai_out: list[dict] = []

    style_block = {
        "version": v9.get("version"),
        "cardsPerLevel": v9.get("cards_per_level"),
        "style": v9.get("style"),
        "typeIconFamilies": v9.get("tipos"),
        "typeAdvantages": v9.get("ventajas"),
    }

    for c in v9["cards"]:
        prev = old_by.get(c["id"])
        art_base = art_base_for_id(c["id"])

        cards_out.append(
            {
                "id": c["id"],
                "name": c["name_es"],
                "type": TYPE_EN[c["type"]],
                "class": c["clase_en"],
                "level": c["level"],
                "rarity": RARITY[c["level"]],
                "dropRate": DROP[c["level"]],
                "atk": c["atk"],
                "hp": c["hp"],
                "art": (prev or {}).get("art", "🎴"),
                "art_url": art_base,
            }
        )

        ai_out.append(
            {
                "id": c["id"],
                "name": {"es": c["name_es"], "en": c["name_es"]},
                "class": {"es": c["clase_es"], "en": c["clase_en"]},
                "type": {"es": c["type"], "en": TYPE_EN[c["type"]]},
                "species": {"es": c["especie_es"], "en": c["especie_en"]},
                "trait": {"es": c["desc_es"], "en": c["desc_es"]},
                "visual": {
                    "silhouette": {"es": c["silueta_es"], "en": c["silueta_es"]},
                    "background": {"es": c["fondo_es"], "en": c["fondo_es"]},
                    "primaryColor": {"es": c["color_primario_es"], "en": c["color_primario_es"]},
                    "iconFamily": {"es": c["familia_visual_es"], "en": c["familia_visual_en"]},
                },
                "ai-notes": {
                    "prompt": c["prompt_en"],
                    "publicCardsFile": art_base,
                },
            }
        )

    cards_path = root / "angular-app/src/app/core/data/cards.json"
    ai_path = root / "angular-app/src/app/core/data/cards-ai.json"
    cards_path.write_text(json.dumps(cards_out, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    ai_doc = {"meta": style_block, "cards": ai_out}
    ai_path.write_text(json.dumps(ai_doc, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    print(f"Wrote {len(cards_out)} cards -> {cards_path.name}")
    print(f"Wrote {len(ai_out)} AI entries -> {ai_path.name}")


if __name__ == "__main__":
    main()