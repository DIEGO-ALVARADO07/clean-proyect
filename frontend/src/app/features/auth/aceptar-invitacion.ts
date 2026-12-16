import { HttpClient } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { Sesion } from '../../core/auth/sesion';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { SelectorIdioma } from '../../layout/selector-idioma';
import { CampoPassword } from '../../shared/campo-password';

const iguales = (grupo: AbstractControl): ValidationErrors | null =>
  grupo.get('password')?.value === grupo.get('confirmar')?.value ? null : { noCoinciden: true };

/** RF-PLT-04: el invitado llega desde el correo con ?token=... y crea su contraseña. */
@Component({
  selector: 'app-aceptar-invitacion',
  imports: [ReactiveFormsModule, RouterLink, MatButton, MatProgressSpinner, CampoPassword, SelectorIdioma, TPipe],
  template: `
    <div class="pantalla-centrada">
      <div class="tarjeta">
        <div class="encabezado">
          <span class="marca">{{ 'app.nombre' | t }}</span>
          <app-selector-idioma />
        </div>
        <h1>{{ 'invitacion.titulo' | t }}</h1>

        @if (lista()) {
          <div class="mensaje mensaje-exito" role="status">{{ 'invitacion.lista' | t }}</div>
          <a routerLink="/login" class="enlace-boton">{{ 'invitacion.irLogin' | t }}</a>
        } @else if (!token()) {
          <div class="mensaje mensaje-aviso" role="alert">{{ 'invitacion.sinToken' | t }}</div>
        } @else {
          <p class="sub">{{ 'invitacion.subtitulo' | t }}</p>
          <form [formGroup]="form" (ngSubmit)="activar()" class="formulario">
            <app-campo-password [control]="form.controls.password" [etiqueta]="'invitacion.password' | t" inputId="password"
              autocompletar="new-password" [ayuda]="'invitacion.reglas' | t" />
            <app-campo-password [control]="form.controls.confirmar" [etiqueta]="'invitacion.confirmar' | t" inputId="confirmar"
              autocompletar="new-password" />
            @if (form.hasError('noCoinciden') && form.controls.confirmar.dirty) {
              <small class="error">{{ 'invitacion.noCoinciden' | t }}</small>
            }

            @if (error()) {
              <div class="mensaje mensaje-error" role="alert">{{ error() }}</div>
            }
            <button matButton="filled" type="submit" class="boton-principal" [disabled]="form.invalid || enviando()">
              @if (enviando()) {
                <mat-progress-spinner mode="indeterminate" diameter="18" />
              } @else {
                {{ 'invitacion.guardar' | t }}
              }
            </button>
          </form>
        }
      </div>
    </div>
  `,
})
export class AceptarInvitacion {
  private readonly http = inject(HttpClient);
  private readonly traductor = inject(Traductor);
  private readonly sesion = inject(Sesion);

  /** Viene de la URL (?token=...) gracias a withComponentInputBinding. */
  readonly token = input<string>();

  protected readonly enviando = signal(false);
  protected readonly lista = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      password: ['', [Validators.required, Validators.minLength(8)]],
      confirmar: ['', Validators.required],
    },
    { validators: iguales },
  );

  protected activar(): void {
    if (this.form.invalid) return;
    this.enviando.set(true);
    this.error.set(null);
    this.http
      .post('/api/v1/auth/aceptar-invitacion', { token: this.token(), password: this.form.getRawValue().password })
      .subscribe({
        next: () => {
          // Si en este dispositivo había otra sesión abierta, se cierra para que el invitado entre con la suya.
          if (this.sesion.autenticado()) this.sesion.cerrar();
          this.lista.set(true);
        },
        error: (e: unknown) => {
          this.error.set(this.traductor.error(e));
          this.enviando.set(false);
        },
      });
  }
}
