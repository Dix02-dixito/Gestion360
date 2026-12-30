import { NgComponentOutlet } from '@angular/common';
import { Component, ChangeDetectionStrategy, computed, inject, DestroyRef, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { LucidePencil } from '@lucide/angular';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { contextoFormulario, mensajeError } from '@app/nucleo/autenticacion/interceptor-errores';
import { PanelLateralComponent } from '../panel-lateral/panel-lateral.component';
import { FormularioDinamicoComponent } from '../formulario-dinamico/formulario-dinamico.component';
import { BotonComponent } from '../boton/boton.component';
import { ListaDetalleComponent } from '../lista-detalle/lista-detalle.component';
import { AperturaRegistro, Registro, estaArchivado } from '../../modelos/mantenimiento';
import { crearFormulario, Valores } from '../../modelos/campo';
import { valorCelda } from '../../modelos/valor-celda';
@Component({
  selector: 'g-panel-registro',
  templateUrl: './panel-registro.component.html',
  styleUrl: './panel-registro.component.scss',
  imports: [
    NgComponentOutlet,
    ReactiveFormsModule,
    PanelLateralComponent,
    FormularioDinamicoComponent,
    BotonComponent,
    ListaDetalleComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PanelRegistroComponent<T extends Registro> {
  readonly capa = inyectarCapa<AperturaRegistro<T>, T>();
  private readonly destruir = inject(DestroyRef);
  readonly config = this.capa.datos.configuracion;
  readonly fila = this.capa.datos.fila;
  readonly edicion = signal(this.capa.datos.editar);
  readonly archivado = !!this.fila && estaArchivado(this.config, this.fila);
  readonly icono = LucidePencil;
  readonly error = signal('');
  readonly enviado = signal(false);
  readonly titulo = computed(() =>
    !this.fila
      ? (this.config.nuevo ?? 'Nuevo registro')
      : this.edicion()
        ? (this.config.editar ?? 'Editar ' + this.config.singular)
        : this.config.nombre(this.fila),
  );
  readonly detalle = this.fila ? this.detallar(this.fila) : [];
  readonly formulario = crearFormulario(this.config.campos, this.fila ? this.iniciales(this.fila) : {});
  private detallar(fila: T) {
    return (
      this.config.detalle?.(fila) ??
      this.config.columnas.map((col) => ({ etiqueta: col.titulo, valor: valorCelda(fila, col) }))
    );
  }
  private iniciales(fila: T): Valores {
    if (this.config.valores) return this.config.valores(fila);
    const valores: Valores = {};
    for (const campo of this.config.campos) {
      const valor: unknown = Reflect.get(fila, campo.clave);
      if (
        typeof valor === 'boolean' ||
        typeof valor === 'number' ||
        typeof valor === 'string' ||
        valor === null
      )
        valores[campo.clave] = valor;
    }
    return valores;
  }
  async guardar() {
    this.enviado.set(true);
    this.formulario.markAllAsTouched();
    if (!this.formulario.valid || this.archivado || this.capa.ocupada()) return;
    this.error.set('');
    this.capa.ocupada.set(true);
    try {
      const nuevo = await firstValueFrom(
        this.config
          .guardar(this.formulario.getRawValue(), this.fila, contextoFormulario(this.formulario))
          .pipe(takeUntilDestroyed(this.destruir)),
      );
      this.capa.cerrar(nuevo);
    } catch (error) {
      this.error.set(mensajeError(error));
    } finally {
      this.capa.ocupada.set(false);
    }
  }
}
