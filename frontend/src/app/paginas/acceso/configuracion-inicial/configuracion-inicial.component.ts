import { PerfilService } from '@app/nucleo/api/api/perfil.service';
import {
  Component,
  ChangeDetectionStrategy,
  signal,
  inject,
  computed,
  viewChild,
  DestroyRef,
} from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { of, switchMap } from 'rxjs';
import { LucidePlus, LucideCheck } from '@lucide/angular';
import { NegocioService } from '@app/nucleo/api/api/negocio.service';
import { CuentasService } from '@app/nucleo/api/api/cuentas.service';
import { NegocioDto } from '@app/nucleo/api/model/negocioDto';
import { CuentaDto } from '@app/nucleo/api/model/cuentaDto';
import { GuardarNegocio } from '@app/nucleo/api/model/guardarNegocio';
import { imagenPrivada } from '@app/nucleo/estado/estado-perfil';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { ruc } from '@app/nucleo/utilidades/validadores';
import { Accion } from '@app/nucleo/utilidades/accion';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import {
  ModalCuentaComponent,
  nombreTipoCuenta,
} from '@app/compartido/componentes/modal-cuenta/modal-cuenta.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { PasosComponent } from '@app/compartido/componentes/pasos/pasos.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { SubidaImagenComponent } from '@app/compartido/componentes/subida-imagen/subida-imagen.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
const identidad: Campo[] = [
  {
    clave: 'nombre',
    etiqueta: 'Nombre del negocio',
    obligatorio: true,
    maximoCaracteres: 240,
    ejemplo: 'Ej. Mi tienda',
    ancho: 'mitad',
  },
  {
    clave: 'ruc',
    etiqueta: 'RUC',
    tipo: 'ruc',
    obligatorio: true,
    validadores: [(control) => (ruc(control) ? { ruc: true } : null)],
    ejemplo: '11 dígitos',
    ancho: 'mitad',
  },
  {
    clave: 'rubro',
    etiqueta: 'Rubro',
    maximoCaracteres: 240,
    ancho: 'mitad',
    ejemplo: 'Ej. Tecnología',
  },
  { clave: 'telefono', etiqueta: 'Teléfono', tipo: 'telefono', maximoCaracteres: 30, ancho: 'mitad' },
  { clave: 'correo', etiqueta: 'Correo electrónico', tipo: 'correo', maximoCaracteres: 240 },
  { clave: 'direccion', etiqueta: 'Dirección', maximoCaracteres: 240 },
];
const opciones: Campo[] = [
  {
    clave: 'moneda',
    etiqueta: 'Moneda',
    inicial: 'PEN',
    tipo: 'selector',
    opciones: [{ valor: 'PEN', etiqueta: 'Soles (PEN)' }],
    deshabilitado: true,
    ancho: 'mitad',
  },
  {
    clave: 'stockMinimoPorDefecto',
    etiqueta: 'Stock mínimo por defecto',
    tipo: 'numero',
    min: 0,
    max: 2147483647,
    paso: 1,
    obligatorio: true,
    validadores: [Validators.pattern(/^\d+$/)],
    inicial: 5,
    ancho: 'mitad',
  },
  {
    clave: 'preciosConIgv',
    etiqueta: 'Precios con IGV',
    tipo: 'interruptor',
    ayuda: 'Los precios de venta incluyen el 18 % de IGV.',
    inicial: true,
  },
  {
    clave: 'alertas',
    etiqueta: 'Alertas de inventario',
    tipo: 'interruptor',
    ayuda: 'Recibe avisos de stock bajo y productos agotados.',
    inicial: true,
  },
  {
    clave: 'ventasAlCredito',
    etiqueta: 'Ventas al crédito',
    tipo: 'interruptor',
    ayuda: 'Permite registrar ventas con saldo pendiente.',
    inicial: false,
  },
];
@Component({
  selector: 'g-configuracion-inicial',
  templateUrl: './configuracion-inicial.component.html',
  styleUrl: './configuracion-inicial.component.scss',
  imports: [
    ReactiveFormsModule,
    EncabezadoPaginaComponent,
    PasosComponent,
    EstadoConsultaComponent,
    BotonComponent,
    FormularioDinamicoComponent,
    TarjetaComponent,
    SubidaImagenComponent,
    TablaDatosComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfiguracionInicialComponent {
  private readonly api = inject(NegocioService);
  private readonly perfil = inject(PerfilService);
  readonly inicioPersonal = new Accion();
  private readonly cuentas = inject(CuentasService);
  private readonly router = inject(Router);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly destruir = inject(DestroyRef);
  private readonly tabla = viewChild<TablaDatosComponent<CuentaDto>>(TablaDatosComponent);
  private readonly imagen = viewChild(SubidaImagenComponent);
  readonly consulta = new Accion();
  readonly guardado = new Accion();
  readonly recargaLogo = new Accion();
  readonly negocio = signal<NegocioDto | null>(null);
  readonly logo = imagenPrivada(computed(() => this.negocio()?.logoId));
  readonly paso = signal(0);
  readonly pasos = ['Negocio', 'Preferencias', 'Cuentas'];
  readonly iconos = { agregar: LucidePlus, listo: LucideCheck };
  readonly datos = crearFormulario(identidad);
  readonly preferencias = crearFormulario(opciones);
  readonly actual = computed(() => (this.paso() === 0 ? this.datos : this.preferencias));
  readonly campos = computed(() => (this.paso() === 0 ? identidad : opciones));
  readonly ocupado = computed(
    () =>
      this.inicioPersonal.ocupada() ||
      this.guardado.ocupada() ||
      this.recargaLogo.ocupada() ||
      !!this.imagen()?.ocupado(),
  );
  readonly columnas: ColumnaTabla<CuentaDto>[] = [
    { clave: 'nombre', titulo: 'Cuenta', ordenable: true },
    {
      clave: 'espacio',
      titulo: 'Espacio',
      ordenable: true,
      texto: (c) => (c.espacio === 'Personal' ? 'Mi día a día' : 'Mi negocio'),
    },
    { clave: 'tipo', titulo: 'Tipo', texto: nombreTipoCuenta, ordenable: true },
    { clave: 'saldo', titulo: 'Saldo', tipo: 'moneda', ordenable: true },
  ];
  readonly listar: FuenteTabla<CuentaDto> = ({ page, pageSize, sortBy, sortDir, search }) =>
    this.cuentas.cuentasListar({ page, pageSize, sortBy, sortDir, search, estado: 'Activo' });
  constructor() {
    this.cargar();
  }
  usarPersonal() {
    if (this.ocupado() || this.negocio()) return;
    this.inicioPersonal.ejecutar(
      this.perfil.perfilObtener().pipe(
        switchMap(({ preferencias }) =>
          this.perfil.perfilPreferencias({
            editarPreferencias: {
              espacioInicial: 'Personal',
              rowVersion: preferencias.rowVersion,
            },
          }),
        ),
      ),
      () => void this.router.navigateByUrl('/personal/panel', { replaceUrl: true }),
    );
  }
  cargar() {
    this.guardado.limpiar();
    this.recargaLogo.limpiar();
    this.consulta.ejecutar(
      this.api
        .negocioAvance()
        .pipe(
          switchMap((a) =>
            a.pasoCompletado > 0 || a.rowVersion ? this.api.negocioObtener() : of(null),
          ),
        ),
      (negocio) => {
        this.negocio.set(negocio);
        if (negocio) {
          this.datos.reset({ ...negocio });
          this.preferencias.reset({ ...negocio });
        }
        this.paso.set(negocio && negocio.pasoCompletado < 3 && negocio.ruc ? negocio.pasoCompletado : 0);
      },
    );
  }
  actualizarLogo() {
    this.recargaLogo.ejecutar(this.api.negocioObtener(), (n) => this.negocio.set(n));
  }
  anterior() {
    if (!this.ocupado()) {
      this.guardado.limpiar();
      this.paso.update((n) => Math.max(0, n - 1));
    }
  }
  guardar() {
    if (this.ocupado() || this.consulta.ocupada() || this.recargaLogo.error()) return;
    const paso = this.paso();
    const formulario = this.actual();
    formulario.markAllAsTouched();
    if (formulario.invalid) return;
    const d = this.datos.getRawValue(),
      p = this.preferencias.getRawValue();
    const texto = (campo: string) => String(d[campo] ?? '').trim();
    const guardarNegocio: GuardarNegocio = {
      nombre: texto('nombre'),
      ruc: texto('ruc'),
      direccion: texto('direccion'),
      telefono: texto('telefono'),
      rubro: texto('rubro'),
      correo: texto('correo') || null,
      pasoCompletado: paso + 1,
      rowVersion: this.negocio()?.rowVersion,
      moneda: 'PEN',
      ...(paso >= 1
        ? {
            stockMinimoPorDefecto: Number(p['stockMinimoPorDefecto']),
            preciosConIgv: !!p['preciosConIgv'],
            alertas: !!p['alertas'],
            ventasAlCredito: !!p['ventasAlCredito'],
          }
        : {}),
    };
    this.guardado.ejecutar(
      this.api.negocioGuardar({ guardarNegocio }, 'body', false, {
        context: contextoFormulario(formulario),
      }),
      (negocio) => {
        this.negocio.set(negocio);
        if (paso < 2) this.paso.set(paso + 1);
        else void this.router.navigateByUrl('/seleccionar-espacio');
      },
      ['Datos del negocio guardados.', 'Preferencias guardadas.', 'Configuración completada.'][paso],
    );
  }
  async agregar() {
    const cuenta = await this.modal.abrir(ModalCuentaComponent, { espacio: 'Negocio' });
    if (cuenta && !this.destruir.destroyed) {
      this.avisos.mostrar('Cuenta creada correctamente.');
      this.tabla()?.limpiar();
      this.tabla()?.recargar();
    }
  }
}
