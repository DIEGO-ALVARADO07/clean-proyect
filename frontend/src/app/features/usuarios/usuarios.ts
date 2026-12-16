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
import { CodigoRol, EstadoUsuario, InvitarUsuario, Usuario } from '../../core/api/modelos';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { Avisos } from '../../core/ui/avisos';

/** RF-PLT-04/05: el Dueño ve su equipo e invita a personas de oficina o técnicos. */
@Component({
  selector: 'app-usuarios',
  imports: [
    ReactiveFormsModule, DatePipe, MatButton, MatIcon, MatFormField, MatLabel, MatInput, MatSelect, MatOption,
    MatTableModule, MatProgressBar, MatDialogTitle, MatDialogContent, MatDialogActions, TPipe,
  ],
  template: `
    <div class="titulo-pagina">
      <h1>{{ 'usuarios.titulo' | t }}</h1>
      <button matButton="filled" (click)="abrir()"><mat-icon svgIcon="person_add" />{{ 'usuarios.invitar' | t }}</button>
    </div>

    <div class="tabla">
      @if (cargando()) {
        <mat-progress-bar mode="indeterminate" />
      }
      <table mat-table [dataSource]="usuarios()">
        <ng-container matColumnDef="nombre">
          <th mat-header-cell *matHeaderCellDef>{{ 'usuarios.nombre' | t }}</th>
          <td mat-cell *matCellDef="let u">{{ u.nombre }}</td>
        </ng-container>
        <ng-container matColumnDef="email">
          <th mat-header-cell *matHeaderCellDef>{{ 'usuarios.email' | t }}</th>
          <td mat-cell *matCellDef="let u">{{ u.email }}</td>
        </ng-container>
        <ng-container matColumnDef="rol">
          <th mat-header-cell *matHeaderCellDef>{{ 'usuarios.rol' | t }}</th>
          <td mat-cell *matCellDef="let u">
            @for (r of u.roles; track r) {
              <span class="etiqueta">{{ rol(r) }}</span>
            }
          </td>
        </ng-container>
        <ng-container matColumnDef="estado">
          <th mat-header-cell *matHeaderCellDef>{{ 'usuarios.estado' | t }}</th>
          <td mat-cell *matCellDef="let u"><span class="etiqueta" [class]="'estado-' + u.estado">{{ estado(u.estado) }}</span></td>
        </ng-container>
        <ng-container matColumnDef="ultimoAcceso">
          <th mat-header-cell *matHeaderCellDef>{{ 'usuarios.ultimoAcceso' | t }}</th>
          <td mat-cell *matCellDef="let u">
            {{ u.ultimoAcceso ? (u.ultimoAcceso | date: 'short' : undefined : traductor.idioma()) : ('usuarios.nunca' | t) }}
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columnas"></tr>
        <tr mat-row *matRowDef="let fila; columns: columnas"></tr>
        <tr class="mat-row" *matNoDataRow>
          <td class="mat-cell sin-datos" [attr.colspan]="columnas.length">{{ cargando() ? '' : ('usuarios.vacio' | t) }}</td>
        </tr>
      </table>
    </div>

    <ng-template #formulario>
      <h2 mat-dialog-title>{{ 'usuarios.invitar' | t }}</h2>
      <form [formGroup]="form" (ngSubmit)="invitar()">
        <mat-dialog-content class="formulario">
          <mat-form-field>
            <mat-label>{{ 'usuarios.nombre' | t }}</mat-label>
            <input matInput formControlName="nombre" />
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'usuarios.email' | t }}</mat-label>
            <input matInput type="email" formControlName="email" />
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'usuarios.rol' | t }}</mat-label>
            <mat-select formControlName="rol">
              <mat-option value="OFICINA">{{ 'roles.OFICINA' | t }}</mat-option>
              <mat-option value="TECNICO">{{ 'roles.TECNICO' | t }}</mat-option>
            </mat-select>
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'usuarios.idioma' | t }}</mat-label>
            <mat-select formControlName="idioma">
              <mat-option value="en">{{ 'idioma.en' | t }}</mat-option>
              <mat-option value="es">{{ 'idioma.es' | t }}</mat-option>
            </mat-select>
          </mat-form-field>
          @if (error()) {
            <div class="mensaje mensaje-error" role="alert">{{ error() }}</div>
          }
        </mat-dialog-content>
        <mat-dialog-actions align="end">
          <button matButton type="button" (click)="dialogo?.close()">{{ 'comun.cancelar' | t }}</button>
          <button matButton="filled" type="submit" [disabled]="form.invalid || enviando()">{{ 'usuarios.invitar' | t }}</button>
        </mat-dialog-actions>
      </form>
    </ng-template>
  `,
})
export class Usuarios {
  private readonly http = inject(HttpClient);
  private readonly avisos = inject(Avisos);
  private readonly dialogos = inject(MatDialog);
  protected readonly traductor = inject(Traductor);
  private readonly plantilla = viewChild.required<TemplateRef<unknown>>('formulario');

  protected readonly columnas = ['nombre', 'email', 'rol', 'estado', 'ultimoAcceso'];
  protected readonly usuarios = signal<Usuario[]>([]);
  protected readonly cargando = signal(true);
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected dialogo: MatDialogRef<unknown> | null = null;

  protected readonly form = inject(NonNullableFormBuilder).group({
    nombre: ['', [Validators.required, Validators.maxLength(120)]],
    email: ['', [Validators.required, Validators.email]],
    rol: ['TECNICO' as InvitarUsuario['rol'], Validators.required],
    idioma: ['en' as InvitarUsuario['idioma'], Validators.required],
  });

  constructor() {
    this.cargar();
  }

  protected rol = (codigo: CodigoRol) => this.traductor.t(`roles.${codigo}`);
  protected estado = (e: EstadoUsuario) => this.traductor.t(`estados.${e}`);

  protected abrir(): void {
    this.form.reset();
    this.error.set(null);
    this.dialogo = this.dialogos.open(this.plantilla(), { width: '28rem', maxWidth: '95vw' });
  }

  protected invitar(): void {
    if (this.form.invalid) return;
    this.enviando.set(true);
    this.error.set(null);
    const datos = this.form.getRawValue();
    this.http.post<Usuario>('/api/v1/usuarios/invitaciones', datos).subscribe({
      next: () => {
        this.enviando.set(false);
        this.dialogo?.close();
        this.avisos.exito(this.traductor.t('usuarios.invitado', { email: datos.email }));
        this.cargar();
      },
      error: (e: unknown) => {
        this.error.set(this.traductor.error(e));
        this.enviando.set(false);
      },
    });
  }

  private cargar(): void {
    this.cargando.set(true);
    this.http.get<Usuario[]>('/api/v1/usuarios').subscribe({
      next: (u) => {
        this.usuarios.set(u);
        this.cargando.set(false);
      },
      error: (e: unknown) => {
        this.cargando.set(false);
        this.avisos.error(this.traductor.error(e));
      },
    });
  }
}
