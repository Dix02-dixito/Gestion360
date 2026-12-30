import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { Component, ChangeDetectionStrategy, computed, inject } from '@angular/core';
import { CuentaDto } from '@app/nucleo/api/model/cuentaDto';
import { MovimientoDto } from '@app/nucleo/api/model/movimientoDto';
import { EstadoMovimiento } from '@app/nucleo/api/model/estadoMovimiento';
import { CuentasService } from '@app/nucleo/api/api/cuentas.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { nombreEspacio } from '@app/nucleo/utilidades/cuentas';
import { nombreTipoCuenta } from '@app/compartido/componentes/modal-cuenta/modal-cuenta.component';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { consultaCaja, filtroTipo, origenes } from '@app/nucleo/utilidades/finanzas';
import { fechas, opciones } from '@app/nucleo/utilidades/comercio';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';

@Component({
  selector: 'g-detalle-cuenta',
  imports: [
    PanelLateralComponent,
    InsigniaEstadoComponent,
    ListaDetalleComponent,
    TablaDatosComponent,
    EstadoConsultaComponent,
    BotonComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './detalle-cuenta.component.html',
})
export class DetalleCuentaComponent {
  readonly capa = inyectarCapa<CuentaDto, CuentaDto>();
  private readonly api = inject(CuentasService);
  private readonly informes = inject(ExportacionesService);
  readonly cuenta = this.capa.datos;
  readonly consulta = consultaReactiva(
    () => this.cuenta.id,
    (id) => this.api.cuentasObtener({ id }),
  );
  readonly detalle = computed(() => {
    const c = this.consulta.datos();
    return c
      ? [
          { etiqueta: 'Espacio', valor: nombreEspacio(c.espacio) },
          { etiqueta: 'Tipo', valor: nombreTipoCuenta(c) },
          { etiqueta: 'Banco', valor: c.banco },
          { etiqueta: 'Referencia', valor: c.referencia },
          { etiqueta: 'Saldo inicial', valor: moneda(c.saldoInicial) },
          { etiqueta: 'Saldo actual', valor: moneda(c.saldo) },
        ]
      : [];
  });
  readonly filtros = [
    filtroTipo,
    { clave: 'estado', titulo: 'Todos los estados', opciones: opciones(EstadoMovimiento) },
    ...fechas,
  ];
  readonly columnas: ColumnaTabla<MovimientoDto>[] = [
    { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
    { clave: 'descripcion', titulo: 'Descripción', ordenable: true },
    { clave: 'tipo', titulo: 'Tipo', ordenable: true },
    { clave: 'monto', titulo: 'Monto', tipo: 'moneda', ordenable: true },
    { clave: 'saldoResultante', titulo: 'Saldo', tipo: 'moneda', ordenable: true },
    { clave: 'origen', titulo: 'Origen', texto: (m) => origenes[m.origen] },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
  ];
  readonly listar: FuenteTabla<MovimientoDto> = (q) =>
    this.api.cuentasMovimientos({ id: this.cuenta.id, ...consultaCaja(q) });
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesCuentasMovimientos(
      { id: this.cuenta.id, ...consultaCaja(q, true), formato },
      'response',
    );
}
