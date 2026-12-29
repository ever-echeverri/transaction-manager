import { isTransactionSortBy } from '../data-access/transaction.model';
import {
  abbreviateAccountId,
  buildTransactionTimeline,
  describeRejectionReason,
  transactionStatusLabel,
  transferTypeLabel,
  truncateText
} from './transaction-labels';

describe('transaction labels and formatting utilities', () => {
  it('maps transfer types and statuses to Spanish labels', () => {
    expect(transferTypeLabel('Internal')).toBe('Interna');
    expect(transferTypeLabel('External')).toBe('Externa');
    expect(transferTypeLabel('Payment')).toBe('Pago');
    expect(transferTypeLabel(undefined)).toBe('—');

    expect(transactionStatusLabel('Pending')).toBe('Pendiente');
    expect(transactionStatusLabel('Approved')).toBe('Aprobada');
    expect(transactionStatusLabel('Rejected')).toBe('Rechazada');
    expect(transactionStatusLabel(null)).toBe('—');
  });

  it('abbreviates long account identifiers keeping start and end', () => {
    expect(abbreviateAccountId('3fa85f64-5717-4562-b3fc-2c963f66afa6')).toBe('3fa85f64…afa6');
    expect(abbreviateAccountId('short-id')).toBe('short-id');
    expect(abbreviateAccountId('   ')).toBe('—');
    expect(abbreviateAccountId(null)).toBe('—');
  });

  it('truncates long text and handles empty values', () => {
    expect(truncateText('abc', 10)).toBe('abc');
    expect(truncateText(null)).toBe('—');
    expect(truncateText('a'.repeat(60), 20)).toBe(`${'a'.repeat(19)}…`);
  });

  it('translates known antifraud rejection reasons', () => {
    expect(describeRejectionReason('Transaction amount cannot exceed: 2000')).toBe(
      'El monto de la transacción supera el límite permitido de 2000.'
    );
    expect(describeRejectionReason('Total transactions for the day cannot exceed 20000')).toBe(
      'El total de transacciones del día supera el límite permitido de 20000.'
    );
    expect(
      describeRejectionReason(
        'Transaction amount cannot exceed: 2000, Total transactions for the day cannot exceed 20000'
      )
    ).toBe(
      'El monto de la transacción supera el límite permitido de 2000. El total de transacciones del día supera el límite permitido de 20000.'
    );
    expect(describeRejectionReason('Otro motivo')).toBe('Otro motivo');
    expect(describeRejectionReason(null)).toBe('Sin motivo registrado');
  });

  it('builds a timeline with validation in progress for pending transactions', () => {
    const steps = buildTransactionTimeline({
      status: 'Pending',
      occurredAtUtc: '2026-12-22T15:00:00Z',
      createdAtUtc: '2026-12-22T15:00:01Z',
      updatedAtUtc: null
    });

    expect(steps.map((step) => step.state)).toEqual(['done', 'current', 'pending']);
    expect(steps[1].label).toBe('En validación antifraude');
    expect(steps[0].timestamp).toBe('2026-12-22T15:00:00Z');
  });

  it('marks the final step as approved or rejected using updatedAtUtc', () => {
    const approved = buildTransactionTimeline({
      status: 'Approved',
      occurredAtUtc: '2026-12-22T15:00:00Z',
      createdAtUtc: '2026-12-22T15:00:01Z',
      updatedAtUtc: '2026-12-22T15:00:05Z'
    });
    expect(approved.map((step) => step.state)).toEqual(['done', 'done', 'done']);
    expect(approved[2].label).toBe('Aprobada');
    expect(approved[2].timestamp).toBe('2026-12-22T15:00:05Z');

    const rejected = buildTransactionTimeline({
      status: 'Rejected',
      occurredAtUtc: '2026-12-22T15:00:00Z',
      createdAtUtc: '2026-12-22T15:00:01Z',
      updatedAtUtc: '2026-12-22T15:00:05Z'
    });
    expect(rejected.map((step) => step.state)).toEqual(['done', 'done', 'rejected']);
    expect(rejected[2].label).toBe('Rechazada');
  });

  it('accepts only whitelisted sort fields', () => {
    expect(isTransactionSortBy('amount')).toBe(true);
    expect(isTransactionSortBy('occurredAtUtc')).toBe(true);
    expect(isTransactionSortBy('sourceAccountId')).toBe(false);
    expect(isTransactionSortBy(null)).toBe(false);
  });

  it('keeps the API enum values as string literals', () => {
    expect(transferTypeLabel('Internal')).toBe('Interna');
  });
});
