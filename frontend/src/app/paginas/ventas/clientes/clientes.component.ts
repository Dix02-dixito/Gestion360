import {
  Component,
  ChangeDetectionStrategy,
  inject,
  TemplateRef,
  viewChild,
  computed,
  effect,
  untracked,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { map, of } from 'rxjs';
import { ClienteDto } from '@app/nucleo/api/model/clienteDto';
import { ClientesService } from '@app/nucleo/api/api/clientes.service';
import { ConfiguracionClientes } from '@app/nucleo/servicios/configuracion-clientes';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { Celda } from '@app/compartido/modelos/columna-tabla';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { PersonaComponent } from '@app/compartido/componentes/persona/persona.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
@Component({
  selector: 'g-clientes',
  imports: [PaginaMantenimientoComponent, PersonaComponent, EstadoConsultaComponent],
  templateUrl: './clientes.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ClientesComponent {
  private readonly configuracion = inject(ConfiguracionClientes);
  private readonly ruta = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ClientesService);
  private readonly plantilla = viewChild<TemplateRef<Celda<ClienteDto>>>('cliente');
  readonly config = computed(() => this.configuracion.crear(this.plantilla()));
  private readonly pagina = viewChild<PaginaMantenimientoComponent<ClienteDto>>('pagina');
  private readonly id = toSignal(this.ruta.paramMap.pipe(map((p) => p.get('id'))), {
    requireSync: true,
  });
  readonly consulta = consultaReactiva(this.id, (id) =>
    id ? this.api.clientesObtener({ id }) : of(null),
  );
  constructor() {
    effect(() => {
      const c = this.consulta.datos(),
        pagina = this.pagina();
      if (c && pagina)
        untracked(() => {
          void pagina.abrir(c, false).then(() => {
            if (this.router.url === '/negocio/clientes/' + c.id)
              void this.router.navigateByUrl('/negocio/clientes', { replaceUrl: true });
          });
        });
    });
  }
}
