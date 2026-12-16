import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatProgressBar } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { Cliente, ClientesApi, TelefonoPipe, direccionEnLinea } from '../../core/api/clientes';
import { Permisos } from '../../core/api/modelos';
import { Sesion } from '../../core/auth/sesion';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { Avisos } from '../../core/ui/avisos';

/** Ficha del cliente: contactos, etiquetas, notas y sus propiedades (RF-CRM-01 / RF-CRM-03). */
@Component({
  selector: 'app-cliente-detalle',
  imports: [RouterLink, DatePipe, MatButton, MatIcon, MatProgressBar, TPipe, TelefonoPipe],
  template: `
    <a class="volver" routerLink="/clientes"><mat-icon svgIcon="arrow_back" />{{ 'clientes.volver' | t }}</a>
    @if (cargando()) {
      <mat-progress-bar mode="indeterminate" />
    }
    @if (cliente(); as c) {
      <div class="titulo-pagina">
        <div>
          <h1>
            {{ c.nombre }}
            @if (!c.activo) {
              <span class="etiqueta estado-inactivo">{{ 'clientes.archivado' | t }}</span>
            }
          </h1>
          <div class="sub">
            {{ 'clientes.tipo.' + c.tipo | t }}@if (c.empresa) { · {{ c.empresa }} } · {{ 'fuentes.' + c.fuente | t }} ·
            {{ 'clientes.cliente' | t: { fecha: (c.creadoEn | date: 'mediumDate' : undefined : traductor.idioma()) ?? '' } }}
          </div>
          <div class="etiquetas">
            @for (e of c.etiquetas; track e) {
              <span class="etiqueta">{{ e }}</span>
            }
          </div>
        </div>
        @if (puedeGestionar) {
          <div class="acciones">
            <a matButton="outlined" [routerLink]="['/clientes', c.id, 'editar']"><mat-icon svgIcon="edit" />{{ 'clientes.editar' | t }}</a>
            <button matButton type="button" (click)="cambiarEstado(c)" [disabled]="enviando()">
              <mat-icon [svgIcon]="c.activo ? 'archive' : 'unarchive'" />
              {{ (c.activo ? 'clientes.archivar' : 'clientes.reactivar') | t }}
            </button>
          </div>
        }
      </div>

      <div class="rejilla">
        <section class="seccion">
          <h2>{{ 'clientes.contactos' | t }}</h2>
          @for (k of c.contactos; track k.id) {
            <div class="contacto">
              <mat-icon [svgIcon]="k.canal === 'telefono' ? 'call' : 'mail'" />
              @if (k.canal === 'telefono') {
                <a [href]="'tel:' + k.valor">{{ k.valor | telefono }}</a>
              } @else {
                <a [href]="'mailto:' + k.valor">{{ k.valor }}</a>
              }
              <span class="sub">
                {{ k.etiqueta }}
                @if (k.principal) {
                  <span class="etiqueta">{{ 'clientes.principal' | t }}</span>
                }
                @if (k.admiteSms) {
                  <span class="etiqueta">SMS</span>
                }
              </span>
            </div>
          } @empty {
            <p class="sub">{{ 'clientes.sinContactos' | t }}</p>
          }
          @if (c.direccionFacturacion) {
            <h3>{{ 'clientes.direccionFacturacion' | t }}</h3>
            <p>{{ c.direccionFacturacion }}</p>
          }
          @if (c.notas) {
            <h3>{{ 'clientes.notas' | t }}</h3>
            <p class="notas">{{ c.notas }}</p>
          }
        </section>

        <section class="seccion">
          <div class="encabezado-seccion">
            <h2>{{ 'clientes.propiedades' | t }}</h2>
            @if (puedeGestionar && c.activo) {
              <a matButton [routerLink]="['/propiedades/nueva']" [queryParams]="{ cliente: c.id }">
                <mat-icon svgIcon="add" />{{ 'clientes.agregarPropiedad' | t }}
              </a>
            }
          </div>
          @for (p of c.propiedades; track p.id) {
            <a class="propiedad" [routerLink]="['/propiedades', p.id]" [class.archivada]="!p.activa">
              <mat-icon svgIcon="home" />
              <span class="texto">
                <span>{{ linea(p) }}</span>
                <span class="sub">
                  {{ 'propiedades.tipo.' + p.tipo | t }} · {{ 'roles.propiedad.' + p.rol | t }}
                  @if (p.facturarA) {
                    · <span class="etiqueta">{{ 'propiedades.facturarA' | t }}</span>
                  }
                  @if (!p.activa) {
                    · {{ 'propiedades.archivada' | t }}
                  }
                </span>
              </span>
            </a>
          } @empty {
            <p class="sub">{{ 'clientes.sinPropiedades' | t }}</p>
          }
        </section>
      </div>
    }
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
    h1 .etiqueta {
      vertical-align: middle;
      margin-left: 0.5rem;
    }
    .etiquetas {
      margin-top: 0.4rem;
    }
    .acciones {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
    }
    .rejilla {
      display: grid;
      grid-template-columns: 1fr 1.3fr;
      gap: 1rem;
      align-items: start;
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
    .contacto {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.35rem 0;
      flex-wrap: wrap;
    }
    .contacto mat-icon,
    .propiedad mat-icon {
      color: var(--mat-sys-on-surface-variant);
    }
    .contacto a {
      color: var(--mat-sys-primary);
      font-weight: 600;
      text-decoration: none;
    }
    .notas {
      white-space: pre-line;
    }
    .propiedad {
      display: flex;
      gap: 0.75rem;
      align-items: flex-start;
      padding: 0.75rem;
      margin-top: 0.5rem;
      border-radius: 0.5rem;
      color: inherit;
      text-decoration: none;
      border: 1px solid var(--mat-sys-outline-variant);
    }
    .propiedad:hover {
      background: var(--mat-sys-surface-container);
    }
    .propiedad.archivada {
      opacity: 0.6;
    }
    .texto {
      display: flex;
      flex-direction: column;
      gap: 0.15rem;
    }
    .sub {
      font-size: 0.85rem;
    }
    @media (max-width: 760px) {
      .rejilla {
        grid-template-columns: 1fr;
      }
    }
  `,
})
export class ClienteDetalle implements OnInit {
  readonly id = input.required<string>();

  private readonly api = inject(ClientesApi);
  private readonly avisos = inject(Avisos);
  protected readonly traductor = inject(Traductor);

  protected readonly puedeGestionar = inject(Sesion).tienePermiso(Permisos.clientesGestionar);
  protected readonly cliente = signal<Cliente | null>(null);
  protected readonly cargando = signal(true);
  protected readonly enviando = signal(false);
  protected readonly linea = direccionEnLinea;

  ngOnInit(): void {
    this.api.obtener(this.id()).subscribe({
      next: (c) => {
        this.cliente.set(c);
        this.cargando.set(false);
      },
      error: (e: unknown) => {
        this.cargando.set(false);
        this.avisos.error(this.traductor.error(e));
      },
    });
  }

  protected cambiarEstado(c: Cliente): void {
    const ejecutar = (): void => {
      this.enviando.set(true);
      this.api.cambiarEstado(c.id, !c.activo).subscribe({
        next: (actualizado) => {
          this.cliente.set(actualizado);
          this.enviando.set(false);
        },
        error: (e: unknown) => {
          this.enviando.set(false);
          this.avisos.error(this.traductor.error(e));
        },
      });
    };
    if (!c.activo) {
      ejecutar();
      return;
    }
    this.avisos
      .confirmar({
        mensaje: this.traductor.t('clientes.confirmarArchivar', { nombre: c.nombre }),
        aceptar: this.traductor.t('clientes.archivar'),
        cancelar: this.traductor.t('comun.cancelar'),
      })
      .subscribe((ok) => ok && ejecutar());
  }
}
