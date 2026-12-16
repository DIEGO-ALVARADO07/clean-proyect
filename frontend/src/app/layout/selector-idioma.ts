import { Component, inject, input, output } from '@angular/core';
import { MatButtonToggle, MatButtonToggleGroup } from '@angular/material/button-toggle';
import { Idioma, Traductor } from '../core/i18n/traductor';

/** EN / ES. Sin sesión cambia solo la pantalla; con sesión avisa al padre para guardarlo en el servidor. */
@Component({
  selector: 'app-selector-idioma',
  imports: [MatButtonToggleGroup, MatButtonToggle],
  template: `
    <mat-button-toggle-group
      [value]="traductor.idioma()"
      (change)="elegir($event.value)"
      [hideSingleSelectionIndicator]="true"
      aria-label="Language / Idioma"
      class="selector-idioma"
    >
      <mat-button-toggle value="en">EN</mat-button-toggle>
      <mat-button-toggle value="es">ES</mat-button-toggle>
    </mat-button-toggle-group>
  `,
  styles: `
    .selector-idioma {
      --mat-button-toggle-height: 32px;
      font-size: 0.8rem;
    }
  `,
})
export class SelectorIdioma {
  protected readonly traductor = inject(Traductor);

  /** true: el padre guarda el cambio en el servidor. */
  readonly delegar = input(false);
  readonly cambio = output<Idioma>();

  protected elegir(idioma: Idioma): void {
    if (this.delegar()) this.cambio.emit(idioma);
    else this.traductor.usar(idioma);
  }
}
