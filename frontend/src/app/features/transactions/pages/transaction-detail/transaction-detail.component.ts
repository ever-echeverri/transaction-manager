import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  OnDestroy,
  OnInit,
  inject
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Subscription, catchError, interval, map, of, switchMap } from 'rxjs';
import { PENDING_DETAIL_POLL_MS } from '../../../../core/constants/pagination.constants';
import {
  isNotFoundHttpError,
  mapHttpError,
  transactionNotFoundMessage
} from '../../../../core/http/http-error.util';
import { EmptyStateComponent } from '../../../../shared/components/empty-state/empty-state.component';
import { TransactionStatusChipComponent } from '../../components/transaction-status-chip/transaction-status-chip.component';
import { TransactionTimelineComponent } from '../../components/transaction-timeline/transaction-timeline.component';
import { Transaction } from '../../data-access/transaction.model';
import { TransactionsApi } from '../../data-access/transactions.api';
import { describeRejectionReason, transferTypeLabel } from '../../utils/transaction-labels';

@Component({
  selector: 'app-transaction-detail',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    EmptyStateComponent,
    TransactionStatusChipComponent,
    TransactionTimelineComponent
  ],
  templateUrl: './transaction-detail.component.html',
  styleUrl: './transaction-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.Eager
})
export class TransactionDetailComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(TransactionsApi);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);

  private readonly transactionId: string;

  transaction: Transaction | null = null;
  isLoading = false;
  refreshing = false;
  polling = false;
  notFound = false;
  errorMessage = '';
  lastUpdatedAt: Date | null = null;

  private pollSubscription: Subscription | null = null;

  constructor() {
    this.transactionId = (this.route.snapshot.paramMap.get('id') ?? '').trim();
  }

  ngOnInit(): void {
    this.load();
  }

  ngOnDestroy(): void {
    this.stopPolling();
  }

  load(): void {
    if (!this.transactionId) {
      this.notFound = true;
      this.errorMessage = transactionNotFoundMessage();
      return;
    }

    this.isLoading = true;
    this.errorMessage = '';
    this.notFound = false;

    this.api
      .getById(this.transactionId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (transaction) => {
          this.isLoading = false;
          this.transaction = transaction;
          this.lastUpdatedAt = new Date();
          this.syncPolling();
          this.cdr.markForCheck();
        },
        error: (error: unknown) => {
          this.isLoading = false;
          this.transaction = null;
          this.handleLoadError(error, true);
          this.cdr.markForCheck();
        }
      });
  }

  refresh(): void {
    if (!this.transactionId || this.refreshing) {
      return;
    }

    this.refreshing = true;
    this.api
      .getById(this.transactionId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (transaction) => {
          this.refreshing = false;
          this.transaction = transaction;
          this.notFound = false;
          this.errorMessage = '';
          this.lastUpdatedAt = new Date();
          this.syncPolling();
          this.cdr.markForCheck();
        },
        error: (error: unknown) => {
          this.refreshing = false;
          if (isNotFoundHttpError(error)) {
            this.stopPolling();
            this.transaction = null;
            this.handleLoadError(error, true);
            this.cdr.markForCheck();
            return;
          }
          this.snackBar.open(mapHttpError(error), 'Cerrar', {
            duration: 6000,
            panelClass: ['tm-snack-error']
          });
          this.cdr.markForCheck();
        }
      });
  }

  retry(): void {
    if (this.transaction) {
      this.refresh();
    } else {
      this.load();
    }
  }

  goToList(): void {
    void this.router.navigate(['/transactions']);
  }

  typeLabel(value: Transaction['transferType']): string {
    return transferTypeLabel(value);
  }

  rejectionDescription(transaction: Transaction): string {
    return describeRejectionReason(transaction.rejectionReason);
  }

  private handleLoadError(error: unknown, clearTransaction: boolean): void {
    this.errorMessage = mapHttpError(error, { notFoundMessage: transactionNotFoundMessage() });
    this.notFound = isNotFoundHttpError(error);
    if (this.notFound && clearTransaction) {
      this.transaction = null;
    }
  }

  private syncPolling(): void {
    if (this.transaction?.status === 'Pending') {
      this.startPolling();
    } else {
      this.stopPolling();
    }
  }

  private startPolling(): void {
    if (this.pollSubscription) {
      return;
    }

    this.polling = true;
    this.pollSubscription = interval(PENDING_DETAIL_POLL_MS)
      .pipe(
        switchMap(() =>
          this.api.getById(this.transactionId).pipe(
            map((transaction) => ({ ok: true as const, transaction })),
            catchError((error: unknown) => of({ ok: false as const, error }))
          )
        ),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((result) => {
        if (result.ok) {
          this.transaction = result.transaction;
          this.lastUpdatedAt = new Date();
          this.errorMessage = '';
          if (result.transaction.status !== 'Pending') {
            this.stopPolling();
          }
          this.cdr.markForCheck();
          return;
        }

        if (isNotFoundHttpError(result.error)) {
          this.stopPolling();
          this.transaction = null;
          this.handleLoadError(result.error, true);
          this.cdr.markForCheck();
        }
      });
  }

  private stopPolling(): void {
    this.pollSubscription?.unsubscribe();
    this.pollSubscription = null;
    this.polling = false;
  }
}
