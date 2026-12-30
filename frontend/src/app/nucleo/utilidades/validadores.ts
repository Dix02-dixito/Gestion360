import { ValidatorFn, Validators } from '@angular/forms';
export const ruc: ValidatorFn = (control) => {
  const valor = String(control.value ?? '').trim();
  return !valor || /^[0-9]{11}$/.test(valor) ? null : { ruc: true };
};
export const contrasena: ValidatorFn = (control) => {
  const valor = String(control.value ?? '');
  return !valor || (valor.length >= 8 && /\p{L}/u.test(valor) && /\d/.test(valor))
    ? null
    : { contrasena: true };
};
export const montoMaximo =
  (limite: () => number): ValidatorFn =>
  (control) =>
    Validators.max(limite())(control);

export const entero: ValidatorFn = (c) =>
  c.value == null || Number.isInteger(c.value) ? null : { entero: true };
