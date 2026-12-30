import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { SelectorMesComponent } from '@app/compartido/componentes/selector-mes/selector-mes.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { RangoAhorroComponent } from '@app/compartido/componentes/rango-ahorro/rango-ahorro.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  signal,
  inject,
  linkedSignal,
} from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { PersonalService } from '@app/nucleo/api/api/personal.service';
import { MetasService } from '@app/nucleo/api/api/metas.service';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { campoNumero } from '@app/nucleo/utilidades/abastecimiento';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { mesPersonal } from '@app/nucleo/utilidades/personal';
import { ActivatedRoute } from '@angular/router';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, switchMap, timer } from 'rxjs';
@Component({
  selector: 'g-simulador-ahorro',
  imports: [
    EncabezadoPaginaComponent,
    SelectorMesComponent,
    TarjetaComponent,
    FormularioDinamicoComponent,
    BotonComponent,
    RangoAhorroComponent,
    AlertaComponent,
    ElementoListaComponent,
    GraficoComponent,
    EstadoConsultaComponent,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './simulador-ahorro.component.html',
  styleUrl: './simulador-ahorro.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SimuladorAhorroComponent {
  private readonly api = inject(PersonalService);
  private readonly metas = inject(MetasService);
  readonly mes = mesPersonal();
  readonly accion = new Accion();
  readonly dinero = moneda;
  readonly campos: Campo[] = [
    {
      clave: 'nombre',
      etiqueta: 'Nombre de la meta',
      inicial: 'Mi ahorro',
      obligatorio: true,
      maximoCaracteres: 120,
    },
    campoNumero('monto', 'Meta (S/)', 3000, false, 0.01),
    { ...campoNumero('horizonteMeses', 'Plazo (meses)', 12, true, 1), max: 1200 },
  ];
  readonly formulario = crearFormulario(this.campos);
  private readonly valores = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.value,
  });
  private readonly inicial = Number(
    inject(ActivatedRoute).snapshot.queryParamMap.get('reduccion') ?? 20,
  );
  readonly general = signal(this.inicial >= 0 && this.inicial <= 100 ? this.inicial : 20);
  readonly ajustes = linkedSignal(() => {
    this.mes();
    this.general();
    return new Map<string, number>();
  });
  cambiar(id: string, valor: number) {
    this.ajustes.update((m) => new Map(m).set(id, valor));
  }
  private readonly intento = signal(0);
  reintentar() {
    this.intento.update((x) => x + 1);
  }
  private readonly peticion = computed(() => {
    this.intento();
    const v = this.valores();
    if (this.formulario.invalid) return null;
    return {
      ...this.mes(),
      meta: Number(v['monto']),
      horizonteMeses: Number(v['horizonteMeses']),
      reduccionGeneral: this.general(),
      reducciones: Array.from(this.ajustes(), ([gastoHormigaId, porcentaje]) => ({
        gastoHormigaId,
        porcentaje,
      })),
    };
  });
  private readonly respuesta = toSignal(
    toObservable(this.peticion).pipe(
      switchMap((p) =>
        p
          ? timer(180).pipe(
              switchMap(() => this.api.personalSimular({ simularAhorro: p })),
              map((datos) => ({ p, datos })),
              catchError(() => of({ p, datos: null })),
            )
          : of(null),
      ),
    ),
  );
  readonly datos = computed(() => this.respuesta()?.datos);
  readonly fallo = computed(() => this.respuesta()?.datos === null);
  readonly vigente = computed(() => !!this.datos() && this.respuesta()?.p === this.peticion());
  readonly proyeccion = computed<ConfiguracionGrafico>(() => {
    const d = this.datos(),
      serie = d?.serie ?? [];
    return {
      tipo: 'linea',
      etiquetas: serie.map((x) => 'Mes ' + x.mes),
      series: [
        { nombre: 'Ahorro adicional', valores: serie.map((x) => x.acumulado), relleno: true },
        { nombre: 'Con ahorro actual', valores: serie.map((x) => x.acumuladoConAhorroActual) },
        { nombre: 'Meta', valores: serie.map(() => d?.meta ?? 0) },
      ],
    };
  });
  readonly plazo = (n?: number | null) =>
    n == null ? 'Sin proyección' : n === 1 ? '1 mes' : n + ' meses';
  guardar() {
    this.formulario.markAllAsTouched();
    const p = this.peticion();
    if (!p || !this.vigente()) return;
    const crearMeta = {
      nombre: String(this.valores()['nombre']).trim(),
      monto: p.meta,
      horizonteMeses: p.horizonteMeses,
    };
    this.accion.ejecutar(
      this.metas.metasCrear({ crearMeta }, 'body', false, {
        context: contextoFormulario(this.formulario),
      }),
      () => this.formulario.markAsPristine(),
      'Meta guardada',
    );
  }
}
