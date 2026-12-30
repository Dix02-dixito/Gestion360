import { HttpResponse } from '@angular/common/http';
export function nombreArchivo(respuesta: HttpResponse<Blob>, alternativo: string) {
  const cabecera = respuesta.headers.get('Content-Disposition') ?? '';
  const utf = /filename\*\s*=\s*utf-8'[^']*'([^;]+)/i.exec(cabecera)?.[1];
  const simple = /filename\s*=\s*(?:"([^"]+)"|([^;]+))/i.exec(cabecera);
  let nombre = simple?.[1] ?? simple?.[2] ?? alternativo;
  if (utf) {
    try {
      nombre = decodeURIComponent(utf.trim());
    } catch {
      nombre = alternativo;
    }
  }
  return (
    nombre
      .split(/[\\/]/)
      .pop()
      ?.replace(/[:*?"<>|]/g, '_')
      .trim() || alternativo
  );
}
export function guardarArchivo(respuesta: HttpResponse<Blob>, alternativo: string) {
  if (!respuesta.body?.size) throw new Error('El documento está vacío.');
  const enlace = document.createElement('a');
  const url = URL.createObjectURL(respuesta.body);
  enlace.href = url;
  enlace.download = nombreArchivo(respuesta, alternativo);
  document.body.append(enlace);
  enlace.click();
  enlace.remove();
  setTimeout(() => URL.revokeObjectURL(url), 30000);
}
// El servidor usa CSV UTF-8 con BOM, comillas duplicadas y saltos de línea dentro de celdas.
export function leerCsv(texto: string) {
  const filas: string[][] = [];
  let fila: string[] = [];
  let valor = '';
  let entreComillas = false;
  for (let i = texto.charCodeAt(0) === 0xfeff ? 1 : 0; i < texto.length; i++) {
    const c = texto[i];
    if (c === '"') {
      if (entreComillas && texto[i + 1] === '"') {
        valor += '"';
        i++;
      } else entreComillas = !entreComillas;
    } else if (entreComillas) valor += c;
    else if (c === ',') {
      fila.push(valor);
      valor = '';
    } else if (c === '\r' || c === '\n') {
      fila.push(valor);
      filas.push(fila);
      fila = [];
      valor = '';
      if (c === '\r' && texto[i + 1] === '\n') i++;
    } else valor += c;
  }
  if (valor || fila.length) {
    fila.push(valor);
    filas.push(fila);
  }
  return filas;
}
export function textoParaExcel(filas: string[][]) {
  return filas
    .map((fila) =>
      fila
        .map((celda) => {
          const valor = celda.replace(/[\t\r\n]+/g, ' ');
          return /^\s*[=+@-]/.test(valor) && !/^[-+]\d+(?:[.,]\d+)?$/.test(valor) ? "'" + valor : valor;
        })
        .join('\t'),
    )
    .join('\r\n');
}
