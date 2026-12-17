import type { BattleCard } from './battle-card.model';
import type { Card } from './card.model';
import type { PersistedDeckSlot, DeckSlot } from './deck-slot.model';
import type { SimultaneousExchangeResult, TypeEffLabel } from './combat-detail.model';

/** Una casilla fija de la tienda (puede repetir id con otras casillas; al elegir queda vacía). */
export interface ShopOfferSlot {
  slotUid: string;
  card: Card | null;
}

export type BattleWinner = 'player' | 'rival' | 'draw';

/** Dificultad del rival en la partida (tirada al abrir selección; presupuesto vs. jugador). */
export type RivalDifficultyTier = 'easy' | 'normal' | 'hard';

export type CombatLogViewMode = 'float' | 'min' | 'modal';

/** Entrada del registro de combate estructurado (sustituye HTML acumulado). */
export type CombatLogEntry =
  | { kind: 'html'; html: string }
  | { kind: 'round'; round: number; exchange: SimultaneousExchangeResult };

export interface GameState {
  /** Huecos del mazo en pantalla de selección. */
  deckSlots: DeckSlot[];
  playerDeck: BattleCard[];
  rivalDeck: BattleCard[];
  battleIdx: { p: number; r: number };
  /** Fila que se enfrenta en este turno. 0 es la de arriba. */
  fightRow: number;
  round: number;
  speed: number;
  auto: boolean;
  paused: boolean;
  running: boolean;
  endedReason: BattleWinner | null;
  log: string[];

  /** Victorias de partida (duelo) del jugador en la serie actual. */
  seriesWinsP: number;
  /** Ya no elimina la serie. Se conserva para sesiones antiguas. */
  seriesWinsR: number;
  /** Partidas avanzadas de la serie. Solo una victoria suma. */
  gamesInSeries: number;

  coinsForPlayer: number;
  coinsForRival: number;
  playerCoinsStart: number;
  rivalCoinsStart: number;
  /** Tirada de dificultad rival al abrir esta selección (afecta presupuesto tienda simulado vs. jugador). */
  rivalDifficultyThisPartida: RivalDifficultyTier | null;
  spentP: number;
  spentR: number;

  playerTrophy: number;
  rivalTrophy: number;

  /** Mazo guardado al iniciar la última partida (reconstruye huecos al volver a selección). */
  lastPartidaDeckSlots: PersistedDeckSlot[];
  /**
   * Mazo del rival de la batalla actual, en el orden en que pelea.
   * Si el jugador no avanza, la revancha usa esta lista tal cual.
   */
  lockedRivalDeck: PersistedDeckSlot[];
  /** Victorias de la serie, en orden. Una derrota o un empate no se anotan. */
  seriesPartidaOutcomes: BattleWinner[];

  combatCardZoom: 1 | 2 | 3;
  combatLogView: CombatLogViewMode;

  combatLogEntries: CombatLogEntry[];
  lastCombatEventLogSnapshot: string;

  /** Casillas fijas de la tienda (longitud constante); `card: null` = hueco ya elegido o sin rellenar. */
  shopOfferSlots: ShopOfferSlot[];
  shopRefreshCoinsSpent: number;
  /** Número de partida de la serie usado para el rango de niveles de la tienda (≈ `gamesInSeries + 1` al abrir selección). */
  shopAsaltoForNextSelect: number;

  /** UI de batalla: fase de animación del asalto actual. */
  battleUi: BattleUiPhase;
}

export interface BattleUiPhase {
  playerAttacking: boolean;
  rivalAttacking: boolean;
  playerTakingHit: boolean;
  rivalTakingHit: boolean;
  /** Quién golpea y quién recibe en este turno. Null si ese bando no participa. */
  playerStrikeUid: string | null;
  rivalStrikeUid: string | null;
  playerHitUid: string | null;
  rivalHitUid: string | null;
  playerDamagePopup: { dmg: number; label: TypeEffLabel } | null;
  rivalDamagePopup: { dmg: number; label: TypeEffLabel } | null;
  /** Carta que sigue mostrando el número, aunque el asalto ya haya seguido. */
  playerPopupUid: string | null;
  rivalPopupUid: string | null;
  /** Cambia solo cuando hay un golpe nuevo. El clonado del estado no lo incrementa. */
  hitPopupSerial: number;
  /** Curación del jugador / rival en el asalto (robo vida, habilidad heal), mismo instante que el golpe. */
  playerHealPopup: number | null;
  rivalHealPopup: number | null;
  /** Durante colapso post-K.O. (una o dos cartas en doble K.O.). */
  fainting: { side: 'player' | 'rival'; uid: string }[];
  /** UIDs retirados de la arena tras completar la animación de muerte. */
  removedFromArenaUids: string[];
}

/** Resultado al cerrar partida (pantalla resultado). */
export interface BattleResultSnapshot {
  winner: BattleWinner;
  gloryGainedP: number;
  gloryGainedR: number;
  seriesOver: boolean;
  /** Coste de refresco de tienda usado en la economía de esta partida (= SHOP_REFRESH_COST). */
  economyRefreshCostRef: number;
  survivorsP: number;
  deckLenP: number;
  totalDmgDealt: number;
  totalDmgTaken: number;
  emoji: string;
  title: string;
  subtitle: string;
  seriesNote: string;
  statsRows: { label: string; value: string }[];
}
