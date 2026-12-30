import { OverlayContainer } from '@angular/cdk/overlay';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { origenApi } from '@entornos/environment';
import { provideApi } from '../nucleo/api/provide-api';
import { ServicioModal } from '../nucleo/servicios/servicio-modal';
import { ModalOperacionComponent } from './componentes/modal-operacion/modal-operacion.component';
import { Operacion, ResultadoOperacion } from './modelos/operacion';

describe('Modales del administrador', () => {
  let modal: ServicioModal;
  let capa: HTMLElement;
  let http: HttpTestingController;
  const raiz = origenApi + '/api/v1';
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideApi({ basePath: origenApi }),
      ],
    });
    modal = TestBed.inject(ServicioModal);
    capa = TestBed.inject(OverlayContainer).getContainerElement();
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());
  function operar(datos: Operacion) {
    const resultado = modal.abrir<Operacion, ResultadoOperacion>(ModalOperacionComponent, datos);
    TestBed.tick();
    const cuentas = http.expectOne(
      (r) =>
        r.url === raiz + '/cuentas' &&
        r.params.get('espacio') === 'Negocio' &&
        r.params.get('estado') === 'Activo',
    );
    cuentas.flush({ page: 1, totalPages: 1, items: [{ id: 'a', nombre: 'BCP', saldo: 15 }] });
    TestBed.tick();
    const seleccion = capa.querySelector<HTMLSelectElement>('#cuentaId')!;
    seleccion.value = 'a';
    seleccion.dispatchEvent(new Event('change'));
    TestBed.tick();
    return resultado;
  }
  function enviar(monto: string) {
    const campo = capa.querySelector<HTMLInputElement>('#monto')!;
    campo.value = monto;
    campo.dispatchEvent(new Event('input'));
    TestBed.tick();
    capa.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true, bubbles: true }));
    TestBed.tick();
  }
  it('cancela al hacer clic en el fondo y libera el diálogo', async () => {
    const respuesta = modal.confirmar({ titulo: 'Archivar', texto: '¿Archivar cliente?' });
    TestBed.tick();
    expect(capa.querySelector('[role=dialog]')?.textContent).toContain('¿Archivar cliente?');
    capa.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
    expect(await respuesta).toBe(false);
    expect(capa.querySelector('[role=dialog]')).toBeNull();
  });
  it('solo resuelve true al pulsar el botón de confirmación', async () => {
    const respuesta = modal.confirmar({ titulo: 'Guardar', texto: '¿Guardar los cambios?' });
    TestBed.tick();
    capa.querySelector<HTMLButtonElement>('footer .primario')!.click();
    expect(await respuesta).toBe(true);
  });
  it('descarta los cobros excesivos y envía una sola vez la versión del documento', async () => {
    const resultado = operar({
      tipo: 'cobro',
      deuda: {
        documento: 'Venta',
        documentoId: 'v1',
        numero: 'V-1',
        clienteId: '1',
        cliente: 'Cliente',
        fecha: '2026-11-01',
        total: 40,
        saldo: 20,
        estado: 'PorCobrar',
        rowVersion: 'v2',
      },
    });
    enviar('20.01');
    http.expectNone(raiz + '/cobros');
    expect(capa.textContent).toContain('El máximo es 20.');
    enviar('12.50');
    enviar('12.50');
    const pedido = http.expectOne(raiz + '/cobros');
    expect(pedido.request.body).toEqual({
      monto: 12.5,
      cuentaId: 'a',
      metodo: 'Efectivo',
      rowVersion: 'v2',
      documento: 'Venta',
      documentoId: 'v1',
    });
    pedido.flush({ monto: 12.5, metodo: 'Efectivo' });
    expect((await resultado)?.monto).toBe(12.5);
  });
  it('impide pagar sin saldo y acepta un pago parcial al proveedor', async () => {
    const resultado = operar({
      tipo: 'pago',
      deuda: {
        id: 'p1',
        compraId: '1',
        comprobante: 'F-3',
        proveedorId: '2',
        proveedor: 'Textiles',
        vencimiento: '2026-12-31',
        total: 40,
        saldoPendiente: 30,
        estado: 'Pendiente',
        rowVersion: 'v3',
      },
    });
    enviar('16');
    http.expectNone(raiz + '/pagos-proveedor');
    expect(capa.textContent).toContain('Saldo insuficiente');
    enviar('15');
    const pago = http.expectOne(raiz + '/pagos-proveedor');
    expect(pago.request.body).toEqual({
      monto: 15,
      cuentaId: 'a',
      rowVersion: 'v3',
      cuentaPorPagarId: 'p1',
    });
    pago.flush({ monto: 15, cuentaPorPagarId: 'p1' });
    expect((await resultado)?.monto).toBe(15);
  });
});
