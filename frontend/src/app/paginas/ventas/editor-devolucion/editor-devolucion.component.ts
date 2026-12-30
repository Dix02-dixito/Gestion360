import {
  Component,
  ChangeDetectionStrategy,
  input,
  inject,
  signal,
  computed,
  effect,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Validators } from '@angular/forms';
import { forkJoin, of, map, switchMap, startWith } from 'rxjs';
import { DevolucionDto } from '@app/nucleo/api/model/devolucionDto';
import { VentasService } from '@app/nucleo/api/api/ventas.service';
import { DevolucionesService } from '@app/nucleo/api/api/devoluciones.service';
import { VentaDto } from '@app/nucleo/api/model/ventaDto';
import { consultaReactiva, todasLasPaginas } from '@app/nucleo/utilidades/consulta';
import { disponibleParaDevolver } from '@app/nucleo/utilidades/comercio';
import { moneda, fechaCorta } from '@app/nucleo/utilidades/formatos';
import { Campo, Formulario } from '@app/compartido/modelos/campo';
import { BarraFiltrosComponent } from '@app/compartido/componentes/barra-filtros/barra-filtros.component';
import { PaginacionComponent } from '@app/compartido/componentes/paginacion/paginacion.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
@Component({
  selector: 'g-editor-devolucion',
  imports: [
    BarraFiltrosComponent,
    PaginacionComponent,
    FormularioDinamicoComponent,
    EstadoConsultaComponent,
    AlertaComponent,
  ],
  templateUrl: './editor-devolucion.component.html',
  styleUrl: './editor-devolucion.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditorDevolucionComponent {
  readonly formulario = input.required<Formulario>();
  readonly fila = input<DevolucionDto>();
  readonly campos = input.required<readonly Campo[]>();
  readonly enviado = input(false);
  private readonly ventas = inject(VentasService);
  private readonly devoluciones = inject(DevolucionesService);
  readonly busqueda = signal('');
  readonly pagina = signal(1);
  private readonly valores = toSignal(
    toObservable(this.formulario).pipe(
      switchMap((f) => f.valueChanges.pipe(startWith(f.getRawValue()))),
    ),
  );
  readonly ventaId = computed(() => String(this.valores()?.['ventaId'] ?? ''));
  private readonly productoId = computed(() => String(this.valores()?.['productoId'] ?? ''));
  readonly ventasConsulta = consultaReactiva(
    () => ({ page: this.pagina(), search: this.busqueda(), edicion: !!this.fila() }),
    (q) =>
      q.edicion
        ? of({ totalItems: 0, opciones: [] })
        : this.ventas
            .ventasListar({
              page: q.page,
              pageSize: 8,
              search: q.search || undefined,
              sortBy: 'fecha',
              sortDir: 'desc',
            })
            .pipe(
              map((p) => ({
                totalItems: p.totalItems,
                opciones: p.items.map((v) => ({
                  valor: v.id,
                  etiqueta:
                    v.numero +
                    ' · ' +
                    v.cliente +
                    ' · ' +
                    moneda(v.total) +
                    (v.estado === 'Anulada' ? ' · Anulada' : ''),
                  deshabilitada: v.estado === 'Anulada',
                })),
              })),
            ),
  );
  readonly campoVenta = computed<Campo[]>(() => [
    { ...this.campos()[0], opciones: this.ventasConsulta.datos()?.opciones ?? [] },
  ]);
  readonly detalle = consultaReactiva(this.ventaId, (id) =>
    !id
      ? of(null)
      : forkJoin({
          venta: this.ventas.ventasObtener({ id }),
          activas: todasLasPaginas((page) =>
            this.devoluciones.devolucionesListar({ ventaId: id, page, pageSize: 100 }),
          ),
          aprobadas: todasLasPaginas((page) =>
            this.devoluciones.devolucionesListar({
              ventaId: id,
              archivados: true,
              estado: 'Aprobada',
              page,
              pageSize: 100,
            }),
          ),
        }).pipe(
          map(({ venta, activas, aprobadas }) => this.preparar(venta, [...activas, ...aprobadas])),
        ),
  );
  private preparar(venta: VentaDto, previas: DevolucionDto[]) {
    return {
      titulo: venta.numero + ' · ' + fechaCorta(venta.fecha) + ' · ' + venta.cliente,
      opciones: venta.items.map((l) => {
        const disponibles = disponibleParaDevolver(l.cantidad, previas, l.productoId, this.fila()?.id);
        return {
          valor: l.productoId,
          etiqueta: l.producto + ' · ' + disponibles + ' de ' + l.cantidad + ' disponibles',
          disponibles,
          deshabilitada: !disponibles,
        };
      }),
    };
  }
  readonly producto = computed(() =>
    this.detalle.datos()?.opciones.find((o) => o.valor === this.productoId()),
  );
  readonly entradas = computed<Campo[]>(() =>
    [
      { ...this.campos()[1], opciones: this.detalle.datos()?.opciones ?? [] },
      { ...this.campos()[2], max: this.producto()?.disponibles ?? 0 },
      ...this.campos().slice(3),
    ].slice(this.fila() ? 1 : 0),
  );
  constructor() {
    effect(() => {
      const cantidad = this.formulario().controls['cantidad'];
      const maximo = this.producto()?.disponibles ?? 0;
      cantidad.setValidators([
        Validators.required,
        Validators.min(1),
        Validators.max(maximo),
        ...(this.campos()[2].validadores ?? []),
      ]);
      cantidad.updateValueAndValidity();
    });
    effect(() => {
      this.ventaId();
      if (!this.fila()) this.formulario().controls['productoId'].reset('');
    });
  }
  paginar(page: number, search = this.busqueda()) {
    this.formulario().controls['ventaId'].reset('');
    this.busqueda.set(search);
    this.pagina.set(page);
  }
}
