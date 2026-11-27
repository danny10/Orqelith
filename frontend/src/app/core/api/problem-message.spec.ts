import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { problemMessage } from './problem-message';
describe('ProblemDetails', () => {
  it('usa el detalle de negocio sin quemarlo', () =>
    expect(
      problemMessage(
        new HttpErrorResponse({ status: 401, error: { detail: 'Mensaje de negocio' } }),
      ),
    ).toBe('Mensaje de negocio'));
  it('no muestra trazas internas', () =>
    expect(
      problemMessage(
        new HttpErrorResponse({ status: 500, error: { detail: 'secret stack' } }),
        'Error seguro',
      ),
    ).toBe('Error seguro'));
  it('utiliza errores de validación', () =>
    expect(
      problemMessage(
        new HttpErrorResponse({
          status: 400,
          error: { errors: { Nombre: ['El nombre es obligatorio'] } },
        }),
      ),
    ).toBe('El nombre es obligatorio'));
});
