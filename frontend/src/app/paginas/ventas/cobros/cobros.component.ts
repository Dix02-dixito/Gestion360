import { Component, ChangeDetectionStrategy, inject, computed, signal, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { LucideWallet, LucideClock, LucideBanknote, LucideCircleCheck } from '@lucide/angular';
import { CobrosService } from '@app/nucleo/api/api/cobros.service';
import { DeudaDto } from '@app/nucleo/api/model/deudaDto';
import { EstadoCobranza } from '@app/nucleo/api/model/estadoCobranza';
import { TipoDocumento } from '@app/nucleo/api/model/tipoDocumento';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { DeudaClienteDto } from '@app/nucleo/api/model/deudaClienteDto';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { PanelVentaComponent } from '@app/compartido/componentes/panel-venta/panel-venta.component';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { tap } from 'rxjs';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { consultaCobros, fechas, opciones } from '@app/nucleo/utilidades/comercio';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { PersonaComponent } from '@app/compartido/componentes/persona/persona.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
@Component({
  selector: 'g-cobros',
  imports: [
    EncabezadoPaginaComponent,
    TarjetaComponent,
    TablaDatosComponent,
    IndicadoresComponent,
    BotonComponent,
    AlertaComponent,
    PersonaComponent,
    EstadoVacioComponent,
  ],
  templateUrl: './cobros.component.html',
  styleUrl: './cobros.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CobrosComponent {
  private readonly panel = inject(ServicioPanelLateral);
  private readonly servicio = inject(ServicioComercio);
  private readonly informes = inject(ExportacionesService);
  readonly cliente = consultaReactiva(
    () => null,
    () => this.servicio.filtroClientes(),
  );
  readonly indicadores = signal<IndicadorVista[]>([]);
  private readonly cobros = inject(CobrosService);
  private readonly modal = inject(ServicioModal);
  private readonly router = inject(Router);
  readonly dinero = moneda;
  readonly ranking = signal<DeudaClienteDto[]>([]);
  private readonly tabla = viewChild<TablaDatosComponent<DeudaDto>>(TablaDatosComponent);
  readonly filtros = computed<FiltroTabla[]>(() => {
    const c = this.cliente.datos();
    return [
      { clave: 'documento', titulo: 'Todos los documentos', opciones: opciones(TipoDocumento) },
      {
        clave: 'estado',
        titulo: 'Todos los estados',
        opciones: opciones(EstadoCobranza, (e) => (e === 'PorCobrar' ? 'Por cobrar' : e)),
      },
      ...(c ? [c] : []),
      ...fechas,
    ];
  });
  readonly columnas: ColumnaTabla<DeudaDto>[] = [
    {
      clave: 'numero',
      titulo: 'Documento',
      ordenable: true,
      texto: (d) => d.documento + ' · ' + d.numero,
    },
    { clave: 'cliente', titulo: 'Cliente', ordenable: true },
    { clave: 'vencimiento', titulo: 'Vencimiento', tipo: 'fecha', ordenable: true },
    { clave: 'total', titulo: 'Total', tipo: 'moneda' },
    { clave: 'saldo', titulo: 'Saldo', tipo: 'moneda', ordenable: true },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
  ];
  readonly fuente: FuenteTabla<DeudaDto> = (q) =>
    this.cobros.cobrosListar(consultaCobros(q)).pipe(
      tap(({ kpis: k, ranking }) => {
        this.ranking.set(ranking);
        this.indicadores.set([
          { nombre: 'Total por cobrar', valor: moneda(k.total), icono: LucideWallet },
          { nombre: 'Saldo vencido', valor: moneda(k.vencido), icono: LucideClock, tono: 'peligro' },
          { nombre: 'Anticipos', valor: moneda(k.anticipos), icono: LucideBanknote },
          {
            nombre: 'Cobrado este mes',
            valor: moneda(k.cobradoMes),
            icono: LucideCircleCheck,
            tono: 'ok',
          },
        ]);
      }),
    );
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesCobros({ ...consultaCobros(q, true), formato }, 'response');
  async ver(d: DeudaDto) {
    if (d.documento === 'Pedido') {
      void this.router.navigate(['/negocio/pedidos', d.documentoId]);
      return;
    }
    await this.panel.abrir(PanelVentaComponent, d.documentoId);
    this.tabla()?.recargar();
  }
  async cobrar(d: DeudaDto) {
    if (await this.modal.cobrar(d)) this.tabla()?.recargar();
  }
}
