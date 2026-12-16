import { HttpClient } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';
import { Sesion } from '../../core/auth/sesion';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { SelectorIdioma } from '../../layout/selector-idioma';

const iguales = (grupo: AbstractControl): ValidationErrors | null =>
  grupo.get('password')?.value === grupo.get('confirmar')?.value ? null : { noCoinciden: true };

/** RF-PLT-04: el invitado llega desde el correo con ?token=... y crea su contraseña. */
@Component({
  selector: 'app-aceptar-invitacion',
  imports: [ReactiveFormsModule, RouterLink, Button, Password, Message, SelectorIdioma, TPipe],
  template: `
    <div class="pantalla-centrada">
      <div class="tarjeta">
        <div class="encabezado">
          <span class="marca">{{ 'app.nombre' | t }}</span>
          <app-selector-idioma />
        </div>
        <h1>{{ 'invitacion.titulo' | t }}</h1>

        @if (lista()) {
          <p-message severity="success">{{ 'invitacion.lista' | t }}</p-message>
          <a routerLink="/login" class="enlace-boton">{{ 'invitacion.irLogin' | t }}</a>
        } @else if (!token()) {
          <p-message severity="warn">{{ 'invitacion.sinToken' | t }}</p-message>
        } @else {
          <p class="sub">{{ 'invitacion.subtitulo' | t }}</p>
          <form [formGroup]="form" (ngSubmit)="activar()" class="formulario">
            <label for="password">{{ 'invitacion.password' | t }}</label>
            <p-password inputId="password" formControlName="password" [feedback]="false" [toggleMask]="true"
              autocomplete="new-password" fluid />
            <small class="ayuda">{{ 'invitacion.reglas' | t }}</small>

            <label for="confirmar">{{ 'invitacion.confirmar' | t }}</label>
            <p-password inputId="confirmar" formControlName="confirmar" [feedback]="false" [toggleMask]="true"
              autocomplete="new-password" fluid />
            @if (form.hasError('noCoinciden') && form.controls.confirmar.dirty) {
              <small class="error">{{ 'invitacion.noCoinciden' | t }}</small>
            }

            @if (error()) {
              <p-message severity="error">{{ error() }}</p-message>
            }
            <p-button type="submit" [label]="'invitacion.guardar' | t" [loading]="enviando()" [disabled]="form.invalid" fluid />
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
