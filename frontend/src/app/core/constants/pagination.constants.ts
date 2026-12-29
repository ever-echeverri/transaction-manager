/**
 * Constantes de paginación para tablas y listas.
 * Estándar del proyecto: 10 filas por defecto y opciones 10, 25, 50 y 100.
 */
export const DEFAULT_PAGE_SIZE = 10;

export const DEFAULT_PAGE_SIZE_OPTIONS = [10, 25, 50, 100];

/** Intervalo de refresco automático del listado mientras haya transacciones pendientes. */
export const PENDING_LIST_REFRESH_MS = 5000;

/** Intervalo de seguimiento del detalle mientras la transacción esté pendiente. */
export const PENDING_DETAIL_POLL_MS = 4000;
