import { ModalComponent } from '@app/compartido/componentes/modal/modal.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { Component, ChangeDetectionStrategy, inject } from '@angular/core';
import { map } from 'rxjs';
import { ProductosService } from '@app/nucleo/api/api/productos.service';
import { PedidosService } from '@app/nucleo/api/api/pedidos.service';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { consultaBase } from '@app/nucleo/utilidades/inventario';
import { consultaPeriodo, fechas } from '@app/nucleo/utilidades/comercio';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
interface Registro {
  id: string;
  codigo: string;
  nombre: string;
}

@Component({
  selector: 'g-elegir-registro',
  imports: [ModalComponent, TablaDatosComponent, BotonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './elegir-registro.component.html',
})
export class ElegirRegistroComponent {
  readonly capa = inyectarCapa<'producto' | 'pedido', string>();
  private readonly productos = inject(ProductosService);
  private readonly pedidos = inject(PedidosService);
  readonly producto = this.capa.datos === 'producto';
  readonly filtros = this.producto ? [] : fechas;
  readonly titulo = 'Elige un ' + this.capa.datos;
  readonly columnas: ColumnaTabla<Registro>[] = [
    { clave: 'codigo', titulo: this.producto ? 'SKU' : 'Pedido' },
    { clave: 'nombre', titulo: this.producto ? 'Producto' : 'Cliente' },
  ];
  readonly listar: FuenteTabla<Registro> = (q) =>
    this.producto
      ? this.productos.productosListar(consultaBase(q)).pipe(
          map((p) => ({
            ...p,
            items: p.items.map((x) => ({ id: x.id, codigo: x.sku, nombre: x.nombre })),
          })),
        )
      : this.pedidos.pedidosListar(consultaPeriodo(q)).pipe(
          map((p) => ({
            ...p,
            items: p.items.map((x) => ({ id: x.id, codigo: x.numero, nombre: x.cliente })),
          })),
        );
}
