import { HttpErrorResponse } from '@angular/common/http';

const FALLBACK_MESSAGE = 'The request could not be completed. Please try again.';
const API_UNAVAILABLE_MESSAGE =
  'The API service is not available. Make sure it is running and try again.';
const SERVER_MESSAGE = 'The service is unavailable right now. Please try again later.';
const VALIDATION_FALLBACK =
  'The submitted data is not valid. Review the information and try again.';
const NOT_FOUND_MESSAGE = 'The requested information was not found.';
const NOT_FOUND_TRANSACTION = 'No transaction exists with the provided identifier.';

const FIELD_LABELS: Record<string, string> = {
  sourceAccountId: 'source account',
  targetAccountId: 'target account',
  amount: 'amount',
  transferType: 'transfer type'
};

const TECHNICAL_PATTERN =
  /\b(kafka|broker|postgres|postgresql|sql|sqlite|exception|stack ?trace|inner exception|docker|container|localhost|http[s]?:\/\/|npgsql|dbcontext|ef core|migration|connectionstring|host)\b/i;

function translateBackendMessage(message: string, fieldKey?: string): string {
  const raw = message.trim();
  if (raw) {
    if (/greater than 0|greater than zero|must be positive|mayor que/i.test(raw)) {
      return 'Amount must be greater than zero.';
    }
    if (/amount/i.test(raw) && /(exceed|limit|maximum|max)/i.test(raw)) {
      return 'Amount exceeds the allowed limit.';
    }
    if (/(different|distinct|same|equal)/i.test(raw) && /account/i.test(raw)) {
      return 'Source and target accounts must be different.';
    }
    if (/(valid )?guid|uuid|format/i.test(raw) && /account/i.test(raw)) {
      return 'Account must be a valid identifier.';
    }
    if (/empty|required|obligator/i.test(raw) || /must not be empty/i.test(raw)) {
      const label = fieldKey ? FIELD_LABELS[fieldKey] : undefined;
      return label
        ? `The ${label} field is required.`
        : 'Required fields are missing.';
    }
    if (/transfer.?type/i.test(raw)) {
      return 'The selected transfer type is not valid.';
    }
    if (!TECHNICAL_PATTERN.test(raw)) {
      return raw;
    }
  }
  if (fieldKey && FIELD_LABELS[fieldKey]) {
    return `Check the value entered for the ${FIELD_LABELS[fieldKey]}.`;
  }
  return VALIDATION_FALLBACK;
}

function extractValidationMessages(error: HttpErrorResponse): string[] {
  const body = error.error;
  if (!body || typeof body !== 'object') {
    return [];
  }
  const record = body as Record<string, unknown>;
  const messages: string[] = [];
  const errors = record['errors'];

  if (errors && typeof errors === 'object' && !Array.isArray(errors)) {
    for (const [key, value] of Object.entries(errors as Record<string, unknown>)) {
      const values = Array.isArray(value) ? value : [value];
      const first = values.find((item): item is string => typeof item === 'string' && item.trim().length > 0);
      if (first) {
        messages.push(translateBackendMessage(first, key));
      }
    }
  } else if (Array.isArray(errors)) {
    for (const item of errors) {
      if (typeof item === 'string' && item.trim().length > 0) {
        messages.push(translateBackendMessage(item));
      }
    }
  }

  if (messages.length === 0) {
    const detail = record['detail'];
    if (typeof detail === 'string' && detail.trim().length > 0) {
      messages.push(translateBackendMessage(detail));
    }
  }

  return Array.from(new Set(messages));
}

export interface MapHttpErrorOptions {
  /** Clear message for 404. If omitted, a generic message is used. */
  notFoundMessage?: string;
}

/**
 * Maps an API error to a user-friendly English message.
 * Never exposes infrastructure details or internal server messages.
 */
function errorBodyText(error: HttpErrorResponse): string {
  if (typeof error.error === 'string') {
    return error.error;
  }
  if (error.error && typeof error.error === 'object') {
    try {
      return JSON.stringify(error.error);
    } catch {
      return '';
    }
  }
  return '';
}

/**
 * Indicates whether the API itself cannot be reached (not running, network/CORS failure
 * or gateway/proxy unavailable). Vite dev proxy reports ECONNREFUSED as HTTP 500.
 */
export function isApiUnavailableHttpError(error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse)) {
    return false;
  }
  if ([0, 502, 503, 504].includes(error.status)) {
    return true;
  }
  return /ECONNREFUSED|proxy error/i.test(errorBodyText(error));
}

export function mapHttpError(error: unknown, options?: MapHttpErrorOptions): string {
  if (!(error instanceof HttpErrorResponse)) {
    return FALLBACK_MESSAGE;
  }

  const status = error.status;

  if (isApiUnavailableHttpError(error)) {
    return API_UNAVAILABLE_MESSAGE;
  }

  if (status === 404) {
    return options?.notFoundMessage ?? NOT_FOUND_MESSAGE;
  }

  if (status === 400 || status === 422) {
    const validation = extractValidationMessages(error);
    if (validation.length > 0) {
      return validation.join(' ');
    }
    return VALIDATION_FALLBACK;
  }

  if (status === 401 || status === 403) {
    return 'You do not have permission to perform this action.';
  }

  if (status === 409) {
    return 'The operation could not be completed due to a conflict with the current information.';
  }

  if (status >= 500) {
    return SERVER_MESSAGE;
  }

  return FALLBACK_MESSAGE;
}

/** Indicates whether the error is a 404 HTTP response. */
export function isNotFoundHttpError(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status === 404;
}

export function transactionNotFoundMessage(): string {
  return NOT_FOUND_TRANSACTION;
}
