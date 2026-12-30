import { HttpContext } from '@angular/common/http';
import { SILENCIOSO } from '@app/nucleo/autenticacion/interceptor-errores';
import { Component, ChangeDetectionStrategy, inject } from '@angular/core';
import { firstValueFrom, of, forkJoin, map, catchError, switchMap } from 'rxjs';
import { LucideCheck, LucideX } from '@lucide/angular';
import { DevolucionDto } from '@app/nucleo/api/model/devolucionDto';
import { DevolucionesService } from '@app/nucleo/api/api/devoluciones.service';
import { EstadoDevolucion } from '@app/nucleo/api/model/estadoDevolucion';
import { SolucionDevolucion } from '@app/nucleo/api/model/solucionDevolucion';
import { DatosDevolucion } from '@app/nucleo/api/model/datosDevolucion';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { VentasService } from '@app/nucleo/api/api/ventas.service';
import { PedidosService } from '@app/nucleo/api/api/pedidos.service';
import { AprobarDevolucionComponent } from '../aprobar-devolucion/aprobar-devolucion.component';
import { EditorDevolucionComponent } from '../editor-devolucion/editor-devolucion.component';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import {
  consultaDevoluciones,
  fechas,
  filtroArchivo,
  opciones,
  fechaHora,
} from '@app/nucleo/utilidades/comercio';
import { entero } from '@app/nucleo/utilidades/validadores';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';

type Devolucion = DevolucionDto & { documento?: string; producto?: string; archivada?: boolean };
const abierta = (d: DevolucionDto) => d.estado === 'Pendiente' || d.estado === 'EnRevision';
const solucion = (s: SolucionDevolucion) => (s === 'NotaCredito' ? 'Nota de crédito' : s);

@Component({
  selector: 'g-devoluciones',
  imports: [PaginaMantenimientoComponent],
  templateUrl: './devoluciones.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DevolucionesComponent {
  private readonly api = inject(DevolucionesService);
  private readonly informes = inject(ExportacionesService);
  private readonly ventas = inject(VentasService);
  private readonly pedidos = inject(PedidosService);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  readonly config: Mantenimiento<Devolucion> = {
    clave: 'devoluciones',
    titulo: 'Devoluciones',
    subtitulo: 'Gestiona reembolsos, cambios y notas de crédito.',
    singular: 'devolución',
    nuevo: 'Nueva devolución',
    editar: 'Editar devolución',
    buscar: 'Buscar por motivo…',
    tamano: 8,
    nombre: (d) => d.documento || 'Devolución',
    editor: EditorDevolucionComponent,
    editable: (d) => !!d.ventaId && abierta(d),
    archivable: (d) => !d.pedidoId || !abierta(d),
    archivado: (d) => !!d.archivada,
    filtros: [
      {
        clave: 'estado',
        titulo: 'Todos los estados',
        opciones: opciones(EstadoDevolucion, (e) => (e === 'EnRevision' ? 'En revisión' : e)),
      },
      filtroArchivo,
      ...fechas,
    ],
    columnas: [
      { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
      { clave: 'documento', titulo: 'Documento' },
      { clave: 'producto', titulo: 'Producto' },
      {
        clave: 'cantidad',
        titulo: 'Cantidad',
        ordenable: true,
        texto: (d) => (d.pedidoId ? '—' : String(d.cantidad)),
      },
      { clave: 'solucion', titulo: 'Solución', texto: (d) => solucion(d.solucion) },
      { clave: 'monto', titulo: 'Monto', tipo: 'moneda', ordenable: true },
      { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
    ],
    campos: [
      { clave: 'ventaId', etiqueta: 'Venta', tipo: 'selector', obligatorio: true },
      { clave: 'productoId', etiqueta: 'Producto', tipo: 'selector', obligatorio: true },
      {
        clave: 'cantidad',
        etiqueta: 'Cantidad',
        tipo: 'numero',
        inicial: 1,
        min: 1,
        paso: 1,
        obligatorio: true,
        validadores: [entero],
      },
      { clave: 'motivo', etiqueta: 'Motivo', tipo: 'area', obligatorio: true, maximoCaracteres: 240 },
      {
        clave: 'solucion',
        etiqueta: 'Solución',
        tipo: 'selector',
        obligatorio: true,
        opciones: opciones(SolucionDevolucion, solucion),
        inicial: 'Reembolso',
      },
      { clave: 'reingresarStock', etiqueta: 'Reingresar a inventario', tipo: 'interruptor' },
      { clave: 'enRevision', etiqueta: 'En revisión', tipo: 'interruptor' },
    ],
    valores: (d) => ({
      ventaId: d.ventaId ?? '',
      productoId: d.productoId ?? '',
      cantidad: d.cantidad,
      motivo: d.motivo,
      solucion: d.solucion,
      reingresarStock: d.reingresarStock,
      enRevision: d.estado === 'EnRevision',
    }),
    listar: (q) =>
      this.api.devolucionesListar(consultaDevoluciones(q)).pipe(
        switchMap((p) => {
          if (!p.items.length) return of({ ...p, items: [] });
          const opcional = { context: new HttpContext().set(SILENCIOSO, true) };
          const ventas = new Map(
            p.items.flatMap((d) =>
              d.ventaId
                ? [
                    [
                      d.ventaId,
                      this.ventas
                        .ventasObtener({ id: d.ventaId }, 'body', false, opcional)
                        .pipe(catchError(() => of(null))),
                    ] as const,
                  ]
                : [],
            ),
          );
          const pedidos = new Map(
            p.items.flatMap((d) =>
              d.pedidoId
                ? [
                    [
                      d.pedidoId,
                      this.pedidos
                        .pedidosObtener({ id: d.pedidoId }, 'body', false, opcional)
                        .pipe(catchError(() => of(null))),
                    ] as const,
                  ]
                : [],
            ),
          );
          return forkJoin({
            ventas: ventas.size ? forkJoin([...ventas.values()]) : of([]),
            pedidos: pedidos.size ? forkJoin([...pedidos.values()]) : of([]),
          }).pipe(
            map((res) => ({
              ...p,
              items: p.items.map((d) => {
                const venta = res.ventas.find((v) => v?.id === d.ventaId);
                const pedido = res.pedidos.find((v) => v?.id === d.pedidoId);
                return {
                  ...d,
                  archivada: q.filtros['archivados'] === 'si',
                  documento:
                    venta?.numero ??
                    pedido?.numero ??
                    (d.ventaId ? 'Venta ' : 'Pedido ') + (d.ventaId ?? d.pedidoId)?.slice(0, 8),
                  producto:
                    venta?.items.find((i) => i.productoId === d.productoId)?.producto ??
                    (d.pedidoId ? 'Anticipo' : '—'),
                };
              }),
            })),
          );
        }),
      ),
    exportar: (q, formato) =>
      this.informes.exportacionesDevoluciones({ ...consultaDevoluciones(q, true), formato }, 'response'),
    guardar: (v, d, context) => {
      const datosDevolucion: DatosDevolucion = {
        ventaId: String(v['ventaId']),
        productoId: String(v['productoId']),
        cantidad: Number(v['cantidad']),
        motivo: String(v['motivo']).trim(),
        solucion: Object.values(SolucionDevolucion).find((s) => v['solucion'] === s) ?? 'Reembolso',
        reingresarStock: !!v['reingresarStock'],
        enRevision: !!v['enRevision'],
        rowVersion: d?.rowVersion,
      };
      return d
        ? this.api.devolucionesActualizar({ id: d.id, datosDevolucion }, 'body', false, { context })
        : this.api.devolucionesCrear({ datosDevolucion }, 'body', false, { context });
    },
    archivar: (d) => this.api.devolucionesArchivar({ id: d.id }),
    restaurar: (d) => this.api.devolucionesRestaurar({ id: d.id }),
    acciones: [
      {
        etiqueta: 'Aprobar',
        icono: LucideCheck,
        visible: abierta,
        ejecutar: async (d) => !!(await this.modal.abrir(AprobarDevolucionComponent, d)),
      },
      {
        etiqueta: 'Rechazar',
        icono: LucideX,
        visible: abierta,
        ejecutar: async (d) => {
          if (
            !(await this.modal.confirmar({
              titulo: 'Rechazar devolución',
              texto: '¿Quieres rechazar la solicitud de ' + moneda(d.monto) + ' de ' + d.documento + '?',
              confirmar: 'Rechazar',
              peligro: true,
            }))
          )
            return false;
          await firstValueFrom(this.api.devolucionesRechazar({ id: d.id }));
          this.avisos.mostrar('Devolución rechazada.');
          return true;
        },
      },
    ],
    detalle: (d) => [
      { etiqueta: 'Registro', valor: fechaHora(d.fecha) },
      { etiqueta: 'Producto', valor: d.producto ?? '—' },
      { etiqueta: 'Cantidad', valor: d.cantidad || '—' },
      { etiqueta: 'Motivo', valor: d.motivo },
      { etiqueta: 'Solución', valor: solucion(d.solucion) },
      { etiqueta: 'Importe', valor: moneda(d.monto) },
      { etiqueta: 'Reingreso a inventario', valor: d.reingresarStock ? 'Sí' : 'No' },
      { etiqueta: 'Estado', valor: d.estado === 'EnRevision' ? 'En revisión' : d.estado },
      { etiqueta: 'Resolución', valor: d.resueltaEn ? fechaHora(d.resueltaEn) : '—' },
      ...(d.solucion === 'NotaCredito'
        ? [
            { etiqueta: 'Crédito aplicado', valor: moneda(d.creditoAplicado) },
            { etiqueta: 'Crédito disponible', valor: moneda(d.creditoDisponible) },
          ]
        : []),
    ],
  };
}
