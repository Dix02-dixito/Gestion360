import {
  Component,
  ChangeDetectionStrategy,
  computed,
  inject,
  signal,
  viewChild,
  TemplateRef,
} from '@angular/core';
import { LucideBanknote, LucideCreditCard, LucideCalendarDays } from '@lucide/angular';
import { firstValueFrom } from 'rxjs';
import { PestanasComponent } from '@app/compartido/componentes/pestanas/pestanas.component';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
import { InterruptorComponent } from '@app/compartido/componentes/interruptor/interruptor.component';
import { CalendarioMensualComponent } from '@app/compartido/componentes/calendario-mensual/calendario-mensual.component';
import { PasosComponent } from '@app/compartido/componentes/pasos/pasos.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { LineaTiempoComponent } from '@app/compartido/componentes/linea-tiempo/linea-tiempo.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { SelectorCantidadComponent } from '@app/compartido/componentes/selector-cantidad/selector-cantidad.component';
import { SubidaImagenComponent } from '@app/compartido/componentes/subida-imagen/subida-imagen.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { Celda } from '@app/compartido/modelos/columna-tabla';
import { EventoCalendario, diaLima } from '@app/compartido/modelos/calendario';
import { ConfiguracionClientes } from '@app/nucleo/servicios/configuracion-clientes';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { ClienteDto } from '@app/nucleo/api/model/clienteDto';
import { CobrosService } from '@app/nucleo/api/api/cobros.service';
import { CuentasPorPagarService } from '@app/nucleo/api/api/cuentasPorPagar.service';
import { PersonaComponent } from '@app/compartido/componentes/persona/persona.component';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';

@Component({
  selector: 'g-componentes',
  templateUrl: './componentes.component.html',
  styleUrl: './componentes.component.scss',
  imports: [
    PestanasComponent,
    PersonaComponent,
    PaginaMantenimientoComponent,
    ControlSegmentadoComponent,
    InterruptorComponent,
    CalendarioMensualComponent,
    PasosComponent,
    TarjetaComponent,
    ElementoListaComponent,
    LineaTiempoComponent,
    GraficoComponent,
    SelectorCantidadComponent,
    SubidaImagenComponent,
    BotonComponent,
    AlertaComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComponentesComponent {
  private readonly clientes = inject(ConfiguracionClientes);
  private readonly plantilla = viewChild<TemplateRef<Celda<ClienteDto>>>('cliente');
  private readonly cobros = inject(CobrosService);
  private readonly pagos = inject(CuentasPorPagarService);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  readonly config = computed(() => this.clientes.crear(this.plantilla()));

  readonly iconos = { cobro: LucideBanknote, pago: LucideCreditCard, dia: LucideCalendarDays };
  readonly opciones = [
    { valor: 'tabla', etiqueta: 'Mantenimiento' },
    { valor: 'controles', etiqueta: 'Controles' },
    { valor: 'graficos', etiqueta: 'Gráficos' },
  ];
  readonly pestana = signal('tabla');
  readonly ocupado = signal(false);
  readonly cantidad = signal(1);
  readonly avisar = signal(true);
  readonly hoy = diaLima(new Date());
  readonly fecha = signal(this.hoy);
  readonly eventos: EventoCalendario[] = [
    { id: '1', fecha: this.hoy, titulo: 'Sueldo', tipo: 'ingreso' },
    { id: '2', fecha: this.hoy, titulo: 'Alquiler', tipo: 'pago' },
  ];
  readonly pasos = ['Datos', 'Preferencias', 'Cuentas'];
  readonly paso = signal('1');
  readonly elecciones = this.pasos.map((etiqueta, i) => ({ etiqueta, valor: String(i) }));
  readonly indice = computed(() => Number(this.paso()));
  readonly historial = [
    { id: 'a', titulo: 'Pedido recibido', fecha: '09:20', detalle: 'Se registró el anticipo.' },
    { id: 'b', titulo: 'En preparación', fecha: '10:15' },
  ];
  readonly graficos: { titulo: string; config: ConfiguracionGrafico }[] = crearGraficos();
  async abrir(tipo: 'cobro' | 'pago') {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    try {
      if (tipo === 'cobro') {
        const [deuda] = (await firstValueFrom(this.cobros.cobrosListar({ pageSize: 1 }))).items;
        if (deuda) {
          await this.modal.cobrar(deuda);
          return;
        }
      } else {
        const deudas = await firstValueFrom(this.pagos.cuentasPorPagarListar({ pageSize: 100 }));
        const deuda = deudas.items.find((d) => d.saldoPendiente > 0);
        if (deuda) {
          await this.modal.pagar(deuda);
          return;
        }
      }
      this.avisos.mostrar('No hay documentos pendientes.');
    } catch {
      this.avisos.mostrar('No se pudo consultar el documento.', 'peligro');
    } finally {
      this.ocupado.set(false);
    }
  }
}
function crearGraficos() {
  const etiquetas = ['Ene', 'Feb', 'Mar', 'Abr', 'May', 'Jun'];
  const ingresos = { nombre: 'Ingresos', valores: [1250, 1720, 1560, 2380, 2110, 3060] };
  const gastos = { nombre: 'Gastos', valores: [880, 1040, 920, 1570, 1410, 1920] };
  const grupos = {
    etiquetas: ['Tecnología', 'Textiles', 'Accesorios', 'Otros'],
    series: [{ nombre: 'Ventas', valores: [4200, 2680, 1590, 810] }],
  };
  return [
    { titulo: 'Evolución de ventas', config: { tipo: 'linea', etiquetas, series: [ingresos] } },
    { titulo: 'Ventas por categoría', config: { tipo: 'dona', ...grupos } },
    {
      titulo: 'Flujo de caja',
      config: { tipo: 'barras', etiquetas, series: [ingresos, gastos], apilado: true },
    },
    { titulo: 'Ventas acumuladas', config: { tipo: 'horizontales', ...grupos } },
    {
      titulo: 'Margen y unidades',
      config: {
        tipo: 'burbuja',
        ejeX: 'Unidades',
        ejeY: 'Margen',
        puntos: [
          { x: 4, y: 31, r: 10, nombre: 'Mouse' },
          { x: 9, y: 38, r: 15, nombre: 'Teclado' },
          { x: 12, y: 22, r: 19, nombre: 'Polo' },
          { x: 16, y: 52, r: 12, nombre: 'Polera' },
        ],
      },
    },
    {
      titulo: 'Comparativo mensual',
      config: { tipo: 'combinado', etiquetas, series: [ingresos, gastos] },
    },
  ] satisfies { titulo: string; config: ConfiguracionGrafico }[];
}
