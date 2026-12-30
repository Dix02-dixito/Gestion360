import { inject, Injectable } from '@angular/core';
import { map } from 'rxjs';
import { ClientesService } from '@app/nucleo/api/api/clientes.service';
import { CuentasService } from '@app/nucleo/api/api/cuentas.service';
import { NegocioService } from '@app/nucleo/api/api/negocio.service';
import { VentasService } from '@app/nucleo/api/api/ventas.service';
import { todasLasPaginas } from '../utilidades/consulta';
import { Accion } from '../utilidades/accion';
import { guardarArchivo } from '../utilidades/archivos';
import { moneda } from '../utilidades/formatos';
import { Campo } from '@app/compartido/modelos/campo';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
@Injectable({ providedIn: 'root' })
export class ServicioComercio {
  readonly negocio = inject(NegocioService);
  readonly ventas = inject(VentasService);
  readonly clientesApi = inject(ClientesService);
  private readonly cuentasApi = inject(CuentasService);
  clientes(activos = true) {
    return todasLasPaginas((page) =>
      this.clientesApi.clientesListar({ page, pageSize: 100, estado: activos ? 'Activo' : undefined }),
    ).pipe(map((lista) => lista.map((c) => ({ valor: c.id, etiqueta: c.nombre }))));
  }
  filtroClientes() {
    return this.clientes(false).pipe(
      map((opciones): FiltroTabla => ({ clave: 'clienteId', titulo: 'Todos los clientes', opciones })),
    );
  }
  cuentas() {
    return todasLasPaginas((page) =>
      this.cuentasApi.cuentasListar({ espacio: 'Negocio', estado: 'Activo', page, pageSize: 100 }),
    );
  }
  campoCuenta(origen = false) {
    return this.cuentas().pipe(
      map((cuentas): Campo => ({
        clave: 'cuentaId',
        etiqueta: origen ? 'Cuenta de origen' : 'Cuenta de destino',
        tipo: 'selector',
        obligatorio: true,
        opciones: cuentas.map((c) => ({ valor: c.id, etiqueta: c.nombre + ' · ' + moneda(c.saldo) })),
      })),
    );
  }
  comprobante(accion: Accion, v: { id: string; numero: string }) {
    accion.ejecutar(this.ventas.ventasComprobante({ id: v.id }, 'response'), (archivo) =>
      guardarArchivo(archivo, v.numero + '.pdf'),
    );
  }
}
