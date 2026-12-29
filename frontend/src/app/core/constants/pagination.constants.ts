/**
 * Pagination constants for tables and lists.
 * Project standard: 10 rows by default with options 10, 25, 50 and 100.
 */
export const DEFAULT_PAGE_SIZE = 10;

export const DEFAULT_PAGE_SIZE_OPTIONS = [10, 25, 50, 100];

/** Auto-refresh interval for the list while there are pending transactions. */
export const PENDING_LIST_REFRESH_MS = 5000;

/** Polling interval for the detail view while the transaction is pending. */
export const PENDING_DETAIL_POLL_MS = 4000;
