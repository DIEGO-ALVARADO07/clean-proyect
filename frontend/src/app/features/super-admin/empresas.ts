import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, TemplateRef, inject, signal, viewChild } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatDialog, MatDialogActions, MatDialogContent, MatDialogRef, MatDialogTitle } from '@angular/material/dialog';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CrearEmpresa, Empresa, EstadoEmpresa } from '../../core/api/modelos';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { Avisos } from '../../core/ui/avisos';
import { CampoPassword } from '../../shared/campo-password';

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
  imports: [
    ReactiveFormsModule, DatePipe, MatButton, MatIcon, MatFormField, MatLabel, MatInput, MatSelect, MatOption,
    MatTableModule, MatProgressBar, MatDialogTitle, MatDialogContent, MatDialogActions, CampoPassword, TPipe,
  ],
  template: `
    <div class="titulo-pagina">
      <h1>{{ 'empresas.titulo' | t }}</h1>
      <button matButton="filled" (click)="abrir()"><mat-icon svgIcon="add" />{{ 'empresas.nueva' | t }}</button>
    </div>

    <div class="tabla">
      @if (cargando()) {
        <mat-progress-bar mode="indeterminate" />
      }
      <table mat-table [dataSource]="empresas()">
        <ng-container matColumnDef="nombre">
          <th mat-header-cell *matHeaderCellDef>{{ 'empresas.nombre' | t }}</th>
          <td mat-cell *matCellDef="let e">{{ e.nombreComercial }}</td>
        </ng-container>
        <ng-container matColumnDef="estadoEeuu">
          <th mat-header-cell *matHeaderCellDef>{{ 'empresas.estadoEeuu' | t }}</th>
          <td mat-cell *matCellDef="let e">{{ e.estadoEeuu ?? '—' }}</td>
        </ng-container>
        <ng-container matColumnDef="plan">
          <th mat-header-cell *matHeaderCellDef>{{ 'empresas.plan' | t }}</th>
          <td mat-cell *matCellDef="let e">{{ e.plan }}</td>
        </ng-container>
        <ng-container matColumnDef="usuarios">
          <th mat-header-cell *matHeaderCellDef>{{ 'empresas.usuarios' | t }}</th>
          <td mat-cell *matCellDef="let e">{{ e.usuarios }}</td>
        </ng-container>
        <ng-container matColumnDef="estado">
          <th mat-header-cell *matHeaderCellDef>{{ 'empresas.estado' | t }}</th>
          <td mat-cell *matCellDef="let e"><span class="etiqueta" [class]="'estado-' + e.estado">{{ estado(e.estado) }}</span></td>
        </ng-container>
        <ng-container matColumnDef="creada">
          <th mat-header-cell *matHeaderCellDef>{{ 'empresas.creada' | t }}</th>
          <td mat-cell *matCellDef="let e">{{ e.creadoEn | date: 'mediumDate' : undefined : traductor.idioma() }}</td>
        </ng-container>
        <ng-container matColumnDef="acciones">
          <th mat-header-cell *matHeaderCellDef></th>
          <td mat-cell *matCellDef="let e" class="derecha">
            @if (e.estado === 'activo') {
              <button matButton class="peligro-texto" (click)="suspender(e)">{{ 'empresas.suspender' | t }}</button>
            } @else if (e.estado === 'suspendido') {
              <button matButton (click)="cambiar(e, 'reactivar')">{{ 'empresas.reactivar' | t }}</button>
            }
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columnas"></tr>
        <tr mat-row *matRowDef="let fila; columns: columnas"></tr>
        <tr class="mat-row" *matNoDataRow>
          <td class="mat-cell sin-datos" [attr.colspan]="columnas.length">{{ cargando() ? '' : ('empresas.vacio' | t) }}</td>
        </tr>
      </table>
    </div>

    <ng-template #formulario>
      <h2 mat-dialog-title>{{ 'empresas.nueva' | t }}</h2>
      <form [formGroup]="form" (ngSubmit)="crear()">
        <mat-dialog-content class="formulario">
          <mat-form-field>
            <mat-label>{{ 'empresas.nombre' | t }}</mat-label>
            <input matInput formControlName="nombreComercial" />
          </mat-form-field>
          <div class="dos-columnas">
            <mat-form-field>
              <mat-label>{{ 'empresas.estadoEeuu' | t }}</mat-label>
              <input matInput formControlName="estadoEeuu" maxlength="2" placeholder="FL" />
            </mat-form-field>
            <mat-form-field>
              <mat-label>{{ 'empresas.plan' | t }}</mat-label>
              <mat-select formControlName="planCodigo">
                @for (p of planes; track p) {
                  <mat-option [value]="p">{{ p }}</mat-option>
                }
              </mat-select>
            </mat-form-field>
          </div>
          <div class="dos-columnas">
            <mat-form-field>
              <mat-label>{{ 'empresas.zona' | t }}</mat-label>
              <mat-select formControlName="zonaHoraria">
                @for (z of zonas; track z) {
                  <mat-option [value]="z">{{ z }}</mat-option>
                }
              </mat-select>
            </mat-form-field>
            <mat-form-field>
              <mat-label>{{ 'empresas.idioma' | t }}</mat-label>
              <mat-select formControlName="idioma">
                <mat-option value="en">{{ 'idioma.en' | t }}</mat-option>
                <mat-option value="es">{{ 'idioma.es' | t }}</mat-option>
              </mat-select>
            </mat-form-field>
          </div>

          <h3>{{ 'empresas.dueno' | t }}</h3>
          <mat-form-field>
            <mat-label>{{ 'empresas.duenoNombre' | t }}</mat-label>
            <input matInput formControlName="duenoNombre" />
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'empresas.duenoEmail' | t }}</mat-label>
            <input matInput type="email" formControlName="duenoEmail" />
          </mat-form-field>
          <app-campo-password [control]="form.controls.duenoPassword" [etiqueta]="'empresas.duenoPassword' | t"
            inputId="duenoPassword" autocompletar="new-password" [ayuda]="'invitacion.reglas' | t" />

          @if (error()) {
            <div class="mensaje mensaje-error" role="alert">{{ error() }}</div>
          }
        </mat-dialog-content>
        <mat-dialog-actions align="end">
          <button matButton type="button" (click)="dialogo?.close()">{{ 'comun.cancelar' | t }}</button>
          <button matButton="filled" type="submit" [disabled]="form.invalid || enviando()">{{ 'comun.guardar' | t }}</button>
        </mat-dialog-actions>
      </form>
    </ng-template>
  `,
})
export class Empresas {
  private readonly http = inject(HttpClient);
  private readonly avisos = inject(Avisos);
  private readonly dialogos = inject(MatDialog);
  protected readonly traductor = inject(Traductor);
  private readonly plantilla = viewChild.required<TemplateRef<unknown>>('formulario');

  protected readonly columnas = ['nombre', 'estadoEeuu', 'plan', 'usuarios', 'estado', 'creada', 'acciones'];
  protected readonly empresas = signal<Empresa[]>([]);
  protected readonly cargando = signal(true);
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected dialogo: MatDialogRef<unknown> | null = null;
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

  protected estado = (e: EstadoEmpresa) => this.traductor.t(`estados.${e}`);

  protected abrir(): void {
    this.form.reset();
    this.error.set(null);
    this.dialogo = this.dialogos.open(this.plantilla(), { width: '34rem', maxWidth: '95vw' });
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
        this.dialogo?.close();
        this.avisos.exito(this.traductor.t('empresas.creadaOk'));
        this.cargar();
      },
      error: (e: unknown) => {
        this.error.set(this.traductor.error(e));
        this.enviando.set(false);
      },
    });
  }

  protected suspender(empresa: Empresa): void {
    this.avisos
      .confirmar({
        mensaje: this.traductor.t('empresas.confirmarSuspender', { nombre: empresa.nombreComercial }),
        aceptar: this.traductor.t('empresas.suspender'),
        cancelar: this.traductor.t('comun.cancelar'),
        peligro: true,
      })
      .subscribe((ok) => {
        if (ok) this.cambiar(empresa, 'suspender');
      });
  }

  protected cambiar(empresa: Empresa, accion: 'suspender' | 'reactivar'): void {
    this.http.post(`/api/v1/admin/empresas/${empresa.id}/${accion}`, null).subscribe({
      next: () => this.cargar(),
      error: (e: unknown) => this.avisos.error(this.traductor.error(e)),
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
        this.avisos.error(this.traductor.error(e));
      },
    });
  }
}
