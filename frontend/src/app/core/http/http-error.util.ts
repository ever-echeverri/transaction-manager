import { HttpErrorResponse } from '@angular/common/http';

const FALLBACK_MESSAGE = 'No se pudo completar la solicitud. Inténtalo de nuevo.';
const CONNECTION_MESSAGE =
  'No se pudo conectar con el servicio. Verifica que la aplicación esté disponible e inténtalo de nuevo.';
const SERVER_MESSAGE = 'El servicio no está disponible en este momento. Inténtalo de nuevo más tarde.';
const VALIDATION_FALLBACK = 'Los datos ingresados no son válidos. Revisa la información e inténtalo de nuevo.';
const NOT_FOUND_MESSAGE = 'No se encontró la información solicitada.';
const NOT_FOUND_TRANSACTION = 'No existe una transacción con el identificador indicado.';

const FIELD_LABELS: Record<string, string> = {
  sourceAccountId: 'la cuenta origen',
  targetAccountId: 'la cuenta destino',
  amount: 'el monto',
  transferType: 'el tipo de transferencia'
};

const TECHNICAL_PATTERN =
  /\b(kafka|broker|postgres|postgresql|sql|sqlite|exception|stack ?trace|inner exception|docker|container|localhost|http[s]?:\/\/|npgsql|dbcontext|ef core|migration|connectionstring|host)\b/i;

function translateBackendMessage(message: string, fieldKey?: string): string {
  const raw = message.trim();
  if (raw) {
    if (/greater than 0|greater than zero|must be positive|mayor que/i.test(raw)) {
      return 'El monto debe ser mayor que cero.';
    }
    if (/amount/i.test(raw) && /(exceed|limit|maximum|max)/i.test(raw)) {
      return 'El monto supera el límite permitido.';
    }
    if (/(different|distinct|same|equal|equal)/i.test(raw) && /account/i.test(raw)) {
      return 'La cuenta origen y la cuenta destino deben ser diferentes.';
    }
    if (/(valid )?guid|uuid|format/i.test(raw) && /account/i.test(raw)) {
      return 'La cuenta debe ser un identificador válido.';
    }
    if (/empty|required|obligator/i.test(raw) || /must not be empty/i.test(raw)) {
      const label = fieldKey ? FIELD_LABELS[fieldKey] : undefined;
      return label
        ? `El campo ${label} es obligatorio.`
        : 'Hay campos obligatorios sin diligenciar.';
    }
    if (/transfer.?type/i.test(raw)) {
      return 'El tipo de transferencia seleccionado no es válido.';
    }
    if (!TECHNICAL_PATTERN.test(raw)) {
      return raw;
    }
  }
  if (fieldKey && FIELD_LABELS[fieldKey]) {
    return `Revisa el dato ingresado en ${FIELD_LABELS[fieldKey]}.`;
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
  /** Mensaje claro para 404. Si no se envía, se usa uno genérico. */
  notFoundMessage?: string;
}

/**
 * Traduce un error de la API a un mensaje en español apto para la interfaz.
 * Nunca expone detalles de infraestructura ni mensajes internos del servidor.
 */
export function mapHttpError(error: unknown, options?: MapHttpErrorOptions): string {
  if (!(error instanceof HttpErrorResponse)) {
    return FALLBACK_MESSAGE;
  }

  const status = error.status;

  if (status === 0) {
    return CONNECTION_MESSAGE;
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
    return 'No tienes permiso para realizar esta acción.';
  }

  if (status === 409) {
    return 'La operación no se pudo completar por un conflicto con la información actual.';
  }

  if (status >= 500) {
    return SERVER_MESSAGE;
  }

  return FALLBACK_MESSAGE;
}

/** Indica si el error corresponde a una respuesta 404. */
export function isNotFoundHttpError(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status === 404;
}

export function transactionNotFoundMessage(): string {
  return NOT_FOUND_TRANSACTION;
}
