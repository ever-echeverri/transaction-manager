import { HttpErrorResponse } from '@angular/common/http';
import {
  isApiUnavailableHttpError,
  isNotFoundHttpError,
  mapHttpError,
  transactionNotFoundMessage
} from './http-error.util';

function problem(status: number, body: unknown): HttpErrorResponse {
  return new HttpErrorResponse({ status, error: body, statusText: 'error' });
}

describe('mapHttpError', () => {
  it('maps connection errors to API unavailable message', () => {
    const error = new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' });
    expect(isApiUnavailableHttpError(error)).toBe(true);
    expect(mapHttpError(error)).toBe(
      'The API service is not available. Make sure it is running and try again.'
    );
  });

  it('maps gateway and proxy ECONNREFUSED errors to API unavailable message', () => {
    for (const status of [502, 503, 504]) {
      const error = problem(status, { title: 'Service Unavailable' });
      expect(isApiUnavailableHttpError(error)).toBe(true);
      expect(mapHttpError(error)).toBe(
        'The API service is not available. Make sure it is running and try again.'
      );
    }

    const proxyError = problem(500, 'Error occurred while trying to proxy: ECONNREFUSED');
    expect(isApiUnavailableHttpError(proxyError)).toBe(true);
    expect(mapHttpError(proxyError)).toBe(
      'The API service is not available. Make sure it is running and try again.'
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
    const error = problem(500, {
      detail: 'Kafka broker localhost:9092 connection refused',
      title: 'Internal'
    });
    expect(isApiUnavailableHttpError(error)).toBe(false);
    expect(mapHttpError(error)).toBe('The service is unavailable right now. Please try again later.');
  });

  it('returns a generic message for non-HTTP errors', () => {
    expect(mapHttpError(new Error('boom'))).toBe(
      'The request could not be completed. Please try again.'
    );
  });
});
