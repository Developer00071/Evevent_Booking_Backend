import { Link } from 'react-router-dom';
import { TiltCard } from '../../components/effects.jsx';
import { formatDayMonth, formatMoney, formatTime } from '../../lib/format.js';
import { cityCode, themeFor } from '../../lib/travel.js';

/** Event as a travel postcard: destination code, departure stamp and price tag. */
export default function EventCard({ event }) {
  const theme = themeFor(event.id);
  const isPast = new Date(event.startDate) < new Date();
  const code = cityCode(event.city);

  return (
    <TiltCard className="h-full rounded-3xl">
      <Link
        to={`/events/${event.id}`}
        className={`flex h-full flex-col overflow-hidden rounded-3xl bg-white shadow-xl ${theme.glow} ring-1 ring-slate-900/5 transition-shadow duration-300 hover:shadow-2xl`}
      >
        <div className={`relative h-44 overflow-hidden bg-gradient-to-br ${theme.gradient} bg-[length:200%_200%] animate-gradient`}>
          <div className="bg-dots absolute inset-0 opacity-40" aria-hidden="true" />
          <span className="absolute -bottom-6 -right-2 select-none font-display text-[7rem] font-black leading-none text-white/20" aria-hidden="true">
            {code}
          </span>
          <span className="absolute right-5 top-4 text-5xl drop-shadow-lg transition-transform duration-500 group-hover:-translate-y-1 group-hover:rotate-6" aria-hidden="true">
            {theme.emoji}
          </span>
          <div className="absolute left-4 top-4 rounded-xl bg-white/90 px-3 py-1.5 text-center shadow-lg backdrop-blur">
            <p className="text-[10px] font-bold uppercase tracking-widest text-slate-400">Departs</p>
            <p className="font-display text-lg font-extrabold leading-tight text-slate-900">{formatDayMonth(event.startDate)}</p>
            <p className="text-[11px] font-semibold text-slate-500">{formatTime(event.startDate)}</p>
          </div>
          {isPast && (
            <span className="absolute bottom-3 left-4 rounded-full bg-black/40 px-2.5 py-1 text-xs font-semibold text-white backdrop-blur">Landed</span>
          )}
        </div>

        <div className="flex flex-1 flex-col gap-3 p-5">
          <h3 className="line-clamp-2 text-lg font-bold text-slate-900 transition group-hover:text-fuchsia-700">{event.title}</h3>
          <div className="flex items-center gap-2 text-sm text-slate-500">
            <span className="font-mono font-bold text-slate-700">{code}</span>
            <span className="flex-1 border-t border-dashed border-slate-300" aria-hidden="true" />
            <span aria-hidden="true">✈</span>
            <span>{event.city}</span>
          </div>
          <div className="mt-auto flex items-center justify-between pt-2">
            <span className="text-sm text-slate-500">
              {event.minPrice === null ? 'Tickets soon' : event.minPrice === 0 ? <span className="font-bold text-emerald-600">Free entry</span> : (
                <>from <span className="font-display text-xl font-extrabold text-slate-900">{formatMoney(event.minPrice)}</span></>
              )}
            </span>
            <span className="grid h-9 w-9 place-items-center rounded-full bg-slate-900 text-white transition group-hover:bg-gradient-to-br group-hover:from-violet-600 group-hover:to-orange-500" aria-hidden="true">
              →
            </span>
          </div>
        </div>
      </Link>
    </TiltCard>
  );
}
