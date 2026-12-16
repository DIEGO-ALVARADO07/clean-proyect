import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { CrearEmpresa, Empresa, EstadoEmpresa } from '../../core/api/modelos';
import { TPipe, Traductor } from '../../core/i18n/traductor';

/** Zonas horarias de EE. UU. continental, Alaska y Hawái (IANA). */
const ZONAS = [
  'America/New_York',
  'America/Chicago',
  'America/Denver',
  'America/Phoenix',
  'America/Los_Angeles',
  'America/Anchorage',
  'Pacific/Honolulu',
];

/** RF-PLT-01/02: el Super Admin da de alta empresas y las suspende o reactiva. */
@Component({
  selector: 'app-empresas',
  imports: [ReactiveFormsModule, DatePipe, Button, Dialog, InputText, Message, Password, Select, TableModule, Tag, TPipe],
  template: `
    <div class="titulo-pagina">
      <h1>{{ 'empresas.titulo' | t }}</h1>
      <p-button icon="pi pi-plus" [label]="'empresas.nueva' | t" (onClick)="abrir()" />
    </div>

    <p-table [value]="empresas()" [loading]="cargando()" [tableStyle]="{ 'min-width': '48rem' }" dataKey="id">
      <ng-template #header>
        <tr>
          <th>{{ 'empresas.nombre' | t }}</th>
          <th>{{ 'empresas.estadoEeuu' | t }}</th>
          <th>{{ 'empresas.plan' | t }}</th>
          <th>{{ 'empresas.usuarios' | t }}</th>
          <th>{{ 'empresas.estado' | t }}</th>
          <th>{{ 'empresas.creada' | t }}</th>
          <th></th>
        </tr>
      </ng-template>
      <ng-template #body let-e>
        <tr>
          <td>{{ e.nombreComercial }}</td>
          <td>{{ e.estadoEeuu ?? '—' }}</td>
          <td>{{ e.plan }}</td>
          <td>{{ e.usuarios }}</td>
          <td><p-tag [value]="estado(e.estado)" [severity]="e.estado === 'activo' ? 'success' : 'danger'" /></td>
          <td>{{ e.creadoEn | date: 'mediumDate' : undefined : traductor.idioma() }}</td>
          <td class="derecha">
            @if (e.estado === 'activo') {
              <p-button [label]="'empresas.suspender' | t" severity="danger" [text]="true" size="small" (onClick)="suspender(e)" />
            } @else if (e.estado === 'suspendido') {
              <p-button [label]="'empresas.reactivar' | t" [text]="true" size="small" (onClick)="cambiar(e, 'reactivar')" />
            }
          </td>
        </tr>
      </ng-template>
      <ng-template #emptymessage>
        <tr><td colspan="7">{{ 'empresas.vacio' | t }}</td></tr>
      </ng-template>
    </p-table>

    <p-dialog [header]="'empresas.nueva' | t" [(visible)]="dialogo" [modal]="true" [style]="{ width: '34rem' }" [breakpoints]="{ '640px': '95vw' }">
      <form [formGroup]="form" (ngSubmit)="crear()" class="formulario">
        <label for="nombre">{{ 'empresas.nombre' | t }}</label>
        <input pInputText id="nombre" formControlName="nombreComercial" fluid />

        <div class="dos-columnas">
          <div class="formulario">
            <label for="estado">{{ 'empresas.estadoEeuu' | t }}</label>
            <input pInputText id="estado" formControlName="estadoEeuu" maxlength="2" placeholder="FL" fluid />
          </div>
          <div class="formulario">
            <label for="plan">{{ 'empresas.plan' | t }}</label>
            <p-select inputId="plan" formControlName="planCodigo" [options]="planes" fluid />
          </div>
        </div>

        <div class="dos-columnas">
          <div class="formulario">
            <label for="zona">{{ 'empresas.zona' | t }}</label>
            <p-select inputId="zona" formControlName="zonaHoraria" [options]="zonas" fluid />
          </div>
          <div class="formulario">
            <label for="idioma">{{ 'empresas.idioma' | t }}</label>
            <p-select inputId="idioma" formControlName="idioma" [options]="idiomas()" optionLabel="etiqueta" optionValue="valor" fluid />
          </div>
        </div>

        <h3>{{ 'empresas.dueno' | t }}</h3>
        <label for="duenoNombre">{{ 'empresas.duenoNombre' | t }}</label>
        <input pInputText id="duenoNombre" formControlName="duenoNombre" fluid />
        <label for="duenoEmail">{{ 'empresas.duenoEmail' | t }}</label>
        <input pInputText id="duenoEmail" type="email" formControlName="duenoEmail" fluid />
        <label for="duenoPassword">{{ 'empresas.duenoPassword' | t }}</label>
        <p-password inputId="duenoPassword" formControlName="duenoPassword" [feedback]="false" [toggleMask]="true"
          autocomplete="new-password" fluid />
        <small class="ayuda">{{ 'invitacion.reglas' | t }}</small>

        @if (error()) {
          <p-message severity="error">{{ error() }}</p-message>
        }
        <div class="botones">
          <p-button [label]="'comun.cancelar' | t" severity="secondary" [text]="true" (onClick)="dialogo = false" />
          <p-button type="submit" [label]="'comun.guardar' | t" [loading]="enviando()" [disabled]="form.invalid" />
        </div>
      </form>
    </p-dialog>
  `,
})
export class Empresas {
  private readonly http = inject(HttpClient);
  private readonly mensajes = inject(MessageService);
  private readonly confirmacion = inject(ConfirmationService);
  protected readonly traductor = inject(Traductor);

  protected readonly empresas = signal<Empresa[]>([]);
  protected readonly cargando = signal(true);
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected dialogo = false;
  protected readonly zonas = ZONAS;
  protected readonly planes = ['STARTER', 'PRO'];

  protected readonly form = inject(NonNullableFormBuilder).group({
    nombreComercial: ['', [Validators.required, Validators.maxLength(150)]],
    estadoEeuu: ['', [Validators.required, Validators.pattern(/^[A-Za-z]{2}$/)]],
    zonaHoraria: ['America/New_York', Validators.required],
    idioma: ['en' as CrearEmpresa['idioma'], Validators.required],
    planCodigo: ['STARTER', Validators.required],
    duenoNombre: ['', Validators.required],
    duenoEmail: ['', [Validators.required, Validators.email]],
    duenoPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  constructor() {
    this.cargar();
  }

  protected idiomas = () => [
    { etiqueta: this.traductor.t('idioma.en'), valor: 'en' },
    { etiqueta: this.traductor.t('idioma.es'), valor: 'es' },
  ];

  protected estado = (e: EstadoEmpresa) => this.traductor.t(`estados.${e}`);

  protected abrir(): void {
    this.form.reset();
    this.error.set(null);
    this.dialogo = true;
  }

  protected crear(): void {
    if (this.form.invalid) return;
    this.enviando.set(true);
    this.error.set(null);
    const datos: CrearEmpresa = { ...this.form.getRawValue() };
    datos.estadoEeuu = datos.estadoEeuu.toUpperCase();
    this.http.post('/api/v1/admin/empresas', datos).subscribe({
      next: () => {
        this.enviando.set(false);
        this.dialogo = false;
        this.mensajes.add({ severity: 'success', summary: this.traductor.t('empresas.creadaOk') });
        this.cargar();
      },
      error: (e: unknown) => {
        this.error.set(this.traductor.error(e));
        this.enviando.set(false);
      },
    });
  }

  protected suspender(empresa: Empresa): void {
    this.confirmacion.confirm({
      message: this.traductor.t('empresas.confirmarSuspender', { nombre: empresa.nombreComercial }),
      acceptLabel: this.traductor.t('empresas.suspender'),
      rejectLabel: this.traductor.t('comun.cancelar'),
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () => this.cambiar(empresa, 'suspender'),
    });
  }

  protected cambiar(empresa: Empresa, accion: 'suspender' | 'reactivar'): void {
    this.http.post(`/api/v1/admin/empresas/${empresa.id}/${accion}`, null).subscribe({
      next: () => this.cargar(),
      error: (e: unknown) => this.mensajes.add({ severity: 'error', summary: this.traductor.error(e) }),
    });
  }

  private cargar(): void {
    this.cargando.set(true);
    this.http.get<Empresa[]>('/api/v1/admin/empresas').subscribe({
      next: (e) => {
        this.empresas.set(e);
        this.cargando.set(false);
      },
      error: (e: unknown) => {
        this.cargando.set(false);
        this.mensajes.add({ severity: 'error', summary: this.traductor.error(e) });
      },
    });
  }
}
