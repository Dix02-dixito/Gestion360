import { Component, ChangeDetectionStrategy, inject, signal, DestroyRef } from '@angular/core';
import { tap } from 'rxjs';
import { LucideDownload, LucideFileSpreadsheet, LucideTrash2, LucideUpload } from '@lucide/angular';
import { ProductosService } from '@app/nucleo/api/api/productos.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import { EstadoTablas } from '@app/nucleo/estado/estado-tablas';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { Accion } from '@app/nucleo/utilidades/accion';
import { guardarArchivo } from '@app/nucleo/utilidades/archivos';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
@Component({
  selector: 'g-datos-perfil',
  templateUrl: './datos-perfil.component.html',
  styleUrl: './datos-perfil.component.scss',
  imports: [BotonComponent, ElementoListaComponent, AlertaComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DatosPerfilComponent {
  private readonly productos = inject(ProductosService);
  private readonly exportar = inject(ExportacionesService);
  private readonly acceso = inject(ServicioAutenticacion);
  private readonly tablas = inject(EstadoTablas);
  private readonly periodo = inject(EstadoPeriodo);
  private readonly espacio = inject(EstadoEspacio);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly destruir = inject(DestroyRef);
  readonly accion = new Accion();
  readonly archivo = signal<File | null>(null);
  readonly error = signal('');
  readonly iconos = {
    excel: LucideFileSpreadsheet,
    subir: LucideUpload,
    descargar: LucideDownload,
    borrar: LucideTrash2,
  };
  descargar(plantilla: boolean) {
    this.error.set('');
    const peticion = plantilla
      ? this.productos.productosPlantilla('response')
      : this.exportar.exportacionesBackup('response');
    this.accion.ejecutar(
      peticion.pipe(
        tap((res) =>
          guardarArchivo(res, plantilla ? 'Plantilla_productos.xlsx' : 'Copia_Gestion360.xlsx'),
        ),
      ),
      () => this.avisos.mostrar('Descarga iniciada.'),
    );
  }
  seleccionar(archivo?: File) {
    this.accion.limpiar();
    this.error.set('');
    this.archivo.set(null);
    if (!archivo) return;
    if (!/\.xlsx$/i.test(archivo.name) || !archivo.size || archivo.size > 5242880) {
      this.error.set('Elige un archivo XLSX de hasta 5 MB.');
      return;
    }
    this.archivo.set(archivo);
  }
  async importar() {
    const archivo = this.archivo();
    if (!archivo || this.accion.ocupada()) return;
    if (
      !(await this.modal.confirmar({
        titulo: 'Importar productos',
        texto: 'Se registrarán los productos de «' + archivo.name + '» en tu inventario.',
        confirmar: 'Importar',
        icono: this.iconos.excel,
      })) ||
      this.destruir.destroyed
    )
      return;
    this.accion.ejecutar(this.productos.productosImportar({ archivo }), (r) => {
      this.archivo.set(null);
      this.avisos.mostrar('Productos importados: ' + r.importados + '.');
    });
  }
  async borrar() {
    if (
      !(await this.modal.confirmar({
        titulo: '¿Borrar datos de este dispositivo?',
        texto:
          'Se cerrará tu sesión y se borrarán tus filtros y preferencias locales de Gestión360. Tus datos del servidor se conservarán.',
        confirmar: 'Borrar datos locales',
        peligro: true,
        icono: this.iconos.borrar,
      })) ||
      this.destruir.destroyed
    )
      return;
    this.tablas.limpiar();
    this.periodo.seleccionado.set(this.periodo.opciones[0]);
    this.espacio.restablecer();
    localStorage.removeItem('gestion360.plegado');
    this.acceso.salir();
    this.avisos.mostrar('Se borraron los datos locales de Gestión360.');
  }
}
