export interface EventoCalendario {
  id: string;
  fecha: string;
  titulo: string;
  tipo: 'ingreso' | 'pago' | 'recordatorio';
}
export interface MesCalendario {
  anio: number;
  mes: number;
}
export function diaLima(fecha: Date) {
  return new Intl.DateTimeFormat('sv-SE', {
    timeZone: 'America/Lima',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(fecha);
}
export function mesActual(): MesCalendario {
  const [anio, mes] = diaLima(new Date()).split('-').map(Number);
  return { anio, mes };
}
export function diasMes({ anio, mes }: MesCalendario, eventos: readonly EventoCalendario[]) {
  const inicio = (new Date(Date.UTC(anio, mes - 1, 1)).getUTCDay() + 6) % 7;
  const longitud = new Date(Date.UTC(anio, mes, 0)).getUTCDate();
  const hoy = diaLima(new Date());
  const porDia = new Map<string, EventoCalendario[]>();
  for (const evento of eventos) {
    const clave = evento.fecha.length === 10 ? evento.fecha : diaLima(new Date(evento.fecha));
    const lista = porDia.get(clave) ?? [];
    lista.push(evento);
    porDia.set(clave, lista);
  }
  return Array.from({ length: Math.ceil((longitud + inicio) / 7) * 7 }, (_, i) => {
    const dia = new Date(Date.UTC(anio, mes - 1, i + 1 - inicio));
    const fecha = dia.toISOString().slice(0, 10);
    const actual = dia.getUTCMonth() === mes - 1;
    const lista = actual ? (porDia.get(fecha) ?? []) : [];
    const etiqueta =
      dia.toLocaleDateString('es-PE', { dateStyle: 'long', timeZone: 'UTC' }) +
      ', ' +
      lista.length +
      ' eventos';
    return {
      fecha,
      actual,
      hoy: fecha === hoy,
      numero: dia.getUTCDate(),
      eventos: lista.slice(0, 2),
      mas: Math.max(0, lista.length - 2),
      etiqueta,
    };
  });
}
