import type { DeudaDto } from '@app/nucleo/api/model/deudaDto';
import type { CuentaPorPagarDto } from '@app/nucleo/api/model/cuentaPorPagarDto';
import type { CobroDto } from '@app/nucleo/api/model/cobroDto';
import type { PagoProveedorDto } from '@app/nucleo/api/model/pagoProveedorDto';
export type Operacion = { tipo: 'cobro'; deuda: DeudaDto } | { tipo: 'pago'; deuda: CuentaPorPagarDto };
export type ResultadoOperacion = CobroDto | PagoProveedorDto;
