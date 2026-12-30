import { computed } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ResultadoLote } from '@app/nucleo/api/model/resultadoLote';
import { campoNumero } from '@app/nucleo/utilidades/abastecimiento';
import { Campo, crearFormulario } from './campo';

export class ResultadoProduccion {
  private readonly configuracion: Campo[] = [
    campoNumero('unidadesObtenidas', 'Unidades obtenidas', null, true),
    campoNumero('desperdicio', 'Unidades falladas', 0, true),
    {
      clave: 'motivo',
      etiqueta: 'Motivo',
      tipo: 'area',
      maximoCaracteres: 240,
      ejemplo: 'Describe la causa de las pérdidas…',
    },
  ];
  readonly formulario = crearFormulario(this.configuracion);
  private readonly valores = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue(),
  });
  readonly requiereMotivo = computed(
    () => this.valores()['unidadesObtenidas'] === 0 || Number(this.valores()['desperdicio']) > 0,
  );
  readonly campos = computed(() =>
    this.configuracion.map((c) =>
      c.clave === 'motivo' ? { ...c, obligatorio: this.requiereMotivo() } : c,
    ),
  );
  readonly obtenidas = computed(() => Number(this.valores()['unidadesObtenidas']));
  constructor(planificadas?: number) {
    if (planificadas) this.formulario.controls['unidadesObtenidas'].setValue(planificadas);
  }
  preparar(planificadas: number, rowVersion?: string): ResultadoLote | null {
    this.formulario.markAllAsTouched();
    const v = this.formulario.getRawValue();
    const motivo = String(v['motivo'] ?? '').trim(),
      desperdicio = Number(v['desperdicio']);
    const campos = this.formulario.controls;
    campos['desperdicio'].updateValueAndValidity();
    campos['motivo'].updateValueAndValidity();
    if (this.requiereMotivo() && !motivo) campos['motivo'].setErrors({ required: true });
    if (desperdicio > planificadas) campos['desperdicio'].setErrors({ max: { max: planificadas } });
    if (this.formulario.invalid || planificadas < 1) return null;
    return { unidadesObtenidas: this.obtenidas(), desperdicio, motivo: motivo || null, rowVersion };
  }
}
