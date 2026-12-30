import { ValidatorFn, Validators } from '@angular/forms';
export const ruc = Validators.pattern(/^\d{11}$/);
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
