import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import {
  LucideMouse,
  LucideShirt,
  LucideHeadphones,
  LucideHand,
  LucideGamepad2,
  LucideRectangleHorizontal,
  LucidePackage,
  LucideKeyboard,
  LucideDynamicIcon,
} from '@lucide/angular';
import { imagenPrivada } from '@app/nucleo/estado/estado-perfil';
@Component({
  selector: 'g-miniatura-producto',
  templateUrl: './miniatura-producto.component.html',
  styleUrl: './miniatura-producto.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MiniaturaProductoComponent {
  readonly archivo = input<string | null>();
  readonly nombre = input.required<string>();
  readonly imagen = imagenPrivada(this.archivo);
  readonly icono = computed(() => {
    const texto = this.nombre().toLowerCase();
    if (/polo|polera|camiseta/.test(texto)) return LucideShirt;
    if (/teclado|ajazz|68 he/.test(texto)) return LucideKeyboard;
    if (/mousepad|alfombrilla/.test(texto)) return LucideRectangleHorizontal;
    if (/grips? /.test(texto)) return LucideHand;
    if (/auricular|aud[ií]fono|cloud ii/.test(texto)) return LucideHeadphones;
    if (/gamepad|8bitdo|control/.test(texto)) return LucideGamepad2;
    if (/mouse|phantom|superlight|shark/.test(texto)) return LucideMouse;
    return LucidePackage;
  });
}
