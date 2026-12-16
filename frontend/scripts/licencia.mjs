// Genera src/app/core/licencia.generada.ts con la clave de PrimeUI (PrimeNG 22+).
// La clave NO va al repositorio (es público y los términos prohíben publicarla). Se toma de:
//   1. la variable de entorno PRIMENG_LICENSE (CI, Docker), o
//   2. el archivo local frontend/.licencia-primeng (ignorado por Git).
// Sin clave la app funciona igual, pero PrimeNG muestra un aviso de licencia.
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const raiz = join(dirname(fileURLToPath(import.meta.url)), '..');
const archivoLocal = join(raiz, '.licencia-primeng');
const clave = (process.env.PRIMENG_LICENSE ?? (existsSync(archivoLocal) ? readFileSync(archivoLocal, 'utf8') : '')).trim();

writeFileSync(
  join(raiz, 'src', 'app', 'core', 'licencia.generada.ts'),
  `// Archivo generado por scripts/licencia.mjs. No editar ni subir a Git.\nexport const LICENCIA_PRIMENG = ${JSON.stringify(clave)};\n`,
);
console.log(clave ? 'Licencia de PrimeUI: configurada.' : 'Licencia de PrimeUI: sin clave (se verá el aviso de licencia).');
