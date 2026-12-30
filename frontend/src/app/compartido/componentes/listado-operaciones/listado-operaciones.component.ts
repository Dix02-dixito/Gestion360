import {
  ChangeDetectionStrategy,
  Component,
  TemplateRef,
  input,
  output,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucidePlus } from '@lucide/angular';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';

@Component({
  selector: 'g-listado-operaciones',
  imports: [
    EncabezadoPaginaComponent,
    IndicadoresComponent,
    AlertaComponent,
    BotonComponent,
    TarjetaComponent,
    TablaDatosComponent,
    RouterLink,
    LucideDynamicIcon,
  ],
  templateUrl: './listado-operaciones.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListadoOperacionesComponent<T extends { id: string }> {
  readonly titulo = input.required<string>();
  readonly subtitulo = input.required<string>();
  readonly clave = input.required<string>();
  readonly buscar = input.required<string>();
  readonly alta = input<{ ruta: string; texto: string }>();
  readonly filtros = input.required<readonly FiltroTabla[]>();
  readonly falloFiltros = input(false);
  readonly reintentar = output<void>();
  readonly indicadores = input<readonly IndicadorVista[]>([]);
  readonly columnas = input.required<readonly ColumnaTabla<T>[]>();
  readonly fuente = input.required<FuenteTabla<T>>();
  readonly exportar = input.required<ExportarTabla>();
  readonly acciones = input.required<TemplateRef<{ $implicit: T }>>();
  readonly seleccionar = output<T>();
  readonly nuevo = LucidePlus;
  private readonly tabla = viewChild<TablaDatosComponent<T>>(TablaDatosComponent);
  recargar() {
    this.tabla()?.recargar();
  }
}
