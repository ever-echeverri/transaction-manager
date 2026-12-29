import { registerLocaleData } from '@angular/common';
import localeEsCo from '@angular/common/locales/es-CO';
import { HttpErrorResponse } from '@angular/common/http';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { Transaction, TransactionsSummary } from '../../data-access/transaction.model';
import { TransactionsApi } from '../../data-access/transactions.api';
import { TransactionsListComponent } from './transactions-list.component';

registerLocaleData(localeEsCo);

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

  async function setup(
    initialItems: Transaction[] = [pendingTransaction()],
    totalCount = initialItems.length,
    summary: TransactionsSummary = SUMMARY
  ) {
    apiMock.list.mockReturnValue(of(pageResponse(initialItems, totalCount)));
    apiMock.summary.mockReturnValue(of(summary));

    await TestBed.configureTestingModule({
      imports: [TransactionsListComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'es-CO' },
        { provide: TransactionsApi, useValue: apiMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionsListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    fixture.detectChanges();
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
    expect(fixture.nativeElement.textContent).toContain('Pendiente');
    expect(fixture.nativeElement.textContent).toContain('Interna');

    // Con una transacción pendiente se activa el refresco automático.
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
    component.onSearchInput({ target: { value: '  Cuenta  ' } } as unknown as Event);
    expect(apiMock.list).not.toHaveBeenCalled();

    await new Promise((resolve) => setTimeout(resolve, 350));

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).toHaveBeenCalledWith(
      expect.objectContaining({ page: 1, pageSize: 10, searchTerm: 'Cuenta' })
    );
    expect(component.page).toBe(1);
    expect(component.searchTerm).toBe('Cuenta');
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

  it('clearing filters cancels a pending debounced search and does not reapply the old term', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onSearchInput({ target: { value: 'cuenta-vieja' } } as unknown as Event);
    component.clearFilters();

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).toHaveBeenLastCalledWith(
      expect.objectContaining({ page: 1, searchTerm: '', status: '' })
    );

    await new Promise((resolve) => setTimeout(resolve, 350));

    expect(apiMock.list).toHaveBeenCalledTimes(1);
    expect(apiMock.list).not.toHaveBeenCalledWith(
      expect.objectContaining({ searchTerm: 'cuenta-vieja' })
    );
    expect(component.searchTerm).toBe('');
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

  it('changes page and resets to the first page when page size changes', async () => {
    await setup();
    apiMock.list.mockClear();

    component.onPageChange({ pageIndex: 1, previousPageIndex: 0, pageSize: 10, length: 30 });
    expect(apiMock.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2, pageSize: 10 }));

    component.onPageChange({ pageIndex: 2, previousPageIndex: 1, pageSize: 25, length: 30 });
    expect(apiMock.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 1, pageSize: 25 }));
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

    await TestBed.configureTestingModule({
      imports: [TransactionsListComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'es-CO' },
        { provide: TransactionsApi, useValue: apiMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionsListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    fixture.detectChanges();

    expect(component.hasPending).toBe(true);
    expect(component.autoRefreshActive).toBe(true);
  });

  it('shows a clear error message when the list cannot be loaded', async () => {
    apiMock.list.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500, error: { detail: 'Kafka broker offline' } }))
    );
    apiMock.summary.mockReturnValue(of(SUMMARY));

    await TestBed.configureTestingModule({
      imports: [TransactionsListComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'es-CO' },
        { provide: TransactionsApi, useValue: apiMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionsListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    fixture.detectChanges();

    expect(component.requestError).toBe(
      'El servicio no está disponible en este momento. Inténtalo de nuevo más tarde.'
    );
    expect(component.transactions).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('No se pudieron cargar las transacciones');
  });

  it('renders an empty state when there are no results', async () => {
    await setup([], 0);

    expect(fixture.nativeElement.textContent).toContain('Aún no hay transacciones');
  });
});
