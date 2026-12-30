import { HttpErrorResponse } from '@angular/common/http';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { Transaction } from '../../data-access/transaction.model';
import { TransactionsApi } from '../../data-access/transactions.api';
import { TransactionCreateComponent } from './transaction-create.component';

const SOURCE_ID = '11111111-1111-4111-8111-111111111111';
const TARGET_ID = '22222222-2222-4222-8222-222222222222';

describe('TransactionCreateComponent', () => {
  let fixture: ComponentFixture<TransactionCreateComponent>;
  let component: TransactionCreateComponent;
  let apiMock: {
    list: ReturnType<typeof vi.fn>;
    summary: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
  };
  let snackMock: { open: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    apiMock = {
      list: vi.fn(),
      summary: vi.fn(),
      getById: vi.fn(),
      create: vi.fn()
    };
    snackMock = { open: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [TransactionCreateComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: LOCALE_ID, useValue: 'en-US' },
        { provide: TransactionsApi, useValue: apiMock },
        { provide: MatSnackBar, useValue: snackMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionCreateComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  function fillValidForm(): void {
    component.form.setValue({
      sourceAccountId: '  11111111-1111-4111-8111-111111111111  ',
      targetAccountId: TARGET_ID.toUpperCase(),
      transferType: 'External',
      amount: 1500.5
    });
  }

  it('validates required fields and UUID format before submitting', () => {
    component.submit();
    fixture.detectChanges();

    expect(component.form.controls.sourceAccountId.touched).toBe(true);
    expect(component.sourceControl.hasError('required')).toBe(true);
    expect(component.targetControl.hasError('required')).toBe(true);
    expect(component.amountControl.hasError('required')).toBe(true);
    expect(apiMock.create).not.toHaveBeenCalled();

    component.sourceControl.setValue('not-a-uuid');
    expect(component.sourceControl.hasError('uuid')).toBe(true);
  });

  it('accepts the same account as source and target when both are valid UUIDs', () => {
    const created: Transaction = {
      id: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
      sourceAccountId: SOURCE_ID,
      targetAccountId: SOURCE_ID,
      transferType: 'Internal',
      amount: 100,
      status: 'Pending',
      rejectionReason: null,
      occurredAtUtc: '2026-12-22T15:00:00Z',
      createdAtUtc: '2026-12-22T15:00:01Z',
      updatedAtUtc: null
    };
    apiMock.create.mockReturnValue(of(created));
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.form.setValue({
      sourceAccountId: SOURCE_ID,
      targetAccountId: SOURCE_ID.toUpperCase(),
      transferType: 'Internal',
      amount: 100
    });

    expect(component.form.valid).toBe(true);
    component.submit();

    expect(apiMock.create).toHaveBeenCalledWith({
      sourceAccountId: SOURCE_ID,
      targetAccountId: SOURCE_ID,
      transferType: 'Internal',
      amount: 100
    });
  });

  it('exposes the transfer type control', () => {
    expect(component.transferTypeControl).toBe(component.form.controls.transferType);
    expect(component.transferTypeControl.value).toBe('Internal');
  });

  it('ignores submit calls while a submission is already in progress', () => {
    apiMock.create.mockReturnValue(of(null));
    fillValidForm();
    component.submitting = true;

    component.submit();

    expect(apiMock.create).not.toHaveBeenCalled();
    expect(component.submitting).toBe(true);
  });

  it('navigates to the list when the created transaction has no identifier', () => {
    apiMock.create.mockReturnValue(of({ ...({} as Transaction) }));
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fillValidForm();
    component.submit();

    expect(snackMock.open).toHaveBeenCalledWith(
      'Transaction registered. Anti-fraud validation is in progress.',
      'Close',
      expect.objectContaining({ panelClass: ['tm-snack-success'] })
    );
    expect(navigateSpy).toHaveBeenCalledWith(['/transactions']);
    expect(component.submitting).toBe(false);
  });

  it('rejects amounts not greater than zero', () => {
    component.amountControl.setValue(0);
    expect(component.amountControl.hasError('min')).toBe(true);
    component.amountControl.setValue(-5);
    expect(component.amountControl.hasError('min')).toBe(true);
    component.amountControl.setValue(0.01);
    expect(component.amountControl.valid).toBe(true);
  });

  it('creates the transaction, shows a success message and navigates to the detail', () => {
    const created: Transaction = {
      id: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
      sourceAccountId: SOURCE_ID,
      targetAccountId: TARGET_ID,
      transferType: 'External',
      amount: 1500.5,
      status: 'Pending',
      rejectionReason: null,
      occurredAtUtc: '2026-12-22T15:00:00Z',
      createdAtUtc: '2026-12-22T15:00:01Z',
      updatedAtUtc: null
    };
    apiMock.create.mockReturnValue(of(created));
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fillValidForm();
    component.submit();

    expect(apiMock.create).toHaveBeenCalledWith({
      sourceAccountId: SOURCE_ID,
      targetAccountId: TARGET_ID,
      transferType: 'External',
      amount: 1500.5
    });
    expect(snackMock.open).toHaveBeenCalledWith(
      'Transaction registered. Anti-fraud validation is in progress.',
      'Close',
      expect.objectContaining({ panelClass: ['tm-snack-success'] })
    );
    expect(navigateSpy).toHaveBeenCalledWith(['/transactions', created.id]);
    expect(component.submitting).toBe(false);
  });

  it('shows the backend validation error without exposing technical details', () => {
    apiMock.create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { title: 'Validation', errors: { amount: ['Amount must be greater than 0'] } }
          })
      )
    );
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fillValidForm();
    component.submit();
    fixture.detectChanges();

    expect(component.submitError).toBe('Amount must be greater than zero.');
    expect(snackMock.open).toHaveBeenCalledWith(
      'Amount must be greater than zero.',
      'Close',
      expect.objectContaining({ panelClass: ['tm-snack-error'] })
    );
    expect(fixture.nativeElement.querySelector('.form-error')).not.toBeNull();
    expect(component.submitting).toBe(false);
  });
});
