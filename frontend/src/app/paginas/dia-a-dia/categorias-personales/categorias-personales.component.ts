import { LucideDynamicIcon } from '@lucide/angular';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  viewChild,
  TemplateRef,
} from '@angular/core';
import {
  LucideIcon,
  LucideUtensils,
  LucideBus,
  LucideHouse,
  LucideZap,
  LucideFilm,
  LucideRepeat,
  LucideShoppingBag,
  LucideBriefcase,
  LucideTag,
} from '@lucide/angular';
import { TipoCategoriaPersonal } from '@app/nucleo/api/model/tipoCategoriaPersonal';
import { CategoriaPersonalDto } from '@app/nucleo/api/model/categoriaPersonalDto';
import { CategoriasPersonalesService } from '@app/nucleo/api/api/categoriasPersonales.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { Celda } from '@app/compartido/modelos/columna-tabla';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { opciones } from '@app/nucleo/utilidades/comercio';
import { filtroEstado, consultaPorEstado } from '@app/nucleo/utilidades/inventario';
import { valorEnum, estadoEditable, campoEstado } from '@app/nucleo/utilidades/abastecimiento';

function consulta(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPorEstado(q, completa),
    tipo: valorEnum(TipoCategoriaPersonal, q.filtros['tipo']),
  };
}

@Component({
  selector: 'g-categorias-personales',
  imports: [PaginaMantenimientoComponent, LucideDynamicIcon],
  templateUrl: './categorias-personales.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoriasPersonalesComponent {
  private readonly api = inject(CategoriasPersonalesService);
  private readonly informes = inject(ExportacionesService);
  private readonly iconos: Record<string, LucideIcon> = {
    Comida: LucideUtensils,
    Transporte: LucideBus,
    Vivienda: LucideHouse,
    Servicios: LucideZap,
    Entretenimiento: LucideFilm,
    Suscripciones: LucideRepeat,
    Compras: LucideShoppingBag,
    Trabajo: LucideBriefcase,
    Otros: LucideTag,
  };
  private readonly equivalencias: Record<string, string> = {
    restaurant: 'Comida',
    bus: 'Transporte',
    home: 'Vivienda',
    sports_esports: 'Entretenimiento',
    bolt: 'Servicios',
    subscriptions: 'Suscripciones',
    shopping_cart: 'Compras',
    work: 'Trabajo',
  };
  readonly icono = (nombre: string) => this.iconos[this.equivalencias[nombre] ?? nombre] ?? LucideTag;
  private readonly plantilla = viewChild<TemplateRef<Celda<CategoriaPersonalDto>>>('categoria');
  readonly config = computed<Mantenimiento<CategoriaPersonalDto>>(() => ({
    clave: 'categorias-personales',
    titulo: 'Categorías personales',
    subtitulo: 'Organiza tus ingresos y gastos del día a día.',
    nuevo: 'Nueva categoría',
    editar: 'Editar categoría',
    singular: 'categoría',
    nombre: (c) => c.nombre,
    tamano: 8,
    filtros: [
      { clave: 'tipo', titulo: 'Todos los tipos', opciones: opciones(TipoCategoriaPersonal) },
      filtroEstado,
    ],
    columnas: [
      {
        clave: 'nombre',
        titulo: 'Categoría',
        tipo: 'plantilla',
        plantilla: this.plantilla(),
        ordenable: true,
      },
      { clave: 'tipo', titulo: 'Tipo', ordenable: true },
      { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
    ],
    campos: [
      { clave: 'nombre', etiqueta: 'Nombre', obligatorio: true, maximoCaracteres: 240 },
      {
        clave: 'tipo',
        etiqueta: 'Tipo',
        tipo: 'selector',
        obligatorio: true,
        opciones: opciones(TipoCategoriaPersonal),
      },
      {
        clave: 'icono',
        etiqueta: 'Ícono',
        tipo: 'selector',
        opciones: Object.keys(this.iconos).map((valor) => ({ valor, etiqueta: valor })),
      },
      campoEstado,
    ],
    valores: (c) => ({ ...c, icono: this.equivalencias[c.icono ?? ''] ?? c.icono ?? null }),
    listar: (q) => this.api.categoriasPersonalesListar(consulta(q)),
    exportar: (q, formato) =>
      this.informes.exportacionesCategoriasPersonales({ ...consulta(q, true), formato }, 'response'),
    guardar: (v, x, context) => {
      const datosCategoriaPersonal = {
        nombre: String(v['nombre']).trim(),
        tipo: valorEnum(TipoCategoriaPersonal, v['tipo']),
        icono: String(v['icono'] ?? '') || null,
        estado: estadoEditable(v['estado']),
        rowVersion: x?.rowVersion,
      };
      return x
        ? this.api.categoriasPersonalesActualizar({ id: x.id, datosCategoriaPersonal }, 'body', false, {
            context,
          })
        : this.api.categoriasPersonalesCrear({ datosCategoriaPersonal }, 'body', false, { context });
    },
    archivar: (x) => this.api.categoriasPersonalesArchivar({ id: x.id }),
    restaurar: (x) => this.api.categoriasPersonalesRestaurar({ id: x.id }),
  }));
}
