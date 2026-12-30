import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { BarraFiltrosComponent } from '@app/compartido/componentes/barra-filtros/barra-filtros.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { PaginacionComponent } from '@app/compartido/componentes/paginacion/paginacion.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { Component, ChangeDetectionStrategy, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  LucideWallet,
  LucideStore,
  LucidePiggyBank,
  LucidePencil,
  LucideArchive,
  LucideArchiveRestore,
  LucidePlus,
  LucideDownload,
  LucideArrowLeftRight,
  LucideLandmark,
} from '@lucide/angular';
import { forkJoin } from 'rxjs';
import { CuentaDto } from '@app/nucleo/api/model/cuentaDto';
import { Espacio } from '@app/nucleo/api/model/espacio';
import { TipoCuenta } from '@app/nucleo/api/model/tipoCuenta';
import { CuentasService } from '@app/nucleo/api/api/cuentas.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { EstadoTablas, SeleccionTabla, inicialTabla } from '@app/nucleo/estado/estado-tablas';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import {
  ModalCuentaComponent,
  nombreTipoCuenta,
  tipos,
  espacios,
} from '@app/compartido/componentes/modal-cuenta/modal-cuenta.component';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { puedeArchivar } from '@app/nucleo/utilidades/cuentas';
import { consultaPorEstado, filtroEstado } from '@app/nucleo/utilidades/inventario';
import { valorEnum } from '@app/nucleo/utilidades/abastecimiento';
import { opciones } from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { DetalleCuentaComponent } from '../detalle-cuenta/detalle-cuenta.component';

@Component({
  selector: 'g-cuentas-saldos',
  imports: [
    EncabezadoPaginaComponent,
    BotonComponent,
    IndicadoresComponent,
    BarraFiltrosComponent,
    TarjetaComponent,
    InsigniaEstadoComponent,
    BotonIconoComponent,
    EstadoVacioComponent,
    PaginacionComponent,
    EstadoConsultaComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './cuentas-saldos.component.html',
  styleUrl: './cuentas-saldos.component.scss',
})
export class CuentasSaldosComponent {
  private readonly api = inject(CuentasService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  private readonly panel = inject(ServicioPanelLateral);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly espacio = inject(EstadoEspacio);
  private readonly memoria = inject(EstadoTablas);
  private readonly router = inject(Router);
  readonly iconos = {
    nueva: LucidePlus,
    editar: LucidePencil,
    archivar: LucideArchive,
    restaurar: LucideArchiveRestore,
    descargar: LucideDownload,
    transferir: LucideArrowLeftRight,
    cuenta: LucideWallet,
  };
  readonly accion = new Accion();
  readonly filtros = [
    { clave: 'espacio', titulo: 'Ambos espacios', opciones: espacios },
    { clave: 'tipo', titulo: 'Todos los tipos', opciones: opciones(TipoCuenta, (t) => tipos[t]) },
    { ...filtroEstado, titulo: 'Sin archivar' },
  ];
  readonly seleccion = signal<SeleccionTabla>(this.memoria.obtener('cuentas') ?? inicialTabla(12, []));
  readonly filtrado = computed(
    () => !!this.seleccion().search || Object.values(this.seleccion().filtros).some(Boolean),
  );
  readonly parametros = computed(() => {
    const q = this.seleccion();
    return {
      ...consultaPorEstado({ ...q, periodo: '' }, true),
      tipo: valorEnum(TipoCuenta, q.filtros['tipo']),
      espacio: valorEnum(Espacio, q.filtros['espacio']),
    };
  });
  readonly consulta = consultaReactiva(
    () => ({
      ...this.parametros(),
      page: this.seleccion().page,
      pageSize: this.seleccion().pageSize,
      activo: this.espacio.actual(),
    }),
    (p) => forkJoin({ lista: this.api.cuentasListar(p), resumen: this.api.cuentasResumen() }),
  );
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const d = this.consulta.datos()?.resumen;
    return d
      ? [
          { nombre: 'Patrimonio total', valor: moneda(d.patrimonioTotal), icono: LucideWallet },
          { nombre: 'Mi negocio', valor: moneda(d.negocio), icono: LucideStore, tono: 'ok' },
          { nombre: 'Mi día a día', valor: moneda(d.personal), icono: LucidePiggyBank },
          { nombre: 'Cuentas sin archivar', valor: String(d.numeroCuentas), icono: LucideLandmark },
        ]
      : [];
  });
  readonly grupos = computed(() =>
    espacios
      .map((e) => ({
        ...e,
        items:
          this.consulta
            .datos()
            ?.lista.items.filter((c) => c.espacio === e.valor)
            .map((c) => ({
              c,
              tipo: nombreTipoCuenta(c),
              saldo: moneda(c.saldo),
              archivable: puedeArchivar(c),
            })) ?? [],
      }))
      .filter((g) => g.items.length),
  );
  cambiar(cambios: Partial<SeleccionTabla>) {
    const nueva = { ...this.seleccion(), page: 1, ...cambios };
    this.memoria.guardar('cuentas', nueva);
    this.seleccion.set(nueva);
  }
  filtrar({ clave, valor }: { clave: string; valor: string }) {
    this.cambiar({ filtros: { ...this.seleccion().filtros, [clave]: valor } });
  }
  limpiar() {
    this.cambiar({ search: undefined, filtros: {} });
  }
  async ver(c: CuentaDto) {
    const editar = await this.panel.abrir(DetalleCuentaComponent, c);
    if (editar) await this.editar(editar);
  }
  async editar(cuenta?: CuentaDto) {
    const espacio =
      cuenta?.espacio ??
      this.parametros().espacio ??
      (this.espacio.actual() === 'negocio' ? 'Negocio' : 'Personal');
    const resultado = await this.modal.abrir(ModalCuentaComponent, { espacio, cuenta });
    if (!resultado) return;
    this.avisos.mostrar(cuenta ? 'Cuenta actualizada.' : 'Cuenta creada.');
    if (!cuenta) this.limpiar();
    else this.consulta.recargar();
  }
  async cambiarEstado(c: CuentaDto) {
    const restaurar = c.estado === 'Archivado';
    if (this.accion.ocupada() || (!restaurar && !puedeArchivar(c))) return;
    const verbo = restaurar ? 'Restaurar' : 'Archivar';
    if (
      !(await this.modal.confirmar({
        titulo: verbo + ' cuenta',
        texto: restaurar
          ? 'La cuenta «' + c.nombre + '» volverá a estar activa.'
          : 'Se conservará el historial de «' + c.nombre + '».',
        confirmar: verbo,
        peligro: !restaurar,
      }))
    )
      return;
    this.accion.ejecutar(
      restaurar ? this.api.cuentasRestaurar({ id: c.id }) : this.api.cuentasArchivar({ id: c.id }),
      () => {
        const lista = this.consulta.datos()?.lista;
        if (lista && lista.items.length === 1 && lista.page > 1) this.cambiar({ page: lista.page - 1 });
        else this.consulta.recargar();
      },
      restaurar ? 'Cuenta restaurada.' : 'Cuenta archivada.',
    );
  }
  transferir(c?: CuentaDto) {
    void this.router.navigate(['/cuentas/transferencias'], { queryParams: c ? { origen: c.id } : {} });
  }
  exportar() {
    const p = this.parametros();
    void this.exportacion.abrir({
      titulo: 'Cuentas y saldos',
      descargar: (formato) => this.informes.exportacionesCuentas({ ...p, formato }, 'response'),
    });
  }
}
