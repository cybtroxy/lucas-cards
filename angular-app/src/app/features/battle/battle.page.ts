import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  HostListener,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';
import { AudioSettingsFabComponent } from '../../shared/components/audio-settings-fab/audio-settings-fab.component';
import { CardComponent } from '../../shared/components/card/card.component';
import { combatLogEntriesToHtml } from '../../core/engine/combat-log.format';
import { GameStateService } from '../../core/services/game-state.service';
import { I18nService } from '../../core/services/i18n.service';
import { SoundService } from '../../core/services/sound.service';
import type { BattleCard } from '../../core/models/battle-card.model';

interface LaneSlot {
  card: BattleCard;
  /** La de arriba, la que pelea. */
  front: boolean;
  /** Recibe golpes y ataques de este asalto. */
  active: boolean;
}

@Component({
  selector: 'app-battle-page',
  standalone: true,
  imports: [AudioSettingsFabComponent, CardComponent],
  templateUrl: './battle.page.html',
  styleUrl: './battle.page.scss',
})
export class BattlePageComponent {
  readonly gs = inject(GameStateService);
  readonly i18n = inject(I18nService);
  private readonly sound = inject(SoundService);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly destroyRef = inject(DestroyRef);

  readonly game = this.gs.game;
  readonly menuOpen = signal(false);
  private readonly stageRef = viewChild<ElementRef<HTMLElement>>('battleStage');

  readonly rivalLane = computed(() => this.sideLane('rival'));
  readonly playerLane = computed(() => this.sideLane('player'));
  /** Huecos solo en el bando que tiene menos cartas, para igualar al otro. */
  readonly laneEmpties = computed(() => {
    const missingPlayer = Math.max(0, this.rivalLane().length - this.playerLane().length);
    const missingRival = Math.max(0, this.playerLane().length - this.rivalLane().length);
    return {
      player: Array.from({ length: missingPlayer }, (_, i) => i),
      rival: Array.from({ length: missingRival }, (_, i) => i),
    };
  });

  readonly combatLogSafe = computed(() => {
    const html = combatLogEntriesToHtml(this.gs.game().combatLogEntries, this.i18n.isEn());
    return this.sanitizer.bypassSecurityTrustHtml(html);
  });

  readonly combatEventTitle = computed(() => this.i18n.tUi('battleLog'));

  constructor() {
    this.sound.startBattleAmbient();
    this.gs.ensureBattleLoop();
    this.destroyRef.onDestroy(() => this.sound.stopAmbientMusic());
    afterNextRender(() => {
      const stage = this.stageRef()?.nativeElement;
      if (!stage) return;
      const observer = new ResizeObserver(() => this.fitStage());
      observer.observe(stage);
      stage.querySelectorAll('.lane-track').forEach((el) => observer.observe(el));
      this.destroyRef.onDestroy(() => observer.disconnect());
      this.fitStage();
    });
  }

  isDead(c: BattleCard): boolean {
    return c.currentHp <= 0;
  }

  /** ×2 → 1 s, ×10 → 0,2 s. No retrasa el siguiente ataque. */
  popupHoldMs(): number {
    const speed = this.game().speed;
    return speed > 0 ? Math.round(2000 / speed) : 1000;
  }

  /** Encoge el escenario solo si las columnas no caben entre la placa y los botones. */
  private fitStage(): void {
    const stage = this.stageRef()?.nativeElement;
    if (!stage) return;
    const tracks = Array.from(stage.querySelectorAll<HTMLElement>('.lane-track'));
    const stack = tracks.reduce((max, el) => Math.max(max, el.offsetHeight), 0);
    const content = stack + 16;
    const available = stage.clientHeight;
    const scale = content > 0 && available > 0 ? Math.min(1, available / content) : 1;
    stage.style.setProperty('--stage-scale', scale.toFixed(4));
  }

  setZoom(z: number): void {
    if (z === 1 || z === 2 || z === 3) this.gs.setCombatZoom(z);
  }

  setSpeed(s: number): void {
    this.gs.setSpeed(s);
  }

  togglePause(): void {
    this.gs.togglePause();
  }

  endTurnQuick(): void {
    this.gs.endBattleQuick();
  }

  toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  closeMenu(): void {
    this.menuOpen.set(false);
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.menuOpen()) this.closeMenu();
  }

  /**
   * Toda la columna se queda. En el turno brilla la fila de frente,
   * o las cartas que se están golpeando si el blanco es otro.
   */
  private sideLane(side: 'player' | 'rival'): LaneSlot[] {
    const g = this.gs.game();
    const deck = side === 'player' ? g.playerDeck : g.rivalDeck;
    const ui = g.battleUi;
    const busy = !!(ui.playerStrikeUid || ui.rivalStrikeUid || ui.playerHitUid || ui.rivalHitUid);
    return deck.map((card, i) => {
      const involved =
        card.uid === ui.playerStrikeUid ||
        card.uid === ui.rivalStrikeUid ||
        card.uid === ui.playerHitUid ||
        card.uid === ui.rivalHitUid;
      return {
        card,
        front: i === g.fightRow,
        active: busy ? involved : i === g.fightRow && card.currentHp > 0,
      };
    });
  }
}
