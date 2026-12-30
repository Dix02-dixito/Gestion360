import { Injectable, inject } from '@angular/core';
import { ImagenesService } from '../api/api/imagenes.service';
import { PerfilService } from '../api/api/perfil.service';
import { NegocioService } from '../api/api/negocio.service';
import { ArchivosService } from '../api/api/archivos.service';
import { ImagenDto } from '../api/model/imagenDto';
export type DestinoImagen = { tipo: 'avatar' | 'logo' } | { tipo: 'producto'; id: string };
export async function validarImagen(archivo: File) {
  if (archivo.size > 5 * 1024 * 1024) return 'La imagen supera el límite de 5 MB.';
  if (!archivo.size || !['image/png', 'image/jpeg', 'image/webp'].includes(archivo.type))
    return 'Selecciona una imagen PNG, JPG o WebP.';
  try {
    const bytes = new Uint8Array(await archivo.slice(0, 12).arrayBuffer());
    const texto = String.fromCharCode(...bytes);
    const valido =
      archivo.type === 'image/png'
        ? texto.startsWith('\x89PNG\r\n\x1a\n')
        : archivo.type === 'image/jpeg'
          ? texto.startsWith('\xff\xd8\xff')
          : texto.startsWith('RIFF') && texto.slice(8) === 'WEBP';
    if (!valido) return 'El contenido del archivo no coincide con su formato.';
    const imagen = await createImageBitmap(archivo, { resizeWidth: 128 });
    imagen.close();
    return '';
  } catch {
    return 'La imagen está dañada o no se puede abrir.';
  }
}
@Injectable({ providedIn: 'root' })
export class ServicioImagenes {
  private readonly productos = inject(ImagenesService);
  private readonly perfil = inject(PerfilService);
  private readonly negocio = inject(NegocioService);
  private readonly archivos = inject(ArchivosService);
  subir(destino: DestinoImagen, archivo: File) {
    if (destino.tipo === 'producto')
      return this.productos.imagenesAgregar({ id: destino.id, archivo }, 'events', true);
    if (destino.tipo === 'logo') return this.negocio.negocioLogo({ archivo }, 'events', true);
    return this.perfil.perfilAvatar({ archivo }, 'events', true);
  }
  miniatura(imagen: ImagenDto) {
    return this.archivos.archivosDescargar({
      id: (imagen.miniatura ?? imagen.mediana ?? imagen.original).id,
    });
  }
}
