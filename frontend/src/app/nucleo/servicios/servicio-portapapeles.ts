import { Injectable } from '@angular/core';
@Injectable({ providedIn: 'root' })
export class ServicioPortapapeles {
  async copiar(texto: string) {
    if (navigator.clipboard?.writeText) {
      try {
        await navigator.clipboard.writeText(texto);
        return true;
      } catch {
        /* La política del navegador puede exigir una selección manual. */
      }
    }
    const anterior = document.activeElement;
    const campo = document.createElement('textarea');
    campo.value = texto;
    campo.className = 'solo-lector';
    (document.querySelector('[role="dialog"]') ?? document.body).append(campo);
    try {
      campo.select();
      return document.execCommand('copy');
    } catch {
      return false;
    } finally {
      campo.remove();
      if (anterior instanceof HTMLElement) anterior.focus();
    }
  }
}
