import { PATRON_CODIGO_POSTAL, direccionEnLinea, formatearTelefono, telefonoValido } from './clientes';

describe('ayudas de clientes', () => {
  it('acepta teléfonos de EE. UU. con cualquier formato y los internacionales con +', () => {
    expect(telefonoValido('(305) 555-1234')).toBe(true);
    expect(telefonoValido('1-305-555-1234')).toBe(true);
    expect(telefonoValido('+57 300 123 4567')).toBe(true);
    expect(telefonoValido('555-1234')).toBe(false);
    expect(telefonoValido('2-305-555-1234')).toBe(false);
  });

  it('muestra los números de EE. UU. como (305) 555-1234 y deja los demás igual', () => {
    expect(formatearTelefono('+13055551234')).toBe('(305) 555-1234');
    expect(formatearTelefono('+573001234567')).toBe('+573001234567');
    expect(formatearTelefono(null)).toBe('');
  });

  it('valida ZIP de 5 dígitos y ZIP+4', () => {
    expect(PATRON_CODIGO_POSTAL.test('33139')).toBe(true);
    expect(PATRON_CODIGO_POSTAL.test('33139-1234')).toBe(true);
    expect(PATRON_CODIGO_POSTAL.test('3313')).toBe(false);
  });

  it('arma la dirección en una línea sin huecos', () => {
    expect(
      direccionEnLinea({ direccion: '1 Ocean Dr', direccion2: null, ciudad: 'Miami', estado: 'FL', codigoPostal: '33139' }),
    ).toBe('1 Ocean Dr, Miami, FL 33139');
  });
});
