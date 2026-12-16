import { Component, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatIconButton } from '@angular/material/button';
import { MatFormField, MatLabel, MatHint, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';

/** Campo de contraseña con botón para mostrarla u ocultarla. */
@Component({
  selector: 'app-campo-password',
  imports: [ReactiveFormsModule, MatFormField, MatLabel, MatHint, MatSuffix, MatInput, MatIconButton, MatIcon],
  template: `
    <mat-form-field class="ancho-completo">
      <mat-label>{{ etiqueta() }}</mat-label>
      <input matInput [type]="visible() ? 'text' : 'password'" [formControl]="control()" [attr.autocomplete]="autocompletar()" [id]="inputId()" />
      <button matIconButton matSuffix type="button" (click)="visible.set(!visible())" [attr.aria-label]="etiqueta()" [attr.aria-pressed]="visible()">
        <mat-icon [svgIcon]="visible() ? 'visibility_off' : 'visibility'" />
      </button>
      @if (ayuda()) {
        <mat-hint>{{ ayuda() }}</mat-hint>
      }
    </mat-form-field>
  `,
})
export class CampoPassword {
  readonly control = input.required<FormControl<string>>();
  readonly etiqueta = input.required<string>();
  /** Id del input (no "id": el atributo quedaría también en el componente y la etiqueta apuntaría a él). */
  readonly inputId = input.required<string>();
  readonly autocompletar = input('current-password');
  readonly ayuda = input<string>();
  protected readonly visible = signal(false);
}
