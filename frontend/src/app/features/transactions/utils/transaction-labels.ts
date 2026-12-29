import { Transaction, TransactionStatus, TransferType } from '../data-access/transaction.model';

export interface SelectOption<T> {
  value: T;
  label: string;
}

export const TRANSFER_TYPE_LABELS: Record<TransferType, string> = {
  Internal: 'Interna',
  External: 'Externa',
  Payment: 'Pago'
};

export const TRANSACTION_STATUS_LABELS: Record<TransactionStatus, string> = {
  Pending: 'Pendiente',
  Approved: 'Aprobada',
  Rejected: 'Rechazada'
};

export const TRANSFER_TYPE_OPTIONS: readonly SelectOption<TransferType>[] = [
  { value: 'Internal', label: 'Interna' },
  { value: 'External', label: 'Externa' },
  { value: 'Payment', label: 'Pago' }
];

export const STATUS_FILTER_OPTIONS: readonly SelectOption<TransactionStatus | ''>[] = [
  { value: '', label: 'Todos los estados' },
  { value: 'Pending', label: 'Pendientes' },
  { value: 'Approved', label: 'Aprobadas' },
  { value: 'Rejected', label: 'Rechazadas' }
];

export function transferTypeLabel(type: TransferType | string | null | undefined): string {
  if (!type) {
    return '—';
  }
  return TRANSFER_TYPE_LABELS[type as TransferType] ?? String(type);
}

export function transactionStatusLabel(status: TransactionStatus | string | null | undefined): string {
  if (!status) {
    return '—';
  }
  return TRANSACTION_STATUS_LABELS[status as TransactionStatus] ?? String(status);
}

/**
 * Abrevia un identificador de cuenta largo para mostrarlo en tablas:
 * conserva los primeros 8 y los últimos 4 caracteres.
 */
export function abbreviateAccountId(value: string | null | undefined): string {
  const id = (value ?? '').trim();
  if (!id) {
    return '—';
  }
  if (id.length <= 12) {
    return id;
  }
  return `${id.slice(0, 8)}…${id.slice(-4)}`;
}

/** Recorta un texto largo agregando elipsis; devuelve un guion si viene vacío. */
export function truncateText(value: string | null | undefined, maxLength = 44): string {
  const text = (value ?? '').trim();
  if (!text) {
    return '—';
  }
  if (text.length <= maxLength) {
    return text;
  }
  return `${text.slice(0, Math.max(1, maxLength - 1)).trimEnd()}…`;
}

/**
 * Traduce al español los motivos de rechazo conocidos de la validación antifraude.
 * Si no reconoce el texto, lo devuelve tal cual; si no hay motivo, indica que no se registró.
 */
export function describeRejectionReason(reason: string | null | undefined): string {
  const raw = (reason ?? '').trim();
  if (!raw) {
    return 'Sin motivo registrado';
  }

  const parts = raw
    .split(',')
    .map((part) => part.trim())
    .filter((part) => part.length > 0);

  const translated = parts.map((part) => {
    const amountMatch = /^Transaction amount cannot exceed:\s*(.+)$/i.exec(part);
    if (amountMatch) {
      return `El monto de la transacción supera el límite permitido de ${amountMatch[1].trim()}.`;
    }
    const dailyMatch = /^Total transactions for the day cannot exceed\s+(.+)$/i.exec(part);
    if (dailyMatch) {
      return `El total de transacciones del día supera el límite permitido de ${dailyMatch[1].trim()}.`;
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

/** Construye el ciclo visual de una transacción a partir de su estado. */
export function buildTransactionTimeline(
  transaction: Pick<Transaction, 'status' | 'occurredAtUtc' | 'createdAtUtc' | 'updatedAtUtc'>
): TransactionTimelineStep[] {
  const registered: TransactionTimelineStep = {
    key: 'registered',
    label: 'Registrada',
    description: 'La transacción fue registrada y quedó en espera de validación.',
    state: 'done',
    timestamp: transaction.occurredAtUtc || transaction.createdAtUtc
  };

  if (transaction.status === 'Pending') {
    return [
      registered,
      {
        key: 'validation',
        label: 'En validación antifraude',
        description: 'Estamos revisando la operación con las reglas antifraude.',
        state: 'current',
        timestamp: null
      },
      {
        key: 'result',
        label: 'Aprobada o rechazada',
        description: 'El resultado aparecerá aquí automáticamente.',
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
      label: 'En validación antifraude',
      description: 'La validación antifraude finalizó.',
      state: 'done',
      timestamp: null
    },
    {
      key: 'result',
      label: approved ? 'Aprobada' : 'Rechazada',
      description: approved
        ? 'La transacción superó la validación antifraude.'
        : 'La transacción no superó la validación antifraude.',
      state: approved ? 'done' : 'rejected',
      timestamp: transaction.updatedAtUtc
    }
  ];
}
