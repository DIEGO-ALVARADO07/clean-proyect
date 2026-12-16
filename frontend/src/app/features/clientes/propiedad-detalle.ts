import { DecimalPipe } from '@angular/common';
import { Component, OnInit, TemplateRef, inject, input, signal, viewChild } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatAutocomplete, MatAutocompleteTrigger } from '@angular/material/autocomplete';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatDialog, MatDialogActions, MatDialogContent, MatDialogRef, MatDialogTitle } from '@angular/material/dialog';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged, filter, switchMap } from 'rxjs';
import {
  ClienteResumen, ClienteVinculado, ClientesApi, Propiedad, ROLES_PROPIEDAD, RolEnPropiedad, direccionEnLinea, enlaceMapa,
} from '../../core/api/clientes';
import { Permisos } from '../../core/api/modelos';
import { Sesion } from '../../core/auth/sesion';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { Avisos } from '../../core/ui/avisos';

/** RF-CRM-02 a RF-CRM-04 y RF-CRM-08: la propiedad con sus clientes, superficies y notas. */
@Component({
  selector: 'app-propiedad-detalle',
  imports: [
    ReactiveFormsModule, RouterLink, DecimalPipe, MatButton, MatIconButton, MatIcon, MatProgressBar, MatTooltip, MatFormField,
    MatLabel, MatInput, MatSelect, MatOption, MatCheckbox, MatAutocomplete, MatAutocompleteTrigger, MatDialogTitle,
    MatDialogContent, MatDialogActions, TPipe,
  ],
  template: `
    @if (cargando()) {
      <mat-progress-bar mode="indeterminate" />
    }
    @if (propiedad(); as p) {
      @if (clienteFactura(p); as principal) {
        <a class="volver" [routerLink]="['/clientes', principal.clienteId]"><mat-icon svgIcon="arrow_back" />{{ principal.nombre }}</a>
      }
      <div class="titulo-pagina">
        <div>
          <h1>
            {{ p.direccion }}
            @if (!p.activa) {
              <span class="etiqueta estado-inactivo">{{ 'propiedades.archivada' | t }}</span>
            }
          </h1>
          <div class="sub">{{ linea(p) }}</div>
          <div class="sub">
            {{ 'propiedades.tipo.' + p.tipo | t }}
            @if (p.pisos) {
              · {{ 'propiedades.pisos' | t }}: {{ p.pisos }}
            }
            · {{ p.zonaHoraria ?? ('propiedades.zonaEmpresa' | t) }}
          </div>
        </div>
        <div class="acciones">
          <a matButton="outlined" [href]="mapa(p)" target="_blank" rel="noopener">
            <mat-icon svgIcon="map" />{{ 'propiedades.mapa' | t }}
          </a>
          @if (puedeGestionar) {
            <a matButton="outlined" [routerLink]="['/propiedades', p.id, 'editar']"><mat-icon svgIcon="edit" />{{ 'clientes.editar' | t }}</a>
            <button matButton type="button" [disabled]="enviando()" (click)="cambiarEstado(p)">
              <mat-icon [svgIcon]="p.activa ? 'archive' : 'unarchive'" />
              {{ (p.activa ? 'propiedades.archivar' : 'propiedades.reactivar') | t }}
            </button>
          }
        </div>
      </div>

      <div class="rejilla">
        <section class="seccion">
          <div class="encabezado-seccion">
            <h2>{{ 'propiedades.clientes' | t }}</h2>
            @if (puedeGestionar) {
              <button matButton type="button" (click)="abrirVincular()"><mat-icon svgIcon="link" />{{ 'propiedades.vincular' | t }}</button>
            }
          </div>
          @for (c of p.clientes; track c.clienteId) {
            <div class="cliente">
              <div class="texto">
                <a [routerLink]="['/clientes', c.clienteId]">{{ c.nombre }}</a>
                <span class="sub">
                  {{ 'roles.propiedad.' + c.rol | t }}
                  @if (c.facturarA) {
                    · <span class="etiqueta">{{ 'propiedades.facturarA' | t }}</span>
                  }
                </span>
              </div>
              @if (puedeGestionar) {
                @if (!c.facturarA) {
                  <button
                    matIconButton
                    type="button"
                    [matTooltip]="'propiedades.marcarFacturar' | t"
                    [attr.aria-label]="'propiedades.marcarFacturar' | t"
                    (click)="vincular(c.clienteId, c.rol, true)"
                  >
                    <mat-icon svgIcon="receipt_long" />
                  </button>
                }
                @if (p.clientes.length > 1) {
                  <button
                    matIconButton
                    type="button"
                    [matTooltip]="'propiedades.desvincular' | t"
                    [attr.aria-label]="'propiedades.desvincular' | t"
                    (click)="desvincular(c)"
                  >
                    <mat-icon svgIcon="link_off" />
                  </button>
                }
              }
            </div>
          }
        </section>

        <section class="seccion">
          <h2>{{ 'propiedades.notas' | t }}</h2>
          @for (n of p.notas; track n.id) {
            <div class="nota">
              <span class="etiqueta">{{ 'notas.' + n.tipo | t }}</span>
              @if (n.sensible) {
                <mat-icon svgIcon="lock" class="candado" [matTooltip]="'propiedades.sensible' | t" />
              }
              <span [class.sub]="n.texto === null">{{ n.texto ?? ('propiedades.oculta' | t) }}</span>
            </div>
          } @empty {
            <p class="sub">{{ 'propiedades.sinNotas' | t }}</p>
          }
        </section>

        <section class="seccion ancho">
          <h2>{{ 'propiedades.ficha' | t }}</h2>
          @for (s of p.superficies; track s.id) {
            <div class="superficie">
              <span class="nombre">{{ 'superficies.' + s.tipo | t }}</span>
              <span class="sub">{{ s.material ? ('materiales.' + s.material | t) : '' }}</span>
              <span class="medida">
                @if (s.medida) {
                  {{ s.medida | number: '1.0-2' : traductor.idioma() }} {{ 'unidades.' + s.unidad | t }}
                }
              </span>
              <span class="sub descripcion">{{ s.descripcion }}</span>
            </div>
          } @empty {
            <p class="sub">{{ 'propiedades.sinSuperficies' | t }}</p>
          }
        </section>
      </div>
    }

    <ng-template #dialogoVincular>
      <h2 mat-dialog-title>{{ 'propiedades.vincular' | t }}</h2>
      <mat-dialog-content class="formulario dialogo-vincular">
        <mat-form-field>
          <mat-label>{{ 'propiedades.vincularBuscar' | t }}</mat-label>
          <input matInput [formControl]="buscarCliente" [matAutocomplete]="opciones" />
          <mat-autocomplete #opciones [displayWith]="nombreDe" (optionSelected)="elegido.set($event.option.value)">
            @for (c of candidatos(); track c.id) {
              <mat-option [value]="c">
                {{ c.nombre }}
                @if (c.empresa) {
                  <span class="sub">· {{ c.empresa }}</span>
                }
              </mat-option>
            }
          </mat-autocomplete>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'propiedades.rol' | t }}</mat-label>
          <mat-select [formControl]="rolNuevo">
            @for (r of roles; track r) {
              <mat-option [value]="r">{{ 'roles.propiedad.' + r | t }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-checkbox [formControl]="facturarNuevo">{{ 'propiedades.marcarFacturar' | t }}</mat-checkbox>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" (click)="dialogo?.close()">{{ 'comun.cancelar' | t }}</button>
        <button matButton="filled" type="button" [disabled]="!elegido() || enviando()" (click)="confirmarVinculo()">
          {{ 'propiedades.vincular' | t }}
        </button>
      </mat-dialog-actions>
    </ng-template>
  `,
  styles: `
    .dialogo-vincular {
      overflow: visible;
    }
    .volver {
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      color: var(--mat-sys-primary);
      text-decoration: none;
      margin-bottom: 0.5rem;
    }
    h1 .etiqueta {
      vertical-align: middle;
      margin-left: 0.5rem;
    }
    .acciones {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
    }
    .rejilla {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1rem;
      align-items: start;
    }
    .ancho {
      grid-column: 1 / -1;
    }
    .seccion {
      background: var(--mat-sys-surface);
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 0.75rem;
      padding: 1rem 1.25rem;
    }
    .seccion h2 {
      font-size: 1.05rem;
      margin: 0 0 0.75rem;
    }
    .encabezado-seccion {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .encabezado-seccion h2 {
      margin: 0;
    }
    .cliente {
      display: flex;
      align-items: center;
      gap: 0.25rem;
      padding: 0.4rem 0;
      border-bottom: 1px solid var(--mat-sys-outline-variant);
    }
    .cliente:last-child {
      border-bottom: 0;
    }
    .cliente .texto {
      flex: 1;
      display: flex;
      flex-direction: column;
    }
    .cliente a {
      color: var(--mat-sys-primary);
      font-weight: 600;
      text-decoration: none;
    }
    .nota {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.35rem 0;
    }
    .candado {
      color: var(--mat-sys-tertiary);
      width: 18px;
      height: 18px;
    }
    .superficie {
      display: grid;
      grid-template-columns: 10rem 9rem 8rem 1fr;
      gap: 0.75rem;
      padding: 0.45rem 0;
      border-bottom: 1px solid var(--mat-sys-outline-variant);
    }
    .superficie:last-child {
      border-bottom: 0;
    }
    .superficie .nombre,
    .medida {
      font-weight: 600;
    }
    .sub {
      font-size: 0.85rem;
    }
    @media (max-width: 760px) {
      .rejilla {
        grid-template-columns: 1fr;
      }
      .superficie {
        grid-template-columns: 1fr 1fr;
      }
      .descripcion {
        grid-column: 1 / -1;
      }
    }
  `,
})
export class PropiedadDetalle implements OnInit {
  readonly id = input.required<string>();

  private readonly api = inject(ClientesApi);
  private readonly avisos = inject(Avisos);
  private readonly dialogos = inject(MatDialog);
  protected readonly traductor = inject(Traductor);
  private readonly plantilla = viewChild.required<TemplateRef<unknown>>('dialogoVincular');

  protected readonly puedeGestionar = inject(Sesion).tienePermiso(Permisos.clientesGestionar);
  protected readonly roles = ROLES_PROPIEDAD;
  protected readonly propiedad = signal<Propiedad | null>(null);
  protected readonly cargando = signal(true);
  protected readonly enviando = signal(false);
  protected readonly linea = direccionEnLinea;
  protected readonly mapa = enlaceMapa;

  protected readonly buscarCliente = new FormControl<string | ClienteResumen>('', { nonNullable: true });
  protected readonly rolNuevo = new FormControl<RolEnPropiedad>('inquilino', { nonNullable: true });
  protected readonly facturarNuevo = new FormControl(false, { nonNullable: true });
  protected readonly candidatos = signal<ClienteResumen[]>([]);
  protected readonly elegido = signal<ClienteResumen | null>(null);
  protected dialogo: MatDialogRef<unknown> | null = null;

  constructor() {
    this.buscarCliente.valueChanges
      .pipe(
        filter((v): v is string => typeof v === 'string'),
        debounceTime(250),
        distinctUntilChanged(),
        switchMap((texto) => {
          this.elegido.set(null);
          return this.api.listar({ buscar: texto.trim(), tamano: 8 });
        }),
      )
      .subscribe((p) => {
        const vinculados = new Set(this.propiedad()?.clientes.map((c) => c.clienteId));
        this.candidatos.set(p.items.filter((c) => !vinculados.has(c.id)));
      });
  }

  ngOnInit(): void {
    this.api.propiedad(this.id()).subscribe({
      next: (p) => this.mostrar(p),
      error: (e: unknown) => this.fallo(e),
    });
  }

  protected clienteFactura(p: Propiedad): ClienteVinculado | undefined {
    return p.clientes.find((c) => c.facturarA);
  }

  protected nombreDe = (c: ClienteResumen | string | null): string => (typeof c === 'string' ? c : (c?.nombre ?? ''));

  protected abrirVincular(): void {
    this.buscarCliente.setValue('');
    this.rolNuevo.setValue('inquilino');
    this.facturarNuevo.setValue(false);
    this.elegido.set(null);
    this.dialogo = this.dialogos.open(this.plantilla(), { width: '28rem', maxWidth: '95vw' });
  }

  protected confirmarVinculo(): void {
    const cliente = this.elegido();
    if (!cliente) return;
    this.vincular(cliente.id, this.rolNuevo.value, this.facturarNuevo.value, () => this.dialogo?.close());
  }

  protected vincular(clienteId: string, rol: RolEnPropiedad, facturarA: boolean, alTerminar?: () => void): void {
    this.enviando.set(true);
    this.api.vincular(this.id(), clienteId, rol, facturarA).subscribe({
      next: (p) => {
        this.mostrar(p);
        alTerminar?.();
      },
      error: (e: unknown) => this.fallo(e),
    });
  }

  protected desvincular(c: ClienteVinculado): void {
    this.avisos
      .confirmar({
        mensaje: this.traductor.t('propiedades.confirmarDesvincular', { nombre: c.nombre }),
        aceptar: this.traductor.t('propiedades.desvincular'),
        cancelar: this.traductor.t('comun.cancelar'),
        peligro: true,
      })
      .pipe(
        filter((ok) => ok),
        switchMap(() => {
          this.enviando.set(true);
          return this.api.desvincular(this.id(), c.clienteId);
        }),
      )
      .subscribe({ next: (p) => this.mostrar(p), error: (e: unknown) => this.fallo(e) });
  }

  protected cambiarEstado(p: Propiedad): void {
    const ejecutar = (): void => {
      this.enviando.set(true);
      this.api.cambiarEstadoPropiedad(p.id, !p.activa).subscribe({
        next: (actualizada) => this.mostrar(actualizada),
        error: (e: unknown) => this.fallo(e),
      });
    };
    if (!p.activa) {
      ejecutar();
      return;
    }
    this.avisos
      .confirmar({
        mensaje: this.traductor.t('propiedades.confirmarArchivar'),
        aceptar: this.traductor.t('propiedades.archivar'),
        cancelar: this.traductor.t('comun.cancelar'),
      })
      .subscribe((ok) => ok && ejecutar());
  }

  private mostrar(p: Propiedad): void {
    this.propiedad.set(p);
    this.cargando.set(false);
    this.enviando.set(false);
  }

  private fallo(e: unknown): void {
    this.cargando.set(false);
    this.enviando.set(false);
    this.avisos.error(this.traductor.error(e));
  }
}
