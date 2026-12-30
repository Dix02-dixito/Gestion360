import { ChangeDetectionStrategy, Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { map } from 'rxjs';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EditorCostosComponent } from '@app/compartido/componentes/editor-costos/editor-costos.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { DatosReceta } from '@app/nucleo/api/model/datosReceta';
import { RecetaDto } from '@app/nucleo/api/model/recetaDto';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { ServicioAbastecimiento } from '@app/nucleo/servicios/servicio-abastecimiento';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import {
  LineasCosto,
  campoEstado,
  campoNumero,
  estadoEditable,
} from '@app/nucleo/utilidades/abastecimiento';
import { Accion } from '@app/nucleo/utilidades/accion';
import { centimos } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-editor-receta',
  imports: [
    PanelLateralComponent,
    AlertaComponent,
    FormularioDinamicoComponent,
    EditorCostosComponent,
    ElementoListaComponent,
    EstadoConsultaComponent,
    BotonComponent,
    ReactiveFormsModule,
  ],
  templateUrl: './editor-receta.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditorRecetaComponent {
  readonly capa = inyectarCapa<RecetaDto | null, RecetaDto>();
  readonly original = this.capa.datos;
  private readonly servicio = inject(ServicioAbastecimiento);
  readonly accion = new Accion();
  readonly lineas = new LineasCosto(true);
  readonly dinero = moneda;
  private readonly datos: Campo[] = [
    { clave: 'nombre', etiqueta: 'Nombre de la receta', obligatorio: true, maximoCaracteres: 240 },
    { clave: 'productoId', etiqueta: 'Producto final', tipo: 'selector', obligatorio: true },
    campoNumero('rendimiento', 'Unidades por lote', 1, true, 1),
    { ...campoEstado, ancho: 'mitad' },
    campoNumero('manoObra', 'Mano de obra (S/)'),
    campoNumero('costosIndirectos', 'Costos indirectos (S/)'),
  ];
  readonly formulario = crearFormulario(
    this.datos,
    this.original
      ? {
          nombre: this.original.nombre,
          productoId: this.original.productoId,
          rendimiento: this.original.rendimiento,
          estado: this.original.estado,
          manoObra: this.original.manoObra,
          costosIndirectos: this.original.costosIndirectos,
        }
      : {},
  );
  private readonly valor = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue(),
  });
  readonly total = computed(
    () =>
      (centimos(this.lineas.total()) +
        centimos(Number(this.valor()['manoObra'])) +
        centimos(Number(this.valor()['costosIndirectos']))) /
      100,
  );
  readonly consulta = consultaReactiva(
    () => null,
    () =>
      this.servicio.catalogo().pipe(
        map(({ productos, materias, articulos }) => {
          const activos = articulos.filter((a) => a.tipo === 'MateriaPrima');
          const faltantes: string[] = [];
          for (const i of this.original?.insumos ?? []) {
            const a = activos.find((x) => x.id === i.materiaPrimaId);
            if (a) this.lineas.guardar(a, i.cantidad, a.costo);
            else faltantes.push(i.nombre);
          }
          const campos = this.datos.map((c) =>
            c.clave === 'productoId'
              ? { ...c, opciones: productos.map((p) => ({ valor: p.id, etiqueta: p.nombre })) }
              : c,
          );
          if (this.original && !productos.some((p) => p.id === this.original?.productoId))
            this.formulario.controls['productoId'].reset('');
          return {
            activos,
            campos,
            faltantes: faltantes.join(', '),
            vacio: !materias.length || !productos.length,
          };
        }),
      ),
  );
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  guardar() {
    this.formulario.markAllAsTouched();
    const d = this.consulta.datos();
    if (!d || d.faltantes || !this.lineas.valida() || this.formulario.invalid || this.accion.ocupada())
      return;
    const v = this.formulario.getRawValue(),
      r = this.original;
    const datosReceta: DatosReceta = {
      nombre: String(v['nombre']).trim(),
      productoId: String(v['productoId']),
      estado: estadoEditable(v['estado']),
      rendimiento: Number(v['rendimiento']),
      manoObra: Number(v['manoObra']),
      costosIndirectos: Number(v['costosIndirectos']),
      insumos: this.lineas.insumos(),
      rowVersion: r?.rowVersion,
    };
    const contexto = { context: contextoFormulario(this.formulario) };
    this.accion.ejecutar(
      r
        ? this.servicio.recetas.recetasActualizar({ id: r.id, datosReceta }, 'body', false, contexto)
        : this.servicio.recetas.recetasCrear({ datosReceta }, 'body', false, contexto),
      (receta) => this.capa.cerrar(receta),
      r ? 'Receta actualizada.' : 'Receta registrada.',
    );
  }
}
