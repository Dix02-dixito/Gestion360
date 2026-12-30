import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
export type EspacioActivo = 'negocio' | 'personal';
const CLAVE = 'gestion360.espacio';
@Injectable({ providedIn: 'root' })
export class EstadoEspacio {
  private readonly router = inject(Router);
  private readonly espacio = signal<EspacioActivo>(
    localStorage.getItem(CLAVE) === 'personal' ? 'personal' : 'negocio',
  );
  readonly actual = this.espacio.asReadonly();
  readonly panel = computed(() => '/' + this.actual() + '/panel');
  readonly titulo = computed(() => (this.actual() === 'negocio' ? 'Mi negocio' : 'Mi día a día'));
  activar(valor: EspacioActivo) {
    this.espacio.set(valor);
    localStorage.setItem(CLAVE, valor);
  }
  restablecer() {
    this.espacio.set('negocio');
    localStorage.removeItem(CLAVE);
  }
  cambiar(valor: EspacioActivo) {
    this.activar(valor);
    void this.router.navigateByUrl(this.panel());
  }
}
