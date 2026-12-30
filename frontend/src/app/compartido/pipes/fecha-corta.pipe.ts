import { Pipe, PipeTransform } from '@angular/core';
import { fechaCorta } from '@app/nucleo/utilidades/formatos';
@Pipe({ name: 'fechaCorta' })
export class FechaCortaPipe implements PipeTransform {
  transform(valor: string | null | undefined): string {
    return valor == null ? '—' : fechaCorta(valor);
  }
}
