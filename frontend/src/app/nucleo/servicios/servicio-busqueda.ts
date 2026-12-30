import { Injectable, inject } from '@angular/core';
import { forkJoin, map } from 'rxjs';
import { ProductosService } from '../api/api/productos.service';
import { ClientesService } from '../api/api/clientes.service';
import { PedidosService } from '../api/api/pedidos.service';
import { Destino, pantallas } from '../estado/navegacion';

export interface Resultados {
  titulo: string;
  enlaces: Destino[];
}
const normalizar = (texto: string) => texto.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
@Injectable({ providedIn: 'root' })
export class ServicioBusqueda {
  private readonly productos = inject(ProductosService);
  private readonly clientes = inject(ClientesService);
  private readonly pedidos = inject(PedidosService);
  buscar(search: string, periodo: string) {
    const consulta = { search, page: 1, pageSize: 4 };
    return forkJoin({
      productos: this.productos.productosListar(consulta),
      clientes: this.clientes.clientesListar(consulta),
      pedidos: this.pedidos.pedidosListar({ ...consulta, periodo }),
    }).pipe(
      map(({ productos, clientes, pedidos }) => {
        const grupos: Resultados[] = [
          {
            titulo: 'Productos',
            enlaces: productos.items.map((p) => ({
              nombre: p.nombre,
              ruta: '/negocio/productos/' + p.id,
            })),
          },
          {
            titulo: 'Clientes',
            enlaces: clientes.items.map((c) => ({
              nombre: c.nombre,
              ruta: '/negocio/clientes/' + c.id,
            })),
          },
          {
            titulo: 'Pedidos',
            enlaces: pedidos.items.map((p) => ({
              nombre: p.numero + ' · ' + p.cliente,
              ruta: '/negocio/pedidos/' + p.id,
            })),
          },
          {
            titulo: 'Pantallas',
            enlaces: pantallas
              .filter((p) => normalizar(p.nombre).includes(normalizar(search)))
              .slice(0, 6)
              .map((p) => ({
                ...p,
                nombre: p.nombre + (p.ruta.startsWith('/personal/') ? ' · Mi día a día' : ''),
              })),
          },
        ];
        return grupos.filter((grupo) => grupo.enlaces.length > 0);
      }),
    );
  }
}
