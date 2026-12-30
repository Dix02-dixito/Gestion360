import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { EsqueletoCargaComponent } from '@app/compartido/componentes/esqueleto-carga/esqueleto-carga.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { ChangeDetectionStrategy, Component, computed, signal, inject } from '@angular/core';
import { AccionInventario } from '@app/nucleo/api/model/accionInventario';
import { ClaseAbc } from '@app/nucleo/api/model/claseAbc';
import { ProductoRendimientoDto } from '@app/nucleo/api/model/productoRendimientoDto';
import { PuntoMargenDto } from '@app/nucleo/api/model/puntoMargenDto';
import { RecomendacionDto } from '@app/nucleo/api/model/recomendacionDto';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ReportesService } from '@app/nucleo/api/api/reportes.service';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { FuenteTabla, ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { opciones, fechas } from '@app/nucleo/utilidades/comercio';
import { valorEnum } from '@app/nucleo/utilidades/abastecimiento';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';

import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { consultaProductosAbc } from '@app/nucleo/utilidades/finanzas';
const clases = {
  A: { color: '#006D5F', radio: 12, descripcion: 'Primer 70 % de ventas' },
  B: { color: '#554294', radio: 9, descripcion: 'Siguiente 20 %' },
  C: { color: '#A86A12', radio: 6, descripcion: 'Último 10 %' },
};
function consultaSugerencias(q: ConsultaTabla, completa = false) {
  return {
    ...consultaProductosAbc(q, completa),
    accion: valorEnum(AccionInventario, q.filtros['accion']),
  };
}

@Component({
  selector: 'g-rendimiento-productos',
  imports: [
    EncabezadoPaginaComponent,
    TarjetaComponent,
    GraficoComponent,
    EsqueletoCargaComponent,
    AlertaComponent,
    BotonComponent,
    TablaDatosComponent,
  ],
  templateUrl: './rendimiento-productos.component.html',
  styleUrl: './rendimiento-productos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RendimientoProductosComponent {
  private readonly api = inject(ReportesService);
  private readonly informes = inject(ExportacionesService);
  private readonly inventario = inject(ServicioInventario);
  private readonly router = inject(Router);
  readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly consulta = consultaReactiva(
    () => null,
    () => this.inventario.categorias(),
  );
  readonly filtros = computed<FiltroTabla[]>(() => [
    {
      clave: 'categoriaId',
      titulo: 'Todas las categorías',
      opciones: this.consulta.datos()?.map((c) => ({ valor: c.id, etiqueta: c.nombre })) ?? [],
    },
    {
      clave: 'clasificacion',
      titulo: 'Todas las clases',
      opciones: opciones(ClaseAbc, (v) => 'Clase ' + v),
    },
    ...fechas,
  ]);
  readonly filtrosSugerencias = computed<FiltroTabla[]>(() => [
    { clave: 'accion', titulo: 'Todas las acciones', opciones: opciones(AccionInventario) },
    ...this.filtros(),
  ]);
  private readonly puntos = signal<PuntoMargenDto[]>([]);
  readonly grafico = computed<ConfiguracionGrafico>(() => ({
    tipo: 'burbuja',
    ejeX: 'Unidades vendidas',
    ejeY: 'Margen',
    unidad: 'porcentaje',
    puntos: this.puntos().map((p) => ({
      x: p.unidades,
      y: p.margen,
      r: clases[p.clasificacion].radio,
      color: clases[p.clasificacion].color,
      nombre: p.nombre + ' · Clase ' + p.clasificacion,
    })),
  }));
  readonly distribucion = computed(() =>
    Object.values(ClaseAbc).map((clase) => ({
      clase,
      ...clases[clase],
      cantidad: this.puntos().filter((p) => p.clasificacion === clase).length,
    })),
  );
  readonly identificar = (p: { productoId: string }) => p.productoId;
  readonly columnas: ColumnaTabla<ProductoRendimientoDto>[] = [
    { clave: 'nombre', anchoMinimo: 185, titulo: 'Producto', ordenable: true },
    { clave: 'sku', anchoMinimo: 138, titulo: 'SKU', ordenable: true },
    { clave: 'unidades', titulo: 'Unidades', alineacion: 'derecha', ordenable: true },
    { clave: 'ventas', titulo: 'Ventas', ordenable: true, tipo: 'moneda' },
    { clave: 'ganancia', titulo: 'Ganancia', ordenable: true, tipo: 'moneda' },
    { clave: 'margen', titulo: 'Margen', ordenable: true, tipo: 'porcentaje' },
    {
      clave: 'rotacion',
      titulo: 'Rotación',
      ordenable: true,
      alineacion: 'derecha',
      texto: (p) => (p.rotacion == null ? '—' : p.rotacion + '×'),
    },
    { clave: 'clasificacion', titulo: 'ABC', ordenable: true, alineacion: 'centro' },
  ];
  readonly recomendaciones: ColumnaTabla<RecomendacionDto>[] = [
    { clave: 'nombre', anchoMinimo: 185, titulo: 'Producto', ordenable: true },
    { clave: 'accion', titulo: 'Acción', ordenable: true },
    { clave: 'motivo', anchoMinimo: 225, titulo: 'Motivo' },
    { clave: 'stock', titulo: 'Stock', alineacion: 'derecha', ordenable: true },
    { clave: 'unidadesSugeridas', titulo: 'Unid. sugeridas', alineacion: 'derecha' },
    {
      clave: 'diasParaAgotar',
      titulo: 'Cobertura',
      ordenable: true,
      texto: (p) => (p.diasParaAgotar == null ? '—' : p.diasParaAgotar + ' días'),
    },
    { clave: 'montoInmovilizado', titulo: 'Inmovilizado', tipo: 'moneda', ordenable: true },
  ];
  readonly fuente: FuenteTabla<ProductoRendimientoDto> = (q) =>
    this.api
      .reportesRendimientoProductos(consultaProductosAbc(q))
      .pipe(tap((r) => this.puntos.set(r.margenVsUnidades)));
  readonly sugerencias: FuenteTabla<RecomendacionDto> = (q) =>
    this.api.reportesRecomendaciones(consultaSugerencias(q));
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesReportesRendimientoProductos(
      { ...consultaProductosAbc(q, true), formato },
      'response',
    );
  readonly exportarSugerencias: ExportarTabla = (q, formato) =>
    this.informes.exportacionesReportesRecomendaciones(
      { ...consultaSugerencias(q, true), formato },
      'response',
    );
  ver(p: { productoId: string }) {
    void this.router.navigate(['/negocio/productos', p.productoId]);
  }
}
