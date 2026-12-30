import type { ChartData, ChartOptions, ChartDataset } from 'chart.js';
import type { EspacioActivo } from '../estado/estado-espacio';
import { moneda, porcentaje } from './formatos';

export const paletas = {
  negocio: ['#006D5F', '#554294', '#2E8C7E', '#A86A12', '#C2412D', '#2E6F9E', '#7A9A3A', '#8C7BC9'],
  personal: ['#554294', '#8C7BC9', '#006D5F', '#C2412D', '#A86A12', '#2E6F9E', '#B5A8E0', '#7A9A3A'],
};
export type Unidad = 'soles' | 'porcentaje' | 'numero';
export type TipoGrafico = 'linea' | 'barras' | 'horizontales' | 'dona' | 'burbuja' | 'combinado';
export interface Punto {
  color?: string;
  x: number;
  y: number;
  r: number;
  nombre: string;
}
export interface Serie {
  nombre: string;
  valores: number[];
  tipo?: 'linea' | 'barras';
  color?: string;
  relleno?: boolean;
}
export type ConfiguracionGrafico = (
  | { tipo: 'burbuja'; puntos: Punto[]; ejeX?: string; ejeY?: string }
  | { tipo: Exclude<TipoGrafico, 'burbuja'>; etiquetas: string[]; series: Serie[]; apilado?: boolean }
) & { unidad?: Unidad };
export type BaseGrafico = 'line' | 'bar' | 'doughnut' | 'bubble';

function formatear(valor: number, unidad: Unidad) {
  if (unidad === 'porcentaje') return porcentaje(valor);
  if (unidad === 'numero') return valor.toLocaleString('es-PE');
  return moneda(valor);
}
export function construirGrafico(c: ConfiguracionGrafico, espacio: EspacioActivo, reducir: boolean) {
  const colores = paletas[espacio];
  const horizontal = c.tipo === 'horizontales';
  const dona = c.tipo === 'dona';
  const burbuja = c.tipo === 'burbuja';
  const unidad = c.unidad ?? (burbuja ? 'porcentaje' : 'soles');
  const tipo: BaseGrafico = dona ? 'doughnut' : burbuja ? 'bubble' : c.tipo === 'linea' ? 'line' : 'bar';
  const datos: ChartData<BaseGrafico> = { datasets: [] };
  if (c.tipo === 'burbuja') {
    datos.datasets = [
      {
        type: 'bubble',
        data: c.puntos,
        backgroundColor: c.puntos.map((p, i) => (p.color ?? colores[i % colores.length]) + '99'),
        borderColor: c.puntos.map((p, i) => p.color ?? colores[i % colores.length]),
      },
    ];
  } else {
    datos.labels = c.etiquetas;
    datos.datasets = c.series.map((s, i): ChartDataset<BaseGrafico> => {
      const color = s.color ?? colores[i % colores.length];
      const base = { label: s.nombre, data: s.valores };
      if (dona)
        return {
          ...base,
          type: 'doughnut',
          backgroundColor: colores,
          borderColor: '#fff',
          borderWidth: 2,
        };
      if (tipo === 'line' || (c.tipo === 'combinado' && (s.tipo === 'linea' || (!s.tipo && i > 0)))) {
        return {
          ...base,
          type: 'line',
          order: 0,
          backgroundColor: color + '14',
          borderColor: color,
          borderWidth: 2.5,
          pointRadius: 4,
          pointBackgroundColor: '#fff',
          pointBorderColor: color,
          pointBorderWidth: 2.5,
          tension: 0.35,
          fill: s.relleno ?? tipo === 'line',
        };
      }
      return {
        ...base,
        type: 'bar',
        order: 1,
        backgroundColor: color,
        borderRadius: 6,
        maxBarThickness: horizontal ? 22 : 34,
      };
    });
  }
  const fuente = { family: 'Inter', size: 12 };
  const ticks = { font: fuente, color: '#6B7F86', maxRotation: 0 };
  const escala = {
    ...ticks,
    maxTicksLimit: 6,
    callback: (v: number | string) =>
      unidad === 'soles'
        ? 'S/ ' + (Math.abs(+v) >= 1000 ? +(+v / 1000).toFixed(1) + 'k' : v)
        : formatear(+v, unidad),
  };
  const apilado = 'apilado' in c && !!c.apilado;
  const opciones: ChartOptions<BaseGrafico> = {
    responsive: true,
    maintainAspectRatio: false,
    indexAxis: horizontal ? 'y' : 'x',
    animation: { duration: reducir ? 0 : 600 },
    interaction: {
      mode: dona || burbuja ? 'nearest' : 'index',
      intersect: false,
      axis: horizontal ? 'y' : burbuja || dona ? 'xy' : 'x',
    },
    ...(dona
      ? { cutout: '68%' }
      : {
          scales: {
            x: {
              border: { display: false },
              grid: { display: false },
              ticks: horizontal
                ? { ...escala, maxTicksLimit: 4, ...(unidad === 'numero' ? { precision: 0 } : {}) }
                : c.tipo === 'burbuja' && c.puntos.every((p) => Number.isInteger(p.x))
                  ? { ...ticks, precision: 0 }
                  : ticks,
              beginAtZero: true,
              stacked: apilado,
              title: { display: burbuja && !!c.ejeX, text: burbuja ? c.ejeX : '', font: fuente },
            },
            y: {
              border: { display: false },
              grid: { color: '#EEF2F5' },
              ticks: horizontal
                ? {
                    ...ticks,
                    callback: function (valor) {
                      const nombre = this.getLabelForValue(Number(valor));
                      const ctx = this.chart.ctx;
                      ctx.save();
                      ctx.font = '12px Inter';
                      const ancho = Math.min(152, this.chart.width * 0.41);
                      const lineas = [''];
                      for (const palabra of nombre.split(' ')) {
                        const i = lineas.length - 1;
                        const linea = (lineas[i] + ' ' + palabra).trim();
                        if (ctx.measureText(linea).width <= ancho) lineas[i] = linea;
                        else if (!i && lineas[i]) lineas.push(palabra);
                        else {
                          lineas[i] = linea;
                          break;
                        }
                      }
                      const resultado = lineas.map((l) => {
                        if (ctx.measureText(l).width <= ancho) return l;
                        while (l && ctx.measureText(l + '…').width > ancho) l = l.slice(0, -1);
                        return l + '…';
                      });
                      ctx.restore();
                      return resultado;
                    },
                  }
                : escala,
              beginAtZero: true,
              stacked: apilado,
              title: { display: burbuja && !!c.ejeY, text: burbuja ? c.ejeY : '', font: fuente },
            },
          },
        }),
    plugins: {
      legend: {
        display: dona || datos.datasets.length > 1,
        position: 'bottom',
        labels: { ...ticks, usePointStyle: true, boxWidth: 10, boxHeight: 10 },
      },
      tooltip: {
        backgroundColor: '#132F38',
        padding: 10,
        cornerRadius: 8,
        titleFont: { ...fuente, weight: 600 },
        bodyFont: fuente,
        callbacks: {
          label: (item) => {
            if (c.tipo === 'burbuja') {
              const punto = c.puntos[item.dataIndex];
              return punto.nombre + ' · ' + punto.x + ' · ' + formatear(punto.y, unidad);
            }
            const valor = c.series[item.datasetIndex].valores[item.dataIndex];
            return (dona ? item.label : item.dataset.label) + ' · ' + formatear(valor, unidad);
          },
        },
      },
    },
  };
  return { tipo, datos, opciones };
}
