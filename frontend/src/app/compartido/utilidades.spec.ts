import { HttpHeaders, HttpResponse } from '@angular/common/http';
import { leerCsv, nombreArchivo, textoParaExcel } from '../nucleo/utilidades/archivos';
import { fechaCorta, moneda } from '../nucleo/utilidades/formatos';
import { construirGrafico } from '../nucleo/utilidades/graficos';
import { validarImagen } from '../nucleo/servicios/servicio-imagenes';
import { crearFormulario } from './modelos/campo';
import { diasMes } from './modelos/calendario';

describe('Archivos y portapapeles', () => {
  it('preserva las comillas, comas, espacios y saltos de línea del CSV de la API', () => {
    const csv = '\ufeffNombre,Nota,Saldo\r\n"Rivera, Jesús","Dijo ""hola""\ny salió",12.5\r\nSol, ,\r\n';
    expect(leerCsv(csv)).toEqual([
      ['Nombre', 'Nota', 'Saldo'],
      ['Rivera, Jesús', 'Dijo "hola"\ny salió', '12.5'],
      ['Sol', ' ', ''],
    ]);
  });
  it('evita fórmulas y celdas extra sin alterar importes negativos al pegar en Excel', () => {
    expect(
      textoParaExcel([
        ['=1+2', ' @otro', '-12.50'],
        ['a\nb\tc', '+CMD()', '-20,12'],
      ]),
    ).toBe("'=1+2\t' @otro\t-12.50\r\na b c\t'+CMD()\t-20,12");
  });
  it('prefiere el nombre UTF-8 de Content-Disposition y descarta directorios', () => {
    const headers = new HttpHeaders({
      'Content-Disposition':
        "attachment; filename=datos.xlsx; filename*=UTF-8''..%2FGesti%C3%B3n%20Per%C3%BA.xlsx",
    });
    expect(nombreArchivo(new HttpResponse<Blob>({ headers }), 'informe.xlsx')).toBe('Gestión Perú.xlsx');
  });
  it('usa el nombre de reserva si la cabecera es inválida', () => {
    const headers = new HttpHeaders({ 'Content-Disposition': "attachment; filename*=utf-8''%ZZ" });
    expect(nombreArchivo(new HttpResponse<Blob>({ headers }), 'ventas.pdf')).toBe('ventas.pdf');
  });
  it('rechaza un archivo demasiado grande o de tipo no permitido antes de enviarlo', async () => {
    const grande = new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'foto.jpg', { type: 'image/jpeg' });
    expect(await validarImagen(grande)).toContain('5 MB');
    expect(await validarImagen(new File(['texto'], 'imagen.svg', { type: 'image/svg+xml' }))).toContain(
      'PNG',
    );
  });
});
describe('Campos, fechas y gráficos', () => {
  it('valida campos vacíos, correo y límites sin eliminar valores cero', () => {
    const grupo = crearFormulario(
      [
        { clave: 'nombre', etiqueta: 'Nombre', obligatorio: true },
        { clave: 'correo', etiqueta: 'Correo', tipo: 'correo' },
        { clave: 'cantidad', etiqueta: 'Cantidad', tipo: 'numero', min: 0, max: 5, inicial: 3 },
      ],
      { cantidad: 0 },
    );
    expect(grupo.getRawValue()['cantidad']).toBe(0);
    grupo.patchValue({ nombre: '  ', correo: 'sin-arroba', cantidad: 6 });
    expect(grupo.controls['nombre'].invalid).toBe(true);
    expect(grupo.controls['correo'].hasError('email')).toBe(true);
    expect(grupo.controls['cantidad'].hasError('max')).toBe(true);
    grupo.patchValue({ nombre: 'Jesús', correo: 'contacto@example.com', cantidad: 5 });
    expect(grupo.valid).toBe(true);
  });
  it('mantiene la fecha civil y convierte las horas UTC a Lima', () => {
    expect(fechaCorta('2026-01-01')).toBe(fechaCorta('2026-01-01T05:00:00Z'));
    expect(fechaCorta('2026-01-01T04:59:00Z')).toBe(fechaCorta('2025-12-31'));
    expect(moneda(1234.5)).toBe('S/ 1,234.50');
  });
  it('ubica los eventos al final de febrero bisiesto en semanas que empiezan el lunes', () => {
    const dias = diasMes(
      { anio: 2024, mes: 2 },
      ['2024-02-29', '2024-03-01T04:59:59Z', '2024-02-29', '2024-03-01T05:00:00Z'].map((fecha, i) => ({
        id: String(i),
        titulo: 'Pago',
        tipo: 'pago',
        fecha,
      })),
    );
    expect(dias[0].fecha).toBe('2024-01-29');
    expect(dias.filter((d) => d.actual)).toHaveLength(29);
    const ultimo = dias.find((d) => d.fecha === '2024-02-29');
    expect(ultimo?.eventos.map((e) => e.id)).toEqual(['0', '1']);
    expect(ultimo?.mas).toBe(1);
  });
  it('combina barras y línea usando la paleta personal y reduce el movimiento', () => {
    const grafico = construirGrafico(
      {
        tipo: 'combinado',
        etiquetas: ['Ene'],
        series: [
          { nombre: 'Ingresé', valores: [500] },
          { nombre: 'Gasté', valores: [400] },
        ],
      },
      'personal',
      true,
    );
    expect(grafico.datos.datasets.map((d) => d.type)).toEqual(['bar', 'line']);
    expect(grafico.datos.datasets[0].backgroundColor).toBe('#554294');
    expect(grafico.opciones.animation).toEqual({ duration: 0 });
    expect(grafico.opciones.plugins?.legend?.display).toBe(true);
  });
  it('usa la interacción más cercana en la dona y muestra su leyenda aun con una serie', () => {
    const grafico = construirGrafico(
      { tipo: 'dona', etiquetas: ['Ropa'], series: [{ nombre: 'Ventas', valores: [200] }] },
      'negocio',
      false,
    );
    expect(grafico.tipo).toBe('doughnut');
    expect(grafico.opciones.interaction?.mode).toBe('nearest');
    expect(grafico.opciones.animation).toEqual({ duration: 600 });
    expect(grafico.opciones.plugins?.legend?.display).toBe(true);
  });
});
