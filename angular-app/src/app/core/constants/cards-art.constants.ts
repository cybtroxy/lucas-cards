/** Ruta pública (bajo `public/`) del arte horizontal 4:3. */
export const CARDS_ART_BASE_PATH = '/cards-art-h';

/** Lupa del popover; los marcos 4:3 viven en `cards-art-h`. */
const CARDS_ART_LUPA_PATH = '/cards-art';

const LEVEL_TO_FOLDER: Readonly<Record<number, string>> = {
  1: '1-common',
  2: '2-uncommon',
  3: '3-rare',
  4: '4-epic',
  5: '5-legendary',
};

export function cardsArtFolderForLevel(level: number): string {
  const lv = Math.min(5, Math.max(1, level || 1));
  return LEVEL_TO_FOLDER[lv] ?? '1-common';
}

/**
 * Ruta del arte que usa el juego (300×225 en `cards-art-h/sm/sm_*.png`).
 * `art_url` = nombre de archivo del arte grande, p. ej. `c1_01-aria.png` (sin prefijo sm_/lg_).
 */
export function cardsArtImageSrc(
  _level: number,
  artUrl: string | undefined | null,
): string | null {
  const file = (artUrl ?? '').trim().replace(/^(?:sm_|lg_)/, '');
  if (!file) return null;
  return `${CARDS_ART_BASE_PATH}/sm/sm_${file}`;
}

/** Marco 4:3 con centro transparente, por nivel: `border/border-{1..5}.png`. */
export function cardsBorderImageSrc(level: number): string {
  const lv = Math.min(5, Math.max(1, level || 1));
  return `${CARDS_ART_BASE_PATH}/border/border-${lv}.png`;
}

/** Icono “curiosidad” en la carta para abrir el popover de estadísticas. */
export const CARDS_STATS_LUPA_SRC = `${CARDS_ART_LUPA_PATH}/border/lupa.png`;
