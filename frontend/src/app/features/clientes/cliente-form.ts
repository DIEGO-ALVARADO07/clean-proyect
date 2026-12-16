import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatAutocomplete, MatAutocompleteTrigger } from '@angular/material/autocomplete';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatButtonToggle, MatButtonToggleGroup } from '@angular/material/button-toggle';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatChipGrid, MatChipInput, MatChipInputEvent, MatChipRemove, MatChipRow } from '@angular/material/chips';
import { MatError, MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatOption, MatSelect } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import {
  CanalContacto, Cliente, ClientesApi, Contacto, DatosCliente, FUENTES, FuenteCliente, TipoCliente, formatearTelefono,
  validarTelefono,
} from '../../core/api/clientes';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { Avisos } from '../../core/ui/avisos';
import { CamposDireccion, crearFormDireccion, valorDireccion } from './campos-direccion';

export const CLAVE_ULTIMO_ESTADO = 'direccion.ultimoEstado';

type FormContacto = FormGroup<{
  canal: FormControl<CanalContacto>;
  valor: FormControl<string>;
  etiqueta: FormControl<string>;
  principal: FormControl<boolean>;
  admiteSms: FormControl<boolean>;
}>;

/** RF-CRM-01: crear o editar un cliente con sus contactos y, al crearlo, su primera propiedad. */
@Component({
  selector: 'app-cliente-form',
  imports: [
    ReactiveFormsModule, RouterLink, MatButton, MatIconButton, MatIcon, MatFormField, MatLabel, MatError, MatInput,
    MatSelect, MatOption, MatCheckbox, MatButtonToggleGroup, MatButtonToggle, MatChipGrid, MatChipRow, MatChipInput,
    MatChipRemove, MatAutocomplete, MatAutocompleteTrigger, MatProgressBar, CamposDireccion, TPipe,
  ],
  template: `
    <a class="volver" [routerLink]="id() ? ['/clientes', id()] : ['/clientes']">
      <mat-icon svgIcon="arrow_back" />{{ (id() ? 'clientes.datos' : 'clientes.volver') | t }}
    </a>
    <h1>{{ (id() ? 'clientes.editar' : 'clientes.nuevo') | t }}</h1>
    @if (cargando()) {
      <mat-progress-bar mode="indeterminate" />
    }

    <form [formGroup]="form" (ngSubmit)="guardar()" class="secciones">
      <section class="seccion">
        <h2>{{ 'clientes.datos' | t }}</h2>
        <div class="formulario">
          <mat-button-toggle-group formControlName="tipo" [attr.aria-label]="'clientes.tipo' | t">
            <mat-button-toggle value="persona">{{ 'clientes.tipo.persona' | t }}</mat-button-toggle>
            <mat-button-toggle value="empresa">{{ 'clientes.tipo.empresa' | t }}</mat-button-toggle>
          </mat-button-toggle-group>
          <mat-form-field>
            <mat-label>{{ (form.controls.tipo.value === 'empresa' ? 'clientes.empresa' : 'clientes.nombre') | t }}</mat-label>
            <input matInput formControlName="nombre" autocomplete="off" />
          </mat-form-field>
          @if (form.controls.tipo.value === 'persona') {
            <mat-form-field>
              <mat-label>{{ 'clientes.empresa' | t }}</mat-label>
              <input matInput formControlName="empresa" autocomplete="off" />
            </mat-form-field>
          }
          <mat-form-field>
            <mat-label>{{ 'clientes.fuente' | t }}</mat-label>
            <mat-select formControlName="fuente">
              @for (f of fuentes; track f) {
                <mat-option [value]="f">{{ 'fuentes.' + f | t }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'clientes.etiquetas' | t }}</mat-label>
            <mat-chip-grid #chips>
              @for (e of etiquetas(); track e) {
                <mat-chip-row (removed)="quitarEtiqueta(e)">
                  {{ e }}
                  <button matChipRemove [attr.aria-label]="'clientes.quitar' | t"><mat-icon svgIcon="close" /></button>
                </mat-chip-row>
              }
              <input
                [placeholder]="'clientes.etiquetaNueva' | t"
                [matChipInputFor]="chips"
                [matAutocomplete]="sugeridas"
                [formControl]="etiquetaNueva"
                (matChipInputTokenEnd)="agregarEtiqueta($event)"
              />
            </mat-chip-grid>
            <mat-autocomplete #sugeridas (optionSelected)="elegirEtiqueta($event.option.value)">
              @for (e of sugerencias(); track e) {
                <mat-option [value]="e">{{ e }}</mat-option>
              }
            </mat-autocomplete>
          </mat-form-field>
        </div>
      </section>

      <section class="seccion">
        <h2>{{ 'clientes.contactos' | t }}</h2>
        <div formArrayName="contactos" class="contactos">
          @for (c of contactos.controls; track c; let i = $index) {
            <div class="contacto" [formGroupName]="i">
              <mat-icon class="canal" [svgIcon]="c.controls.canal.value === 'telefono' ? 'call' : 'mail'" />
              <mat-form-field class="valor">
                <mat-label>{{ (c.controls.canal.value === 'telefono' ? 'clientes.telefono' : 'clientes.correo') | t }}</mat-label>
                <input
                  matInput
                  formControlName="valor"
                  [type]="c.controls.canal.value === 'telefono' ? 'tel' : 'email'"
                  [attr.inputmode]="c.controls.canal.value === 'telefono' ? 'tel' : 'email'"
                />
                @if (c.controls.valor.hasError('telefono')) {
                  <mat-error>{{ 'clientes.telefonoInvalido' | t }}</mat-error>
                }
                @if (c.controls.valor.hasError('email')) {
                  <mat-error>{{ 'comun.emailInvalido' | t }}</mat-error>
                }
              </mat-form-field>
              <mat-form-field class="etiqueta-contacto">
                <mat-label>{{ 'clientes.etiquetaContacto' | t }}</mat-label>
                <input matInput formControlName="etiqueta" />
              </mat-form-field>
              <div class="marcas">
                <mat-checkbox formControlName="principal" (change)="marcarPrincipal(i, $event.checked)">
                  {{ 'clientes.principal' | t }}
                </mat-checkbox>
                @if (c.controls.canal.value === 'telefono') {
                  <mat-checkbox formControlName="admiteSms">{{ 'clientes.admiteSms' | t }}</mat-checkbox>
                }
              </div>
              <button matIconButton type="button" [attr.aria-label]="'clientes.quitar' | t" (click)="contactos.removeAt(i)">
                <mat-icon svgIcon="delete" />
              </button>
            </div>
          }
        </div>
        <div class="acciones-linea">
          <button matButton="outlined" type="button" (click)="agregarContacto('telefono')">
            <mat-icon svgIcon="call" />{{ 'clientes.agregarTelefono' | t }}
          </button>
          <button matButton="outlined" type="button" (click)="agregarContacto('correo')">
            <mat-icon svgIcon="mail" />{{ 'clientes.agregarCorreo' | t }}
          </button>
        </div>
      </section>

      @if (!id()) {
        <section class="seccion">
          <h2>{{ 'clientes.primeraPropiedad' | t }}</h2>
          <mat-checkbox [formControl]="conPropiedad">{{ 'clientes.conPropiedad' | t }}</mat-checkbox>
          @if (conPropiedad.value) {
            <p class="sub">{{ 'clientes.primeraPropiedadAyuda' | t }}</p>
            <app-campos-direccion [form]="direccion" />
          }
        </section>
      }

      <section class="seccion">
        <div class="formulario">
          <mat-form-field>
            <mat-label>{{ 'clientes.direccionFacturacion' | t }}</mat-label>
            <input matInput formControlName="direccionFacturacion" />
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'clientes.notas' | t }}</mat-label>
            <textarea matInput rows="3" formControlName="notas"></textarea>
          </mat-form-field>
        </div>
      </section>

      @if (error()) {
        <div class="mensaje mensaje-error" role="alert">{{ error() }}</div>
      }
      <div class="acciones-linea fin">
        <a matButton [routerLink]="id() ? ['/clientes', id()] : ['/clientes']">{{ 'comun.cancelar' | t }}</a>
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
      max-width: 52rem;
    }
    .seccion {
      background: var(--mat-sys-surface);
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 0.75rem;
      padding: 1rem 1.25rem 1.25rem;
    }
    .seccion h2 {
      font-size: 1.05rem;
      margin: 0 0 0.75rem;
    }
    .contactos {
      display: grid;
      gap: 0.75rem;
      margin-bottom: 0.75rem;
    }
    .contacto {
      display: grid;
      grid-template-columns: auto 2fr 1.3fr auto auto;
      gap: 0.5rem 0.75rem;
      align-items: center;
    }
    .canal {
      color: var(--mat-sys-on-surface-variant);
    }
    .marcas {
      display: flex;
      flex-direction: column;
    }
    .acciones-linea {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
    }
    .fin {
      justify-content: flex-end;
    }
    @media (max-width: 720px) {
      .contacto {
        grid-template-columns: auto 1fr auto;
        padding-bottom: 0.75rem;
        border-bottom: 1px solid var(--mat-sys-outline-variant);
      }
      .etiqueta-contacto,
      .marcas {
        grid-column: 2 / 3;
      }
    }
  `,
})
export class ClienteForm implements OnInit {
  /** Del parámetro de la ruta (clientes/:id/editar); vacío al crear. */
  readonly id = input<string>();

  private readonly api = inject(ClientesApi);
  private readonly avisos = inject(Avisos);
  private readonly traductor = inject(Traductor);
  private readonly router = inject(Router);

  protected readonly fuentes = FUENTES;
  protected readonly cargando = signal(false);
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly etiquetas = signal<string[]>([]);
  protected readonly sugerencias = signal<string[]>([]);
  private todasLasEtiquetas: string[] = [];

  protected readonly form = new FormGroup({
    tipo: new FormControl<TipoCliente>('persona', { nonNullable: true }),
    nombre: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(150)] }),
    empresa: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(150)] }),
    fuente: new FormControl<FuenteCliente>('referido', { nonNullable: true }),
    direccionFacturacion: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(300)] }),
    notas: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(4000)] }),
    contactos: new FormArray<FormContacto>([]),
  });
  protected readonly etiquetaNueva = new FormControl('', { nonNullable: true });
  protected readonly conPropiedad = new FormControl(true, { nonNullable: true });
  protected readonly direccion = crearFormDireccion(localStorage.getItem(CLAVE_ULTIMO_ESTADO) ?? '');

  protected get contactos(): FormArray<FormContacto> {
    return this.form.controls.contactos;
  }

  constructor() {
    this.etiquetaNueva.valueChanges.subscribe((texto) => this.filtrarSugerencias(texto));
  }

  ngOnInit(): void {
    this.api.etiquetas().subscribe((e) => {
      this.todasLasEtiquetas = e;
      this.filtrarSugerencias('');
    });

    const id = this.id();
    if (!id) {
      this.agregarContacto('telefono');
      this.agregarContacto('correo');
      return;
    }
    this.cargando.set(true);
    this.api.obtener(id).subscribe({
      next: (c) => this.cargar(c),
      error: (e: unknown) => {
        this.cargando.set(false);
        this.avisos.error(this.traductor.error(e));
      },
    });
  }

  protected agregarContacto(canal: CanalContacto, datos?: Contacto): void {
    const primeroDelCanal = !this.contactos.controls.some((c) => c.controls.canal.value === canal);
    this.contactos.push(
      new FormGroup({
        canal: new FormControl(canal, { nonNullable: true }),
        valor: new FormControl(canal === 'telefono' ? formatearTelefono(datos?.valor) : (datos?.valor ?? ''), {
          nonNullable: true,
          validators: canal === 'telefono' ? [validarTelefono] : [Validators.email, Validators.maxLength(150)],
        }),
        etiqueta: new FormControl(datos?.etiqueta ?? '', { nonNullable: true, validators: [Validators.maxLength(30)] }),
        principal: new FormControl(datos?.principal ?? primeroDelCanal, { nonNullable: true }),
        admiteSms: new FormControl(datos?.admiteSms ?? false, { nonNullable: true }),
      }),
    );
  }

  /** Un solo principal por canal. */
  protected marcarPrincipal(indice: number, marcado: boolean): void {
    if (!marcado) return;
    const canal = this.contactos.at(indice).controls.canal.value;
    this.contactos.controls.forEach((c, i) => {
      if (i !== indice && c.controls.canal.value === canal) c.controls.principal.setValue(false);
    });
  }

  protected agregarEtiqueta(evento: MatChipInputEvent): void {
    this.elegirEtiqueta(evento.value);
    evento.chipInput.clear();
  }

  protected elegirEtiqueta(valor: string): void {
    const etiqueta = valor.trim().slice(0, 30);
    if (etiqueta && !this.etiquetas().some((e) => e.toLowerCase() === etiqueta.toLowerCase()) && this.etiquetas().length < 10) {
      this.etiquetas.update((e) => [...e, etiqueta]);
    }
    this.etiquetaNueva.setValue('');
  }

  protected quitarEtiqueta(etiqueta: string): void {
    this.etiquetas.update((e) => e.filter((x) => x !== etiqueta));
  }

  protected guardar(): void {
    const conDireccion = !this.id() && this.conPropiedad.value;
    if (this.form.invalid || (conDireccion && this.direccion.invalid)) {
      this.form.markAllAsTouched();
      this.direccion.markAllAsTouched();
      return;
    }
    this.enviando.set(true);
    this.error.set(null);

    const v = this.form.getRawValue();
    const datos: DatosCliente = {
      tipo: v.tipo,
      nombre: v.nombre.trim(),
      empresa: v.tipo === 'persona' ? v.empresa.trim() || null : null,
      fuente: v.fuente,
      direccionFacturacion: v.direccionFacturacion.trim() || null,
      notas: v.notas.trim() || null,
      etiquetas: this.etiquetas(),
      contactos: v.contactos
        .filter((c) => c.valor.trim())
        .map((c) => ({
          canal: c.canal,
          valor: c.valor.trim(),
          principal: c.principal,
          admiteSms: c.canal === 'telefono' && c.admiteSms,
          etiqueta: c.etiqueta.trim() || null,
        })),
    };

    const id = this.id();
    const peticion = id
      ? this.api.actualizar(id, datos)
      : this.api.crear(datos, conDireccion ? valorDireccion(this.direccion) : null);
    peticion.subscribe({
      next: (c) => {
        if (conDireccion) localStorage.setItem(CLAVE_ULTIMO_ESTADO, this.direccion.controls.estado.value);
        this.avisos.exito(this.traductor.t('clientes.guardado'));
        void this.router.navigate(['/clientes', c.id]);
      },
      error: (e: unknown) => {
        this.error.set(this.traductor.error(e));
        this.enviando.set(false);
      },
    });
  }

  private cargar(c: Cliente): void {
    this.form.patchValue({
      tipo: c.tipo,
      nombre: c.nombre,
      empresa: c.empresa ?? '',
      fuente: c.fuente,
      direccionFacturacion: c.direccionFacturacion ?? '',
      notas: c.notas ?? '',
    });
    this.etiquetas.set(c.etiquetas);
    this.contactos.clear();
    for (const contacto of c.contactos) this.agregarContacto(contacto.canal, contacto);
    this.cargando.set(false);
  }

  private filtrarSugerencias(texto: string): void {
    const t = texto.trim().toLowerCase();
    this.sugerencias.set(
      this.todasLasEtiquetas.filter((e) => !this.etiquetas().includes(e) && e.toLowerCase().includes(t)).slice(0, 8),
    );
  }
}
