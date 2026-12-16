/** Orden estable para tablas del glosario en selección (tipos v9). */
export const REFERENCE_ORDER = {
  type: ['fire', 'nature', 'water', 'light', 'physical', 'lightning'] as const,
} as const;

export type ReferenceKind = keyof typeof REFERENCE_ORDER;

type RefLang = 'es' | 'en';

const DESCRIPTIONS: Record<RefLang, Record<ReferenceKind, Record<string, string>>> = {
  es: {
    type: {
      fire: 'Daño ×1,25 vs Naturaleza. Débil en defensa vs Agua.',
      water: 'Daño ×1,25 vs Fuego. Débil en defensa vs Naturaleza.',
      nature: 'Daño ×1,25 vs Agua. Débil en defensa vs Fuego.',
      light: 'Daño ×1,25 vs Físico. Débil en defensa vs Rayo.',
      physical: 'Daño ×1,25 vs Rayo. Débil en defensa vs Luz.',
      lightning: 'Daño ×1,25 vs Luz. Débil en defensa vs Físico.',
    },
  },
  en: {
    type: {
      fire: '×1.25 damage vs Nature. Weak on defense vs Water.',
      water: '×1.25 damage vs Fire. Weak on defense vs Nature.',
      nature: '×1.25 damage vs Water. Weak on defense vs Fire.',
      light: '×1.25 damage vs Physical. Weak on defense vs Lightning.',
      physical: '×1.25 damage vs Lightning. Weak on defense vs Light.',
      lightning: '×1.25 damage vs Light. Weak on defense vs Physical.',
    },
  },
};

export function referenceDescription(lang: RefLang, kind: ReferenceKind, code: string): string {
  const table = DESCRIPTIONS[lang]?.[kind];
  if (table?.[code]) return table[code];
  const en = DESCRIPTIONS.en[kind]?.[code];
  return en ?? '';
}