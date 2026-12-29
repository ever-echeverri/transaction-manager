import { HttpErrorResponse } from '@angular/common/http';
import { isNotFoundHttpError, mapHttpError, transactionNotFoundMessage } from './http-error.util';

function problem(status: number, body: unknown): HttpErrorResponse {
  return new HttpErrorResponse({ status, error: body, statusText: 'error' });
}

describe('mapHttpError', () => {
  it('maps connection errors to a clear message', () => {
    const message = mapHttpError(new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' }));
    expect(message).toBe(
      'Could not connect to the service. Check that the application is available and try again.'
    );
  });

  it('maps 404 responses with custom and generic messages', () => {
    const error = problem(404, { title: 'Not Found' });
    expect(mapHttpError(error, { notFoundMessage: transactionNotFoundMessage() })).toBe(
      'No transaction exists with the provided identifier.'
    );
    expect(mapHttpError(error)).toBe('The requested information was not found.');
    expect(isNotFoundHttpError(error)).toBe(true);
  });

  it('translates ProblemDetails validation errors from fields', () => {
    const error = problem(400, {
      title: 'Invalid input data',
      errors: {
        amount: ['Transaction amount must be greater than zero.'],
        sourceAccountId: ['Source account ID cannot be empty.']
      }
    });

    const message = mapHttpError(error);
    expect(message).toContain('Amount must be greater than zero.');
    expect(message).toContain('The source account field is required.');
  });

  it('translates validation errors from detail without exposing infrastructure', () => {
    expect(mapHttpError(problem(400, { detail: 'Amount must be greater than 0' }))).toBe(
      'Amount must be greater than zero.'
    );
    expect(mapHttpError(problem(400, { detail: 'Npgsql exception at localhost:5435' }))).toBe(
      'The submitted data is not valid. Review the information and try again.'
    );
  });

  it('returns a generic validation message when there is no detail', () => {
    expect(mapHttpError(problem(400, null))).toBe(
      'The submitted data is not valid. Review the information and try again.'
    );
  });

  it('hides server details on 500 responses', () => {
    const message = mapHttpError(
      problem(500, { detail: 'Kafka broker localhost:9092 connection refused', title: 'Internal' })
    );
    expect(message).toBe('The service is unavailable right now. Please try again later.');
  });

  it('returns a generic message for non-HTTP errors', () => {
    expect(mapHttpError(new Error('boom'))).toBe(
      'The request could not be completed. Please try again.'
    );
  });
});
