import { Component, ChangeDetectionStrategy, input, computed } from '@angular/core';

@Component({
  selector: 'g-insignia-estado',
  templateUrl: './insignia-estado.component.html',
  styleUrl: './insignia-estado.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InsigniaEstadoComponent {
  readonly estado = input.required<string>();
  private readonly tonos: Record<string, string> = {
    Activo: 'ok',
    Vigente: 'ok',
    Anulado: 'peligro',
    Reversion: 'aviso',
    Registrada: 'ok',
    Pagada: 'ok',
    Pagado: 'ok',
    Entregado: 'ok',
    Terminado: 'ok',
    Aprobada: 'ok',
    Completada: 'ok',
    Confirmado: 'ok',
    Normal: 'ok',
    Pendiente: 'aviso',
    Parcial: 'aviso',
    PorPagar: 'aviso',
    PorCobrar: 'aviso',
    StockBajo: 'aviso',
    EnPreparacion: 'personal',
    EnProceso: 'personal',
    EnRevision: 'personal',
    Listo: 'acento',
    Vencida: 'peligro',
    Anulada: 'peligro',
    Agotado: 'peligro',
    Rechazada: 'peligro',
    Cancelado: 'peligro',
  };
  readonly texto = computed(() =>
    this.estado()
      .replace(/([a-záéíóú])([A-Z])/g, '$1 $2')
      .toLocaleLowerCase('es-PE')
      .replace('preparacion', 'preparación')
      .replace('revision', 'revisión')
      .replace('reversion', 'reversión')
      .replace(/^./, (c) => c.toUpperCase()),
  );
  readonly tono = computed(
    () =>
      this.tonos[
        this.texto()
          .normalize('NFD')
          .replace(/\p{M}/gu, '')
          .replace(/ (\w)/g, (_, c: string) => c.toUpperCase())
      ] ?? 'apagado',
  );
}
