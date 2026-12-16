import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Traductor } from './traductor';

describe('Traductor', () => {
  let traductor: Traductor;

  beforeEach(() => {
    localStorage.clear();
    traductor = TestBed.inject(Traductor);
  });

  it('traduce según el idioma activo y reemplaza valores', () => {
    traductor.usar('en');
    expect(traductor.t('inicio.hola', { nombre: 'Ana' })).toBe('Hi, Ana');

    traductor.usar('es');
    expect(traductor.t('inicio.hola', { nombre: 'Ana' })).toBe('Hola, Ana');
    expect(localStorage.getItem('idioma')).toBe('es');
  });

  it('un idioma desconocido cae en inglés', () => {
    traductor.usar('fr');
    expect(traductor.idioma()).toBe('en');
  });

  it('traduce los errores de la API por su código', () => {
    traductor.usar('en');
    const error = new HttpErrorResponse({ status: 401, error: { code: 'auth.credenciales_invalidas', title: 'Correo o contraseña incorrectos.' } });
    expect(traductor.error(error)).toBe('Wrong email or password.');
  });

  it('si el código no tiene traducción muestra el título del servidor', () => {
    const error = new HttpErrorResponse({ status: 409, error: { code: 'algo.nuevo', title: 'Mensaje del servidor' } });
    expect(traductor.error(error)).toBe('Mensaje del servidor');
  });

  it('sin conexión muestra el error de red', () => {
    traductor.usar('es');
    expect(traductor.error(new HttpErrorResponse({ status: 0 }))).toBe(traductor.t('errores.red'));
  });
});
