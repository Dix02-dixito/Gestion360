import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { SelectorMesComponent } from '@app/compartido/componentes/selector-mes/selector-mes.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { LucideCoffee, LucideCalendar, LucideChartPie, LucideActivity } from '@lucide/angular';
import { RouterLink } from '@angular/router';
import { GastoHormigaDto } from '@app/nucleo/api/model/gastoHormigaDto';
import { GastosHormigaService } from '@app/nucleo/api/api/gastosHormiga.service';
import { CategoriasPersonalesService } from '@app/nucleo/api/api/categoriasPersonales.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { consultaReactiva, todasLasPaginas } from '@app/nucleo/utilidades/consulta';
import { filtroEstado, consultaPorEstado } from '@app/nucleo/utilidades/inventario';
import { estadoEditable, campoEstado, campoNumero } from '@app/nucleo/utilidades/abastecimiento';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { forkJoin } from 'rxjs';
import { mesPersonal, categoriaCampo } from '@app/nucleo/utilidades/personal';
@Component({
  selector: 'g-gastos-hormiga',
  imports: [
    PaginaMantenimientoComponent,
    SelectorMesComponent,
    BotonComponent,
    IndicadoresComponent,
    TarjetaComponent,
    GraficoComponent,
    ElementoListaComponent,
    EstadoConsultaComponent,
    RouterLink,
  ],
  templateUrl: './gastos-hormiga.component.html',
  styleUrl: './gastos-hormiga.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GastosHormigaComponent {
  private readonly api = inject(GastosHormigaService);
  private readonly categorias = inject(CategoriasPersonalesService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly mes = mesPersonal();
  readonly catalogo = consultaReactiva(
    () => null,
    () =>
      todasLasPaginas((page) =>
        this.categorias.categoriasPersonalesListar({ tipo: 'Gasto', page, pageSize: 100 }),
      ),
  );
  readonly consulta = consultaReactiva(this.mes, (m) =>
    forkJoin({
      analisis: this.api.gastosHormigaAnalisis(m),
      gastos: todasLasPaginas((page) =>
        this.api.gastosHormigaListar({ ...m, page, pageSize: 100, estado: 'Activo' }),
      ),
    }),
  );
  readonly dona = computed<ConfiguracionGrafico>(() => {
    const filas = this.consulta.datos()?.gastos ?? [];
    return {
      tipo: 'dona',
      etiquetas: filas.map((x) => x.descripcion),
      series: [{ nombre: 'Costo mensual', valores: filas.map((x) => x.totalMensual) }],
    };
  });
  readonly dinero = moneda;
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const d = this.consulta.datos()?.analisis;
    return d
      ? [
          { nombre: 'Total mensual', valor: moneda(d.totalMensual), icono: LucideCoffee },
          { nombre: 'Proyección anual', valor: moneda(d.totalAnual), icono: LucideCalendar },
          {
            nombre: 'Sobre tus gastos',
            valor: d.porcentajeSobreGastos == null ? '—' : porcentaje(d.porcentajeSobreGastos),
            icono: LucideChartPie,
          },
          {
            nombre: 'Variación mensual',
            valor: moneda(d.variacion),
            detalle: 'Mes anterior ' + moneda(d.mesAnterior),
            icono: LucideActivity,
            tono: d.variacion > 0 ? 'aviso' : 'ok',
          },
        ]
      : [];
  });
  exportar() {
    const m = this.mes();
    void this.exportacion.abrir({
      titulo: 'Análisis de gastos hormiga',
      descargar: (formato) =>
        this.informes.exportacionesGastosHormigaAnalisis({ ...m, formato }, 'response'),
    });
  }
  readonly config = computed<Mantenimiento<GastoHormigaDto>>(() => {
    const m = this.mes(),
      categoria = categoriaCampo(this.catalogo.datos() ?? [], false);
    const parametros = (q: ConsultaTabla, completa = false) => ({
      ...consultaPorEstado(q, completa),
      ...m,
      categoriaId: q.filtros['categoriaId'],
    });
    return {
      clave: 'gastos-hormiga',
      titulo: 'Gastos hormiga',
      subtitulo: 'Identifica las compras pequeñas que se repiten cada mes.',
      singular: 'gasto hormiga',
      nuevo: 'Nuevo gasto hormiga',
      editar: 'Editar gasto hormiga',
      nombre: (x) => x.descripcion,
      columnas: [
        { clave: 'descripcion', titulo: 'Descripción', ordenable: true },
        { clave: 'costoUnitario', titulo: 'Costo unitario', tipo: 'moneda', ordenable: true },
        { clave: 'vecesAlMes', titulo: 'Veces al mes', ordenable: true },
        { clave: 'totalMensual', titulo: 'Mensual', tipo: 'moneda', ordenable: true },
        { clave: 'totalAnual', titulo: 'Anual', tipo: 'moneda' },
        { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
      ],
      filtros: [
        { clave: 'categoriaId', titulo: 'Todas las categorías', opciones: categoria.opciones },
        filtroEstado,
      ],
      campos: [
        { clave: 'descripcion', etiqueta: 'Descripción', obligatorio: true, maximoCaracteres: 240 },
        categoria,
        campoNumero('costoUnitario', 'Costo unitario (S/)', null, false, 0.01),
        campoNumero('vecesAlMes', 'Veces al mes', 1, true, 1),
        campoEstado,
      ],
      listar: (q) => this.api.gastosHormigaListar(parametros(q)),
      exportar: (q, formato) =>
        this.informes.exportacionesGastosHormiga({ ...parametros(q, true), formato }, 'response'),
      guardar: (v, x, context) => {
        const datosHormiga = {
          ...m,
          descripcion: String(v['descripcion']).trim(),
          costoUnitario: Number(v['costoUnitario']),
          vecesAlMes: Number(v['vecesAlMes']),
          categoriaId: String(v['categoriaId'] ?? '') || null,
          estado: estadoEditable(v['estado']),
          rowVersion: x?.rowVersion,
        };
        return x
          ? this.api.gastosHormigaActualizar({ id: x.id, datosHormiga }, 'body', false, { context })
          : this.api.gastosHormigaCrear({ datosHormiga }, 'body', false, { context });
      },
      archivar: (x) => this.api.gastosHormigaArchivar({ id: x.id }),
      restaurar: (x) => this.api.gastosHormigaRestaurar({ id: x.id }),
    };
  });
}
