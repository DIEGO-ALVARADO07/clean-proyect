import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, Pipe, PipeTransform, inject, signal } from '@angular/core';
import { ClaveTexto, en, es } from './textos';

export type Idioma = 'en' | 'es';

const CLAVE_GUARDADA = 'idioma';
const diccionarios: Record<Idioma, Record<ClaveTexto, string>> = { en, es };

/** Idioma activo de la interfaz y traducción de textos (R-03, RF-PLT-06). */
@Injectable({ providedIn: 'root' })
export class Traductor {
  readonly idioma = signal<Idioma>(Traductor.inicial());

  usar(idioma: string | null | undefined): void {
    const valido: Idioma = idioma === 'es' ? 'es' : 'en';
    this.idioma.set(valido);
    localStorage.setItem(CLAVE_GUARDADA, valido);
    document.documentElement.lang = valido;
  }

  t(clave: ClaveTexto, valores?: Record<string, string | number>): string {
    let texto = diccionarios[this.idioma()][clave] ?? clave;
    for (const [nombre, valor] of Object.entries(valores ?? {})) texto = texto.replace(`{${nombre}}`, String(valor));
    return texto;
  }

  /** Mensaje para el usuario a partir del error de la API (ProblemDetails con "code"). */
  error(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return this.t('errores.red');
      const codigo = (error.error as { code?: string } | null)?.code;
      const clave = `errores.${codigo}` as ClaveTexto;
      if (codigo && clave in en) return this.t(clave);
      const titulo = (error.error as { title?: string } | null)?.title;
      if (titulo) return titulo;
    }
    return this.t('errores.generico');
  }

  private static inicial(): Idioma {
    const guardado = localStorage.getItem(CLAVE_GUARDADA);
    if (guardado === 'en' || guardado === 'es') return guardado;
    return navigator.language?.toLowerCase().startsWith('es') ? 'es' : 'en';
  }
}

/** Uso en plantillas: {{ 'login.titulo' | t }} o {{ 'inicio.hola' | t: { nombre } }}. */
@Pipe({ name: 't', pure: false })
export class TPipe implements PipeTransform {
  private readonly traductor = inject(Traductor);

  /** Acepta claves armadas en la plantilla ('fuentes.' + valor); si no existe, muestra la clave. */
  transform(clave: ClaveTexto | string, valores?: Record<string, string | number>): string {
    return this.traductor.t(clave as ClaveTexto, valores);
  }
}
