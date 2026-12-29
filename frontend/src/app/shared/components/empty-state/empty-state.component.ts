import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

/** Estado vacío o de error reutilizable: icono, título, mensaje y acción opcional. */
@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [MatIconModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="empty-state" [class.empty-state--error]="tone() === 'error'" role="status">
      <div class="empty-state__icon">
        <mat-icon aria-hidden="true">{{ icon() }}</mat-icon>
      </div>
      <h3 class="empty-state__title">{{ title() }}</h3>
      @if (message()) {
        <p class="empty-state__message">{{ message() }}</p>
      }
      @if (actionLabel()) {
        <button mat-stroked-button type="button" class="empty-state__action" (click)="action.emit()">
          @if (actionIcon()) {
            <mat-icon>{{ actionIcon() }}</mat-icon>
          }
          {{ actionLabel() }}
        </button>
      }
    </div>
  `,
  styles: `
    .empty-state {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 8px;
      padding: 40px 20px;
      text-align: center;
    }

    .empty-state__icon {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 56px;
      height: 56px;
      margin-bottom: 4px;
      border-radius: 50%;
      color: #3949ab;
      background: rgba(57, 73, 171, 0.1);
    }

    .empty-state__icon mat-icon {
      font-size: 30px;
      width: 30px;
      height: 30px;
    }

    .empty-state--error .empty-state__icon {
      color: #c62828;
      background: rgba(198, 40, 40, 0.1);
    }

    .empty-state__title {
      margin: 0;
      font-size: 1.05rem;
      font-weight: 600;
      color: #1f2937;
    }

    .empty-state__message {
      margin: 0;
      max-width: 34rem;
      font-size: 0.9rem;
      line-height: 1.5;
      color: rgba(15, 23, 42, 0.68);
    }

    .empty-state__action {
      margin-top: 10px;
    }
  `
})
export class EmptyStateComponent {
  readonly icon = input('inbox');
  readonly title = input.required<string>();
  readonly message = input('');
  readonly actionLabel = input('');
  readonly actionIcon = input('');
  readonly tone = input<'neutral' | 'error'>('neutral');
  readonly action = output<void>();
}
