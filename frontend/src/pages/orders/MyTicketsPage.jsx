import { useState } from 'react';
import { attendeesApi } from '../../api/endpoints.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import Pagination from '../../components/Pagination.jsx';
import { Reveal, TiltCard } from '../../components/effects.jsx';
import { AsyncContent, ButtonLink, EmptyState, PageHeader, StatusBadge } from '../../components/ui.jsx';
import { barcodeBars, flightNumber, themeFor } from '../../lib/travel.js';
import { formatMoney } from '../../lib/format.js';
import { useAsync } from '../../lib/useAsync.js';

export default function MyTicketsPage() {
  const { user } = useAuth();
  const [page, setPage] = useState(1);
  const [copied, setCopied] = useState(null);
  const { data, isLoading, error, reload } = useAsync(() => attendeesApi.tickets(user.attendeeId, { page, pageSize: 12 }), [user.attendeeId, page]);

  const copy = async (code) => {
    await navigator.clipboard?.writeText(code);
    setCopied(code);
    setTimeout(() => setCopied(null), 1500);
  };

  return (
    <>
      <PageHeader kicker="Boarding passes" title="My tickets" subtitle="Show the code at the gate. Check-in opens two hours before departure." />
      <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
        {data?.items.length === 0 ? (
          <EmptyState icon="🎟️" title="No boarding passes yet" text="Your tickets will land here after payment." action={<ButtonLink to="/events">Browse events</ButtonLink>} />
        ) : (
          <>
            <div className="grid gap-6 lg:grid-cols-2">
              {data?.items.map((ticket, index) => (
                <Reveal key={ticket.code} delay={(index % 2) * 120}>
                  <BoardingPass ticket={ticket} passenger={user.fullName} copied={copied === ticket.code} onCopy={() => copy(ticket.code)} />
                </Reveal>
              ))}
            </div>
            <Pagination page={data} onChange={setPage} />
          </>
        )}
      </AsyncContent>
    </>
  );
}

function BoardingPass({ ticket, passenger, copied, onCopy }) {
  const theme = themeFor(ticket.code.charCodeAt(0));
  return (
    <TiltCard className="rounded-3xl" maxTilt={5}>
      <div className="flex overflow-hidden rounded-3xl bg-white shadow-xl shadow-slate-900/10 ring-1 ring-slate-900/5">
        <div className="min-w-0 flex-1">
          <div className={`flex items-center justify-between bg-gradient-to-r ${theme.gradient} px-5 py-3 text-white`}>
            <span className="text-xs font-bold uppercase tracking-[0.2em]">Boarding pass</span>
            <span className="font-display text-sm font-extrabold">✈ TripTix</span>
          </div>
          <div className="space-y-4 p-5">
            <div>
              <p className="text-[10px] font-bold uppercase tracking-widest text-slate-400">Event</p>
              <p className="truncate font-display text-xl font-extrabold text-slate-900">{ticket.eventTitle}</p>
            </div>
            <div className="grid grid-cols-3 gap-3 text-sm">
              <div>
                <p className="text-[10px] font-bold uppercase tracking-widest text-slate-400">Passenger</p>
                <p className="truncate font-semibold">{passenger}</p>
              </div>
              <div>
                <p className="text-[10px] font-bold uppercase tracking-widest text-slate-400">Class</p>
                <p className="truncate font-semibold">{ticket.ticketTypeName}</p>
              </div>
              <div>
                <p className="text-[10px] font-bold uppercase tracking-widest text-slate-400">Fare</p>
                <p className="font-semibold">{formatMoney(ticket.price)}</p>
              </div>
            </div>
            <button type="button" onClick={onCopy} title="Copy ticket code"
              className="w-full break-all rounded-xl bg-slate-50 px-3 py-2 text-left font-mono text-[11px] text-slate-600 transition hover:bg-slate-100">
              {copied ? '✓ Copied to clipboard' : ticket.code}
            </button>
          </div>
        </div>
        <div className="perforation w-4 shrink-0 bg-white" aria-hidden="true" />
        <div className="flex w-28 shrink-0 flex-col items-center justify-between border-l-2 border-dashed border-slate-200 bg-slate-50 p-4">
          <div className="text-center">
            <p className="text-[10px] font-bold uppercase tracking-widest text-slate-400">Flight</p>
            <p className="font-mono text-sm font-bold text-slate-900">{flightNumber(ticket.code)}</p>
          </div>
          <div className="flex h-16 items-stretch gap-px" aria-label="Barcode">
            {barcodeBars(ticket.code).slice(0, 26).map((width, index) => (
              <span key={index} className={index % 2 ? 'bg-transparent' : 'bg-slate-900'} style={{ width }} />
            ))}
          </div>
          {ticket.isCheckedIn ? <StatusBadge status="CheckedIn" label="Boarded" /> : <StatusBadge status="Published" label="Valid" />}
        </div>
      </div>
    </TiltCard>
  );
}
