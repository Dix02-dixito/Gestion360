import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { LucideDynamicIcon, LucideCheck } from '@lucide/angular';
@Component({
  selector: 'g-pasos',
  templateUrl: './pasos.component.html',
  styleUrl: './pasos.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasosComponent {
  readonly nombres = input.required<readonly string[]>();
  readonly actual = input.required<number>();
  readonly listo = LucideCheck;
}
