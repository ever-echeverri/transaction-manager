import { Routes } from '@angular/router';

export const TRANSACTIONS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/transactions-list/transactions-list.component').then(
        (m) => m.TransactionsListComponent
      )
  },
  {
    path: 'new',
    loadComponent: () =>
      import('./pages/transaction-create/transaction-create.component').then(
        (m) => m.TransactionCreateComponent
      )
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./pages/transaction-detail/transaction-detail.component').then(
        (m) => m.TransactionDetailComponent
      )
  }
];
