export interface OpcionSelect<V extends string = string> {
  valor: V;
  etiqueta: string;
  deshabilitada?: boolean;
}
export type Tono = 'acento' | 'ok' | 'aviso' | 'peligro';
