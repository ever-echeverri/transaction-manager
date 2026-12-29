import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { TransactionsSummary } from '../../data-access/transaction.model';

/** Tarjetas de resumen del listado de transacciones. */
@Component({
  selector: 'app-transaction-summary',
  standalone: true,
  imports: [DecimalPipe, CurrencyPipe, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="summary" aria-label="Resumen de transacciones">
      <article class="summary-card summary-card--total">
        <span class="summary-card__icon"><mat-icon aria-hidden="true">receipt_long</mat-icon></span>
        <div class="summary-card__body">
          <span class="summary-card__label">Total</span>
          @if (summary(); as s) {
            <strong class="summary-card__value">{{ s.totalCount | number }}</strong>
            <span class="summary-card__hint">transacciones registradas</span>
          } @else {
            <strong class="summary-card__value">—</strong>
            <span class="summary-card__hint">transacciones registradas</span>
          }
        </div>
      </article>

      <article class="summary-card summary-card--pending">
        <span class="summary-card__icon"><mat-icon aria-hidden="true">hourglass_top</mat-icon></span>
        <div class="summary-card__body">
          <span class="summary-card__label">Pendientes</span>
          <strong class="summary-card__value">{{ summary()?.pendingCount ?? '—' }}</strong>
          <span class="summary-card__hint">en validación antifraude</span>
        </div>
      </article>

      <article class="summary-card summary-card--approved">
        <span class="summary-card__icon"><mat-icon aria-hidden="true">check_circle</mat-icon></span>
        <div class="summary-card__body">
          <span class="summary-card__label">Aprobadas</span>
          <strong class="summary-card__value">{{ summary()?.approvedCount ?? '—' }}</strong>
          <span class="summary-card__hint">sin alertas</span>
        </div>
      </article>

      <article class="summary-card summary-card--rejected">
        <span class="summary-card__icon"><mat-icon aria-hidden="true">cancel</mat-icon></span>
        <div class="summary-card__body">
          <span class="summary-card__label">Rechazadas</span>
          <strong class="summary-card__value">{{ summary()?.rejectedCount ?? '—' }}</strong>
          <span class="summary-card__hint">con motivo registrado</span>
        </div>
      </article>

      <article class="summary-card summary-card--amount">
        <span class="summary-card__icon"><mat-icon aria-hidden="true">payments</mat-icon></span>
        <div class="summary-card__body">
          <span class="summary-card__label">Monto aprobado</span>
          @if (summary(); as s) {
            <strong class="summary-card__value summary-card__value--amount">
              {{ s.approvedAmount | currency: 'COP' : 'symbol-narrow' : '1.0-2' }}
            </strong>
            <span class="summary-card__hint">
              solo transacciones aprobadas
              @if (s.rejectedAmount > 0) {
                · rechazado: {{ s.rejectedAmount | currency: 'COP' : 'symbol-narrow' : '1.0-2' }}
              }
            </span>
          } @else {
            <strong class="summary-card__value summary-card__value--amount">—</strong>
            <span class="summary-card__hint">solo transacciones aprobadas</span>
          }
        </div>
      </article>
    </section>
  `,
  styles: `
    .summary {
      display: grid;
      grid-template-columns: repeat(4, minmax(0, 1fr));
      gap: 14px;
      margin-bottom: 18px;
    }

    .summary-card {
      display: flex;
      align-items: flex-start;
      gap: 12px;
      padding: 16px;
      border-radius: var(--tm-radius, 14px);
      background: var(--tm-surface, #fff);
      border: 1px solid var(--tm-border, rgba(16, 24, 40, 0.09));
      box-shadow: var(--tm-shadow, 0 10px 28px rgba(22, 33, 91, 0.07));
      position: relative;
      overflow: hidden;
    }

    .summary-card::before {
      content: '';
      position: absolute;
      inset: 0 auto 0 0;
      width: 4px;
      background: var(--card-accent, #3949ab);
    }

    .summary-card--total {
      --card-accent: #3949ab;
    }

    .summary-card--pending {
      --card-accent: #f59e0b;
    }

    .summary-card--approved {
      --card-accent: #0f9d58;
    }

    .summary-card--rejected {
      --card-accent: #d93025;
    }

    .summary-card--amount {
      --card-accent: #00897b;
      grid-column: span 4;
      align-items: center;
    }

    .summary-card__icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex: 0 0 40px;
      width: 40px;
      height: 40px;
      border-radius: 10px;
      color: var(--card-accent, #3949ab);
      background: color-mix(in srgb, var(--card-accent, #3949ab) 12%, white);
    }

    .summary-card__body {
      display: flex;
      flex-direction: column;
      gap: 2px;
      min-width: 0;
    }

    .summary-card__label {
      font-size: 0.76rem;
      font-weight: 600;
      letter-spacing: 0.05em;
      text-transform: uppercase;
      color: rgba(16, 24, 40, 0.6);
    }

    .summary-card__value {
      font-size: 1.55rem;
      font-weight: 700;
      line-height: 1.2;
      color: #16215b;
      font-variant-numeric: tabular-nums;
    }

    .summary-card--amount .summary-card__value--amount {
      color: #00695c;
    }

    .summary-card__hint {
      font-size: 0.78rem;
      color: rgba(16, 24, 40, 0.58);
    }

    @media (max-width: 980px) {
      .summary {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }

      .summary-card--amount {
        grid-column: span 2;
      }
    }

    @media (max-width: 560px) {
      .summary {
        grid-template-columns: minmax(0, 1fr);
        gap: 10px;
      }

      .summary-card--amount {
        grid-column: span 1;
      }

      .summary-card {
        padding: 12px 14px;
      }

      .summary-card__value {
        font-size: 1.35rem;
      }
    }
  `
})
export class TransactionSummaryComponent {
  readonly summary = input<TransactionsSummary | null>(null);
}
