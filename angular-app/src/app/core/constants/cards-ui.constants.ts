/** Sprites de UI de carta bajo `public/cards_ui/`. */
export const CARDS_UI_BASE = '/cards_ui';

/** Medidas nativas (px) de los sprites. */
export const HP_BAR_METRICS = {
  height: 40,
  iconWidth: 44,
  capWidth: 9,
  bgTileWidth: 10,
  fillTileWidth: 1,
} as const;

export const HP_BAR_ASSETS = {
  icon: `${CARDS_UI_BASE}/hp_bar_icon.png`,
  bg: `${CARDS_UI_BASE}/hp_bar_bg.png`,
  cap: `${CARDS_UI_BASE}/hp_bar_cap.png`,
  fillGreen: `${CARDS_UI_BASE}/hp_bar_green.png`,
  fillYellow: `${CARDS_UI_BASE}/hp_bar_yellow.png`,
  fillRed: `${CARDS_UI_BASE}/hp_bar_red.png`,
} as const;

/** Verde >60%; amarillo 30–60%; rojo <30%. */
export function hpBarFillAssetForPct(pct: number): string {
  if (pct > 60) return HP_BAR_ASSETS.fillGreen;
  if (pct >= 30) return HP_BAR_ASSETS.fillYellow;
  return HP_BAR_ASSETS.fillRed;
}

/** Medidas nativas (px) de la barra de ataque. */
export const ATK_BAR_METRICS = {
  height: 40,
  iconWidth: 44,
  capWidth: 20,
  bgTileWidth: 4,
} as const;

export const ATK_BAR_ASSETS = {
  icon: `${CARDS_UI_BASE}/atk_bar.png`,
  bg: `${CARDS_UI_BASE}/atk_bar_bg.png`,
  cap: `${CARDS_UI_BASE}/atk_bar_cap.png`,
} as const;