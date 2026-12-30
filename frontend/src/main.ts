import { bootstrapApplication } from '@angular/platform-browser';
import { configuracion } from './app/app.config';
import { RaizComponent } from './app/raiz.component';
bootstrapApplication(RaizComponent, configuracion).catch((error: unknown) => console.error(error));
