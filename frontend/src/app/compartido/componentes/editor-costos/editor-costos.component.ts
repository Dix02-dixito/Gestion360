import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { LucideCheck, LucidePencil, LucidePlus, LucideTrash2 } from '@lucide/angular';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
import { TipoLineaCompra } from '@app/nucleo/api/model/tipoLineaCompra';
import {
  ArticuloCosto,
  LineaCosto,
  LineasCosto,
  cantidadConUnidad,
} from '@app/nucleo/utilidades/abastecimiento';
import { importeValido } from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-editor-costos',
  imports: [ControlSegmentadoComponent, BotonComponent, BotonIconoComponent, ReactiveFormsModule],
  templateUrl: './editor-costos.component.html',
  styleUrl: './editor-costos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditorCostosComponent {
  readonly articulos = input.required<readonly ArticuloCosto[]>();
  readonly modelo = input.required<LineasCosto>();
  readonly iconos = {
    agregar: LucidePlus,
    editar: LucidePencil,
    quitar: LucideTrash2,
    guardar: LucideCheck,
  };
  readonly dinero = moneda;
  readonly cantidad = cantidadConUnidad;
  readonly error = signal('');
  readonly editando = signal('');
  readonly tipo = new FormControl<TipoLineaCompra>('Producto', { nonNullable: true });
  readonly id = new FormControl('', { nonNullable: true });
  readonly unidades = new FormControl<number | null>(1, Validators.required);
  readonly costo = new FormControl<number | null>(null, [
    Validators.required,
    Validators.min(0.01),
    importeValido,
  ]);
  private readonly eleccion = toSignal(this.tipo.valueChanges, { initialValue: this.tipo.value });
  private readonly clave = toSignal(this.id.valueChanges, { initialValue: '' });
  readonly lista = computed(() =>
    this.articulos().filter((a) => a.tipo === (this.modelo().receta ? 'MateriaPrima' : this.eleccion())),
  );
  readonly articulo = computed(() => this.lista().find((a) => a.id === this.clave()));
  readonly ayuda = computed(() => {
    const a = this.articulo();
    return a ? 'Stock actual · ' + cantidadConUnidad(a.stock, a.unidad) : '';
  });
  constructor() {
    this.tipo.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.id.reset());
    this.id.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => {
      const a = this.lista().find((x) => x.id === id);
      this.costo.reset(a?.costo ?? null);
      this.error.set('');
      this.modelo().pendiente.set(!!id || !!this.editando());
    });
  }
  agregar() {
    const a = this.articulo();
    if (!a) {
      this.error.set('Selecciona un artículo.');
      return;
    }
    const error = this.modelo().guardar(
      a,
      Number(this.unidades.value),
      Number(this.costo.value),
      this.editando(),
    );
    if (error) {
      this.error.set(error);
      return;
    }
    this.limpiar();
  }
  editar(l: LineaCosto) {
    this.editando.set(l.articulo.id);
    this.tipo.setValue(l.articulo.tipo);
    this.id.setValue(l.articulo.id);
    this.unidades.setValue(l.cantidad);
    this.costo.setValue(l.costo);
  }
  quitar(id: string) {
    this.modelo().quitar(id);
    if (id === this.editando()) this.limpiar();
  }
  limpiar() {
    this.editando.set('');
    this.id.reset();
    this.unidades.reset(1);
    this.error.set('');
  }
}
