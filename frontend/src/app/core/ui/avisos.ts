import { Component, Injectable, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogActions, MatDialogClose, MatDialogContent } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Observable, map } from 'rxjs';

interface DatosConfirmacion {
  mensaje: string;
  aceptar: string;
  cancelar: string;
  peligro: boolean;
}

@Component({
  selector: 'app-confirmacion',
  imports: [MatButton, MatDialogContent, MatDialogActions, MatDialogClose],
  template: `
    <mat-dialog-content>{{ datos.mensaje }}</mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton [mat-dialog-close]="false">{{ datos.cancelar }}</button>
      <button matButton="filled" [class.peligro]="datos.peligro" [mat-dialog-close]="true">{{ datos.aceptar }}</button>
    </mat-dialog-actions>
  `,
})
export class Confirmacion {
  protected readonly datos = inject<DatosConfirmacion>(MAT_DIALOG_DATA);
}

/** Mensajes cortos (snackbar) y confirmaciones, con el mismo estilo en toda la app. */
@Injectable({ providedIn: 'root' })
export class Avisos {
  private readonly snackBar = inject(MatSnackBar);
  private readonly dialogo = inject(MatDialog);

  exito(mensaje: string): void {
    this.snackBar.open(mensaje, undefined, { duration: 4000, verticalPosition: 'top', panelClass: 'aviso-exito' });
  }

  error(mensaje: string): void {
    this.snackBar.open(mensaje, 'OK', { duration: 8000, verticalPosition: 'top', panelClass: 'aviso-error' });
  }

  /** true si la persona confirmó. */
  confirmar(datos: Partial<DatosConfirmacion> & { mensaje: string; aceptar: string; cancelar: string }): Observable<boolean> {
    return this.dialogo
      .open(Confirmacion, { data: { peligro: false, ...datos }, width: '26rem', maxWidth: '95vw' })
      .afterClosed()
      .pipe(map((r) => r === true));
  }
}
