import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideDownload, LucideFactory } from '@lucide/angular';
import { forkJoin, map, of, switchMap, tap, timer } from 'rxjs';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { ResultadoProduccionComponent } from '@app/compartido/componentes/resultado-produccion/resultado-produccion.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { ResultadoProduccion } from '@app/compartido/modelos/resultado-produccion';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { LotesService } from '@app/nucleo/api/api/lotes.service';
import { CrearLote } from '@app/nucleo/api/model/crearLote';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { ServicioAbastecimiento } from '@app/nucleo/servicios/servicio-abastecimiento';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import {
  campoFecha,
  campoNumero,
  cantidadConUnidad,
  fechaRegistro,
} from '@app/nucleo/utilidades/abastecimiento';
import { Accion } from '@app/nucleo/utilidades/accion';
import { centimos } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-registro-produccion',
  imports: [
    EncabezadoPaginaComponent,
    TarjetaComponent,
    FormularioDinamicoComponent,
    ResultadoProduccionComponent,
    BotonIconoComponent,
    AlertaComponent,
    ElementoListaComponent,
    BarraProgresoComponent,
    EstadoConsultaComponent,
    ListaDetalleComponent,
    BotonComponent,
    RouterLink,
    ReactiveFormsModule,
  ],
  templateUrl: './registro-produccion.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegistroProduccionComponent {
  private readonly servicio = inject(ServicioAbastecimiento);
  private readonly api = inject(LotesService);
  private readonly router = inject(Router);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  private readonly inicial = inject(ActivatedRoute).snapshot.queryParamMap.get('recetaId');
  readonly iconos = { registrar: LucideFactory, descargar: LucideDownload };
  readonly accion = new Accion();
  readonly dinero = moneda;
  readonly resultado = new ResultadoProduccion();
  private readonly datos: Campo[] = [
    { clave: 'recetaId', etiqueta: 'Receta', tipo: 'selector', obligatorio: true },
    campoNumero('numeroLotes', 'Número de lotes', 1, true, 1),
    { ...campoFecha(), ancho: 'mitad' },
    { clave: 'responsable', etiqueta: 'Responsable', obligatorio: true, maximoCaracteres: 240 },
    {
      clave: 'terminado',
      etiqueta: 'Terminar al registrar',
      tipo: 'interruptor',
      ayuda: 'Activa esta opción si ya conoces la producción real.',
    },
  ];
  readonly formulario = crearFormulario(this.datos);
  readonly recetas = consultaReactiva(
    () => null,
    () =>
      this.servicio.listaRecetas().pipe(
        tap((rs) => {
          if (this.inicial && rs.some((r) => r.id === this.inicial))
            this.formulario.controls['recetaId'].setValue(this.inicial);
        }),
      ),
  );
  readonly campos = computed(() =>
    this.datos.map((c) =>
      c.clave === 'recetaId'
        ? {
            ...c,
            opciones: this.recetas
              .datos()
              ?.map((r) => ({ valor: r.id, etiqueta: r.nombre + ' · ' + r.rendimiento + ' und' })),
          }
        : c,
    ),
  );
  private readonly valores = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue(),
  });
  readonly terminado = computed(() => !!this.valores()['terminado']);
  readonly receta = computed(() =>
    this.recetas.datos()?.find((r) => r.id === this.valores()['recetaId']),
  );
  readonly numero = computed(() => Number(this.valores()['numeroLotes']));
  readonly plan = computed(() => (this.receta()?.rendimiento ?? 0) * this.numero());
  readonly numeroValido = computed(() => Number.isInteger(this.numero()) && this.numero() > 0);
  private readonly parametros = computed(() => {
    const r = this.receta(),
      lotes = this.numero();
    return r && this.numeroValido() && this.plan() <= 2147483647 ? { id: r.id, lotes } : null;
  });
  readonly consulta = consultaReactiva(this.parametros, (p) =>
    !p
      ? of(null)
      : timer(180).pipe(
          switchMap(() =>
            forkJoin({
              disponibilidad: this.servicio.recetas.recetasDisponibilidad(p),
              costo: this.servicio.recetas.recetasCosteo({ id: p.id }),
            }),
          ),
          map(({ disponibilidad: d, costo }) => ({
            disponible: d.disponible,
            lotes: d.lotes,
            limite:
              d.maximoLotes === 0
                ? 'Repón los insumos antes de iniciar.'
                : 'Puedes producir hasta ' +
                  d.maximoLotes +
                  (d.maximoLotes === 1 ? ' lote.' : ' lotes.'),
            id: p.id,
            costo: (centimos(costo.totalLote) * p.lotes) / 100,
            detalle: [
              { etiqueta: 'Unidades planificadas', valor: this.plan() },
              { etiqueta: 'Máximo de lotes', valor: d.maximoLotes },
              { etiqueta: 'Costo por unidad', valor: moneda(costo.costoUnitario) },
            ],
            insumos: d.insumos.map((i) => ({
              ...i,
              nivel: i.necesario ? (100 * i.stock) / i.necesario : 100,
              ayuda: 'Disponible ' + cantidadConUnidad(i.stock, i.unidad),
              necesidad: cantidadConUnidad(i.necesario, i.unidad),
              alerta: i.activo
                ? i.faltante
                  ? 'Faltan ' + cantidadConUnidad(i.faltante, i.unidad)
                  : ''
                : 'Insumo inactivo',
            })),
          })),
        ),
  );
  readonly listo = computed(() => {
    const d = this.consulta.datos();
    return !!d?.disponible && d.id === this.receta()?.id && d.lotes === this.numero();
  });
  exportar() {
    const p = this.parametros();
    if (p)
      void this.exportacion.abrir({
        titulo: 'Disponibilidad de insumos',
        descargar: (formato) =>
          this.informes.exportacionesRecetasDisponibilidad({ ...p, formato }, 'response'),
      });
  }
  guardar() {
    this.formulario.markAllAsTouched();
    const p = this.parametros(),
      f = this.formulario.getRawValue();
    if (!p || !this.listo() || this.formulario.invalid || this.accion.ocupada()) return;
    const resultado = this.terminado() ? this.resultado.preparar(this.plan()) : {};
    if (!resultado) return;
    const crearLote: CrearLote = {
      recetaId: p.id,
      numeroLotes: p.lotes,
      fecha: fechaRegistro(String(f['fecha'])),
      responsable: String(f['responsable']).trim(),
      ...resultado,
    };
    this.accion.ejecutar(
      this.api.lotesCrear({ crearLote }, 'body', false, {
        context: contextoFormulario(this.formulario),
      }),
      () => void this.router.navigate(['/negocio/lotes']),
      this.terminado()
        ? 'Producción terminada. Inventario actualizado.'
        : 'Lote iniciado. Se descontaron los insumos.',
    );
  }
}
