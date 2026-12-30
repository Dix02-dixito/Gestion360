import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CategoriasService } from '../api/api/categorias.service';
import { ProveedoresService } from '../api/api/proveedores.service';
import { ProductosService } from '../api/api/productos.service';
import { ProductoDto } from '../api/model/productoDto';
import { ServicioModal } from './servicio-modal';
import { ServicioNotificacionesToast } from './servicio-notificaciones-toast';
import { todasLasPaginas } from '../utilidades/consulta';

@Injectable({ providedIn: 'root' })
export class ServicioInventario {
  private readonly categoriasApi = inject(CategoriasService);
  private readonly proveedoresApi = inject(ProveedoresService);
  private readonly productosApi = inject(ProductosService);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  categorias(soloActivas = false) {
    return todasLasPaginas((page) =>
      this.categoriasApi.categoriasListar({
        page,
        pageSize: 100,
        estado: soloActivas ? 'Activo' : undefined,
      }),
    );
  }
  proveedores(soloActivos = true) {
    return todasLasPaginas((page) =>
      this.proveedoresApi.proveedoresListar({
        page,
        pageSize: 100,
        estado: soloActivos ? 'Activo' : undefined,
      }),
    );
  }
  productos(soloActivos = false) {
    return todasLasPaginas((page) =>
      this.productosApi.productosListar({
        page,
        pageSize: 100,
        estado: soloActivos ? 'Activo' : undefined,
      }),
    );
  }
  async cambiarEstado(producto: ProductoDto) {
    const restaurar = producto.estado === 'Archivado';
    const verbo = restaurar ? 'Restaurar' : 'Archivar';
    const confirmar = await this.modal.confirmar({
      titulo: verbo + ' producto',
      texto:
        '¿Quieres ' +
        verbo.toLowerCase() +
        ' «' +
        producto.nombre +
        '»? ' +
        (restaurar
          ? 'Volverá a estar disponible en el catálogo.'
          : 'Se conservará el historial de movimientos.'),
      confirmar: verbo,
      peligro: !restaurar,
    });
    if (!confirmar) return false;
    const id = producto.id;
    try {
      await firstValueFrom(
        restaurar
          ? this.productosApi.productosRestaurar({ id })
          : this.productosApi.productosArchivar({ id }),
      );
      this.avisos.mostrar(restaurar ? 'Producto restaurado.' : 'Producto archivado.');
      return true;
    } catch {
      return false;
    }
  }
}
