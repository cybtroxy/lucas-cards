import { Injectable, inject, signal } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import type { BattleCard } from '../models/battle-card.model';
import type { Card } from '../models/card.model';
import type {
  BattleResultSnapshot,
  BattleWinner,
  CombatLogEntry,
  CombatLogViewMode,
  GameState,
} from '../models/game-state.model';
import type { DeckSlot, PersistedDeckSlot } from '../models/deck-slot.model';
import {
  isEmptyDeckSlot,
  isFilledDeckSlot,
  newDeckSlotUid,
  persistedSlotsToDeckSlots,
} from '../models/deck-slot.model';
import { CardsCatalogService } from './cards-catalog.service';
import { I18nService } from './i18n.service';
import { SoundCue, SoundService } from './sound.service';
import { UserPreferencesService } from './user-preferences.service';
import type { StrikeParticipant } from '../engine/combat.engine';
import {
  applySimultaneousExchange,
  firstLivingRow,
  nearestLivingIndex,
  orderColumnAgainstOpponent,
  sumAttackerHealFromStrikeDetail,
} from '../engine/combat.engine';
import {
  applyCoinsAfterGame,
  awardGloryAfterPartida,
  coinsRefundWhenRemovingDeckSlot,
  DEFAULT_COMBAT_ZOOM,
  ensureMinCoins,
  fillShopOffers,
  MAX_COPIES_PER_DECK_SLOT_STACK,
  MAX_DUEL_ASALTOS,
  INITIAL_PLAYER_COINS,
  MIN_BASE_COINS_PER_PARTIDA,
  MIN_DECK,
  maxSelectableSlotsForPartida,
  rivalShopBudgetForPartida,
  SHOP_REFRESH_COST,
  stackStatsFromCopies,
  SERIES_PARTIDA_WINS_TO_CLINCH,
} from '../engine/game-rules';
import { simulateRivalDeckSelection } from '../engine/rival-deck-selection';
import { nowMs } from '../engine/game-utils';
import { combatLogEntriesToHtml, formatCombatFaintLine } from '../engine/combat-log.format';

function createBattleUi(): GameState['battleUi'] {
  return {
    playerAttacking: false,
    rivalAttacking: false,
    playerTakingHit: false,
    rivalTakingHit: false,
    playerDamagePopup: null,
    rivalDamagePopup: null,
    playerHealPopup: null,
    rivalHealPopup: null,
    playerPopupUid: null,
    rivalPopupUid: null,
    hitPopupSerial: 0,
    playerStrikeUid: null,
    rivalStrikeUid: null,
    playerHitUid: null,
    rivalHitUid: null,
    fainting: [],
    removedFromArenaUids: [],
  };
}

const GAME_SESSION_KEY = 'lucas-cards.game-session';

/** Carta en pelea, sin el arte: al volver se rellena desde el catálogo. */
interface PersistedBattleCard {
  id: string;
  uid: string;
  currentHp: number;
  alive: boolean;
  hp: number;
  atk: number;
  stackCopies?: number;
  stackStars?: 0 | 1 | 2 | 3;
  catalogHp?: number;
  catalogAtk?: number;
}

/** Pelea en curso. Si no hay pelea, queda en null y un refresh no revive un combate ya cerrado. */
interface PersistedBattle {
  playerDeck: PersistedBattleCard[];
  rivalDeck: PersistedBattleCard[];
  battleIdx: { p: number; r: number };
  fightRow?: number;
  round: number;
  speed: number;
  auto: boolean;
  paused: boolean;
  running: true;
  combatCardZoom: 1 | 2 | 3;
  combatLogView: CombatLogViewMode;
  combatLogEntries: CombatLogEntry[];
  log: string[];
  removedFromArenaUids: string[];
}

/** Lo que sobrevive a un refresh: mazo, tienda, serie y, si sigue en curso, la pelea. */
interface GameSessionSnapshot {
  v: 1;
  deckSlots: DeckSlot[];
  shopOfferSlots: { slotUid: string; cardId: string | null }[];
  shopRefreshCoinsSpent: number;
  shopAsaltoForNextSelect: number;
  coinsForPlayer: number;
  coinsForRival: number;
  playerCoinsStart: number;
  rivalCoinsStart: number;
  rivalDifficultyThisPartida: GameState['rivalDifficultyThisPartida'];
  seriesWinsP: number;
  seriesWinsR: number;
  gamesInSeries: number;
  lastPartidaDeckSlots: PersistedDeckSlot[];
  lockedRivalDeck: PersistedDeckSlot[];
  seriesPartidaOutcomes: BattleWinner[];
  playerTrophy: number;
  rivalTrophy: number;
  spentP: number;
  spentR: number;
  battle: PersistedBattle | null;
  lastResult: BattleResultSnapshot | null;
}

function createInitialState(): GameState {
  return {
    deckSlots: [],
    playerDeck: [],
    rivalDeck: [],
    battleIdx: { p: 0, r: 0 },
    fightRow: 0,
    round: 1,
    speed: 2,
    auto: false,
    paused: false,
    running: false,
    endedReason: null,
    log: [],
    seriesWinsP: 0,
    seriesWinsR: 0,
    gamesInSeries: 0,
    coinsForPlayer: INITIAL_PLAYER_COINS,
    coinsForRival: INITIAL_PLAYER_COINS,
    playerCoinsStart: INITIAL_PLAYER_COINS,
    rivalCoinsStart: INITIAL_PLAYER_COINS,
    rivalDifficultyThisPartida: null,
    spentP: 0,
    spentR: 0,
    playerTrophy: 0,
    rivalTrophy: 0,
    lastPartidaDeckSlots: [],
    lockedRivalDeck: [],
    seriesPartidaOutcomes: [],
    combatCardZoom: DEFAULT_COMBAT_ZOOM,
    combatLogView: 'min',
    combatLogEntries: [],
    lastCombatEventLogSnapshot: '',
    shopOfferSlots: [],
    shopRefreshCoinsSpent: 0,
    shopAsaltoForNextSelect: 1,
    battleUi: createBattleUi(),
  };
}

function readGameSession(): string | null {
  try {
    return sessionStorage.getItem(GAME_SESSION_KEY);
  } catch {
    return null;
  }
}

function writeGameSession(raw: string): void {
  try {
    sessionStorage.setItem(GAME_SESSION_KEY, raw);
  } catch {
    /* sesión no disponible (modo privado, cuota) */
  }
}

function sessionNum(value: unknown, fallback: number): number {
  return typeof value === 'number' && Number.isFinite(value) ? value : fallback;
}

function sessionPersistedSlots(value: unknown): PersistedDeckSlot[] {
  if (!Array.isArray(value)) return [];
  return value.filter(
    (slot): slot is PersistedDeckSlot =>
      !!slot &&
      typeof slot === 'object' &&
      typeof (slot as PersistedDeckSlot).id === 'string' &&
      Number.isFinite((slot as PersistedDeckSlot).copies) &&
      (slot as PersistedDeckSlot).copies >= 1,
  );
}

function isDeckSlot(value: unknown): value is DeckSlot {
  if (!value || typeof value !== 'object') return false;
  const slot = value as DeckSlot;
  if (typeof slot.uid !== 'string' || !slot.uid) return false;
  if (isEmptyDeckSlot(slot)) return true;
  return typeof slot.id === 'string' && Number.isFinite(slot.copies) && slot.copies >= 1;
}

function persistBattleCard(card: BattleCard): PersistedBattleCard {
  return {
    id: card.id,
    uid: card.uid,
    currentHp: card.currentHp,
    alive: card.alive,
    hp: card.hp,
    atk: card.atk,
    stackCopies: card.stackCopies,
    stackStars: card.stackStars,
    catalogHp: card.catalogHp,
    catalogAtk: card.catalogAtk,
  };
}

function sessionStars(value: unknown): 0 | 1 | 2 | 3 {
  return value === 1 || value === 2 || value === 3 ? value : 0;
}

function reviveBattleCard(value: unknown, findById: (id: string) => Card | undefined): BattleCard | null {
  if (!value || typeof value !== 'object') return null;
  const raw = value as PersistedBattleCard;
  if (typeof raw.id !== 'string' || typeof raw.uid !== 'string' || !raw.uid) return null;
  const base = findById(raw.id);
  if (!base) return null;
  const hp = Math.max(1, sessionNum(raw.hp, base.hp));
  const atk = Math.max(1, sessionNum(raw.atk, base.atk));
  const currentHp = Math.max(0, sessionNum(raw.currentHp, hp));
  return {
    ...base,
    hp,
    atk,
    currentHp,
    alive: raw.alive !== false && currentHp > 0,
    uid: raw.uid,
    stackCopies: sessionNum(raw.stackCopies, 1),
    stackStars: sessionStars(raw.stackStars),
    catalogHp: sessionNum(raw.catalogHp, base.hp),
    catalogAtk: sessionNum(raw.catalogAtk, base.atk),
  };
}

function reviveBattleDeck(value: unknown, findById: (id: string) => Card | undefined): BattleCard[] {
  if (!Array.isArray(value)) return [];
  return value
    .map((item) => reviveBattleCard(item, findById))
    .filter((card): card is BattleCard => card != null);
}

/** Si el refresh cortó la animación de K.O., el índice sigue en la carta ya muerta. */
function indexOfLivingFighter(deck: BattleCard[], idx: unknown): number {
  let i = Math.max(0, Math.floor(sessionNum(idx, 0)));
  while (i < deck.length && deck[i].currentHp <= 0) i += 1;
  return i;
}

function sessionLogEntries(value: unknown): CombatLogEntry[] {
  if (!Array.isArray(value)) return [];
  const out: CombatLogEntry[] = [];
  for (const item of value) {
    if (!item || typeof item !== 'object') continue;
    const entry = item as CombatLogEntry;
    if (entry.kind === 'html' && typeof entry.html === 'string') {
      out.push({ kind: 'html', html: entry.html });
    } else if (
      entry.kind === 'round' &&
      typeof entry.round === 'number' &&
      entry.exchange &&
      typeof entry.exchange === 'object'
    ) {
      out.push({ kind: 'round', round: entry.round, exchange: entry.exchange });
    }
  }
  return out;
}

function sessionResult(value: unknown): BattleResultSnapshot | null {
  if (!value || typeof value !== 'object') return null;
  const result = value as BattleResultSnapshot;
  if (result.winner !== 'player' && result.winner !== 'rival' && result.winner !== 'draw') return null;
  if (typeof result.title !== 'string' || !Array.isArray(result.statsRows)) return null;
  return result;
}

function battleSpeed(value: unknown, paused: boolean): number {
  if (paused) return 0;
  if (value === 1 || value === 2 || value === 3 || value === 5 || value === 10) return value;
  return 2;
}

function battleSnapshot(g: GameState): PersistedBattle | null {
  if (!g.running || g.playerDeck.length < MIN_DECK || g.rivalDeck.length < MIN_DECK) return null;
  return {
    playerDeck: g.playerDeck.map(persistBattleCard),
    rivalDeck: g.rivalDeck.map(persistBattleCard),
    battleIdx: { p: g.battleIdx.p, r: g.battleIdx.r },
    fightRow: g.fightRow,
    round: g.round,
    speed: g.speed,
    auto: g.auto,
    paused: g.paused,
    running: true,
    combatCardZoom: g.combatCardZoom,
    combatLogView: g.combatLogView,
    combatLogEntries: g.combatLogEntries,
    log: g.log,
    removedFromArenaUids: g.battleUi.removedFromArenaUids,
  };
}

function snapshotFromState(g: GameState): GameSessionSnapshot {
  return {
    v: 1,
    deckSlots: g.deckSlots,
    shopOfferSlots: g.shopOfferSlots.map((slot) => ({
      slotUid: slot.slotUid,
      cardId: slot.card?.id ?? null,
    })),
    shopRefreshCoinsSpent: g.shopRefreshCoinsSpent,
    shopAsaltoForNextSelect: g.shopAsaltoForNextSelect,
    coinsForPlayer: g.coinsForPlayer,
    coinsForRival: g.coinsForRival,
    playerCoinsStart: g.playerCoinsStart,
    rivalCoinsStart: g.rivalCoinsStart,
    rivalDifficultyThisPartida: g.rivalDifficultyThisPartida,
    seriesWinsP: g.seriesWinsP,
    seriesWinsR: g.seriesWinsR,
    gamesInSeries: g.gamesInSeries,
    lastPartidaDeckSlots: g.lastPartidaDeckSlots,
    lockedRivalDeck: g.lockedRivalDeck,
    seriesPartidaOutcomes: g.seriesPartidaOutcomes,
    playerTrophy: g.playerTrophy,
    rivalTrophy: g.rivalTrophy,
    spentP: g.spentP,
    spentR: g.spentR,
    battle: battleSnapshot(g),
    lastResult: null,
  };
}

@Injectable({ providedIn: 'root' })
export class GameStateService {
  private readonly router = inject(Router);
  private readonly catalog = inject(CardsCatalogService);
  private readonly i18n = inject(I18nService);
  private readonly sound = inject(SoundService);
  private readonly userPrefs = inject(UserPreferencesService);

  /** La pelea guardada sigue en curso: la pantalla de batalla vuelve a arrancar el bucle. */
  private pendingBattleResume = false;
  private battleLoopStarted = false;
  /** Sube en cada golpe para que un número viejo no borre el siguiente. */
  private hitPopupEpoch = 0;
  private restoredLastResult: BattleResultSnapshot | null = null;

  /** Estado único del juego (signal + observable equivalente a BehaviorSubject). */
  private readonly _game = signal<GameState>(this.restoreSession());
  readonly game = this._game.asReadonly();
  /** @deprecated Preferir `game()`; se expone para integraciones RxJS. */
  readonly state$ = toObservable(this._game);

  readonly lastResult = signal<BattleResultSnapshot | null>(this.restoredLastResult);

  private myCardsDeckDndT = 0;

  private setGame(updater: (g: GameState) => void): void {
    const g = structuredClone(this._game()) as GameState;
    updater(g);
    this._game.set(g);
    this.persistSession(g);
  }

  initSeries(): void {
    const next = createInitialState();
    this._game.set(next);
    this.lastResult.set(null);
    this.pendingBattleResume = false;
    this.battleLoopStarted = false;
    this.persistSession(next);
  }

  /** La pantalla de batalla llama esto al abrirse. Solo reanuda una pelea recuperada de la sesión. */
  ensureBattleLoop(): void {
    if (!this.pendingBattleResume || this.battleLoopStarted || !this._game().running) return;
    this.pendingBattleResume = false;
    this.battleLoopStarted = true;
    setTimeout(() => {
      if (this._game().running) void this.runTurnLoop();
    }, 400);
  }

  /** Recupera mazo, tienda, serie y la pelea en curso tras un refresh. */
  private restoreSession(): GameState {
    const raw = readGameSession();
    if (!raw) return createInitialState();
    try {
      const saved = JSON.parse(raw) as Partial<GameSessionSnapshot>;
      if (saved.v !== 1 || !Array.isArray(saved.deckSlots) || !Array.isArray(saved.shopOfferSlots)) {
        return createInitialState();
      }
      const base = createInitialState();
      base.deckSlots = saved.deckSlots.filter(isDeckSlot);
      base.shopOfferSlots = saved.shopOfferSlots
        .filter((slot) => slot && typeof slot.slotUid === 'string' && slot.slotUid)
        .map((slot) => {
          const found = slot.cardId ? this.catalog.findById(slot.cardId) : undefined;
          return { slotUid: slot.slotUid, card: found ? { ...found } : null };
        });
      base.shopRefreshCoinsSpent = sessionNum(saved.shopRefreshCoinsSpent, 0);
      base.shopAsaltoForNextSelect = sessionNum(saved.shopAsaltoForNextSelect, 1);
      base.coinsForPlayer = sessionNum(saved.coinsForPlayer, INITIAL_PLAYER_COINS);
      base.coinsForRival = sessionNum(saved.coinsForRival, INITIAL_PLAYER_COINS);
      base.playerCoinsStart = sessionNum(saved.playerCoinsStart, base.coinsForPlayer);
      base.rivalCoinsStart = sessionNum(saved.rivalCoinsStart, base.coinsForRival);
      base.rivalDifficultyThisPartida =
        saved.rivalDifficultyThisPartida === 'easy' ||
        saved.rivalDifficultyThisPartida === 'normal' ||
        saved.rivalDifficultyThisPartida === 'hard'
          ? saved.rivalDifficultyThisPartida
          : null;
      base.seriesWinsP = sessionNum(saved.seriesWinsP, 0);
      base.seriesWinsR = sessionNum(saved.seriesWinsR, 0);
      base.gamesInSeries = sessionNum(saved.gamesInSeries, 0);
      base.lastPartidaDeckSlots = sessionPersistedSlots(saved.lastPartidaDeckSlots);
      base.lockedRivalDeck = sessionPersistedSlots(saved.lockedRivalDeck);
      base.seriesPartidaOutcomes = Array.isArray(saved.seriesPartidaOutcomes)
        ? saved.seriesPartidaOutcomes.filter(
            (outcome): outcome is BattleWinner =>
              outcome === 'player' || outcome === 'rival' || outcome === 'draw',
          )
        : [];
      base.playerTrophy = sessionNum(saved.playerTrophy, 0);
      base.rivalTrophy = sessionNum(saved.rivalTrophy, 0);
      base.spentP = sessionNum(saved.spentP, 0);
      base.spentR = sessionNum(saved.spentR, 0);
      this.restoredLastResult = sessionResult(saved.lastResult);
      this.restoreBattle(base, saved.battle);
      return base;
    } catch {
      return createInitialState();
    }
  }

  private restoreBattle(base: GameState, saved: PersistedBattle | null | undefined): void {
    if (!saved || saved.running !== true) return;
    const findById = (id: string) => this.catalog.findById(id);
    const playerDeck = reviveBattleDeck(saved.playerDeck, findById);
    const rivalDeck = reviveBattleDeck(saved.rivalDeck, findById);
    if (playerDeck.length < MIN_DECK || rivalDeck.length < MIN_DECK) return;
    const paused = saved.paused === true;
    base.playerDeck = playerDeck;
    base.rivalDeck = rivalDeck;
    base.battleIdx = {
      p: indexOfLivingFighter(playerDeck, saved.battleIdx?.p),
      r: indexOfLivingFighter(rivalDeck, saved.battleIdx?.r),
    };
    const rows = Math.max(playerDeck.length, rivalDeck.length, 1);
    const savedRow = sessionNum(saved.fightRow, sessionNum(saved.battleIdx?.p, 0));
    base.fightRow = Math.min(rows - 1, Math.max(0, Math.floor(savedRow)));
    base.round = Math.max(1, Math.floor(sessionNum(saved.round, 1)));
    base.paused = paused;
    base.auto = saved.auto === true;
    base.speed = battleSpeed(saved.speed, paused);
    base.running = true;
    base.endedReason = null;
    base.combatCardZoom = saved.combatCardZoom === 1 || saved.combatCardZoom === 3 ? saved.combatCardZoom : 2;
    base.combatLogView =
      saved.combatLogView === 'float' || saved.combatLogView === 'modal' ? saved.combatLogView : 'min';
    base.combatLogEntries = sessionLogEntries(saved.combatLogEntries);
    base.log = Array.isArray(saved.log) ? saved.log.filter((line) => typeof line === 'string') : [];
    const removed = Array.isArray(saved.removedFromArenaUids)
      ? saved.removedFromArenaUids.filter((uid) => typeof uid === 'string' && uid)
      : [];
    for (const card of [...playerDeck, ...rivalDeck]) {
      if (card.currentHp <= 0 && !removed.includes(card.uid)) removed.push(card.uid);
    }
    base.battleUi = { ...createBattleUi(), removedFromArenaUids: removed };
    this.pendingBattleResume = true;
  }

  private persistSession(g: GameState): void {
    const snap = snapshotFromState(g);
    snap.lastResult = this.lastResult();
    writeGameSession(JSON.stringify(snap));
  }

  /** Entrar a selección desde menú: reinicia serie y abre pool. */
  playFromMenu(): void {
    this.initSeries();
    this.prepareSelectPool();
    void this.router.navigate(['/select']);
  }

  prepareSelectPool(): void {
    this.setGame((g) => {
      g.playerCoinsStart = g.coinsForPlayer;
      const rb = rivalShopBudgetForPartida(g.playerCoinsStart, Math.random);
      g.rivalCoinsStart = rb.budget;
      g.rivalDifficultyThisPartida = rb.tier;
      g.shopRefreshCoinsSpent = 0;
      if (g.lastPartidaDeckSlots.length) {
        g.deckSlots = persistedSlotsToDeckSlots(g.lastPartidaDeckSlots);
      } else {
        g.deckSlots = [];
      }
      const partidaRef = Math.max(1, g.gamesInSeries + 1);
      g.shopAsaltoForNextSelect = partidaRef;
      g.shopOfferSlots = fillShopOffers(this.catalog.cards, partidaRef);
    });
  }

  isCardInCurrentShop(card: Card): boolean {
    return this._game().shopOfferSlots.some((s) => s.card?.id === card.id);
  }

  maxSlotsForCurrentSelect(): number {
    const g = this._game();
    return maxSelectableSlotsForPartida(g.gamesInSeries + 1);
  }

  canAddCard(card: Card): boolean {
    const g = this._game();
    if (!this.isCardInCurrentShop(card)) return false;
    const maxSlots = maxSelectableSlotsForPartida(g.gamesInSeries + 1);
    const canStackOnSlot = g.deckSlots.some(
      (s) =>
        isFilledDeckSlot(s) &&
        s.id === card.id &&
        s.copies < MAX_COPIES_PER_DECK_SLOT_STACK,
    );
    if (canStackOnSlot) return true;
    return g.deckSlots.some(isEmptyDeckSlot) || g.deckSlots.length < maxSlots;
  }

  /** Añade la carta de una casilla concreta de la tienda y deja esa casilla vacía (hueco reservado). */
  addCardFromShopSlot(slotUid: string): void {
    const g0 = this._game();
    const slot0 = g0.shopOfferSlots.find((s) => s.slotUid === slotUid);
    const card = slot0?.card;
    if (!card || !this.canAddCard(card)) return;
    this.setGame((g) => {
      const sl = g.shopOfferSlots.find((s) => s.slotUid === slotUid);
      if (!sl?.card) return;
      const c = sl.card;
      const maxSlots = maxSelectableSlotsForPartida(g.gamesInSeries + 1);
      const mergeIdx = g.deckSlots.findIndex(
        (s) =>
          isFilledDeckSlot(s) &&
          s.id === c.id &&
          s.copies < MAX_COPIES_PER_DECK_SLOT_STACK,
      );
      if (mergeIdx >= 0) {
        sl.card = null;
        g.deckSlots = g.deckSlots.map((s, i) =>
          i === mergeIdx && isFilledDeckSlot(s)
            ? { ...s, copies: s.copies + 1 }
            : s,
        );
      } else {
        const emptyIdx = g.deckSlots.findIndex(isEmptyDeckSlot);
        if (emptyIdx >= 0) {
          sl.card = null;
          const u = g.deckSlots[emptyIdx].uid;
          g.deckSlots = g.deckSlots.map((s, i) =>
            i === emptyIdx ? { uid: u, id: c.id, copies: 1 } : s,
          );
        } else if (g.deckSlots.length < maxSlots) {
          sl.card = null;
          g.deckSlots = [...g.deckSlots, { uid: newDeckSlotUid(), id: c.id, copies: 1 }];
        }
      }
    });
  }

  /** Retira la carta del hueco (todas las copias) y deja el mismo índice como vacío; devuelve monedas según estrellas. */
  removeDeckSlot(slotUid: string): void {
    this.setGame((g) => {
      const idx = g.deckSlots.findIndex((s) => s.uid === slotUid);
      if (idx < 0) return;
      const s = g.deckSlots[idx];
      if (!isFilledDeckSlot(s)) return;
      const refund = coinsRefundWhenRemovingDeckSlot(s.copies);
      g.playerCoinsStart += refund;
      g.deckSlots = g.deckSlots.map((x, i) =>
        i === idx ? { uid: s.uid, empty: true } : x,
      );
    });
  }

  reorderDeck(previousIndex: number, currentIndex: number): void {
    this.setGame((g) => {
      const arr = [...g.deckSlots];
      const [moved] = arr.splice(previousIndex, 1);
      arr.splice(currentIndex, 0, moved);
      g.deckSlots = arr;
    });
  }

  refreshShop(): void {
    const g = this._game();
    const left = g.playerCoinsStart - g.shopRefreshCoinsSpent;
    if (left < SHOP_REFRESH_COST) return;
    this.setGame((s) => {
      s.shopRefreshCoinsSpent += SHOP_REFRESH_COST;
      const p = Math.max(1, s.gamesInSeries + 1);
      s.shopAsaltoForNextSelect = p;
      s.shopOfferSlots = fillShopOffers(this.catalog.cards, p);
    });
  }

  selectShopCoinsLeft(): number {
    const g = this._game();
    return Math.max(0, g.playerCoinsStart - g.shopRefreshCoinsSpent);
  }

  canStartBattle(): boolean {
    const g = this._game();
    const filled = g.deckSlots.filter(isFilledDeckSlot);
    const n = filled.length;
    const maxSlots = maxSelectableSlotsForPartida(g.gamesInSeries + 1);
    return (
      n >= MIN_DECK &&
      n <= maxSlots &&
      g.shopRefreshCoinsSpent <= g.playerCoinsStart &&
      filled.every((s) => s.copies >= 1)
    );
  }

  private instantiate(card: Card): BattleCard {
    return {
      ...card,
      currentHp: card.hp,
      alive: true,
      uid: `${card.id}-${Math.random().toString(36).slice(2, 7)}`,
      catalogHp: card.hp,
      catalogAtk: card.atk,
    };
  }

  private instantiateFromSlot(slot: PersistedDeckSlot): BattleCard {
    const base = this.catalog.findById(slot.id)!;
    const st = stackStatsFromCopies(slot.copies, base.hp, base.atk);
    return {
      ...base,
      hp: st.hp,
      atk: st.atk,
      currentHp: st.hp,
      alive: true,
      uid: `${base.id}-${Math.random().toString(36).slice(2, 7)}`,
      stackCopies: slot.copies,
      stackStars: st.stars,
      catalogHp: base.hp,
      catalogAtk: base.atk,
    };
  }

  startBattle(): void {
    if (!this.canStartBattle()) return;
    this.setGame((g) => {
      g.playerCoinsStart = Math.max(0, g.playerCoinsStart - g.shopRefreshCoinsSpent);
      g.shopRefreshCoinsSpent = 0;
      g.spentP = 0;
      const filledSlots = g.deckSlots.filter(isFilledDeckSlot);
      g.lastPartidaDeckSlots = filledSlots.map(({ id, copies }) => ({ id, copies }));
      g.playerDeck = filledSlots.map((slot) => this.instantiateFromSlot(slot));
      const locked = g.lockedRivalDeck.filter((slot) => slot.copies >= 1);
      if (locked.length >= MIN_DECK) {
        g.rivalDeck = locked.map((slot) => this.instantiateFromSlot(slot));
      } else {
        const partidaN = Math.max(1, g.gamesInSeries + 1);
        const rivalSel = simulateRivalDeckSelection({
          rivalCoinBudget: g.rivalCoinsStart,
          partidaNumber: partidaN,
          catalog: this.catalog.cards,
          rng: Math.random,
        });
        g.rivalDeck = orderColumnAgainstOpponent(
          rivalSel.deckSlots.map((slot) => this.instantiateFromSlot(slot)),
          g.playerDeck,
        );
        g.lockedRivalDeck = g.rivalDeck.map((card) => ({
          id: card.id,
          copies: Math.max(1, card.stackCopies ?? 1),
        }));
      }
      g.spentR = g.rivalDeck.reduce((s, c) => s + (Number(c.level) || 0), 0);
      g.battleIdx = { p: 0, r: 0 };
      g.fightRow = 0;
      g.round = 1;
      g.endedReason = null;
      g.log = [];
      g.paused = false;
      g.running = true;
      g.combatLogEntries = [];
      g.battleUi = createBattleUi();
      g.combatLogView = 'min';
      const bui = this.userPrefs.battleUi();
      g.combatCardZoom = bui.combatZoom;
      g.auto = false;
      g.speed = bui.battleSpeed;
      g.paused = false;
      const isEn = this.i18n.isEn();
      g.combatLogEntries.push({
        kind: 'html',
        html: `<p class="ce-note">${isEn ? '— Match start. Simultaneous rounds. —' : '— Inicio. Asaltos simultáneos. —'}</p>`,
      });
      g.log.push(
        'La partida comienza. <strong>Asaltos simultáneos</strong> — ambas cartas atacan a la vez; puede haber doble K.O.',
      );
    });
    this.pendingBattleResume = false;
    this.battleLoopStarted = true;
    void this.router.navigate(['/battle']);
    setTimeout(() => void this.runTurnLoop(), 900);
  }

  /** ×1 / ×2 / ×3 / ×5: desactiva AUTO. */
  setSpeed(s: number, persist: boolean = true): void {
    this.setGame((g) => {
      if (s !== 0) g.auto = false;
      g.speed = s;
      g.paused = s === 0;
    });
    if (persist && (s === 1 || s === 2 || s === 3 || s === 5)) {
      this.userPrefs.patchBattleUi({ battleSpeed: s as 1 | 2 | 3 | 5, battleAuto: false });
    }
  }

  togglePause(): void {
    if (this._game().paused) {
      const wasAuto = this._game().auto;
      const manualSpeed = this.userPrefs.battleUi().battleSpeed;
      this.setGame((s) => {
        s.paused = false;
        s.speed = wasAuto ? 10 : manualSpeed;
      });
    } else {
      this.setGame((s) => {
        s.paused = true;
        s.speed = 0;
      });
    }
  }

  toggleAuto(): void {
    this.setGame((g) => {
      g.auto = !g.auto;
      if (g.auto) {
        g.speed = 3;
        g.paused = false;
      } else {
        g.speed = this.userPrefs.battleUi().battleSpeed;
      }
    });
    const g = this._game();
    this.userPrefs.patchBattleUi({
      battleAuto: g.auto,
      battleSpeed: g.auto ? 3 : (g.speed as 1 | 2 | 3 | 5),
    });
  }

  setCombatZoom(level: 1 | 2 | 3, persist: boolean = true): void {
    this.setGame((g) => {
      g.combatCardZoom = level;
    });
    if (persist) {
      this.userPrefs.patchBattleUi({ combatZoom: level });
    }
  }

  setCombatLogView(mode: CombatLogViewMode): void {
    this.setGame((g) => {
      g.combatLogView = mode;
    });
  }

  /** Adelanta el resto de esta partida a ×10. La velocidad guardada sigue siendo la del menú (×2 por defecto). */
  endBattleQuick(): void {
    this.setGame((g) => {
      g.auto = true;
      g.paused = false;
      g.speed = 10;
    });
  }

  private speedToMs(base: number): number {
    const g = this._game();
    if (g.speed === 0) return Infinity;
    return Math.round(base / g.speed);
  }

  private wait(ms: number): Promise<void> {
    return new Promise((res) => setTimeout(res, ms));
  }

  private async pace(baseMs: number): Promise<void> {
    while (this._game().paused && this._game().running) {
      await this.wait(80);
    }
    if (!this._game().running) return;
    await this.wait(this.speedToMs(baseMs));
  }

  /** El número sigue visible (×2 → 1 s, ×10 → 0,2 s) mientras el asalto continúa. */
  private holdHitPopups(): void {
    const epoch = ++this.hitPopupEpoch;
    void this.clearHitPopupsWhenDue(epoch);
  }

  private async clearHitPopupsWhenDue(epoch: number): Promise<void> {
    let left = 2000;
    while (left > 0) {
      if (epoch !== this.hitPopupEpoch) return;
      if (!this._game().running) break;
      if (this._game().paused || this._game().speed <= 0) {
        await this.wait(80);
        continue;
      }
      const speed = this._game().speed;
      await this.wait(40);
      if (epoch !== this.hitPopupEpoch) return;
      left -= 40 * speed;
    }
    if (epoch !== this.hitPopupEpoch) return;
    this.setGame((g) => {
      g.battleUi = {
        ...g.battleUi,
        playerDamagePopup: null,
        rivalDamagePopup: null,
        playerHealPopup: null,
        rivalHealPopup: null,
        playerPopupUid: null,
        rivalPopupUid: null,
      };
    });
  }

  private winnerFromDecks(): BattleWinner | null {
    const g = this._game();
    const playerAlive = g.playerDeck.some((c) => c.currentHp > 0);
    const rivalAlive = g.rivalDeck.some((c) => c.currentHp > 0);
    if (playerAlive && rivalAlive) return null;
    if (!playerAlive && !rivalAlive) return 'draw';
    return playerAlive ? 'player' : 'rival';
  }

  private async runTurnLoop(): Promise<void> {
    while (this._game().running) {
      const early = this.winnerFromDecks();
      if (early) {
        this.finishBattle(early);
        return;
      }

      const g = this._game();
      if (g.round > MAX_DUEL_ASALTOS) {
        const isEn = this.i18n.isEn();
        this.setGame((s) => {
          s.log.push(
            isEn
              ? `<em>Round limit reached (${MAX_DUEL_ASALTOS}) — match is a draw.</em>`
              : `<em>Se alcanzó el límite de asaltos (${MAX_DUEL_ASALTOS}) — partida en empate.</em>`,
          );
        });
        this.finishBattle('draw');
        return;
      }

      const row = firstLivingRow(g.playerDeck, g.rivalDeck, g.fightRow);
      if (row == null) {
        this.finishBattle(this.winnerFromDecks() ?? 'draw');
        return;
      }
      if (row !== g.fightRow) {
        this.setGame((s) => {
          s.fightRow = row;
        });
      }

      await this.pace(600);
      if (!this._game().running) return;

      await this.performRowFight(row);
      if (!this._game().running) return;

      const after = this.winnerFromDecks();
      if (after) {
        this.finishBattle(after);
        return;
      }

      const rows = Math.max(this._game().playerDeck.length, this._game().rivalDeck.length, 1);
      this.setGame((s) => {
        s.fightRow = (row + 1) % rows;
        s.round += 1;
      });
      await this.pace(350);
    }
  }

  /**
   * La fila de frente se golpea. Si un lado no tiene carta viva,
   * busca la más cercana y las dos se hacen daño.
   */
  private async performRowFight(row: number): Promise<void> {
    const g = this._game();
    const facing = (card: BattleCard | undefined) => (card && card.currentHp > 0 ? card : null);
    const p = facing(g.playerDeck[row]);
    const r = facing(g.rivalDeck[row]);
    if (p && r) {
      await this.performSimultaneousExchangeRound(p, r);
      return;
    }
    if (p) {
      const idx = nearestLivingIndex(g.rivalDeck, row, Math.random);
      const target = idx == null ? null : g.rivalDeck[idx];
      if (!target) {
        this.finishBattle('player');
        return;
      }
      await this.performSimultaneousExchangeRound(p, target);
      return;
    }
    if (r) {
      const idx = nearestLivingIndex(g.playerDeck, row, Math.random);
      const target = idx == null ? null : g.playerDeck[idx];
      if (!target) {
        this.finishBattle('rival');
        return;
      }
      await this.performSimultaneousExchangeRound(target, r);
    }
  }

  private async performSimultaneousExchangeRound(p: BattleCard, r: BattleCard): Promise<void> {

    const ex = applySimultaneousExchange(p as StrikeParticipant, r as StrikeParticipant, {
      rng: Math.random,
    });
    const healP = sumAttackerHealFromStrikeDetail(ex.detailPtoR);
    const healR = sumAttackerHealFromStrikeDetail(ex.detailRtoP);

    const round = this._game().round;
    const effTag = (eff: { label: string }) => {
      if (!eff?.label) return '';
      if (eff.label === 'super') return ' <span class="super">¡Ef.!</span>';
      if (eff.label === 'weak') return ' <span class="weak">Déb.</span>';
      return '';
    };

    this.setGame((g) => {
      g.log.push(
        `¡Choque! <span class="player-name">${p.name}</span> inflige <strong>${ex.damageToRival}</strong>${effTag(ex.effPlayerAttack)} · ` +
          `<span class="rival-name">${r.name}</span> inflige <strong>${ex.damageToPlayer}</strong>${effTag(ex.effRivalAttack)} — <em>simultáneo</em>`,
      );
      g.combatLogEntries.push({ kind: 'round', round, exchange: ex });
      g.battleUi = {
        ...g.battleUi,
        playerAttacking: true,
        rivalAttacking: true,
        playerStrikeUid: p.uid,
        rivalStrikeUid: r.uid,
        playerHitUid: p.uid,
        rivalHitUid: r.uid,
      };
    });

    await this.pace(280);
    if (ex.damageToRival > 0) this.sound.play(SoundCue.BattleHitEnemy);
    if (ex.damageToPlayer > 0) this.sound.play(SoundCue.BattleHitPlayer);
    if (healP > 0 || healR > 0) this.sound.play(SoundCue.BattleHeal);
    this.setGame((g) => {
      g.battleUi = {
        ...g.battleUi,
        playerAttacking: false,
        rivalAttacking: false,
        playerTakingHit: true,
        rivalTakingHit: true,
        playerDamagePopup: { dmg: ex.damageToPlayer, label: ex.effRivalAttack.label },
        rivalDamagePopup: { dmg: ex.damageToRival, label: ex.effPlayerAttack.label },
        playerHealPopup: healP > 0 ? healP : null,
        rivalHealPopup: healR > 0 ? healR : null,
        playerPopupUid: p.uid,
        rivalPopupUid: r.uid,
        hitPopupSerial: g.battleUi.hitPopupSerial + 1,
      };
      g.playerDeck = g.playerDeck.map((c) =>
        c.uid === p.uid ? { ...c, currentHp: p.currentHp } : c,
      );
      g.rivalDeck = g.rivalDeck.map((c) =>
        c.uid === r.uid ? { ...c, currentHp: r.currentHp } : c,
      );
    });

    // El número sigue en la carta (×2 → 1 s, ×10 → 0,2 s) sin frenar el siguiente golpe.
    this.holdHitPopups();
    await this.pace(420);
    this.setGame((g) => {
      g.battleUi = {
        ...g.battleUi,
        playerAttacking: false,
        rivalAttacking: false,
        playerTakingHit: false,
        rivalTakingHit: false,
        playerStrikeUid: null,
        rivalStrikeUid: null,
        playerHitUid: null,
        rivalHitUid: null,
      };
    });

    if (p.currentHp <= 0) p.alive = false;
    if (r.currentHp <= 0) r.alive = false;

    this.setGame((g) => {
      g.playerDeck = g.playerDeck.map((c) =>
        c.uid === p.uid ? { ...c, currentHp: p.currentHp, alive: p.alive } : c,
      );
      g.rivalDeck = g.rivalDeck.map((c) =>
        c.uid === r.uid ? { ...c, currentHp: r.currentHp, alive: r.alive } : c,
      );
    });

    const playerDead = p.currentHp <= 0;
    const rivalDead = r.currentHp <= 0;
    if (playerDead && rivalDead) await this.noteFaint(p, r);
    else if (playerDead) await this.noteFaint(p, null);
    else if (rivalDead) await this.noteFaint(null, r);
  }

  /** La carta se queda en su fila, en gris. No avanza el índice. */
  private async noteFaint(player: BattleCard | null, rival: BattleCard | null): Promise<void> {
    if (player && rival) this.sound.play(SoundCue.BattleDeathDouble);
    else this.sound.play(SoundCue.BattleDeathSingle);
    if (rival && !player) this.sound.play(SoundCue.BattleRoundWin);
    if (player && !rival) this.sound.play(SoundCue.BattleRoundLose);
    const isEn = this.i18n.isEn();
    const fallen = [
      player ? { card: player, side: 'player' as const } : null,
      rival ? { card: rival, side: 'rival' as const } : null,
    ].filter((entry): entry is { card: BattleCard; side: 'player' | 'rival' } => entry != null);
    this.setGame((g) => {
      for (const entry of fallen) {
        g.combatLogEntries.push({
          kind: 'html',
          html: formatCombatFaintLine(entry.card, entry.side, isEn),
        });
        const nClass = entry.side === 'player' ? 'player-name' : 'rival-name';
        g.log.push(
          isEn
            ? `<span class="${nClass}">${entry.card.name}</span> is down.`
            : `<span class="${nClass}">${entry.card.name}</span> ha caído.`,
        );
      }
    });
    await this.pace(480);
  }

  private finishBattle(winner: BattleWinner): void {
    if (winner === 'player') this.sound.play(SoundCue.BattleMatchWin);
    else if (winner === 'rival') this.sound.play(SoundCue.BattleMatchLose);
    this.battleLoopStarted = false;
    this.pendingBattleResume = false;
    this.setGame((g) => {
      g.running = false;
      g.endedReason = winner;
      g.combatLogView = 'min';
    });
    setTimeout(() => this.showResult(winner), 600);
  }

  private showResult(winner: BattleWinner): void {
    const snap = structuredClone(this._game()) as GameState;
    const stayed = winner !== 'player';
    const gamesInSeries = stayed ? snap.gamesInSeries : snap.gamesInSeries + 1;
    const seriesWinsP = winner === 'player' ? snap.seriesWinsP + 1 : snap.seriesWinsP;

    const coins = applyCoinsAfterGame({
      playerCoinsStart: snap.playerCoinsStart,
      rivalCoinsStart: snap.rivalCoinsStart,
      winner,
    });
    const ensured = ensureMinCoins(coins.coinsForPlayer, coins.coinsForRival);

    const glory = awardGloryAfterPartida({
      winner,
      seriesWinsP,
    });

    const seriesOver = seriesWinsP >= SERIES_PARTIDA_WINS_TO_CLINCH;
    const isDraw = winner === 'draw';
    const isWin = winner === 'player';
    const isEn = this.i18n.isEn();

    const formatTrophy = (n: number) => Math.max(0, Math.floor(n)).toLocaleString('es-ES');
    const newPlayerTrophy = snap.playerTrophy + glory.gainedP;
    const newRivalTrophy = snap.rivalTrophy + glory.gainedR;

    let emoji = '🏆';
    let title = '';
    let subtitle = '';
    if (isDraw) {
      emoji = '🤝';
      title = isEn ? 'Match draw' : 'Empate en la partida';
      subtitle = isEn
        ? `A draw does not advance. The rival keeps the same cards, in the same order. Change yours and try this battle again. +${glory.gainedP} glory (total ${formatTrophy(newPlayerTrophy)}).`
        : `Un empate no avanza. El rival conserva las mismas cartas, en el mismo orden. Cambia las tuyas y repite esta batalla. +${glory.gainedP} gloria (acum. ${formatTrophy(newPlayerTrophy)}).`;
    } else if (isWin) {
      emoji = '🏆';
      title = isEn ? 'You won the match!' : '¡Ganaste la partida!';
      subtitle = isEn
        ? `Your cards took the round. +${glory.gainedP} glory (total ${formatTrophy(newPlayerTrophy)}).`
        : `Tus cartas dominaron la ronda. +${glory.gainedP} gloria (acum. ${formatTrophy(newPlayerTrophy)}).`;
    } else {
      emoji = '↩';
      title = isEn ? 'You stay on this battle' : 'Perdiste la batalla. Vuelve a intentar.';
      subtitle = isEn
        ? `The rival keeps the same cards, in the same order. Change yours and try this battle again. +${glory.gainedP} glory (total ${formatTrophy(newPlayerTrophy)}).`
        : `El rival conserva las mismas cartas, en el mismo orden. Cambia las tuyas y repite esta batalla. +${glory.gainedP} gloria (acum. ${formatTrophy(newPlayerTrophy)}).`;
    }

    const matchNumber = gamesInSeries + (stayed ? 1 : 0);
    const seriesNote = seriesOver
      ? isEn
        ? `Series complete: ${seriesWinsP} wins. You won the series (${SERIES_PARTIDA_WINS_TO_CLINCH} match wins)!`
        : `Serie final: ${seriesWinsP} victorias. ¡Ganaste la serie (${SERIES_PARTIDA_WINS_TO_CLINCH} victorias de partida)!`
      : isEn
        ? `Series: ${seriesWinsP}/${SERIES_PARTIDA_WINS_TO_CLINCH} wins · match ${matchNumber}. Next coins: you ${ensured.coinsForPlayer} · rival ${ensured.coinsForRival}`
        : `Serie: ${seriesWinsP}/${SERIES_PARTIDA_WINS_TO_CLINCH} victorias · partida ${matchNumber}. Próx. 💰 tú: ${ensured.coinsForPlayer} · rival: ${ensured.coinsForRival}`;

    const survivorsP = snap.playerDeck.filter((c) => c.alive).length;
    const totalDmgDealt = snap.rivalDeck.reduce((s, c) => s + (c.hp - c.currentHp), 0);
    const totalDmgTaken = snap.playerDeck.reduce((s, c) => s + (c.hp - c.currentHp), 0);

    const result: BattleResultSnapshot = {
      winner,
      gloryGainedP: glory.gainedP,
      gloryGainedR: glory.gainedR,
      seriesOver,
      economyRefreshCostRef: SHOP_REFRESH_COST,
      survivorsP,
      deckLenP: snap.playerDeck.length,
      totalDmgDealt,
      totalDmgTaken,
      emoji,
      title,
      subtitle,
      seriesNote,
      statsRows: [
        {
          label: isEn ? 'This match' : 'Partida (esta)',
          value: isDraw
            ? isEn
              ? 'Draw'
              : 'Empate'
            : isWin
              ? isEn
                ? 'Won'
                : 'Ganada'
              : isEn
                ? 'No advance'
                : 'Sin avance',
        },
        { label: 'Gloria + (tú)', value: `+${glory.gainedP}` },
        { label: 'Gloria total', value: formatTrophy(newPlayerTrophy) },
        { label: 'Cartas vivas', value: `${survivorsP} / ${snap.playerDeck.length}` },
        { label: 'Daño hecho', value: String(totalDmgDealt) },
        { label: 'Daño recibido', value: String(totalDmgTaken) },
      ],
    };

    const logHtml = combatLogEntriesToHtml(snap.combatLogEntries, this.i18n.isEn());

    this.setGame((g) => {
      g.gamesInSeries = gamesInSeries;
      g.seriesWinsP = seriesWinsP;
      if (!stayed) {
        g.seriesPartidaOutcomes = [...g.seriesPartidaOutcomes, winner];
        g.lockedRivalDeck = [];
      }
      g.coinsForPlayer = ensured.coinsForPlayer;
      g.coinsForRival = ensured.coinsForRival;
      g.playerTrophy = newPlayerTrophy;
      g.rivalTrophy = newRivalTrophy;
      g.lastCombatEventLogSnapshot = logHtml;
    });

    this.lastResult.set(result);
    this.persistSession(this._game());
    void this.router.navigate(['/result']);
  }

  goToNextMatch(): void {
    this.lastResult.set(null);
    this.prepareSelectPool();
    void this.router.navigate(['/select']);
  }

  newSeriesFromResult(): void {
    this.initSeries();
    this.prepareSelectPool();
    void this.router.navigate(['/select']);
  }

  backToMenuFromResult(): void {
    this.initSeries();
    void this.router.navigate(['/menu']);
  }

  backToMenuFromSelect(): void {
    this.initSeries();
    void this.router.navigate(['/menu']);
  }

  registerDeckDndTime(): void {
    this.myCardsDeckDndT = nowMs();
  }

  shouldIgnoreDeckClickAfterDnd(): boolean {
    return nowMs() - this.myCardsDeckDndT < 220;
  }
}
