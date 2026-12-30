import { configuracionIconos } from '@app/nucleo/utilidades/iconos';
import { Component, ChangeDetectionStrategy, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import {
  LucideDynamicIcon,
  LucideStore,
  LucideWallet,
  LucideArrowRight,
  LucideUserRound,
} from '@lucide/angular';
import { EspaciosService } from '@app/nucleo/api/api/espacios.service';
import { PerfilService } from '@app/nucleo/api/api/perfil.service';
import { EspaciosDto } from '@app/nucleo/api/model/espaciosDto';
import { PerfilDto } from '@app/nucleo/api/model/perfilDto';
import { Espacio } from '@app/nucleo/api/model/espacio';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { MarcaComponent } from '@app/compartido/componentes/marca/marca.component';
import { InterruptorComponent } from '@app/compartido/componentes/interruptor/interruptor.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';

@Component({
  providers: [configuracionIconos],
  selector: 'g-seleccion-espacio',
  templateUrl: './seleccion-espacio.component.html',
  styleUrl: './seleccion-espacio.component.scss',
  imports: [
    LucideDynamicIcon,
    MarcaComponent,
    InterruptorComponent,
    BotonComponent,
    EstadoConsultaComponent,
    ListaDetalleComponent,
    TarjetaComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SeleccionEspacioComponent {
  private readonly espacios = inject(EspaciosService);
  private readonly perfil = inject(PerfilService);
  private readonly espacio = inject(EstadoEspacio);
  private readonly router = inject(Router);
  readonly carga = new Accion();
  readonly guardado = new Accion();
  readonly datos = signal<{ resumen: EspaciosDto; perfil: PerfilDto } | null>(null);
  readonly recordar = signal(false);
  readonly flecha = LucideArrowRight;
  readonly usuario = LucideUserRound;
  readonly tarjetas = computed(() => {
    const datos = this.datos();
    if (!datos) return [];
    const { negocio, personal } = datos.resumen;
    return [
      {
        id: 'Negocio',
        nombre: 'Mi negocio',
        icono: LucideStore,
        detalle: 'Ventas, inventario, pedidos y finanzas.',
        saldo: moneda(negocio.saldo),
        indicadores: [
          { etiqueta: 'Ventas del mes', valor: moneda(negocio.ventasMes) },
          { etiqueta: 'Pedidos pendientes', valor: negocio.pedidosPendientes },
          { etiqueta: 'Productos con stock bajo', valor: negocio.stockBajo },
        ],
      },
      {
        id: 'Personal',
        nombre: 'Mi día a día',
        icono: LucideWallet,
        detalle: 'Ingresos, gastos, presupuestos y ahorro.',
        saldo: moneda(personal.saldo),
        indicadores: [
          { etiqueta: 'Ingresos del mes', valor: moneda(personal.ingresosMes) },
          { etiqueta: 'Gastos del mes', valor: moneda(personal.gastosMes) },
          { etiqueta: 'Balance del mes', valor: moneda(personal.balanceMes) },
        ],
      },
    ] as const;
  });
  constructor() {
    this.cargar();
  }
  cargar() {
    this.datos.set(null);
    this.guardado.limpiar();
    this.carga.ejecutar(
      forkJoin({ resumen: this.espacios.espaciosResumen(), perfil: this.perfil.perfilObtener() }),
      (datos) => this.datos.set(datos),
    );
  }
  elegir(id: Espacio) {
    const datos = this.datos();
    if (!datos || this.guardado.ocupada()) return;
    const entrar = () => {
      this.espacio.activar(id === 'Negocio' ? 'negocio' : 'personal');
      void this.router.navigateByUrl(this.espacio.panel(), { replaceUrl: true });
    };
    const preferencias = datos.perfil.preferencias;
    if (!this.recordar() || preferencias.espacioInicial === id) {
      entrar();
      return;
    }
    this.guardado.ejecutar(
      this.perfil.perfilPreferencias({
        editarPreferencias: { espacioInicial: id, rowVersion: preferencias.rowVersion },
      }),
      entrar,
      'Espacio de inicio actualizado.',
    );
  }
}
