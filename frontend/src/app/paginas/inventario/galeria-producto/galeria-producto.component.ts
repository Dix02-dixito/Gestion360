import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  computed,
  linkedSignal,
  viewChild,
} from '@angular/core';
import { LucideStar, LucideTrash2 } from '@lucide/angular';
import { ImagenesService } from '@app/nucleo/api/api/imagenes.service';
import { ProductoDto } from '@app/nucleo/api/model/productoDto';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { Accion } from '@app/nucleo/utilidades/accion';
import { consultaReactiva, todasLasPaginas } from '@app/nucleo/utilidades/consulta';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { MiniaturaProductoComponent } from '@app/compartido/componentes/miniatura-producto/miniatura-producto.component';
import { SubidaImagenComponent } from '@app/compartido/componentes/subida-imagen/subida-imagen.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
@Component({
  selector: 'g-galeria-producto',
  imports: [
    TarjetaComponent,
    MiniaturaProductoComponent,
    SubidaImagenComponent,
    BotonComponent,
    BotonIconoComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './galeria-producto.component.html',
  styleUrl: './galeria-producto.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GaleriaProductoComponent {
  readonly producto = input.required<ProductoDto>();
  private readonly api = inject(ImagenesService);
  private readonly modal = inject(ServicioModal);
  private readonly subida = viewChild(SubidaImagenComponent);
  readonly iconos = { principal: LucideStar, eliminar: LucideTrash2 };
  readonly accion = new Accion();
  readonly consulta = consultaReactiva(
    () => this.producto().id,
    (id) => todasLasPaginas((page) => this.api.imagenesListar({ id, page, pageSize: 100 })),
  );
  readonly elegida = linkedSignal(
    () => this.consulta.datos()?.find((i) => i.principal) ?? this.consulta.datos()?.[0],
  );
  readonly bloqueado = computed(() => this.accion.ocupada() || !!this.subida()?.ocupado());
  principal() {
    const imagen = this.elegida();
    if (!imagen || imagen.principal || this.bloqueado()) return;
    this.accion.ejecutar(
      this.api.imagenesPrincipal({ id: this.producto().id, imagenId: imagen.id }),
      this.consulta.recargar,
      'Imagen principal actualizada.',
    );
  }
  async eliminar() {
    const imagen = this.elegida();
    const id = this.producto().id;
    if (
      !imagen ||
      this.bloqueado() ||
      !(await this.modal.confirmar({
        titulo: 'Eliminar imagen',
        texto: '¿Quieres eliminar esta imagen del producto?',
        confirmar: 'Eliminar',
        peligro: true,
      }))
    )
      return;
    this.accion.ejecutar(
      this.api.imagenesEliminar({ id, imagenId: imagen.id }),
      this.consulta.recargar,
      'Imagen eliminada.',
    );
  }
}
