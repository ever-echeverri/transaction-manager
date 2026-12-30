import { Transaction, TransactionStatus, TransferType } from '../data-access/transaction.model';

export interface SelectOption<T> {
  value: T;
  label: string;
}

export const TRANSFER_TYPE_LABELS: Record<TransferType, string> = {
  Internal: 'Internal',
  External: 'External'
};

export const TRANSACTION_STATUS_LABELS: Record<TransactionStatus, string> = {
  Pending: 'Pending',
  Approved: 'Approved',
  Rejected: 'Rejected'
};

export const TRANSFER_TYPE_OPTIONS: readonly SelectOption<TransferType>[] = [
  { value: 'Internal', label: 'Internal' },
  { value: 'External', label: 'External' }
];

export const STATUS_FILTER_OPTIONS: readonly SelectOption<TransactionStatus | ''>[] = [
  { value: '', label: 'All statuses' },
  { value: 'Pending', label: 'Pending' },
  { value: 'Approved', label: 'Approved' },
  { value: 'Rejected', label: 'Rejected' }
];

export function transferTypeLabel(type: TransferType | string | null | undefined): string {
  if (!type) {
    return '-';
  }
  return TRANSFER_TYPE_LABELS[type as TransferType] ?? String(type);
}

export function transactionStatusLabel(status: TransactionStatus | string | null | undefined): string {
  if (!status) {
    return '-';
  }
  return TRANSACTION_STATUS_LABELS[status as TransactionStatus] ?? String(status);
}

/**
 * Abbreviates a long account identifier for tables: keeps the first 8 and last 4 characters.
 */
export function abbreviateAccountId(value: string | null | undefined): string {
  const id = (value ?? '').trim();
  if (!id) {
    return '-';
  }
  if (id.length <= 12) {
    return id;
  }
  return `${id.slice(0, 8)}…${id.slice(-4)}`;
}

/** Truncates a long text adding an ellipsis; returns a dash when empty. */
export function truncateText(value: string | null | undefined, maxLength = 44): string {
  const text = (value ?? '').trim();
  if (!text) {
    return '-';
  }
  if (text.length <= maxLength) {
    return text;
  }
  return `${text.slice(0, Math.max(1, maxLength - 1)).trimEnd()}…`;
}

/**
 * Translates known anti-fraud rejection reasons into English UX messages.
 * If the text is unknown, it is returned as-is; if no reason exists, indicates none.
 */
export function describeRejectionReason(reason: string | null | undefined): string {
  const raw = (reason ?? '').trim();
  if (!raw) {
    return 'No reason recorded';
  }

  const parts = raw
    .split(',')
    .map((part) => part.trim())
    .filter((part) => part.length > 0);

  const translated = parts.map((part) => {
    const amountMatch = /^Transaction amount cannot exceed:\s*(.+)$/i.exec(part);
    if (amountMatch) {
      return `The transaction amount exceeds the allowed limit of ${amountMatch[1].trim()}.`;
    }
    const dailyMatch = /^Total transactions for the day cannot exceed\s+(.+)$/i.exec(part);
    if (dailyMatch) {
      return `The daily transaction total exceeds the allowed limit of ${dailyMatch[1].trim()}.`;
    }
    return part;
  });

  return translated.join(' ');
}

export type TimelineStepState = 'done' | 'current' | 'pending' | 'rejected';

export interface TransactionTimelineStep {
  key: 'registered' | 'validation' | 'result';
  label: string;
  description: string;
  state: TimelineStepState;
  timestamp: string | null;
}

/** Builds the visual lifecycle for a transaction from its status. */
export function buildTransactionTimeline(
  transaction: Pick<Transaction, 'status' | 'occurredAtUtc' | 'createdAtUtc' | 'updatedAtUtc'>
): TransactionTimelineStep[] {
  const registered: TransactionTimelineStep = {
    key: 'registered',
    label: 'Registered',
    description: 'The transaction was registered and is waiting for validation.',
    state: 'done',
    timestamp: transaction.occurredAtUtc || transaction.createdAtUtc
  };

  if (transaction.status === 'Pending') {
    return [
      registered,
      {
        key: 'validation',
        label: 'Under anti-fraud review',
        description: 'We are checking the transaction against the anti-fraud rules.',
        state: 'current',
        timestamp: null
      },
      {
        key: 'result',
        label: 'Approved or rejected',
        description: 'The result will appear here automatically.',
        state: 'pending',
        timestamp: null
      }
    ];
  }

  const approved = transaction.status === 'Approved';
  return [
    registered,
    {
      key: 'validation',
      label: 'Under anti-fraud review',
      description: 'Anti-fraud validation finished.',
      state: 'done',
      timestamp: null
    },
    {
      key: 'result',
      label: approved ? 'Approved' : 'Rejected',
      description: approved
        ? 'The transaction passed anti-fraud validation.'
        : 'The transaction did not pass anti-fraud validation.',
      state: approved ? 'done' : 'rejected',
      timestamp: transaction.updatedAtUtc
    }
  ];
}
