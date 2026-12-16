import { inject } from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import add from '@material-symbols/svg-400/outlined/add.svg';
import archive from '@material-symbols/svg-400/outlined/archive.svg';
import arrowBack from '@material-symbols/svg-400/outlined/arrow_back.svg';
import call from '@material-symbols/svg-400/outlined/call.svg';
import close from '@material-symbols/svg-400/outlined/close.svg';
import deleteIcon from '@material-symbols/svg-400/outlined/delete.svg';
import edit from '@material-symbols/svg-400/outlined/edit.svg';
import home from '@material-symbols/svg-400/outlined/home.svg';
import link from '@material-symbols/svg-400/outlined/link.svg';
import linkOff from '@material-symbols/svg-400/outlined/link_off.svg';
import locationOn from '@material-symbols/svg-400/outlined/location_on.svg';
import lock from '@material-symbols/svg-400/outlined/lock.svg';
import mail from '@material-symbols/svg-400/outlined/mail.svg';
import mapIcon from '@material-symbols/svg-400/outlined/map.svg';
import receiptLong from '@material-symbols/svg-400/outlined/receipt_long.svg';
import search from '@material-symbols/svg-400/outlined/search.svg';
import unarchive from '@material-symbols/svg-400/outlined/unarchive.svg';
import calendarMonth from '@material-symbols/svg-400/outlined/calendar_month.svg';
import editDocument from '@material-symbols/svg-400/outlined/edit_document.svg';
import group from '@material-symbols/svg-400/outlined/group.svg';
import logout from '@material-symbols/svg-400/outlined/logout.svg';
import personAdd from '@material-symbols/svg-400/outlined/person_add.svg';
import publico from '@material-symbols/svg-400/outlined/public.svg';
import visibility from '@material-symbols/svg-400/outlined/visibility.svg';
import visibilityOff from '@material-symbols/svg-400/outlined/visibility_off.svg';

/**
 * Íconos de Material Symbols empaquetados con la app como SVG (sin fuentes ni CDN externos: así
 * funcionan sin conexión en la PWA y respetan la CSP). Se agregan aquí a medida que se usan.
 */
const ICONOS: Record<string, string> = {
  add,
  archive,
  arrow_back: arrowBack,
  call,
  close,
  delete: deleteIcon,
  edit,
  home,
  link,
  link_off: linkOff,
  location_on: locationOn,
  lock,
  mail,
  map: mapIcon,
  receipt_long: receiptLong,
  search,
  unarchive,
  calendar_month: calendarMonth,
  edit_document: editDocument,
  group,
  logout,
  person_add: personAdd,
  public: publico,
  visibility,
  visibility_off: visibilityOff,
};

export function registrarIconos(): void {
  const registro = inject(MatIconRegistry);
  const sanitizer = inject(DomSanitizer);
  for (const [nombre, svg] of Object.entries(ICONOS)) {
    // Contenido estático del paquete oficial, no datos del usuario.
    registro.addSvgIconLiteral(nombre, sanitizer.bypassSecurityTrustHtml(svg));
  }
}
