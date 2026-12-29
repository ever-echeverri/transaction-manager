import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  CreateTransactionRequest,
  PagedTransactions,
  Transaction,
  TransactionsQuery,
  TransactionsSummary
} from './transaction.model';

@Injectable({ providedIn: 'root' })
export class TransactionsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/transactions`;

  list(query: TransactionsQuery): Observable<PagedTransactions> {
    const params = new HttpParams()
      .set('page', String(query.page))
      .set('pageSize', String(query.pageSize))
      .set('searchTerm', (query.searchTerm ?? '').trim())
      .set('status', query.status ?? '')
      .set('sortBy', query.sortBy ?? 'createdAtUtc')
      .set('sortOrder', query.sortOrder ?? 'desc');

    return this.http.get<PagedTransactions>(this.baseUrl, { params });
  }

  getById(id: string): Observable<Transaction> {
    return this.http.get<Transaction>(`${this.baseUrl}/${encodeURIComponent(id)}`);
  }

  create(request: CreateTransactionRequest): Observable<Transaction> {
    return this.http.post<Transaction>(this.baseUrl, request);
  }

  summary(): Observable<TransactionsSummary> {
    return this.http.get<TransactionsSummary>(`${this.baseUrl}/summary`);
  }
}
