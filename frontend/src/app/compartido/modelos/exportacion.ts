import type { HttpResponse } from '@angular/common/http';
import type { Observable } from 'rxjs';
import type { ConsultaTabla } from './pagina-resultado';
export type Formato = 'xlsx' | 'csv' | 'pdf';
export type ArchivoExportado = Observable<HttpResponse<Blob>>;
export interface Informe {
  titulo: string;
  descargar: (formato: Formato) => ArchivoExportado;
}
export type ExportarTabla = (consulta: ConsultaTabla, formato: Formato) => ArchivoExportado;
