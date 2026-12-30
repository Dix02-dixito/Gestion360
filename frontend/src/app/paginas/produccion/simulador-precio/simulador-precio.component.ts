import { ChangeDetectionStrategy, Component, computed, effect, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { LucideDownload } from '@lucide/angular';
import { of, switchMap, timer } from 'rxjs';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { CampoFormularioComponent } from '@app/compartido/componentes/campo-formulario/campo-formulario.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { RecetasService } from '@app/nucleo/api/api/recetas.service';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { importeValido } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-simulador-precio',
  imports: [
    TarjetaComponent,
    BotonIconoComponent,
    CampoFormularioComponent,
    ElementoListaComponent,
    EstadoConsultaComponent,
    ReactiveFormsModule,
  ],
  templateUrl: './simulador-precio.component.html',
  styleUrl: './simulador-precio.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SimuladorPrecioComponent {
  readonly recetaId = input.required<string>();
  readonly inicial = input.required<number>();
  private readonly api = inject(RecetasService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly control = new FormControl<number | null>(null, [
    Validators.required,
    Validators.min(0.01),
    importeValido,
  ]);
  private readonly valor = toSignal(this.control.valueChanges);
  readonly precio = computed(() => {
    const n = this.valor();
    return n && this.control.valid ? n : null;
  });
  readonly dinero = moneda;
  readonly porcentaje = porcentaje;
  readonly descargar = LucideDownload;
  readonly consulta = consultaReactiva(
    () => ({ id: this.recetaId(), precio: this.precio() }),
    ({ id, precio }) =>
      precio === null
        ? of(null)
        : timer(240).pipe(switchMap(() => this.api.recetasSimularPrecio({ id, precio }))),
  );
  constructor() {
    effect(() => {
      this.recetaId();
      this.control.reset(this.inicial());
    });
  }
  exportar() {
    const precio = this.precio(),
      id = this.recetaId();
    if (precio)
      void this.exportacion.abrir({
        titulo: 'Simulación de precio',
        descargar: (formato) =>
          this.informes.exportacionesRecetasSimularPrecio({ id, precio, formato }, 'response'),
      });
  }
}
