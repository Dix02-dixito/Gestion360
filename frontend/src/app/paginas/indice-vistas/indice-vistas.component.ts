import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { BarraFiltrosComponent } from '@app/compartido/componentes/barra-filtros/barra-filtros.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { LucideDynamicIcon } from '@lucide/angular';
import { Component, ChangeDetectionStrategy, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { LucideChevronRight } from '@lucide/angular';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import { EstadoTablas } from '@app/nucleo/estado/estado-tablas';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { modulos, Vista } from './modulos';
import { ElegirRegistroComponent } from './elegir-registro/elegir-registro.component';
const normalizar = (s: string) => s.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

@Component({
  selector: 'g-indice-vistas',
  imports: [
    EncabezadoPaginaComponent,
    BarraFiltrosComponent,
    TarjetaComponent,
    EstadoVacioComponent,
    LucideDynamicIcon,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './indice-vistas.component.html',
  styleUrl: './indice-vistas.component.scss',
})
export class IndiceVistasComponent {
  private readonly router = inject(Router);
  private readonly modal = inject(ServicioModal);
  private readonly acceso = inject(ServicioAutenticacion);
  private readonly tablas = inject(EstadoTablas);
  readonly flecha = LucideChevronRight;
  readonly buscar = signal('');
  readonly grupos = computed(() => {
    const texto = normalizar(this.buscar());
    return modulos
      .map((g) => ({
        ...g,
        vistas: g.vistas.filter((v) =>
          normalizar([g.nombre, v.numero, v.nombre, v.ruta].join(' ')).includes(texto),
        ),
      }))
      .filter((g) => g.vistas.length);
  });
  readonly total = computed(() => this.grupos().reduce((total, g) => total + g.vistas.length, 0));
  async abrir(v: Vista) {
    const ruta = v.ruta;
    if (ruta === '/iniciar-sesion' || ruta === '/recuperar-contrasena') {
      if (
        await this.modal.confirmar({
          titulo: 'Cerrar sesión',
          texto: 'Para abrir «' + v.nombre + '» se cerrará tu sesión actual.',
          confirmar: 'Cerrar sesión',
          peligro: true,
        })
      ) {
        this.tablas.limpiar();
        this.acceso.salir(ruta);
      }
      return;
    }
    if (ruta.includes(':id')) {
      const id = await this.modal.abrir(
        ElegirRegistroComponent,
        ruta.includes('productos') ? 'producto' : 'pedido',
      );
      if (id) await this.router.navigateByUrl(ruta.replace(':id', id));
      return;
    }
    await this.router.navigateByUrl(ruta);
  }
}
