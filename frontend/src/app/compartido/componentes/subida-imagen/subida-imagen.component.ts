import {
  Component,
  ChangeDetectionStrategy,
  input,
  signal,
  output,
  inject,
  DestroyRef,
} from '@angular/core';
import { HttpEventType } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { switchMap, EMPTY, catchError, finalize } from 'rxjs';
import { LucideDynamicIcon, LucideImagePlus, LucideUpload, LucideX } from '@lucide/angular';
import { DestinoImagen, ServicioImagenes, validarImagen } from '@app/nucleo/servicios/servicio-imagenes';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { mensajeError } from '@app/nucleo/autenticacion/interceptor-errores';
import { ImagenDto } from '@app/nucleo/api/model/imagenDto';
import { BotonComponent } from '../boton/boton.component';
import { BotonIconoComponent } from '../boton-icono/boton-icono.component';
import { BarraProgresoComponent } from '../barra-progreso/barra-progreso.component';
@Component({
  selector: 'g-subida-imagen',
  templateUrl: './subida-imagen.component.html',
  styleUrl: './subida-imagen.component.scss',
  imports: [LucideDynamicIcon, BotonComponent, BotonIconoComponent, BarraProgresoComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SubidaImagenComponent {
  readonly encabezado = input('Arrastra una imagen o haz clic para elegir');
  readonly destino = input<DestinoImagen>();
  readonly inmediata = input(false);
  readonly deshabilitado = input(false);
  readonly cambio = output<File | null>();
  readonly subida = output<ImagenDto>();
  readonly archivo = signal<File | null>(null);
  readonly arrastrando = signal(false);
  readonly ocupado = signal(false);
  readonly error = signal('');
  readonly progreso = signal(0);
  readonly vista = signal('');
  readonly iconos = { elegir: LucideImagePlus, subir: LucideUpload, cerrar: LucideX };
  private readonly imagenes = inject(ServicioImagenes);
  private readonly toast = inject(ServicioNotificacionesToast);
  private readonly destruir = inject(DestroyRef);
  private version = 0;
  constructor() {
    this.destruir.onDestroy(() => {
      this.version++;
      this.revocar();
    });
  }
  private revocar() {
    const anterior = this.vista();
    if (anterior) URL.revokeObjectURL(anterior);
  }
  private mostrar(blob: Blob) {
    this.revocar();
    this.vista.set(URL.createObjectURL(blob));
  }
  limpiar() {
    this.version++;
    this.revocar();
    this.archivo.set(null);
    this.vista.set('');
    this.error.set('');
    this.progreso.set(0);
    this.cambio.emit(null);
  }
  soltar(evento: DragEvent) {
    evento.preventDefault();
    this.arrastrando.set(false);
    void this.elegir(evento.dataTransfer?.files[0]);
  }
  async elegir(archivo?: File) {
    if (!archivo || this.ocupado() || this.deshabilitado()) return;
    this.limpiar();
    const version = this.version;
    this.ocupado.set(true);
    const error = await validarImagen(archivo);
    this.ocupado.set(false);
    if (this.version !== version) return;
    if (error) {
      this.error.set(error);
      return;
    }
    this.archivo.set(archivo);
    this.mostrar(archivo);
    this.cambio.emit(archivo);
    if (this.inmediata()) this.subir();
  }
  subir(destino = this.destino()) {
    const archivo = this.archivo();
    if (!archivo || !destino || this.ocupado() || this.deshabilitado()) return;
    this.ocupado.set(true);
    this.progreso.set(0);
    this.error.set('');
    this.imagenes
      .subir(destino, archivo)
      .pipe(
        switchMap((evento) => {
          if (evento.type === HttpEventType.UploadProgress)
            this.progreso.set(
              Math.min(99, Math.round((100 * evento.loaded) / (evento.total || archivo.size))),
            );
          if (evento.type !== HttpEventType.Response || !evento.body) return EMPTY;
          this.progreso.set(100);
          this.archivo.set(null);
          this.subida.emit(evento.body);
          this.toast.mostrar('Imagen guardada.');
          return this.imagenes.miniatura(evento.body).pipe(
            catchError(() => {
              this.error.set('Imagen guardada. No se pudo recuperar la miniatura.');
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(this.destruir),
        finalize(() => this.ocupado.set(false)),
      )
      .subscribe({
        next: (blob) => this.mostrar(blob),
        error: (e: unknown) => this.error.set(mensajeError(e)),
      });
  }
}
