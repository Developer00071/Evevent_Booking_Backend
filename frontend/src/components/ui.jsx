import { forwardRef } from 'react';
import { Link } from 'react-router-dom';

const cx = (...classes) => classes.filter(Boolean).join(' ');

const buttonVariants = {
  primary:
    'shine bg-gradient-to-r from-violet-600 via-fuchsia-600 to-orange-500 bg-[length:200%_auto] text-white shadow-lg shadow-fuchsia-500/25 ' +
    'hover:bg-right hover:shadow-fuchsia-500/40 focus-visible:outline-fuchsia-600 active:scale-[0.98]',
  secondary: 'bg-white/80 text-slate-700 ring-1 ring-inset ring-slate-200 backdrop-blur hover:bg-white hover:ring-slate-300 active:scale-[0.98]',
  danger: 'bg-rose-600 text-white shadow-lg shadow-rose-500/20 hover:bg-rose-500 focus-visible:outline-rose-600 active:scale-[0.98]',
  ghost: 'text-slate-600 shadow-none hover:bg-slate-900/5',
  light: 'shine bg-white text-slate-900 shadow-xl shadow-black/10 hover:bg-slate-50 active:scale-[0.98]',
};

export function Button({ variant = 'primary', isLoading = false, className, children, disabled, ...props }) {
  return (
    <button
      type="button"
      disabled={disabled || isLoading}
      className={cx(
        'inline-flex items-center justify-center gap-2 rounded-xl px-4 py-2.5 text-sm font-semibold shadow-sm transition-all duration-300',
        'focus-visible:outline-2 focus-visible:outline-offset-2 disabled:cursor-not-allowed disabled:opacity-60',
        buttonVariants[variant],
        className,
      )}
      {...props}
    >
      {isLoading && <Spinner className="h-4 w-4" />}
      {children}
    </button>
  );
}

export function ButtonLink({ variant = 'primary', className, ...props }) {
  return (
    <Link
      className={cx(
        'inline-flex items-center justify-center gap-2 rounded-xl px-4 py-2.5 text-sm font-semibold shadow-sm transition-all duration-300',
        buttonVariants[variant],
        className,
      )}
      {...props}
    />
  );
}

const inputClass =
  'block w-full rounded-xl border-0 bg-white/90 px-3.5 py-2.5 text-sm text-slate-900 shadow-sm ring-1 ring-inset ring-slate-200 transition ' +
  'placeholder:text-slate-400 hover:ring-slate-300 focus:bg-white focus:ring-2 focus:ring-inset focus:ring-fuchsia-500 disabled:bg-slate-100';

export const Input = forwardRef(function Input({ className, invalid, ...props }, ref) {
  return <input ref={ref} className={cx(inputClass, invalid && 'ring-rose-400', className)} {...props} />;
});

export const Select = forwardRef(function Select({ className, invalid, children, ...props }, ref) {
  return (
    <select ref={ref} className={cx(inputClass, invalid && 'ring-rose-400', className)} {...props}>
      {children}
    </select>
  );
});

export const Textarea = forwardRef(function Textarea({ className, invalid, ...props }, ref) {
  return <textarea ref={ref} rows={4} className={cx(inputClass, invalid && 'ring-rose-400', className)} {...props} />;
});

/** Label + control + validation message. */
export function Field({ label, error, hint, children, className }) {
  return (
    <label className={cx('block space-y-1', className)}>
      {label && <span className="text-sm font-medium text-slate-700">{label}</span>}
      {children}
      {error ? <span className="block text-xs text-rose-600">{error}</span> : hint && <span className="block text-xs text-slate-500">{hint}</span>}
    </label>
  );
}

export function Card({ className, children }) {
  return (
    <div className={cx('rounded-2xl bg-white/85 p-6 shadow-xl shadow-slate-900/[0.04] ring-1 ring-slate-900/5 backdrop-blur', className)}>
      {children}
    </div>
  );
}

export function PageHeader({ title, subtitle, actions, kicker }) {
  return (
    <div className="mb-8 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
      <div>
        {kicker && (
          <p className="mb-2 inline-flex items-center gap-2 rounded-full bg-fuchsia-500/10 px-3 py-1 text-xs font-semibold uppercase tracking-widest text-fuchsia-700">
            ✈ {kicker}
          </p>
        )}
        <h1 className="text-3xl font-extrabold text-slate-900 sm:text-4xl">{title}</h1>
        {subtitle && <p className="mt-2 text-slate-500">{subtitle}</p>}
      </div>
      {actions && <div className="flex flex-wrap gap-2">{actions}</div>}
    </div>
  );
}

const badgeColors = {
  Published: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  OnSale: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  Paid: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  Draft: 'bg-slate-100 text-slate-700 ring-slate-500/20',
  Pending: 'bg-amber-50 text-amber-800 ring-amber-600/20',
  Cancelled: 'bg-rose-50 text-rose-700 ring-rose-600/20',
  Expired: 'bg-slate-100 text-slate-500 ring-slate-500/20',
  CheckedIn: 'bg-violet-50 text-violet-700 ring-violet-600/20',
};

export function StatusBadge({ status, label }) {
  return (
    <span className={cx('inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ring-1 ring-inset', badgeColors[status] ?? badgeColors.Draft)}>
      {label ?? status}
    </span>
  );
}

export function Spinner({ className = 'h-6 w-6' }) {
  return (
    <svg className={cx('animate-spin text-current', className)} viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
      <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v4a4 4 0 00-4 4H4z" />
    </svg>
  );
}

export function PageSpinner() {
  return (
    <div className="flex flex-col items-center justify-center gap-3 py-20 text-fuchsia-600" role="status" aria-label="Loading">
      <span className="animate-bounce text-3xl">✈️</span>
      <span className="text-sm font-medium text-slate-400">Boarding…</span>
    </div>
  );
}

export function Alert({ type = 'error', children, className }) {
  const styles = {
    error: 'bg-rose-50 text-rose-800 ring-rose-200',
    success: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
    info: 'bg-violet-50 text-violet-800 ring-violet-200',
  };
  if (!children) return null;
  return (
    <div role={type === 'error' ? 'alert' : 'status'} className={cx('animate-pop rounded-xl px-4 py-3 text-sm ring-1', styles[type], className)}>
      {children}
    </div>
  );
}

export function EmptyState({ icon = '🔍', title, text, action }) {
  return (
    <div className="bg-dots-dark rounded-2xl border border-dashed border-slate-300 bg-white/70 px-6 py-16 text-center">
      <div className="mx-auto grid h-16 w-16 place-items-center rounded-2xl bg-gradient-to-br from-violet-100 to-orange-100 text-3xl" aria-hidden="true">{icon}</div>
      <h3 className="mt-4 text-lg font-bold text-slate-900">{title}</h3>
      {text && <p className="mt-1 text-sm text-slate-500">{text}</p>}
      {action && <div className="mt-5">{action}</div>}
    </div>
  );
}

/** Standard rendering for data loaded with useAsync: spinner, error with retry, or content. */
export function AsyncContent({ isLoading, error, onRetry, children }) {
  if (isLoading) return <PageSpinner />;
  if (error) {
    return (
      <Alert>
        {error}{' '}
        {onRetry && (
          <button type="button" className="font-semibold underline" onClick={onRetry}>
            Try again
          </button>
        )}
      </Alert>
    );
  }
  return children;
}

/** Shimmering placeholder block. */
export function Skeleton({ className }) {
  return <div className={cx('skeleton', className)} aria-hidden="true" />;
}
