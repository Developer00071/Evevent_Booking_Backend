// One locale for the whole UI (the interface is in English); times are shown in the visitor's time zone.
const LOCALE = 'en-US';
const dateTime = new Intl.DateTimeFormat(LOCALE, { dateStyle: 'medium', timeStyle: 'short' });
const dateOnly = new Intl.DateTimeFormat(LOCALE, { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' });
const dayMonth = new Intl.DateTimeFormat(LOCALE, { day: '2-digit', month: 'short' });
const timeOnly = new Intl.DateTimeFormat(LOCALE, { hour: '2-digit', minute: '2-digit' });
const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

export const formatDateTime = (value) => (value ? dateTime.format(new Date(value)) : '—');
export const formatDate = (value) => (value ? dateOnly.format(new Date(value)) : '—');
export const formatDayMonth = (value) => (value ? dayMonth.format(new Date(value)).toUpperCase() : '—');
export const formatTime = (value) => (value ? timeOnly.format(new Date(value)) : '—');
export const formatMoney = (value) => (value === null || value === undefined ? '—' : money.format(value));

/** Value for <input type="datetime-local"> from an ISO string (local time). */
export function toDateTimeLocal(value) {
  if (!value) return '';
  const date = new Date(value);
  const offset = date.getTimezoneOffset() * 60000;
  return new Date(date.getTime() - offset).toISOString().slice(0, 16);
}

/** ISO UTC string from an <input type="datetime-local"> value. */
export const fromDateTimeLocal = (value) => (value ? new Date(value).toISOString() : null);
