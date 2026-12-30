import { HttpEventType } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { LucideDownload, LucidePaperclip } from '@lucide/angular';
import { filter, finalize, map, tap } from 'rxjs';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { LineasDocumentoComponent } from '@app/compartido/componentes/lineas-documento/lineas-documento.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { ResumenImportesComponent } from '@app/compartido/componentes/resumen-importes/resumen-importes.component';
import { ArchivosService } from '@app/nucleo/api/api/archivos.service';
import { ComprasService } from '@app/nucleo/api/api/compras.service';
import { CompraDto } from '@app/nucleo/api/model/compraDto';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { condicionTexto, resumenCompra } from '@app/nucleo/utilidades/abastecimiento';
import { Accion } from '@app/nucleo/utilidades/accion';
import { guardarArchivo } from '@app/nucleo/utilidades/archivos';
import { fechaHora } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { fechaCorta, moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-panel-compra',
  imports: [
    PanelLateralComponent,
    InsigniaEstadoComponent,
    ListaDetalleComponent,
    LineasDocumentoComponent,
    ResumenImportesComponent,
    ElementoListaComponent,
    BotonComponent,
    BarraProgresoComponent,
    AlertaComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './panel-compra.component.html',
  styleUrl: './panel-compra.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PanelCompraComponent {
  readonly capa = inyectarCapa<string, void>();
  private readonly api = inject(ComprasService);
  private readonly archivos = inject(ArchivosService);
  private readonly modal = inject(ServicioModal);
  readonly accion = new Accion();
  readonly descarga = new Accion();
  readonly progreso = signal(0);
  readonly aviso = signal('');
  readonly iconos = { adjuntar: LucidePaperclip, descargar: LucideDownload };
  readonly fecha = fechaHora;
  readonly dinero = moneda;
  readonly consulta = consultaReactiva(
    () => this.capa.datos,
    (id) =>
      this.api.comprasObtener({ id }).pipe(
        map((c) => ({
          compra: c,
          resumen: resumenCompra(c.total),
          datos: [
            { etiqueta: 'Proveedor', valor: c.proveedor },
            { etiqueta: 'Comprobante', valor: c.comprobante },
            { etiqueta: 'Fecha', valor: fechaCorta(c.fecha) },
            { etiqueta: 'Condición', valor: condicionTexto(c.condicion) },
            ...(c.vencimiento
              ? [
                  { etiqueta: 'Vencimiento', valor: fechaCorta(c.vencimiento) },
                  { etiqueta: 'Por pagar', valor: moneda(c.saldoPendiente) },
                ]
              : []),
            ...(c.anuladaEn ? [{ etiqueta: 'Anulada el', valor: fechaHora(c.anuladaEn) }] : []),
          ],
          lineas: c.items.map((l) => ({
            productoId: l.productoId ?? l.materiaPrimaId ?? l.nombre,
            producto: l.nombre,
            precioUnitario: l.costoUnitario,
            cantidad: l.cantidad,
            total: l.total,
          })),
        })),
      ),
  );
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  async anular(c: CompraDto) {
    if (
      !(await this.modal.confirmar({
        titulo: 'Anular compra',
        texto:
          '¿Quieres anular ' +
          c.comprobante +
          '? Se descontarán las existencias recibidas y se revertirán los pagos.',
        confirmar: 'Anular compra',
        peligro: true,
      }))
    )
      return;
    this.accion.ejecutar(
      this.api.comprasAnular({ id: c.id }),
      this.consulta.recargar,
      'Compra anulada.',
    );
  }
  descargar(id: string) {
    this.descarga.ejecutar(this.archivos.archivosDescargar({ id }, 'response'), (r) =>
      guardarArchivo(r, r.body?.type === 'application/pdf' ? 'Comprobante.pdf' : 'Comprobante.webp'),
    );
  }
  async adjuntar(control: HTMLInputElement, c: CompraDto) {
    const archivo = control.files?.[0];
    control.value = '';
    this.aviso.set('');
    if (!archivo || this.accion.ocupada()) return;
    if (
      !['application/pdf', 'image/jpeg', 'image/png', 'image/webp'].includes(archivo.type) ||
      !archivo.size ||
      archivo.size > 5 * 1024 * 1024
    ) {
      this.aviso.set('Selecciona un PDF, JPG, PNG o WebP de hasta 5 MB.');
      return;
    }
    if (
      c.adjuntoId &&
      !(await this.modal.confirmar({
        titulo: 'Reemplazar comprobante',
        texto: '¿Quieres sustituir el archivo adjunto actual?',
        confirmar: 'Reemplazar',
      }))
    )
      return;
    this.progreso.set(1);
    const envio = this.api.comprasAdjuntar({ id: c.id, archivo }, 'events', true).pipe(
      tap((e) => {
        if (e.type === HttpEventType.UploadProgress)
          this.progreso.set(Math.min(99, Math.round((100 * e.loaded) / (e.total || archivo.size))));
      }),
      filter((e) => e.type === HttpEventType.Response),
      finalize(() => this.progreso.set(0)),
    );
    this.accion.ejecutar(envio, this.consulta.recargar, 'Comprobante adjuntado.');
  }
}
