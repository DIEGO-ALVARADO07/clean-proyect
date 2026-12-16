import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { Router } from '@angular/router';
import { Sesion } from '../../core/auth/sesion';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { SelectorIdioma } from '../../layout/selector-idioma';
import { CampoPassword } from '../../shared/campo-password';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, MatButton, MatFormField, MatLabel, MatInput, MatProgressSpinner, CampoPassword, SelectorIdioma, TPipe],
  template: `
    <div class="pantalla-centrada">
      <div class="tarjeta">
        <div class="encabezado">
          <span class="marca">{{ 'app.nombre' | t }}</span>
          <app-selector-idioma />
        </div>
        <h1>{{ 'login.titulo' | t }}</h1>
        <p class="sub">{{ 'login.subtitulo' | t }}</p>

        <form [formGroup]="form" (ngSubmit)="entrar()" class="formulario">
          <mat-form-field>
            <mat-label>{{ 'login.email' | t }}</mat-label>
            <input matInput id="email" type="email" formControlName="email" autocomplete="username" />
          </mat-form-field>

          <app-campo-password [control]="form.controls.password" [etiqueta]="'login.password' | t" inputId="password" />

          @if (error()) {
            <div class="mensaje mensaje-error" role="alert">{{ error() }}</div>
          }
          <button matButton="filled" type="submit" class="boton-principal" [disabled]="form.invalid || enviando()">
            @if (enviando()) {
              <mat-progress-spinner mode="indeterminate" diameter="18" />
            } @else {
              {{ 'login.entrar' | t }}
            }
          </button>
        </form>
      </div>
    </div>
  `,
})
export class Login {
  private readonly sesion = inject(Sesion);
  private readonly router = inject(Router);
  private readonly traductor = inject(Traductor);

  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected entrar(): void {
    if (this.form.invalid) return;
    this.enviando.set(true);
    this.error.set(null);
    const { email, password } = this.form.getRawValue();
    this.sesion.login(email, password).subscribe({
      next: () => void this.router.navigateByUrl('/inicio'),
      error: (e: unknown) => {
        this.error.set(this.traductor.error(e));
        this.enviando.set(false);
      },
    });
  }
}
