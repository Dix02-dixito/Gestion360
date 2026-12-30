import { signal, computed } from '@angular/core';
import { ProductoDto } from '@app/nucleo/api/model/productoDto';
import { ItemComercial } from '@app/nucleo/api/model/itemComercial';
import { centimos } from '@app/nucleo/utilidades/comercio';

export interface LineaCarrito {
  producto: ProductoDto;
  cantidad: number;
  maximo: number;
  importe: number;
}
export class Carrito {
  constructor(private readonly limitarStock = true) {}
  private readonly seleccion = signal<LineaCarrito[]>([]);
  readonly lineas = this.seleccion.asReadonly();
  readonly items = computed<ItemComercial[]>(() =>
    this.lineas().map((l) => ({ productoId: l.producto.id, cantidad: l.cantidad })),
  );
  readonly subtotal = computed(() => this.lineas().reduce((s, l) => s + centimos(l.importe), 0) / 100);
  readonly unidades = computed(() => this.lineas().reduce((s, l) => s + l.cantidad, 0));
  readonly pendientes = computed(() => this.lineas().some((l) => l.cantidad > l.producto.stock));
  cantidad(id: string) {
    return this.lineas().find((l) => l.producto.id === id)?.cantidad ?? 0;
  }
  admite(p: ProductoDto) {
    const n = this.cantidad(p.id);
    return p.estado === 'Activo' && n < this.maximo(p) && (n > 0 || this.lineas().length < 250);
  }
  private maximo(p: ProductoDto) {
    return this.limitarStock ? Math.min(p.stock, 1000000) : 1000000;
  }
  agregar(p: ProductoDto, cantidad = 1) {
    if (!this.admite(p) || !Number.isInteger(cantidad) || cantidad < 1) return;
    this.fijar(p, this.cantidad(p.id) + cantidad);
  }
  fijar(producto: ProductoDto, cantidad: number) {
    const maximo = this.maximo(producto);
    if (!Number.isInteger(cantidad) || cantidad < 1 || cantidad > maximo) return;
    const linea = { producto, cantidad, maximo, importe: (centimos(producto.precio) * cantidad) / 100 };
    this.seleccion.update((ls) =>
      ls.some((l) => l.producto.id === producto.id)
        ? ls.map((l) => (l.producto.id === producto.id ? linea : l))
        : [...ls, linea],
    );
  }
  quitar(id: string) {
    this.seleccion.update((ls) => ls.filter((l) => l.producto.id !== id));
  }
  vaciar() {
    this.seleccion.set([]);
  }
}
