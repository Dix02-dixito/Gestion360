import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { origenApi } from '@entornos/environment';
import { provideApi } from '@app/nucleo/api/provide-api';
import { interceptorErrores } from '@app/nucleo/autenticacion/interceptor-errores';
import { RecuperarContrasenaComponent } from './recuperar-contrasena.component';

describe('Recuperación de contraseña', () => {
  it('valida cada paso, permite reenviar y envía el token devuelto por el servidor', () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([interceptorErrores])),
        provideHttpClientTesting(),
        provideApi({ basePath: origenApi }),
      ],
    });
    const pantalla = TestBed.createComponent(RecuperarContrasenaComponent);
    const contenedor: HTMLElement = pantalla.nativeElement;
    const http = TestBed.inject(HttpTestingController);
    const url = origenApi + '/api/v1/auth/';
    const enviar = (texto: string) => {
      const campo = contenedor.querySelector('input')!;
      campo.value = texto;
      campo.dispatchEvent(new Event('input'));
      contenedor.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
      pantalla.detectChanges();
    };
    pantalla.detectChanges();
    const correo = 'prueba@example.com';
    enviar(correo);
    http.expectOne(url + 'forgot-password').flush(null, { status: 202, statusText: 'Accepted' });
    pantalla.detectChanges();
    expect(contenedor.querySelector('input')?.id).toBe('codigo');
    enviar('123');
    http.expectNone(url + 'verify-code');
    contenedor.querySelector<HTMLButtonElement>('.reenviar')!.click();
    http.expectOne(url + 'forgot-password').flush(null, { status: 202, statusText: 'Accepted' });
    pantalla.detectChanges();
    enviar('001234');
    const verificacion = http.expectOne(url + 'verify-code');
    expect(verificacion.request.body).toEqual({ correo, codigo: '001234' });
    verificacion.flush({
      tokenRestablecimiento: 'un-uso',
      expiraEn: new Date(Date.now() + 600000).toISOString(),
    });
    pantalla.detectChanges();
    enviar('abcdefgh');
    http.expectNone(url + 'reset-password');
    enviar('abcd1234');
    const guardar = http.expectOne(url + 'reset-password');
    expect(guardar.request.body).toEqual({
      correo,
      tokenRestablecimiento: 'un-uso',
      nuevaPassword: 'abcd1234',
    });
    guardar.flush(null, { status: 204, statusText: 'No Content' });
    pantalla.detectChanges();
    expect(contenedor.textContent).toContain('Contraseña actualizada');
    http.verify();
  });
});
