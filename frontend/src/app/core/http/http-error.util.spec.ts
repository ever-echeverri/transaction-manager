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

    const proxyErrorObject = problem(500, { message: 'Proxy Error' });
    expect(isApiUnavailableHttpError(proxyErrorObject)).toBe(true);
  });

  it('treats non-HTTP errors and unserializable bodies as available for analysis', () => {
    expect(isApiUnavailableHttpError(new Error('boom'))).toBe(false);
    expect(isApiUnavailableHttpError(null)).toBe(false);
    expect(isNotFoundHttpError(new Error('boom'))).toBe(false);
    expect(isNotFoundHttpError(problem(500, {}))).toBe(false);

    const circular: Record<string, unknown> = {};
    circular['self'] = circular;
    const circularError = new HttpErrorResponse({ status: 500, error: circular });
    expect(isApiUnavailableHttpError(circularError)).toBe(false);
    expect(mapHttpError(circularError)).toBe(
      'The service is unavailable right now. Please try again later.'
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

  it('supports single string errors, candidate arrays and unknown field labels', () => {
    expect(
      mapHttpError(
        problem(400, {
          errors: {
            amount: 'Transaction amount must be greater than zero.'
          }
        })
      )
    ).toBe('Amount must be greater than zero.');

    expect(
      mapHttpError(
        problem(400, {
          errors: {
            unknownField: ['This field is required']
          }
        })
      )
    ).toBe('Required fields are missing.');

    expect(
      mapHttpError(
        problem(400, {
          errors: {
            amount: ['   ', 42, null]
          }
        })
      )
    ).toBe('The submitted data is not valid. Review the information and try again.');
  });

  it('extracts validation messages from an errors array and deduplicates them', () => {
    const error = problem(400, {
      errors: [
        'Amount must be greater than 0',
        42,
        '   ',
        'Amount must be greater than 0',
        'Field is required',
        'Unknown non technical message'
      ]
    });

    expect(mapHttpError(error)).toBe(
      'Amount must be greater than zero. Required fields are missing. Unknown non technical message'
    );
  });

  it('falls back to the detail when no field errors are present', () => {
    expect(mapHttpError(problem(400, { errors: { amount: [] }, detail: 'Amount must be greater than 0' }))).toBe(
      'Amount must be greater than zero.'
    );
    expect(mapHttpError(problem(400, { detail: 123 }))).toBe(
      'The submitted data is not valid. Review the information and try again.'
    );
    expect(mapHttpError(problem(400, { detail: '   ' }))).toBe(
      'The submitted data is not valid. Review the information and try again.'
    );
  });

  it('translates known validation messages without exposing infrastructure', () => {
    expect(mapHttpError(problem(400, { detail: 'Transaction amount exceeds maximum limit' }))).toBe(
      'Amount exceeds the allowed limit.'
    );
    expect(mapHttpError(problem(400, { detail: 'Source and target accounts must be different' }))).toBe(
      'Source and target accounts must be different.'
    );
    expect(mapHttpError(problem(400, { detail: 'Source account must be a valid UUID' }))).toBe(
      'Account must be a valid identifier.'
    );
    expect(mapHttpError(problem(400, { detail: 'The transfer type is invalid' }))).toBe(
      'The selected transfer type is not valid.'
    );
    expect(mapHttpError(problem(400, { detail: 'Amount value is not acceptable' }))).toBe(
      'Amount value is not acceptable'
    );
    expect(mapHttpError(problem(400, { detail: 'Amount must be greater than 0' }))).toBe(
      'Amount must be greater than zero.'
    );
    expect(mapHttpError(problem(400, { detail: 'Npgsql exception at localhost:5435' }))).toBe(
      'The submitted data is not valid. Review the information and try again.'
    );
  });

  it('maps 422 unprocessable responses through validation messages', () => {
    expect(mapHttpError(problem(422, { detail: 'Amount must be greater than 0' }))).toBe(
      'Amount must be greater than zero.'
    );
    expect(mapHttpError(problem(422, null))).toBe(
      'The submitted data is not valid. Review the information and try again.'
    );
  });

  it('returns a generic validation message when there is no detail', () => {
    expect(mapHttpError(problem(400, null))).toBe(
      'The submitted data is not valid. Review the information and try again.'
    );
  });

  it('maps authorization errors to a permission message', () => {
    expect(mapHttpError(problem(401, { detail: 'Unauthorized' }))).toBe(
      'You do not have permission to perform this action.'
    );
    expect(mapHttpError(problem(403, { detail: 'Forbidden' }))).toBe(
      'You do not have permission to perform this action.'
    );
  });

  it('maps conflict errors to a conflict message', () => {
    expect(mapHttpError(problem(409, { detail: 'Conflict' }))).toBe(
      'The operation could not be completed due to a conflict with the current information.'
    );
  });

  it('maps unknown statuses to the generic fallback message', () => {
    expect(mapHttpError(problem(418, { detail: 'I am a teapot' }))).toBe(
      'The request could not be completed. Please try again.'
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
