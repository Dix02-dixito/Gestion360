export const environment = { apiUrl: '/api/v1' };
const base = new URL(environment.apiUrl, document.baseURI);
export const origenApi = base.origin;
export const rutaApi = base.pathname.replace(/\/$/, '');
