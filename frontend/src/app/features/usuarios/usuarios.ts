import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { CodigoRol, EstadoUsuario, InvitarUsuario, Usuario } from '../../core/api/modelos';
import { TPipe, Traductor } from '../../core/i18n/traductor';

/** RF-PLT-04/05: el Dueño ve su equipo e invita a personas de oficina o técnicos. */
@Component({
  selector: 'app-usuarios',
  imports: [ReactiveFormsModule, DatePipe, Button, Dialog, InputText, Message, Select, TableModule, Tag, TPipe],
  template: `
    <div class="titulo-pagina">
      <h1>{{ 'usuarios.titulo' | t }}</h1>
      <p-button icon="pi pi-user-plus" [label]="'usuarios.invitar' | t" (onClick)="abrir()" />
    </div>

    <p-table [value]="usuarios()" [loading]="cargando()" [tableStyle]="{ 'min-width': '40rem' }" dataKey="id">
      <ng-template #header>
        <tr>
          <th>{{ 'usuarios.nombre' | t }}</th>
          <th>{{ 'usuarios.email' | t }}</th>
          <th>{{ 'usuarios.rol' | t }}</th>
          <th>{{ 'usuarios.estado' | t }}</th>
          <th>{{ 'usuarios.ultimoAcceso' | t }}</th>
        </tr>
      </ng-template>
      <ng-template #body let-u>
        <tr>
          <td>{{ u.nombre }}</td>
          <td>{{ u.email }}</td>
          <td>
            @for (r of u.roles; track r) {
              <p-tag [value]="rol(r)" severity="secondary" />
            }
          </td>
          <td><p-tag [value]="estado(u.estado)" [severity]="severidad(u.estado)" /></td>
          <td>{{ u.ultimoAcceso ? (u.ultimoAcceso | date: 'short' : undefined : traductor.idioma()) : ('usuarios.nunca' | t) }}</td>
        </tr>
      </ng-template>
      <ng-template #emptymessage>
        <tr><td colspan="5">{{ 'usuarios.vacio' | t }}</td></tr>
      </ng-template>
    </p-table>

    <p-dialog [header]="'usuarios.invitar' | t" [(visible)]="dialogo" [modal]="true" [style]="{ width: '28rem' }" [breakpoints]="{ '640px': '95vw' }">
      <form [formGroup]="form" (ngSubmit)="invitar()" class="formulario">
        <label for="nombre">{{ 'usuarios.nombre' | t }}</label>
        <input pInputText id="nombre" formControlName="nombre" fluid />

        <label for="email">{{ 'usuarios.email' | t }}</label>
        <input pInputText id="email" type="email" formControlName="email" fluid />

        <label for="rol">{{ 'usuarios.rol' | t }}</label>
        <p-select inputId="rol" formControlName="rol" [options]="rolesInvitables()" optionLabel="etiqueta" optionValue="valor" fluid />

        <label for="idioma">{{ 'usuarios.idioma' | t }}</label>
        <p-select inputId="idioma" formControlName="idioma" [options]="idiomas()" optionLabel="etiqueta" optionValue="valor" fluid />

        @if (error()) {
          <p-message severity="error">{{ error() }}</p-message>
        }
        <div class="botones">
          <p-button [label]="'comun.cancelar' | t" severity="secondary" [text]="true" (onClick)="dialogo = false" />
          <p-button type="submit" [label]="'usuarios.invitar' | t" [loading]="enviando()" [disabled]="form.invalid" />
        </div>
      </form>
    </p-dialog>
  `,
})
export class Usuarios {
  private readonly http = inject(HttpClient);
  private readonly mensajes = inject(MessageService);
  protected readonly traductor = inject(Traductor);

  protected readonly usuarios = signal<Usuario[]>([]);
  protected readonly cargando = signal(true);
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected dialogo = false;

  protected readonly form = inject(NonNullableFormBuilder).group({
    nombre: ['', [Validators.required, Validators.maxLength(120)]],
    email: ['', [Validators.required, Validators.email]],
    rol: ['TECNICO' as InvitarUsuario['rol'], Validators.required],
    idioma: ['en' as InvitarUsuario['idioma'], Validators.required],
  });

  constructor() {
    this.cargar();
  }

  protected rolesInvitables = () => [
    { etiqueta: this.traductor.t('roles.OFICINA'), valor: 'OFICINA' },
    { etiqueta: this.traductor.t('roles.TECNICO'), valor: 'TECNICO' },
  ];

  protected idiomas = () => [
    { etiqueta: this.traductor.t('idioma.en'), valor: 'en' },
    { etiqueta: this.traductor.t('idioma.es'), valor: 'es' },
  ];

  protected rol = (codigo: CodigoRol) => this.traductor.t(`roles.${codigo}`);
  protected estado = (e: EstadoUsuario) => this.traductor.t(`estados.${e}`);
  protected severidad = (e: EstadoUsuario) => (e === 'activo' ? 'success' : e === 'invitado' ? 'info' : 'danger');

  protected abrir(): void {
    this.form.reset();
    this.error.set(null);
    this.dialogo = true;
  }

  protected invitar(): void {
    if (this.form.invalid) return;
    this.enviando.set(true);
    this.error.set(null);
    const datos = this.form.getRawValue();
    this.http.post<Usuario>('/api/v1/usuarios/invitaciones', datos).subscribe({
      next: () => {
        this.enviando.set(false);
        this.dialogo = false;
        this.mensajes.add({ severity: 'success', summary: this.traductor.t('usuarios.invitado', { email: datos.email }) });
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
        this.mensajes.add({ severity: 'error', summary: this.traductor.error(e) });
      },
    });
  }
}
