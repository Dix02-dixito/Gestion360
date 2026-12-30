import { Pipe, PipeTransform } from '@angular/core';
import { moneda } from '@app/nucleo/utilidades/formatos';
@Pipe({ name: 'monedaSoles' })
export class MonedaSolesPipe implements PipeTransform {
  transform(valor: number | null | undefined): string {
    return valor == null ? '—' : moneda(valor);
  }
}
