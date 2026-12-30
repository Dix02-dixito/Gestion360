import {
  Component,
  ChangeDetectionStrategy,
  input,
  output,
  inject,
  computed,
  signal,
  viewChild,
  DestroyRef,
} from '@angular/core';
import {
  LucideArchive,
  LucideArchiveRestore,
  LucidePencil,
  LucidePlus,
  LucideEye,
} from '@lucide/angular';
import { firstValueFrom } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { Mantenimiento, Registro, estaArchivado } from '../../modelos/mantenimiento';
import { IndicadorVista } from '../../modelos/indicador';

import { TablaDatosComponent } from '../tabla-datos/tabla-datos.component';
import { TarjetaComponent } from '../tarjeta/tarjeta.component';
import { IndicadoresComponent } from '../indicadores/indicadores.component';
import { BotonComponent } from '../boton/boton.component';
import { BotonIconoComponent } from '../boton-icono/boton-icono.component';
import { EncabezadoPaginaComponent } from '../encabezado-pagina/encabezado-pagina.component';
import { PanelRegistroComponent } from '../panel-registro/panel-registro.component';
@Component({
  selector: 'g-pagina-mantenimiento',
  templateUrl: './pagina-mantenimiento.component.html',
  styleUrl: './pagina-mantenimiento.component.scss',
  imports: [
    TablaDatosComponent,
    TarjetaComponent,
    IndicadoresComponent,
    BotonComponent,
    BotonIconoComponent,
    EncabezadoPaginaComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaginaMantenimientoComponent<T extends Registro> {
  readonly configuracion = input.required<Mantenimiento<T>>();
  readonly cambio = output<void>();
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const pagina = this.tabla()?.pagina();
    return pagina ? (this.configuracion().indicadores?.(pagina) ?? []) : [];
  });
  readonly iconos = {
    nuevo: LucidePlus,
    ver: LucideEye,
    editar: LucidePencil,
    archivar: LucideArchive,
    restaurar: LucideArchiveRestore,
  };
  readonly tabla = viewChild<TablaDatosComponent<T>>(TablaDatosComponent);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly panel = inject(ServicioPanelLateral);
  private readonly modal = inject(ServicioModal);
  private readonly destruir = inject(DestroyRef);
  readonly pendiente = signal(false);
  readonly archivado = estaArchivado;

  async abrir(fila?: T, editar = true, configuracion = this.configuracion()) {
    const resultado = await this.panel.abrir(PanelRegistroComponent<T>, { configuracion, fila, editar });
    if (resultado && !this.destruir.destroyed) {
      this.avisos.mostrar(
        configuracion.nombre(resultado) +
          (fila ? ' se actualizó correctamente.' : ' se registró correctamente.'),
      );
      this.tabla()?.recargar();
      this.cambio.emit();
    }
  }
  async cambiarEstado(fila: T) {
    const config = this.configuracion();
    const recuperar = estaArchivado(config, fila);
    const accion = recuperar ? config.restaurar : config.archivar;
    if (!accion || this.pendiente()) return;
    const verbo = recuperar ? 'Restaurar' : 'Archivar';
    this.pendiente.set(true);
    try {
      if (
        !(await this.modal.confirmar({
          titulo: verbo + ' ' + config.singular,
          confirmar: verbo,
          icono: recuperar ? this.iconos.restaurar : this.iconos.archivar,
          peligro: !recuperar,
          texto:
            '¿Quieres ' +
            verbo.toLowerCase() +
            ' «' +
            config.nombre(fila) +
            '»? ' +
            (recuperar ? 'Volverá a estar disponible.' : 'Se conservará el historial.'),
        }))
      )
        return;
      await firstValueFrom(accion(fila).pipe(takeUntilDestroyed(this.destruir)));
      this.avisos.mostrar(recuperar ? 'Registro restaurado.' : 'Registro archivado.');
      this.tabla()?.recargar();
      this.cambio.emit();
    } catch {
      /* El interceptor muestra el error de la API. */
    } finally {
      this.pendiente.set(false);
    }
  }
  async ejecutar(accion: (fila: T) => Promise<boolean>, fila: T) {
    if ((await accion(fila)) && !this.destruir.destroyed) this.tabla()?.recargar();
  }
}
