import {
  applySimultaneousExchange,
  firstLivingRow,
  nearestLivingIndex,
  orderColumnAgainstOpponent,
  resolveStrike,
} from './combat.engine';
import type { StrikeParticipant } from './combat.engine';

describe('combat.engine (sin habilidades)', () => {
  it('resolveStrike aplica multiplicador de tipo y baja PV', () => {
    const atk: StrikeParticipant = {
      id: 'a',
      name: 'A',
      type: 'fire',
      atk: 4,
      hp: 5,
      level: 1,
      art: 'x',
    };
    const def: StrikeParticipant = {
      id: 'b',
      name: 'B',
      type: 'nature',
      atk: 2,
      hp: 8,
      level: 1,
      art: 'y',
    };
    const r = resolveStrike(atk, def, { useCurrentHp: false, detail: null });
    expect(r.damage).toBe(5);
    expect(def.hp).toBe(3);
  });

  it('applySimultaneousExchange resuelve ambos golpes', () => {
    const p: StrikeParticipant = {
      id: 'p',
      name: 'P',
      type: 'water',
      atk: 3,
      hp: 10,
      currentHp: 10,
      level: 1,
      art: 'a',
    };
    const r: StrikeParticipant = {
      id: 'r',
      name: 'R',
      type: 'fire',
      atk: 2,
      hp: 8,
      currentHp: 8,
      level: 1,
      art: 'b',
    };
    const ex = applySimultaneousExchange(p, r, { rng: () => 0.5 });
    expect(ex.damageToRival).toBeGreaterThan(0);
    expect(ex.damageToPlayer).toBeGreaterThan(0);
  });

  it('nearestLivingIndex elige la viva más cercana y desempata al azar', () => {
    const deck = [{ currentHp: 0 }, { currentHp: 4 }, { currentHp: 0 }, { currentHp: 3 }];
    expect(nearestLivingIndex(deck, 2, () => 0)).toBe(1);
    expect(nearestLivingIndex(deck, 0, () => 0)).toBe(1);
    const tied = [{ currentHp: 2 }, { currentHp: 0 }, { currentHp: 2 }];
    expect(nearestLivingIndex(tied, 1, () => 0)).toBe(0);
    expect(nearestLivingIndex(tied, 1, () => 0.99)).toBe(2);
    expect(nearestLivingIndex([{ currentHp: 0 }], 0, () => 0)).toBeNull();
  });

  it('firstLivingRow salta filas vacías y vuelve arriba', () => {
    const player = [{ currentHp: 0 }, { currentHp: 5 }, { currentHp: 0 }];
    const rival = [{ currentHp: 0 }, { currentHp: 0 }, { currentHp: 4 }];
    expect(firstLivingRow(player, rival, 0)).toBe(1);
    expect(firstLivingRow(player, rival, 2)).toBe(2);
    expect(firstLivingRow(player, rival, 3)).toBe(1);
    expect(firstLivingRow([{ currentHp: 0 }], [{ currentHp: 0 }], 0)).toBeNull();
  });

  it('orderColumnAgainstOpponent pone el tipo fuerte delante de la amenaza', () => {
    const player = [
      { atk: 10, hp: 10, type: 'nature', id: 'bear' },
      { atk: 2, hp: 4, type: 'water', id: 'fish' },
    ];
    const rival = [
      { atk: 6, hp: 8, type: 'metal', id: 'golem' },
      { atk: 6, hp: 8, type: 'fire', id: 'imp' },
    ];
    const ordered = orderColumnAgainstOpponent(rival, player);
    expect(ordered.map((c) => c.id)).toEqual(['imp', 'golem']);
  });
});
