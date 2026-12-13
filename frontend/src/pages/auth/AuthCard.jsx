import { Logo } from '../../components/effects.jsx';

/** Centered auth panel with a glowing sunset border. */
export default function AuthCard({ title, subtitle, children, footer }) {
  return (
    <div className="relative mx-auto max-w-md py-6">
      <div className="pointer-events-none absolute -inset-x-16 -top-10 bottom-0 -z-10" aria-hidden="true">
        <div className="absolute left-0 top-0 h-56 w-56 animate-float rounded-full bg-violet-400/30 blur-3xl" />
        <div className="absolute bottom-0 right-0 h-56 w-56 animate-float-slow rounded-full bg-orange-300/40 blur-3xl" />
      </div>
      <div className="animate-pop rounded-[2rem] bg-gradient-to-br from-violet-500 via-fuchsia-500 to-orange-400 p-px shadow-2xl shadow-fuchsia-500/20">
        <div className="rounded-[calc(2rem-1px)] bg-white/95 p-8 backdrop-blur">
          <Logo className="mb-6" />
          <h1 className="text-2xl font-extrabold text-slate-900">{title}</h1>
          {subtitle && <p className="mt-1 text-sm text-slate-500">{subtitle}</p>}
          <div className="mt-6">{children}</div>
        </div>
      </div>
      {footer && <p className="mt-5 text-center text-sm text-slate-600">{footer}</p>}
    </div>
  );
}
