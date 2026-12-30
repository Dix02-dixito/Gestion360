import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { ChangeDetectionStrategy, Component, inject, effect } from '@angular/core';
import { LucideDownload, LucideBan, LucideCircleStop } from '@lucide/angular';
import { MovimientoDto } from '@app/nucleo/api/model/movimientoDto';
import { ArchivosService } from '@app/nucleo/api/api/archivos.service';
import { CajaService } from '@app/nucleo/api/api/caja.service';
import { FinanzasService } from '@app/nucleo/api/api/finanzas.service';
import { fechaHora } from '@app/nucleo/utilidades/comercio';
import { moneda, fechaCorta } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';

import { advertenciaAnulacion, origenes } from '@app/nucleo/utilidades/finanzas';
import { guardarArchivo } from '@app/nucleo/utilidades/archivos';

@Component({
  selector: 'g-detalle-movimiento',
  imports: [
    PanelLateralComponent,
    InsigniaEstadoComponent,
    ListaDetalleComponent,
    BotonComponent,
    AlertaComponent,
  ],
  templateUrl: './detalle-movimiento.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DetalleMovimientoComponent {
  readonly capa = inyectarCapa<MovimientoDto, boolean>();
  private readonly api = inject(CajaService);
  private readonly finanzas = inject(FinanzasService);
  private readonly archivos = inject(ArchivosService);
  private readonly modal = inject(ServicioModal);
  readonly accion = new Accion();
  readonly iconos = { archivo: LucideDownload, anular: LucideBan, detener: LucideCircleStop };
  readonly movimiento = this.capa.datos;
  readonly advertencia = advertenciaAnulacion(this.movimiento);
  readonly datos = [
    { etiqueta: 'Fecha', valor: fechaHora(this.movimiento.fecha) },
    { etiqueta: 'Cuenta', valor: this.movimiento.cuenta },
    { etiqueta: 'Origen', valor: origenes[this.movimiento.origen] },
    { etiqueta: 'Categoría', valor: this.movimiento.categoria },
    { etiqueta: 'Monto', valor: moneda(this.movimiento.monto) },
    { etiqueta: 'Saldo al registrar', valor: moneda(this.movimiento.saldoResultante) },
    ...(this.movimiento.proximaEjecucion
      ? [{ etiqueta: 'Próxima ejecución', valor: fechaCorta(this.movimiento.proximaEjecucion) }]
      : []),
    ...(this.movimiento.anuladoEn
      ? [{ etiqueta: 'Anulación', valor: fechaHora(this.movimiento.anuladoEn) }]
      : []),
  ];
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  descargar(id: string) {
    this.accion.ejecutar(this.archivos.archivosDescargar({ id }, 'response'), (r) =>
      guardarArchivo(r, 'Comprobante'),
    );
  }
  async anular() {
    const m = this.movimiento;
    if (
      !this.advertencia ||
      this.accion.ocupada() ||
      !(await this.modal.confirmar({
        titulo: 'Anular movimiento',
        texto:
          '¿Quieres anular este ' +
          m.tipo.toLowerCase() +
          ' de ' +
          moneda(m.monto) +
          ' en ' +
          m.cuenta +
          '? ' +
          this.advertencia,
        confirmar: 'Anular',
        peligro: true,
      }))
    )
      return;
    this.accion.ejecutar(
      this.api.cajaAnular({ id: m.id }),
      () => this.capa.cerrar(true),
      'Movimiento anulado. Se actualizó el saldo.',
    );
  }
  async detener() {
    if (
      !this.movimiento.recurrente ||
      this.accion.ocupada() ||
      !(await this.modal.confirmar({
        titulo: 'Detener recurrencia',
        texto:
          'Se conservarán los importes registrados y se cancelarán los próximos movimientos mensuales.',
        confirmar: 'Detener',
        peligro: true,
      }))
    )
      return;
    this.accion.ejecutar(
      this.finanzas.finanzasDetenerRecurrencia({ id: this.movimiento.id }),
      () => this.capa.cerrar(true),
      'Recurrencia detenida',
    );
  }
}
