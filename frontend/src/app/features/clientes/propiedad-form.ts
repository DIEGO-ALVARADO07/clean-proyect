import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatOption, MatSelect } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import {
  ClientesApi, MATERIALES, MaterialSuperficie, Nota, Propiedad, ROLES_PROPIEDAD, RolEnPropiedad, Superficie, TIPOS_NOTA,
  TIPOS_SUPERFICIE, TipoNota, TipoSuperficie, UNIDADES, UnidadMedida,
} from '../../core/api/clientes';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { Avisos } from '../../core/ui/avisos';
import { CamposDireccion, cargarDireccion, crearFormDireccion, valorDireccion } from './campos-direccion';
import { CLAVE_ULTIMO_ESTADO } from './cliente-form';

type FormSuperficie = FormGroup<{
  id: FormControl<string | null>;
  tipo: FormControl<TipoSuperficie>;
  material: FormControl<MaterialSuperficie | null>;
  medida: FormControl<number | null>;
  unidad: FormControl<UnidadMedida>;
  descripcion: FormControl<string>;
}>;

type FormNota = FormGroup<{
  id: FormControl<string | null>;
  tipo: FormControl<TipoNota>;
  texto: FormControl<string>;
  sensible: FormControl<boolean>;
}>;

/** Unidad habitual de cada superficie: área en pie² y largo en pie lineal. */
const UNIDAD_SUGERIDA: Partial<Record<TipoSuperficie, UnidadMedida>> = {
  canaletas: 'pie_lineal',
  cerca: 'pie_lineal',
  ventanas: 'unidad',
};

/**
 * RF-CRM-02 / RF-CRM-04: nueva propiedad de un cliente (?cliente=id) o edición de la dirección y
 * la ficha técnica (superficies medidas y notas de acceso).
 */
@Component({
  selector: 'app-propiedad-form',
  imports: [
    ReactiveFormsModule, RouterLink, MatButton, MatIconButton, MatIcon, MatFormField, MatLabel, MatInput, MatSelect,
    MatOption, MatCheckbox, MatProgressBar, CamposDireccion, TPipe,
  ],
  template: `
    <a class="volver" [routerLink]="volverA()"><mat-icon svgIcon="arrow_back" />{{ 'comun.cancelar' | t }}</a>
    <h1>{{ (id() ? 'propiedades.editar' : 'propiedades.nueva') | t }}</h1>
    @if (nombreCliente()) {
      <p class="sub">{{ 'propiedades.de' | t: { nombre: nombreCliente()! } }}</p>
    }
    @if (cargando()) {
      <mat-progress-bar mode="indeterminate" />
    }

    <form [formGroup]="raiz" (ngSubmit)="guardar()" class="secciones">
      <section class="seccion">
        <h2>{{ 'propiedades.direccion' | t }}</h2>
        <app-campos-direccion [form]="direccion" />
        @if (!id()) {
          <mat-form-field class="rol">
            <mat-label>{{ 'propiedades.rolCliente' | t }}</mat-label>
            <mat-select [formControl]="rol">
              @for (r of roles; track r) {
                <mat-option [value]="r">{{ 'roles.propiedad.' + r | t }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
        }
      </section>

      @if (id()) {
        <section class="seccion">
          <h2>{{ 'propiedades.ficha' | t }}</h2>
          <p class="sub">{{ 'propiedades.fichaAyuda' | t }}</p>
          <div class="filas">
            @for (s of superficies.controls; track s; let i = $index) {
              <div class="fila superficie" [formGroup]="s">
                <mat-form-field>
                  <mat-label>{{ 'propiedades.superficie' | t }}</mat-label>
                  <mat-select formControlName="tipo" (selectionChange)="sugerirUnidad(s)">
                    @for (t of tiposSuperficie; track t) {
                      <mat-option [value]="t">{{ 'superficies.' + t | t }}</mat-option>
                    }
                  </mat-select>
                </mat-form-field>
                <mat-form-field>
                  <mat-label>{{ 'propiedades.material' | t }}</mat-label>
                  <mat-select formControlName="material">
                    <mat-option [value]="null">—</mat-option>
                    @for (m of materiales; track m) {
                      <mat-option [value]="m">{{ 'materiales.' + m | t }}</mat-option>
                    }
                  </mat-select>
                </mat-form-field>
                <mat-form-field>
                  <mat-label>{{ 'propiedades.medida' | t }}</mat-label>
                  <input matInput type="number" min="0" step="any" inputmode="decimal" formControlName="medida" />
                </mat-form-field>
                <mat-form-field>
                  <mat-label>{{ 'propiedades.unidad' | t }}</mat-label>
                  <mat-select formControlName="unidad">
                    @for (u of unidades; track u) {
                      <mat-option [value]="u">{{ 'unidades.' + u | t }}</mat-option>
                    }
                  </mat-select>
                </mat-form-field>
                <mat-form-field class="descripcion">
                  <mat-label>{{ 'propiedades.descripcion' | t }}</mat-label>
                  <input matInput formControlName="descripcion" />
                </mat-form-field>
                <button matIconButton type="button" [attr.aria-label]="'clientes.quitar' | t" (click)="superficies.removeAt(i)">
                  <mat-icon svgIcon="delete" />
                </button>
              </div>
            } @empty {
              <p class="sub">{{ 'propiedades.sinSuperficies' | t }}</p>
            }
          </div>
          <button matButton="outlined" type="button" (click)="agregarSuperficie()">
            <mat-icon svgIcon="add" />{{ 'propiedades.agregarSuperficie' | t }}
          </button>
        </section>

        <section class="seccion">
          <h2>{{ 'propiedades.notas' | t }}</h2>
          <p class="sub">{{ 'propiedades.notasAyuda' | t }}</p>
          <div class="filas">
            @for (n of notas.controls; track n; let i = $index) {
              <div class="fila nota" [formGroup]="n">
                <mat-form-field>
                  <mat-label>{{ 'propiedades.tipoNota' | t }}</mat-label>
                  <mat-select formControlName="tipo">
                    @for (t of tiposNota; track t) {
                      <mat-option [value]="t">{{ 'notas.' + t | t }}</mat-option>
                    }
                  </mat-select>
                </mat-form-field>
                <mat-form-field class="texto">
                  <mat-label>{{ 'propiedades.nota' | t }}</mat-label>
                  <input matInput formControlName="texto" />
                </mat-form-field>
                <mat-checkbox formControlName="sensible">{{ 'propiedades.sensible' | t }}</mat-checkbox>
                <button matIconButton type="button" [attr.aria-label]="'clientes.quitar' | t" (click)="notas.removeAt(i)">
                  <mat-icon svgIcon="delete" />
                </button>
              </div>
            } @empty {
              <p class="sub">{{ 'propiedades.sinNotas' | t }}</p>
            }
          </div>
          <button matButton="outlined" type="button" (click)="agregarNota()">
            <mat-icon svgIcon="add" />{{ 'propiedades.agregarNota' | t }}
          </button>
        </section>
      }

      @if (error()) {
        <div class="mensaje mensaje-error" role="alert">{{ error() }}</div>
      }
      <div class="acciones-linea">
        <a matButton [routerLink]="volverA()">{{ 'comun.cancelar' | t }}</a>
        <button matButton="filled" type="submit" [disabled]="enviando() || cargando()">{{ 'comun.guardar' | t }}</button>
      </div>
    </form>
  `,
  styles: `
    .volver {
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      color: var(--mat-sys-primary);
      text-decoration: none;
      margin-bottom: 0.5rem;
    }
    .secciones {
      display: grid;
      gap: 1rem;
      max-width: 60rem;
    }
    .seccion {
      background: var(--mat-sys-surface);
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 0.75rem;
      padding: 1rem 1.25rem 1.25rem;
    }
    .seccion h2 {
      font-size: 1.05rem;
      margin: 0 0 0.5rem;
    }
    .rol {
      margin-top: 1rem;
      width: 100%;
      max-width: 20rem;
    }
    .filas {
      display: grid;
      gap: 0.75rem;
      margin: 0.75rem 0;
    }
    .fila {
      display: grid;
      gap: 0.5rem 0.75rem;
      align-items: center;
    }
    .superficie {
      grid-template-columns: 1.2fr 1.2fr 0.8fr 0.9fr 1.5fr auto;
    }
    .nota {
      grid-template-columns: 10rem 1fr auto auto;
    }
    mat-form-field {
      width: 100%;
    }
    .acciones-linea {
      display: flex;
      gap: 0.5rem;
      justify-content: flex-end;
    }
    @media (max-width: 760px) {
      .superficie,
      .nota {
        grid-template-columns: 1fr 1fr;
        padding-bottom: 0.75rem;
        border-bottom: 1px solid var(--mat-sys-outline-variant);
      }
      .descripcion,
      .texto {
        grid-column: 1 / -1;
      }
    }
  `,
})
export class PropiedadForm implements OnInit {
  /** Del parámetro de la ruta (propiedades/:id/editar). */
  readonly id = input<string>();
  /** De la consulta (propiedades/nueva?cliente=...). */
  readonly cliente = input<string>();

  private readonly api = inject(ClientesApi);
  private readonly avisos = inject(Avisos);
  private readonly traductor = inject(Traductor);
  private readonly router = inject(Router);

  protected readonly roles = ROLES_PROPIEDAD;
  protected readonly tiposSuperficie = TIPOS_SUPERFICIE;
  protected readonly materiales = MATERIALES;
  protected readonly unidades = UNIDADES;
  protected readonly tiposNota = TIPOS_NOTA;

  protected readonly cargando = signal(false);
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly nombreCliente = signal<string | null>(null);

  protected readonly direccion = crearFormDireccion(localStorage.getItem(CLAVE_ULTIMO_ESTADO) ?? '');
  protected readonly rol = new FormControl<RolEnPropiedad>('dueno', { nonNullable: true });
  protected readonly superficies = new FormArray<FormSuperficie>([]);
  protected readonly notas = new FormArray<FormNota>([]);
  /** Agrupa todo para que el formulario de la página tenga su directiva (y su envío). */
  protected readonly raiz = new FormGroup({ direccion: this.direccion, rol: this.rol, superficies: this.superficies, notas: this.notas });

  ngOnInit(): void {
    const id = this.id();
    const cliente = this.cliente();
    if (id) {
      this.cargando.set(true);
      this.api.propiedad(id).subscribe({ next: (p) => this.cargar(p), error: (e: unknown) => this.fallo(e) });
    } else if (cliente) {
      this.api.obtener(cliente).subscribe({ next: (c) => this.nombreCliente.set(c.nombre), error: (e: unknown) => this.fallo(e) });
    }
  }

  protected volverA(): unknown[] {
    const id = this.id();
    if (id) return ['/propiedades', id];
    const cliente = this.cliente();
    return cliente ? ['/clientes', cliente] : ['/clientes'];
  }

  protected agregarSuperficie(s?: Superficie): void {
    this.superficies.push(
      new FormGroup({
        id: new FormControl<string | null>(s?.id ?? null),
        tipo: new FormControl<TipoSuperficie>(s?.tipo ?? 'entrada', { nonNullable: true }),
        material: new FormControl<MaterialSuperficie | null>(s?.material ?? null),
        medida: new FormControl<number | null>(s?.medida ?? null, [Validators.min(0.01)]),
        unidad: new FormControl<UnidadMedida>(s?.unidad ?? 'pie2', { nonNullable: true }),
        descripcion: new FormControl(s?.descripcion ?? '', { nonNullable: true, validators: [Validators.maxLength(200)] }),
      }),
    );
  }

  protected sugerirUnidad(s: FormSuperficie): void {
    s.controls.unidad.setValue(UNIDAD_SUGERIDA[s.controls.tipo.value] ?? 'pie2');
  }

  protected agregarNota(n?: Nota): void {
    this.notas.push(
      new FormGroup({
        id: new FormControl<string | null>(n?.id ?? null),
        tipo: new FormControl<TipoNota>(n?.tipo ?? 'acceso', { nonNullable: true }),
        texto: new FormControl(n?.texto ?? '', { nonNullable: true, validators: [Validators.required, Validators.maxLength(1000)] }),
        sensible: new FormControl(n?.sensible ?? false, { nonNullable: true }),
      }),
    );
  }

  protected guardar(): void {
    if (this.direccion.invalid || this.superficies.invalid || this.notas.invalid) {
      this.direccion.markAllAsTouched();
      this.superficies.markAllAsTouched();
      this.notas.markAllAsTouched();
      return;
    }
    const id = this.id();
    const cliente = this.cliente();
    if (!id && !cliente) return;

    this.enviando.set(true);
    this.error.set(null);
    const direccion = valorDireccion(this.direccion);
    const peticion = id
      ? this.api.actualizarPropiedad(
          id,
          direccion,
          this.superficies.getRawValue().map((s) => ({ ...s, descripcion: s.descripcion.trim() || null, medida: s.medida || null })),
          this.notas.getRawValue().map((n) => ({ ...n, texto: n.texto.trim() })),
        )
      : this.api.crearPropiedad(cliente!, this.rol.value, direccion);

    peticion.subscribe({
      next: (p) => {
        localStorage.setItem(CLAVE_ULTIMO_ESTADO, direccion.estado);
        this.avisos.exito(this.traductor.t('propiedades.guardada'));
        void this.router.navigate(['/propiedades', p.id]);
      },
      error: (e: unknown) => {
        this.error.set(this.traductor.error(e));
        this.enviando.set(false);
      },
    });
  }

  private cargar(p: Propiedad): void {
    cargarDireccion(this.direccion, p);
    this.superficies.clear();
    for (const s of p.superficies) this.agregarSuperficie(s);
    this.notas.clear();
    for (const n of p.notas) this.agregarNota(n);
    this.nombreCliente.set(p.clientes.find((c) => c.facturarA)?.nombre ?? null);
    this.cargando.set(false);
  }

  private fallo(e: unknown): void {
    this.cargando.set(false);
    this.avisos.error(this.traductor.error(e));
  }
}
