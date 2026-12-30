import { provideHttpClient, withXhr } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../../environments/environment';
import { CreateTransactionRequest, Transaction } from './transaction.model';
import { TransactionsApi } from './transactions.api';

function sampleTransaction(overrides: Partial<Transaction> = {}): Transaction {
  return {
    id: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
    sourceAccountId: '11111111-1111-4111-8111-111111111111',
    targetAccountId: '22222222-2222-4222-8222-222222222222',
    transferType: 'Internal',
    amount: 150.5,
    status: 'Pending',
    rejectionReason: null,
    occurredAtUtc: '2026-12-22T15:00:00Z',
    createdAtUtc: '2026-12-22T15:00:01Z',
    updatedAtUtc: null,
    ...overrides
  };
}

describe('TransactionsApi', () => {
  let api: TransactionsApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withXhr()), provideHttpClientTesting()]
    });
    api = TestBed.inject(TransactionsApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('lists transactions with pagination, filters and sorting params', () => {
    const response = {
      items: [sampleTransaction()],
      page: 2,
      pageSize: 25,
      totalCount: 26,
      totalPages: 2
    };

    let received: unknown;
    api
      .list({
        page: 2,
        pageSize: 25,
        searchTerm: '  account  ',
        status: 'Approved',
        sortBy: 'amount',
        sortOrder: 'asc'
      })
      .subscribe((result) => (received = result));

    const req = httpMock.expectOne(
      (request) =>
        request.url === `${environment.apiUrl}/transactions` &&
        request.params.get('page') === '2' &&
        request.params.get('pageSize') === '25' &&
        request.params.get('searchTerm') === 'account' &&
        request.params.get('status') === 'Approved' &&
        request.params.get('sortBy') === 'amount' &&
        request.params.get('sortOrder') === 'asc'
    );
    expect(req.request.method).toBe('GET');
    req.flush(response);

    expect(received).toEqual(response);
  });

  it('sends default sort values and empty filters when omitted', () => {
    api.list({ page: 1, pageSize: 10 }).subscribe();

    const req = httpMock.expectOne(
      (request) =>
        request.url === `${environment.apiUrl}/transactions` &&
        request.params.get('searchTerm') === '' &&
        request.params.get('status') === '' &&
        request.params.get('sortBy') === 'createdAtUtc' &&
        request.params.get('sortOrder') === 'desc'
    );
    expect(req.request.method).toBe('GET');
    req.flush({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 });
  });

  it('gets a transaction by id encoding the identifier', () => {
    const transaction = sampleTransaction();
    let received: Transaction | undefined;
    api.getById('abc/123').subscribe((result) => (received = result));

    const req = httpMock.expectOne(`${environment.apiUrl}/transactions/abc%2F123`);
    expect(req.request.method).toBe('GET');
    req.flush(transaction);

    expect(received?.id).toBe(transaction.id);
  });

  it('posts a new transaction with the contract body', () => {
    const request: CreateTransactionRequest = {
      sourceAccountId: '11111111-1111-4111-8111-111111111111',
      targetAccountId: '22222222-2222-4222-8222-222222222222',
      transferType: 'External',
      amount: 2500.75
    };
    const created = sampleTransaction({ amount: 2500.75, transferType: 'External' });

    let received: Transaction | undefined;
    api.create(request).subscribe((result) => (received = result));

    const req = httpMock.expectOne(`${environment.apiUrl}/transactions`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush(created, { status: 201, statusText: 'Created' });

    expect(received).toEqual(created);
  });

  it('loads the transactions summary', () => {
    const summary = { totalCount: 3, pendingCount: 1, approvedCount: 1, rejectedCount: 1, totalAmount: 1200 };
    let received: unknown;
    api.summary().subscribe((result) => (received = result));

    const req = httpMock.expectOne(`${environment.apiUrl}/transactions/summary`);
    expect(req.request.method).toBe('GET');
    req.flush(summary);

    expect(received).toEqual(summary);
  });
});
