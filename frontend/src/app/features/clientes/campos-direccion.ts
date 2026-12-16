import { Component, input } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatError, MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption, MatSelect } from '@angular/material/select';
import { Direccion, ESTADOS_EEUU, PATRON_CODIGO_POSTAL, TipoPropiedad, ZONAS_EEUU } from '../../core/api/clientes';
import { TPipe } from '../../core/i18n/traductor';

export type FormDireccion = FormGroup<{
  direccion: FormControl<string>;
  direccion2: FormControl<string>;
  ciudad: FormControl<string>;
  estado: FormControl<string>;
  codigoPostal: FormControl<string>;
  tipo: FormControl<TipoPropiedad>;
  pisos: FormControl<number | null>;
  zonaHoraria: FormControl<string>;
}>;

/** Formulario de una dirección de EE. UU.; el estado por defecto es el de la empresa. */
export function crearFormDireccion(estado = ''): FormDireccion {
  return new FormGroup({
    direccion: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    direccion2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    ciudad: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(80)] }),
    estado: new FormControl(estado, { nonNullable: true, validators: [Validators.required] }),
    codigoPostal: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(PATRON_CODIGO_POSTAL)],
    }),
    tipo: new FormControl<TipoPropiedad>('residencial', { nonNullable: true }),
    pisos: new FormControl<number | null>(null, [Validators.min(1), Validators.max(100)]),
    zonaHoraria: new FormControl('', { nonNullable: true }),
  });
}

export function valorDireccion(form: FormDireccion): Direccion {
  const v = form.getRawValue();
  return {
    direccion: v.direccion.trim(),
    direccion2: v.direccion2.trim() || null,
    ciudad: v.ciudad.trim(),
    estado: v.estado,
    codigoPostal: v.codigoPostal.trim(),
    tipo: v.tipo,
    pisos: v.pisos || null,
    zonaHoraria: v.zonaHoraria || null,
  };
}

export function cargarDireccion(form: FormDireccion, d: Direccion): void {
  form.setValue({
    direccion: d.direccion,
    direccion2: d.direccion2 ?? '',
    ciudad: d.ciudad,
    estado: d.estado,
    codigoPostal: d.codigoPostal,
    tipo: d.tipo,
    pisos: d.pisos,
    zonaHoraria: d.zonaHoraria ?? '',
  });
}

@Component({
  selector: 'app-campos-direccion',
  imports: [ReactiveFormsModule, MatFormField, MatLabel, MatError, MatInput, MatSelect, MatOption, TPipe],
  template: `
    <div class="campos" [formGroup]="form()">
      <mat-form-field class="completo">
        <mat-label>{{ 'propiedades.direccion' | t }}</mat-label>
        <input matInput formControlName="direccion" autocomplete="address-line1" />
      </mat-form-field>
      <mat-form-field class="completo">
        <mat-label>{{ 'propiedades.direccion2' | t }}</mat-label>
        <input matInput formControlName="direccion2" autocomplete="address-line2" />
      </mat-form-field>
      <mat-form-field>
        <mat-label>{{ 'propiedades.ciudad' | t }}</mat-label>
        <input matInput formControlName="ciudad" autocomplete="address-level2" />
      </mat-form-field>
      <div class="par">
        <mat-form-field>
          <mat-label>{{ 'propiedades.estado' | t }}</mat-label>
          <mat-select formControlName="estado">
            @for (e of estados; track e) {
              <mat-option [value]="e">{{ e }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'propiedades.codigoPostal' | t }}</mat-label>
          <input matInput formControlName="codigoPostal" inputmode="numeric" autocomplete="postal-code" />
          @if (form().controls.codigoPostal.hasError('pattern')) {
            <mat-error>{{ 'propiedades.codigoPostalInvalido' | t }}</mat-error>
          }
        </mat-form-field>
      </div>
      <mat-form-field>
        <mat-label>{{ 'propiedades.tipo' | t }}</mat-label>
        <mat-select formControlName="tipo">
          <mat-option value="residencial">{{ 'propiedades.tipo.residencial' | t }}</mat-option>
          <mat-option value="comercial">{{ 'propiedades.tipo.comercial' | t }}</mat-option>
        </mat-select>
      </mat-form-field>
      <div class="par">
        <mat-form-field>
          <mat-label>{{ 'propiedades.pisos' | t }}</mat-label>
          <input matInput type="number" min="1" max="100" formControlName="pisos" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'propiedades.zona' | t }}</mat-label>
          <mat-select formControlName="zonaHoraria">
            <mat-option value="">{{ 'propiedades.zonaEmpresa' | t }}</mat-option>
            @for (z of zonas; track z) {
              <mat-option [value]="z">{{ z }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      </div>
    </div>
  `,
  styles: `
    .campos {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1rem 0.75rem;
    }
    .completo {
      grid-column: 1 / -1;
    }
    .par {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.75rem;
    }
    mat-form-field {
      width: 100%;
    }
    @media (max-width: 640px) {
      .campos {
        grid-template-columns: 1fr;
      }
    }
  `,
})
export class CamposDireccion {
  readonly form = input.required<FormDireccion>();
  protected readonly estados = ESTADOS_EEUU;
  protected readonly zonas = ZONAS_EEUU;
}
