import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  ViewChild,
  inject
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Subject, catchError, interval, map, of, switchMap, tap, timer } from 'rxjs';
import {
  DEFAULT_PAGE_SIZE,
  DEFAULT_PAGE_SIZE_OPTIONS,
  PENDING_LIST_REFRESH_MS
} from '../../../../core/constants/pagination.constants';
import { mapHttpError } from '../../../../core/http/http-error.util';
import { EmptyStateComponent } from '../../../../shared/components/empty-state/empty-state.component';
import { TransactionStatusChipComponent } from '../../components/transaction-status-chip/transaction-status-chip.component';
import { TransactionSummaryComponent } from '../../components/transaction-summary/transaction-summary.component';
import {
  PagedTransactions,
  Transaction,
  TransactionSortBy,
  TransactionStatus,
  TransactionsSummary,
  isTransactionSortBy
} from '../../data-access/transaction.model';
import { TransactionsApi } from '../../data-access/transactions.api';
import {
  STATUS_FILTER_OPTIONS,
  abbreviateAccountId,
  describeRejectionReason,
  transactionStatusLabel,
  transferTypeLabel
} from '../../utils/transaction-labels';

const SEARCH_DEBOUNCE_MS = 300;

@Component({
  selector: 'app-transactions-list',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatSortModule,
    MatTableModule,
    MatTooltipModule,
    EmptyStateComponent,
    TransactionStatusChipComponent,
    TransactionSummaryComponent
  ],
  templateUrl: './transactions-list.component.html',
  styleUrl: './transactions-list.component.scss',
  changeDetection: ChangeDetectionStrategy.Eager
})
export class TransactionsListComponent implements OnInit {
  private readonly api = inject(TransactionsApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);

  @ViewChild('searchInput') private searchInput?: ElementRef<HTMLInputElement>;

  readonly displayedColumns = [
    'occurredAtUtc',
    'sourceAccountId',
    'targetAccountId',
    'transferType',
    'amount',
    'status',
    'rejectionReason',
    'actions'
  ];
  readonly pageSizeOptions = DEFAULT_PAGE_SIZE_OPTIONS;
  readonly statusOptions = STATUS_FILTER_OPTIONS;

  transactions: Transaction[] = [];
  summary: TransactionsSummary | null = null;
  totalCount = 0;
  page = 1;
  pageSize = DEFAULT_PAGE_SIZE;
  searchTerm = '';
  statusFilter: TransactionStatus | '' = '';
  sortBy: TransactionSortBy = 'occurredAtUtc';
  sortOrder: 'asc' | 'desc' = 'desc';
  isLoading = false;
  requestError = '';
  hasPending = false;
  autoRefreshActive = false;
  lastUpdatedAt: Date | null = null;

  /**
   * Acciones de búsqueda: las de tecleo esperan 300 ms y las inmediatas (Enter, lupa,
   * limpiar filtros) cancelan cualquier espera pendiente gracias a switchMap.
   */
  private readonly searchActions$ = new Subject<{ value: string; immediate: boolean }>();
  private readonly reload$ = new Subject<{ silent: boolean }>();
  private autoRefreshSub: { unsubscribe: () => void } | null = null;

  ngOnInit(): void {
    this.searchActions$
      .pipe(
        switchMap((action) =>
          action.immediate
            ? of(action)
            : timer(SEARCH_DEBOUNCE_MS).pipe(map(() => action))
        ),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((action) => this.applySearch(action.value, action.immediate));

    this.reload$
      .pipe(
        tap(({ silent }) => {
          if (!silent) {
            this.isLoading = true;
            this.requestError = '';
            this.cdr.markForCheck();
          }
        }),
        switchMap(({ silent }) =>
          this.fetchPage().pipe(
            map((result) => ({ ok: true as const, ...result, silent })),
            catchError((error: unknown) => of({ ok: false as const, error, silent }))
          )
        ),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((result) => {
        if (result.ok) {
          this.applyResult(result.pageResult, result.summary, result.silent);
        } else {
          this.applyError(result.error, result.silent);
        }
      });

    this.reload$.next({ silent: false });
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchActions$.next({ value, immediate: false });
  }

  applySearchNow(rawValue: string): void {
    this.applySearch(rawValue, true);
  }

  onStatusChange(value: TransactionStatus | ''): void {
    if (value === this.statusFilter) {
      return;
    }
    this.statusFilter = value;
    this.page = 1;
    this.triggerLoad();
  }

  onSortChange(sort: Sort): void {
    if (!isTransactionSortBy(sort.active)) {
      return;
    }
    const nextOrder: 'asc' | 'desc' = sort.direction === 'asc' ? 'asc' : 'desc';
    if (sort.active === this.sortBy && nextOrder === this.sortOrder) {
      return;
    }
    this.sortBy = sort.active;
    this.sortOrder = nextOrder;
    this.page = 1;
    this.triggerLoad();
  }

  onPageChange(event: PageEvent): void {
    const sizeChanged = event.pageSize !== this.pageSize;
    this.pageSize = event.pageSize;
    this.page = sizeChanged ? 1 : event.pageIndex + 1;
    this.triggerLoad();
  }

  refresh(): void {
    this.triggerLoad();
  }

  clearFilters(): void {
    this.searchTerm = '';
    this.statusFilter = '';
    this.page = 1;
    if (this.searchInput) {
      this.searchInput.nativeElement.value = '';
    }
    this.searchActions$.next({ value: '', immediate: true });
  }

  viewTransaction(id: string): void {
    void this.router.navigate(['/transactions', id]);
  }

  goToNew(): void {
    void this.router.navigate(['/transactions/new']);
  }

  onEmptyAction(): void {
    if (this.hasActiveFilters) {
      this.clearFilters();
    } else {
      this.goToNew();
    }
  }

  get hasActiveFilters(): boolean {
    return this.searchTerm.trim().length > 0 || this.statusFilter !== '';
  }

  get emptyTitle(): string {
    return this.hasActiveFilters ? 'Sin resultados' : 'Aún no hay transacciones';
  }

  get emptyMessage(): string {
    return this.hasActiveFilters
      ? 'No hay transacciones que coincidan con la búsqueda o el estado seleccionado.'
      : 'Registra la primera transacción para comenzar el seguimiento de su validación antifraude.';
  }

  abbreviateAccount(value: string | null | undefined): string {
    return abbreviateAccountId(value);
  }

  typeLabel(value: Transaction['transferType']): string {
    return transferTypeLabel(value);
  }

  statusLabel(value: TransactionStatus): string {
    return transactionStatusLabel(value);
  }

  rejectionPreview(transaction: Transaction): string {
    if (transaction.status !== 'Rejected') {
      return '—';
    }
    const description = describeRejectionReason(transaction.rejectionReason);
    return description.length > 46 ? `${description.slice(0, 45).trimEnd()}…` : description;
  }

  rejectionTooltip(transaction: Transaction): string {
    if (transaction.status !== 'Rejected') {
      return '';
    }
    return describeRejectionReason(transaction.rejectionReason);
  }

  private applySearch(rawValue: string, force: boolean): void {
    const value = (rawValue ?? '').trim();
    if (!force && value === this.searchTerm) {
      return;
    }
    this.searchTerm = value;
    this.page = 1;
    this.triggerLoad();
  }

  private triggerLoad(): void {
    this.reload$.next({ silent: false });
  }

  private buildQuery() {
    return {
      page: this.page,
      pageSize: this.pageSize,
      searchTerm: this.searchTerm,
      status: this.statusFilter,
      sortBy: this.sortBy,
      sortOrder: this.sortOrder
    };
  }

  private fetchPage() {
    return this.api.list(this.buildQuery()).pipe(
      switchMap((pageResult) =>
        this.api.summary().pipe(
          map((summary) => ({ pageResult, summary })),
          catchError(() => of({ pageResult, summary: null as TransactionsSummary | null }))
        )
      )
    );
  }

  private applyResult(
    pageResult: PagedTransactions,
    summary: TransactionsSummary | null,
    silent: boolean
  ): void {
    this.isLoading = false;
    this.requestError = '';
    this.transactions = pageResult.items ?? [];
    this.totalCount = pageResult.totalCount ?? 0;
    if (pageResult.page > 0) {
      this.page = pageResult.page;
    }
    if (pageResult.pageSize > 0) {
      this.pageSize = pageResult.pageSize;
    }
    if (summary) {
      this.summary = summary;
    }
    this.lastUpdatedAt = new Date();
    // El resumen cuenta los pendientes de todas las páginas; la página visible es respaldo
    // por si el resumen no está disponible. Solo se confía en la respuesta actual del resumen
    // para no mantener el refresco activo con un valor obsoleto tras un fallo.
    this.hasPending =
      (summary?.pendingCount ?? 0) > 0 ||
      this.transactions.some((transaction) => transaction.status === 'Pending');
    if (this.hasPending) {
      this.startAutoRefresh();
    } else {
      this.stopAutoRefresh();
    }
    if (silent && this.transactions.length === 0) {
      this.stopAutoRefresh();
    }
    this.cdr.markForCheck();
  }

  private applyError(error: unknown, silent: boolean): void {
    this.isLoading = false;
    if (silent && this.transactions.length > 0) {
      this.cdr.markForCheck();
      return;
    }
    this.requestError = mapHttpError(error);
    this.transactions = [];
    this.totalCount = 0;
    this.hasPending = false;
    this.stopAutoRefresh();
    this.cdr.markForCheck();
  }

  private startAutoRefresh(): void {
    if (this.autoRefreshSub) {
      return;
    }
    this.autoRefreshActive = true;
    this.autoRefreshSub = interval(PENDING_LIST_REFRESH_MS)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        if (!this.isLoading) {
          this.reload$.next({ silent: true });
        }
      });
  }

  private stopAutoRefresh(): void {
    this.autoRefreshSub?.unsubscribe();
    this.autoRefreshSub = null;
    this.autoRefreshActive = false;
  }
}
