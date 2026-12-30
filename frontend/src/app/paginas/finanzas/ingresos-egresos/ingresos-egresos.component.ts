import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { MovimientosCajaComponent } from '@app/compartido/componentes/movimientos-caja/movimientos-caja.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, signal, inject } from '@angular/core';
import { LucidePaperclip, LucideX, LucideCheck } from '@lucide/angular';
import { ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TipoMovimiento } from '@app/nucleo/api/model/tipoMovimiento';
import { RegistrarMovimiento } from '@app/nucleo/api/model/registrarMovimiento';
import { CategoriasFinancierasService } from '@app/nucleo/api/api/categoriasFinancieras.service';
import { FinanzasService } from '@app/nucleo/api/api/finanzas.service';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { consultaReactiva, todasLasPaginas } from '@app/nucleo/utilidades/consulta';
import { centimos } from '@app/nucleo/utilidades/comercio';
import {
  valorEnum,
  campoNumero,
  fechaRegistro,
  campoFecha,
} from '@app/nucleo/utilidades/abastecimiento';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';

import { toSignal } from '@angular/core/rxjs-interop';
import { forkJoin, map, of, switchMap } from 'rxjs';
import {
  comprobanteValido,
  errorComprobante,
  subirConProgreso,
} from '@app/nucleo/utilidades/comprobantes';
import { campoCuenta, tipos, saldoPrevisto } from '@app/nucleo/utilidades/finanzas';
import { diaLima } from '@app/compartido/modelos/calendario';

@Component({
  selector: 'g-ingresos-egresos',
  imports: [
    EncabezadoPaginaComponent,
    TarjetaComponent,
    ControlSegmentadoComponent,
    EstadoVacioComponent,
    FormularioDinamicoComponent,
    BotonComponent,
    BotonIconoComponent,
    BarraProgresoComponent,
    AlertaComponent,
    ListaDetalleComponent,
    MovimientosCajaComponent,
    EstadoConsultaComponent,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './ingresos-egresos.component.html',
  styleUrl: './ingresos-egresos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IngresosEgresosComponent {
  private readonly api = inject(FinanzasService);
  private readonly categorias = inject(CategoriasFinancierasService);
  private readonly comercio = inject(ServicioComercio);
  private readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly iconos = { adjuntar: LucidePaperclip, quitar: LucideX, guardar: LucideCheck };
  readonly accion = new Accion();
  readonly tipo = signal<TipoMovimiento>(
    valorEnum(TipoMovimiento, inject(ActivatedRoute).snapshot.queryParamMap.get('tipo')) ?? 'Ingreso',
  );
  readonly textoRegistro = computed(() => 'Registrar ' + this.tipo().toLowerCase());
  readonly tipos = tipos;
  readonly progreso = signal(0);
  readonly archivo = signal<File | null>(null);
  readonly errorArchivo = signal('');
  private comprobanteId?: string;
  readonly consulta = consultaReactiva(
    () => this.periodo().id,
    () =>
      forkJoin({
        cuentas: this.comercio.cuentas(),
        categorias: todasLasPaginas((page) =>
          this.categorias.categoriasFinancierasListar({ page, pageSize: 100, estado: 'Activo' }),
        ),
      }),
  );
  readonly cuentas = computed(
    () => this.consulta.datos()?.cuentas.map((c) => ({ cuentaId: c.id, nombre: c.nombre })) ?? [],
  );
  readonly disponibles = computed(
    () => this.consulta.datos()?.categorias.filter((c) => c.tipo === this.tipo()) ?? [],
  );
  readonly campos = computed<Campo[]>(() => [
    {
      clave: 'categoriaId',
      etiqueta: 'Categoría',
      tipo: 'selector',
      obligatorio: true,
      ancho: 'mitad',
      opciones: this.disponibles().map((c) => ({ valor: c.id, etiqueta: c.nombre })),
    },
    { ...campoNumero('monto', 'Monto (S/)', null, false, 0.01), ejemplo: '0.00' },
    {
      clave: 'descripcion',
      etiqueta: 'Descripción',
      obligatorio: true,
      maximoCaracteres: 240,
      ejemplo: 'Concepto del movimiento',
    },
    { ...campoCuenta(this.consulta.datos()?.cuentas ?? []), ancho: 'mitad' },
    {
      ...campoFecha(),
      ancho: 'mitad',
      validadores: [(c) => (c.value > diaLima(new Date()) ? { futura: true } : null)],
    },
    {
      clave: 'recurrente',
      etiqueta: 'Repetir cada mes',
      tipo: 'interruptor',
      ayuda: 'Se programará a partir de la fecha del movimiento.',
    },
  ]);
  readonly formulario = crearFormulario(this.campos());
  private readonly valores = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.value,
  });
  private readonly cuenta = computed(() =>
    this.consulta.datos()?.cuentas.find((c) => c.id === this.valores()['cuentaId']),
  );
  readonly resumen = computed(() => {
    const c = this.cuenta(),
      f = this.valores(),
      monto = Number(f['monto']);
    const saldo = c ? saldoPrevisto(c.saldo, monto, this.tipo()) : null;
    const datos = [
      { etiqueta: 'Cuenta', valor: c?.nombre },
      { etiqueta: 'Saldo actual', valor: c ? moneda(c.saldo) : '—' },
      { etiqueta: this.tipo(), valor: monto > 0 ? moneda(monto) : '—' },
      { etiqueta: 'Frecuencia', valor: f['recurrente'] ? 'Mensual' : 'Una vez' },
    ];
    return {
      datos,
      insuficiente: saldo !== null && saldo < 0,
      previsto: saldo !== null && monto > 0 && centimos(monto) / 100 === monto ? moneda(saldo) : '—',
    };
  });
  cambiar(tipo: TipoMovimiento) {
    if (tipo === this.tipo() || this.accion.ocupada()) return;
    this.tipo.set(tipo);
    this.formulario.controls['categoriaId'].reset('');
    if (!this.accion.conflicto()) this.accion.limpiar();
  }
  adjuntar(control?: HTMLInputElement) {
    const archivo = control?.files?.[0];
    if (control) control.value = '';
    if (control && !archivo) return;
    this.comprobanteId = undefined;
    const error = archivo && !comprobanteValido(archivo) ? errorComprobante : '';
    this.errorArchivo.set(error);
    this.archivo.set(error ? null : (archivo ?? null));
  }
  actualizar() {
    this.accion.limpiar();
    this.consulta.recargar();
  }
  guardar() {
    this.formulario.markAllAsTouched();
    const cuenta = this.cuenta(),
      f = this.formulario.getRawValue();
    if (
      !cuenta ||
      this.accion.ocupada() ||
      this.accion.conflicto() ||
      this.formulario.invalid ||
      this.resumen().insuficiente ||
      this.errorArchivo() ||
      !this.disponibles().some((c) => c.id === f['categoriaId'])
    )
      return;
    const datos: RegistrarMovimiento = {
      tipo: this.tipo(),
      cuentaId: cuenta.id,
      rowVersion: cuenta.rowVersion,
      categoriaId: String(f['categoriaId']),
      monto: Number(f['monto']),
      descripcion: String(f['descripcion']).trim(),
      fecha: fechaRegistro(String(f['fecha'])),
      recurrente: f['recurrente'] === true,
    };
    const archivo = this.archivo();
    const adjunto =
      archivo && !this.comprobanteId
        ? subirConProgreso(
            this.api.finanzasSubirComprobante({ archivo }, 'events', true),
            archivo,
            this.progreso,
          ).pipe(
            map((r) => {
              if (!r.body?.id) throw new Error('No se pudo adjuntar el comprobante.');
              this.comprobanteId = r.body.id;
              return r.body.id;
            }),
          )
        : of(this.comprobanteId);
    const registro = adjunto.pipe(
      switchMap((comprobanteId) =>
        this.api.finanzasRegistrar({ registrarMovimiento: { ...datos, comprobanteId } }, 'body', false, {
          context: contextoFormulario(this.formulario),
        }),
      ),
    );
    this.accion.ejecutar(
      registro,
      () => {
        this.formulario.reset({
          fecha: diaLima(new Date()),
          cuentaId: cuenta.id,
          categoriaId: '',
          descripcion: '',
          recurrente: false,
          monto: null,
        });
        this.adjuntar();
        this.consulta.recargar();
      },
      this.tipo() + ' registrado por ' + moneda(datos.monto),
    );
  }
}
