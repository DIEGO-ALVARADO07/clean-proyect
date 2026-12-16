import { Component, inject, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectButton } from 'primeng/selectbutton';
import { Idioma, Traductor } from '../core/i18n/traductor';

/** EN / ES. Sin sesión cambia solo la pantalla; con sesión avisa al padre para guardarlo en el servidor. */
@Component({
  selector: 'app-selector-idioma',
  imports: [FormsModule, SelectButton],
  template: `
    <p-selectbutton
      [options]="opciones"
      [ngModel]="traductor.idioma()"
      (ngModelChange)="elegir($event)"
      optionLabel="etiqueta"
      optionValue="valor"
      [allowEmpty]="false"
      size="small"
      ariaLabelledBy="idioma"
    />
  `,
})
export class SelectorIdioma {
  protected readonly traductor = inject(Traductor);
  protected readonly opciones = [
    { etiqueta: 'EN', valor: 'en' },
    { etiqueta: 'ES', valor: 'es' },
  ];

  /** true: el padre guarda el cambio en el servidor. */
  readonly delegar = input(false);
  readonly cambio = output<Idioma>();

  protected elegir(idioma: Idioma): void {
    if (this.delegar()) this.cambio.emit(idioma);
    else this.traductor.usar(idioma);
  }
}
