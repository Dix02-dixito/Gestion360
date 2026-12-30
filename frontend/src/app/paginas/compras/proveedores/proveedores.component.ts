import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ProveedoresService } from '@app/nucleo/api/api/proveedores.service';
import { DatosProveedor } from '@app/nucleo/api/model/datosProveedor';
import { ProveedorDto } from '@app/nucleo/api/model/proveedorDto';
import { campoEstado, estadoEditable } from '@app/nucleo/utilidades/abastecimiento';
import { consultaPorEstado, filtroEstado } from '@app/nucleo/utilidades/inventario';
import { ruc } from '@app/nucleo/utilidades/validadores';

@Component({
  selector: 'g-proveedores',
  imports: [PaginaMantenimientoComponent],
  templateUrl: './proveedores.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProveedoresComponent {
  private readonly api = inject(ProveedoresService);
  private readonly informes = inject(ExportacionesService);
  readonly config: Mantenimiento<ProveedorDto> = {
    clave: 'proveedores',
    titulo: 'Proveedores',
    singular: 'proveedor',
    nuevo: 'Nuevo proveedor',
    editar: 'Editar proveedor',
    subtitulo: 'Consulta contactos, información fiscal y deuda pendiente.',
    buscar: 'Buscar por razón social, RUC o contacto…',
    tamano: 8,
    nombre: (p) => p.razonSocial,
    filtros: [filtroEstado],
    columnas: [
      { clave: 'razonSocial', titulo: 'Razón social', ordenable: true },
      { clave: 'ruc', titulo: 'RUC', ordenable: true },
      { clave: 'rubro', titulo: 'Rubro' },
      { clave: 'contacto', titulo: 'Contacto' },
      { clave: 'telefono', titulo: 'Teléfono' },
      { clave: 'deuda', titulo: 'Por pagar', tipo: 'moneda' },
      { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
    ],
    campos: [
      { clave: 'razonSocial', etiqueta: 'Razón social', obligatorio: true, maximoCaracteres: 240 },
      {
        clave: 'ruc',
        etiqueta: 'RUC',
        tipo: 'ruc',
        obligatorio: true,
        validadores: [(c) => (ruc(c) ? { ruc: true } : null)],
        ancho: 'mitad',
      },
      { clave: 'rubro', etiqueta: 'Rubro', maximoCaracteres: 240, ancho: 'mitad' },
      { clave: 'contacto', etiqueta: 'Contacto', maximoCaracteres: 240, ancho: 'mitad' },
      {
        clave: 'telefono',
        etiqueta: 'Teléfono',
        tipo: 'telefono',
        maximoCaracteres: 40,
        ancho: 'mitad',
      },
      campoEstado,
    ],
    listar: (q) => this.api.proveedoresListar(consultaPorEstado(q)),
    exportar: (q, formato) =>
      this.informes.exportacionesProveedores({ ...consultaPorEstado(q, true), formato }, 'response'),
    guardar: (v, p, context) => {
      const texto = (k: string) => String(v[k] ?? '').trim();
      const datosProveedor: DatosProveedor = {
        razonSocial: texto('razonSocial'),
        ruc: texto('ruc'),
        rubro: texto('rubro') || null,
        contacto: texto('contacto') || null,
        telefono: texto('telefono') || null,
        estado: estadoEditable(v['estado']),
        rowVersion: p?.rowVersion,
      };
      return p
        ? this.api.proveedoresActualizar({ id: p.id, datosProveedor }, 'body', false, { context })
        : this.api.proveedoresCrear({ datosProveedor }, 'body', false, { context });
    },
    archivar: (p) => this.api.proveedoresArchivar({ id: p.id }),
    restaurar: (p) => this.api.proveedoresRestaurar({ id: p.id }),
  };
}
