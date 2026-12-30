import { ruc } from '@app/nucleo/utilidades/validadores';
import { FormControl, FormRecord, ValidatorFn, Validators } from '@angular/forms';
import type { OpcionSelect } from './opcion-select';
export type ValorCampo = number | string | boolean | null;
export type Valores = Record<string, ValorCampo>;
export type Formulario = FormRecord<FormControl<ValorCampo>>;
export interface Campo {
  clave: string;
  etiqueta: string;
  tipo?:
    | 'texto'
    | 'ruc'
    | 'correo'
    | 'telefono'
    | 'numero'
    | 'fecha'
    | 'fecha-hora'
    | 'color'
    | 'selector'
    | 'interruptor'
    | 'area'
    | 'password';
  opciones?: readonly OpcionSelect[];
  obligatorio?: boolean;
  ayuda?: string;
  ejemplo?: string;
  inicial?: ValorCampo;
  min?: number;
  max?: number;
  paso?: number;
  maximoCaracteres?: number;
  ancho?: 'completo' | 'mitad';
  validadores?: ValidatorFn[];
  revalidarCon?: string;
  deshabilitado?: boolean;
}
export const campoRuc: Campo = {
  clave: 'ruc',
  etiqueta: 'RUC (opcional)',
  tipo: 'ruc',
  validadores: [ruc],
  ejemplo: '11 dígitos',
  ancho: 'mitad',
};

export function crearFormulario(campos: readonly Campo[], valores: Valores = {}): Formulario {
  const grupo = new FormRecord<FormControl<ValorCampo>>({});
  for (const campo of campos) {
    const reglas = [...(campo.validadores ?? [])];
    if (campo.obligatorio) {
      reglas.push(Validators.required);
      if (!['numero', 'interruptor'].includes(campo.tipo ?? '')) reglas.push(Validators.pattern(/\S/));
    }
    if (campo.tipo === 'correo') reglas.push(Validators.email);
    if (campo.min != null) reglas.push(Validators.min(campo.min));
    if (campo.max != null) reglas.push(Validators.max(campo.max));
    if (campo.maximoCaracteres) reglas.push(Validators.maxLength(campo.maximoCaracteres));
    const valor =
      valores[campo.clave] ??
      campo.inicial ??
      (campo.tipo === 'numero' ? null : campo.tipo === 'interruptor' ? false : '');
    grupo.addControl(
      campo.clave,
      new FormControl<ValorCampo>({ value: valor, disabled: !!campo.deshabilitado }, reglas),
    );
  }
  for (const { clave, revalidarCon } of campos) {
    if (!revalidarCon) continue;
    const dependiente = grupo.controls[clave];
    dependiente.updateValueAndValidity();
    grupo.controls[revalidarCon].valueChanges.subscribe(() =>
      dependiente.updateValueAndValidity({ onlySelf: true }),
    );
  }
  return grupo;
}
