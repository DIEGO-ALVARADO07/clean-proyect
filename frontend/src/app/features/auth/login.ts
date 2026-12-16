import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';
import { Sesion } from '../../core/auth/sesion';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { SelectorIdioma } from '../../layout/selector-idioma';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, Button, InputText, Password, Message, SelectorIdioma, TPipe],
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
          <label for="email">{{ 'login.email' | t }}</label>
          <input pInputText id="email" type="email" formControlName="email" autocomplete="username" fluid />

          <label for="password">{{ 'login.password' | t }}</label>
          <p-password
            inputId="password"
            formControlName="password"
            [feedback]="false"
            [toggleMask]="true"
            autocomplete="current-password"
            fluid
          />

          @if (error()) {
            <p-message severity="error">{{ error() }}</p-message>
          }
          <p-button type="submit" [label]="'login.entrar' | t" [loading]="enviando()" [disabled]="form.invalid" fluid />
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
