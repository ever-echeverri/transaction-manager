import { HttpErrorResponse } from '@angular/common/http';
import { isNotFoundHttpError, mapHttpError, transactionNotFoundMessage } from './http-error.util';

function problem(status: number, body: unknown): HttpErrorResponse {
  return new HttpErrorResponse({ status, error: body, statusText: 'error' });
}

describe('mapHttpError', () => {
  it('maps a connection failure (status 0) to a clear Spanish message', () => {
    const message = mapHttpError(new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' }));
    expect(message).toBe(
      'No se pudo conectar con el servicio. Verifica que la aplicación esté disponible e inténtalo de nuevo.'
    );
  });

  it('uses a specific message for 404 when provided', () => {
    const error = problem(404, { title: 'Not Found' });
    expect(mapHttpError(error, { notFoundMessage: transactionNotFoundMessage() })).toBe(
      'No existe una transacción con el identificador indicado.'
    );
    expect(mapHttpError(error)).toBe('No se encontró la información solicitada.');
    expect(isNotFoundHttpError(error)).toBe(true);
  });

  it('translates ProblemDetails validation errors from fields', () => {
    const error = problem(400, {
      title: 'Validation failed',
      status: 400,
      errors: {
        amount: ['Amount must be greater than 0'],
        targetAccountId: ['Target account must be different from source account'],
        sourceAccountId: ['Source account must be a valid GUID']
      }
    });

    const message = mapHttpError(error);
    expect(message).toContain('El monto debe ser mayor que cero.');
    expect(message).toContain('La cuenta origen y la cuenta destino deben ser diferentes.');
    expect(message).toContain('La cuenta debe ser un identificador válido.');
  });

  it('translates a detail message for 400 and avoids technical content', () => {
    expect(mapHttpError(problem(400, { detail: 'Amount must be greater than 0' }))).toBe(
      'El monto debe ser mayor que cero.'
    );
    expect(mapHttpError(problem(400, { detail: 'Npgsql exception at localhost:5435' }))).toBe(
      'Los datos ingresados no son válidos. Revisa la información e inténtalo de nuevo.'
    );
  });

  it('returns a generic validation message for empty 400 bodies', () => {
    expect(mapHttpError(problem(400, null))).toBe(
      'Los datos ingresados no son válidos. Revisa la información e inténtalo de nuevo.'
    );
  });

  it('never exposes infrastructure details for 500 responses', () => {
    const message = mapHttpError(
      problem(500, { detail: 'Kafka broker localhost:9092 connection refused', title: 'Internal' })
    );
    expect(message).toBe('El servicio no está disponible en este momento. Inténtalo de nuevo más tarde.');
  });

  it('returns a generic message for non-HTTP errors', () => {
    expect(mapHttpError(new Error('boom'))).toBe('No se pudo completar la solicitud. Inténtalo de nuevo.');
  });
});
