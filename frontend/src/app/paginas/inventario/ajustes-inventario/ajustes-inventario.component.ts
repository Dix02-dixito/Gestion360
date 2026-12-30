import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { tap } from 'rxjs';
import { LucideDynamicIcon, LucideArrowRight, LucideCheck } from '@lucide/angular';
import { InventarioService } from '@app/nucleo/api/api/inventario.service';
import { MotivoAjuste } from '@app/nucleo/api/model/motivoAjuste';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { Accion } from '@app/nucleo/utilidades/accion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { entero } from '@app/nucleo/utilidades/validadores';
import { motivos, proyectarStock } from '@app/nucleo/utilidades/inventario';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { MiniaturaProductoComponent } from '@app/compartido/componentes/miniatura-producto/miniatura-producto.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
@Component({
  selector: 'g-ajustes-inventario',
  imports: [
    RouterLink,
    ReactiveFormsModule,
    LucideDynamicIcon,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    BotonComponent,
    AlertaComponent,
    EstadoConsultaComponent,
    EstadoVacioComponent,
    ControlSegmentadoComponent,
    FormularioDinamicoComponent,
    MiniaturaProductoComponent,
    InsigniaEstadoComponent,
  ],
  templateUrl: './ajustes-inventario.component.html',
  styleUrl: './ajustes-inventario.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AjustesInventarioComponent {
  private readonly api = inject(InventarioService);
  private readonly servicio = inject(ServicioInventario);
  private readonly modal = inject(ServicioModal);
  private readonly parametros = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });
  readonly accion = new Accion();
  readonly iconos = { flecha: LucideArrowRight, guardar: LucideCheck };
  readonly tipos = [
    { valor: 'aumentar', etiqueta: 'Aumentar' },
    { valor: 'disminuir', etiqueta: 'Disminuir' },
  ];
  readonly direccion = signal('aumentar');
  readonly confirmando = signal(false);
  readonly reponer = computed(() => this.parametros().get('accion') === 'reponer');
  private readonly selector: Campo = {
    clave: 'productoId',
    etiqueta: 'Producto',
    obligatorio: true,
    tipo: 'selector',
    ejemplo: 'Selecciona un producto',
  };
  readonly campos: Campo[] = [
    {
      clave: 'cantidad',
      etiqueta: 'Cantidad',
      tipo: 'numero',
      obligatorio: true,
      ancho: 'mitad',
      min: 1,
      max: 2147483647,
      paso: 1,
      validadores: [entero],
      ejemplo: '0',
    },
    {
      clave: 'motivo',
      etiqueta: 'Motivo',
      tipo: 'selector',
      obligatorio: true,
      ancho: 'mitad',
      opciones: Object.entries(motivos).map(([valor, etiqueta]) => ({ valor, etiqueta })),
    },
    {
      clave: 'observacion',
      etiqueta: 'Observación',
      tipo: 'area',
      maximoCaracteres: 240,
      ejemplo: 'Describe el motivo de la diferencia…',
    },
  ];
  readonly formulario = crearFormulario([this.selector, ...this.campos]);
  private readonly valores = toSignal(this.formulario.valueChanges);
  private origen?: string;
  readonly consulta = consultaReactiva(this.parametros, (params) =>
    this.servicio.productos(true).pipe(
      tap((productos) => {
        const origen = (params.get('productoId') ?? '') + '/' + params.get('accion');
        const cambio = origen !== this.origen;
        const sugerido = cambio
          ? params.get('productoId')
          : this.formulario.controls['productoId'].value;
        if (cambio) this.direccion.set('aumentar');
        this.origen = origen;
        const p = productos.find((p) => p.id === sugerido);
        this.formulario.reset({ productoId: p?.id ?? '', cantidad: null, motivo: '', observacion: '' });
        this.accion.limpiar();
      }),
    ),
  );
  readonly seleccion = computed<Campo[]>(() => [
    {
      ...this.selector,
      opciones:
        this.consulta.datos()?.map((p) => ({ valor: p.id, etiqueta: p.nombre + ' · ' + p.sku })) ?? [],
    },
  ]);
  readonly producto = computed(() =>
    this.consulta.datos()?.find((p) => p.id === this.valores()?.['productoId']),
  );
  readonly nuevo = computed(() => {
    const p = this.producto();
    return p
      ? proyectarStock(p.stock, Number(this.valores()?.['cantidad']), this.direccion() === 'aumentar')
      : null;
  });
  readonly situacion = computed(() => {
    const p = this.producto(),
      nuevo = this.nuevo();
    if (!p || nuevo == null) return p?.situacion ?? '';
    return nuevo === 0 ? 'Agotado' : nuevo <= p.stockMinimo ? 'StockBajo' : 'Normal';
  });
  readonly insuficiente = computed(
    () =>
      this.direccion() === 'disminuir' &&
      Number(this.valores()?.['cantidad']) > (this.producto()?.stock ?? Infinity),
  );
  async guardar() {
    this.formulario.markAllAsTouched();
    const p = this.producto(),
      nuevo = this.nuevo(),
      v = this.formulario.getRawValue();
    const motivo = Object.values(MotivoAjuste).find((m) => m === v['motivo']);
    if (
      !p ||
      !motivo ||
      nuevo == null ||
      this.formulario.invalid ||
      this.confirmando() ||
      this.accion.ocupada() ||
      this.accion.conflicto()
    )
      return;
    const aumentar = this.direccion() === 'aumentar';
    const ajustarStock = {
      productoId: p.id,
      aumentar,
      cantidad: Number(v['cantidad']),
      motivo,
      observacion: String(v['observacion'] ?? '').trim() || null,
      rowVersion: p.rowVersion,
    };
    this.confirmando.set(true);
    const confirmar = await this.modal.confirmar({
      titulo: 'Confirmar ajuste de stock',
      texto:
        p.nombre +
        ' pasará de ' +
        p.stock +
        ' a ' +
        nuevo +
        ' unidades por ' +
        motivos[motivo].toLocaleLowerCase('es-PE') +
        '.',
      confirmar: 'Confirmar ajuste',
      peligro: !aumentar,
    });
    this.confirmando.set(false);
    if (!confirmar) return;
    this.accion.ejecutar(
      this.api.inventarioAjustar({ ajustarStock }, 'body', false, {
        context: contextoFormulario(this.formulario),
      }),
      () => this.consulta.recargar(),
      'Stock actualizado a ' + nuevo + ' unidades.',
    );
  }
}
