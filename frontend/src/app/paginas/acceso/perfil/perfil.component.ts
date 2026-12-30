import {
  Component,
  ChangeDetectionStrategy,
  computed,
  inject,
  signal,
  viewChild,
  effect,
} from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideSave, LucideShieldCheck, LucideArrowRight } from '@lucide/angular';
import { PerfilService } from '@app/nucleo/api/api/perfil.service';
import { PerfilDto } from '@app/nucleo/api/model/perfilDto';
import { EstadoPerfil } from '@app/nucleo/estado/estado-perfil';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { Accion } from '@app/nucleo/utilidades/accion';
import { contrasena } from '@app/nucleo/utilidades/validadores';
import { DatosPerfilComponent } from '../datos-perfil/datos-perfil.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { SubidaImagenComponent } from '@app/compartido/componentes/subida-imagen/subida-imagen.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { PestanasComponent } from '@app/compartido/componentes/pestanas/pestanas.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
const perfil: Campo[] = [
  { clave: 'nombre', etiqueta: 'Nombre completo', maximoCaracteres: 240, obligatorio: true },
  {
    clave: 'correo',
    etiqueta: 'Correo electrónico',
    tipo: 'correo',
    obligatorio: true,
    maximoCaracteres: 254,
    ancho: 'mitad',
  },
  { clave: 'telefono', etiqueta: 'Teléfono', tipo: 'telefono', maximoCaracteres: 30, ancho: 'mitad' },
  {
    clave: 'passwordActual',
    etiqueta: 'Contraseña actual',
    tipo: 'password',
    maximoCaracteres: 128,
    ayuda: 'Solo es necesaria si cambias tu correo electrónico.',
  },
];
const seguridad: Campo[] = [
  {
    clave: 'passwordActual',
    etiqueta: 'Contraseña actual',
    tipo: 'password',
    obligatorio: true,
    maximoCaracteres: 128,
  },
  {
    clave: 'nuevaPassword',
    etiqueta: 'Nueva contraseña',
    tipo: 'password',
    obligatorio: true,
    maximoCaracteres: 128,
    validadores: [contrasena],
    ayuda: 'Usa al menos 8 caracteres con letras y números.',
  },
  {
    clave: 'confirmacion',
    etiqueta: 'Confirmar nueva contraseña',
    tipo: 'password',
    obligatorio: true,
    maximoCaracteres: 128,
  },
];
const preferencias: Campo[] = [
  {
    clave: 'espacioInicial',
    etiqueta: 'Espacio al iniciar sesión',
    tipo: 'selector',
    opciones: [
      { valor: 'Negocio', etiqueta: 'Mi negocio' },
      { valor: 'Personal', etiqueta: 'Mi día a día' },
    ],
    obligatorio: true,
  },
  {
    clave: 'idioma',
    etiqueta: 'Idioma',
    tipo: 'selector',
    obligatorio: true,
    opciones: [
      { valor: 'es-PE', etiqueta: 'Español (Perú)' },
      { valor: 'es', etiqueta: 'Español' },
    ],
    ancho: 'mitad',
  },
  {
    clave: 'zonaHoraria',
    etiqueta: 'Zona horaria',
    tipo: 'selector',
    obligatorio: true,
    opciones: Array.from(new Set(['America/Lima', 'UTC', ...Intl.supportedValuesOf('timeZone')])).map(
      (valor) => ({ valor, etiqueta: valor.replaceAll('_', ' ') }),
    ),
    ancho: 'mitad',
  },
  {
    clave: 'notificaciones',
    etiqueta: 'Recibir notificaciones',
    ayuda: 'Personaliza los tipos de aviso desde Notificaciones.',
    tipo: 'interruptor',
  },
];
const pestañas = [
  {
    valor: 'perfil',
    etiqueta: 'Perfil',
    titulo: 'Información personal',
    texto: 'Actualiza tus datos de contacto.',
  },
  {
    valor: 'seguridad',
    etiqueta: 'Seguridad',
    titulo: 'Cambiar contraseña',
    texto: 'Al guardar tendrás que iniciar sesión de nuevo.',
  },
  {
    valor: 'preferencias',
    etiqueta: 'Preferencias',
    titulo: 'Preferencias de la cuenta',
    texto: 'Elige cómo quieres empezar cada sesión.',
  },
  {
    valor: 'datos',
    etiqueta: 'Datos',
    titulo: 'Gestión de datos',
    texto: 'Descarga tu información o importa productos desde Excel.',
  },
] as const;
type Seccion = (typeof pestañas)[number]['valor'];

@Component({
  selector: 'g-perfil',
  templateUrl: './perfil.component.html',
  styleUrl: './perfil.component.scss',
  imports: [
    LucideDynamicIcon,
    RouterLink,
    ReactiveFormsModule,
    BotonComponent,
    TarjetaComponent,
    EncabezadoPaginaComponent,
    SubidaImagenComponent,
    FormularioDinamicoComponent,
    PestanasComponent,
    EstadoConsultaComponent,
    DatosPerfilComponent,
    AlertaComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PerfilComponent {
  readonly estado = inject(EstadoPerfil);
  private readonly api = inject(PerfilService);
  private readonly acceso = inject(ServicioAutenticacion);
  private readonly subida = viewChild(SubidaImagenComponent);
  readonly iconos = { guardar: LucideSave, rol: LucideShieldCheck, flecha: LucideArrowRight };
  readonly opciones = pestañas;
  readonly seccion = signal<Seccion>('perfil');
  readonly pestana = computed(() => pestañas.find((t) => t.valor === this.seccion()) ?? pestañas[0]);
  readonly accion = new Accion();
  readonly datos = crearFormulario(perfil);
  readonly claves = crearFormulario(seguridad);
  readonly ajustes = crearFormulario(preferencias);
  readonly formulario = computed(() =>
    this.seccion() === 'preferencias'
      ? this.ajustes
      : this.seccion() === 'seguridad'
        ? this.claves
        : this.datos,
  );
  readonly campos = computed(() =>
    this.seccion() === 'preferencias'
      ? preferencias
      : this.seccion() === 'seguridad'
        ? seguridad
        : perfil,
  );
  readonly ocupado = computed(
    () => this.estado.cargando() || !!this.subida()?.ocupado() || this.accion.ocupada(),
  );
  constructor() {
    effect(() => {
      const p = this.estado.datos();
      if (p) this.llenar(p);
    });
  }
  private llenar(p: PerfilDto) {
    if (!this.datos.dirty)
      this.datos.reset({
        nombre: p.nombre,
        correo: p.correo,
        telefono: p.telefono ?? '',
        passwordActual: '',
      });
    if (!this.ajustes.dirty)
      this.ajustes.reset({ ...p.preferencias, espacioInicial: p.preferencias.espacioInicial ?? '' });
  }
  cambiar(seccion: Seccion) {
    if (this.accion.ocupada() || seccion === this.seccion()) return;
    this.accion.limpiar();
    this.claves.reset();
    this.datos.controls['passwordActual'].reset('');
    this.seccion.set(seccion);
  }
  recargar() {
    this.datos.markAsPristine();
    this.ajustes.markAsPristine();
    this.accion.limpiar();
    this.estado.recargar();
  }
  guardar() {
    const p = this.estado.datos();
    if (!p || this.ocupado()) return;
    const form = this.formulario();
    const v = form.getRawValue();
    const opciones = { context: contextoFormulario(form) };
    form.markAllAsTouched();
    if (this.seccion() === 'seguridad') {
      const confirmar = this.claves.controls['confirmacion'];
      confirmar.updateValueAndValidity();
      if (confirmar.value && confirmar.value !== v['nuevaPassword'])
        confirmar.setErrors({ distintas: true });
    }
    if (form.invalid) return;
    if (this.seccion() === 'perfil') {
      const editarPerfil = {
        nombre: String(v['nombre']).trim(),
        correo: String(v['correo']).trim(),
        telefono: String(v['telefono'] ?? '').trim() || null,
        passwordActual: String(v['passwordActual'] ?? '') || null,
        rowVersion: p.rowVersion,
      };
      this.accion.ejecutar(
        this.api.perfilActualizar({ editarPerfil }, 'body', false, opciones),
        (actualizado) => {
          form.markAsPristine();
          this.estado.datos.set(actualizado);
        },
        'Perfil actualizado.',
      );
    } else if (this.seccion() === 'seguridad') {
      const cambiarPassword = {
        passwordActual: String(v['passwordActual']),
        nuevaPassword: String(v['nuevaPassword']),
      };
      this.accion.ejecutar(
        this.api.perfilPassword({ cambiarPassword }, 'body', false, opciones),
        () => {
          this.claves.reset();
          this.acceso.salir();
        },
        'Contraseña actualizada. Inicia sesión de nuevo.',
      );
    } else if (this.seccion() === 'preferencias') {
      this.accion.ejecutar(
        this.api.perfilPreferencias(
          {
            editarPreferencias: {
              espacioInicial: v['espacioInicial'] === 'Personal' ? 'Personal' : 'Negocio',
              idioma: String(v['idioma']),
              zonaHoraria: String(v['zonaHoraria']),
              notificaciones: !!v['notificaciones'],
              rowVersion: p.preferencias.rowVersion,
            },
          },
          'body',
          false,
          opciones,
        ),
        (ajustes) => {
          form.markAsPristine();
          this.estado.datos.set({ ...p, preferencias: ajustes });
        },
        'Preferencias guardadas.',
      );
    }
  }
}
