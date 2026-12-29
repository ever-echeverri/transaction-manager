import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  inject
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { mapHttpError } from '../../../../core/http/http-error.util';
import { uuidValidator } from '../../../../shared/validators/uuid.validator';
import { CreateTransactionRequest, TransferType } from '../../data-access/transaction.model';
import { TransactionsApi } from '../../data-access/transactions.api';
import { TRANSFER_TYPE_OPTIONS } from '../../utils/transaction-labels';

@Component({
  selector: 'app-transaction-create',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule
  ],
  templateUrl: './transaction-create.component.html',
  styleUrl: './transaction-create.component.scss',
  changeDetection: ChangeDetectionStrategy.Eager
})
export class TransactionCreateComponent {
  private readonly api = inject(TransactionsApi);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly transferTypes = TRANSFER_TYPE_OPTIONS;

  readonly form = new FormGroup({
    sourceAccountId: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, uuidValidator]
    }),
    targetAccountId: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, uuidValidator]
    }),
    transferType: new FormControl<TransferType>('Internal', {
      nonNullable: true,
      validators: [Validators.required]
    }),
    amount: new FormControl<number | null>(null, {
      validators: [Validators.required, Validators.min(0.01)]
    })
  });

  submitting = false;
  submitError = '';

  get sourceControl(): FormControl<string> {
    return this.form.controls.sourceAccountId;
  }

  get targetControl(): FormControl<string> {
    return this.form.controls.targetAccountId;
  }

  get transferTypeControl(): FormControl<TransferType> {
    return this.form.controls.transferType;
  }

  get amountControl(): FormControl<number | null> {
    return this.form.controls.amount;
  }

  submit(): void {
    if (this.submitting) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const amount = Number(raw.amount);
    const request: CreateTransactionRequest = {
      sourceAccountId: raw.sourceAccountId.trim().toLowerCase(),
      targetAccountId: raw.targetAccountId.trim().toLowerCase(),
      transferType: raw.transferType,
      amount
    };

    this.submitting = true;
    this.submitError = '';

    this.api
      .create(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (created) => {
          this.submitting = false;
          this.snackBar.open(
            'Transacción registrada. La validación antifraude está en curso.',
            'Cerrar',
            { duration: 5000, panelClass: ['tm-snack-success'] }
          );
          const target = created?.id ? ['/transactions', created.id] : ['/transactions'];
          this.cdr.markForCheck();
          void this.router.navigate(target);
        },
        error: (error: unknown) => {
          this.submitting = false;
          this.submitError = mapHttpError(error);
          this.snackBar.open(this.submitError, 'Cerrar', {
            duration: 7000,
            panelClass: ['tm-snack-error']
          });
          this.cdr.markForCheck();
        }
      });
  }
}
