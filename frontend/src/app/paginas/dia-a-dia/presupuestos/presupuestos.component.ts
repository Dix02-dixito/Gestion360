import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { SelectorMesComponent } from '@app/compartido/componentes/selector-mes/selector-mes.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { PaginacionComponent } from '@app/compartido/componentes/paginacion/paginacion.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal } from '@angular/core';
import {
  LucidePencil,
  LucideCopy,
  LucideDownload,
  LucideWallet,
  LucideReceipt,
  LucidePiggyBank,
  LucideCalendarDays,
} from '@lucide/angular';
import { RouterLink } from '@angular/router';
import { PresupuestoDto } from '@app/nucleo/api/model/presupuestoDto';
import { PresupuestosService } from '@app/nucleo/api/api/presupuestos.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';

import { mesPersonal, moverMes } from '@app/nucleo/utilidades/personal';
import { EditarPresupuestoComponent } from '../editar-presupuesto/editar-presupuesto.component';

@Component({
  selector: 'g-presupuestos',
  imports: [
    EncabezadoPaginaComponent,
    SelectorMesComponent,
    BotonComponent,
    IndicadoresComponent,
    TarjetaComponent,
    BotonIconoComponent,
    BarraProgresoComponent,
    EstadoVacioComponent,
    PaginacionComponent,
    EstadoConsultaComponent,
    RouterLink,
  ],
  templateUrl: './presupuestos.component.html',
  styleUrl: './presupuestos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PresupuestosComponent {
  private readonly api = inject(PresupuestosService);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly exportacion = inject(ServicioExportacion);
  private readonly informes = inject(ExportacionesService);
  readonly mes = mesPersonal();
  readonly pagina = linkedSignal({ source: this.mes, computation: () => 1 });
  readonly accion = new Accion();
  readonly iconos = { editar: LucidePencil, copiar: LucideCopy, descargar: LucideDownload };
  readonly consulta = consultaReactiva(
    () => ({ ...this.mes(), page: this.pagina(), pageSize: 9 }),
    (q) => this.api.presupuestosListar(q),
  );
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const p = this.consulta.datos();
    return p
      ? [
          { nombre: 'Presupuesto', valor: moneda(p.presupuesto), icono: LucideWallet },
          {
            nombre: 'Gastado',
            valor: moneda(p.gastado),
            icono: LucideReceipt,
            detalle: 'Sin presupuestar · ' + moneda(p.sinPresupuestar),
          },
          {
            nombre: 'Disponible',
            valor: moneda(p.disponible),
            tono: p.disponible < 0 ? 'peligro' : 'ok',
            icono: LucidePiggyBank,
          },
          {
            nombre: 'Por día',
            valor: moneda(p.disponiblePorDia),
            icono: LucideCalendarDays,
            detalle: p.diasRestantes + ' días restantes',
          },
        ]
      : [];
  });
  readonly tarjetas = computed(
    () =>
      this.consulta.datos()?.items.map((p) => {
        const peligro = p.alerta === 'Excedido' || p.alerta === 'Agotado',
          aviso = p.alerta === 'Advertencia';
        return {
          p,
          tono: peligro ? ('peligro' as const) : aviso ? ('aviso' as const) : ('normal' as const),
          alerta: peligro ? p.alerta : aviso ? 'Consumo desde el 85 %' : '',
          avance: p.porcentaje == null ? 'Sin presupuesto' : porcentaje(p.porcentaje),
          importe: moneda(p.gastado) + (p.presupuesto != null ? ' de ' + moneda(p.presupuesto) : ''),
          saldo:
            p.presupuesto == null
              ? 'Define un límite mensual'
              : moneda(p.disponible) + ' disponible · ' + moneda(p.disponiblePorDia) + '/día',
        };
      }) ?? [],
  );
  async editar(p: PresupuestoDto) {
    if (await this.modal.abrir(EditarPresupuestoComponent, p)) this.consulta.recargar();
  }
  async copiar() {
    const mes = this.mes(),
      destino = moverMes(mes, 1);
    if (
      !(await this.modal.confirmar({
        titulo: 'Copiar presupuestos',
        texto: 'Se copiarán al mes siguiente. Se conservarán los presupuestos existentes.',
        confirmar: 'Copiar',
      }))
    )
      return;
    this.accion.ejecutar(
      this.api.presupuestosCopiar({ copiarPresupuestos: { ...mes, sobrescribir: false } }),
      (r) => {
        this.mes.set(destino);
        this.avisos.mostrar('Copiados ' + r.copiados + ' · Omitidos ' + r.omitidos);
      },
    );
  }
  exportar() {
    const mes = this.mes();
    void this.exportacion.abrir({
      titulo: 'Presupuestos',
      descargar: (formato) => this.informes.exportacionesPresupuestos({ ...mes, formato }, 'response'),
    });
  }
}
