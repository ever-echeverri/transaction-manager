import { HttpErrorResponse } from '@angular/common/http';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, Router, provideRouter } from '@angular/router';
import { Subject, of, throwError } from 'rxjs';
import { PENDING_DETAIL_POLL_MS } from '../../../../core/constants/pagination.constants';
import { Transaction } from '../../data-access/transaction.model';
import { TransactionsApi } from '../../data-access/transactions.api';
import { TransactionDetailComponent } from './transaction-detail.component';

const TRANSACTION_ID = '3fa85f64-5717-4562-b3fc-2c963f66afa6';

function sample(overrides: Partial<Transaction> = {}): Transaction {
  return {
    id: TRANSACTION_ID,
    sourceAccountId: '11111111-1111-4111-8111-111111111111',
    targetAccountId: '22222222-2222-4222-8222-222222222222',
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

describe('TransactionDetailComponent', () => {
  let fixture: ComponentFixture<TransactionDetailComponent>;
  let component: TransactionDetailComponent;
  let snackMock: { open: ReturnType<typeof vi.fn> };
  let apiMock: {
    list: ReturnType<typeof vi.fn>;
    summary: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
  };

  async function setup(getByIdResult: unknown, id: string | null = TRANSACTION_ID) {
    apiMock = {
      list: vi.fn(),
      summary: vi.fn(),
      getById: vi.fn(),
      create: vi.fn()
    };
    snackMock = { open: vi.fn() };
    if (getByIdResult instanceof HttpErrorResponse) {
      apiMock.getById.mockReturnValue(throwError(() => getByIdResult));
    } else {
      apiMock.getById.mockReturnValue(of(getByIdResult as Transaction));
    }

    await TestBed.configureTestingModule({
      imports: [TransactionDetailComponent],
      providers: [
        provideRouter([{ path: 'transactions', children: [] }]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'en-US' },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: { get: () => id } } }
        },
        { provide: TransactionsApi, useValue: apiMock },
        { provide: MatSnackBar, useValue: snackMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionDetailComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    fixture.detectChanges();
  }

  afterEach(() => {
    vi.useRealTimers();
  });

  it('loads a pending transaction and starts automatic polling', async () => {
    await setup(sample());

    expect(apiMock.getById).toHaveBeenCalledWith(TRANSACTION_ID);
    expect(component.transaction?.status).toBe('Pending');
    expect(component.polling).toBe(true);
    expect(component.notFound).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Validating transaction');
    expect(fixture.nativeElement.textContent).toContain('Under anti-fraud review');
    expect(fixture.nativeElement.textContent).toContain('No updates recorded');
  });

  it('highlights the translated rejection reason for rejected transactions', async () => {
    await setup(
      sample({
        status: 'Rejected',
        rejectionReason: 'Transaction amount cannot exceed: 2000',
        updatedAtUtc: '2026-12-22T15:00:05Z'
      })
    );

    expect(component.polling).toBe(false);
    expect(fixture.nativeElement.querySelector('.rejection-alert')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain(
      'The transaction amount exceeds the allowed limit of 2000.'
    );
  });

  it('shows an approved note and the last update date for approved transactions', async () => {
    await setup(
      sample({
        status: 'Approved',
        updatedAtUtc: '2026-12-22T15:00:05Z'
      })
    );

    expect(component.polling).toBe(false);
    expect(fixture.nativeElement.textContent).toContain(
      'The transaction passed anti-fraud validation and was approved.'
    );
    expect(fixture.nativeElement.textContent).toContain('12/22/2026');
  });

  it('shows a no-reason message for rejected transactions without a rejection reason', async () => {
    await setup(sample({ status: 'Rejected', rejectionReason: null, updatedAtUtc: null }));

    expect(component.rejectionDescription(sample({ status: 'Rejected' }))).toBe(
      'No reason recorded'
    );
    expect(fixture.nativeElement.textContent).toContain('No reason recorded');
  });

  it('translates transfer types in the detail view', async () => {
    await setup(sample({ transferType: 'External' }));

    expect(component.typeLabel('External')).toBe('External');
    expect(fixture.nativeElement.textContent).toContain('External');
  });

  it('shows a clear not-found state when the API responds 404', async () => {
    await setup(new HttpErrorResponse({ status: 404, error: { title: 'Not Found' } }));

    expect(component.notFound).toBe(true);
    expect(component.transaction).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Transaction not found');
    expect(fixture.nativeElement.textContent).toContain(
      'No transaction exists with the provided identifier.'
    );
  });

  it('shows a not-found state without calling the API when the identifier is missing', async () => {
    await setup(sample(), null);

    expect(apiMock.getById).not.toHaveBeenCalled();
    expect(component.notFound).toBe(true);
    expect(component.transaction).toBeNull();
    expect(component.errorMessage).toBe('No transaction exists with the provided identifier.');
  });

  it('renders a working back link to the transactions list', async () => {
    await setup(sample());

    const backLink = fixture.nativeElement.querySelector('a.back-link') as HTMLAnchorElement | null;
    expect(backLink).not.toBeNull();
    expect(backLink?.getAttribute('href')).toBe('/transactions');
  });

  it('navigates to the list when requested', async () => {
    await setup(sample());
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.goToList();

    expect(navigateSpy).toHaveBeenCalledWith(['/transactions']);
  });

  it('shows a generic error state when the API fails', async () => {
    await setup(new HttpErrorResponse({ status: 503, error: { detail: 'database down' } }));

    expect(component.notFound).toBe(false);
    expect(component.errorMessage).toBe(
      'The API service is not available. Make sure it is running and try again.'
    );
    expect(fixture.nativeElement.textContent).toContain('Could not load transaction');
  });

  it('retries by reloading when there is no loaded transaction', async () => {
    await setup(new HttpErrorResponse({ status: 503, error: { detail: 'database down' } }));
    apiMock.getById.mockReturnValue(of(sample()));

    component.retry();
    fixture.detectChanges();

    expect(apiMock.getById).toHaveBeenCalledTimes(2);
    expect(component.transaction?.status).toBe('Pending');
    expect(component.notFound).toBe(false);
    expect(component.errorMessage).toBe('');
  });

  it('retries by refreshing when a transaction is already loaded', async () => {
    await setup(sample());
    apiMock.getById.mockReturnValue(
      of(sample({ status: 'Approved', updatedAtUtc: '2026-12-22T15:00:05Z' }))
    );

    component.retry();

    expect(apiMock.getById).toHaveBeenCalledTimes(2);
    expect(component.transaction?.status).toBe('Approved');
    expect(component.polling).toBe(false);
  });

  it('refreshes the transaction and stops polling once it is no longer pending', async () => {
    await setup(sample());
    apiMock.getById.mockReturnValue(
      of(sample({ status: 'Approved', updatedAtUtc: '2026-12-22T15:00:05Z' }))
    );

    component.refresh();

    expect(component.refreshing).toBe(false);
    expect(component.transaction?.status).toBe('Approved');
    expect(component.polling).toBe(false);
    expect(component.lastUpdatedAt).not.toBeNull();
  });

  it('ignores refresh requests while a refresh is already in progress', async () => {
    await setup(sample());
    component.refreshing = true;

    component.refresh();

    expect(apiMock.getById).toHaveBeenCalledTimes(1);
  });

  it('handles a 404 during refresh as not found and stops polling', async () => {
    await setup(sample());
    expect(component.polling).toBe(true);
    apiMock.getById.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 404, error: { title: 'Not Found' } }))
    );

    component.refresh();

    expect(component.polling).toBe(false);
    expect(component.transaction).toBeNull();
    expect(component.notFound).toBe(true);
    expect(component.errorMessage).toBe('No transaction exists with the provided identifier.');
    expect(component.refreshing).toBe(false);
    expect(snackMock.open).not.toHaveBeenCalled();
  });

  it('shows a snackbar error during a non-404 refresh failure', async () => {
    await setup(sample());
    apiMock.getById.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500, error: { detail: 'Kafka broker down' } }))
    );

    component.refresh();

    expect(component.transaction).not.toBeNull();
    expect(component.notFound).toBe(false);
    expect(component.refreshing).toBe(false);
    expect(snackMock.open).toHaveBeenCalledWith(
      'The service is unavailable right now. Please try again later.',
      'Close',
      { duration: 6000, panelClass: ['tm-snack-error'] }
    );
  });

  it('ignores refresh calls when there is no transaction identifier', async () => {
    await setup(sample(), null);
    expect(apiMock.getById).not.toHaveBeenCalled();

    component.refresh();

    expect(apiMock.getById).not.toHaveBeenCalled();
  });

  it('polls pending transactions until they leave the pending state', async () => {
    vi.useFakeTimers();
    await setup(sample());
    expect(component.polling).toBe(true);
    apiMock.getById.mockReturnValue(
      of(sample({ status: 'Approved', updatedAtUtc: '2026-12-22T15:00:05Z' }))
    );

    vi.advanceTimersByTime(PENDING_DETAIL_POLL_MS);
    fixture.detectChanges();

    expect(apiMock.getById).toHaveBeenCalledTimes(2);
    expect(component.transaction?.status).toBe('Approved');
    expect(component.polling).toBe(false);
    expect(component.errorMessage).toBe('');
    expect(component.lastUpdatedAt).not.toBeNull();
  });

  it('handles a 404 during polling by stopping and showing not found', async () => {
    vi.useFakeTimers();
    await setup(sample());
    apiMock.getById.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 404, error: { title: 'Not Found' } }))
    );

    vi.advanceTimersByTime(PENDING_DETAIL_POLL_MS);
    fixture.detectChanges();

    expect(component.polling).toBe(false);
    expect(component.transaction).toBeNull();
    expect(component.notFound).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Transaction not found');
  });

  it('ignores non-404 polling failures and keeps polling', async () => {
    vi.useFakeTimers();
    await setup(sample());
    apiMock.getById.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500, error: { detail: 'temporary' } }))
    );

    vi.advanceTimersByTime(PENDING_DETAIL_POLL_MS);
    fixture.detectChanges();

    expect(component.polling).toBe(true);
    expect(component.transaction?.status).toBe('Pending');
    expect(component.notFound).toBe(false);
    expect(component.errorMessage).toBe('');
  });

  it('does not start a second polling subscription when already polling', async () => {
    vi.useFakeTimers();
    await setup(sample());
    apiMock.getById.mockReturnValue(of(sample()));

    component.refresh();
    expect(apiMock.getById).toHaveBeenCalledTimes(2);

    vi.advanceTimersByTime(PENDING_DETAIL_POLL_MS);
    expect(apiMock.getById).toHaveBeenCalledTimes(3);
    expect(component.polling).toBe(true);
  });

  it('stops polling when the component is destroyed', async () => {
    await setup(sample());
    expect(component.polling).toBe(true);

    fixture.destroy();

    expect(component.polling).toBe(false);
  });

  it('shows the loading spinner while the transaction request is pending', async () => {
    const response = new Subject<Transaction>();
    apiMock = {
      list: vi.fn(),
      summary: vi.fn(),
      getById: vi.fn().mockReturnValue(response),
      create: vi.fn()
    };
    await TestBed.configureTestingModule({
      imports: [TransactionDetailComponent],
      providers: [
        provideRouter([{ path: 'transactions', children: [] }]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'en-US' },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: { get: () => TRANSACTION_ID } } }
        },
        { provide: TransactionsApi, useValue: apiMock },
        { provide: MatSnackBar, useValue: { open: vi.fn() } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionDetailComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    expect(component.isLoading).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Loading transaction details…');

    response.next(sample());
    response.complete();
    fixture.detectChanges();

    expect(component.isLoading).toBe(false);
    expect(component.transaction).not.toBeNull();
  });
});
