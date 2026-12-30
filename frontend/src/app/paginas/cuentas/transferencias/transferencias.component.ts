import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { RouterLink } from '@angular/router';
import { Component, ChangeDetectionStrategy, computed, inject } from '@angular/core';
import { CuentasService } from '@app/nucleo/api/api/cuentas.service';
import { TransferenciasService } from '@app/nucleo/api/api/transferencias.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { TransferenciaDto } from '@app/nucleo/api/model/transferenciaDto';
import { TipoTransferencia } from '@app/nucleo/api/model/tipoTransferencia';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { consultaReactiva, todasLasPaginas } from '@app/nucleo/utilidades/consulta';
import {
  consultaTransferencias,
  nombreEspacio,
  tiposTransferencia,
} from '@app/nucleo/utilidades/cuentas';
import { fechas, opciones } from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { espacios } from '@app/compartido/componentes/modal-cuenta/modal-cuenta.component';
import { DetalleTransferenciaComponent } from '../detalle-transferencia/detalle-transferencia.component';
import { FormularioTransferenciaComponent } from '../formulario-transferencia/formulario-transferencia.component';

@Component({
  selector: 'g-transferencias',
  imports: [
    EncabezadoPaginaComponent,
    TarjetaComponent,
    FormularioTransferenciaComponent,
    EstadoVacioComponent,
    ElementoListaComponent,
    TablaDatosComponent,
    EstadoConsultaComponent,
    RouterLink,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transferencias.component.html',
  styleUrl: './transferencias.component.scss',
})
export class TransferenciasComponent {
  private readonly api = inject(TransferenciasService);
  private readonly cuentas = inject(CuentasService);
  private readonly informes = inject(ExportacionesService);
  private readonly panel = inject(ServicioPanelLateral);
  readonly consulta = consultaReactiva(inject(EstadoEspacio).actual, () =>
    todasLasPaginas((page) => this.cuentas.cuentasListar({ page, pageSize: 100 })),
  );
  readonly activas = computed(() => this.consulta.datos()?.filter((c) => c.estado === 'Activo') ?? []);
  readonly saldos = computed(() =>
    this.activas().map((c) => ({
      id: c.id,
      titulo: c.nombre,
      subtitulo: nombreEspacio(c.espacio),
      saldo: moneda(c.saldo),
    })),
  );
  readonly filtros = computed(() => {
    const lista =
      this.consulta
        .datos()
        ?.map((c) => ({ valor: c.id, etiqueta: c.nombre + ' · ' + nombreEspacio(c.espacio) })) ?? [];
    return [
      { clave: 'cuentaOrigenId', titulo: 'Todos los orígenes', opciones: lista },
      { clave: 'cuentaDestinoId', titulo: 'Todos los destinos', opciones: lista },
      { clave: 'espacio', titulo: 'Ambos espacios', opciones: espacios },
      {
        clave: 'tipo',
        titulo: 'Todos los tipos',
        opciones: opciones(TipoTransferencia, (t) => tiposTransferencia[t]),
      },
      {
        clave: 'estado',
        titulo: 'Todos los estados',
        opciones: [
          { valor: 'Completada', etiqueta: 'Completada' },
          { valor: 'Anulada', etiqueta: 'Anulada' },
        ],
      },
      ...fechas,
    ];
  });
  readonly columnas: ColumnaTabla<TransferenciaDto>[] = [
    { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
    { clave: 'concepto', titulo: 'Concepto', ordenable: true },
    { clave: 'cuentaOrigen', titulo: 'Origen' },
    { clave: 'cuentaDestino', titulo: 'Destino' },
    { clave: 'tipo', titulo: 'Tipo', texto: (x) => tiposTransferencia[x.tipo], ordenable: true },
    { clave: 'monto', titulo: 'Monto', tipo: 'moneda', ordenable: true },
    {
      clave: 'anuladaEn',
      titulo: 'Estado',
      tipo: 'estado',
      texto: (x) => (x.anuladaEn ? 'Anulada' : 'Completada'),
    },
  ];
  readonly listar: FuenteTabla<TransferenciaDto> = (q) =>
    this.api.transferenciasListar(consultaTransferencias(q));
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesTransferencias(
      { ...consultaTransferencias(q, true), formato },
      'response',
    );
  ver(t: TransferenciaDto) {
    void this.panel.abrir(DetalleTransferenciaComponent, t.id);
  }
}
