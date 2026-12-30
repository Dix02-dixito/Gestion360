const soles = new Intl.NumberFormat('es-PE', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const decimal = new Intl.NumberFormat('es-ES', { maximumFractionDigits: 1 });
export const moneda = (valor: number) => 'S/ ' + soles.format(valor);
export const porcentaje = (valor: number) => decimal.format(valor) + ' %';
export const fechaCorta = (valor: string) =>
  new Date(valor.length === 10 ? valor + 'T12:00:00Z' : valor).toLocaleDateString('es-PE', {
    timeZone: 'America/Lima',
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
export const iniciales = (nombre: string) =>
  nombre
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((p) => p[0])
    .join('')
    .toUpperCase();
