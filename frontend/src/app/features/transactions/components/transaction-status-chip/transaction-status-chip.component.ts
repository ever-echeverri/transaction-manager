import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { TransactionStatus } from '../../data-access/transaction.model';
import { transactionStatusLabel } from '../../utils/transaction-labels';

/** Indicador visual del estado de una transacción. */
@Component({
  selector: 'app-transaction-status-chip',
  standalone: true,
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="status-chip" [class]="chipClass()">
      <mat-icon aria-hidden="true">{{ icon() }}</mat-icon>
      <span>{{ label() }}</span>
    </span>
  `,
  styles: `
    .status-chip {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 4px 10px 4px 8px;
      border-radius: 999px;
      font-size: 0.78rem;
      font-weight: 600;
      line-height: 1.2;
      white-space: nowrap;
      border: 1px solid transparent;
    }

    .status-chip mat-icon {
      font-size: 15px;
      width: 15px;
      height: 15px;
    }

    .status-chip--pending {
      color: #8a5300;
      background: #fff4e0;
      border-color: #f3d19c;
    }

    .status-chip--approved {
      color: #0b6b3a;
      background: #e6f6ec;
      border-color: #a9dfbd;
    }

    .status-chip--rejected {
      color: #a32219;
      background: #fdecea;
      border-color: #f3b6b0;
    }
  `
})
export class TransactionStatusChipComponent {
  readonly status = input.required<TransactionStatus>();

  readonly label = computed(() => transactionStatusLabel(this.status()));

  readonly icon = computed(() => {
    switch (this.status()) {
      case 'Approved':
        return 'check_circle';
      case 'Rejected':
        return 'cancel';
      default:
        return 'hourglass_top';
    }
  });

  readonly chipClass = computed(() => `status-chip--${this.status().toLowerCase()}`);
}
