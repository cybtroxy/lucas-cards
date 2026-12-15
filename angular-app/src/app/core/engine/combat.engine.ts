/**
 * Motor de combate — solo tipos y PV/ATK (sin habilidades).
 */
import type { Card } from '../models/card.model';
import type {
  SimultaneousExchangeResult,
  StrikeDetail,
  StrikeEffectiveness,
} from '../models/combat-detail.model';

export const TYPE_ADV: Record<string, string[]> = {
  fire: ['nature'],
  water: ['fire'],
  nature: ['water'],
  energy: ['water', 'metal'],
  metal: ['air', 'alien'],
  air: ['earth'],
  earth: ['energy'],
  light: ['darkness'],
  darkness: ['spirit'],
  spirit: ['light', 'alien'],
  alien: ['light'],
  love: ['darkness'],
};

export function getTypeMultiplier(attackerType: string, defenderType: string): number {
  const a = String(attackerType);
  const d = String(defenderType);
  if (TYPE_ADV[a]?.includes(d)) return 1.25;
  if (TYPE_ADV[d]?.includes(a)) return 0.8;
  return 1;
}

export function multToEffLabel(mult: number): StrikeEffectiveness {
  if (mult >= 1.25) return { mult, label: 'super' };
  if (mult <= 0.8) return { mult, label: 'weak' };
  return { mult, label: 'normal' };
}

/** Participante mutable en resolveStrike. */
export interface StrikeParticipant {
  id: string;
  name: string;
  type: string;
  atk: number;
  hp: number;
  level: number;
  art: string;
  maxHp?: number;
  currentHp?: number;
}

export interface ResolveStrikeOptions {
  rng?: () => number;
  useCurrentHp?: boolean;
  detail?: StrikeDetail | null;
}

export interface ResolveStrikeResult {
  damage: number;
  eff: StrikeEffectiveness;
  defenderHp: number;
  detail: StrikeDetail | null;
}

export function resolveStrike(
  attacker: StrikeParticipant,
  defender: StrikeParticipant,
  opts?: ResolveStrikeOptions,
): ResolveStrikeResult {
  const detail = opts?.detail ?? null;
  if (detail) {
    detail.lines = [];
    detail.attackerName = attacker.name;
    detail.defenderName = defender.name;
    detail.attackerType = attacker.type;
    detail.defenderType = defender.type;
  }

  const tMult = getTypeMultiplier(attacker.type, defender.type);
  const eff = multToEffLabel(tMult);
  const damage = Math.max(1, Math.ceil(attacker.atk * tMult));
  if (detail) {
    detail.lines.push({
      k: 'base',
      atk: attacker.atk,
      mult: tMult,
      eff: eff.label,
      out: damage,
    });
  }

  const hpKey = opts?.useCurrentHp ? 'currentHp' : 'hp';
  const defAny = defender as StrikeParticipant & Record<string, number | undefined>;
  if (defender.maxHp == null) defender.maxHp = defender.hp != null ? defender.hp : defAny[hpKey];
  const prevD = defAny[hpKey] ?? 0;
  defAny[hpKey] = Math.max(0, prevD - damage);
  if (detail) {
    detail.lines.push({
      k: 'hp_hit',
      prevHp: prevD,
      fromAtk: damage,
      nextHp: defAny[hpKey],
    });
  }

  return { damage, eff, defenderHp: defAny[hpKey]!, detail };
}

function makeRuntimeClone(card: StrikeParticipant, currentHp: number): StrikeParticipant {
  return {
    id: card.id,
    name: card.name,
    type: card.type,
    atk: card.atk,
    hp: card.hp,
    maxHp: card.hp,
    currentHp,
    level: card.level,
    art: card.art,
  };
}

export interface RowFighter {
  currentHp?: number;
}

/** Carta viva más cercana a `fromRow`. Si hay varias a la misma distancia, elige al azar. */
export function nearestLivingIndex<T extends RowFighter>(
  deck: readonly T[],
  fromRow: number,
  rng: () => number = Math.random,
): number | null {
  let best = Infinity;
  const tied: number[] = [];
  for (let i = 0; i < deck.length; i++) {
    if ((deck[i].currentHp ?? 0) <= 0) continue;
    const dist = Math.abs(i - fromRow);
    if (dist < best) {
      best = dist;
      tied.length = 0;
      tied.push(i);
    } else if (dist === best) {
      tied.push(i);
    }
  }
  if (!tied.length) return null;
  const pick = Math.min(tied.length - 1, Math.floor(rng() * tied.length));
  return tied[pick]!;
}

export interface ColumnCard {
  atk: number;
  hp: number;
  type: string;
}

function strikeDamage(attacker: ColumnCard, defender: ColumnCard): number {
  return Math.max(1, Math.ceil(attacker.atk * getTypeMultiplier(attacker.type, defender.type)));
}

/** Más alto = el rival mata antes de lo que muere. */
function matchupScore(self: ColumnCard, foe: ColumnCard): number {
  const dealt = strikeDamage(self, foe);
  const taken = strikeDamage(foe, self);
  return dealt / Math.max(1, foe.hp) - taken / Math.max(1, self.hp);
}

/**
 * Ordena la columna para enfrentar al oponente.
 * Primero cubre las amenazas más grandes que puede tener enfrente.
 * Las cartas que sobran quedan al final.
 */
export function orderColumnAgainstOpponent<T extends ColumnCard>(
  column: readonly T[],
  opponent: readonly T[],
): T[] {
  if (column.length <= 1 || opponent.length === 0) return [...column];
  const rows = Math.min(column.length, opponent.length);
  const remaining = [...column];
  const assignment: Array<T | undefined> = Array.from({ length: rows });
  const threats = Array.from({ length: rows }, (_, i) => i).sort(
    (a, b) => opponent[b].atk * opponent[b].hp - opponent[a].atk * opponent[a].hp,
  );
  for (const row of threats) {
    let bestAt = 0;
    let bestScore = -Infinity;
    for (let i = 0; i < remaining.length; i++) {
      const score = matchupScore(remaining[i], opponent[row]);
      if (score > bestScore) {
        bestScore = score;
        bestAt = i;
      }
    }
    assignment[row] = remaining.splice(bestAt, 1)[0];
  }
  return [...assignment.filter((card): card is T => card != null), ...remaining];
}

/** Siguiente fila, desde `start`, con al menos una carta viva. */
export function firstLivingRow(
  player: readonly RowFighter[],
  rival: readonly RowFighter[],
  start: number,
): number | null {
  const rows = Math.max(player.length, rival.length);
  if (rows === 0) return null;
  const origin = ((Math.floor(start) % rows) + rows) % rows;
  for (let n = 0; n < rows; n++) {
    const i = (origin + n) % rows;
    const alive = (card: RowFighter | undefined) => !!card && (card.currentHp ?? 0) > 0;
    if (alive(player[i]) || alive(rival[i])) return i;
  }
  return null;
}

export function applySimultaneousExchange(
  p: StrikeParticipant,
  r: StrikeParticipant,
  opts?: { rng?: () => number },
): SimultaneousExchangeResult {
  const rng = opts?.rng ?? Math.random;
  let p0 = p.currentHp!;
  let r0 = r.currentHp!;
  if (p0 < 0) p0 = 0;
  if (r0 < 0) r0 = 0;

  const cP1 = makeRuntimeClone(p, p0);
  const cR1 = makeRuntimeClone(r, r0);
  const detailPtoR: StrikeDetail = { lines: [] };
  const res1 = resolveStrike(cP1, cR1, { useCurrentHp: true, rng, detail: detailPtoR });
  const dmgPtoR = res1.damage;
  const eff1 = res1.eff;

  const cP2 = makeRuntimeClone(p, p0);
  const cR2 = makeRuntimeClone(r, r0);
  const detailRtoP: StrikeDetail = { lines: [] };
  const res2 = resolveStrike(cR2, cP2, { useCurrentHp: true, rng, detail: detailRtoP });
  const dmgRtoP = res2.damage;
  const eff2 = res2.eff;

  p.currentHp = cP2.currentHp!;
  r.currentHp = cR1.currentHp!;

  return {
    damageToRival: dmgPtoR,
    damageToPlayer: dmgRtoP,
    effPlayerAttack: eff1,
    effRivalAttack: eff2,
    detailPtoR,
    detailRtoP,
  };
}

/** PV que “cura” el atacante en el golpe — sin habilidades siempre 0. */
export function sumAttackerHealFromStrikeDetail(_detail: StrikeDetail): number {
  return 0;
}

function copyCard(c: Card): StrikeParticipant {
  return {
    id: c.id,
    name: c.name,
    type: c.type,
    atk: c.atk,
    hp: c.hp,
    maxHp: c.hp,
    currentHp: c.hp,
    level: c.level,
    art: c.art,
  };
}

export function pickFirstStriker(a: StrikeParticipant, b: StrikeParticipant): 'a' | 'b' {
  if (a.atk !== b.atk) return a.atk > b.atk ? 'a' : 'b';
  if (a.hp !== b.hp) return a.hp > b.hp ? 'a' : 'b';
  return a.id < b.id ? 'a' : 'b';
}

export function fight(
  cardA: Card,
  cardB: Card,
  opts?: { rng?: () => number },
): {
  winner: 'a' | 'b' | null;
  draw: boolean;
  aHp: number;
  bHp: number;
  log: { attacker: string; damage: number; eff: string }[];
} {
  const rng = opts?.rng ?? Math.random;
  const A = copyCard(cardA);
  const B = copyCard(cardB);
  const first = pickFirstStriker(A, B);
  let striker = first === 'a' ? 0 : 1;
  const log: { attacker: string; damage: number; eff: string }[] = [];
  while (A.hp > 0 && B.hp > 0) {
    const at = striker === 0 ? A : B;
    const df = striker === 0 ? B : A;
    const res = resolveStrike(at, df, { rng, useCurrentHp: false, detail: null });
    log.push({ attacker: at.id, damage: res.damage, eff: res.eff.label });
    if (A.hp <= 0 && B.hp <= 0) {
      return { winner: null, draw: true, aHp: A.hp, bHp: B.hp, log };
    }
    if (A.hp <= 0) return { winner: 'b', draw: false, aHp: 0, bHp: B.hp, log };
    if (B.hp <= 0) return { winner: 'a', draw: false, aHp: A.hp, bHp: 0, log };
    striker = 1 - striker;
  }
  if (A.hp <= 0 && B.hp <= 0) return { winner: null, draw: true, aHp: 0, bHp: 0, log };
  if (A.hp > 0) return { winner: 'a', draw: false, aHp: A.hp, bHp: B.hp, log };
  return { winner: 'b', draw: false, aHp: A.hp, bHp: B.hp, log };
}

export function fightLine(
  teamA: Card[],
  teamB: Card[],
  opts?: { rng?: () => number },
): {
  winner: 'A' | 'B' | null;
  lineA: StrikeParticipant[];
  lineB: StrikeParticipant[];
  log: ReturnType<typeof fight>[];
} {
  const a = teamA.map(copyCard);
  const b = teamB.map(copyCard);
  const log: ReturnType<typeof fight>[] = [];
  const rng = opts?.rng ?? Math.random;
  while (a.length && b.length) {
    const r = fight(a[0] as Card, b[0] as Card, { rng });
    log.push(r);
    if (r.draw) {
      a.shift();
      b.shift();
    } else if (r.winner === 'a') {
      b.shift();
    } else {
      a.shift();
    }
  }
  if (a.length) return { winner: 'A', lineA: a, lineB: b, log };
  if (b.length) return { winner: 'B', lineA: a, lineB: b, log };
  return { winner: null, lineA: a, lineB: b, log };
}
