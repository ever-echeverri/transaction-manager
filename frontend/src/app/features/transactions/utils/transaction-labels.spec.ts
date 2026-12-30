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
  it('maps transfer types and statuses to English labels', () => {
    expect(transferTypeLabel('Internal')).toBe('Internal');
    expect(transferTypeLabel('External')).toBe('External');
    expect(transferTypeLabel(undefined)).toBe('—');
    expect(transferTypeLabel('Unknown type')).toBe('Unknown type');

    expect(transactionStatusLabel('Pending')).toBe('Pending');
    expect(transactionStatusLabel('Approved')).toBe('Approved');
    expect(transactionStatusLabel('Rejected')).toBe('Rejected');
    expect(transactionStatusLabel(null)).toBe('—');
    expect(transactionStatusLabel('Unknown status')).toBe('Unknown status');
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
      'The transaction amount exceeds the allowed limit of 2000.'
    );
    expect(describeRejectionReason('Total transactions for the day cannot exceed 20000')).toBe(
      'The daily transaction total exceeds the allowed limit of 20000.'
    );
    expect(
      describeRejectionReason(
        'Transaction amount cannot exceed: 2000, Total transactions for the day cannot exceed 20000'
      )
    ).toBe(
      'The transaction amount exceeds the allowed limit of 2000. The daily transaction total exceeds the allowed limit of 20000.'
    );
    expect(describeRejectionReason('Other reason')).toBe('Other reason');
    expect(describeRejectionReason(null)).toBe('No reason recorded');
  });

  it('builds a timeline with validation in progress for pending transactions', () => {
    const steps = buildTransactionTimeline({
      status: 'Pending',
      occurredAtUtc: '2026-12-22T15:00:00Z',
      createdAtUtc: '2026-12-22T15:00:01Z',
      updatedAtUtc: null
    });

    expect(steps.map((step) => step.state)).toEqual(['done', 'current', 'pending']);
    expect(steps[1].label).toBe('Under anti-fraud review');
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
    expect(approved[2].label).toBe('Approved');
    expect(approved[2].timestamp).toBe('2026-12-22T15:00:05Z');

    const rejected = buildTransactionTimeline({
      status: 'Rejected',
      occurredAtUtc: '2026-12-22T15:00:00Z',
      createdAtUtc: '2026-12-22T15:00:01Z',
      updatedAtUtc: '2026-12-22T15:00:05Z'
    });
    expect(rejected.map((step) => step.state)).toEqual(['done', 'done', 'rejected']);
    expect(rejected[2].label).toBe('Rejected');
  });

  it('accepts only whitelisted sort fields', () => {
    expect(isTransactionSortBy('amount')).toBe(true);
    expect(isTransactionSortBy('occurredAtUtc')).toBe(true);
    expect(isTransactionSortBy('sourceAccountId')).toBe(false);
    expect(isTransactionSortBy(null)).toBe(false);
  });

  it('keeps the API enum values as string literals', () => {
    expect(transferTypeLabel('Internal')).toBe('Internal');
  });
});
