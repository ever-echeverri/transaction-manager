import { HttpErrorResponse } from '@angular/common/http';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { PENDING_LIST_REFRESH_MS } from '../../../../core/constants/pagination.constants';
import { Transaction, TransactionsSummary } from '../../data-access/transaction.model';
import { TransactionsApi } from '../../data-access/transactions.api';
import { TransactionsListComponent } from './transactions-list.component';

const SOURCE_ID = '11111111-1111-4111-8111-111111111111';
const TARGET_ID = '22222222-2222-4222-8222-222222222222';

function pendingTransaction(overrides: Partial<Transaction> = {}): Transaction {
  return {
    id: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
    sourceAccountId: SOURCE_ID,
    targetAccountId: TARGET_ID,
    transferType: 'Internal',
    amount: 1200,
    status: 'Pending',
    rejectionReason: null,
    occurredAtUtc: '2026-12-22T15:00:00Z',
    createdAtUtc: '2026-12-22T15:00:01Z',
    updatedAtUtc: null,
    ...overrides
  };
}

const SUMMARY: TransactionsSummary = {
  totalCount: 2,
  pendingCount: 1,
  approvedCount: 1,
  rejectedCount: 0,
  totalAmount: 3200,
  pendingAmount: 1200,
  approvedAmount: 2000,
  rejectedAmount: 0
};

describe('TransactionsListComponent', () => {
  let fixture: ComponentFixture<TransactionsListComponent>;
  let component: TransactionsListComponent;
  let apiMock: {
    list: ReturnType<typeof vi.fn>;
    summary: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
  };

  function pageResponse(items: Transaction[], totalCount = items.length, page = 1, pageSize = 10) {
    return { items, page, pageSize, totalCount, totalPages: Math.max(1, Math.ceil(totalCount / pageSize)) };
  }

  async function render(): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [TransactionsListComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'en-US' },
        { provide: TransactionsApi, useValue: apiMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionsListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    fixture.detectChanges();
  }

  async function setup(
    initialItems: Transaction[] = [pendingTransaction()],
    totalCount = initialItems.length,
    summary: TransactionsSummary = SUMMARY
  ) {
    apiMock.list.mockReturnValue(of(pageResponse(initialItems, totalCount)));
    apiMock.summary.mockReturnValue(of(summary));
    await render();
  }

  beforeEach(() => {
    apiMock = {
      list: vi.fn(),
      summary: vi.fn(),
      getById: vi.fn(),
      create: vi.fn()
    };
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('loads the first page with default query params and renders rows and summary', async () => {
    await setup();

    expect(apiMock.list).toHaveBeenCalledWith({
      page: 1,
      pageSize: 10,
      searchTerm: '',
      status: '',
      sortBy: 'occurredAtUtc',
      sortOrder: 'desc'
    });
    expect(apiMock.summary).toHaveBeenCalled();

    const rows = fixture.nativeElement.querySelectorAll('tr.mat-mdc-row');
    expect(rows.length).toBe(1);
    expect(component.transactions.length).toBe(1);
    expect(component.totalCount).toBe(1);
    expect(component.summary?.totalAmount).toBe(3200);
    expect(fixture.nativeElement.textContent).toContain('Pending');
    expect(fixture.nativeElement.textContent).toContain('Internal');

    // A pending transaction enables automatic refresh.
    expect(component.hasPending).toBe(true);
    expect(component.autoRefreshActive).toBe(true);
    expect(fixture.nativeElement.querySelector('.auto-refresh-note')).not.toBeNull();
  });

  it('debounces search input 300 ms and resets to page 1', async () => {
    await setup([pendingTransaction()], 30);
    apiMock.list.mockClear();
    apiMock.summary.mockClear();

    component.onPageChange({ pageIndex: 1, previousPageIndex: 0, pageSize: 10, length: 30 });
    expect(apiMock.list).toHaveBeenLastCalledWith(
      expect.objectContaining({ page: 2, searchTerm: '' })
    );

    apiMock.list.mockClear();
    component.onSearchInput({ target: { value: '  Account  ' } } as unknown as Event);
    expect(apiMock.list).not.toHaveBeenCalled();

    await new Promise((resolve) => setTimeout(resolve, 350));

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).toHaveBeenCalledWith(
      expect.objectContaining({ page: 1, pageSize: 10, searchTerm: 'Account' })
    );
    expect(component.page).toBe(1);
    expect(component.searchTerm).toBe('Account');
  });

  it('does not reload when the debounced search term has not changed', async () => {
    await setup();
    component.applySearchNow('abc');
    apiMock.list.mockClear();

    component.onSearchInput({ target: { value: '  abc  ' } } as unknown as Event);
    await new Promise((resolve) => setTimeout(resolve, 350));

    expect(apiMock.list).not.toHaveBeenCalled();
  });

  it('forces search immediately with Enter or magnifier and trims the term', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onPageChange({ pageIndex: 2, previousPageIndex: 1, pageSize: 10, length: 30 });
    apiMock.list.mockClear();

    component.applySearchNow('  3fa85f64  ');

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).toHaveBeenCalledWith(
      expect.objectContaining({ page: 1, searchTerm: '3fa85f64' })
    );
  });

  it('treats a missing search value as an empty term', async () => {
    await setup();
    apiMock.list.mockClear();

    component.applySearchNow(null as unknown as string);

    expect(apiMock.list).toHaveBeenCalledWith(expect.objectContaining({ searchTerm: '' }));
  });

  it('clearing filters cancels a pending debounced search and does not reapply the old term', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onSearchInput({ target: { value: 'old-account' } } as unknown as Event);
    component.clearFilters();

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).toHaveBeenLastCalledWith(
      expect.objectContaining({ page: 1, searchTerm: '', status: '' })
    );

    await new Promise((resolve) => setTimeout(resolve, 350));

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).not.toHaveBeenCalledWith(
      expect.objectContaining({ searchTerm: 'old-account' })
    );
    expect(component.searchTerm).toBe('');
  });

  it('clears filters safely before the search input is rendered', async () => {
    await TestBed.configureTestingModule({
      imports: [TransactionsListComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'en-US' },
        { provide: TransactionsApi, useValue: apiMock }
      ]
    }).compileComponents();
    const unrenderedFixture = TestBed.createComponent(TransactionsListComponent);
    const unrendered = unrenderedFixture.componentInstance;
    unrendered.searchTerm = 'abc';

    unrendered.clearFilters();

    expect(unrendered.searchTerm).toBe('');
    expect(unrendered.statusFilter).toBe('');
  });

  it('Enter cancels a pending debounced search and applies the current term once', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onSearchInput({ target: { value: 'abc' } } as unknown as Event);
    component.applySearchNow('abc');

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).toHaveBeenLastCalledWith(
      expect.objectContaining({ page: 1, searchTerm: 'abc' })
    );

    await new Promise((resolve) => setTimeout(resolve, 350));

    expect(apiMock.list).toHaveBeenCalledTimes(1);
  });

  it('filters by status and resets to page 1', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onPageChange({ pageIndex: 1, previousPageIndex: 0, pageSize: 10, length: 30 });
    apiMock.list.mockClear();

    component.onStatusChange('Rejected');

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).toHaveBeenCalledWith(
      expect.objectContaining({ page: 1, status: 'Rejected' })
    );
  });

  it('ignores selecting the already active status filter', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onStatusChange('');

    expect(apiMock.list).not.toHaveBeenCalled();
  });

  it('sorts by whitelisted columns and ignores unknown ones', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onSortChange({ active: 'amount', direction: 'asc' });

    expect(apiMock.list).toHaveBeenCalledWith(
      expect.objectContaining({ page: 1, sortBy: 'amount', sortOrder: 'asc' })
    );

    apiMock.list.mockClear();
    component.onSortChange({ active: 'sourceAccountId', direction: 'desc' });
    expect(apiMock.list).not.toHaveBeenCalled();
  });

  it('ignores re-sorting by the same field and direction and supports descending order', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onSortChange({ active: 'occurredAtUtc', direction: 'desc' });
    expect(apiMock.list).not.toHaveBeenCalled();

    component.onSortChange({ active: 'status', direction: 'desc' });
    expect(apiMock.list).toHaveBeenCalledWith(
      expect.objectContaining({ page: 1, sortBy: 'status', sortOrder: 'desc' })
    );
  });

  it('changes page and resets to the first page when page size changes', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onPageChange({ pageIndex: 1, previousPageIndex: 0, pageSize: 10, length: 30 });
    expect(apiMock.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2, pageSize: 10 }));

    component.onPageChange({ pageIndex: 2, previousPageIndex: 1, pageSize: 25, length: 30 });
    expect(apiMock.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 1, pageSize: 25 }));
  });

  it('reloads the list when refresh is requested', async () => {
    await setup();
    apiMock.list.mockClear();

    component.refresh();

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(component.isLoading).toBe(false);
  });

  it('stops auto refresh when the summary has no pending transactions', async () => {
    await setup(
      [pendingTransaction({ status: 'Approved', updatedAtUtc: '2026-12-22T15:00:05Z' })],
      1,
      {
        totalCount: 1,
        pendingCount: 0,
        approvedCount: 1,
        rejectedCount: 0,
        totalAmount: 1200,
        pendingAmount: 0,
        approvedAmount: 1200,
        rejectedAmount: 0
      }
    );

    expect(component.hasPending).toBe(false);
    expect(component.autoRefreshActive).toBe(false);
  });

  it('keeps auto refresh when pending transactions exist on other pages', async () => {
    await setup(
      [pendingTransaction({ status: 'Approved', updatedAtUtc: '2026-12-22T15:00:05Z' })],
      25,
      {
        totalCount: 25,
        pendingCount: 2,
        approvedCount: 23,
        rejectedCount: 0,
        totalAmount: 50000,
        pendingAmount: 3500,
        approvedAmount: 46500,
        rejectedAmount: 0
      }
    );

    expect(component.transactions.some((transaction) => transaction.status === 'Pending')).toBe(false);
    expect(component.hasPending).toBe(true);
    expect(component.autoRefreshActive).toBe(true);
    expect(fixture.nativeElement.querySelector('.auto-refresh-note')).not.toBeNull();
  });

  it('keeps auto refresh when the visible page has pending items even without summary', async () => {
    apiMock.list.mockReturnValue(of(pageResponse([pendingTransaction()], 1)));
    apiMock.summary.mockReturnValue(throwError(() => new Error('summary unavailable')));

    await render();

    expect(component.hasPending).toBe(true);
    expect(component.autoRefreshActive).toBe(true);
  });

  it('stops auto refresh when there is no summary and no pending row on the visible page', async () => {
    apiMock.list.mockReturnValue(
      of(pageResponse([pendingTransaction({ status: 'Approved' })], 1))
    );
    apiMock.summary.mockReturnValue(throwError(() => new Error('summary unavailable')));

    await render();

    expect(component.hasPending).toBe(false);
    expect(component.autoRefreshActive).toBe(false);
  });

  it('shows a clear error message when the list cannot be loaded', async () => {
    apiMock.list.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500, error: { detail: 'Kafka broker offline' } }))
    );
    apiMock.summary.mockReturnValue(of(SUMMARY));

    await render();

    expect(component.requestError).toBe(
      'The service is unavailable right now. Please try again later.'
    );
    expect(component.transactions).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('Could not load transactions');
  });

  it('renders an empty state when there are no results', async () => {
    await setup([], 0);

    expect(fixture.nativeElement.textContent).toContain('No transactions yet');
    expect(component.emptyTitle).toBe('No transactions yet');
    expect(component.emptyMessage).toBe(
      'Register the first transaction to start tracking its anti-fraud validation.'
    );
  });

  it('shows a filtered empty state and clears filters from its action', async () => {
    await setup([], 0, { ...SUMMARY, totalCount: 0, pendingCount: 0 });
    apiMock.list.mockClear();

    component.onStatusChange('Rejected');
    fixture.detectChanges();

    expect(component.hasActiveFilters).toBe(true);
    expect(component.emptyTitle).toBe('No results');
    expect(component.emptyMessage).toBe('No transactions match the search or selected status.');
    expect(fixture.nativeElement.textContent).toContain('Clear filters');

    apiMock.list.mockClear();
    component.onEmptyAction();

    expect(component.statusFilter).toBe('');
    expect(component.searchTerm).toBe('');
    expect(apiMock.list).toHaveBeenCalledWith(expect.objectContaining({ status: '', page: 1 }));
  });

  it('navigates to the transaction detail, to the create form and from the empty state', async () => {
    await setup([], 0, { ...SUMMARY, totalCount: 0, pendingCount: 0 });
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.viewTransaction('tx-1');
    expect(navigateSpy).toHaveBeenCalledWith(['/transactions', 'tx-1']);

    component.goToNew();
    expect(navigateSpy).toHaveBeenCalledWith(['/transactions/new']);

    navigateSpy.mockClear();
    component.onEmptyAction();
    expect(navigateSpy).toHaveBeenCalledWith(['/transactions/new']);
  });

  it('formats status labels, rejection previews and tooltips', async () => {
    await setup(
      [
        pendingTransaction({
          status: 'Rejected',
          rejectionReason: 'Transaction amount cannot exceed: 2000'
        })
      ],
      1,
      { ...SUMMARY, pendingCount: 0, approvedCount: 0, rejectedCount: 1, rejectedAmount: 1200 }
    );

    expect(component.statusLabel('Approved')).toBe('Approved');

    const rejected = pendingTransaction({
      status: 'Rejected',
      rejectionReason: 'Transaction amount cannot exceed: 2000'
    });
    const longPreview = component.rejectionPreview(rejected);
    expect(longPreview.endsWith('…')).toBe(true);
    expect(longPreview.length).toBeLessThanOrEqual(46);
    expect(component.rejectionTooltip(rejected)).toBe(
      'The transaction amount exceeds the allowed limit of 2000.'
    );

    const shortRejected = pendingTransaction({
      status: 'Rejected',
      rejectionReason: 'Other reason'
    });
    expect(component.rejectionPreview(shortRejected)).toBe('Other reason');

    const approved = pendingTransaction({ status: 'Approved' });
    expect(component.rejectionPreview(approved)).toBe('-');
    expect(component.rejectionTooltip(approved)).toBe('');
  });

  it('handles missing items and non-positive page metadata from the API', async () => {
    apiMock.list.mockReturnValue(
      of({
        items: undefined as unknown as Transaction[],
        page: 0,
        pageSize: 0,
        totalCount: undefined as unknown as number,
        totalPages: 0
      })
    );
    apiMock.summary.mockReturnValue(of({ ...SUMMARY, pendingCount: 0 }));

    await render();

    expect(component.transactions).toEqual([]);
    expect(component.totalCount).toBe(0);
    expect(component.page).toBe(1);
    expect(component.pageSize).toBe(10);
  });

  it('refreshes automatically while pending transactions exist and stops when the page empties', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    await setup([pendingTransaction()], 1, SUMMARY);
    expect(component.autoRefreshActive).toBe(true);
    apiMock.list.mockClear();
    apiMock.summary.mockClear();

    apiMock.list.mockReturnValue(of(pageResponse([], 0)));
    apiMock.summary.mockReturnValue(of({ ...SUMMARY, totalCount: 0, pendingCount: 0 }));

    vi.advanceTimersByTime(PENDING_LIST_REFRESH_MS);

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(component.transactions).toEqual([]);
    expect(component.hasPending).toBe(false);
    expect(component.autoRefreshActive).toBe(false);
  });

  it('skips automatic refresh while a load is already in progress', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    await setup([pendingTransaction()], 1, SUMMARY);
    apiMock.list.mockClear();
    component.isLoading = true;

    vi.advanceTimersByTime(PENDING_LIST_REFRESH_MS);

    expect(apiMock.list).not.toHaveBeenCalled();
  });

  it('keeps current rows when a silent automatic refresh fails', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    await setup([pendingTransaction()], 1, SUMMARY);
    apiMock.list.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500, error: { detail: 'boom' } }))
    );

    vi.advanceTimersByTime(PENDING_LIST_REFRESH_MS);

    expect(component.transactions.length).toBe(1);
    expect(component.requestError).toBe('');
    expect(component.autoRefreshActive).toBe(true);
  });

  it('shows an error when a silent automatic refresh fails with no visible rows', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    await setup([], 0, { ...SUMMARY, totalCount: 1, pendingCount: 1 });
    expect(component.autoRefreshActive).toBe(true);
    apiMock.list.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 503, error: { detail: 'down' } }))
    );

    vi.advanceTimersByTime(PENDING_LIST_REFRESH_MS);

    expect(component.requestError).toBe(
      'The API service is not available. Make sure it is running and try again.'
    );
    expect(component.transactions).toEqual([]);
    expect(component.totalCount).toBe(0);
    expect(component.hasPending).toBe(false);
    expect(component.autoRefreshActive).toBe(false);
  });
});
