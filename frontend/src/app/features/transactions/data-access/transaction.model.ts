export type TransferType = 'Internal' | 'External' | 'Payment';

export type TransactionStatus = 'Pending' | 'Approved' | 'Rejected';

export type TransactionSortBy =
  | 'createdAtUtc'
  | 'occurredAtUtc'
  | 'amount'
  | 'status'
  | 'transferType';

export type SortOrder = 'asc' | 'desc';

export interface Transaction {
  id: string;
  sourceAccountId: string;
  targetAccountId: string;
  transferType: TransferType;
  amount: number;
  status: TransactionStatus;
  rejectionReason: string | null;
  occurredAtUtc: string;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface CreateTransactionRequest {
  sourceAccountId: string;
  targetAccountId: string;
  transferType: TransferType;
  amount: number;
}

export interface PagedTransactions {
  items: Transaction[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface TransactionsSummary {
  totalCount: number;
  pendingCount: number;
  approvedCount: number;
  rejectedCount: number;
  totalAmount: number;
  pendingAmount: number;
  approvedAmount: number;
  rejectedAmount: number;
}

export interface TransactionsQuery {
  page: number;
  pageSize: number;
  searchTerm?: string;
  status?: TransactionStatus | '';
  sortBy?: TransactionSortBy;
  sortOrder?: SortOrder;
}

const SORTABLE_FIELDS: readonly TransactionSortBy[] = [
  'createdAtUtc',
  'occurredAtUtc',
  'amount',
  'status',
  'transferType'
];

export function isTransactionSortBy(value: string | null | undefined): value is TransactionSortBy {
  return !!value && (SORTABLE_FIELDS as readonly string[]).includes(value);
}
