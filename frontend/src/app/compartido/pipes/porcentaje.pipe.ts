import { Pipe, PipeTransform } from '@angular/core';
import { porcentaje } from '@app/nucleo/utilidades/formatos';
@Pipe({ name: 'porcentaje' })
export class PorcentajePipe implements PipeTransform {
  transform(valor: number | null | undefined): string {
    return valor == null ? '—' : porcentaje(valor);
  }
}
