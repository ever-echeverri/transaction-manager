import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Transaction } from '../../data-access/transaction.model';
import { TransactionTimelineStep, buildTransactionTimeline } from '../../utils/transaction-labels';

/** Línea de tiempo del ciclo de vida de una transacción. */
@Component({
  selector: 'app-transaction-timeline',
  standalone: true,
  imports: [DatePipe, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ol class="timeline" aria-label="Ciclo de la transacción">
      @for (step of steps(); track step.key; let last = $last) {
        <li class="timeline__step" [class]="'timeline__step--' + step.state">
          <div class="timeline__marker" aria-hidden="true">
            <mat-icon>{{ iconFor(step) }}</mat-icon>
          </div>
          @if (!last) {
            <div class="timeline__connector" aria-hidden="true"></div>
          }
          <div class="timeline__content">
            <span class="timeline__label">{{ step.label }}</span>
            <span class="timeline__description">{{ step.description }}</span>
            @if (step.timestamp) {
              <span class="timeline__time">{{ step.timestamp | date: 'dd/MM/yyyy, HH:mm:ss' }}</span>
            }
          </div>
        </li>
      }
    </ol>
  `,
  styles: `
    .timeline {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
    }

    .timeline__step {
      position: relative;
      display: flex;
      gap: 14px;
      padding-bottom: 22px;
      color: rgba(16, 24, 40, 0.62);
    }

    .timeline__step:last-child {
      padding-bottom: 0;
    }

    .timeline__marker {
      position: relative;
      z-index: 1;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex: 0 0 36px;
      width: 36px;
      height: 36px;
      border-radius: 50%;
      background: #eceff8;
      color: #7986cb;
      box-shadow: 0 0 0 3px #ffffff;
    }

    .timeline__marker mat-icon {
      font-size: 20px;
      width: 20px;
      height: 20px;
    }

    .timeline__connector {
      position: absolute;
      left: 17px;
      top: 36px;
      bottom: 0;
      width: 2px;
      background: #dde2f2;
    }

    .timeline__content {
      display: flex;
      flex-direction: column;
      gap: 2px;
      padding-top: 3px;
      min-width: 0;
    }

    .timeline__label {
      font-size: 0.94rem;
      font-weight: 600;
      color: #1f2937;
    }

    .timeline__description {
      font-size: 0.84rem;
      line-height: 1.4;
      color: rgba(16, 24, 40, 0.62);
    }

    .timeline__time {
      font-size: 0.78rem;
      font-variant-numeric: tabular-nums;
      color: rgba(16, 24, 40, 0.5);
    }

    .timeline__step--done .timeline__marker {
      background: #e3f2ec;
      color: #0b7a4b;
    }

    .timeline__step--done .timeline__connector {
      background: #a7d8c0;
    }

    .timeline__step--current .timeline__marker {
      background: #e8ecfb;
      color: #303f9f;
      animation: pulse-ring 1.6s ease-in-out infinite;
    }

    .timeline__step--current .timeline__label {
      color: #1a237e;
    }

    .timeline__step--rejected .timeline__marker {
      background: #fdecea;
      color: #c62828;
    }

    .timeline__step--rejected .timeline__label {
      color: #b3261e;
    }

    .timeline__step--pending .timeline__marker {
      background: #f1f3f9;
      color: #9aa3bd;
    }

    @keyframes pulse-ring {
      0%,
      100% {
        box-shadow: 0 0 0 3px #ffffff, 0 0 0 3px rgba(57, 73, 171, 0.18);
      }
      50% {
        box-shadow: 0 0 0 3px #ffffff, 0 0 0 8px rgba(57, 73, 171, 0.06);
      }
    }

    @media (prefers-reduced-motion: reduce) {
      .timeline__step--current .timeline__marker {
        animation: none;
      }
    }
  `
})
export class TransactionTimelineComponent {
  readonly transaction = input.required<Transaction>();

  readonly steps = computed(() => buildTransactionTimeline(this.transaction()));

  iconFor(step: TransactionTimelineStep): string {
    switch (step.state) {
      case 'done':
        return 'check';
      case 'current':
        return 'sync';
      case 'rejected':
        return 'close';
      default:
        return 'radio_button_unchecked';
    }
  }
}
