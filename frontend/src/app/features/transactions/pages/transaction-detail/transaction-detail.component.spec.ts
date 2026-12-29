import { HttpErrorResponse } from '@angular/common/http';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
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
  let apiMock: {
    list: ReturnType<typeof vi.fn>;
    summary: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
  };

  async function setup(getByIdResult: unknown) {
    apiMock = {
      list: vi.fn(),
      summary: vi.fn(),
      getById: vi.fn(),
      create: vi.fn()
    };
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
          useValue: { snapshot: { paramMap: { get: () => TRANSACTION_ID } } }
        },
        { provide: TransactionsApi, useValue: apiMock },
        { provide: MatSnackBar, useValue: { open: vi.fn() } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionDetailComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    fixture.detectChanges();
  }

  it('loads a pending transaction and starts automatic polling', async () => {
    await setup(sample());

    expect(apiMock.getById).toHaveBeenCalledWith(TRANSACTION_ID);
    expect(component.transaction?.status).toBe('Pending');
    expect(component.polling).toBe(true);
    expect(component.notFound).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Validating transaction');
    expect(fixture.nativeElement.textContent).toContain('Under anti-fraud review');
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

  it('shows a clear not-found state when the API responds 404', async () => {
    await setup(new HttpErrorResponse({ status: 404, error: { title: 'Not Found' } }));

    expect(component.notFound).toBe(true);
    expect(component.transaction).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Transaction not found');
    expect(fixture.nativeElement.textContent).toContain(
      'No transaction exists with the provided identifier.'
    );
  });

  it('renders a working back link to the transactions list', async () => {
    await setup(sample());

    const backLink = fixture.nativeElement.querySelector('a.back-link') as HTMLAnchorElement | null;
    expect(backLink).not.toBeNull();
    expect(backLink?.getAttribute('href')).toBe('/transactions');
  });

  it('shows a generic error state when the API fails', async () => {
    await setup(new HttpErrorResponse({ status: 503, error: { detail: 'database down' } }));

    expect(component.notFound).toBe(false);
    expect(component.errorMessage).toBe(
      'The API service is not available. Make sure it is running and try again.'
    );
    expect(fixture.nativeElement.textContent).toContain('Could not load transaction');
  });
});
