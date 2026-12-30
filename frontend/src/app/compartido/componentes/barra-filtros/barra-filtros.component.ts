import { Component, ChangeDetectionStrategy, input, output, effect } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime } from 'rxjs';
import { LucideDynamicIcon, LucideSearch, LucideX } from '@lucide/angular';
import { FiltroTabla } from '../../modelos/filtro-tabla';
import { BotonIconoComponent } from '../boton-icono/boton-icono.component';
@Component({
  selector: 'g-barra-filtros',
  templateUrl: './barra-filtros.component.html',
  styleUrl: './barra-filtros.component.scss',
  imports: [LucideDynamicIcon, ReactiveFormsModule, BotonIconoComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BarraFiltrosComponent {
  readonly filtros = input<readonly FiltroTabla[]>([]);
  readonly seleccion = input.required<Readonly<Record<string, string>>>();
  readonly texto = input('');
  readonly ejemplo = input('Buscar…');
  readonly activo = input(false);
  readonly buscar = output<string>();
  readonly filtrar = output<{ clave: string; valor: string }>();
  readonly limpiar = output<void>();
  readonly lupa = LucideSearch;
  readonly cerrar = LucideX;
  readonly control = new FormControl('', { nonNullable: true });
  constructor() {
    effect(() => {
      const texto = this.texto();
      if (texto !== this.control.value.trim()) this.control.setValue(texto);
    });
    this.control.valueChanges.pipe(debounceTime(300), takeUntilDestroyed()).subscribe((texto) => {
      if (texto.trim() !== this.texto()) this.buscar.emit(texto.trim());
    });
  }
  reiniciar() {
    this.control.reset();
    this.limpiar.emit();
  }
}
