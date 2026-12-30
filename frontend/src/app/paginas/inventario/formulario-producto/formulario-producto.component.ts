import { ChangeDetectionStrategy, Component, computed, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toSignal, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { forkJoin, of, map, tap } from 'rxjs';
import { LucideSave } from '@lucide/angular';
import { ProductosService } from '@app/nucleo/api/api/productos.service';
import { NegocioService } from '@app/nucleo/api/api/negocio.service';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { crearFormulario } from '@app/compartido/modelos/campo';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { Accion } from '@app/nucleo/utilidades/accion';
import { rentabilidad } from '@app/nucleo/utilidades/inventario';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';
import { datosProducto, identidad, precios, existencias } from './campos-producto';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { SubidaImagenComponent } from '@app/compartido/componentes/subida-imagen/subida-imagen.component';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
@Component({
  selector: 'g-formulario-producto',
  imports: [
    RouterLink,
    ReactiveFormsModule,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    FormularioDinamicoComponent,
    EstadoConsultaComponent,
    BotonComponent,
    AlertaComponent,
    SubidaImagenComponent,
    BarraProgresoComponent,
  ],
  templateUrl: './formulario-producto.component.html',
  styleUrl: './formulario-producto.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormularioProductoComponent {
  private readonly api = inject(ProductosService);
  private readonly negocio = inject(NegocioService);
  private readonly inventario = inject(ServicioInventario);
  private readonly router = inject(Router);
  readonly id = toSignal(inject(ActivatedRoute).paramMap.pipe(map((m) => m.get('id'))), {
    requireSync: true,
  });
  readonly accion = new Accion();
  readonly icono = LucideSave;
  readonly imagen = viewChild(SubidaImagenComponent);
  readonly guardado = signal('');
  readonly precios = precios;
  readonly stock = existencias(!!this.id());
  readonly formulario = crearFormulario([...identidad([], []), ...precios, ...this.stock]);
  readonly consulta = consultaReactiva(this.id, (id) =>
    forkJoin({
      categorias: this.inventario.categorias(true),
      proveedores: this.inventario.proveedores(),
      original: id
        ? this.api.productosObtener({ id, pageSize: 1 }).pipe(map((f) => f.producto))
        : of(undefined),
      minimo: id ? of(0) : this.negocio.negocioObtener().pipe(map((n) => n.stockMinimoPorDefecto)),
    }).pipe(
      tap(({ original: p, minimo, categorias, proveedores }) => {
        this.accion.limpiar();
        this.guardado.set('');
        this.formulario.reset({
          nombre: p?.nombre ?? '',
          sku: p?.sku ?? '',
          descripcion: p?.descripcion ?? '',
          ubicacion: p?.ubicacion ?? '',
          categoriaId: categorias.find((c) => c.id === p?.categoriaId)?.id ?? '',
          proveedorId: proveedores.find((c) => c.id === p?.proveedorId)?.id ?? '',
          costo: p?.costo ?? null,
          precio: p?.precio ?? null,
          stockMinimo: p?.stockMinimo ?? minimo,
          stockInicial: p?.stockInicial ?? 0,
          estado: p?.estado ?? 'Activo',
        });
      }),
      map(({ categorias, proveedores, original }) => ({
        original,
        campos: identidad(categorias, proveedores),
        hayCategorias: categorias.length > 0,
        proveedorInactivo:
          !!original?.proveedorId && !proveedores.some((p) => p.id === original.proveedorId),
      })),
    ),
  );
  private readonly valores = toSignal(this.formulario.valueChanges);
  readonly beneficio = computed(() => {
    const v = this.valores();
    if (v?.['precio'] == null || v['costo'] == null) return null;
    const r = rentabilidad(Number(v['costo']), Number(v['precio']));
    return { ...r, importe: moneda(r.ganancia), porcentaje: porcentaje(r.margen) };
  });
  constructor() {
    const c = this.formulario.controls;
    c['costo'].valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => c['precio'].updateValueAndValidity({ onlySelf: true }));
  }
  guardar() {
    const datos = this.consulta.datos();
    if (!datos || this.accion.ocupada() || this.imagen()?.ocupado()) return;
    if (this.guardado()) {
      this.subirOVer();
      return;
    }
    this.formulario.markAllAsTouched();
    if (this.formulario.invalid || this.accion.conflicto()) return;
    const original = datos.original;
    const datosGuardados = datosProducto(this.formulario.getRawValue(), original);
    const opciones = { context: contextoFormulario(this.formulario) };
    const peticion = original
      ? this.api.productosActualizar(
          { id: original.id, datosProducto: datosGuardados },
          'body',
          false,
          opciones,
        )
      : this.api.productosCrear({ datosProducto: datosGuardados }, 'body', false, opciones);
    this.accion.ejecutar(
      peticion,
      (p) => {
        this.guardado.set(p.id);
        this.subirOVer();
      },
      original ? 'Producto actualizado.' : 'Producto registrado.',
    );
  }
  private subirOVer() {
    const imagen = this.imagen();
    if (imagen?.archivo()) imagen.subir({ tipo: 'producto', id: this.guardado() });
    else this.ver();
  }
  ver() {
    void this.router.navigate(['/negocio/productos', this.guardado()]);
  }
}
