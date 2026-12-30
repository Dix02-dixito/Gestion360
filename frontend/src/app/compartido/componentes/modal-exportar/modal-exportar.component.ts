import { Component, ChangeDetectionStrategy, computed, inject, signal, DestroyRef } from '@angular/core';
import { HttpResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { LucideDownload, LucideCopy, LucideFileSpreadsheet } from '@lucide/angular';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { ServicioPortapapeles } from '@app/nucleo/servicios/servicio-portapapeles';
import { nombreArchivo, guardarArchivo, leerCsv, textoParaExcel } from '@app/nucleo/utilidades/archivos';
import { Formato, Informe } from '../../modelos/exportacion';
import { ModalComponent } from '../modal/modal.component';
import { BotonComponent } from '../boton/boton.component';
import { ControlSegmentadoComponent } from '../control-segmentado/control-segmentado.component';
import { EsqueletoCargaComponent } from '../esqueleto-carga/esqueleto-carga.component';
@Component({
  selector: 'g-modal-exportar',
  templateUrl: './modal-exportar.component.html',
  styleUrl: './modal-exportar.component.scss',
  imports: [ModalComponent, BotonComponent, ControlSegmentadoComponent, EsqueletoCargaComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalExportarComponent {
  readonly capa = inyectarCapa<Informe, boolean>();
  private readonly destruir = inject(DestroyRef);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly portapapeles = inject(ServicioPortapapeles);
  private csv?: HttpResponse<Blob>;
  private filas: string[][] = [];
  readonly iconos = { descargar: LucideDownload, copiar: LucideCopy, archivo: LucideFileSpreadsheet };
  readonly formatos = [
    { valor: 'xlsx', etiqueta: 'Excel (.xlsx)' },
    { valor: 'csv', etiqueta: 'CSV' },
    { valor: 'pdf', etiqueta: 'PDF' },
  ] as const;
  readonly formato = signal<Formato>('xlsx');
  readonly estado = signal<'cargando' | 'error' | 'listo'>('cargando');
  readonly nombreBase = signal(this.capa.datos.titulo);
  readonly archivo = computed(() => this.nombreBase() + '.' + this.formato());
  readonly error = signal('');
  readonly muestra = signal<{ id: number; celdas: { id: number; texto: string }[] }[]>([]);
  constructor() {
    void this.preparar();
  }
  async preparar() {
    this.estado.set('cargando');
    try {
      const csv = await firstValueFrom(
        this.capa.datos.descargar('csv').pipe(takeUntilDestroyed(this.destruir)),
      );
      if (!csv.body?.size) throw Error();
      this.csv = csv;
      this.filas = leerCsv(await csv.body.text());
      this.nombreBase.set(nombreArchivo(csv, this.capa.datos.titulo).replace(/\.csv$/i, ''));
      this.muestra.set(
        this.filas
          .slice(0, 5)
          .map((fila, id) => ({ id, celdas: fila.slice(0, 6).map((texto, id) => ({ texto, id })) })),
      );
      this.estado.set('listo');
    } catch {
      this.estado.set('error');
    }
  }
  async copiar() {
    const exito = await this.portapapeles.copiar(textoParaExcel(this.filas));
    this.avisos.mostrar(
      exito ? 'Datos copiados para Excel.' : 'El navegador no permitió copiar. Descarga el archivo CSV.',
      exito ? 'ok' : 'peligro',
    );
  }
  async descargar() {
    if (this.capa.ocupada()) return;
    this.capa.ocupada.set(true);
    this.error.set('');
    const formato = this.formato();
    const nombre = this.archivo();
    try {
      const respuesta =
        formato === 'csv' && this.csv
          ? this.csv
          : await firstValueFrom(
              this.capa.datos.descargar(formato).pipe(takeUntilDestroyed(this.destruir)),
            );
      guardarArchivo(respuesta, nombre);
      this.capa.cerrar(true);
    } catch {
      this.error.set('No pudimos descargar el archivo. Vuelve a intentarlo.');
    } finally {
      this.capa.ocupada.set(false);
    }
  }
}
